using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 실제 네 해시를 포함한 독립 PE300입력의 전체 기하/순서/출력/현재 raw를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 대상 검색의 실제 탐색과 현재 타입/헤더 재진입을 확인한다.</summary>
public sealed class RawBombTargetsTests
{
    /// <summary>원본 실행기의 실제 가상 표다.</summary>
    private const uint BombTable = 0x502370;
    /// <summary>독립 원문 입력의 교체 가상 표다.</summary>
    private const uint AlternateTable = 0x20000800;
    /// <summary>예약/클라이언트/서버 번호 대역의 원문 입력이다.</summary>
    private static readonly int[] TargetIds = [1, 4, 5, 14999, 15000, 15001, 15002, 15003, 15004, 15005, 15006, 15007];
    /// <summary>원문에 공급한 후보 좌표이며 기대 선택 결과가 아니다.</summary>
    private static readonly (float X, float Y)[] Positions = [(50.75f, 52.5f), (51, 53), (51.5f, 53), (52, 53), (54.5f, 53), (54.500003814697266f, 53), (53.5f, 55), (47.5f, 53), (50.75f, 48), (57, 53), (52, 55), (51, 52)];
    /// <summary>경계 장면에서 쓰는 명시 좌표다.</summary>
    private static readonly (float X, float Y)[] EdgePositions = [(1.5f, 1.5f), (255, 255), (1, 255), (255, 1)];
    /// <summary>원문 입력의 후보 상태다.</summary>
    private static readonly byte[] States = [0, 1, 2, 4, 8, 0, 0, 0, 0, 0, 0, 0];
    /// <summary>원문 입력의 후보 추가 비트다.</summary>
    private static readonly byte[] Extras = [0, 0, 0, 0, 0, 1, 8, 16, 32, 0, 1, 0];
    /// <summary>네 실제 공간 해시의 단계별 칸 크기 입력이다.</summary>
    private static readonly int[] Scales = [1, 2, 4, 16];
    /// <summary>부호 없는 원문 DWORD를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 unsigned 문자열 형식으로 비트를 기록한다.</summary>
    private static string U(uint value) => value.ToString(CultureInfo.InvariantCulture);
    /// <summary>float의 실제 저장 비트다.</summary>
    private static uint B(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>물리 슬롯의 지정 DWORD/WORD를 쓴다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>독립 원문 입력/외부 파생 효과만 가진 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제50BYTE 물리 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재 네 단계 머리 배열이다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재 후보의 발자국과 실제 부모 반경이다.</summary>
        public OriginalTypeRecord[] Types { get; } = new OriginalTypeRecord[188];
        /// <summary>독립 생성자의 원문 반경 입력이다.</summary>
        public float[] Ranges { get; } = new float[188];
        /// <summary>현재 권한 전역이다.</summary>
        public BombTargetState State { get; } = new();
        /// <summary>원문100DWORD의 전체 출력이다.</summary>
        public uint[] Storage { get; } = new uint[100];
        /// <summary>자격 효과 뒤 다시 읽는 현재 출력 헤더다.</summary>
        public BombTargetList Output { get; }
        /// <summary>기본 반경 helper를 호출할 현재 실제 본체다.</summary>
        public RawBombTargets? Active;
        /// <summary>원본에 공급한 열 DWORD다.</summary>
        private uint[] _input = [];
        /// <summary>현재 자격/진단의 실제 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>첫 자격 재진입 효과를 식별한다.</summary>
        private uint _queries;
        /// <summary>출력 헤더가 같은 실제 버퍼를 빌리게 한다.</summary>
        public Scene() { Output = new(Storage); }
        /// <summary>기대 결과를 계산하지 않고 원문 객체 입력과 해시 삽입 순서만 설치한다.</summary>
        private void Object(int index)
        {
            uint scene = _input[0]; int sid = TargetIds[index]; Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); Put(raw, 0, BombTable);
            raw[10] = (byte)(70 + index); raw[11] = scene == 2 ? States[index] : (byte)0; raw[40] = scene == 2 || scene == 3 ? Extras[index] : (byte)0;
            (float x, float y) = scene == 4 && index < 4 ? EdgePositions[index] : Positions[index]; Put(raw, 14, B(x)); Put(raw, 18, B(y));
            Types[70 + index].FootX = scene == 1 ? index % 4 + 1 : 1; Types[70 + index].FootY = scene == 1 ? index % 3 + 1 : 1;
            int level = index % 4, scale = Scales[level]; ref ushort head = ref Hash.Cell(level, (int)x / scale, (int)y / scale); Put(raw, 4, head, 2); head = (ushort)sid;
        }
        /// <summary>선택/거리/출력 기대값 없이 원본의 명시 입력만 준비한다.</summary>
        public void Prepare(string text)
        {
            _input = text.Split(',').Select(N).ToArray(); Assert.Equal(10, _input.Length); Trace.Clear(); _queries = 0; Hash.Reset(); Array.Clear(Ranges);
            // 원문처럼 매 입력마다 현재 TYPE의 내용을 초기화한다.
            for (int i = 0; i < Types.Length; i++) Types[i] = new();
            State.Boss = _input[1]; Output.Storage = Storage; Output.Capacity = unchecked((int)_input[5]); Output.Count = unchecked((int)_input[6]);
            // 원문 입력의 등록 순서만 바꿔 실제 버킷 체인을 구성한다.
            for (int i = 0; i < TargetIds.Length; i++) Object(_input[9] != 0 ? TargetIds.Length - 1 - i : i);
            Span<byte> raw = Pool.RawSlot(50); raw.Clear(); Put(raw, 0, BombTable); raw[10] = 168; Put(raw, 14, _input[3]); Put(raw, 18, _input[4]); Ranges[168] = BitConverter.UInt32BitsToSingle(_input[2]); Types[168].Range = Ranges[168];
            // 미사용 출력 영역도 원문과 같은 표식으로 비교한다.
            for (int i = 0; i < Storage.Length; i++) Storage[i] = 0x11110000u + (uint)i;
        }
        /// <summary>독립 원문에 선언한 파생 자격/재진입만 공급한다.</summary>
        public BombTargetHooks Hooks() => new()
        {
            Radius = (parent, table) => { Assert.True(table == BombTable || table == AlternateTable); return (Active ?? throw new InvalidOperationException("검사 본체 미설치")).DefaultRadius(parent); },
            Eligible = (parent, table, candidate) =>
            {
                Assert.Equal(50, parent); Assert.True(table == BombTable || table == AlternateTable); Trace.Add((table == BombTable ? "eligible:" : "eligible-alt:") + U((uint)candidate));
                if (++_queries == 1)
                {
                    if (_input[8] == 1) Put(Pool.RawSlot(parent), 0, AlternateTable);
                    if (_input[8] == 2) Pool.RawSlot(15003)[40] = 1;
                    if (_input[8] == 3) Put(Pool.RawSlot(15003), 14, B(200));
                    if (_input[8] == 4) Put(Pool.RawSlot(candidate), 4, 0, 2);
                    if (_input[8] == 5) { Put(Pool.RawSlot(parent), 14, B(200)); Put(Pool.RawSlot(parent), 18, B(200)); }
                    if (_input[8] == 6) Output.Capacity = 0;
                    if (_input[8] == 7) Output.Count = Output.Capacity;
                    if (_input[8] == 8) Types[77].FootX = 8;
                }
                return _input[7] == 1 || (_input[7] == 2 && candidate % 2 == 0);
            },
            Assertion = line => Trace.Add("assert:" + U(line)),
        };
        /// <summary>실제13슬롯을 원문 관측 순서로 읽는다.</summary>
        public string Raws() => Convert.ToHexStringLower(Pool.Slot(50)) + string.Concat(TargetIds.Select(sid => "," + Convert.ToHexStringLower(Pool.Slot(sid))));
        /// <summary>기대 선택 목록을 재계산하지 않고 실제 배열400BYTE를 기록한다.</summary>
        public string ArrayHex()
        {
            byte[] bytes = new byte[400];
            // 원문 전체 출력의 현재 DWORD를 순서대로 기록한다.
            for (int i = 0; i < Storage.Length; i++) Put(bytes, 4 * i, Storage[i]);
            return Convert.ToHexStringLower(bytes);
        }
    }
    /// <summary>원문 중심2/정수반경/영역4의 저장 비트를 기록한다.</summary>
    private static string Geometry(BombTargetGeometry geometry) => string.Join(',', new uint[] { B(geometry.Center.X), B(geometry.Center.Y), unchecked((uint)geometry.Radius), B(geometry.Area.Left), B(geometry.Area.Top), B(geometry.Area.Right), B(geometry.Area.Bottom) }.Select(U));

    /// <summary>실제 해시/기하를 실행해 두 정밀도와 독립/현재 TYPE 모드 모두를 대조한다.</summary>
    [Fact]
    public void Native300InputsMatchBothPrecisionsAndTypeModes()
    {
        var scene = new Scene(); int rows = 0;
        // 기존 원본15열의 기대값은 수정하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-targets-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(15, row.Length);
            // 명시 사거리 표와 실제 현재 TYPE+44가 같은 본체를 사용하는지 확인한다.
            foreach (bool current in new[] { false, true })
            {
                scene.Prepare(row[0]); scene.Active = current ? new(scene.Pool, scene.Hash, scene.Types, scene.State, scene.Hooks()) : new(scene.Pool, scene.Hash, scene.Types, scene.Ranges, scene.State, scene.Hooks());
                BombTargetGeometry geometry = scene.Active.Find(50, scene.Output);
                string[] actual = [Geometry(geometry), scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace), scene.ArrayHex(), U(unchecked((uint)scene.Output.Capacity)), U(unchecked((uint)scene.Output.Count)), scene.Raws(), U((uint)scene.Types[77].FootX)];
                // 기하/효과/전체 배열/현재 헤더/전체 raw/발자국을 각각 비교한다.
                for (int field = 0; field < actual.Length; field++) { Assert.Equal(row[1 + field], actual[field]); Assert.Equal(row[1 + field], row[8 + field]); }
            }
            rows++;
        }
        Assert.Equal(300, rows);
    }

    /// <summary>미도달 자격은 생략하고 선택된 누락/실제 버퍼 밖 쓰기는 거부한다.</summary>
    [Fact]
    public void SelectedHooksAndPhysicalOutputBoundsArePreserved()
    {
        var scene = new Scene(); scene.Prepare("0,1,1084227584,1112211456,1112670208,100,0,1,0,0");
        var missing = new RawBombTargets(scene.Pool, scene.Hash, scene.Types, scene.State, new()); Assert.Same(scene.Pool, missing.Pool); Assert.Throws<InvalidOperationException>(() => missing.Find(50, scene.Output));
        var hooks = new BombTargetHooks { Radius = (_, _) => 5 }; var selected = new RawBombTargets(scene.Pool, scene.Hash, scene.Types, scene.State, hooks);
        Assert.Throws<InvalidOperationException>(() => selected.Find(50, scene.Output)); scene.Hash.Reset(); Assert.Equal(5, selected.Find(50, scene.Output).Radius);
        scene.Prepare("0,1,1084227584,1112211456,1112670208,100,0,1,0,0"); hooks.Eligible = (_, _, _) => true;
        Assert.Throws<ArgumentOutOfRangeException>(() => selected.Find(50, new(Memory<uint>.Empty, 100)));
        Assert.Throws<ArgumentOutOfRangeException>(() => selected.Find(50, new(scene.Storage, 1, -1)));
    }

    /// <summary>실제 현재 권한/TYPE 반경과 자격 뒤 현재 메모리를 읽으며 캡처 중심은 보존한다.</summary>
    [Fact]
    public void LiveTypeAndCurrentStorageKeepCapturedGeometry()
    {
        var scene = new Scene(); scene.Prepare("0,1,1084227584,1112211456,1112670208,100,0,1,0,0");
        bool boss = false; int radiusCalls = 0; var hooks = scene.Hooks(); var state = new BombTargetState { Boss = 1, CurrentBoss = () => boss };
        hooks.Assertion = line => { Assert.Equal(0x130u, line); throw new IOException("권한" ); };
        var body = new RawBombTargets(scene.Pool, scene.Hash, scene.Types, state, hooks); scene.Active = body;
        hooks.Radius = (parent, _) => { radiusCalls++; int radius = body.DefaultRadius(parent); Put(scene.Pool.RawSlot(parent), 14, B(200)); return radius; };
        Assert.Throws<IOException>(() => body.Find(50, scene.Output)); Assert.Equal(0, radiusCalls); boss = true;
        scene.Types[168].Range = 2147483648f; Assert.Equal(int.MinValue, body.DefaultRadius(50)); scene.Types[168].Range = float.NaN; Assert.Equal(0, body.DefaultRadius(50));
        scene.Types[168].Range = 5; uint[] replacement = new uint[1]; int first = 0;
        hooks.Eligible = (_, _, candidate) => { if (first == 0) { first = candidate; scene.Output.Storage = replacement; scene.Output.Capacity = 1; } return true; };
        BombTargetGeometry result = body.Find(50, scene.Output);
        Assert.Equal((50.5f, 52.5f), result.Center); Assert.Equal(5, result.Radius); Assert.Equal(1, radiusCalls); Assert.Equal(1, scene.Output.Count); Assert.Equal((uint)first, replacement[0]);
        Assert.Equal(0x11110000u, scene.Storage[0]); Assert.Equal(200, BinaryPrimitives.ReadSingleLittleEndian(scene.Pool.Slot(50)[14..]));
    }
}
