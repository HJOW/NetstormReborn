using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 제품의 실제 첫 장치와 보호 자산을 통해 장기 Player/Canon 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 base·옵션·방향·진단이 같은 실제 Client에서 선택되는지 확인한다.</summary>
public sealed partial class ClientSurfaceRootFirstDevicesTests
{
    /// <summary>같은 첫 Client에 실제 보호 자산을 설치하고 원래 장기 owner를 빌린다.</summary>
    private static ClientConstructionGlobals BoundsOwner(Scene scene)
    {
        scene.InstallFirst(); _ = new HostAssetTables(new HostStartupScene(GameDataLocator.FindDataDirectory() ?? throw new DirectoryNotFoundException("보호 자산 경로 미발견")), scene.Surface.Storage);
        return scene.Surface.Construction;
    }
    /// <summary>현재 Player의 참여/지역 입력만 원래9행에 쓰며 다른 상태는 초기화하지 않는다.</summary>
    private static void BoundsPlayer(Scene scene, int region = 7)
    {
        Span<byte> raw = scene.Game.PlayerRecords.Records.Span.Slice(0xb4, 0xb4); raw[0x50] = 0x22; BinaryPrimitives.WriteInt32LittleEndian(raw[0x78..], region);
    }
    /// <summary>첫 설치는 자산/Player를 읽지 않고 원래 owner만 결합하며 다른 Client는 거부한다.</summary>
    [Fact]
    public void BoundsBackingDefersAssetsAndPreservesActualFirstOwners()
    {
        using var scene = new Scene(); uint playerBase = scene.Game.PlayerRecords.Base, random = scene.Random.State(), free = scene.Surface.Storage.Pool.FreeCount;
        scene.InstallFirst(); var owner = scene.Surface.Construction; owner.BindPlayerBounds(scene.Game); Assert.Throws<InvalidOperationException>(() => owner.PlayerBounds());
        Assert.Empty(scene.Surface.Storage.Types); Assert.Equal(playerBase, scene.Game.PlayerRecords.Base); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Surface.Storage.Pool.FreeCount); Assert.Equal(0, scene.Surface.Kernel.Size());
        Assert.Throws<ArgumentException>(() => owner.BindPlayerBounds(new()));
        _ = new HostAssetTables(new HostStartupScene(GameDataLocator.FindDataDirectory() ?? throw new DirectoryNotFoundException()), scene.Surface.Storage);
        RawPlayerGeyserBounds bounds = owner.PlayerBounds(); Assert.Same(bounds, owner.PlayerBounds()); Assert.Same(scene.Surface.Storage.Pool, bounds.Pool); Assert.Same(scene.Surface.Storage.Chunks, bounds.Map);
        Assert.Equal(playerBase, scene.Game.PlayerRecords.Base); Assert.Equal(random, scene.Random.State()); Assert.False(scene.Game.Borrowed());
    }
    /// <summary>이미 만든 본체도 현재 옵션/방향표와 재할당한 Player base를 읽고 장기 표를 보존한다.</summary>
    [Fact]
    public void BoundsUsesCurrentBattleOptionsDirectionsAndReallocatedPlayerBase()
    {
        using var scene = new Scene(); var owner = BoundsOwner(scene); var storage = scene.Surface.Storage; RawPlayerGeyserBounds body = owner.PlayerBounds(); BoundsPlayer(scene);
        storage.OwnerMode.Battle = true; storage.Links.Mission = false; scene.Game.BattleOptions[6] = 0; storage.GeyserPlayerDirections[1] = 0;
        Assert.Equal(new FortRandomRectangle(108, 60, 148, 100), body.Bounds(1));
        scene.Game.BattleOptions[6] = 3; Assert.Equal(new FortRandomRectangle(108, 12, 148, 52), body.Bounds(1));
        storage.GeyserPlayerDirections[1] = 2; Assert.Equal(new FortRandomRectangle(204, 108, 244, 148), body.Bounds(1));
        uint previousBase = scene.Game.PlayerRecords.Base; scene.Game.CoreData.Select(scene.Game.Player, 0, 0, 0); scene.Game.PlayerRecords.Initialize((_, _) => { }); Assert.NotEqual(previousBase, scene.Game.PlayerRecords.Base); BoundsPlayer(scene, 8);
        List<string> diagnostics = []; storage.BindGraphTrace((_, text) => diagnostics.Add(text)); Assert.Equal(new FortRandomRectangle(204, 108, 244, 148), body.Bounds(1)); Assert.Empty(diagnostics);
        owner.BindPlayerBounds(scene.Game); Assert.Equal(2u, storage.GeyserPlayerDirections[1]); Assert.Same(body, owner.PlayerBounds()); Assert.Same(storage.PlacementAssets(), storage.PlacementAssets());
    }
    /// <summary>실제 청크 위치/현재 TYPE 발자국과 최초 Canon 메타데이터의 서로 다른 소유권을 확인한다.</summary>
    [Fact]
    public void BoundsUsesActualChunkAndCurrentFootprintWithSharedLongCanonAssets()
    {
        using var scene = new Scene(); var owner = BoundsOwner(scene); var storage = scene.Surface.Storage; var metadata = storage.PlacementAssets(); RawPlayerGeyserBounds body = owner.PlayerBounds(); BoundsPlayer(scene);
        Assert.Equal(new uint[] { 107, 82, 94, 157, 131, 129, 140, 142 }, metadata.Geometry.PatternTypes);
        storage.OwnerMode.Battle = true; storage.Links.Mission = true; storage.Chunks.At(0, 0).Island = 7; storage.Chunks.At(0, 0).Record = [0, 0, 0x21, 0, 0, 0];
        var first = body.Bounds(1); Assert.Equal(28f, first.Left); Assert.Equal(44f, first.Top);
        storage.Types[107].FootX += 1; storage.Types[107].FootY += 1; var second = body.Bounds(1); Assert.True(second.Right > first.Right); Assert.True(second.Bottom > first.Bottom);
        storage.Chunks.At(0, 0).Record[2] = 0x43; var moved = body.Bounds(1); Assert.Equal(60f, moved.Left); Assert.Equal(76f, moved.Top); Assert.Equal(32f, moved.Right - second.Right); Assert.Equal(32f, moved.Bottom - second.Bottom);
        int hotspot = metadata.Hotspots[107].X; storage.Types[107].HotspotX += 13; Assert.Equal(hotspot, metadata.Hotspots[107].X); Assert.Same(metadata, storage.PlacementAssets());
    }
    /// <summary>같은 실제 Canon의 현재 checking 재결합과 진단 예외 정체성/선택 위치를 확인한다.</summary>
    [Fact]
    public void BoundsCanonUsesCurrentCheckingAndActualClientDiagnostic()
    {
        using var scene = new Scene(); var owner = BoundsOwner(scene); var storage = scene.Surface.Storage; RawPlayerGeyserBounds body = owner.PlayerBounds(); var metadata = storage.PlacementAssets(); var failure = new IOException("실제 Client Canon 진단");
        storage.BindDisplayDiagnostics(new(), (_, _, line) => { Assert.Equal(0x325u, line); throw failure; });
        RiftTypeFrames original = storage.Frames[107]; storage.Frames[107] = new(original.Codes.Select(code => code with { Flags = 0x20 }));
        storage.BindChecking(new(1u)); Assert.Equal(1u, metadata.Geometry.DecoderDiagnostics.Checking.Read()); Assert.Same(failure, Assert.Throws<IOException>(() => body.OriginPlacement(new byte[] { 3, 1, 0, 7, 0xaa, 0xbb })));
        storage.BindChecking(new(0u)); Assert.Equal(0u, metadata.Geometry.DecoderDiagnostics.Checking.Read()); _ = body.OriginPlacement(new byte[] { 3, 1, 0, 7, 0xaa, 0xbb }); Assert.False(scene.Game.Borrowed());
    }
}
