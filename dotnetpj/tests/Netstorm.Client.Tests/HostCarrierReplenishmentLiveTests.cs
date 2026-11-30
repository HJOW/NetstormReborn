using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 첫 장기 Carrier 보충 등록과 사제의 동일 Native 전처리/보호막 조회를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>별도 Session 사본을 만들지 않고 같은 현재 전처리와 finder를 빌린다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 실제 장기 Carrier/보호막 조회를 선택하고 재조회가 현재 게임값을 바꾸지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestUsesActualLongCarrierAndForcefieldBeforeAndAfterRelease()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var storage = scene.Surface.Storage;
        Assert.Same(storage.CarrierPre(), session.PriestWorld.Carrier); Assert.Same(storage.PriestForcefield(), session.PriestWorld.Forcefield); Assert.Same(session.Gameplay.ProductionFinder, session.PriestWorld.Carrier.FinderState);
        uint random = session.Game.State(), free = session.Pool.FreeCount; byte[] players = session.PlayerRecords.ToArray(); var carrier = storage.CarrierPre(); var priest = storage.PriestPre(); var forcefield = storage.PriestForcefield();
        Assert.Same(carrier, session.BuildPriestWorldDevices().Carrier); Assert.Same(priest, storage.PriestPre()); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(players, session.PlayerRecords);
        session.ReleasePlayerRecordViews(); Assert.Same(carrier, storage.CarrierPre()); Assert.Same(priest, storage.PriestPre()); Assert.Same(forcefield, storage.PriestForcefield()); Assert.False(session.Gameplay.Borrowed());
    }
}

/// <summary>첫 메뉴/World 전의 실제 보충 등록과 현재 관문 뒤 큰 Bounds 선택을 확인한다.</summary>
public sealed partial class ClientSurfaceRootFirstDevicesTests
{
    /// <summary>실제 첫 설치가 최초 콜백을 보유하고 이후 임의 교체를 거부하며 큰 자산/난수를 읽지 않는다.</summary>
    [Fact]
    public void FirstCarrierReplenishmentIsRegisteredBeforeAnyCarrierOrAssets()
    {
        using var scene = new Scene(); uint random = scene.Random.State(), free = scene.Surface.Storage.Pool.FreeCount, playerBase = scene.Game.PlayerRecords.Base;
        scene.InstallFirst(); Assert.Throws<ArgumentException>(() => scene.Surface.Storage.BindCarrierReplenishment(() => throw new IOException("새 콜백은 선택되면 안 됨")));
        Assert.Empty(scene.Surface.Storage.Types); Assert.Equal(random, scene.Random.State()); Assert.Equal(free, scene.Surface.Storage.Pool.FreeCount); Assert.Equal(playerBase, scene.Game.PlayerRecords.Base);
    }
    /// <summary>실제 전처리의 mask1 운반물 선택이 장기 보충 부모/현재 Bounds까지 실행된다. raw 종속 입력은 창 없는 검사 자료다.</summary>
    [Fact]
    public void FirstCarrierPreDestroyInvokesActualCurrentConstructionBounds()
    {
        using var scene = new Scene(); var owner = BoundsOwner(scene); var storage = scene.Surface.Storage;
        scene.Surface.BindNativeDamageableDevices(_ => throw new IOException("선택되면 안 되는 음향"));
        storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => throw new IOException("선택되면 안 되는 표시 무효화") }); scene.Game.Authority.Boss = true; scene.Game.World.MissionPost = false; scene.Game.World.Editor = 0; storage.OwnerMode.Fort = false;
        int parent = storage.FactoryExecutor().Create(158, Netstorm.Core.Simulation.SidAllocation.Client), cargo = storage.FactoryExecutor().CreateContained(2);
        BinaryPrimitives.WriteUInt16LittleEndian(storage.Pool.AllocatedBytes(parent)[6..], (ushort)cargo); Span<byte> held = storage.Pool.AllocatedBytes(cargo); BinaryPrimitives.WriteUInt16LittleEndian(held[18..], 112); BinaryPrimitives.WriteUInt16LittleEndian(held[20..], 1);
        // 진단용 현재 타입만 바꿔 실제 보충 부모가 선택한 Bounds 위치를 확인한다.
        scene.Game.GameAux.PuzzlePieceType = uint.MaxValue; uint random = scene.Random.State();
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => storage.CarrierPre().PreDestroy(parent, 0x800)); Assert.Contains("Player 범위 현재 타입/패턴 물리 범위", error.Message); Assert.Equal(random, scene.Random.State()); Assert.False(scene.Game.Borrowed()); Assert.Same(owner.PlayerBounds(), owner.PlayerBounds());
    }
}
