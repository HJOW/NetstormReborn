using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 공통 주문 대상 검색/Blast를 실제 Native 피해·지면/다리·현재 역할과 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 같은 Pool/TYPE·장치와 실제 Runtime에서의 창 없는 결합 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>폭발이 사용하는 실제 반응/경로·다리 정기/표면 수명과 같은 대상 본체를 준비한다.</summary>
    private static void PrepareBombTargets(BombStrikeContext scene)
    {
        PrepareDudeMotion(scene); scene.Session.BuildBridgeEventWorldDevices(); scene.Surface.BindNativeSurfaceLifetime(scene.Audio.PlayEffectAt); scene.Session.BuildBombTargetWorldDevices();
    }
    /// <summary>같은 VT를 공유하는 자산도 실제 이름/번호로 구별해 같은 공장과 현재 QA/위치를 준비한다.</summary>
    private static int TargetBombParent(BombStrikeContext scene, string name, int qa)
    {
        int type = Assert.IsType<HostAssetTables>(scene.Surface.Storage.Source()).TypeTable.Find(name); Assert.True(type >= 70); int parent = scene.Session.BuildPlayerWorldHooks().Create!((uint)type, 2); Span<byte> raw = scene.Session.Pool.AllocatedBytes(parent); raw[34] = 1; BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)qa); LightningPosition(scene.Session, parent, 50, 60); return parent;
    }
    /// <summary>현재 Player/풀/난수/Kernel 보존·실제 전역 별칭과 반납을 확인한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeBombTargetsAndBlastKeepActualOwnersAndCurrentRoles()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldBombTargets); PrepareDudeMotion(scene); session.BuildBridgeEventWorldDevices();
        uint free = session.Pool.FreeCount, random = session.Game.State(); byte[] players = session.PlayerRecords.ToArray(); int kernel = session.Kernel.Size(); session.BuildBombTargetWorldDevices();
        Assert.Same(session.Pool, session.WorldBombTargets.Pool); Assert.Same(session.Pool, session.WorldBombBlast.Pool); Assert.Same(session.Alliances, session.WorldBombBlastState.Alliances); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(players, session.PlayerRecords); Assert.Equal(kernel, session.Kernel.Size()); Assert.Throws<InvalidOperationException>(session.BuildBombTargetWorldDevices);
        session.Gameplay.Authority.Boss = false; session.GameAux.GrowingRainBlockerTypeBox.Value = 0x1000096; session.GameAux.PriestTypeBox.Value = 0x100009e; Assert.Equal(0u, session.WorldBombBlastState.ReadBoss()); Assert.Equal(0x1000096u, session.WorldBombBlastState.ReadGrowingRainBlockerType()); Assert.Equal(0x100009eu, session.WorldBombBlastState.ReadPriestType());
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.WorldBombTargets); Assert.Throws<ObjectDisposedException>(() => session.WorldBombBlast); Assert.Throws<ObjectDisposedException>(() => session.ApplyWorldBombBlast(0, 0));
    }
    /// <summary>QA/동맹 사제는 보존하고 현재 전체 사제 역할/동맹 변경은 실제1000피해·지면 효과에 도달한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeBombBlastUsesCurrentPriestRoleAlliancesAndActualDamage()
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; var (target, qa) = StrikeActors(scene); int parent = TargetBombParent(scene, "bombExplodeSmall", qa); session.WorldGlobals.MissionPost = true; session.Alliances[10] = 1; uint free = session.Pool.FreeCount, random = session.Game.State();
        session.ApplyWorldBombBlast(parent, qa); session.ApplyWorldBombBlast(parent, target); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State());
        session.GameAux.PriestTypeBox.Value = 0x100009e; session.ApplyWorldBombBlast(parent, target); Assert.Equal(9000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..]));
        session.GameAux.PriestTypeBox.Value = 158; session.Alliances[10] = 0; session.ApplyWorldBombBlast(parent, target); Assert.Equal(8000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..]));
    }
    /// <summary>현재 특별 역할/권한에 따라 보존·일반 피해·정확한 실제 가상 삭제를 선택한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeBombBlastReadsCurrentSpecialRoleAndAuthority()
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = TargetBombParent(scene, "bombExplodeSmall", 65535), target = GeneralTarget(session, 150, 10000); LightningPosition(session, target, 50, 60); session.WorldGlobals.MissionPost = true; session.Gameplay.Authority.Boss = false;
        Assert.True(session.MayTargetWorldBombBlast(target)); session.ApplyWorldBombBlast(parent, target); Assert.Equal(10000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..])); Assert.Equal(0, session.Pool.Slot(target)[11] & 3);
        session.GameAux.GrowingRainBlockerTypeBox.Value = 0x1000096; session.ApplyWorldBombBlast(parent, target); Assert.Equal(9000, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(target)[26..]));
        session.GameAux.GrowingRainBlockerTypeBox.Value = 150; session.Gameplay.Authority.Boss = true; session.ApplyWorldBombBlast(parent, target); Assert.NotEqual(0, session.Pool.Slot(target)[11] & 3);
    }
    /// <summary>현재 boss0은 경계의 잘못된 프레임을 읽지 않고 boss1은 실제 끝 칸 변환을 호출한다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeBombBlastBoundaryCallsActualCurrentBridgeEvents()
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; int parent = TargetBombParent(scene, "bombExplodeSmall", 65535), target = session.BuildPlayerWorldHooks().Create!(82, 2); LightningPosition(session, target, 70, 60); scene.Types[session.Pool.Slot(parent)[10]].Range = 0; BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(target)[36..], uint.MaxValue); session.Gameplay.Authority.Boss = false;
        session.ApplyWorldBombBlast(parent, target); Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(target)[36..])); session.Gameplay.Authority.Boss = true; Assert.Throws<ArgumentOutOfRangeException>(() => session.ApplyWorldBombBlast(parent, target));
    }
    /// <summary>반경 안 실제 다리의 삭제는 같은 Native 전체 가상 분배와 깊이 복원을 사용한다.</summary>
    [Theory]
    [InlineData("bombExplodeSmall")] [InlineData("bombExplodeMedium")] [InlineData("bombExplodeLarge")]
    [SupportedOSPlatform("windows")]
    public void NativeBombBlastInsideDeletesThroughActualSurfaceLifetime(string name)
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = TargetBombParent(scene, name, 65535), target = session.BuildPlayerWorldHooks().Create!(82, 2); LightningPosition(session, target, 50, 60); scene.Types[session.Pool.Slot(parent)[10]].Range = 4; session.WorldGlobals.Editor = 1;
        session.ApplyWorldBombBlast(parent, target); Assert.NotEqual(0, session.Pool.Slot(target)[11] & 3); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PreDepth); Assert.Equal(0u, scene.Surface.Storage.BaseDestroy().PostDepth);
    }
    /// <summary>현재 TYPE 반경/실제 부모VT가 같은 해시의 대상 자격을 선택하며 조회는 난수를 쓰지 않는다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeBombTargetsFindReadsCurrentRangeAndActualVirtualEligibility()
    {
        using var scene = new BombStrikeContext(); PrepareBombTargets(scene); HostSession session = scene.Session; var (target, qa) = StrikeActors(scene); RawHp(session, target, 1); int blast = TargetBombParent(scene, "bombExplodeSmall", qa), heal = TargetBombParent(scene, "bombHeal", qa); var list = new BombTargetList(new uint[100], 100); uint random = session.Game.State(); scene.Types[session.Pool.Slot(blast)[10]].Range = 1; scene.Types[session.Pool.Slot(heal)[10]].Range = 2;
        Assert.Equal(1, session.WorldBombTargets.Find(blast, list).Radius); Assert.Contains((uint)target, list.Storage.Span[..list.Count].ToArray()); list.Count = 0; Assert.Equal(2, session.WorldBombTargets.Find(heal, list).Radius); Assert.Contains((uint)target, list.Storage.Span[..list.Count].ToArray()); Assert.Equal(random, session.Game.State());
        scene.Types[session.Pool.Slot(blast)[10]].Range = -100; list.Count = 0; Assert.Equal(-100, session.WorldBombTargets.Find(blast, list).Radius); Assert.Equal(0, list.Count); Assert.Throws<InvalidOperationException>(() => session.MayTargetWorldBomb(blast, 0x12345678, target));
    }
}
