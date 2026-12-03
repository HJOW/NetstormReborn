using Netstorm.Client.Host;

// 참가자 생성의 상태 효과를 현재 실제 메시지 보드에 전달한다.
namespace Netstorm.Client;

/// <summary>같은 실제 UI의 참가자 상태 표시와 제거를 선택한다.</summary>
public static class ClientMetaParticipantStatus
{
    /// <summary>원문처럼 매 호출 현재 보드를 얻어 parameter 0인 상태를 표시하거나 제거한다.</summary>
    public static void Set(Func<HostWarningMessages> current, int kind, uint participant, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(current);
        HostWarningMessages board = current() ?? throw new InvalidOperationException("메타 참가자의 현재 메시지 보드 미설치");
        if (enabled) board.BattleStatus(kind, unchecked((int)participant), 0);
        else board.Remove(kind, unchecked((int)participant), 0);
    }
}
