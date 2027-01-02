using Netstorm.Assets;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Mission; // 현재 미션의 시간 안내를 원본 순서대로 실행한다.

/// <summary>시간 안내에 필요한 현재 세션·대본·UI 조회와 효과다.</summary>
public sealed class MissionTellAtHooks
{
    /// <summary>현재 로컬 소유자를 조회한다.</summary>
    public required Func<uint> LocalOwner { get; init; }
    /// <summary>해당 소유자의 사제가 죽었는지 조회한다.</summary>
    public required Func<uint, bool> PriestDead { get; init; }
    /// <summary>현재 대본의 시간 안내 목록을 조회한다.</summary>
    public required Func<string> List { get; init; }
    /// <summary>선택한 섹션을 표시하고 창 생성 여부를 반환한다.</summary>
    public required Func<string, bool> Tell { get; init; }
    /// <summary>창을 연 뒤 현재 일시 팝업을 닫는다.</summary>
    public required Action CloseTransient { get; init; }
}

/// <summary>현재 시간 안내 하나와 다음 예약을 같은 미션 상태에서 처리한다.</summary>
public static class MissionTellAt
{
    /// <summary>사제 검사와 표시를 먼저 실행하고, 다음 인덱스와 기한을 원본 순서대로 갱신한다.</summary>
    /// <param name="state">미션 시작과 공유하는 목록 인덱스다.</param>
    /// <param name="start">같은 상태와 대본을 사용하는 미션 시작 본체다.</param>
    /// <param name="gate">같은 미션의 실제 정지 소유자다.</param>
    /// <param name="hooks">현재 사제·대본·UI 장치다.</param>
    public static void Run(MissionStartState state, RawMissionStart start, MissionFrameGate gate, MissionTellAtHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(hooks);
        if (!hooks.PriestDead(hooks.LocalOwner()))
        {
            string item = ConfigNumbers.ListItem(hooks.List(), unchecked((int)state.TellAtIndex));
            if (hooks.Tell(item)) { hooks.CloseTransient(); gate.PauseForDialog(); }
        }
        state.TellAtIndex = unchecked(state.TellAtIndex + 1);
        start.RefreshTellAt();
    }
}
