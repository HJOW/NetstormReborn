using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 건설 명령의 고정 수신과 같은 Session의 현재 장치를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>Native 수신의 차단·건설·등록 대여와 수명을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>장기 차단값을 패킷 본문보다 먼저 읽고 Session 반납 때 초기화하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionCommandUsesSharedBlockAndLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session;
        var owner = PrepareConstructionConfirm(scene, () => { }, new());
        Assert.Contains("444af0", Assert.Throws<InvalidOperationException>(() => session.ReceiveWorldConstructionCommand(1, ReadOnlyMemory<byte>.Empty)).Message);
        session.BuildConstructionRequestWorldDevices(owner);
        uint free = session.Pool.FreeCount, random = session.Game.State(); session.BuildConstructionCommandWorldDevices();
        Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State());
        Assert.Throws<InvalidOperationException>(session.BuildConstructionCommandWorldDevices);
        session.GameAux.ConstructionBlockedBox.Value = 0x80000000;
        session.ReceiveFixedConstructionPacket(0x00444af0, 1, ReadOnlyMemory<byte>.Empty);
        session.GameAux.ConstructionBlockedBox.Value = 0;
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ReceiveFixedConstructionPacket(0x00444af0, 1, ReadOnlyMemory<byte>.Empty));
        session.GameAux.ConstructionBlockedBox.Value = 7; session.ReleasePlayerRecordViews();
        Assert.Equal(7u, session.GameAux.ConstructionBlockedBox.Value);
        Assert.Throws<ObjectDisposedException>(() => session.ReceiveWorldConstructionCommand(1, ReadOnlyMemory<byte>.Empty));
    }

    /// <summary>원격 비용이 부족하면 실제 Player 상태·잔액과 안내만 갱신한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionCommandShortfallUsesActualPlayerAndMoney()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var owner = PrepareConstructionFailure(scene);
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner); var messages = new List<string>();
        session.BuildConstructionPlaceWorldDevices(owner, new()
        {
            SendMoney = (_, _) => throw new IOException("예상 밖 환불"), Format = (pattern, name) => pattern + ":" + name,
            TellOthers = (_, _) => throw new IOException("예상 밖 다른 안내"), TellPlayer = (_, _) => throw new IOException("예상 밖 원격 안내"),
            Tell = messages.Add, SendReject = (_, _) => throw new IOException("예상 밖 취소"),
        });
        session.BuildConstructionNoticeWorldDevices(owner, () => throw new IOException("예상 밖 건설"));
        session.BuildConstructionConfirmWorldDevices(owner, new()); session.BuildConstructionRequestWorldDevices(owner); session.BuildConstructionCommandWorldDevices();
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        session.Gameplay.Authority.Boss = false; session.WorldGlobals.MissionPost = false; session.MissionPlayer.BattleOwner = 1;
        session.Sp.Set(2, BitConverter.SingleToUInt32Bits(0)); scene.Surface.Storage.Types[85].Cost = 100;
        byte[] packet = new byte[25]; RawConstructionCommand.Write(new(85, 50, 60, 0, 0, 0), packet);
        uint free = session.Pool.FreeCount; session.ReceiveFixedConstructionPacket(0x00444af0, 2, packet);
        Assert.Equal(-100f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(0x400u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x54)) & 0x400u);
        Assert.Single(messages); Assert.StartsWith("ServerCheated(%s):", messages[0]); Assert.Equal(free, session.Pool.FreeCount);
    }

    /// <summary>배치 불가 요청은 실제 잔액을 환불한 뒤 같은 원본 좌표와 인자로 취소를 전송한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionCommandRejectedRequestUsesActualRefundAndCancel()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; var owner = PrepareConstructionFailure(scene);
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner); var money = new List<(uint Player, ConstructionMoneyNotice Notice)>(); var rejects = new List<(uint Player, ConstructionRejectNotice Notice)>();
        session.BuildConstructionPlaceWorldDevices(owner, new()
        {
            SendMoney = (player, notice) => money.Add((player, notice)), Format = (_, _) => throw new IOException("예상 밖 비용 부족 서식"),
            TellOthers = (_, _) => throw new IOException("예상 밖 다른 안내"), TellPlayer = (_, _) => throw new IOException("예상 밖 원격 안내"),
            Tell = _ => throw new IOException("예상 밖 비용 부족 안내"), SendReject = (player, notice) => rejects.Add((player, notice)),
        });
        session.BuildConstructionNoticeWorldDevices(owner, () => throw new IOException("배치 불가 요청의 통지 금지"));
        session.BuildConstructionConfirmWorldDevices(owner, new()); session.BuildConstructionRequestWorldDevices(owner); session.BuildConstructionCommandWorldDevices();
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        session.Gameplay.Authority.Boss = false; session.WorldGlobals.MissionPost = true; session.MissionPlayer.BattleOwner = 1;
        session.Sp.Set(2, BitConverter.SingleToUInt32Bits(0)); scene.Surface.Storage.Types[85].Cost = 100;
        byte[] packet = new byte[25]; RawConstructionCommand.Write(new(85, 50, 60, 0x1234, 7, 0), packet);
        Assert.False(owner.MayPlace(new(85, 0x1234, 50, 60, 7, 2, 0)));
        uint free = session.Pool.FreeCount; session.ReceiveFixedConstructionPacket(0x00444af0, 2, packet);
        Assert.Equal(100f, BitConverter.UInt32BitsToSingle(session.Sp.Get(2))); Assert.Equal(2u, Assert.Single(money).Player);
        var rejected = Assert.Single(rejects); Assert.Equal(2u, rejected.Player); Assert.Equal(85, rejected.Notice.Type); Assert.Equal(0x34, rejected.Notice.Argument);
        Assert.Equal(7, rejected.Notice.Direction); Assert.Equal(50, rejected.Notice.X); Assert.Equal(60, rejected.Notice.Y); Assert.Equal(free, session.Pool.FreeCount);
    }

    /// <summary>고정 직접 수신과 장기 수신기의 대여가 같은 실제 배치·통지 경로를 실행한다.</summary>
    [Theory, InlineData(false), InlineData(true), SupportedOSPlatform("windows")]
    public void NativeConstructionCommandFixedReceiverUsesActualPlacement(bool canonical)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; int refreshes = 0;
        var owner = PrepareConstructionConfirm(scene, () => refreshes++, new()); session.BuildConstructionRequestWorldDevices(owner); session.BuildConstructionCommandWorldDevices();
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = false; session.MissionPlayer.BattleOwner = 1; session.GameAux.MissionSettings[1] = 1;
        session.GameAux.ConstructionDisplaceGenusBox.Value = 0; scene.Surface.Storage.Types[85].Flags1 &= ~0x400u;
        byte[] packet = new byte[25]; RawConstructionCommand.Write(new(85, 50, 60, 0, 0, 0), packet);
        if (canonical)
        {
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, ProductionPacketHooks(session, []));
            NativeConstructionPacketReceivers.Install(dispatch, session.Gameplay, scene.Surface.Storage);
            var baseline = dispatch.SnapshotReceiver(0x3e); using (dispatch.Registrations.BindSession(session.Gameplay))
            {
                NativeConstructionPacketReceivers.BindCommandReceivers(dispatch); Assert.Same(baseline, dispatch.SnapshotReceiver(0x3e));
                dispatch.InvokeDirect(0x3e, 1, null, packet);
            }
            Assert.Same(baseline, dispatch.SnapshotReceiver(0x3e)); Assert.False(session.Gameplay.RuntimeCallActive(session));
        }
        else session.ReceiveFixedConstructionPacket(0x00444af0, 1, packet);
        Assert.Equal(1, refreshes);
        int sid = Assert.Single(Enumerable.Range(5, session.Pool.Capacity - 5), id => session.Pool.Slot(id)[10] == 85 && (session.Pool.Slot(id)[11] & 7) == 0);
        Assert.Equal(1, session.Pool.Slot(sid)[34]);
    }

    /// <summary>확정된 건설의 우클릭 방향이 배치된 윈드 타워의 완성 프레임 면과 네 방향 방어를 정한다.</summary>
    /// <remarks>cpppj <c>CampaignWindTower_RightClickConstructionAndFourFaces</c>(CPP1534)의 방향 구간에 대응한다.
    /// 우클릭 회전은 <c>HostCursorRotateInputTests</c>가 맡고 여기서는 확정 배치부터 방어 판정까지를 실제 자료로 잇는다.
    /// 2026-12-23 DN-CP1546-2-03에서 추가했다.</remarks>
    [Theory, InlineData(0), InlineData(2), InlineData(4), InlineData(6), SupportedOSPlatform("windows")]
    public void NativeConstructionCommandWindTowerDirectionSelectsProtectedSide(int direction)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); HostSession session = scene.Session;
        var owner = PrepareConstructionConfirm(scene, () => { }, new()); session.BuildConstructionRequestWorldDevices(owner); session.BuildConstructionCommandWorldDevices();
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = false; session.MissionPlayer.BattleOwner = 1; session.GameAux.MissionSettings[1] = 1;
        session.GameAux.ConstructionDisplaceGenusBox.Value = 0; scene.Surface.Storage.Types[142].Flags1 &= ~0x400u;
        session.Gameplay.Authority.Boss = true;
        // 요청 수신의 비용·에너지·발판 판정은 다른 검사가 맡으므로 방향을 적용하는 확정 입구를 직접 부른다.
        Assert.True(session.ConfirmWorldConstruction(new(142, 50, 60, 1, 0, (uint)direction, 1, 0, 0, 0)));
        int sid = Assert.Single(Enumerable.Range(5, session.Pool.Capacity - 5), id => session.Pool.Slot(id)[10] == 142 && (session.Pool.Slot(id)[11] & 7) == 0);
        uint frame = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(sid)[36..]);
        Assert.Equal((byte)('L' + direction / 2), session.WorldFrames[142].Codes[(int)frame].Side);
        // 같은 타워를 네 면에서 겨눈 지상 공격자를 빈 칸에 차려 고른 면만 막는지 본다.
        float x = BitConverter.ToSingle(session.Pool.Slot(sid)[14..]), y = BitConverter.ToSingle(session.Pool.Slot(sid)[18..]);
        int source = session.Pool.Capacity - 1; Assert.Equal(0, session.Pool.Slot(source)[10]);
        // 공급원을 네 방향에 차례로 놓아 윈드 타워의 보호 방향 선택을 검사한다.
        foreach (int incoming in new[] { 0, 2, 4, 6 })
        {
            Span<byte> raw = session.Pool.PhysicalMemory.Span.Slice(source * session.Pool.SlotStride, session.Pool.SlotStride); raw[10] = 133;
            BitConverter.TryWriteBytes(raw[14..], x + (incoming == 2 ? 8f : incoming == 6 ? -8f : 0f));
            BitConverter.TryWriteBytes(raw[18..], y + (incoming == 4 ? 8f : incoming == 0 ? -8f : 0f));
            Assert.Equal(incoming == direction, RawSpecialDamage.WindTowerDefense(session.Pool, scene.Surface.Storage.Types, session.WorldFrames, sid, source));
        }

        session.Pool.PhysicalMemory.Span[source * session.Pool.SlotStride + 10] = 0;
    }
}
