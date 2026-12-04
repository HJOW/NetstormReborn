using Netstorm.Core.Original;

// 기존 Editor의 실제 객체 로더를 같은 장기 직렬화/섬/Factory/내용물에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>전체 World 부모가 함께 보유할 실제 객체 로더와 현재 모드/직렬화 상태다.</summary>
public sealed class HostEditorFortObjects
{
    /// <summary>같은 Pool/Factory/HP/내용물·가상 Pop/삭제를 사용하는 실제 로더다.</summary>
    public RawFortObjectLoad Objects { get; }
    /// <summary>Template의 다섯 DWORD를 직접 빌리며 Editor 모드를 보유하는 같은 상태다.</summary>
    public FortObjectLoadState State { get; }
    /// <summary>다른 Session이 같은 Pool을 빌려도 모듈을 섞지 않도록 실제 생성 owner를 보관한다.</summary>
    internal HostSession Owner { get; }
    /// <summary>현재 Session과 실제 두 참조를 보유하며 적재를 실행하지 않는다.</summary>
    internal HostEditorFortObjects(HostSession owner, RawFortObjectLoad objects, FortObjectLoadState state)
    {
        Owner = owner; Objects = objects; State = state;
    }
}

/// <summary>CPP RawCampaignWorldRuntime의 Editor Object 조립을 기존 완료 몸체로 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 Native Surface와 기존 Editor prefix만 허용한다. 개발용 미션 로더를 재사용하거나 적재 완료를 표시하지 않는다.</summary>
    public HostEditorFortObjects BuildEditorFortObjects(ClientSurfaceGlobals surface)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(surface);
        if (!ReferenceEquals(surface.Storage, _surfaceStorage) || !ReferenceEquals(surface.Gameplay, Gameplay)
            || !ReferenceEquals(surface.Kernel, Kernel) || !surface.Storage.UsesNativeTransmissionDevices())
            throw new ArgumentException("Editor Objects의 같은 실제 Native Surface 필요", nameof(surface));
        if (!OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge || BridgeState.Battle)
            throw new InvalidOperationException("Editor Objects의 실제 Fort prefix 모드 필요");
        var state = new FortObjectLoadState(Templates.SerializationGlobals)
        {
            Special = true, Mission = false, Fort = true, ChaffMode = true,
            SharedFullDeck = () => Gameplay.FullDeckBox.Value,
            SharedFortKeepGenus = () => Gameplay.FortKeepGenus.Value,
        };
        RawFortObjectLoad objects = BuildNativeFortObjectLoader(surface, state);
        // 실제 Editor 준비의 세 모드는 같은 장기 섬/후처리에 쓰며 직렬화 DWORD는 다시 초기화하지 않는다.
        IslandModes.ChaffMode = true; IslandModes.Special = true; IslandModes.Fort = true;
        return new(this, objects, state);
    }

    /// <summary>검증된 Native 모드의 같은 직렬화/Factory/HP/Pop/삭제/내용물/FinishOwner를 연결한다. 모드와 완료 표식은 쓰지 않는다.</summary>
    private RawFortObjectLoad BuildNativeFortObjectLoader(ClientSurfaceGlobals surface, FortObjectLoadState state)
    {
        var types = _terrainPopTypes ?? throw new InvalidOperationException("Editor Objects 현재 TYPE 미연결");
        var factory = _fortFactory ?? throw new InvalidOperationException("Editor Objects 실제 Factory 미연결");
        var contained = _fortContained ?? throw new InvalidOperationException("Editor Objects 실제 ContainedCreate 미연결");
        var building = _fortBuilding ?? throw new InvalidOperationException("Editor Objects 실제 BuildingSpace 미연결");
        if (!ReferenceEquals(types, surface.Storage.Types) || surface.Storage.Frames.Count != types.Count)
            throw new InvalidOperationException("Editor Objects의 실제 TYPE/프레임 물리 불일치");
        var reward = surface.Storage.Reward();
        var counts = new NativeFortSaveVirtual(surface);
        var islands = BuildIslands(new()
        {
            SetResidenceOwner = SetFortObjectOwner,
            Assertion = reason => throw new InvalidOperationException($"Editor Objects 원문 섬 진단:{reason}"),
        });
        var finish = new RawFortFinishOwner(Pool, types, IslandResidences, IslandModes, new()
        {
            RegionBounds = islands.Bounds, WallSeconds = surface.WallSeconds,
            Place = (random, request) => (_farmSingle ?? throw new InvalidOperationException("Editor FinishOwner 실제 단일 배치 미연결")).Place(random, request),
            InvalidType = () => throw new InvalidOperationException("Editor FinishOwner 원문 TYPE 진단"),
        });
        finish.BindPlayerRecords(PlayerRecords);
        var hooks = new FortObjectLoadHooks
        {
            NotifySurface = building.NotifySurface, SetState = SetFortObjectLevel, SetOwner = SetFortObjectOwner,
            VirtualCount = sid => unchecked((int)counts.Level(unchecked((uint)sid))),
            Pop = PopWorldObject, Destroy = DestroyWorldObject,
            ChunkRegion = (x, y) => unchecked((sbyte)World.At(x, y).Island),
            TerritoryAllowed = (region, owner, section) => islands.Matches(region, unchecked((int)owner), section),
            LoadingDepthChanged = SetWorldLoadingDepth,
        };
        RawFortFinishOwner.MakeFortFinishOwnerHooks(Pool, finish, hooks);
        RawFortObjectLoad.MakeFortObjectLoadHooks(Pool, factory, reward, contained, hooks);
        var objects = new RawFortObjectLoad(Pool, surface.Storage.Hash, types, surface.Storage.Frames, Game, state, hooks);
        return objects;
    }
}
