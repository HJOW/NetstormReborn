using System.Buffers.Binary;
using Netstorm.Net;

// cpppj UberGump::PollConnectionHealth의 조립이다. 영상 잠금이 없는 프레임마다 현재 값을 읽는다.
namespace Netstorm.Client.Host;

/// <summary>연결 건강 감시 결선이다. 2026-12-20 2.349에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>전투 로그인(상태 14)에서 하트비트를 보내고 무응답 연결을 안내한다. 미션·메뉴에서는 시각만 미룬다.</summary>
    private void PollNativeConnectionHealth()
    {
        // 원격 전투 Session(수송 보유)에서만 감시한다. 단독 미션은 내부 수송의 활동 감시가 필요 없다.
        if (_missionSession is not { HasCampaignTransport: true } session || session.OwnerMode.Challenge || _gameplay.World.MissionPost
            || _gameplay.World.Editor != 0 || session.MissionPlayer.PlayerKnown == 0) return;
        var activity = _connections.Activity;
        var globals = new ConnectionHealthGlobals
        {
            Phase = () => BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Phase.Span),
            PhaseReconnect = () => BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Phase.Span[0x84..]),
            HeartbeatEnd = () => activity.HeartbeatEnd.Value,
            SetHeartbeatEnd = value => activity.HeartbeatEnd.Value = value,
            Server = () => _gameplay.Authority.Server,
            LocalOwner = () => _gameplay.Player.BattleOwner,
            AutoRestart = () => activity.AutoRestart.Value,
            Activity = activity.Tables,
            Players = () => _gameplay.PlayerRecords.Records,
        };
        var hooks = new ConnectionHealthHooks
        {
            ConnectionExists = id => _connections.Registry.Cleanup().Transceivers[id] != 0,
            WallSeconds = () => _surfaceGlobals.WallSeconds(),
            FrameWallSeconds = () => _clientClock.Frame.Value.Wall,
            FrameNumber = () => unchecked((uint)_clientClock.Frame.Value.Number),
            SendHeartbeat = broadcast =>
            {
                // 길이 5, 값 0의 64h다(0040ae00). 서버는 방송, 참가자는 9번으로 보낸다.
                byte[] packet = [1, 0x64, 5, 0, 0];
                if (broadcast) _surfaceGlobals.Storage.BroadcastAssetPacket(packet);
                else _ = _connections.Registry.SendMutableNative(9, packet, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay);
            },
            BattleFinished = session.BattleFinished,
            Status = (kind, player) => NativeWarnings.BattleStatus(unchecked((int)kind), unchecked((int)player), 0),
            SaveServerFailure = () => session.SaveServerFailure(() => WriteNativeCursorSavedState(session)),
        };
        // 서버 장애를 저장했으면 cpp처럼 재접속(004b8cb0)을 이어 간다. (2026-12-20 2.352)
        if (RawConnectionHealth.Poll(globals, hooks)) RequestNativeBattleReconnect(session, false);
    }
}
