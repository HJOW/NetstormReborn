using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 메뉴가 선택한 현재 사제의 기도 명령과 605 진행의 실제 연결을 검증한다.
namespace Netstorm.Client.Tests;

// 메뉴 명령·605 진행을 검사한다. 2026-12-02 H-1f1b21e(잔여 몫)에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기도 설치 전에는 605가 기존 부모·명시 실패를 유지하고 설치 뒤에는 실제 Tick으로 간다. 2026-12-02 H-1f1b21e에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestPrayerTickRoutes605ToRealBody()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        int parent = PlacePriest(session, scene.Types, 2, 0);
        var route = session.PriestWorld.RegularHandler(null);
        var missing = Assert.Throws<InvalidOperationException>(() => route(parent, 605, 0, 0));
        Assert.Contains("고유 정기 미연결", missing.Message);
        var owner = PreparePickupDependencies(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.InstallNativePriestPrayerDevices(definitions, owner);
        // count가 기도 횟수와 다르면 실제 이동·정지 조회만 하고 payload를 돌려준다.
        Assert.Equal(2.5f, session.PriestWorld.RegularHandler(null)(parent, 605, 999, 2.5f));
    }

    /// <summary>메뉴 명령은 미설치·타입·가상표 불일치를 일반 경로로 대신하지 않고 명시 거부한다. 2026-12-02 H-1f1b21e에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestMenuCommandGuardsCurrentPriestContract()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        int parent = PlacePriest(session, scene.Types, 2, 0);
        // 설치 전에는 본체 미연결로 거부한다.
        Assert.Throws<InvalidOperationException>(() => session.CommandWorldPriest(parent, 0x030000de, 0));
        var owner = PreparePickupDependencies(scene);
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.InstallNativePriestPrayerDevices(definitions, owner);
        // 사제 TYPE이 아니면 계약 오류다.
        int other = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(other)[10..], 85);
        var type = Assert.Throws<InvalidOperationException>(() => session.CommandWorldPriest(other, 0x030000de, 0));
        Assert.Contains("현재 사제/설치 계약", type.Message);
        // 가상표가 틀려도 계약 오류다.
        int fake = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(fake)[10..], 158);
        var vtable = Assert.Throws<InvalidOperationException>(() => session.CommandWorldPriest(fake, 0x030000de, 0));
        Assert.Contains("현재 사제/설치 계약", vtable.Message);
        // 605 사건이 있으면 실제 본체가 조용히 1을 돌려준다.
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        _ = session.PlayerProcesses.AddSharedRegular(parent, 605, 1.0f);
        Assert.Equal(1u, session.CommandWorldPriest(parent, 0x030000de, 0));
    }

    /// <summary>기도 횟수가 일치하면 실제 내용물 생성·기본 프레임까지 자연 완성한다. 2026-12-02 H-1f1b21e에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativePriestPrayerTickCompletesNaturalCreation()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        // 내용물 생성의 통지까지 실제 장치로 이어지도록 운반 내용물 효과까지 준비한다.
        _ = PrepareCarrierContentEffects(scene);
        var owner = scene.Surface.Construction;
        var definitions = Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions;
        session.InstallNativePriestPrayerDevices(definitions, owner);
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        session.Gameplay.Authority.Boss = true;
        // 실제 게임처럼 서버 소유 사제로 두어야 내용물 생성의 Form 전송 단언을 통과한다.
        int parent = PlacePriest(session, scene.Types, 0, 0);
        // 기도 처리 시험에서 사제에게 지정하는 생성 대상 타입이다.
        const uint kind = 168;
        BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(parent)[42..], kind);
        uint pray = unchecked((uint)(definitions[(int)kind - 70].Number("praytime") ?? 0));
        Assert.Equal(0f, session.PriestWorld.RegularHandler(null)(parent, 605, pray, 1.5f));
        Assert.Equal(pray, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(parent)[46..]));
        Assert.NotEqual(0, session.PriestWorld.Carrier.FindContained(parent, 1, kind, 0));
    }
}
