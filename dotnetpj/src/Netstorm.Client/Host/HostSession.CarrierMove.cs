// 고정 0x40 운반체 이동 수신을 같은 실제 풀/TYPE/fort에 연결한다.
using Netstorm.Core.Original;
namespace Netstorm.Client.Host;

// 0x40 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE로 만든 실제 이동 본체다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private RawCarrierMove? _worldCarrierMove;
    /// <summary>같은 현재 요청 헤더다. 송신 효과가 변경할 수 있다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private CarrierMoveState? _worldCarrierMoveState;

    /// <summary>실제 선택/경로/후보/전송이 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildCarrierMoveWorldDevices(IReadOnlyList<OriginalTypeRecord> types, CarrierMoveState state, CarrierMoveHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "이동 장치 설치의 Player 뷰가 반납됨");
        if (_worldCarrierMove is not null) throw new InvalidOperationException("이동 수신 장치 중복 연결");
        _worldCarrierMove = new RawCarrierMove(Pool, types, () => OwnerMode.Fort, state, hooks);
        _worldCarrierMoveState = state;
    }

    /// <summary>같은 실제 본체로 고정 0x40 수신을 실행한다.</summary>
    public void ReceiveWorldCarrierMove(uint sender, ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "이동 수신의 Player 뷰가 반납됨");
        RawCarrierMove body = _worldCarrierMove ?? throw new InvalidOperationException("이동 수신 장치 미연결");
        body.Receive(sender, packet.Span);
    }

    /// <summary>같은 실제 본체로 이동을 요청한다.</summary>
    public void RequestWorldCarrierMove(int parent, RawPathPoint destination, uint sacrifice)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "이동 요청의 Player 뷰가 반납됨");
        RawCarrierMove body = _worldCarrierMove ?? throw new InvalidOperationException("이동 수신 장치 미연결");
        body.Request(new Sid(unchecked((ushort)parent)), destination, sacrifice);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 이동 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseCarrierMoveWorld() { _worldCarrierMove = null; _worldCarrierMoveState = null; }

    /// <summary>같은 실제 선택·경로·수송으로 이동 수신 장치를 제품 미션에 한 번 연결한다. 송신은 호출 시점에 조회한다.</summary>
    /// <param name="types">같은 실제 10.78 TYPE 표다.</param>
    /// <remarks>2026-12-16 R6 나머지 조각의 운반체 이동 제품 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp ConnectMotion의 이동 send 호출 시점 조회(CP1467)와 원문 428570 수신·427340 요청 순서다. 수신 0x40은 고정 패킷에서, 요청은 AI·사용자 이동에서 같은 본체로 실행한다. 운동·경로·희생은 같은 실제 사제 월드·경로·Dais 정기·희생 요청에 잇는다.</remarks>
    public void BuildProductCarrierMoveWorldDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        RequireWorldEffectLifetime();
        if (_worldCarrierMove is not null) throw new InvalidOperationException("이동 수신 장치 중복 연결");
        // 같은 실제 전제 장치가 먼저 설치돼 있어야 한다. 없으면 여기서 명시 실패한다.
        _ = PriestWorld;
        _ = PathCarrierArrival;
        _ = AiCarrierTarget;
        _ = AiSacrificeRequest;
        _ = SessionDaisRegular;
        _ = PathStarter;
        RawPlayerPlacementAnchor anchor = FixedPacketNeed(_motionAnchor);
        RawPathCleanup cleanup = FixedPacketNeed(_pathCleanup);
        var state = new CarrierMoveState();
        BuildCarrierMoveWorldDevices(types, state, new CarrierMoveHooks
        {
            Selected = () => { RequireCarrierMoveWorld(); return new Sid(unchecked((ushort)Gameplay.Selection.Selected.Value)); },
            Select = (sid, force, activate) => { RequireCarrierMoveWorld(); SelectViaActiveSelection(sid, force, activate); },
            Assertion = code => throw new InvalidOperationException($"원본 운반 이동 진단 {code}"),
            Connected = (first, second) => { RequireCarrierMoveWorld(); return anchor.GraphAt(first.X, first.Y) == anchor.GraphAt(second.X, second.Y); },
            Movement = type => { RequireCarrierMoveWorld(); return PriestWorld.MovementProcessType(type); },
            Path = (sid, movement) => { RequireCarrierMoveWorld(); _ = movement; return CurrentPathRuntime(unchecked((int)sid.Value)); },
            Send = (target, packet) => { RequireCarrierMoveWorld(); _ = Connections.Registry.SendMutableNative(target, packet, Gameplay.PlayerRecords.Records, _surfaceStorage!.AssertDisplay); },
            Regular = (sid, ev) => { RequireCarrierMoveWorld(); return PlayerProcesses.FindEvent(unchecked((int)sid.Value), ev) is not null; },
            Candidate = (sid, point) => { RequireCarrierMoveWorld(); var found = PathCarrierArrival.PickupCandidate(unchecked((int)sid.Value), point.X, point.Y); return (new Sid(unchecked((ushort)found.Sid)), found.Special); },
            ReturnPlace = point => { RequireCarrierMoveWorld(); return new Sid(unchecked((ushort)cleanup.ReturnPlaceAt(point.X, point.Y, 0))); },
            Target = (parent, target) => { RequireCarrierMoveWorld(); _ = AiCarrierTarget.StartTarget(parent, target, 0, 0); },
            GenusAt = (point, genus) => { RequireCarrierMoveWorld(); return new Sid(unchecked((ushort)PathGenusAt(point.X, point.Y, genus))); },
            Geyser = (parent, geyser) => { RequireCarrierMoveWorld(); ulong started = AiCarrierTarget.GoGeyser(parent, geyser); if (started == 0) return null; return CurrentPathRuntime(unchecked((int)parent.Value)); },
            AltarAllowed = (altar, parent) => { RequireCarrierMoveWorld(); return SessionDaisRegular.CanBridge(altar.Value, parent.Value); },
            Sacrifice = (parent, altar) => { RequireCarrierMoveWorld(); AiSacrificeRequest.Begin(parent, altar); },
            Start = request => { RequireCarrierMoveWorld(); RawPathProcess? started = StartCarrierPath(request); return started?.Runtime; },
        });
    }

    /// <summary>준비 전이나 반납 뒤 보관된 본체가 실제 이동에 다시 진입하지 못하게 한다.</summary>
    private void RequireCarrierMoveWorld()
    {
        RequireWorldEffectLifetime(); if (_worldCarrierMove is null) throw new InvalidOperationException("이동 수신 장치 미설치");
    }
}
