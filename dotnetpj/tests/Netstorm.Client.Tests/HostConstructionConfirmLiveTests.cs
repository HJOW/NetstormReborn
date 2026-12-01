using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 공장과 같은 가변 패킷·통지 경계의 건설 확정이다.
namespace Netstorm.Client.Tests;

/// <summary>같은 Session의 확정과 고정 수신을 창 없이 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 실제 실패·배치·통지와 선택적인 재생 장치를 준비한다.</summary>
    private static ClientConstructionGlobals PrepareConstructionConfirm(BombStrikeContext scene, Action refresh, ConstructionReplayEffects replay)
    {
        var owner = PrepareConstructionFailure(scene); scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count); scene.Session.BuildConstructionFailureWorldDevices(owner);
        scene.Session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        scene.Session.BuildConstructionNoticeWorldDevices(owner, refresh); scene.Session.BuildConstructionConfirmWorldDevices(owner, replay); return owner;
    }
    /// <summary>실제 공장으로 생성해 같은 mutable 통지로 공간에 놓고 현재 재생 관문을 다시 읽는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionConfirmCreatesAndHandlesActualPacket()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; int refreshes = 0; var recorded = new List<int>();
        var owner = PrepareConstructionConfirm(scene, () => refreshes++, new() { Active = () => true, Record = recorded.Add }); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = true; session.MissionPlayer.BattleOwner = 1;
        // 현재 할당 목록에서 실제 건물만 선택하며 중간에 생성되는 Form은 제외한다.
        int[] Buildings() => Enumerable.Range(5, session.Pool.Capacity - 5).Where(sid => session.Pool.Slot(sid)[10] == 85 && (session.Pool.Slot(sid)[11] & 7) == 0).ToArray();
        int[] before = Buildings(); Assert.True(session.ConfirmWorldConstruction(new(85, 50, 60, 1, 0, 0, 1, 0, 0, 0))); int first = Assert.Single(Buildings().Except(before));
        Assert.Equal(1, refreshes); Assert.Equal(1, session.Pool.Slot(first)[34]); Assert.Equal(0, session.Pool.Slot(first)[11] & RawSidPool.VoidBit); Assert.Empty(recorded);
        NuggetGround(scene, 100, 100); before = Buildings(); owner.BuildReplayPlayingBox.Value = 1; Assert.True(session.ConfirmWorldConstruction(new(85, 100, 100, 1, 0, 0, 1, 0, 0, 0))); int[] created = Buildings().Except(before).ToArray(); Assert.True(created.Length == 1, $"건물={string.Join(',', created)} 기록={string.Join(',', recorded)} 기록슬롯={string.Join(';', recorded.Select(sid => $"{sid}:{session.Pool.Slot(sid)[10]}:{session.Pool.Slot(sid)[11]}"))}"); int second = created[0]; Assert.Equal(new[] { second }, recorded); Assert.Equal(2, refreshes);
    }
    /// <summary>고정 4441b0 수신은 같은 실제 통지와 공간을 처리한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void FixedConstructionNoticeUsesActualSessionBody()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; int refreshes = 0; _ = PrepareConstructionConfirm(scene, () => refreshes++, new()); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = true; session.MissionPlayer.BattleOwner = 1; int sid = session.BuildPlayerWorldHooks().Create!(85, 0);
        var notice = new ConstructionNotice { Type = 85, X = 50, Y = 60, Player = 1, Flags = 1 }; notice.Sids.Add(checked((ushort)sid)); byte[] packet = new byte[RawConstructionPacket.TemporarySize]; RawConstructionPacket.Write(notice, new(), packet);
        session.ReceiveFixedConstructionPacket(0x004441b0, 9, packet); Assert.Equal(1, refreshes); Assert.Equal(1, session.Pool.Slot(sid)[34]); Assert.Equal(0, session.Pool.Slot(sid)[11] & RawSidPool.VoidBit);
    }
    /// <summary>실제 연결의 송신 관찰기가 바꾼 같은 패킷을 로컬 통지가 사용한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionConfirmReusesBroadcastMutationsForLocalNotice()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(actualTransmission: true); HostSession session = scene.Session; int refreshes = 0; _ = PrepareConstructionConfirm(scene, () => refreshes++, new());
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene, 100, 100); session.Gameplay.Authority.Boss = true; session.MissionPlayer.BattleOwner = 1;
        var sent = new List<byte[]>(); using var source = MeltdownSource(session, sent); session.PlayerRecords[2 * 180 + 0x50] |= 1; int observations = 0;
        source.Dispatch.ObservePacket(0x3f, (packet, sending) => { if (sending == 0) return; observations++; BinaryPrimitives.WriteSingleLittleEndian(packet.Span[5..], 100); BinaryPrimitives.WriteSingleLittleEndian(packet.Span[9..], 100); NativeConstructionPacketReceivers.FinalizeConstructionPacket(packet, true, null); });
        sent.Clear(); Assert.True(session.ConfirmWorldConstruction(new(85, 50, 60, 1, 0, 0, 1, 0, 0, 0))); byte[] wire = Assert.Single(sent, bytes => bytes[1] == 0x3f);
        Assert.Equal(1, observations); Assert.Equal(29, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(2))); int sid = BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(27));
        Assert.Equal(100f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(sid)[14..])); Assert.Equal(100f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(sid)[18..])); Assert.Equal(0, session.Pool.Slot(sid)[11] & RawSidPool.VoidBit); Assert.Equal(1, refreshes);
    }
}
