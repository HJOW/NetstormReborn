// 운반체의 이동 요청 427340·서버 수신 428570을 같은 현재 월드에 복원한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 CarrierMoveHooks, RawCarrierMove 형식이 있다.
namespace Netstorm.Core.Original;

// 운반 이동 모듈을 담는 네임스페이스다. 2026-12-02 H-1f1b21b2에서 추가됐다.

// 현재 선택/경로/후보는 같은 실제 모듈을 빌리고 요청에서 서버를 직접 실행하지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class CarrierMoveHooks
{
    /// <summary>4d5430의 현재 선택 번호다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid>? Selected { get; set; }
    /// <summary>4d5c90(0,0,1)의 실제 선택 해제다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<uint, uint, uint>? Select { get; set; }
    /// <summary>Carrier.cpp 571 진단 뒤 현재 genus를 다시 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>488340의 같은 현재 지면 연결 검사다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<RawPathPoint, RawPathPoint, bool>? Connected { get; set; }
    /// <summary>488fe0(type,0,0)의 실제 현재 경로 TYPE다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<uint, uint>? Movement { get; set; }
    /// <summary>4b1a90→4ae2d0의 같은 현재 종속/Host 경로다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid, uint, RawPathRuntime?>? Path { get; set; }
    /// <summary>4e2dc0(9,packet)의 실제 송신이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<int, byte[]>? Send { get; set; }
    /// <summary>4afb40의 현재 Regular/Shared 사건 조회다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid, uint, bool>? Regular { get; set; }
    /// <summary>426900의 실제 포획 후보다. bool은 수신 분기에서 읽지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid, RawPathPoint, (Sid Sid, bool Flag)>? Candidate { get; set; }
    /// <summary>263a0(x,y,0)의 같은 실제 지점 조회다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<RawPathPoint, Sid>? ReturnPlace { get; set; }
    /// <summary>4894e0(parent,target,0,0)의 실제 접근점/경로 시작이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, Sid>? Target { get; set; }
    /// <summary>4b2070의 첫 현재 genus 객체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<RawPathPoint, uint, Sid>? GenusAt { get; set; }
    /// <summary>427600의 실제 간헐천 경로다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid, Sid, RawPathRuntime?>? Geyser { get; set; }
    /// <summary>4498e0(altar,carrier)의 실제 희생 조건이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<Sid, Sid, bool>? AltarAllowed { get; set; }
    /// <summary>494eb0의 실제 의식 시작이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, Sid>? Sacrifice { get; set; }
    /// <summary>489080의 같은 현재 생성/BFS/Host 시작이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<RawPathStartRequest, RawPathRuntime?>? Start { get; set; }
}

// 호출자의 packet은 외부 효과 뒤 원문 위치에서 다시 읽는다. 소유권/정지 관문을 생략하지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class RawCarrierMove
{
    /// <summary>같은 실제 운반체의 물리 50바이트 저장소다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 188 TYPE 표다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>594fb8의 현재 fort 모드이며 5c85a4 에디터와 구별한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly Func<bool> _fort;
    /// <summary>현재 요청 헤더이며 송신 효과가 변경할 수 있다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly CarrierMoveState _state;
    /// <summary>도달한 실제 하위가 빠지면 그 위치에서 오류를 보인다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly CarrierMoveHooks _hooks;

    /// <summary>PATCH 10.78의 현재 참조와 188 TYPE를 빌린다.</summary>
    public RawCarrierMove(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, Func<bool> fort, CarrierMoveState state, CarrierMoveHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(fort); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount)
            throw new ArgumentException("운반체 이동 판본/TYPE 오류", nameof(types));
        _pool = pool; _types = types; _fort = fort; _state = state; _hooks = hooks;
    }

    /// <summary>같은 세션의 단일 풀이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>효과 전후 TYPE를 캐시하지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private uint Genus(Sid parent)
    {
        byte kind = _pool.Slot(parent.Value)[10];
        if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "운반체 이동 현재 TYPE 범위");
        return _types[kind].Flags2;
    }

    /// <summary>선택 해제는 carrier/연결 관문보다 먼저 실행된다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public void Request(Sid parent, RawPathPoint destination, uint sacrifice)
    {
        if (Need(_hooks.Selected)() == parent) Need(_hooks.Select)(0, 0, 1);
        if ((Genus(parent) & 0x30000u) == 0) Need(_hooks.Assertion)(0x571);
        if ((Genus(parent) & 0x30000u) == 0) return;
        if ((Genus(parent) & 0x20000u) == 0)
        {
            ReadOnlySpan<byte> raw = _pool.Slot(parent.Value);
            RawPathPoint source = new(BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(14, 4))), BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(18, 4))));
            if (!Need(_hooks.Connected)(source, destination)) return;
        }
        uint movement = Need(_hooks.Movement)(_pool.Slot(parent.Value)[10]);
        RawPathRuntime? path = Need(_hooks.Path)(parent, movement);
        if (path is not null)
        {
            ReadOnlyMemory<byte> bytes = path.Bytes;
            if (BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span.Slice(0x186dc, 4))) == destination.X
                && BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span.Slice(0x186e0, 4))) == destination.Y) return;
        }
        byte[] packet = new byte[18];
        CarrierMoveCommand.Write(_state.Request, parent, destination, sacrifice, packet);
        Need(_hooks.Send)(9, packet);
    }

    /// <summary>실제 40h 수신의 분기·현재 읽기 순서다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public void Receive(uint owner, ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 18) throw new ArgumentOutOfRangeException(nameof(packet), "운반체 이동 packet 물리 길이 부족");
        ushort parentWord = BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2));
        Sid parent = new(parentWord);
        if ((_pool.Slot(parent.Value)[11] & 3u) != 0) return;
        if ((Genus(parent) & 0x30000u) == 0) return;
        if (Need(_hooks.Regular)(parent, 0x5105u)) return;
        if (_pool.Slot(parent.Value)[34] != owner && !_fort()) return;
        if (Need(_hooks.Regular)(new Sid(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2))), 0x493u)) return;
        RawPathPoint point = new(BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(packet.Slice(6, 4))), BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(packet.Slice(10, 4))));
        var candidate = Need(_hooks.Candidate)(parent, point);
        if (candidate.Sid.Value == 0)
        {
            Sid place = Need(_hooks.ReturnPlace)(point);
            if (place.Value != 0) { Need(_hooks.Target)(new Sid(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2))), place); return; }
            Sid geyser = Need(_hooks.GenusAt)(point, 0x10000000u);
            if (geyser.Value != 0) { RawPathRuntime? path = Need(_hooks.Geyser)(parent, geyser); if (path is not null) { path.SetTargets(geyser.Value, 0); return; } }
            else
            {
                Sid altar = Need(_hooks.GenusAt)(point, 0x400000u);
                if (altar.Value != 0 && (Genus(parent) & 0x200000u) != 0 && Need(_hooks.AltarAllowed)(altar, new Sid(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2)))) && packet[14] != 0)
                {
                    Need(_hooks.Sacrifice)(new Sid(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(4, 2))), altar); return;
                }
            }
        }
        RawPathRuntime? started = Need(_hooks.Start)(new RawPathStartRequest(parentWord, point, 0, 0, 0, 0, 1));
        if (started is not null) { started.MoveAwayDepth = 0; started.SetTargets(0, 0); }
    }

    /// <summary>선택된 실제 하위 누락을 성공으로 바꾸지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private static T Need<T>(T? hook) where T : class => hook ?? throw new InvalidOperationException("운반체 이동의 실제 하위 미연결");
}
