using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Mission; // 튜토리얼 목표의 매 프레임 표시 판정 영역이다.

/// <summary>공통 gate를 읽어 표시할 조건 또는 대기 문구의 표시 바이트를 만든다. 원본 진행 판정을 바꾸지 않는다.
/// 근거: cpppj/src/client/UberGump.cpp의 UpdateTutorialObjective(CP1372) 가운데 CurrentKey→번역→표시 결선.</summary>
public static class TutorialObjectiveFrame
{
    /// <summary>공식 미션의 현재 단계·예약을 읽어 표시 바이트를 돌려준다. 표시 대상이 아니면 null이다.</summary>
    /// <param name="missionName">현재 미션의 실제 이름이다.</param>
    /// <param name="gate">현재 미션이 진행에 사용하는 게이트다.</param>
    /// <param name="editing">원본 미션 편집 모드다.</param>
    /// <param name="translate">현재 언어의 번역 조회다. 영어 키를 받아 표시 문장을 돌려준다.</param>
    /// <returns>표시 바이트이며 표시 대상이 아니면 null이다.</returns>
    public static byte[]? TryResolve(string missionName, MissionFrameGateState gate, uint editing, Func<string, string> translate)
    {
        ArgumentNullException.ThrowIfNull(missionName); ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(translate);
        // 완료 섹션·데모·편집·미시작은 빈 안내다.
        string? key = TutorialObjectiveCatalog.CurrentKey(missionName, gate, editing);
        if (key is null) return null;
        // 현재 번역 결과를 원본 표시 바이트로 바꾼다.
        return ExtendedText.EncodeDisplayText(translate(key));
    }
}
