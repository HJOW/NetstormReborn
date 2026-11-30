using Netstorm.Core.Bridges;

// RawSurfaceLifetime.cpp의 장기 BridgeRegular와 같은 현재 세 전역/이웃·공장·삭제를 결합한다.
namespace Netstorm.Core.Original;

/// <summary>World를 새로 대여하지 않는 같은 Native 다리 사건 본체다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>가상 삭제와 다리 Regular가 함께 읽는 장기 디버그/기본 모드다.</summary>
    public BridgeDecayMode NativeDestroyMode { get; set; } = new();
    /// <summary>독립 상태의 기본값과 Native 현재 주소를 구분하는 같은 장기 상태다.</summary>
    private readonly BridgeEventState _nativeBridgeEventState = new();
    /// <summary>현재 Native Pool/역할/이웃·생성·공간을 사용하는 유일한 다리 본체다.</summary>
    private RawBridgeEvents? _nativeBridgeEvents;
    /// <summary>같은 현재 장치를 한 번 결합하며 Pool·Player·난수·모드·World를 초기화하지 않는다.</summary>
    public RawBridgeEvents BridgeRegular()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("장기 다리 Regular의 Native 판본 계약");
        if (_nativeBridgeEvents is null)
        {
            RawSquidNeighbors neighbors = NeighborsExecutor(); BridgeConnectHooks objects = SurfaceObjects();
            var body = new RawBridgeEvents(Pool, _nativeBridgeEventState, new()
            {
                Frames = type => neighbors.Frames(checked((int)type)), FirstNeighbor = neighbors.First,
                NotifySurface = objects.NotifySurface, Create = type => CreateAsset(type, 0), Destroy = (sid, flags) => DestroyAsset(sid, flags),
                SetOwner = (sid, owner) => SetAssetOwner(sid, owner), Pop = (sid, x, y, flags) => PopAsset(sid, x, y, flags),
            });
            body.BindCurrentState(() => Authority().Boss, () => NativeDestroyMode.DebugKeep, () => Links.BridgeType); _nativeBridgeEvents = body;
        }
        return _nativeBridgeEvents;
    }
}
