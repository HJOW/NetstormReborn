using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원문2082+64입력의 폭발 자격/효과/캡처 기하와 전체 물리 자료를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>현재 권한/가상 표·추상 HP 보유·재진입과 실제 선택 경계를 확인한다.</summary>
public sealed class RawBombBlastTests
{
    /// <summary>원본 부모의 실제 폭발 가상 표다.</summary>
    private const uint BlastTable = 0x502370;
    /// <summary>독립 원문 대상 표다.</summary>
    private const uint TargetTable = 0x501dd0;
    /// <summary>재진입의 명시 교체 표다.</summary>
    private const uint AlternateTable = 0x20000800;
    /// <summary>전체 raw를 동결한 원문 네 슬롯이다.</summary>
    private static readonly int[] Slots = [0, 50, 51, 60];
    /// <summary>원문 unsigned DWORD를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 인자의 동일 DWORD 문자열 형식이다.</summary>
    private static string U(uint value) => value.ToString(CultureInfo.InvariantCulture);
    /// <summary>원문 float 저장 비트다.</summary>
    private static uint B(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>명시 입력의 원문 DWORD/WORD를 설치한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>제품 판정과 구별한 원본 입력/외부 효과만 소유하는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 원문 번호의 실제 물리 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>좌표 계산기와 공유하는 실제188TYPE다.</summary>
        public OriginalTypeRecord[] Types { get; } = new OriginalTypeRecord[188];
        /// <summary>현재 보호 프레임의 실제4BYTE 코드다.</summary>
        public RiftTypeFrames[] Frames { get; } = new RiftTypeFrames[188];
        /// <summary>부모의 독립 원문 TYPE+44 입력이다.</summary>
        private readonly float[] _ranges = new float[188];
        /// <summary>기존 원문 중심/반경 몸체다.</summary>
        public RawBombTargets Coordinates { get; }
        /// <summary>현재 권한/동맹/역할 전역이다.</summary>
        public BombBlastState State { get; private set; } = new();
        /// <summary>독립 원문에 공급한23개 DWORD다.</summary>
        public uint[] Input { get; private set; } = [];
        /// <summary>실제 효과의 순서와 인자다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>같은 풀/해시/TYPE에 기존 좌표 계산기를 연결한다.</summary>
        public Scene() { Coordinates = new(Pool, new(), Types, _ranges, new() { Boss = 1 }, new()); }
        /// <summary>판정/피해 결과를 계산하지 않고 원문 명시 입력만 설치한다.</summary>
        public void Prepare(string text)
        {
            Input = text.Split(',').Select(N).ToArray(); Assert.Equal(23, Input.Length); Trace.Clear(); State = new(); Array.Clear(_ranges);
            // CPP의 값 초기화는 TYPE 기본 설정을 읽기 전의0 발자국이다.
            for (int i = 0; i < Types.Length; i++) { Types[i] = new() { FootX = 0, FootY = 0 }; Frames[i] = new([]); }
            // 원문과 같이 예약0을 포함한 네 물리 입력을 초기화한다.
            foreach (int sid in Slots) Pool.RawSlot(sid).Clear();
            Span<byte> parent = Pool.RawSlot(50); Put(parent, 0, BlastTable); parent[10] = 168; parent[34] = unchecked((byte)Input[10]); Put(parent, 12, Input[8], 2); Put(parent, 14, Input[14]); Put(parent, 18, Input[15]);
            Span<byte> victim = Pool.RawSlot((ushort)Input[9]); Put(victim, 0, TargetTable); victim[10] = unchecked((byte)Input[1]); victim[11] = unchecked((byte)Input[21]); victim[34] = unchecked((byte)Input[11]); victim[40] = unchecked((byte)Input[4]);
            Put(victim, 14, Input[16]); Put(victim, 18, Input[17]); Put(victim, 36, Input[5]); Put(victim, 26, Input[22]);
            OriginalTypeRecord type = Types[Input[1]]; type.Flags1 = Input[3]; type.Flags2 = Input[2]; type.FootX = unchecked((int)Input[18]); type.FootY = unchecked((int)Input[19]); _ranges[168] = BitConverter.UInt32BitsToSingle(Input[13]);
            List<RiftFrameCode> codes = [];
            // 현재 보호 비트 선택은 제품이 실행하며 네 코드만 입력한다.
            for (int i = 0; i < 4; i++) codes.Add(new(74, 0, (byte)(i + 1), unchecked((byte)(Input[6] ^ (uint)(i * 17)))));
            Frames[Input[1]] = new(codes); State.Boss = Input[7]; State.Alliances[Input[10] * 9 + Input[11]] = Input[12];
        }
        /// <summary>효과 인자를 원문 DWORD 폭과 순서로만 기록한다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(name + string.Concat(values.Select(value => ":" + U(value))));
        /// <summary>독립 원문에 선언한 큰 가상 효과/재진입만 공급한다.</summary>
        public BombBlastHooks Hooks() => new()
        {
            // 일반 반경은 실제 기존 helper가 계산하며 재진입 입력만 별도로 공급한다.
            Radius = (parent, table) =>
            {
                Assert.Equal(50, parent); Assert.Equal(BlastTable, table); int target = (ushort)Input[9];
                if (Input[20] < 1 || Input[20] > 4) return Coordinates.DefaultRadius(parent);
                Event("radius-override", 50);
                if (Input[20] == 1) { Put(Pool.RawSlot(target), 14, B(200)); Put(Pool.RawSlot(target), 18, B(200)); }
                if (Input[20] == 2) Put(Pool.RawSlot(target), 0, AlternateTable);
                if (Input[20] == 3) State.Boss = 0;
                if (Input[20] == 4) { Pool.RawSlot(target)[10] = 71; Types[70].FootX = 8; }
                return 3;
            },
            // 제품이 전달한 현재 대상 표/피해/owner/부모와 선언된 변경만 기록한다.
            Damage = (target, table, amount, owner, parent) =>
            {
                Assert.True(table == TargetTable || table == AlternateTable); Event(table == TargetTable ? "damage" : "damage-alt", (uint)target, unchecked((uint)amount), owner, (uint)parent);
                if (Input[20] == 5) { Put(Pool.RawSlot(target), 14, B(200)); Put(Pool.RawSlot(target), 18, B(200)); }
                if (Input[20] == 6) Pool.RawSlot(parent)[34] = 3;
                if (Input[20] == 7) Put(Pool.RawSlot(target), 0, AlternateTable);
                if (Input[20] == 8) { Pool.RawSlot(target)[11] = 2; Put(Pool.RawSlot(target), 26, 1); }
            },
            // 삭제의 현재 표와 정확한 두 flags를 기록한다.
            Destroy = (target, table, flags) =>
            {
                Assert.True(table == TargetTable || table == AlternateTable); Event(table == TargetTable ? "destroy" : "destroy-alt", (uint)target, flags);
                if (Input[20] == 9) { Put(Pool.RawSlot(target), 14, B(200)); Put(Pool.RawSlot(target), 18, B(200)); }
                if (Input[20] == 10) Put(Pool.RawSlot(target), 0, AlternateTable);
            },
            // 피해 전 캡처 중심을 기록하며 이동 뒤 좌표로 기대값을 계산하지 않는다.
            Ground = (x, y) => { Event("ground", B(x), B(y)); if (Input[20] == 11) Pool.RawSlot((ushort)Input[9])[40] = 1; },
            Edge = (target, x, y) => Event("edge", (uint)target, B(x), B(y)),
        };
        /// <summary>예약0번도 제외하지 않고 전체 네 슬롯을 원문 순서로 읽는다.</summary>
        public string Raws() => string.Join(',', Slots.Select(sid => Convert.ToHexStringLower(Pool.Slot(sid))));
    }
    /// <summary>기존2082행/별도64행의 반환·효과·전체 raw·현재 권한/발자국을 두 정밀도와 대조한다.</summary>
    [Fact]
    public void Native2146InputsMatchBothPrecisions()
    {
        var scene = new Scene(); int count = 0;
        // 독립 동결된 두 원문 파일을 그대로 소비한다.
        foreach (string name in new[] { "bomb-blast-x86.tsv", "bomb-blast-dais-x86.tsv" })
        {
            // 자격/직접 효과/합성은 원문 operation으로만 선택한다.
            foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", name)))
            {
                if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(11, row.Length); scene.Prepare(row[0]);
                var body = new RawBombBlast(scene.Pool, scene.Types, scene.Frames, scene.Coordinates, scene.State, scene.Hooks()); int target = (ushort)scene.Input[9]; uint result = 0;
                if (scene.Input[0] == 0) result = body.MayTarget(target) ? 1u : 0;
                else if (scene.Input[0] == 1) body.Apply(50, target);
                else { result = body.MayTarget(target) ? 1u : 0; if (result != 0) body.Apply(50, target); }
                string[] actual = [U(result), scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace), scene.Raws(), U(scene.State.Boss), scene.Types[70].FootX.ToString(CultureInfo.InvariantCulture)];
                // 원문의 다섯 결과를 두 x87 정밀도 각각과 대조한다.
                for (int field = 0; field < actual.Length; field++) { Assert.Equal(row[1 + field], actual[field]); Assert.Equal(row[1 + field], row[6 + field]); }
                count++;
            }
        }
        Assert.Equal(2146, count);
    }
    /// <summary>QA 제외의 자연 생략과 선택된 누락/잘못된 프레임·owner·다른 풀 연결을 확인한다.</summary>
    [Fact]
    public void SelectedEffectsAndPhysicalBoundsStayExplicit()
    {
        var scene = new Scene(); string first = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-blast-x86.tsv")).First(line => line.Length != 0 && line[0] != '#'); scene.Prepare(first.Split('\t')[0]);
        var body = new RawBombBlast(scene.Pool, scene.Types, scene.Frames, scene.Coordinates, scene.State, new()); Assert.Same(scene.Pool, body.Pool); Assert.True(body.Handles(50)); Assert.False(body.Handles(60)); body.Apply(50, 51);
        Assert.Throws<InvalidOperationException>(() => body.Apply(50, 60)); scene.Types[70].Flags2 = 4; Put(scene.Pool.RawSlot(60), 36, 9); Assert.Throws<ArgumentOutOfRangeException>(() => body.MayTarget(60));
        scene.Pool.RawSlot(60)[10] = 158; scene.Pool.RawSlot(60)[34] = 255; Assert.Throws<ArgumentOutOfRangeException>(() => body.Apply(50, 60));
        Assert.Throws<ArgumentException>(() => new RawBombBlast(new(24000), scene.Types, scene.Frames, scene.Coordinates, scene.State, new()));
    }
    /// <summary>반경 효과 뒤 현재 권한을 다시 읽고 반대인 독립 기본값으로 대신하지 않는다.</summary>
    [Fact]
    public void NativeCurrentAuthorityIsReadAfterRadiusEffect()
    {
        var scene = new Scene(); uint[] input = new uint[23]; input[1] = 70; input[2] = 4; input[8] = 65535; input[9] = 51; input[10] = 1; input[11] = 2; input[14] = B(50); input[15] = B(60); input[16] = B(70); input[17] = B(60); scene.Prepare(string.Join(',', input)); uint current = 0, next = 1; scene.State.Boss = 0; scene.State.CurrentBoss = () => current; BombBlastHooks hooks = scene.Hooks(); hooks.Radius = (_, _) => { current = next; return 0; }; var body = new RawBombBlast(scene.Pool, scene.Types, scene.Frames, scene.Coordinates, scene.State, hooks);
        body.Apply(50, 51); Assert.Single(scene.Trace); Assert.StartsWith("edge:", scene.Trace[0]); scene.Trace.Clear(); scene.State.Boss = 1; next = 0; body.Apply(50, 51); Assert.Empty(scene.Trace);
    }
    /// <summary>특별 TYPE는 현재 전체 DWORD로 비교하고 낮은BYTE만 같은 다른 역할을 허용하지 않는다.</summary>
    [Fact]
    public void NativeCurrentSpecialRoleKeepsFullDword()
    {
        var scene = new Scene(); uint[] input = new uint[23]; input[1] = 150; input[9] = 51; scene.Prepare(string.Join(',', input)); uint current = 150; scene.State.CurrentGrowingRainBlockerType = () => current; var body = new RawBombBlast(scene.Pool, scene.Types, scene.Frames, scene.Coordinates, scene.State, new()); Assert.True(body.MayTarget(51)); current = 0x1000096; Assert.False(body.MayTarget(51));
    }
}
