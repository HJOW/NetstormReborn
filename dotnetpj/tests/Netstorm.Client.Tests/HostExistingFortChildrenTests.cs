using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 실제 Client 장부/현재 모드/고정 stream과 같은 Session 자식의 경계를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>Money/Meta 검사에서 선택하지 않는 실제 Objects 모듈의 Pool 정체성만 공급한다.</summary>
internal static class ExistingFortChildrenTestSupport
{
    /// <summary>같은 Pool/TYPE/Frame/난수를 빌리되 미선택 객체 효과가 호출되면 명시 실패한다.</summary>
    public static RawFortObjectLoad Objects(HostSession session, RawSurfaceStorage storage) => new(session.Pool, storage.Hash, storage.Types,
        session.WorldFrames, session.Game, new(), new()
        {
            Create = (_, _) => throw new IOException("미선택 Objects 생성"), NotifySurface = _ => throw new IOException("미선택 표면"),
            SetState = (_, _) => throw new IOException("미선택 상태"), SetOwner = (_, _) => throw new IOException("미선택 소유자"),
            HasHitPoints = _ => throw new IOException("미선택 HP"), MaxHitPoints = _ => throw new IOException("미선택 최대HP"), VirtualCount = _ => throw new IOException("미선택 개수"),
            Pop = (_, _, _, _) => throw new IOException("미선택 Pop"), Destroy = (_, _) => throw new IOException("미선택 파괴"),
            CreateContent = (_, _, _, _, _, _) => throw new IOException("미선택 내용물"), ChunkRegion = (_, _) => throw new IOException("미선택 지역"),
            TerritoryAllowed = (_, _, _) => throw new IOException("미선택 영역"), LoadingDepthChanged = _ => throw new IOException("미선택 Objects 깊이"),
            FinishOwner = _ => throw new IOException("미선택 FinishOwner"),
        });
}

/// <summary>Native의 같은 실제 모드/SP/Player와 Money 자식의 현재 selector를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 Native 보상의 공유 모드·현재 savedGame/known/difficulty와 UI 뒤 editor 변경을 사용한다.</summary>
    [Fact]
    public void ExistingFortMoneyUsesNativeModesCurrentSelectorsAndSharedSp()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        session.Templates.Install(1, RealFort("thewarbegins"), "money-reader.fort");
        session.Templates.WriteSection(session.Templates.CreateSection(1, "Money"), new byte[4]);
        session.OwnerMode.Battle = true; session.OwnerMode.Fort = false; session.WorldGlobals.Editor = 0;
        session.TerrainBookkeeping.LocalOwner = 1; session.MissionPlayer.PlayerKnown = 1; session.BattleOptions[0x0e] = 1;
        // 이번 원시 Player 입력은 owner1/2만 포함하며 미참여자는 원문 bit20으로 제외한다.
        for (int owner = 1; owner < 9; owner++) session.PlayerRecords[owner * 180 + 0x50] = owner <= 2 ? (byte)0 : (byte)0x20;
        int refreshes = 0; var resources = new ClientStateResources();
        var children = session.BuildExistingFortChildren(ExistingFortChildrenTestSupport.Objects(session, surface.Storage), resources.FortBadges, resources.FortTypeConversion,
            () => { refreshes++; Assert.Equal(1u, surface.Storage.LoadingDepthBox.Value); session.WorldGlobals.Editor = 1; },
            () => throw new IOException("Money의 미선택 기술UI"));
        try
        {
            children.LoadMoney(1);
            Assert.Equal(6500f, BitConverter.UInt32BitsToSingle(session.Sp.Get(1))); Assert.Equal(194162f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(1, refreshes);
            uint random = session.Game.State(); session.Gameplay.SavedGameBox.Value = true; session.BattleOptions[0x0e] = 255;
            children.LoadMoney(1); Assert.Equal(random, session.Game.State()); Assert.Equal(1, refreshes);
            session.Gameplay.SavedGameBox.Value = false; session.WorldGlobals.Editor = 0; session.MissionPlayer.PlayerKnown = 0; session.BattleOptions[0x0e] = 2;
            session.PlayerRecords[180 + 0x50] = 0x20; children.LoadMoney(1);
            Assert.Equal(7000f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(1, refreshes); Assert.Equal(0u, surface.Storage.LoadingDepthBox.Value); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}

/// <summary>기존 실제 manager 장면에서 공유 장부/선택 stream·부분 실패를 확인한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>같은 실제 장면의 자식만 만들며 Objects와 SP의 미선택 효과는 거부한다.</summary>
    private static HostExistingFortChildren ExistingChildren(Scene scene, ClientStateResources resources, Action? rank = null, Action? sp = null) =>
        scene.Session.BuildExistingFortChildren(ExistingFortChildrenTestSupport.Objects(scene.Session, scene.Snapshot.Surface.Storage),
            resources.FortBadges, resources.FortTypeConversion, sp, rank);

    /// <summary>실제 Badges 배열의 두 count만 갱신하고 나머지 ASCII/padding을 보존한다. 메모리 뷰는 장부 복사본이 아니다.</summary>
    [Fact]
    public void ExistingFortBadgesUpdateSameLongLivedOwnerWithoutCopy()
    {
        using var scene = new Scene(true); var resources = new ClientStateResources(); byte[] expected = resources.FortBadges.RecordsReadOnly().ToArray();
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "Badges"), new byte[] { 3, 71, 9, 72, 7, 255, 11 });
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(216), 9); BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(220 + 216), 7);
        var children = ExistingChildren(scene, resources); children.LoadBadges(1);
        Assert.Equal(expected, resources.FortBadges.RecordsMemory().ToArray()); Assert.Equal(expected, resources.FortBadges.RecordsReadOnly().ToArray());
        Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>TypeNames가 current를 바꿔도 처음 Technology를 읽고 Contents false 뒤 표 반납/실제 랭크 위치를 계속한다.</summary>
    [Fact]
    public void ExistingFortTechnologyKeepsCapturedStreamAndContinuesAfterContentsFalse()
    {
        using var scene = new Scene(true); FortDeckScene(scene); var resources = new ClientStateResources(); int ranks = 0;
        scene.Snapshot.Surface.Storage.Types[75].Name = "AB";
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(0x4241));
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "Technology"), new byte[] { 1, 1 });
        var children = ExistingChildren(scene, resources, () =>
        {
            ranks++; Assert.Equal(1u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.Equal(0u, resources.FortTypeConversion.Current());
            Assert.Equal("TypeNames", scene.Session.Templates.CurrentSection(1));
        });
        children.LoadTechnology(1);
        Assert.Equal(1, ranks); Assert.Equal(2u, scene.Session.Templates.Technology(1).Position); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
        Assert.Throws<ArgumentOutOfRangeException>(() => resources.FortTypeConversion.Bytes(1)); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>빈 Technology도 부모 조회/랭크를 수행하며 기존 현재표를 앞당겨 반납하지 않는다.</summary>
    [Fact]
    public void EmptyExistingFortTechnologyKeepsCurrentConversionAndRefreshesRank()
    {
        using var scene = new Scene(true); FortDeckScene(scene); var resources = new ClientStateResources(); int ranks = 0;
        uint token = resources.FortTypeConversion.Allocate(255); resources.FortTypeConversion.Current() = token;
        ExistingChildren(scene, resources, () => ranks++).LoadTechnology(1);
        Assert.Equal(1, ranks); Assert.Equal(token, resources.FortTypeConversion.Current()); Assert.Equal(255, resources.FortTypeConversion.Bytes(token).Length);
        Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>고정this/현재 owner는 매 호출 다시 읽고 isMine 실패에서는 stream을 선택하지 않는다.</summary>
    [Fact]
    public void ExistingFortMetaSelectorRereadsOwnerBeforeEachWrapper()
    {
        using var scene = new Scene(true); FortDeckScene(scene); var resources = new ClientStateResources(); int ranks = 0;
        NewFortManagerDevices.CreateNewEditorFortManager(scene.Session.Templates, scene.Workspace.Files, 2, scene.Workspace.Files.ResolvePath("other.fort"), 0);
        var children = ExistingChildren(scene, resources, () => ranks++);
        Assert.Contains("TechnologyNotMine", Assert.Throws<InvalidOperationException>(() => children.LoadTechnology(2)).Message);
        scene.Session.MissionPlayer.TemplateOwner = 2; children.LoadTechnology(2);
        Assert.Equal(1, ranks); Assert.Equal("Technology", scene.Session.Templates.CurrentSection(2)); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
    }

    /// <summary>선택된 랭크 장치 부재는 앞선 읽기/표 반납을 보존하고 깊이만 복구한다.</summary>
    [Fact]
    public void ExistingFortMissingRankKeepsEarlierTechnologyEffects()
    {
        using var scene = new Scene(true); FortDeckScene(scene); var resources = new ClientStateResources();
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(1));
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "Technology"), new byte[] { 0 });
        Assert.Contains("랭크prefix", Assert.Throws<InvalidOperationException>(() => ExistingChildren(scene, resources).LoadTechnology(1)).Message);
        Assert.Equal(0u, resources.FortTypeConversion.Current()); Assert.Equal(1u, scene.Session.Templates.Technology(1).Position);
        Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>선택된 SP 표시가 없으면 이미 지정한 로컬 SP를 보존하고 Money 깊이만 복구한다.</summary>
    [Fact]
    public void ExistingFortMissingSpUiKeepsEarlierLocalSpStore()
    {
        using var scene = new Scene(false); var resources = new ClientStateResources(); scene.Session.RewardState.HalfHealthMode = true;
        scene.Session.TerrainBookkeeping.LocalOwner = 1;
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "Money"), new byte[4]);
        Assert.Contains("표시갱신", Assert.Throws<InvalidOperationException>(() => ExistingChildren(scene, resources).LoadMoney(1)).Message);
        Assert.Equal(5000f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>실제 Contents 생성 부모가0이면 선택된 실패를 유지하고 현재 변환표/커서를 남기며 UI·해제를 실행하지 않는다.</summary>
    [Fact]
    public void ExistingFortContentsFailureKeepsCurrentConversionAndUnwindsDepth()
    {
        using var scene = new Scene(true); FortDeckScene(scene); var resources = new ClientStateResources(); int ranks = 0;
        scene.Snapshot.Surface.Storage.Types[75].Name = "AB"; scene.Snapshot.Surface.Storage.Types[75].Flags1 = 0; scene.Snapshot.Surface.Storage.Types[75].ContentListFlags = 0x20;
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(0x4241));
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "Technology"), new byte[] { 1, 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => ExistingChildren(scene, resources, () => ranks++).LoadTechnology(1));
        Assert.NotEqual(0u, resources.FortTypeConversion.Current()); Assert.Equal(75, resources.FortTypeConversion.Bytes(resources.FortTypeConversion.Current())[0]);
        Assert.Equal(2u, scene.Session.Templates.Technology(1).Position); Assert.Equal(0, ranks);
        Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>바인딩은 실제 지형/Graph/Template 장치를 보존하고 반납 Session/다른 Pool을 효과 전에 거부한다.</summary>
    [Fact]
    public void ExistingFortChildrenPreserveOtherHooksAndRejectForeignOrReleasedLifetime()
    {
        using var scene = new Scene(true); using var other = new Scene(true); var resources = new ClientStateResources(); var children = ExistingChildren(scene, resources);
        Action<bool> graph = _ => throw new IOException("미선택 Graph"); var original = new FortWorldLoadHooks { RebuildGraph = graph };
        FortWorldLoadHooks bound = children.Bind(original); Assert.NotSame(original, bound); Assert.Same(graph, bound.RebuildGraph); Assert.Null(original.Money);
        Assert.Throws<ArgumentException>(() => scene.Session.BuildExistingFortChildren(ExistingFortChildrenTestSupport.Objects(other.Session, other.Snapshot.Surface.Storage), resources.FortBadges, resources.FortTypeConversion, null, null));
        scene.Session.ReleasePlayerRecordViews(); Assert.Throws<InvalidOperationException>(() => bound.Badges!(null!, 1));
        Assert.Equal(0u, resources.FortTypeConversion.Current()); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
    }
}
