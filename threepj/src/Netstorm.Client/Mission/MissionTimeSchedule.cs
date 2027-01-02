using Netstorm.Core.Original;

namespace Netstorm.Client.Mission; // 현재 미션의 실제 설정과 시간 안내 예약을 함께 준비한다.

/// <summary>원본 Start의 시간 안내 목록 생성과 첫 예약을 현재 미션에 연결한다.</summary>
public static class MissionTimeSchedule
{
    /// <summary>현재 섹션 순서를 대본에 쓰고 같은 시작 상태에서 첫 기한을 갱신한다.</summary>
    /// <param name="script">현재 로드된 실제 미션 설정이다.</param>
    /// <param name="runtime">목록 인덱스와 기한을 보유하는 같은 미션이다.</param>
    /// <param name="globals">시작 본체가 빌리는 현재 전역이다.</param>
    public static void Initialize(MissionScript script, GuideMissionRuntime runtime, MissionStartGlobals globals)
    {
        ArgumentNullException.ThrowIfNull(script); ArgumentNullException.ThrowIfNull(runtime); ArgumentNullException.ThrowIfNull(globals);
        if (!script.Loaded || runtime.StartBody is not null) throw new InvalidOperationException("미션 시간 안내 시작의 대본 또는 수명 오류");
        var start = new RawMissionStart(OriginalEdition.Patch1078, runtime.Gate, runtime.State, globals,
            new MissionStartHooks { Get = key => script.Get(key) ?? "" });
        _ = script.Set("tellAtList", script.SectionNames("@"));
        start.RefreshTellAt();
        runtime.StartScript = script; runtime.StartBody = start;
    }
}
