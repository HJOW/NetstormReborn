using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 Native Client의 실제 통지·배치 이력과 세션 수명을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 게임 실행 없이 현재 실제 World 통지를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 배치와 이력 owner를 사용하고 반납 뒤에는 이전 통지를 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionNoticePlacesIntoActualWorldAndSharesHistory()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareConstructionFailure(scene);
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new()
        {
            SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"),
            TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"),
            Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소"),
        });
        int refreshes = 0; session.BuildConstructionNoticeWorldDevices(owner, () => refreshes++);
        RawConstructionNotice body = session.WorldConstructionNotice; Assert.Same(session.Pool, body.Pool);
        Assert.Throws<InvalidOperationException>(() => session.BuildConstructionNoticeWorldDevices(owner, () => { }));
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); NuggetGround(scene);
        session.Gameplay.Authority.Server = true; session.Gameplay.Authority.Boss = true; session.MissionPlayer.BattleOwner = 1;
        int sid = session.BuildPlayerWorldHooks().Create!(85, 0);
        var notice = new ConstructionNotice { Type = 85, X = 50, Y = 60, Player = 1, Flags = 1 }; notice.Sids.Add(checked((ushort)sid));
        byte[] packet = new byte[RawConstructionPacket.TemporarySize]; RawConstructionPacket.Write(notice, new(), packet);
        body.ActualHandle(packet);
        Assert.Equal(1, refreshes); Assert.Equal(1, session.Pool.Slot(sid)[34]); Assert.Equal(0, session.Pool.Slot(sid)[11] & RawSidPool.VoidBit);
        Assert.Equal(10, scene.Surface.Storage.Types[85].Group); Assert.Equal(default, session.Gameplay.Camera.ConstructionHistory.Points[0]);
        // 독립 검사 자료의 같은 TYPE 그룹만 바꾸고 새 실제 조각으로 이력 분기를 선택한다.
        scene.Surface.Storage.Types[85].Group = 0; int next = session.BuildPlayerWorldHooks().Create!(85, 0);
        notice.X = 52; notice.Sids[0] = checked((ushort)next); RawConstructionPacket.Write(notice, new(), packet); body.ActualHandle(packet);
        Assert.Equal(2, refreshes); Assert.Equal(new ConstructionNoticePoint(52, 60), session.Gameplay.Camera.ConstructionHistory.Points[0]);
        runtime.Dispose(); session.ReleasePlayerRecordViews();
        Assert.Throws<ObjectDisposedException>(() => body.ActualHandle(packet));
        Assert.Throws<ObjectDisposedException>(() => session.WorldConstructionNotice);
    }
}
