// 같은 Native 장기 목록·현재 역할·Host를 자원별 최초 후처리에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>World 없이도 실제 자원 후처리와 현재 전역을 유지하는 장기 저장소다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>같은 목록·공통 부모·예약을 사용하는 공장 본체다.</summary>
    private RawFactoryPostPop? _resourceFactoryPostPop;
    /// <summary>현재 실제 Client 가상80 분배기다. 임의 레벨 상수로 대신하지 않는다.</summary>
    private Func<int, uint>? _factoryPostPopLevel;
    /// <summary>같은 장기 population을 쓰는 Dude 본체다.</summary>
    private RawDudePostPop? _resourceDudePostPop;
    /// <summary>같은 장기 Host의 보호막 접두다.</summary>
    private RawForcefieldPostPop? _resourceForcefieldPostPop;
    /// <summary>현재 보상 선택과 로딩 깊이를 사용하는 buried 본체다.</summary>
    private RawBuriedPostPop? _resourceBuriedPostPop;
    /// <summary>Native 첫 보상 타입 선택이며 선택된 분기에서만 필수다.</summary>
    private Func<uint, uint>? _buriedChoose;

    /// <summary>실제 첫 Client의 가상80 조회기를 첫 공장 구성 전에 연결한다.</summary>
    public void BindFactoryPostPopLevel(Func<int, uint> level)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (!UsesNativeTransmissionDevices() || _factoryPostPopLevel is not null || _resourceFactoryPostPop is not null)
            throw new ArgumentException("공장 후처리의 실제 최초 가상80 장치 계약", nameof(level));
        _factoryPostPopLevel = level;
    }
    /// <summary>같은 장기 권한·목록·현재 TYPE 역할과 실제 예약을 쓰는 공장 본체를 만든다.</summary>
    public RawFactoryPostPop FactoryPostPop()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("공장 후처리의 실제 Native 장치 미연결");
        if (_resourceFactoryPostPop is null)
        {
            _resourceAssetState.SharedAuthority = Authority();
            _resourceAssetState.SharedResidences = SidLists.Residences;
            _resourceAssetState.SharedOutposts = SidLists.Outposts;
            _resourceFactoryPostPop = new(Pool, Hash, Types, Frames, PostPopExecutor(), ResourceCarrierPostPop(), _resourceAssetState, new()
            {
                ReserveRegular = AllocateResourceRegular, AddRegular = ConstructResourceRegular,
                SetFrame = (sid, frame, flags) => FrameExecutor().Set(sid, frame, flags),
                VirtualCount = sid => (_factoryPostPopLevel ?? throw new InvalidOperationException("공장 후처리의 실제 현재 가상80 미연결"))(sid),
                UpdateState = sid => DisplayExecutor().Update(Pool.Slot(sid)),
                RegionOwnership = (x, y) => (_regionChanged ?? throw new InvalidOperationException("공장 후처리의 같은 실제 영역 owner 미연결"))(x, y),
                WarnDuplicate = (_, x, y) => TraceGraph(4, $"WARNING!  Extra workshop destroyed at ({x},{y})\n"),
                Destroy = (sid, flags) => DestroyAsset(sid, flags),
            }, new()
            {
                CurrentFirstTimer = () => GameAux().FirstTimerFactoryTypeBox.Value,
                CurrentSecondTimer = () => GameAux().SecondTimerFactoryTypeBox.Value,
                CurrentFixedFrame = () => GameAux().OutpostTypeBox.Value,
            });
        }
        return _resourceFactoryPostPop;
    }
    /// <summary>같은 population과 현재 Bridge DWORD를 빌리는 최초 Dude 본체다.</summary>
    public RawDudePostPop DudePostPop()
    {
        if (!UsesNativeTransmissionDevices() || Pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("Dude 후처리의 실제 Native PATCH 장치 미연결");
        return _resourceDudePostPop ??= new(Pool, Frames, new() { Population = SidLists.Dudes }, new()
        {
            SetFrame = (sid, frame, flags) => FrameExecutor().Set(sid, frame, flags),
            ValidateBase = (sid, flags) => PostPopExecutor().ValidateBase(sid, flags),
            Base = (sid, flags) => PostPopExecutor().PostPopBase(sid, flags),
            NotifySurface = sid => BuildingExecutor().NotifySurface(sid),
        }, () => Links.BridgeType);
    }
    /// <summary>보호막 두 최초 예약을 같은 실제 확보/구성에 연결한다.</summary>
    public RawForcefieldPostPop ForcefieldPostPop()
    {
        if (!UsesNativeTransmissionDevices() || Pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("보호막 후처리의 실제 Native PATCH 장치 미연결");
        return _resourceForcefieldPostPop ??= new(Pool, new() { ReserveRegular = AllocateResourceRegular, AddRegular = ConstructResourceRegular });
    }
    /// <summary>실제 게임 보상 선택을 최초 buried 구성 전에 연결한다. 보상 사본이나 임의 난수를 만들지 않는다.</summary>
    public void BindBuriedResource(GameRandom random, Func<uint, uint> choose)
    {
        ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(choose);
        if (!UsesNativeTransmissionDevices() || _resourceDevices.Random is null || !ReferenceEquals(random, _resourceDevices.Random()) || _buriedChoose is not null || _resourceBuriedPostPop is not null || _buriedRegular is not null)
            throw new InvalidOperationException("buried의 실제 최초 게임 난수/보상 선택 계약");
        _buriedChoose = choose; _buriedRandom = random;
    }
    /// <summary>실제 직렬화 로딩 owner를 요구하고 선택 시점의 권한/보상/Bridge를 읽는다.</summary>
    public RawBuriedPostPop BuriedPostPop()
    {
        if (!UsesNativeTransmissionDevices() || _serializationGlobals is null) throw new InvalidOperationException("buried 후처리의 실제 Native 로딩 owner 미연결");
        return _resourceBuriedPostPop ??= new(Pool, () => Authority().Boss, () => LoadingDepth, new()
        {
            ChooseType = limit => (_buriedChoose ?? throw new InvalidOperationException("buried의 실제 보상 선택 미연결"))(limit),
            ReserveRegular = AllocateResourceRegular, AddRegular = ConstructResourceRegular,
            ValidateBase = (sid, flags, projection) => PostPopExecutor().ValidateBase(sid, flags, projection),
            Base = (sid, flags) => PostPopExecutor().PostPopBase(sid, flags),
            NotifySurface = sid => BuildingExecutor().NotifySurface(sid),
        }, () => Links.BridgeType);
    }
}
