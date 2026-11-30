using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Native 소유권·네 단계 해시·펜스·현재 플레어와 트리즌 본체를 결합한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 Session의 무초기화·역할/소유권·이웃/펜스·반납 검증이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 현재 공장으로 만든 자산의 첫 입력 owner/좌표를 지정한다.</summary>
    private static int TreasonTarget(BombStrikeContext scene, uint type, float x = 50, float y = 60, byte owner = 2)
    {
        int sid = scene.Session.BuildPlayerWorldHooks().Create!(type, 2); scene.Session.Pool.AllocatedBytes(sid)[34] = owner; LightningPosition(scene.Session, sid, x, y); return sid;
    }
    /// <summary>준비가 Player/풀/난수/시계/Kernel을 보존하고 같은 실제 본체만 한 번 설치한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTreasonPreparationPreservesActualWorld()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; Assert.Throws<InvalidOperationException>(() => session.ApplyWorldBombTreason(0, 0)); byte[] players = session.PlayerRecords.ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int kernel = session.Kernel.Size(); double now = session.ProcessTime.Value;
        session.BuildBombTreasonWorldDevices(); Assert.Same(session.Pool, session.WorldBombTreason.Pool); Assert.Equal(players, session.PlayerRecords); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(kernel, session.Kernel.Size()); Assert.Equal(now, session.ProcessTime.Value); Assert.Throws<InvalidOperationException>(session.BuildBombTreasonWorldDevices);
    }
    /// <summary>고갈 역할의 현재 전체 DWORD와 같은 TYPE의 보행 제외를 원문 자격 위치에서 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTreasonUsesCurrentWholeGeyserRoleAndOwnerGate()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; session.BuildBombTreasonWorldDevices(); int parent = StrikeParent(scene, 0x503188, 0), target = TreasonTarget(scene, 84); uint flags = scene.Types[84].Flags2;
        try
        {
            // genus 경로를 제외한 명시 TYPE 입력으로 역할 비교의 전체 DWORD만 분리한다.
            scene.Types[84].Flags2 = 0; Assert.True(session.MayTargetWorldBombTreason(parent, target)); session.GameAux.EmptyGeyserTypeBox.Value = 0xffffff54; Assert.False(session.MayTargetWorldBombTreason(parent, target));
            session.GameAux.EmptyGeyserTypeBox.Value = 84; scene.Types[84].Flags2 = 0x200000; Assert.False(session.MayTargetWorldBombTreason(parent, target)); session.Pool.AllocatedBytes(target)[34] = 1; Assert.False(session.MayTargetWorldBombTreason(parent, target));
        }
        finally { scene.Types[84].Flags2 = flags; }
    }
    /// <summary>실제 가상 소유자·표시와 마지막 플레어를 실행하고 QA 제외는 후행 효과/난수 없이 반환한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTreasonChangesActualOwnerAndCreatesFlare()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; List<(int Level, string Text)> logs = []; scene.Surface.Storage.BindGraphTrace((level, text) => logs.Add((level, text))); session.BuildBombTreasonWorldDevices(); int parent = StrikeParent(scene, 0x503188, 0), target = TreasonTarget(scene, 82);
        Assert.True(session.MayTargetWorldBombTreason(parent, target)); session.ApplyWorldBombTreason(parent, target); Assert.Equal(1, session.Pool.Slot(target)[34]); Assert.Contains(logs, entry => entry.Level == 4 && entry.Text.Contains("from 2 to 1", StringComparison.Ordinal));
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 106 && (session.Pool.Slot(sid)[11] & 7) == 0);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(parent)[12..], (ushort)target); byte[] raw = session.Pool.Slot(target).ToArray(); uint random = session.Game.State(), free = session.Pool.FreeCount; int count = logs.Count;
        session.ApplyWorldBombTreason(parent, target); Assert.Equal(raw, session.Pool.Slot(target).ToArray()); Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(count, logs.Count);
    }
    /// <summary>네 단계 해시에 실제 등록한 다리의 북쪽 커넥터를 같은 원문 이웃 탐색으로 전파한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTreasonBridgeUsesActualHashNeighbors()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; session.BuildBombTreasonWorldDevices(); int parent = StrikeParent(scene, 0x503188, 0), target = TreasonTarget(scene, 82), connector = TreasonTarget(scene, session.BridgeState.ConnectorType, 50, 59);
        session.PopWorldObject(target, 50, 60, 1); session.PopWorldObject(connector, 50, 59, 1); session.ApplyWorldBombTreason(parent, target); Assert.Equal(1, session.Pool.Slot(target)[34]); Assert.Equal(1, session.Pool.Slot(connector)[34]);
    }
    /// <summary>실제3×3 표면·받침·종유석을 등록한 뒤 같은 지점/표면 본체로 소유권을 전파한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTreasonNoIslandUsesActualSupportOwnership()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; session.BuildBombTreasonWorldDevices(); int parent = StrikeParent(scene, 0x503188, 0); List<int> cells = [];
        int frame = session.WorldFrames[157].FindNumber((byte)'H', (byte)'P', 1); Assert.True(frame >= 0);
        // 후처리의 별도 생성은 선택하지 않고 실제 공장/Pop으로 완성된 표면 입력을 구성한다.
        for (int x = 48; x <= 50; x++)
        {
            // 받침 전파가 읽는3×3 각각을 같은 Native 해시에 실제 등록한다.
            for (int y = 58; y <= 60; y++)
            {
                int cell = TreasonTarget(scene, 157, x, y); BinaryPrimitives.WriteInt32LittleEndian(session.Pool.AllocatedBytes(cell)[36..], frame); session.PopWorldObject(cell, x, y, 0); cells.Add(cell);
            }
        }
        int island = TreasonTarget(scene, session.BridgeState.IslandType), stalag = TreasonTarget(scene, session.BridgeState.StalagType); session.PopWorldObject(island, 50, 60, 0); session.PopWorldObject(stalag, 50, 60, 0);
        int target = cells[^1]; Assert.True(session.MayTargetWorldBombTreason(parent, target)); session.ApplyWorldBombTreason(parent, target);
        Assert.All(cells, cell => Assert.Equal(1, session.Pool.Slot(cell)[34])); Assert.Equal(1, session.Pool.Slot(island)[34]); Assert.Equal(1, session.Pool.Slot(stalag)[34]);
    }
    /// <summary>실제 두 펜스의 소유권 변경 앞/뒤에 같은 Native 정리/재생성과 현재 동맹을 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeBombTreasonFenceUsesActualRefreshAndRebuild()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; session.BuildBombTreasonWorldDevices(); int parent = StrikeParent(scene, 0x503188, 0); List<int> fences = []; PlayerWorldHooks world = session.BuildPlayerWorldHooks(); TerrainStampHooks stamp = session.BuildTerrainStampHooks(scene.Types);
        // 실제 지면과 두 펜스를 같은 공장/Owner/Pop으로 등록한다.
        for (int index = 0; index < 2; index++)
        {
            int y = 50 - index * 5, ground = stamp.Create!(97, 1); stamp.Pop!(ground, 50, y, 0x02000061); int fence = world.Create!(136, 0); world.SetOwner!(fence, (uint)(index + 1)); RawHp(session, fence, session.Reward.MaxHitPoints(fence)); session.PopWorldObject(fence, 50, y, 9); fences.Add(fence);
        }
        session.Alliances[10] = 1; session.Alliances[19] = 1; session.ApplyWorldBombTreason(parent, fences[1]); Assert.Equal(1, session.Pool.Slot(fences[1])[34]);
        Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 90 && (session.Pool.Slot(sid)[11] & 7) == 0); Assert.Contains(Enumerable.Range(1, session.Pool.Capacity - 1), sid => session.Pool.Slot(sid)[10] == 170 && (session.Pool.Slot(sid)[11] & 7) == 0);
    }
    /// <summary>Host/Player 반납 뒤 효과·자격은 첫 raw 변경/난수 소비 전에 거부된다.</summary>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeBombTreasonRejectsRetiredWorld(bool players)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; session.BuildBombTreasonWorldDevices(); int parent = StrikeParent(scene, 0x503188, 0), target = TreasonTarget(scene, 82);
        if (players) session.ReleasePlayerRecordViews(); else session.ReleasePlayerProcesses(); byte[] raw = session.Pool.Slot(target).ToArray(); uint random = session.Game.State();
        Assert.Throws<ObjectDisposedException>(() => session.ApplyWorldBombTreason(parent, target)); Assert.Throws<ObjectDisposedException>(() => session.MayTargetWorldBombTreason(parent, target)); Assert.Equal(raw, session.Pool.Slot(target).ToArray()); Assert.Equal(random, session.Game.State());
    }
}
