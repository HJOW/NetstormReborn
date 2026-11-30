using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원문1420입력의 네 계열 반환/효과·전체 슬롯/현재 전역·게임 난수를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 계열별 죽음/QA·HP 캡처와 현재 Native 전역 조회를 확인한다.</summary>
public sealed class RawBombStrikeTests
{
    /// <summary>원본 실행기의 네 실제 가상 표 순서다.</summary>
    private static readonly uint[] Tables = [0x502908, 0x5029d0, 0x502aa8, 0x502b70];
    /// <summary>원본 대상 가상 표다.</summary>
    private const uint TargetTable = 0x501dd0;
    /// <summary>명시 재진입의 교체 표다.</summary>
    private const uint AlternateTable = 0x20000800;
    /// <summary>전체 raw를 동결한 다섯 물리 슬롯이다.</summary>
    private static readonly int[] Slots = [0, 50, 51, 60, 70];
    /// <summary>원문의 음수 표기도 stoul과 같은 하위DWORD 비트로 읽는다.</summary>
    private static uint N(string value) => unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>동일한 DWORD 문자열 표현이다.</summary>
    private static string U(uint value) => value.ToString(CultureInfo.InvariantCulture);
    /// <summary>float 저장 비트를 정규화 없이 읽는다.</summary>
    private static uint B(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>원문 지정 DWORD/WORD를 물리 입력에 쓴다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(bytes[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value);
    }
    /// <summary>제품 분기를 계산하지 않고 독립 원문의 물리 입력/큰 하위 변경만 공급한다.</summary>
    private sealed class Scene
    {
        /// <summary>부모/대상/QA/생성물의 실제50BYTE 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재 자격/발자국의188TYPE다.</summary>
        public OriginalTypeRecord[] Types { get; } = new OriginalTypeRecord[188];
        /// <summary>제품이 직접 소비하는 같은 게임 난수다.</summary>
        public GameRandom Random { get; } = new();
        /// <summary>외부 효과가 바꿀 수 있는 현재 전역이다.</summary>
        public BombStrikeState State { get; private set; } = new();
        /// <summary>원문에 공급한20개 DWORD다.</summary>
        public uint[] Input { get; private set; } = [];
        /// <summary>큰 효과의 순서와 인자 기록이다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>두 투영이 다른 결과를 주는 명시 입력 카운터다.</summary>
        private int _projects;
        /// <summary>현재 입력만 설치하며 자격/효과/난수의 기대값을 계산하지 않는다.</summary>
        public void Prepare(string text)
        {
            Input = text.Split(',').Select(N).ToArray(); Assert.Equal(20, Input.Length); Trace.Clear(); State = new(); _projects = 0;
            // 원문 값 초기화는 TYPE 기본 설정 전의0 발자국이다.
            for (int i = 0; i < Types.Length; i++) Types[i] = new() { FootX = 0, FootY = 0 };
            // 관측한 전체 물리 슬롯을 원문처럼 초기화한다.
            foreach (int sid in Slots) Pool.RawSlot(sid).Clear();
            Span<byte> parent = Pool.RawSlot(50); Put(parent, 0, Tables[Input[1]]); parent[10] = 168; parent[34] = unchecked((byte)Input[9]); Put(parent, 12, Input[7], 2); Put(parent, 14, Input[14]); Put(parent, 18, Input[15]);
            // QA 생존 조회도 동일한 원문 raw를 읽게 한다.
            foreach (int sid in new[] { 51, 60 }) { Put(Pool.RawSlot(sid), 0, TargetTable); Pool.RawSlot(sid)[10] = 70; }
            Span<byte> raw = Pool.RawSlot((ushort)Input[8]); raw.Clear(); Put(raw, 0, TargetTable); raw[10] = unchecked((byte)Input[2]); raw[11] = unchecked((byte)Input[6]); raw[40] = unchecked((byte)Input[5]); Put(raw, 14, Input[16]); Put(raw, 18, Input[17]); Put(raw, 26, Input[10]); Put(Pool.RawSlot(70), 0, TargetTable);
            OriginalTypeRecord type = Types[Input[2]]; type.Flags1 = Input[4]; type.Flags2 = Input[3]; type.FootX = unchecked((int)Input[18]); type.FootY = unchecked((int)Input[19]); Types[168].FootX = 1; Types[168].FootY = 3;
            State.Boss = Input[11]; Random.SetState(Input[12]);
        }
        /// <summary>부호 있는 점 좌표도 전체DWORD로 기록한다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(name + string.Concat(values.Select(value => ":" + U(value))));
        /// <summary>독립 원문에 선언한 큰 효과/재진입만 공급한다.</summary>
        public BombStrikeHooks Hooks() => new()
        {
            // 생성 뒤 현재 대상 종류/위치/표/owner를 다시 읽는지 확인한다.
            Create = (kind, flags) =>
            {
                Event("create", kind, flags); int target = (ushort)Input[8];
                if (Input[13] == 1) Pool.RawSlot(target)[10] = 138;
                if (Input[13] == 2) { Put(Pool.RawSlot(target), 14, B(200)); Put(Pool.RawSlot(target), 18, B(201)); }
                if (Input[13] == 3) { Pool.RawSlot(50)[34] = 3; Put(Pool.RawSlot(target), 0, AlternateTable); }
                return 70;
            },
            // 현재 새 객체의 실제 표와 캡처된 Pop 인자만 기록한다.
            Pop = (created, table, x, y, flags) =>
            {
                Assert.Equal(70, created); Assert.Equal(TargetTable, table); Event("pop", (uint)created, B(x), B(y), flags); int target = (ushort)Input[8];
                if (Input[13] == 4) { Put(Pool.RawSlot(target), 14, B(200)); Put(Pool.RawSlot(target), 18, B(201)); }
                if (Input[13] == 5) { Pool.RawSlot(target)[10] = 138; State.Boss = 0; }
                if (Input[13] == 6) { Pool.RawSlot(target)[10] = 70; Put(Pool.RawSlot(target), 0, AlternateTable); Pool.RawSlot(50)[34] = 4; }
            },
            // 음향 뒤 바뀐 상태와 QA/owner를 공급한다.
            Sound = (x, y) => { Event("sound", B(x), B(y), 0); if (Input[13] == 7) Pool.RawSlot((ushort)Input[8])[11] = 2; if (Input[13] == 8) { Put(Pool.RawSlot(50), 12, 0, 2); Pool.RawSlot(50)[34] = 6; } },
            // 큰 피해의 명시 HP 감김/재진입만 재생하며 피해 판정은 제품에 맡긴다.
            Damage = (target, table, amount, owner, parent) =>
            {
                Assert.Equal(50, parent); Assert.Equal(Input[8], (uint)target); Assert.True(table == TargetTable || table == AlternateTable); Event(table == TargetTable ? "damage" : "damage-alt", (uint)target, unchecked((uint)amount), owner, (uint)parent);
                Put(Pool.RawSlot(target), 26, unchecked(BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(target)[26..]) - (uint)amount));
                if (Input[13] == 9) Put(Pool.RawSlot(target), 26, 1000000);
                if (Input[13] == 10) { Pool.RawSlot(parent)[34] = 7; Put(Pool.RawSlot(target), 0, AlternateTable); }
                if (Input[13] == 11) { Pool.RawSlot(target)[11] = 2; Put(Pool.RawSlot(target), 26, 0); }
                if (Input[13] == 12) Put(Pool.RawSlot(parent), 12, (uint)target, 2);
            },
            // 특별 대상의 현재 표/정확한 삭제 flags다.
            Destroy = (target, table, flags) => { Assert.True(table == TargetTable || table == AlternateTable); Event(table == TargetTable ? "destroy" : "destroy-alt", (uint)target, flags); },
            // 빔 뒤에는 이전에 통과한 dead/QA 관문을 다시 적용하지 않는다.
            Beam = (source, target) => { Event("beam", (uint)source, (uint)target); if (Input[13] == 13) { Pool.RawSlot(target)[11] = 2; Put(Pool.RawSlot(50), 12, (uint)target, 2); } },
            // 두 호출의 다른 점과 대상 이동으로 캡처 위치/선택을 구별한다.
            Project = (x, y) => { Event("project", B(x), B(y)); _projects++; if (Input[13] == 15) { Put(Pool.RawSlot((ushort)Input[8]), 14, B(200)); Put(Pool.RawSlot((ushort)Input[8]), 18, B(201)); } return (17 + 2 * _projects, -23 - 2 * _projects); },
            // 첫 점 y0·둘째 투영/수명5와 이후 현재 부모 중심을 확인한다.
            Column = (target, from, to, life) => { Event("column", (uint)target, unchecked((uint)from.X), unchecked((uint)from.Y), unchecked((uint)to.X), unchecked((uint)to.Y), B(life)); if (Input[13] == 14) { Put(Pool.RawSlot(50), 14, B(200)); Put(Pool.RawSlot(50), 18, B(201)); } },
        };
        /// <summary>주변 미작성 BYTE도 포함해 다섯 슬롯을 원문 순서로 읽는다.</summary>
        public string Raws() => string.Join(',', Slots.Select(sid => Convert.ToHexStringLower(Pool.Slot(sid))));
    }
    /// <summary>독립 원문1420행의 반환/효과/전체 raw/난수/권한이 두 정밀도와 각각 일치한다.</summary>
    [Fact]
    public void Native1420InputsMatchBothPrecisions()
    {
        var scene = new Scene(); int rows = 0;
        // 원문 동결11열을 제품 출력으로 재생성하지 않고 대조한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-strike-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(11, row.Length); scene.Prepare(row[0]); var body = new RawBombStrike(scene.Pool, scene.Types, scene.Random, scene.State, scene.Hooks()); int target = (ushort)scene.Input[8]; uint result = 0;
            if (scene.Input[0] == 0) result = body.MayTarget(50, target); else if (scene.Input[0] == 1) body.Apply(50, target); else { result = body.MayTarget(50, target); if (result != 0) body.Apply(50, target); }
            string[] actual = [U(result), scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace), scene.Raws(), U(scene.Random.State()), U(scene.State.Boss)];
            // 원문의 다섯 결과를 두 x87 정밀도 각각과 대조한다.
            for (int i = 0; i < actual.Length; i++) { Assert.Equal(row[i + 1], actual[i]); Assert.Equal(row[i + 6], actual[i]); }
            rows++;
        }
        Assert.Equal(1420, rows);
    }
    /// <summary>QA 자연 생략/계열별 dead 차이·선택 누락/난수 접두와 다른 표 거부를 유지한다.</summary>
    [Fact]
    public void LazyEffectsAndDifferentDeathGatesStayExplicit()
    {
        var scene = new Scene(); scene.Prepare("1,0,70,2097152,16,0,0,60,60,1,1000,1,0,0,1112211456,1112670208,1112932352,1112801280,1,3");
        var body = new RawBombStrike(scene.Pool, scene.Types, scene.Random, scene.State, new()); Assert.Same(scene.Pool, body.Pool); body.Apply(50, 60); Assert.Equal(0u, scene.Random.State());
        Put(scene.Pool.RawSlot(50), 12, 51, 2); Assert.Throws<InvalidOperationException>(() => body.Apply(50, 60)); Put(scene.Pool.RawSlot(50), 0, Tables[1]); scene.Pool.RawSlot(60)[11] = 2;
        body.Apply(50, 60); Assert.Equal(0u, scene.Random.State()); Put(scene.Pool.RawSlot(50), 0, Tables[3]); scene.Random.SetState(1); Assert.Throws<InvalidOperationException>(() => body.Apply(50, 60)); Assert.NotEqual(0u, scene.Random.State());
        Put(scene.Pool.RawSlot(50), 0, 0x502370); Assert.False(body.Handles(50)); Assert.Throws<ArgumentException>(() => body.MayTarget(50, 60));
    }
    /// <summary>실제 Native 전역 조회는 생성/Pop 뒤와 반복의 각 생성 위치에서 실행한다.</summary>
    [Fact]
    public void CurrentGlobalReadersFollowOriginalEffectPositions()
    {
        var scene = new Scene(); scene.Prepare("1,0,70,2097152,16,0,0,51,60,1,1000,1,55,0,1112211456,1112670208,1112932352,1112801280,1,3");
        uint boss = 1, special = 138, first = 175; List<string> order = [];
        scene.State.CurrentFirstEffectType = () => { order.Add("first"); return first; }; scene.State.CurrentSpecialType = () => { order.Add("special"); return special; }; scene.State.CurrentBoss = () => { order.Add("boss"); return boss; };
        var hooks = scene.Hooks(); hooks.Create = (kind, flags) => { Assert.Equal(175u, kind); Assert.Equal(2u, flags); order.Add("create"); return 70; };
        hooks.Pop = (_, _, _, _, _) => { order.Add("pop"); special = 70; boss = 0; };
        hooks.Damage = (_, _, _, _, _) => throw new InvalidOperationException("현재 특별 대상을 일반 피해로 처리하면 안 됨"); hooks.Destroy = (_, _, _) => throw new InvalidOperationException("현재 권한0의 특별 삭제 금지");
        new RawBombStrike(scene.Pool, scene.Types, scene.Random, scene.State, hooks).Apply(50, 60); Assert.Equal(new[] { "first", "create", "pop", "special", "boss" }, order);
        scene.Prepare("1,3,70,2097152,16,0,0,51,60,1,1000000,1,55,0,1112211456,1112670208,1112932352,1112801280,1,3"); uint hail = 178; int reads = 0, creates = 0; hooks = scene.Hooks();
        scene.State.CurrentHailEffectType = () => { reads++; return hail; }; hooks.Create = (kind, flags) => { Assert.Equal(hail, kind); Assert.Equal(2u, flags); hail++; creates++; return 70; };
        new RawBombStrike(scene.Pool, scene.Types, scene.Random, scene.State, hooks).Apply(50, 60); Assert.True(creates > 1); Assert.Equal(creates, reads);
    }
}
