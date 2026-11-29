using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 실제 Editor factory의 현재 Template 재조회와 자료 혼합/미준비·수명 거부를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>별도 callback World 대신 실제 Native Object·네 자식·지형/Graph 조립을 사용한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 실제 자산과 엄격한 원문 진단을 사용해 지형/군집을 준비한다. 적재/시계/난수는 진행하지 않는다.</summary>
    private static void PrepareEditorWorldTerrain(HostSession session, IReadOnlyList<OriginalTypeRecord> types, ClientSurfaceGlobals surface)
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        session.TerrainDiagnostics.Context = reason => throw new IOException($"실제 Editor context 진단:{reason}");
        session.TerrainDiagnostics.Stamp = reason => throw new IOException($"실제 Editor stamp 진단:{reason}");
        session.BuildTerrainBinding(types, session.TerrainDiagnostics, new()
        {
            SetResidenceOwner = session.SetFortObjectOwner,
            Assertion = reason => throw new IOException($"실제 Editor 섬 진단:{reason}"),
        });
        session.BuildFarmPlacementDevices(types, MissionFortLoad.LoadTypeDefinitions(startup.Files), surface.Storage.Shapes);
    }

    /// <summary>factory는 읽기/생성/난수를 실행하지 않고 적재 직전 바뀐 실제 manager의120BYTE를 읽는다.</summary>
    [Fact]
    public void ExistingEditorFactoryReadsCurrentNativeTerritoryWithoutLoadingWorld()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); PrepareEditorWorldTerrain(session, types, surface);
            session.Templates.Install(1, RealFort("thewarbegins"), "actual-editor.fort");
            var objects = session.BuildEditorFortObjects(surface); var resources = new ClientStateResources();
            var children = session.BuildExistingFortChildren(objects.Objects, resources.FortBadges, resources.FortTypeConversion,
                () => throw new IOException("Territory 중 SP 갱신 금지"), () => throw new IOException("Territory 중 랭크 갱신 금지"));
            uint random = session.Game.State(), crt = session.Crt.State();
            var parent = session.BuildExistingEditorWorld(surface, objects, children);
            session.Templates.SerializationGlobals.LoadingDepth = 23;
            byte[] expected = Enumerable.Range(0, 120).Select(index => unchecked((byte)(index * 7))).ToArray();
            session.Templates.WriteSection(session.Templates.CreateSection(1, "Territory"), expected);
            byte[] actual = new byte[120]; parent.ReadTerritory(1, actual);
            Assert.Equal(expected, actual); Assert.Equal(23u, surface.Storage.LoadingDepth);
            Assert.Equal(random, session.Game.State()); Assert.Equal(crt, session.Crt.State());
            Assert.False(session.EditorWorldLoading); Assert.False(session.EditorWorldLoaded); Assert.False(session.NativeLoaded);
            session.ReleasePlayerRecordViews();
            Assert.Throws<InvalidOperationException>(() => parent.ReadTerritory(1, actual));
            Assert.Throws<InvalidOperationException>(() => session.BuildExistingEditorWorld(surface, objects, children));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>같은 Pool이어도 다른 Object의 네 자식과 미준비 지형은 World 시작 전에 거부한다.</summary>
    [Fact]
    public void ExistingEditorFactoryRejectsDifferentObjectChildrenAndUnpreparedTerrain()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); var objects = session.BuildEditorFortObjects(surface); var otherObjects = session.BuildEditorFortObjects(surface);
            var resources = new ClientStateResources();
            var children = session.BuildExistingFortChildren(objects.Objects, resources.FortBadges, resources.FortTypeConversion, null, null);
            Assert.Contains("Object", Assert.Throws<ArgumentException>(() => session.BuildExistingEditorWorld(surface, otherObjects, children)).Message);
            Assert.Contains("지형 바인딩", Assert.Throws<InvalidOperationException>(() => session.BuildExistingEditorWorld(surface, objects, children)).Message);
            Assert.Throws<ArgumentNullException>(() => session.BuildExistingEditorWorld(surface, null!, children));
            session.BridgeState.Mission = true;
            Assert.Contains("일반 Fort 모드", Assert.Throws<InvalidOperationException>(() => session.BuildExistingEditorWorld(surface, objects, children)).Message);
            Assert.False(session.EditorWorldLoading); Assert.False(session.EditorWorldLoaded); Assert.False(session.NativeLoaded);
            Assert.Equal(0u, surface.Storage.LoadingDepth);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
