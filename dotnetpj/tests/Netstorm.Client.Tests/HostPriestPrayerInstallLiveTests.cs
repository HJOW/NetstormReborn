using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Game 설치의 사제 기도 후단과 현재 전역 준비를 검증한다.
namespace Netstorm.Client.Tests;

// H-1f1b21e 기도 후단 실제 설치를 검사한다. 2026-12-02 H-1f1b21e에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 장기 정의와 실제 Session으로 기도 장치를 설치하고 같은 owner 결합을 지킨다. 2026-12-02 H-1f1b21e에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestPrayerInstallUsesActualTypesAndSameOwner()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PreparePickupDependencies(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.InstallNativePriestPrayerDevices(definitions, owner);
        Assert.Throws<InvalidOperationException>(() => session.InstallNativePriestPrayerDevices(definitions, owner));
        var foreign = new ClientConstructionGlobals(scene.Surface.Storage, new GameRandom(9), () => 0);
        // 외부 owner는 같은 정의라도 결합을 거부한다. 설치 전이므로 중복이 아닌 owner 오류다.
        using var fresh = new BombStrikeContext();
        var freshOwner = PreparePickupDependencies(fresh);
        var freshDefinitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(fresh.Surface.Storage.Source()).Definitions;
        Assert.Throws<ArgumentException>(() => fresh.Session.InstallNativePriestPrayerDevices(freshDefinitions, foreign));
        Assert.Throws<ArgumentException>(() => fresh.Session.InstallNativePriestPrayerDevices(new List<RiftTypeDefinition>(), freshOwner));
    }

    /// <summary>기도 명령의 panic 분기는 실제 대피 본체로 가고 그 밖의 코드는 실제 운반 부모로 간다. 2026-12-02 H-1f1b21e에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestPrayerCommandKeepsPanicBoundaryAndRealParent()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PreparePickupDependencies(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.InstallNativePriestPrayerDevices(definitions, owner);
        int parent = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(parent)[10..], 158);
        // 2.303에서 대피 본체를 이어, 시험용 부모에서는 미연결이 아니라 실제 경로 관문에서 거부된다.
        var panic = Assert.ThrowsAny<Exception>(() => session.CommandWorldPriestPrayer(parent, 0x03000103, 0));
        Assert.DoesNotContain("R6", panic.Message);
        Assert.DoesNotContain("실제 하위 미연결", panic.Message);
        // 실제 운반 부모가 없으면 일반 경로로 대신하지 않고 명시 거부한다.
        var missing = Assert.Throws<InvalidOperationException>(() => session.CommandWorldPriestPrayer(parent, 0x03000001, 0));
        Assert.Contains("Cast/Drop", missing.Message);
    }

    /// <summary>실제 6d 수신이 같은 세션의 조회·이동·방송·공유예약·의식으로 605·604를 건다. 2026-12-02 H-1f1b21e에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestPrayerReceiveUsesActualSessionHooks()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PreparePickupDependencies(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.InstallNativePriestPrayerDevices(definitions, owner);
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        session.Gameplay.Authority.Boss = true;
        int parent = PlacePriest(session, scene.Types, 2, 0);
        // 기도 수신 시험에서 부모 객체가 가져야 하는 타입 번호다.
        const uint type = 158;
        Assert.Equal(type, session.Pool.Slot(parent)[10]);
        Assert.Equal(0, session.Pool.Slot(parent)[11] & 3);
        // 'A' 계열 프레임은 방향 0으로 기도 계속 조건을 통과한다.
        BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(parent)[36..], session.WorldFrames[(int)type].Run((byte)'A').First);
        byte[] packet = [1, 0x6d, 8, 0, (byte)parent, (byte)(parent >> 8), 5, 0];
        session.ReceiveWorldPriestPrayer(packet);
        Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 605));
        Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 604));
    }
}
