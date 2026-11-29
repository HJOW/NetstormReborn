using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 실제 stream/변환표/부모 raw·내용물 생성과 Objects reader의 경계/부분 효과를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 장기 Native 생산 장면에서 실제 내용물 생성/부착을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 부모+10을 읽어 실제 Form을 생성·부착한다. server 부모는 정상 전송하고 client 부모는 writer 진단 전의 효과를 보존한다.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FortContentsReaderCreatesActualNativeContentUsingCurrentParentType(bool serverParent)
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true);
        session.BuildFlareWorldDevices((_, _, _, _) => throw new InvalidOperationException("Contents 검사 미선택 음향"));
        session.BuildProductionWorldDevices(ProductionDevices());
        session.Templates.Install(1, RealFort("thewarbegins"), "contents-reader.fort");
        types[71].Flags1 = 0x1000; types[71].ContentListFlags = 0;
        types[74].ContainerListFlags = 0x120; types[73].ContainerListFlags = 0x10;
        int parent = session.Pool.Allocate(serverParent ? SidAllocation.Server : SidAllocation.Client);
        Span<byte> parentRaw = session.Pool.AllocatedBytes(parent); parentRaw.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(parentRaw, 0x509148u); parentRaw[10] = 74; parentRaw[34] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(parentRaw[18..], 73);
        var stream = session.Templates.CreateSection(1, "Technology"); session.Templates.WriteSection(stream, new byte[] { 1, 71, 7 });
        stream = session.Templates.SelectSection(1, "Technology", 1);
        surface.Storage.LoadingDepthBox.Value = 1; uint random = session.Game.State();
        using var runtime = HostMissionRuntime.Create(session, surface.Storage);
        try
        {
            var conversion = new ClientStateResources().FortTypeConversion;
            if (serverParent) Assert.True(session.ReadFortContents((uint)parent, stream, conversion, 9, 0));
            else Assert.Contains("client SID", Assert.Throws<InvalidOperationException>(() => session.ReadFortContents((uint)parent, stream, conversion, 9, 0)).Message);
            int form = BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[6..]); Assert.NotEqual(0, form);
            ReadOnlySpan<byte> raw = session.Pool.Slot(form);
            Assert.Equal(71, BinaryPrimitives.ReadUInt16LittleEndian(raw[18..])); Assert.Equal(7, BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]));
            Assert.Equal(0x20, BinaryPrimitives.ReadUInt16LittleEndian(raw[20..])); Assert.Equal(0, raw[30]);
            Assert.Equal(1u, surface.Storage.LoadingDepthBox.Value); Assert.Equal(random, session.Game.State()); Assert.False(session.NativeLoaded);
            uint position = 0; session.Templates.AccessSection(stream, (fields, _) => position = BinaryPrimitives.ReadUInt32LittleEndian(fields[4..]));
            Assert.Equal(3u, position); Assert.False(session.Gameplay.RuntimeCallActive(session));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}

/// <summary>실제 새 manager 장면으로 자연 반환·원문 진단·고정 stream과 같은 Pool 경계를 확인한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>반환 stream의 같은 현재 pos를 재선택 없이 관측한다.</summary>
    private static uint ContentsPosition(CampaignTemplateStorage storage, TemplateWriteStream stream)
    {
        uint position = 0; storage.AccessSection(stream, (fields, _) => position = BinaryPrimitives.ReadUInt32LittleEndian(fields[4..])); return position;
    }

    /// <summary>빈 data/end는 false, count0은 true이며 잘못된 부모/TYPE/생성 장치를 선행 조회하지 않는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FortContentsNaturalPathsDoNotSelectInvalidParent(bool countZero)
    {
        using var scene = new Scene(true); var stream = scene.Session.Templates.CreateSection(1, "Technology");
        if (countZero) scene.Session.Templates.WriteSection(stream, new byte[] { 0 });
        stream = scene.Session.Templates.SelectSection(1, "Technology", 1); uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        Assert.Equal(countZero, scene.Session.ReadFortContents(uint.MaxValue, stream, new ClientStateResources().FortTypeConversion, 9, 0));
        Assert.Equal(countZero ? 1u : 0u, ContentsPosition(scene.Session.Templates, stream)); Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>같은 현재 checking은 변환0 진단을 선택하며 relaxed 입력만 그 진단을 건너뛰고 원문 false를 반환한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FortContentsUsesCurrentCheckingAndRelaxedConversion(bool relaxed)
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        conversion.Current() = conversion.Allocate(255); scene.Session.AiChecking.Bind(() => 1u);
        var stream = scene.Session.Templates.CreateSection(1, "Technology"); scene.Session.Templates.WriteSection(stream, new byte[] { 1, 0 });
        stream = scene.Session.Templates.SelectSection(1, "Technology", 1); uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        if (relaxed) Assert.False(scene.Session.ReadFortContents(uint.MaxValue, stream, conversion, 9, 1));
        else Assert.Contains("121", Assert.Throws<InvalidOperationException>(() => scene.Session.ReadFortContents(uint.MaxValue, stream, conversion, 9, 0)).Message);
        Assert.Equal(2u, ContentsPosition(scene.Session.Templates, stream)); Assert.NotEqual(0u, conversion.Current());
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>부모 TYPE 조회는 raw+10이며 저장 TYPE WORD+18로 대체하지 않는다. 진단 앞 count/type 소비는 유지한다.</summary>
    [Fact]
    public void FortContentsRejectsInvalidCurrentParentTypeAfterConsumingType()
    {
        using var scene = new Scene(true); var session = scene.Session; int parent = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(parent); raw.Clear(); raw[10] = 255; BinaryPrimitives.WriteUInt16LittleEndian(raw[18..], 74);
        scene.Snapshot.Surface.Storage.Types[71].Flags1 = 0; scene.Snapshot.Surface.Storage.Types[71].ContentListFlags = 0;
        var stream = session.Templates.CreateSection(1, "Technology"); session.Templates.WriteSection(stream, new byte[] { 1, 71 }); stream = session.Templates.SelectSection(1, "Technology", 1);
        Assert.Contains("부모 현재 TYPE", Assert.Throws<ArgumentOutOfRangeException>(() => session.ReadFortContents((uint)parent, stream, new ClientStateResources().FortTypeConversion, 9, 0)).Message);
        Assert.Equal(2u, ContentsPosition(session.Templates, stream)); Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(parent)[6..]));
    }

    /// <summary>같은 실제 Pool/TYPE/난수를 가진 원문 로더에 미선택 객체 효과는 명시 중단으로 공급하고 FinishOwner/깊이는 관측한다.</summary>
    private static RawFortObjectLoad FortStreamReader(Scene scene, FortObjectLoadState state, Action<uint> finish) => new(
        scene.Session.Pool, scene.Snapshot.Surface.Storage.Hash, scene.Snapshot.Surface.Storage.Types, scene.Session.WorldFrames, scene.Session.Game, state, new()
        {
            Create = (_, _) => throw new InvalidOperationException("빈 Terr 검사 미선택 생성"), NotifySurface = _ => throw new InvalidOperationException("미선택 표면"),
            SetState = (_, _) => throw new InvalidOperationException("미선택 상태"), SetOwner = (_, _) => throw new InvalidOperationException("미선택 소유자"),
            HasHitPoints = _ => throw new InvalidOperationException("미선택 HP"), MaxHitPoints = _ => throw new InvalidOperationException("미선택 최대HP"),
            VirtualCount = _ => throw new InvalidOperationException("미선택 가상개수"), Pop = (_, _, _, _) => throw new InvalidOperationException("미선택 Pop"),
            Destroy = (_, _) => throw new InvalidOperationException("미선택 Destroy"), CreateContent = (_, _, _, _, _, _) => throw new InvalidOperationException("미선택 내용물"),
            ChunkRegion = (_, _) => throw new InvalidOperationException("미선택 지역"), TerritoryAllowed = (_, _, _) => throw new InvalidOperationException("미선택 영역"),
            LoadingDepthChanged = value => scene.Snapshot.Surface.Storage.LoadingDepthBox.Value = value, FinishOwner = finish,
        });

    /// <summary>지역 고정this의 두 Terr stream/version과 같은 변환표 정상 반납을 확인한다. 전체 World/FinishOwner 구현 완료를 뜻하지 않는다.</summary>
    [Fact]
    public void FortObjectStreamsUseLocalTemplateRangeAndReleaseBeforeFinishOwner()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion; var local = new CampaignTemplateStorage();
        NewFortManagerDevices.CreateNewEditorFortManager(local, scene.Workspace.Files, 2, scene.Workspace.Files.ResolvePath("objects.fort"), 0);
        scene.Snapshot.Surface.Storage.Types[75].Name = "AB"; local.WriteSection(local.CreateSection(2, "TypeNames"), TypeHashInput(0x4241));
        local.WriteSection(local.CreateSection(2, "Terr04"), new byte[] { 1 }); local.WriteSection(local.CreateSection(2, "Terr05"), new byte[] { 2 });
        var state = new FortObjectLoadState(); int finishes = 0; var objects = FortStreamReader(scene, state, owner =>
        {
            finishes++; Assert.Equal(2u, owner); Assert.Equal(0u, conversion.Current()); Assert.Equal("Terr05", local.CurrentSection(2)); Assert.Equal(1u, state.LoadingDepth);
        });
        scene.Session.ReadFortObjectStreams(objects, 2, conversion, 4, 6, local);
        Assert.Equal(1, finishes); Assert.Equal(2u, state.Version); Assert.Equal(0u, state.LoadingDepth); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
        Assert.Empty(scene.Section("TypeNames")); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>원문 FinishOwner가 중단하면 이미 반납한 표는 되살리지 않고 같은 깊이만 반환한다.</summary>
    [Fact]
    public void FortObjectStreamsKeepReleasedConversionWhenFinishOwnerFails()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(1));
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "Terr00"), new byte[] { 7 });
        var state = new FortObjectLoadState(); var objects = FortStreamReader(scene, state, _ => throw new IOException("선택된 FinishOwner 중단"));
        Assert.Throws<IOException>(() => scene.Session.ReadFortObjectStreams(objects, 1, conversion, 0, 1));
        Assert.Equal(0u, conversion.Current()); Assert.Throws<ArgumentOutOfRangeException>(() => conversion.Bytes(1)); Assert.Equal(7u, state.Version);
        Assert.Equal(0u, state.LoadingDepth); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>Terr 자료가 없으면 표/현재 선택을 남긴 채 실패하며 정상 반납/FinishOwner를 수행하지 않는다.</summary>
    [Fact]
    public void FortObjectStreamsMissingTerritoryKeepsCurrentConversion()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(1));
        var state = new FortObjectLoadState(); var objects = FortStreamReader(scene, state, _ => throw new IOException("미선택 FinishOwner"));
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Session.ReadFortObjectStreams(objects, 1, conversion, 0, 1));
        Assert.NotEqual(0u, conversion.Current()); Assert.Equal("Terr00", scene.Session.Templates.CurrentSection(1));
        Assert.Equal(0u, state.LoadingDepth); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>다른 Pool의 실제 로더와 반납한 Session은 stream 선택/깊이/변환표 효과 전에 거부한다.</summary>
    [Fact]
    public void FortObjectStreamsRejectForeignPoolAndReleasedSessionBeforeEffects()
    {
        using var scene = new Scene(true); using var other = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        var objects = FortStreamReader(other, new(), _ => throw new IOException("미선택 FinishOwner"));
        Assert.Throws<ArgumentException>(() => scene.Session.ReadFortObjectStreams(objects, 1, conversion));
        scene.Session.ReleasePlayerRecordViews();
        Assert.Throws<InvalidOperationException>(() => scene.Session.ReadFortObjectStreams(objects, 1, conversion));
        Assert.Equal(0u, conversion.Current()); Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
    }
}
