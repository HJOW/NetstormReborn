// cpppj/src/o/RawConnectionHealth.cpp의 연결 건강 감시다. 게임 정지와 별개로 실제 벽시각을 쓴다. 2026-12-20 2.349에서 추가했다.
// 그전에는 하트비트(64h)를 보내지 않아 전투 중 상대의 "not responding" 표시가 지워지지 않았다.
namespace Netstorm.Net;

/// <summary>연결 감시가 읽는 현재 전역이다. 2026-12-20 2.349에서 추가했다.</summary>
public sealed class ConnectionHealthGlobals
{
    /// <summary>확정 상태 번호(005c8758)다.</summary>
    public required Func<uint> Phase { get; init; }

    /// <summary>확정 상태 블록의 33번째 DWORD다. 0이 아니면 참가자 감시를 하지 않는다.</summary>
    public required Func<uint> PhaseReconnect { get; init; }

    /// <summary>다음 하트비트 시각(005c8620)이다.</summary>
    public required Func<double> HeartbeatEnd { get; init; }

    /// <summary>다음 하트비트 시각을 쓴다.</summary>
    public required Action<double> SetHeartbeatEnd { get; init; }

    /// <summary>현재 서버 권한이다. 송신 뒤 다시 읽는다.</summary>
    public required Func<bool> Server { get; init; }

    /// <summary>로컬 전투 소유자다.</summary>
    public required Func<uint> LocalOwner { get; init; }

    /// <summary>자동 재시작 설정이다.</summary>
    public required Func<uint> AutoRestart { get; init; }

    /// <summary>연결별 마지막 활동 벽시각 초와 프레임 번호다.</summary>
    public required ConnectionActivityTables Activity { get; init; }

    /// <summary>현재 9행 플레이어 기록이다.</summary>
    public required Func<ReadOnlyMemory<byte>> Players { get; init; }
}

/// <summary>연결 감시의 실제 효과다. 2026-12-20 2.349에서 추가했다.</summary>
public sealed class ConnectionHealthHooks
{
    /// <summary>번호의 연결 객체가 있는지다.</summary>
    public required Func<uint, bool> ConnectionExists { get; init; }

    /// <summary>지금의 벽시각 초다.</summary>
    public required Func<double> WallSeconds { get; init; }

    /// <summary>이번 프레임의 벽시각 초다.</summary>
    public required Func<double> FrameWallSeconds { get; init; }

    /// <summary>이번 프레임 번호다.</summary>
    public required Func<uint> FrameNumber { get; init; }

    /// <summary>하트비트를 보낸다. 참이면 서버의 방송, 거짓이면 9번(서버)으로 보낸다.</summary>
    public required Action<bool> SendHeartbeat { get; init; }

    /// <summary>전투가 끝났는지다.</summary>
    public required Func<bool> BattleFinished { get; init; }

    /// <summary>안내 표시다(종류 1은 서버, 2는 참가자 무응답).</summary>
    public required Action<uint, uint> Status { get; init; }

    /// <summary>서버 장애 저장이다.</summary>
    public required Action SaveServerFailure { get; init; }
}

/// <summary>하트비트 송신과 무응답 판정이다. 2026-12-20 2.349에서 추가했다.</summary>
public static class RawConnectionHealth
{
    /// <summary>프레임마다 부른다. 서버 장애 저장을 한 경우에만 참이며 호출자가 재접속을 이어 간다.</summary>
    public static bool Poll(ConnectionHealthGlobals globals, ConnectionHealthHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        uint phase = globals.Phase();
        if ((phase == 29 || phase == 33) && !hooks.ConnectionExists(11)) return false;
        if (phase != 14)
        {
            globals.SetHeartbeatEnd(hooks.WallSeconds() + 1.0);
            return false;
        }

        if (globals.HeartbeatEnd() <= hooks.WallSeconds())
        {
            hooks.SendHeartbeat(globals.Server());
            // 송신 뒤의 서버 권한으로 간격을 고른다.
            bool current = globals.Server();
            globals.SetHeartbeatEnd(hooks.WallSeconds() + (current ? 3.0 : 10.0));
        }

        uint owner = globals.LocalOwner();
        double wall = hooks.FrameWallSeconds();
        // 해당 참가자가 마지막으로 활동한 뒤 지난 초를 돌려준다.
        double Elapsed(int id) => wall - unchecked((int)globals.Activity.WallSeconds[id]);
        if (globals.Server())
        {
            // 접속 중인 다른 참가자가 15초 넘게 조용하면 안내한다.
            for (uint player = 1; player < 9; ++player)
            {
                ReadOnlyMemory<byte> rows = globals.Players();
                if (rows.Length != 9 * 180) throw new InvalidOperationException("연결 감시의 Player 9행 누락");
                if ((rows.Span[(int)player * 180 + 0x50] & 1) != 0 && Elapsed((int)player) > 15.0 && globals.Activity.Frames[player] != 0
                    && player != owner && !hooks.BattleFinished())
                    hooks.Status(2, player);
            }

            return false;
        }

        if (globals.PhaseReconnect() == 0)
        {
            if (Elapsed(9) > 8.0 && globals.Activity.Frames[9] != 0 && !hooks.BattleFinished()) hooks.Status(1, 0);
            bool exists = hooks.ConnectionExists(9);
            if ((!exists || (Elapsed(9) > 20.0 && unchecked(hooks.FrameNumber() - globals.Activity.Frames[9]) > 20u))
                && globals.Activity.Frames[9] != 0 && globals.AutoRestart() != 0)
            {
                hooks.SaveServerFailure();
                return true;
            }
        }

        return false;
    }
}
