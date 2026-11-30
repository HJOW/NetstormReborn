using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 현재 spawns/역할과 Native 공장/Host/공간에서 자격의 소환 부수 효과를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>창 없는 Native 주문 소환 조합이며 실제 Game 내 시전/공격 플레이와 구별한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 살아 있는 실제 TYPE의 SID만 검사 관측용으로 수집한다.</summary>
    private static int[] SummonLiveType(HostSession session, uint type, bool shadow = false) => Enumerable.Range(5, session.Pool.Capacity - 5).Where(sid => session.Pool.Slot(sid)[10] == type && (session.Pool.Slot(sid)[11] & 3) == 0 && (shadow || (session.Pool.Slot(sid)[40] & 8) == 0)).ToArray();
    /// <summary>같은 실제 비행 후처리 뒤 실제 장기 벽시계와 소환을 연결한다.</summary>
    private static void PrepareSummons(BombStrikeContext scene) { PrepareFlyerWorld(scene); scene.Audio.BindBombSummons(scene.Session); }
    /// <summary>준비는 현재 spawns/Player/풀/난수를 초기화하지 않으며 Session/장기 역할을 구별한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombSummonsPreparationKeepsCurrentRecordsAndRoles()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareFlyerWorld(scene); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.WorldWindSpell); int[] counts = scene.Surface.Storage.BombSpawns(); counts[171] = 7; session.GameAux.WindAviaryProcessTypeBox.Value = 0x100003b; session.GameAux.ManoSpellTypes[0] = 0x10000b3;
        byte[] players = session.PlayerRecords.ToArray(); uint free = session.Pool.FreeCount, random = session.Game.State(); int kernel = session.Kernel.Size(); scene.Audio.BindBombSummons(session);
        Assert.Equal(players, session.PlayerRecords); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(kernel, session.Kernel.Size()); Assert.Same(counts, session.WorldWindSpellState.Counts); Assert.Equal(7, counts[171]); Assert.Equal(59u, session.WorldWindSpellState.ProcessType.Value); Assert.Equal(0x100003bu, session.GameAux.WindAviaryProcessTypeBox.Value); Assert.Equal(0x10000b3u, session.GameAux.ManoSpellType(0)); Assert.Same(session.Pool, session.WorldWindSpell.Pool); Assert.Same(session.Pool, session.WorldManoSpell.Pool);
        Assert.Throws<InvalidOperationException>(() => scene.Audio.BindBombSummons(session)); session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => session.MayTargetWorldWindSpell(0)); Assert.Throws<ObjectDisposedException>(() => session.MayTargetWorldManoSpell(0, 0));
    }
    /// <summary>세 실제 VT 모두 현재 spawns·실제 공장/소유권/SHP/Pop·Flyer31과 장기 역할 변경을 사용한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0x5026a0u, 0)] [InlineData(0x502778u, 1)] [InlineData(0x502840u, 2)]
    public void NativeManoSummonsUseActualFactoryPopAndCurrentRole(uint table, int level)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareSummons(scene); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int carrier = PlacePriest(session, scene.Types, 0, 9), parent = StrikeParent(scene, table, carrier); int[] counts = scene.Surface.Storage.BombSpawns(); uint kind = session.GameAux.ManoSpellType((uint)level); counts[(int)kind] = 2; uint random = session.Game.State(), free = session.Pool.FreeCount;
        Assert.False(session.MayTargetWorldManoSpell(parent, carrier + 1)); Assert.Equal(free, session.Pool.FreeCount); Assert.False(session.MayTargetWorldManoSpell(parent, carrier)); int[] flyers = SummonLiveType(session, 144); Assert.Equal(2, flyers.Length);
        // 실제 두 생성물은 같은 소유자/공간·공통Host를 사용하며 그림자와 구별한다.
        foreach (int sid in flyers) { Assert.Equal(1, session.Pool.Slot(sid)[34]); Assert.Equal(0, session.Pool.Slot(sid)[11] & 4); Assert.IsType<FlyerProcess>(session.PlayerProcesses.FromForm(WorldFlyerForm(session, sid, session.GameAux.FlyerProcessTypeBox.Value))); }
        session.GameAux.ManoSpellTypes[level] = 171; counts[171] = 1; Assert.False(session.MayTargetWorldManoSpell(parent, carrier)); Assert.Equal(3, SummonLiveType(session, 144).Length); Assert.Equal(random, session.Game.State()); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
    /// <summary>세 Wind VT의 현재80BYTE/Host59·중복 관문과 실제 원주 생산/104BYTE 비행 시작을 확인한다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(0x5025d8u, 0)] [InlineData(0x502e68u, 1)] [InlineData(0x502f30u, 2)]
    public void NativeWindSummonsUseActualProducerAndFlyerHost(uint table, int level)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareSummons(scene); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); int carrier = PlacePriest(session, scene.Types, 0, 9), parent = StrikeParent(scene, table, carrier); scene.Surface.Storage.BombSpawns()[(int)session.WorldWindSpellState.Spells[level]] = 2; session.WorldGlobals.Editor = 0; session.Gameplay.Authority.Boss = true;
        int before = session.Kernel.Size(); Assert.False(session.MayTargetWorldWindSpell(parent)); WindAviaryProcess[] producers = SummonLiveType(session, session.WorldWindSpellState.ProcessType.Value).Select(form => Assert.IsType<WindAviaryProcess>(session.PlayerProcesses.FromForm(form))).ToArray(); Assert.Equal(2, producers.Length); Assert.Equal(before + 2, session.Kernel.Size()); int attached = session.Kernel.Size(); Assert.False(session.MayTargetWorldWindSpell(parent)); Assert.Equal(attached, session.Kernel.Size());
        // 같은 현재 Kernel 객체의 첫 자연 상태를 진행해 미정 caller 임시필드를 원문대로 초기화한다.
        foreach (WindAviaryProcess process in producers) { Assert.Equal(carrier, process.Parent()); Assert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(process.Fields.Bytes.AsSpan(68))); session.RunPinnedWorldFrame(process.RunFrame); }
        WindAviaryProcess first = producers[0]; int form = first.Form(); session.ProcessTime.Value = 1; session.RunPinnedWorldFrame(first.RunFrame); int flyer = Assert.Single(SummonLiveType(session, 138)); Assert.Equal(0, session.Pool.Slot(flyer)[11] & 4); FlyerProcess flying = Assert.IsType<FlyerProcess>(session.PlayerProcesses.FromForm(WorldFlyerForm(session, flyer, session.GameAux.FlyerProcessTypeBox.Value))); Assert.Equal(0x509f98u, BinaryPrimitives.ReadUInt32LittleEndian(flying.Fields.Bytes)); Assert.Equal(carrier, flying.Fields.Home());
        session.RunPinnedWorldFrame(first.RunFrame); Assert.Null(session.PlayerProcesses.FromForm(form)); Assert.Equal(flyer, Assert.Single(SummonLiveType(session, 138))); Assert.False(session.Gameplay.RuntimeCallActive(session));
    }
}
