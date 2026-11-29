using Netstorm.Core.Original;

// 기존 Editor의 같은 실제 모듈을 일반 Fort World 부모에 결선한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignWorldRuntime의 기존 Fort factory를 현재 Session의 장기 자료로 조립한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Native Surface·Editor Object·네 자식을 확인하고 실제 Territory/지형/Graph 부모를 만든다. 생성 자체는 적재를 실행하지 않는다.</summary>
    public RawFortWorldLoad BuildExistingEditorWorld(ClientSurfaceGlobals surface, HostEditorFortObjects objects, HostExistingFortChildren children)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(objects); ArgumentNullException.ThrowIfNull(children);
        if (!ReferenceEquals(surface.Storage, _surfaceStorage) || !ReferenceEquals(surface.Gameplay, Gameplay)
            || !ReferenceEquals(surface.Kernel, Kernel) || !surface.Storage.UsesNativeTransmissionDevices()
            || !ReferenceEquals(objects.Owner, this) || !ReferenceEquals(children.Owner, this)
            || !ReferenceEquals(children.ObjectLoader, objects.Objects))
            throw new ArgumentException("기존 Editor World의 같은 실제 Surface/Session/Object/자식 필요");
        if (!OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge || BridgeState.Battle || BridgeState.Mission
            || !objects.State.Fort || objects.State.Mission || !objects.State.Special || !objects.State.ChaffMode)
            throw new InvalidOperationException("기존 Editor World의 실제 일반 Fort 모드 필요");
        var terrain = TerrainBinding ?? throw new InvalidOperationException("기존 Editor World 실제 지형 바인딩 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("기존 Editor World 현재 TYPE 미연결");
        if (!ReferenceEquals(types, surface.Storage.Types) || !ReferenceEquals(terrain.Islands.Pool(), Pool))
            throw new InvalidOperationException("기존 Editor World 실제 지형/TYPE 물리 불일치");
        if (_farmSingle is null || _farmCluster is null || _terrainFactory is null)
            throw new InvalidOperationException("기존 Editor World 실제 생성/단일·군집 배치 미연결");
        FortWorldLoadHooks hooks = children.Bind(new()
        {
            TemplatePresent = owner => { RequireEditorFileLifetime(); return EditorTemplateManager(owner) != 0; },
            Territory = owner => { RequireEditorFileLifetime(); return Templates.SelectTerritory(owner); },
            CurrentTemplate = owner => { RequireEditorFileLifetime(); return Templates.Template(owner); },
            Assertion = reason => throw new InvalidOperationException($"Editor World 원문 Territory 진단:{reason}"),
            BuilderAssertion = reason => throw new InvalidOperationException($"Editor World 원문 Builder 진단:{reason}"),
            LoadingDepthChanged = SetWorldLoadingDepth,
            Generate = (builder, region) => terrain.GenerateOriginal(builder.Owner, builder.Bounds, region, Game, TerrainCrt,
                BuildTerrainStampHooks(types), (area, selected, quantity) => PlaceFarm(area, selected, quantity)),
            // 신규 Fort의0046e630은 별도 실제 population 결선 전까지 선택 위치에서 실패한다. 기존 파일은 이 분기를 선택하지 않는다.
            PopulateIsland = (_, _) => throw new InvalidOperationException("Editor 새 Fort의 실제 섬 population 부모 미연결"),
            RebuildGraph = surface.Storage.GraphExecutor().Rebuild,
            DecoderDiagnostics = TerrainDiagnostics.DecoderDiagnostics,
        });
        return new(Pool, World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType,
            () => MissionPlayer.TemplateOwner, () => TerrainGlobals.NoRegion,
            () => { RequireEditorFileLifetime(); return _islandLoadingDepth.Value; }, value => _islandLoadingDepth.Value = value, hooks);
    }
}
