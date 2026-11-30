using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 PE741입력의 두 x87 정밀도와 현재 TYPE reader/부분 실패를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원본 시간·패킷·전체 raw를 기대값 계산 없이 검증한다.</summary>
public sealed class RawBombRegularTests
{
    /// <summary>fixture의 원문 DWORD를 부호 변환 없이 읽는다.</summary>
    private static uint N(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>같은 실제 부모50과 원문 입력/큰 하위 효과만 소유하는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>10.78의 실제50BYTE 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>같은188TYPE의 독립 입력이다.</summary>
        public BombRegularType[] Types { get; } = new BombRegularType[188];
        /// <summary>효과가 바꾸는 실제 현재 권한/소유자/헤더다.</summary>
        public BombRegularState State { get; } = new();
        /// <summary>원문 실행기에 공급된13개 DWORD다.</summary>
        private uint[] _input = [];
        /// <summary>현재 하위 호출 순서와 인자다.</summary>
        private readonly List<string> _events = [];
        /// <summary>실제 부모의 현재 전체 raw다.</summary>
        public Span<byte> Raw => Pool.RawSlot(50);
        /// <summary>원문 현재 호출 기록이다.</summary>
        public string Trace => _events.Count == 0 ? "-" : string.Join(';', _events);
        /// <summary>동결된 원문 입력만 설치하며 기대 시간/패킷/반환을 계산하지 않는다.</summary>
        public void Prepare(string input)
        {
            _input = input.Split(',').Select(N).ToArray(); Assert.Equal(13, _input.Length); _events.Clear(); Raw.Clear();
            Raw[10] = 168; Raw[11] = unchecked((byte)_input[6]); BinaryPrimitives.WriteUInt16LittleEndian(Raw[12..], unchecked((ushort)_input[4]));
            Types[168] = new(unchecked((int)_input[12]), unchecked((int)_input[3])); Types[169] = new(99, 1);
            State.Boss = _input[5]; State.LocalOwner = _input[11]; State.Effect = new(0x5f, unchecked((byte)_input[9]), unchecked((ushort)_input[10]));
        }
        /// <summary>원본 DWORD 폭의 실제 효과 인자를 기록한다.</summary>
        private void Event(string name, params uint[] values) => _events.Add(name + string.Concat(values.Select(value => ":" + value.ToString(CultureInfo.InvariantCulture))));
        /// <summary>입력 event/count/payload 그대로 제품 본체를 실행한다.</summary>
        public uint Run(bool currentType)
        {
            var hooks = Hooks(); var body = currentType ? new RawBombRegular(Pool, State, hooks, type => Types[(int)type]) : new RawBombRegular(Pool, Types, State, hooks);
            Assert.Same(Pool, body.Pool);
            return BitConverter.SingleToUInt32Bits(body.Handle(50, _input[0], _input[1], BitConverter.UInt32BitsToSingle(_input[2])));
        }
        /// <summary>명시 원본 하위 입력/재진입만 공급하고 제품 순서/시간 판단을 복제하지 않는다.</summary>
        public BombRegularHooks Hooks() => new()
        {
            Notice = (sid, code, value) => { Event("notice", (uint)sid, code, value); if (_input[8] == 1) Raw[10] = 169; },
            Frame = (sid, frame, flags) => { Event("frame", (uint)sid, frame, flags); BinaryPrimitives.WriteUInt32LittleEndian(Raw[36..], frame); if (_input[8] == 2) State.Boss = 0; },
            Animate = (sid, step, flags) => { Event("animate", (uint)sid, step, flags); if (_input[8] == 3) Raw[10] = 169; if (_input[8] == 4) State.Boss = 0; },
            Allocate = bytes => { Event("allocate", bytes); return true; },
            Targets = (sid, output) =>
            {
                Event("targets", (uint)sid, (uint)output.Length);
                // 원문 관측 실행기의 명시 입력60..159만 같은 순서로 공급한다.
                for (uint index = 0; index < _input[7]; index++) output[(int)index] = 60 + index;
                if (_input[8] == 5) { State.Effect = State.Effect with { Protocol = 3, Length = 6 }; State.LocalOwner = 513; }
                return _input[7];
            },
            Broadcast = packet =>
            {
                Event("broadcast"); _events[^1] += ":" + Convert.ToHexStringLower(packet.Span);
                if (_input[8] == 6) { State.LocalOwner = 769; BinaryPrimitives.WriteUInt16LittleEndian(packet.Span[10..], 222); }
            },
            Receive = (owner, connection, packet) =>
            {
                Event("receive", owner, connection); _events[^1] += ":" + Convert.ToHexStringLower(packet.Span); if (_input[8] == 7) Raw[11] = 2;
            },
            Release = bytes => { Event("release", bytes); if (_input[8] == 8) Raw[11] = 2; },
        };
    }

    /// <summary>두 x87 원문 결과와 독립/현재TYPE reader 모드가741입력의 반환/호출/전체 raw에서 일치한다.</summary>
    [Fact]
    public void Native741InputsMatchBothPrecisionsAndTypeSources()
    {
        var scene = new Scene(); int rows = 0;
        // 원문7열의 모든 동결 입력을 기대값 수정 없이 검사한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-regular-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(7, row.Length);
            Assert.Equal(row[1], row[4]); Assert.Equal(row[2], row[5]); Assert.Equal(row[3], row[6]);
            // 같은 독립 입력을 두 자료 조회 방식에서 각각 새로 설치한다.
            foreach (bool currentType in new[] { false, true })
            {
                scene.Prepare(row[0]); Assert.Equal(N(row[1]), scene.Run(currentType)); Assert.Equal(row[2], scene.Trace); Assert.Equal(row[3], Convert.ToHexStringLower(scene.Raw));
            }
            rows++;
        }
        Assert.Equal(741, rows);
    }

    /// <summary>미도달 경계는 요구하지 않으며 실제 확보 실패/선택 누락/100개 초과/다른 배열 폭을 정확히 해제한다.</summary>
    [Fact]
    public void LazyBoundariesAndSelectedFailuresPreserveCleanup()
    {
        var scene = new Scene(); scene.Prepare("0,0,1065353216,1,0,0,0,0,0,1,10,1,17");
        var hooks = new BombRegularHooks { Frame = (_, _, _) => { } }; var body = new RawBombRegular(scene.Pool, scene.Types, scene.State, hooks);
        Assert.Equal(1f, body.Handle(50, 0, 0, 1)); scene.State.Boss = 1; scene.Types[168] = new(17, -1);
        Assert.Throws<InvalidOperationException>(() => body.Handle(50, 0, 0, 1));
        hooks.Allocate = _ => false; Assert.Throws<OutOfMemoryException>(() => body.Handle(50, 0, 0, 1));
        int releases = 0; hooks.Allocate = _ => true; hooks.Release = bytes => { Assert.Equal(400u, bytes); releases++; };
        Assert.Throws<InvalidOperationException>(() => body.Handle(50, 0, 0, 1)); Assert.Equal(1, releases);
        hooks.Targets = (_, _) => 101; Assert.Throws<ArgumentOutOfRangeException>(() => body.Handle(50, 0, 0, 1)); Assert.Equal(2, releases);
        hooks.TargetBuffer = () => new uint[99]; Assert.Throws<InvalidOperationException>(() => body.Handle(50, 0, 0, 1)); Assert.Equal(3, releases);
    }

    /// <summary>현재 권한/소유자와 실제 확보 배열을 공유하고 수신 뒤 캡처한 종료 상태를 해제 재진입으로 바꾸지 않는다.</summary>
    [Fact]
    public void LiveOwnersAndBufferKeepReceiveThenCaptureThenReleaseOrder()
    {
        var pool = new RawSidPool(24000); pool.RawSlot(50).Clear(); pool.RawSlot(50)[10] = 168;
        bool boss = false, killOnReceive = true; uint owner = 1; uint[] targets = new uint[100];
        var state = new BombRegularState { Boss = 1, CurrentBoss = () => boss, CurrentLocalOwner = () => owner };
        int receives = 0, releases = 0;
        var hooks = new BombRegularHooks
        {
            Frame = (_, _, _) => { }, Animate = (_, _, _) => { }, Allocate = bytes => bytes == 400, TargetBuffer = () => targets,
            Targets = (_, output) => { Assert.True(output.Overlaps(targets)); output[0] = 0x12345678; return 1; },
            Broadcast = packet => { Assert.Equal(0x5678, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[10..])); owner = 0x12345678; BinaryPrimitives.WriteUInt16LittleEndian(packet.Span[10..], 0x4321); },
            Receive = (actualOwner, connection, packet) =>
            {
                Assert.Equal(0x12345678u, actualOwner); Assert.Equal(0u, connection); Assert.Equal(0x4321, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[10..]));
                receives++; if (killOnReceive) pool.RawSlot(50)[11] = 2;
            },
            Release = _ => { releases++; pool.RawSlot(50)[11] = killOnReceive ? (byte)0 : (byte)2; },
        };
        var body = new RawBombRegular(pool, state, hooks, _ => new(17, 0));
        Assert.Equal(.25f, body.Handle(50, 0, 1, .25f)); Assert.Equal(0, receives);
        boss = true; Assert.Equal(-1f, body.Handle(50, 0, 1, 1)); Assert.Equal(0, pool.Slot(50)[11]);
        killOnReceive = false; Assert.Equal(0f, body.Handle(50, 0, 1, 1)); Assert.Equal(2, pool.Slot(50)[11]); Assert.Equal(2, receives); Assert.Equal(2, releases);
    }
}
