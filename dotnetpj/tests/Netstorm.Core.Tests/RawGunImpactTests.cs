using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 두 PE의 독립 충돌 출력과 실제 Regular·Kernel·프레임 쓰기를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>anim 생산/Handle/Clamp/생성자/Kernel/ground2274행 재생이다.</summary>
public sealed class RawGunImpactTests
{
    /// <summary>기대값을 생성하지 않고 기존 독립 원문 행만 읽는다.</summary>
    private static IEnumerable<string[]> Rows() => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "gunimpact-x86.tsv"))
        .Where(line => line.Length != 0 && !line.StartsWith('#')).Select(line => line.Split('\t'));
    /// <summary>원문 비트 DWORD를 문화권과 무관하게 읽는다.</summary>
    private static uint N(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>실제 현재 바이트를 원문 형식으로 직렬화한다.</summary>
    private static string Hex(ReadOnlySpan<byte> raw) => Convert.ToHexString(raw).ToLowerInvariant();
    /// <summary>실제 내장 Form 생성자 주소만 가진 현재 타입 입력을 만든다.</summary>
    private static OriginalTypeRecord[] Types(OriginalEdition edition)
    {
        var types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray();
        // 원문 공통 Form 생성자가 읽는 실제 메타데이터를 공급한다.
        foreach (int type in new[] { 1, 2, 3, 6 }) types[type].ConstructorAddress = OriginalConstructors.Address(edition, type);
        return types;
    }
    /// <summary>입력과 같은80개 프레임에서 A..P의 고유 구간/빈 구간을 준비한다.</summary>
    private static RiftTypeFrames[] Frames(int count)
    {
        var result = Enumerable.Range(0, count).Select(_ => new RiftTypeFrames([])).ToArray();
        var codes = Enumerable.Repeat(new RiftFrameCode(255, 0, 0, 0), 80).ToArray();
        // 각 글자의 실제 입력 구간 길이는0..3이며 나머지는 구간 밖 padding이다.
        for (int ev = 0; ev < 16; ev++)
            // 같은 글자의 현재 프레임 번호를 원문 형식에 저장한다.
            for (int frame = 0; frame < ev % 4; frame++) codes[ev * 5 + frame] = new((byte)('A' + ev), 0, (byte)frame, 0);
        result[160] = new(codes); return result;
    }
    /// <summary>별도 실제 Host가 부착한 Regular의 의미 필드를 원문 관측과 비교한다.</summary>
    private static string RegularState(OriginalEdition edition, uint ev, float payload)
    {
        var pool = new RawSidPool(24000, false, edition: edition); var types = Types(edition);
        // 명시 attach 경계의 Form71/부모50과 같은 할당 순서를 사용한다.
        for (int sid = 5; sid <= 70; sid++) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        pool.AllocatedBytes(50).Clear(); pool.AllocatedBytes(50)[10] = 160;
        var destroy = new RawSquidDestroy(pool, new RawUnpop(pool, new(), new byte[65536]), types);
        var kernel = new Kernel(edition == OriginalEdition.Patch1078 ? KernelShape.ProcessCapacity : KernelShape.CdProcessCapacity);
        var clock = new SquidProcessState { Now = 10 }; var host = new SquidProcessHost(pool, types, kernel, destroy, clock);
        RegularProcess? process = host.AddRegular(50, ev, payload); Assert.NotNull(process);
        return string.Join(',', process.Form(), process.Parent(), BitConverter.DoubleToUInt64Bits(process.Time()), process.Event(), BitConverter.SingleToUInt32Bits(process.Payload()), process.Count());
    }

    /// <summary>현재 입력 raw/Run과 실제 프레임 지정기·명시 외부 경계의 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>현재 판본의 source50을 가진 풀이다.</summary>
        internal readonly RawSidPool Pool;
        /// <summary>현재 생성자/프레임 분류 타입 입력이다.</summary>
        internal readonly OriginalTypeRecord[] Types;
        /// <summary>현재80프레임 Run 입력이다.</summary>
        internal readonly RiftTypeFrames[] Frames;
        /// <summary>같은 현재 지면 효과 난수다.</summary>
        internal readonly GameRandom Random = new();
        /// <summary>현재 억제 double/DWORD 입력이다.</summary>
        internal readonly GunImpactState State = new();
        /// <summary>명시 외부 경계의 인자·순서다.</summary>
        internal readonly List<string> Events = [];
        /// <summary>실제 표시 레벨/프레임 쓰기 처리기다.</summary>
        internal readonly SquidFrame Setter;
        /// <summary>현재 원문 입력 행이다. 출력은 실행 뒤 비교한다.</summary>
        private readonly string[] _row;
        /// <summary>같은 실제 Host의 현재 Regular 의미 출력이다.</summary>
        private string _process = "-";
        /// <summary>직접 Clamp 출력의 현재 비트다.</summary>
        private readonly byte[] _point = new byte[8];

        /// <summary>원문 padding/좌표/level/frame과 현재 전역을 입력에서만 준비한다.</summary>
        internal Scene(string[] row)
        {
            _row = row; Pool = new(24000, false, edition: row[0] == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072);
            Types = RawGunImpactTests.Types(Pool.Edition); Frames = RawGunImpactTests.Frames(Types.Length);
            // 같은 source50 앞의 슬롯을 실제 일반 Client 할당으로 확보한다.
            for (int sid = 5; sid <= 50; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            Setter = new(Pool, Types, new()
            {
                FrameSize = (_, _) => [1, 1], Update = (_, _) => Events.Add("D:50:" + Frame()),
                Unpop = (_, flags) => Events.Add($"U:50:{flags}:{Frame()}"), Pop = (_, x, y, flags) => Pop(x, y, flags),
            });
            Random.SetState(N(row[11])); State.SuppressedTime = BitConverter.UInt64BitsToDouble(ulong.Parse(row[9], CultureInfo.InvariantCulture));
            State.Suppressed = row[10] == "True" ? 1u : row[10] == "False" ? 0u : N(row[10]);
            BinaryPrimitives.WriteUInt32LittleEndian(_point, N(row[2])); BinaryPrimitives.WriteUInt32LittleEndian(_point.AsSpan(4), N(row[3]));
            Span<byte> raw = Pool.AllocatedBytes(50); raw.Clear(); bool patch = Pool.Edition == OriginalEdition.Patch1078;
            // 원문 판본 폭 안에서만 padding 패턴을 준비하고 관리 꼬리는0으로 보존한다.
            for (int index = 0; index < (patch ? 50 : 36); index++) raw[index] = unchecked((byte)(index * 7 + 3));
            BinaryPrimitives.WriteUInt32LittleEndian(raw, patch ? 0x509758u : 0x503b30u); raw[10] = 160; raw[11] = 0;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21.9f);
            raw[patch ? 33 : 31] = (byte)N(row[8]); raw[patch ? 40 : 35] = 0;
            if (patch) BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], N(row[7])); else raw[34] = (byte)N(row[7]);
        }
        /// <summary>현재 frame을 판본 실제 폭으로 읽는다.</summary>
        private uint Frame() => Pool.Edition == OriginalEdition.Patch1078 ? BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(50)[36..]) : Pool.Slot(50)[34];
        /// <summary>Pop 경계에 도달한 인자와 현재 frame을 기록한다.</summary>
        private void Pop(float x, float y, uint flags) => Events.Add($"P:50:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}:{flags}:{Frame()}");
        /// <summary>원문 한도 바로 앞/같음/배열 끝을 입력 분류에서 선택한다.</summary>
        private int ProcessCount() => new[] { 0, 2, Pool.Edition == OriginalEdition.Patch1078 ? 30000 : 3000, Pool.Edition == OriginalEdition.Patch1078 ? 30001 : 3001, Pool.Edition == OriginalEdition.Patch1078 ? 39999 : 3999 }[N(_row[12])];
        /// <summary>현재 원문 float 비트 입력을 해석한다.</summary>
        private float F(int index) => BitConverter.UInt32BitsToSingle(N(_row[index]));
        /// <summary>원문 생성/Pop/Regular·삭제·Dude 경계만 기록하고 Regular 의미는 실제 Host로 만든다.</summary>
        internal GunImpactHooks Hooks() => new()
        {
            ProcessCount = () => { int count = ProcessCount(); Events.Add("Q:" + count); return count; },
            Create = (type, flags) => { Events.Add($"C:{type}:{flags}"); return 50; }, Pop = (_, x, y, flags) => Pop(x, y, flags),
            Regular = (sid, ev, payload) => { Events.Add("A:40"); Events.Add($"B:46:{sid}:0:80"); _process = RegularState(Pool.Edition, ev, payload); },
            Destroy = (sid, flags) => Events.Add($"D:{sid}:{flags}"), NotifyDudes = (x, y) => Events.Add($"Qd:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}"),
        };
        /// <summary>현재 실행 뒤에만 독립 기대 출력과 비교할 값을 만든다.</summary>
        internal string[] Run()
        {
            var body = new RawGunImpact(Pool, Frames, Setter, Random, State, Hooks()); string result = "-";
            switch (N(_row[1]))
            {
                case 0: body.Visual(F(2), F(3), N(_row[4]), F(6)); break;
                case 1: result = BitConverter.SingleToUInt32Bits(body.Handle(50, N(_row[4]), N(_row[5]), F(6))).ToString(CultureInfo.InvariantCulture); break;
                case 2: var point = RawGunImpact.Clamp(F(2), F(3), Pool.Edition); BinaryPrimitives.WriteSingleLittleEndian(_point, point.X); BinaryPrimitives.WriteSingleLittleEndian(_point.AsSpan(4), point.Y); break;
                case 3: Types[160].ConstructorAddress = OriginalConstructors.Address(Pool.Edition, 160); new RawSquidFactory(Pool, Types).Construct(160, 50); break;
                case 4:
                    var kernel = new Kernel(Pool.Edition == OriginalEdition.Patch1078 ? KernelShape.ProcessCapacity : KernelShape.CdProcessCapacity);
                    // 원문과 같은 개수의 실제 정지 프로세스를 등록해 Kernel.Size를 확인한다.
                    for (int index = 0; index < ProcessCount(); index++) Assert.NotEqual(0u, kernel.Add(new BaseProcess()));
                    result = kernel.Size().ToString(CultureInfo.InvariantCulture); break;
                case 5: body.Ground(F(2), F(3)); break;
                default: throw new InvalidDataException("충돌 fixture 몸체 오류");
            }
            int width = Pool.Edition == OriginalEdition.Patch1078 ? 50 : 36;
            if (width == 36) Assert.All(Pool.Slot(50)[width..].ToArray(), value => Assert.Equal(0, value));
            return [result, string.Join(';', Events), Hex(Pool.Slot(50)[..width]), _process, Random.State().ToString(CultureInfo.InvariantCulture), Hex(_point)];
        }
    }

    /// <summary>원문 입력13칸과 독립 출력6칸을 분리해 판본별1137행을 전수 비교한다.</summary>
    [Theory]
    [InlineData("originals")]
    [InlineData("originalCD")]
    public void MatchesNativeImpactRows(string edition)
    {
        int count = 0;
        // 모든 기대값은 현재 장면 실행이 끝난 뒤에만 읽어 비교한다.
        foreach (string[] row in Rows().Where(row => row[0] == edition))
        {
            Assert.Equal(19, row.Length); string[] actual = new Scene(row).Run();
            Assert.True(row[13..].SequenceEqual(actual), $"{edition} 충돌 행{count}:\n기대 {string.Join('|', row[13..])}\n실제 {string.Join('|', actual)}"); count++;
        }
        Assert.Equal(1137, count);
    }

    /// <summary>선택된 실제 생성/삭제/주변 반응이 없으면 난수나 성공 효과를 만들지 않는다.</summary>
    [Fact]
    public void MissingCreationDeletionAndDudesFailAtBoundary()
    {
        var scene = new Scene(Rows().First()); var body = new RawGunImpact(scene.Pool, scene.Frames, scene.Setter, scene.Random, scene.State, new());
        Assert.Throws<InvalidOperationException>(() => body.Visual(50, 50, 3, .02f)); Assert.Throws<InvalidOperationException>(() => body.Handle(50, 0, 0, .02f));
        Assert.Throws<InvalidOperationException>(() => body.Ground(50, 50)); Assert.Empty(scene.Events); Assert.Equal(0u, scene.Random.State());
    }

    /// <summary>같은 억제 owner의 쓰기·음수0과 fallback 보존을 두 판본 생성 관문에서 확인한다.</summary>
    [Theory]
    [InlineData("originals")]
    [InlineData("originalCD")]
    public void SharedSuppressionUsesCurrentOwnerWithoutCopy(string edition)
    {
        var scene = new Scene(Rows().First(row => row[0] == edition)); var owner = new DoubleBox { Value = 17.25 };
        var state = new GunImpactState { SharedSuppressedTime = owner }; var body = new RawGunImpact(scene.Pool, scene.Frames, scene.Setter, scene.Random, state, scene.Hooks());
        string before = Hex(scene.Pool.Slot(50)); body.Visual(50, 50, 3, .02f); Assert.Empty(scene.Events); Assert.Equal(before, Hex(scene.Pool.Slot(50)));
        state.SuppressedTime = 91.5; owner.Value = 0; body.Visual(50, 50, 3, .02f); Assert.Contains("C:160:2", scene.Events); Assert.Equal(91.5, state.SuppressedTime);
        scene.Events.Clear(); state.CurrentSuppressedTime = -4.5; Assert.Equal(-4.5, owner.Value); body.Visual(50, 50, 3, .02f); Assert.Empty(scene.Events);
        owner.Value = BitConverter.UInt64BitsToDouble(0x8000000000000000); body.Visual(50, 50, 3, .02f);
        Assert.Contains("C:160:2", scene.Events); Assert.Equal(0x8000000000000000ul, BitConverter.DoubleToUInt64Bits(state.CurrentSuppressedTime));
    }
}
