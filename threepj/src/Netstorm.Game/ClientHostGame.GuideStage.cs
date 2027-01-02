using Netstorm.Client.Mission;

namespace Netstorm.Client.Host; // 현재 미션 대본의 안내와 실제 창·정지 수명을 연결한다.

/// <summary>Guide의 단계 안내를 실제 HTML과 현재 시계에 전달한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>미션에 실제 섹션이 있을 때 같은 대본을 사용해 창을 열고 원본처럼 생성 여부 0 또는 1을 돌려준다.</summary>
    private uint ShowNativeMissionSection(MissionScript? mission, string section) => ShowNativeMissionSection(mission, section, out _);

    /// <summary>같은 섹션 창을 열고 만든 창의 serial도 돌려준다.</summary>
    /// <param name="mission">현재 미션 대본이다.</param>
    /// <param name="section">섹션 이름이다.</param>
    /// <param name="serial">만든 창의 serial이며 만들지 않았으면 0이다.</param>
    /// <returns>창을 만들었으면 1, 아니면 0이다.</returns>
    private uint ShowNativeMissionSection(MissionScript? mission, string section, out uint serial)
    {
        serial = 0;
        if (mission is null) throw new InvalidOperationException("안내의 현재 미션 대본 없음");
        if (mission.Section(section) is null) return 0;
        var windows = _htmlWindows ?? throw new InvalidOperationException("안내의 실제 HTML 창 없음");
        var factory = _htmlFactory ?? throw new InvalidOperationException("안내의 실제 HTML 공장 없음");
        windows.SetMapView(NativeMapView);
        // 21차 캠페인의 승패 창에는 이번 판의 실적을 넣는다. 2026-12-29 DN 2.495, 2027-01-01 DN 2.524(패배 창과 스톰파워)
        int best = _missionSession?.KeepIsland is not null && string.Equals(mission.Name, KeepIslandStages.EndlessName, StringComparison.OrdinalIgnoreCase) ? KeepIslandBest : 0;
        var result = factory.ShowTell(section, 0, name => mission.Section(name) is { } body ? KeepIslandText.Result(body, _missionSession?.KeepIsland?.Waves, name, KeepIslandTemplate, best) : null);
        serial = result.Serial; _menuDirty = true; return result.Serial != 0 ? 1u : 0u;
    }

    /// <summary>현재 일시 팝업을 원본처럼 닫고 같은 메뉴를 다시 그린다.</summary>
    private void CloseNativeGuidePopups() => (_htmlMenus ?? throw new InvalidOperationException("안내의 실제 팝업 장치 없음"))
        .RequestClosePopups(() => _menuDirty = true);

    /// <summary>마지막으로 연 단계 안내·미션 결과 창의 serial이다. 이 창은 확인 단추로만 닫는다.</summary>
    /// <remarks>근거: cpppj UberGump.cpp의 `ClientPhase::Briefing`은 ESC를 무시한다. 2026-12-25 DN 2.466에서 추가했다.</remarks>
    private uint _nativeBriefingSerial;

    /// <summary>단계 안내 또는 미션 결과 창을 열고, ESC로 닫지 않을 창으로 기억한다.</summary>
    /// <param name="mission">현재 미션 대본이다.</param>
    /// <param name="section">섹션 이름이다.</param>
    /// <returns>창을 만들었으면 1, 아니면 0이다.</returns>
    /// <remarks>결과 창은 cpppj에서 ESC로 닫히지만, 닫으면 다음 미션 단추를 잃으므로 DN은 전처럼 남긴다. 2026-12-25 DN 2.466에서 추가했다.</remarks>
    private uint ShowNativeBriefingSection(MissionScript? mission, string section)
    {
        uint shown = ShowNativeMissionSection(mission, section, out uint serial);
        if (shown != 0) _nativeBriefingSerial = serial;
        return shown;
    }

    /// <summary>같은 Guide의 현재 단계 안내·결과·정지 소유권을 적용한다.</summary>
    private void ShowNativeGuideStage(GuideMissionRuntime? runtime, MissionScript? mission)
    {
        if (runtime is null || !runtime.Guided) throw new InvalidOperationException("현재 단계 안내의 실제 Guide 없음");
        GuideStagePresentation.Show(runtime, section => ShowNativeBriefingSection(mission, section), CloseNativeGuidePopups,
            () => _clientClock.Clock.IsPaused(), PushNativeGamePause);
    }
}
