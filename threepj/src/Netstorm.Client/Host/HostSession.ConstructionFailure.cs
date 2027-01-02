using Netstorm.Core.Original;

// 실제 고정2fh 취소가 같은 Client 물리와 전체 가상 삭제를 사용하도록 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Native 건설 실패 수신의 짧은 세션 대여와 현재 Client 선택이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 장기 건설 물리 뷰를 선택하는 실제 Client owner다.</summary>
    private ClientConstructionGlobals? _worldConstructionFailureOwner;
    /// <summary>같은 장기 물리와 현재 역할을 사용하는 예측 조각 정리 본체다.</summary>
    private RawConstructionClear? _worldConstructionClear;
    /// <summary>반납 전 준비 여부만 읽으며 현재 게임값은 조회하지 않는다.</summary>
    public bool ConstructionFailureWorldReady => _worldConstructionFailureOwner is not null;
    /// <summary>현재 역할이 준비된 같은 장기 물리만 공개한다.</summary>
    public ConstructionFailureWorld WorldConstructionFailure { get { RequireConstructionFailureWorld(); return _worldConstructionFailureOwner!.FailureWorld(); } }
    /// <summary>준비된 실제 예측 정리 본체를 빌린다.</summary>
    public RawConstructionClear WorldConstructionClear { get { RequireConstructionFailureWorld(); return _worldConstructionClear!; } }
    /// <summary>기존 Native/건설 owner를 확인하고 실제 취소 뷰를 준비하며 패킷/삭제는 실행하지 않는다.</summary>
    public void BuildConstructionFailureWorldDevices(ClientConstructionGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(owner); RequireWorldEffectLifetime();
        if (_worldConstructionFailureOwner is not null) throw new InvalidOperationException("실제 건설 취소 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("건설 취소의 실제 Native 저장소 미연결");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(owner, _worldGemOwner) || !owner.MatchesRandom(Game) || !ReferenceEquals(owner.PlacementPipeline().Pool, Pool)) throw new ArgumentException("건설 취소의 같은 실제 Client/건설 owner 필요", nameof(owner));
        ConstructionFailureWorld world = owner.FailureWorld();
        var clear = new RawConstructionClear(Pool, world.Hash, world.Types, world.Frames, new()
        {
            SharedAuthority = () => { RequireConstructionFailureWorld(); return Gameplay.Authority.Boss; },
            SharedBridgeTypeRead = () => { RequireConstructionFailureWorld(); return BridgeState.BridgeType; },
            PatternTypesRead = () => { RequireConstructionFailureWorld(); return owner.FailureWorld().PatternTypes; },
            DecoderDiagnostics = world.Diagnostics,
        }, new() { Destroy = (sid, flags) => { RequireConstructionFailureWorld(); _ = storage.DestroyAsset(sid, flags); } });
        _worldConstructionFailureOwner = owner; _worldConstructionClear = clear;
    }
    /// <summary>현재 실제 역할/메모리와 전체 가상10 삭제로 원문 취소 본체를 실행한다.</summary>
    public void ReceiveWorldConstructionReject(ReadOnlyMemory<byte> packet)
    {
        RequireConstructionFailureWorld(); ConstructionFailureWorld world = _worldConstructionFailureOwner!.FailureWorld();
        RawConstructionFailurePackets.ReceiveReject(packet.Span, world, (sid, flags) => { RequireConstructionFailureWorld(); _ = _surfaceStorage!.DestroyAsset(sid, flags); });
    }
    /// <summary>준비 전이나 Host 자식 반납 뒤에는 현재 물리/삭제 선택을 거부한다.</summary>
    private void RequireConstructionFailureWorld()
    {
        RequireWorldEffectLifetime(); if (_worldConstructionFailureOwner is null) throw new InvalidOperationException("실제 건설 취소 미설치");
    }
    /// <summary>Host 자식 정리 뒤 세션 대여만 끊고 Client 장기 물리/역할을 보존한다.</summary>
    private void ReleaseConstructionFailureWorld() { _worldConstructionClear = null; _worldConstructionFailureOwner = null; }
}
