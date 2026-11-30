using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 독립 두 PE의 Dude 반응·거주 구역·출입구 전체 출력을 실제 Host와 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>동일 입력의 실제 Regular와 명시 생성 경계를 사용해414행을 재생한다.</summary>
public sealed class RawDudeNoticeTests
{
    /// <summary>원문 독립 관측을 읽으며 제품 결과로 기대값을 생성하지 않는다.</summary>
    private static IEnumerable<string[]> Rows() => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "dudenotice-x86.tsv"))
        .Where(line => line.Length != 0 && !line.StartsWith('#')).Select(line => line.Split('\t'));
    /// <summary>원문 DWORD 입력을 문화권과 무관하게 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>현재 슬롯의 little endian WORD를 읽는다.</summary>
    private static ushort Word(ReadOnlySpan<byte> raw, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(raw[offset..]);
    /// <summary>현재 출력의 원문 바이트를 소문자16진수로 직렬화한다.</summary>
    private static string Hex(ReadOnlySpan<byte> raw) => Convert.ToHexString(raw).ToLowerInvariant();

    /// <summary>실제 Host/Regular와 원문 입력 슬롯 및 경계 관측을 가진 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>source50·종속77/78·새 Regular83의 실제 풀이다.</summary>
        internal readonly RawSidPool Pool;
        /// <summary>원문 주변 사각형에 source50을 등록한 해시다.</summary>
        internal readonly RawSquidHash Hash = new();
        /// <summary>현재 Dude70/거주 구역89의 입력 타입 표다.</summary>
        internal readonly OriginalTypeRecord[] Types;
        /// <summary>A/I 단계의 원문 형식 코드 입력이다.</summary>
        internal readonly RiftTypeFrames[] Frames;
        /// <summary>경로 요청 동안 관측하는 분수 속도 저장소다.</summary>
        internal readonly DudeNoticeTypeData[] Speeds;
        /// <summary>입력이 선택한 실제 거주 구역 목록이다.</summary>
        internal readonly RawPostPopList Residences = new();
        /// <summary>현재 double 입력 시계다.</summary>
        internal readonly SquidProcessState Clock = new();
        /// <summary>동일 Form 체인의 실제 Regular 조회/생성기다.</summary>
        internal readonly SquidProcessHost Host;
        /// <summary>현재 원문 경계의 인자/순서만 기록한다.</summary>
        internal readonly List<string> Events = [];
        /// <summary>독립 입력과 출력 비교 전용 원문 행이다.</summary>
        private readonly string[] _row;
        /// <summary>owner/frame 쓰기폭의 판본 선택이다.</summary>
        private readonly bool _patch;

        /// <summary>기대 출력 없이 현재 source·목록·Form·실제 기존 Regular를 준비한다.</summary>
        internal Scene(string[] row)
        {
            _row = row; _patch = row[0] == "originals";
            Pool = new RawSidPool(24000, true, edition: _patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072);
            Types = Enumerable.Range(0, _patch ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray();
            // 실제 Form 공장이 읽는 내장 생성자 주소만 원문 메타데이터에서 준비한다.
            foreach (int type in new[] { 1, 2, 3, 6 }) Types[type].ConstructorAddress = OriginalConstructors.Address(Pool.Edition, type);
            Types[70].Flags2 = 0x400; Types[70].FootX = Types[70].FootY = 1;
            Types[89].Flags2 = 0x40000000; Types[89].FootX = Types[89].FootY = 3;
            Frames = Types.Select(_ => new RiftTypeFrames([])).ToArray();
            Frames[70] = new([new((byte)'A', (byte)'P', 0, 0), new((byte)'I', (byte)'P', 0, 0)]);
            Speeds = Types.Select(_ => new DudeNoticeTypeData()).ToArray(); Speeds[70].Speed = BitConverter.UInt32BitsToSingle(N(row[9]));
            var destroy = new RawSquidDestroy(Pool, new RawUnpop(Pool, Hash, new byte[65536]), Types);
            Host = new(Pool, Types, new Kernel(), destroy, Clock, (_, _, _, _) => 1f);
            // 관측된 새 Regular 번호83 앞의 슬롯을 실제 일반 Client 할당으로 확보한다.
            for (int sid = 5; sid <= 82; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            // source와 두 표적의 현재 좌표·owner·task·frame 입력만 채운다.
            foreach (var (sid, type, x, y, owner) in new[] { (50, 70, 20.75f, 21.9f, 1), (60, 89, 24.75f, 24.5f, N(row[6]) == 2 ? 2 : 1), (61, 89, 16.75f, 19.3f, 1) })
            {
                Span<byte> raw = Pool.AllocatedBytes(sid); raw.Clear(); raw[10] = (byte)type; raw[_patch ? 34 : 32] = (byte)owner;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y);
                BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], sid == 50 ? (ushort)N(row[3]) : (ushort)0);
                PutFrame(sid, sid == 50 ? N(row[10]) : 0);
            }
            ushort head = 0;
            if (N(row[7]) != 0) { Marker(78, 24, 0); head = 78; }
            if (N(row[5]) != 0) { Marker(77, 14, head); head = 77; }
            BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(50)[6..], head); Hash.Bucket(1, 20.75f, 21.9f) = 50;
            if (N(row[4]) != 0)
            {
                Clock.Now = 20; RegularProcess? regular = Host.AddRegular(50, 0x5104, 1, 0x50); Assert.NotNull(regular); Assert.Equal(83, regular.Form());
                // 기존 count7/time27을 직접 대입하지 않고 실제 반복 일곱 회로 만든다.
                for (int count = 0; count < 7; count++) { Clock.Now = regular.Time(); regular.RunFrame(); }
                Assert.Equal(7u, regular.Count()); Assert.Equal(27d, regular.Time());
            }
            Pool.RawSlot(50)[11] = (byte)N(row[2]); Clock.Now = BitConverter.UInt64BitsToDouble(ulong.Parse(row[11], CultureInfo.InvariantCulture));
            uint mode = N(row[6]); Residences.Entries = mode == 0 ? [] : mode == 3 ? [60, 61] : [60]; Residences.Count = (uint)Residences.Entries.Length;
            if (N(row[1]) == 2) Types[89].Flags2 = new uint[] { 0, 0x40000000, 0x10000000, 0x40000 }[mode];
        }

        /// <summary>원문 관찰 경계의 ProcessForm 표식에 실제 판본 가상 표와 종속 next를 쓴다.</summary>
        private void Marker(int sid, byte type, ushort next)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, _patch ? 0x00512098u : 0x00505990u);
            raw[10] = type; raw[11] = 8; BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], next);
        }
        /// <summary>판본의 실제 frame 필드 폭으로만 쓴다.</summary>
        private void PutFrame(int sid, uint value)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid); if (_patch) BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], value); else raw[34] = (byte)value;
        }
        /// <summary>실제 Regular는 현재 Host에 맡기고 원문 외부 생성/경로 요청 인자를 관측한다.</summary>
        internal DudeNoticeHooks Hooks()
        {
            DudeNoticeHooks original = RawDudeNotice.MakeHostHooks(Pool, Host, new());
            return original with
            {
                TaskRegular = sid => { Events.Add("R:50:65520:20736"); return original.TaskRegular!(sid); },
                AddTaskRegular = sid => { Events.Add("N:40"); var regular = original.AddTaskRegular!(sid); Events.Add("B:46:50:0:80"); return regular; },
                CreateBurning = _ =>
                {
                    Events.Add("N:144"); Events.Add("D:50:0"); Assert.Equal(84, Pool.Allocate(SidAllocation.Client));
                    Marker(84, 14, Word(Pool.Slot(50), 6)); BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(50)[6..], 84);
                },
                PathEndpoint = _ => N(_row[7]) == 1 ? (25f, 22f) : (100f, 100f),
                StartPath = (sid, x, y) =>
                {
                    string command = $"P:{sid},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)}";
                    // Patch8/CD7의 실제 명령 인자만 직렬화한다.
                    for (int index = 3; index < (_patch ? 8 : 7); index++) command += ",0";
                    Events.Add(command + ":" + BitConverter.SingleToUInt32Bits(Speeds[70].Speed)); return N(_row[8]) != 0;
                },
                SetFrame = (sid, frame, flags) => { Events.Add($"F:50:{frame}:{flags}"); PutFrame(sid, (uint)frame); },
            };
        }
        /// <summary>현재 상태/시계와 명시 경계로 독립 반응 처리기를 만든다.</summary>
        internal RawDudeNotice Body(DudeNoticeHooks hooks) => new(Pool, Hash, Types, Frames, Speeds, Residences, new() { Clock = Clock }, hooks);
        /// <summary>원문 kind를 실행한 뒤 전체 raw/Regular/속도/출입구를 직렬화한다.</summary>
        internal string[] Run()
        {
            RawDudeNotice body = Body(Hooks()); string result = "return"; byte[] point = new byte[8];
            switch (N(_row[1]))
            {
                case 0: body.Around(20.75f, 21.9f); break;
                case 1: result = body.NearestResidence(50).ToString(CultureInfo.InvariantCulture); Assert.Equal(int.Parse(result, CultureInfo.InvariantCulture), RawDudeNotice.NearestResidenceCurrent(Pool, Residences, 50)); break;
                case 2: var coordinates = body.ResidencePoint(60); BinaryPrimitives.WriteSingleLittleEndian(point, coordinates.X); BinaryPrimitives.WriteSingleLittleEndian(point.AsSpan(4), coordinates.Y); break;
                default: throw new InvalidDataException("Dude notice fixture 종류오류");
            }
            RegularProcess? process = Host.FindEventMasked(50, 0xfff0, 0x5100);
            string regular = process is null ? "-" : string.Join(',', BitConverter.DoubleToUInt64Bits(process.Time()), process.Event(), BitConverter.SingleToUInt32Bits(process.Payload()), process.Count());
            return [result, string.Join(';', Events), Hex(Pool.Slot(50)[..(_patch ? 50 : 36)]), regular, BitConverter.SingleToUInt32Bits(Speeds[70].Speed).ToString(CultureInfo.InvariantCulture), Hex(point)];
        }
    }

    /// <summary>원본 입력12칸과 독립 출력6칸을 분리해 양쪽207행을 전수 비교한다.</summary>
    [Theory]
    [InlineData("originals")]
    [InlineData("originalCD")]
    public void MatchesNativeNoticeAndResidenceRows(string edition)
    {
        int count = 0;
        // 기대값은 현재 장면 실행이 끝난 뒤에만 비교한다.
        foreach (string[] row in Rows().Where(row => row[0] == edition))
        {
            Assert.Equal(18, row.Length); var scene = new Scene(row); string[] actual = scene.Run();
            Assert.True(row[12..].SequenceEqual(actual), $"{edition} 행{count}:\n기대 {string.Join('|', row[12..])}\n실제 {string.Join('|', actual)}"); count++;
        }
        Assert.Equal(207, count);
    }

    /// <summary>실제 외부 생성이 없으면 거부하고 이미 수행한 Regular/WORD는 남긴다.</summary>
    [Fact]
    public void MissingBurningAndPathFactoriesFailAtReachedBoundary()
    {
        var scene = new Scene(Rows().First()); RawDudeNotice body = scene.Body(scene.Hooks() with { CreateBurning = null, StartPath = null });
        Assert.Throws<InvalidOperationException>(() => body.Notice(50)); Assert.Equal(0x5107, Word(scene.Pool.Slot(50), 12));
        Assert.NotNull(scene.Host.FindEvent(50, 0x5107)); Assert.Throws<InvalidOperationException>(() => body.Move(50, (24.5f, 21.5f)));
    }
}
