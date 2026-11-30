using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원본1676입력의 수신 효과/전체10슬롯/패킷/누적과 현재 전역을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 수신의 현재 패킷/TYPE·공유 카운터와 확보 뒤 해제를 확인한다.</summary>
public sealed class RawBombEffectTests
{
    /// <summary>독립 원문 실행기의 실제 부모 가상 표다.</summary>
    private const uint EffectTable = 0x502370;
    /// <summary>재진입의 명시 교체 표다.</summary>
    private const uint AlternateTable = 0x20000800;
    /// <summary>원문이 전체 바이트를 보존한10개 물리 슬롯이다.</summary>
    private static readonly int[] Slots = [0, 50, 51, 52, 60, 61, 62, 63, 64, 65];
    /// <summary>원본의 unsigned DWORD를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 DWORD 문자열 형식이다.</summary>
    private static string U(uint value) => value.ToString(CultureInfo.InvariantCulture);
    /// <summary>원문 물리 DWORD/WORD를 같은 위치에 쓴다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(bytes[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value);
    }
    /// <summary>원본 입력과 선언된 큰 하위 효과만 공급하는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>부모/운반체/대상의 실제50BYTE 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재188TYPE 비용/소리/지연 입력이다.</summary>
        public BombEffectType[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new BombEffectType()).ToArray();
        /// <summary>이번 입력의 현재 전역이다.</summary>
        public BombEffectState State { get; private set; } = new();
        /// <summary>외부 효과가 별명을 통해 바꾸는 호출자 소유 버퍼다.</summary>
        public byte[] Packet { get; } = new byte[22];
        /// <summary>큰 하위의 실제 순서와 DWORD 인자다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>원문에 공급한11개 DWORD다.</summary>
        private uint[] _input = [];
        /// <summary>명시 재진입의 확보 순번이다.</summary>
        private uint _allocations;
        /// <summary>첫 대상 효과를 식별한다.</summary>
        private uint _applied;
        /// <summary>실제 효과와 인자를 원문 형식으로 기록한다.</summary>
        private void Event(string name, params uint[] args) => Trace.Add(name + string.Concat(args.Select(value => ":" + U(value))));
        /// <summary>기대 순회/선택/누적을 계산하지 않고 명시 원문 입력만 설치한다.</summary>
        public void Prepare(string text)
        {
            _input = text.Split(',').Select(N).ToArray(); Assert.Equal(11, _input.Length); Trace.Clear(); _allocations = _applied = 0;
            State = new() { Boss = _input[4], SpentCounter = _input[9] };
            // 원문의10개 슬롯과 상태 패턴만 공급한다.
            foreach (int sid in Slots)
            {
                Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); Put(raw, 0, EffectTable); raw[10] = unchecked((byte)(sid == 50 ? _input[3] : 133));
                raw[11] = unchecked((byte)(sid == 50 ? _input[0] : sid == 0 || sid == 51 || sid == 52 ? _input[1] : _input[6] == 1 && sid % 2 != 0 ? 1u : _input[6] == 2 ? 2u : 0u));
            }
            Put(Pool.RawSlot(50), 12, _input[2], 2);
            // 세 TYPE의 실제 비용 절삭은 본체가 실행한다.
            foreach (int kind in new[] { 117, 118, 168 })
            {
                Types[kind].Cost = kind == _input[3] ? BitConverter.UInt32BitsToSingle(_input[8]) : 33.75f;
                Types[kind].Sound = (uint)(1000 + kind); Types[kind].Delay = kind == 117 ? 9 : kind == 118 ? 11 : 13;
            }
            Packet.AsSpan().Clear(); Packet[0] = 1; Packet[1] = 0x5f; Put(Packet, 2, 22, 2); Put(Packet, 4, 50, 2); Put(Packet, 6, _input[5]);
            // 중복/0번은 원문에 주어진 대상이며 선택 결과가 아니다.
            for (int i = 0; i < 6; i++) Put(Packet, 10 + 2 * i, _input[6] == 3 ? new uint[] { 60, 60, 0, 63, 64, 65 }[i] : (uint)(60 + i), 2);
        }
        /// <summary>제품 흐름과 별개인 원문 큰 하위의 명시 효과만 재생한다.</summary>
        public BombEffectHooks Hooks() => new()
        {
            // 종료 뒤 현재 TYPE/QA가 바뀌는 입력이다.
            StopCast = carrier => { Event("stop-cast", (uint)carrier); if (_input[7] == 1) Pool.RawSlot(50)[10] = 118; if (_input[7] == 11) Put(Pool.RawSlot(50), 12, 52, 2); },
            // 두 확보 경계의 순서와 두 번째 실패만 공급한다.
            Allocate = bytes => { Event("allocate", bytes); return ++_allocations == 1 || _input[10] != 0; },
            // 현재 가상 표로 전달된 대상과 첫 효과의 명시 변경만 기록한다.
            Apply = (parent, table, target) =>
            {
                Assert.Equal(50, parent); Assert.True(table == EffectTable || table == AlternateTable); Event(table == EffectTable ? "apply" : "apply-alt", (uint)parent, (uint)target);
                if (++_applied != 1) return;
                if (_input[7] == 2) Put(Pool.RawSlot(parent), 0, AlternateTable);
                if (_input[7] == 3) { Pool.RawSlot(62)[11] = 2; Pool.RawSlot(target)[11] = 2; }
                if (_input[7] == 4) Put(Packet, 6, 1);
                if (_input[7] == 5) Put(Packet, 6, 5);
                if (_input[7] == 6) State.Boss = 0;
                if (_input[7] == 7) Pool.RawSlot(parent)[10] = 118;
                if (_input[7] == 12) State.SecondType = 168;
            },
            // 기존 대상의 중복/0번/효과 뒤 dead도 받은 순서대로 기록한다.
            Construct = (delay, capacity, targets, kind) =>
            {
                uint[] args = [unchecked((uint)delay), kind, capacity, (uint)targets.Length, .. targets]; Event("construct", args);
                if (_input[7] == 8) Pool.RawSlot(50)[10] = 168; return 1;
            },
            // 원문과 같은 독립 예약 인자 경계다.
            Argument = (first, second) => { Event("schedule-argument", first, second); return 777; },
            // 확보 실패의 객체0도 실제로 전달됐는지 확인한다.
            Attach = (process, kind, argument, first, second) => { Assert.True(process <= 1); Event("attach", process, kind, argument, first, second); },
            // 소리 뒤 현재 삭제 가상 표를 바꾸는 입력이다.
            Sound = (sound, a, b, c, d, e) => { Event("sound", sound, a, b, c, d, e); if (_input[7] == 9) Put(Pool.RawSlot(50), 0, AlternateTable); },
            // 실제 현재 가상 표/flags로 삭제한 인자만 기록한다.
            Destroy = (parent, table, flags) => { Assert.True(table == EffectTable || table == AlternateTable); Event(table == EffectTable ? "destroy" : "destroy-alt", (uint)parent, flags); if (_input[7] == 10) Pool.RawSlot(parent)[11] = 2; },
            // 최초 대상 배열의 해제 횟수다.
            Release = () => Event("release", 1),
        };
        /// <summary>해석/정규화 없이0번을 포함한 실제10슬롯 전체를 원문 순서대로 읽는다.</summary>
        public string Raws() => string.Join(',', Slots.Select(sid => Convert.ToHexStringLower(Pool.Slot(sid))));
    }

    /// <summary>두 정밀도의 동결된 효과/전체 raw/패킷/누적/현재 전역을 대조한다.</summary>
    [Fact]
    public void Native1676InputsMatchBothPrecisions()
    {
        var scene = new Scene(); int count = 0;
        // 독립 원본13열을 기대값 변경 없이 실행한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-effect-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(13, row.Length);
            scene.Prepare(row[0]); var body = new RawBombEffect(scene.Pool, scene.Types, scene.State, scene.Hooks()); body.Receive(scene.Packet);
            string[] actual = [scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace), scene.Raws(), Convert.ToHexStringLower(scene.Packet), U(scene.State.SpentCounter), U(scene.State.Boss), U(scene.State.SecondType)];
            // 원문의 여섯 결과와 두 x87 정밀도를 모두 비교한다.
            for (int field = 0; field < actual.Length; field++) { Assert.Equal(row[1 + field], actual[field]); Assert.Equal(row[1 + field], row[7 + field]); }
            count++;
        }
        Assert.Equal(1676, count);
    }

    /// <summary>dead의 자연 생략·선택된 누락·확보 실패·효과 뒤 경계 예외의 해제를 확인한다.</summary>
    [Fact]
    public void PacketBoundsAndSelectedCleanupArePreserved()
    {
        var scene = new Scene(); scene.Prepare("0,4,51,168,0,3,0,0,1065353216,0,1");
        var empty = new RawBombEffect(scene.Pool, scene.Types, scene.State, new()); Assert.Same(scene.Pool, empty.Pool);
        Assert.Throws<ArgumentException>(() => empty.Receive(scene.Packet.AsSpan(0, 5))); scene.Pool.RawSlot(50)[11] = 2; empty.Receive(scene.Packet.AsSpan(0, 6));
        scene.Pool.RawSlot(50)[11] = 0; Assert.Throws<ArgumentException>(() => empty.Receive(scene.Packet.AsSpan(0, 6)));
        Put(scene.Packet, 6, 7); Assert.Throws<ArgumentException>(() => empty.Receive(scene.Packet)); Put(scene.Packet, 6, uint.MaxValue); Assert.Throws<ArgumentException>(() => empty.Receive(scene.Packet));
        Put(scene.Packet, 6, 3); int releases = 0; var hooks = new BombEffectHooks { Allocate = _ => false, Release = () => releases++ };
        var body = new RawBombEffect(scene.Pool, scene.Types, scene.State, hooks); Assert.Throws<OutOfMemoryException>(() => body.Receive(scene.Packet)); Assert.Equal(0, releases);
        hooks.Allocate = _ => true; Assert.Throws<InvalidOperationException>(() => body.Receive(scene.Packet)); Assert.Equal(1, releases);
        hooks.Apply = (_, _, _) => Put(scene.Packet, 6, 7); Assert.Throws<ArgumentException>(() => body.Receive(scene.Packet)); Assert.Equal(2, releases);
    }

    /// <summary>시전 종료 뒤 같은 signed 자원 비트와 현재 TYPE를 재조회하고 후속 실패의 누적을 보존한다.</summary>
    [Fact]
    public void SharedResourceBitsAreRequeriedAfterStopCast()
    {
        var owner = new RawGameAuxState(); var scene = new Scene(); scene.Prepare("0,0,51,117,0,0,0,0,1065353216,77,1");
        scene.State.SharedSpentCounter = owner.ResourcePoolBox; scene.Types[118].Cost = 7.75f; owner.ResourcePool = 123;
        var hooks = new BombEffectHooks
        {
            // 실제 공유 DWORD와 현재 부모 종류를 바꾸는 시전 종료다.
            StopCast = carrier => { Assert.Equal(51, carrier); owner.StoreResourcePoolBits(uint.MaxValue); scene.Pool.RawSlot(50)[10] = 118; },
            Allocate = _ => false,
        };
        var body = new RawBombEffect(scene.Pool, scene.Types, scene.State, hooks);
        Assert.Throws<OutOfMemoryException>(() => body.Receive(scene.Packet)); Assert.Equal(6u, owner.ResourcePoolBits()); Assert.Equal(77u, scene.State.SpentCounter);
    }

    /// <summary>new40 이전의 TYPE 참조/종류와 이후 현재 예약 Kernel·음향/삭제 가상 표를 구별한다.</summary>
    [Fact]
    public void DelayedTypeReferencesAndLaterGlobalsKeepTheirReadOrder()
    {
        var scene = new Scene(); scene.Prepare("0,4,51,117,1,0,0,0,1065353216,0,1"); int allocations = 0, releases = 0, attach = 0;
        var hooks = new BombEffectHooks
        {
            // 확보 중 실제 참조 TYPE 지연과 전역 종류를 바꾼다.
            Allocate = bytes => { if (++allocations == 1) { Assert.Equal(0u, bytes); return true; } Assert.Equal(40u, bytes); scene.Types[117].Delay = -7; scene.State.FirstType = 168; return true; },
            // 선택은 확보 이전이지만 실제 지연은 같은 참조에서 확보 뒤 읽는다.
            Construct = (delay, capacity, targets, kind) => { Assert.Equal(-7, delay); Assert.Equal(0u, capacity); Assert.True(targets.IsEmpty); Assert.Equal(1u, kind); scene.Pool.RawSlot(50)[10] = 168; return 4; },
            // 부착은 인자 계산 뒤의 현재 Kernel을 읽는다.
            Argument = (_, _) => { scene.State.ProcessType = 92; return 777; },
            Attach = (process, kind, arg, a, b) => { Assert.Equal(4u, process); Assert.Equal(92u, kind); Assert.Equal(777u, arg); Assert.Equal(0u, a | b); attach++; },
            // 현재 TYPE 음향 뒤의 가상 표를 삭제가 다시 읽는다.
            Sound = (sound, a, b, c, d, e) => { Assert.Equal(1168u, sound); Assert.Equal(0u, a | b | c | e); Assert.Equal(1u, d); Put(scene.Pool.RawSlot(50), 0, AlternateTable); },
            Destroy = (parent, table, flags) => { Assert.Equal(50, parent); Assert.Equal(AlternateTable, table); Assert.Equal(0x100048u, flags); },
            Release = () => releases++,
        };
        new RawBombEffect(scene.Pool, scene.Types, scene.State, hooks).Receive(scene.Packet); Assert.Equal(2, allocations); Assert.Equal(1, attach); Assert.Equal(1, releases);
    }
    /// <summary>현재 비용/권한·효과시간/예약역할과 실제 대여 배열을 각 원문 소비 위치에서 읽는다.</summary>
    [Fact]
    public void CurrentNativeAliasesAndReservedTargetMemoryKeepReadOrder()
    {
        var scene = new Scene(); scene.Prepare("0,0,51,117,0,3,0,0,1065353216,0,1"); uint boss = 0, processType = 57; float cost = 1; int delay = 9, allocations = 0, releases = 0, attached = 0; uint[] memory = [900, 901, 902];
        scene.State.CurrentBoss = () => boss; scene.State.CurrentProcessType = () => processType; scene.Types[117].CurrentCost = () => cost; scene.Types[117].CurrentDelay = () => delay;
        new RawBombEffect(scene.Pool, scene.Types, scene.State, new()
        {
            StopCast = _ => cost = 7.75f, Allocate = bytes => { Assert.Equal(++allocations == 1 ? 12u : 40u, bytes); delay = -7; return true; }, TargetBuffer = () => memory,
            Apply = (_, _, _) => boss = 1,
            Construct = (currentDelay, capacity, members, kind) => { Assert.Equal(-7, currentDelay); Assert.Equal(3u, capacity); Assert.Equal(new uint[] { 60, 61, 62 }, members.ToArray()); memory[0] = 888; Assert.Equal(888u, members[0]); Assert.Equal(1u, kind); return 4; },
            Argument = (_, _) => { processType = 91; return 777; }, Attach = (token, type, parent, a, b) => { Assert.Equal(4u, token); Assert.Equal(91u, type); Assert.Equal(777u, parent); attached++; },
            Sound = (_, _, _, _, _, _) => { }, Destroy = (_, _, _) => { }, Release = () => releases++,
        }).Receive(scene.Packet);
        Assert.Equal(7u, scene.State.SpentCounter); Assert.Equal(1, attached); Assert.Equal(2, allocations); Assert.Equal(1, releases); Assert.Equal(new uint[] { 888, 61, 62 }, memory);
    }
    /// <summary>실제 확보 배열이 최초 용량보다 작으면 효과를 실행하기 전에 같은 예약을 반납한다.</summary>
    [Fact]
    public void ShortReservedTargetMemoryReleasesWithoutApplying()
    {
        var scene = new Scene(); scene.Prepare("0,4,51,168,0,3,0,0,1065353216,0,1"); int releases = 0, applied = 0;
        var body = new RawBombEffect(scene.Pool, scene.Types, scene.State, new() { Allocate = _ => true, TargetBuffer = () => new uint[2], Apply = (_, _, _) => applied++, Release = () => releases++ });
        Assert.Throws<ArgumentException>(() => body.Receive(scene.Packet)); Assert.Equal(0, applied); Assert.Equal(1, releases);
    }
}
