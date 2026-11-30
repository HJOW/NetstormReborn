using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 두 PE의 task 출력과 같은 Host/Regular의 전체 결과를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 task DWORD/WORD·double 지연·기존 Regular 재사용을 전수 재생한다.</summary>
public sealed class RawDudeTaskTests
{
    /// <summary>기대값을 현재 제품 결과로 만들지 않고 보호 관측 행만 읽는다.</summary>
    private static IEnumerable<string[]> Rows() => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "dudetask-x86.tsv"))
        .Where(line => line.Length != 0 && !line.StartsWith('#')).Select(line => line.Split('\t'));
    /// <summary>비트 입력의 원문 DWORD를 읽는다.</summary>
    private static uint N(string text) => uint.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>현재 Pool·Host·시계와 경계 관측만 소유하는 한 행 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>두 판본의 실제 슬롯 폭을 가진 동일 입력 풀이다.</summary>
        internal readonly RawSidPool Pool;
        /// <summary>실제 Regular를 등록하는 같은 커널이다.</summary>
        internal readonly Kernel Kernel = new();
        /// <summary>원문 double 입력을 보유하는 실제 Host 시계다.</summary>
        internal readonly SquidProcessState Clock = new();
        /// <summary>새/기존 Regular 조회·부착 본체다.</summary>
        internal readonly SquidProcessHost Host;
        /// <summary>실제 생성·재사용한 현재 Regular 관측이다.</summary>
        internal RegularProcess? Current;
        /// <summary>원문 명시 경계 순서만 보관한다.</summary>
        internal readonly List<string> Events = [];

        /// <summary>source50·후속 Form83의 원문 할당 순서를 실제 Host에 준비한다.</summary>
        internal Scene(string[] row)
        {
            OriginalEdition edition = row[0] == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            Pool = new RawSidPool(24000, true, edition: edition);
            OriginalTypeRecord[] types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray();
            // 내장 Form의 실제 생성자 입력만 채우며 관측 출력에서는 값을 가져오지 않는다.
            foreach (int type in new[] { 1, 2, 3, 6 }) types[type].ConstructorAddress = OriginalConstructors.Address(edition, type);
            var destroy = new RawSquidDestroy(Pool, new RawUnpop(Pool, new RawSquidHash(), new byte[65536]), types);
            Host = new SquidProcessHost(Pool, types, Kernel, destroy, Clock, (_, _, _, _) => 1.0f);
            // 실제 일반 Client 영역을 순서대로 할당한다.
            for (int sid = 5; sid <= 82; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            Span<byte> raw = Pool.AllocatedBytes(50); raw.Clear(); raw[10] = (byte)N(row[6]);
            BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)N(row[3]));
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21.9f);
            if (N(row[5]) != 0)
            {
                Clock.Now = 20; Current = Host.AddRegular(50, 0x5104, 1, 0x50); Assert.NotNull(Current); Assert.Equal(83, Current.Form());
                // 기대 count/time을 대입하지 않고 실제 Regular 일곱 회를 실행한다.
                for (int count = 0; count < 7; count++) { Clock.Now = Current.Time(); Current.RunFrame(); }
                Assert.Equal(7u, Current.Count()); Assert.Equal(27d, Current.Time());
            }
            Pool.RawSlot(50)[11] = (byte)N(row[2]); Clock.Now = BitConverter.UInt64BitsToDouble(ulong.Parse(row[8], CultureInfo.InvariantCulture));
        }

        /// <summary>실제 Host 호출을 감싸 조회/할당/부착·표면·WORD의 원문 경계를 기록한다.</summary>
        internal DudeTaskHooks Hooks()
        {
            DudeTaskHooks hooks = RawDudeTask.MakeHostHooks(Pool, Host, new());
            return hooks with
            {
                TaskRegular = sid => { Events.Add("R:50:65520:20736"); return hooks.TaskRegular!(sid); },
                AddTaskRegular = (sid, ev) => { Events.Add("N:40"); Current = hooks.AddTaskRegular!(sid, ev); Events.Add("B:46:50:0:80"); return Current; },
                NotifySurface = sid => Events.Add("S:" + sid),
                Assertion = () => throw new InvalidOperationException("Dude task FALL 교체 원본 assert"),
                SetWord = (sid, value) =>
                {
                    BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[12..], unchecked((ushort)value));
                    if (Pool.Slot(sid)[10] == 82) Events.Add("S:" + sid);
                },
            };
        }
    }

    /// <summary>두 판본 전체와 PATCH Native 진입의 정상/진단·전체 raw·Regular 출력을 원문과 비교한다.</summary>
    [Theory]
    [InlineData(false, 780)]
    [InlineData(true, 384)]
    public void MatchesNativeTaskRows(bool native, int expectedCount)
    {
        int count = 0;
        // 입력 아홉 칸과 독립 관측 네 출력 칸을 분리해 전수 대조한다.
        foreach (string[] row in Rows())
        {
            if (native && row[0] != "originals") continue;
            Assert.Equal(13, row.Length); var scene = new Scene(row); string status = "return";
            var body = new RawDudeTask(scene.Pool, new() { Clock = scene.Clock, Native = native }, scene.Hooks());
            try { body.Set((int)N(row[1]), N(row[4]), BitConverter.UInt32BitsToSingle(N(row[7]))); }
            catch (InvalidOperationException error) when (error.Message == "Dude task FALL 교체 원본 assert") { scene.Events.Add("A:156"); status = "assert"; }
            string regular = scene.Current is { } process ? string.Join(',', BitConverter.DoubleToUInt64Bits(process.Time()), process.Event(), BitConverter.SingleToUInt32Bits(process.Payload()), process.Count()) : "-";
            int width = scene.Pool.Edition == OriginalEdition.Patch1078 ? RawSidPool.Stride : RawSidPool.CdStride;
            Assert.Equal(row[9..], new[] { status, string.Join(';', scene.Events), Convert.ToHexString(scene.Pool.Slot(50)[..width]).ToLowerInvariant(), regular });
            // CD 원문36BYTE 밖의 관리 저장소 꼬리는 task setter가 건드리지 않아야 한다.
            if (width == RawSidPool.CdStride) Assert.All(scene.Pool.Slot(50)[width..].ToArray(), value => Assert.Equal(0, value));
            count++;
        }
        Assert.Equal(expectedCount, count);
    }

    /// <summary>원문 FALL 진단이 정상 복귀하면 같은 Regular 생성/예약과 WORD 쓰기를 계속한다.</summary>
    [Fact]
    public void NativeFallAssertionCanReturnBeforeRealRegularAndWord()
    {
        var scene = new Scene(Rows().First()); int assertions = 0;
        BinaryPrimitives.WriteUInt16LittleEndian(scene.Pool.RawSlot(50)[12..], 0x5105);
        var body = new RawDudeTask(scene.Pool, new() { Clock = scene.Clock, Native = true }, scene.Hooks() with { Assertion = () => assertions++ });
        body.Set(50, 0x5103, .1f);
        Assert.Equal(1, assertions); Assert.NotNull(scene.Current); Assert.Equal(0x5103u, scene.Current.Event());
        Assert.Equal(0u, scene.Current.Count()); Assert.Equal(scene.Clock.Now + (double).1f, scene.Current.Time());
        Assert.Equal(0x5103, BinaryPrimitives.ReadUInt16LittleEndian(scene.Pool.Slot(50)[12..]));
    }
}
