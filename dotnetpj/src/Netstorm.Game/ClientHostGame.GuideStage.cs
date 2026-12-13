using Netstorm.Client.Mission;

namespace Netstorm.Client.Host; // 현재 미션 대본의 안내와 실제 창·정지 수명을 연결한다.

/// <summary>Guide의 단계 안내를 실제 HTML과 현재 시계에 전달한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>미션에 실제 섹션이 있을 때 같은 대본을 사용해 창을 열고 원본처럼 생성 여부 0 또는 1을 돌려준다.</summary>
    private uint ShowNativeMissionSection(MissionScript? mission, string section)
    {
        if (mission is null) throw new InvalidOperationException("안내의 현재 미션 대본 없음");
        if (mission.Section(section) is null) return 0;
        var windows = _htmlWindows ?? throw new InvalidOperationException("안내의 실제 HTML 창 없음");
        var factory = _htmlFactory ?? throw new InvalidOperationException("안내의 실제 HTML 공장 없음");
        windows.SetMapView(NativeMapView);
        var result = factory.ShowTell(section, 0, mission.Section);
        _menuDirty = true; return result.Serial != 0 ? 1u : 0u;
    }

    /// <summary>현재 일시 팝업을 원본처럼 닫고 같은 메뉴를 다시 그린다.</summary>
    private void CloseNativeGuidePopups() => (_htmlMenus ?? throw new InvalidOperationException("안내의 실제 팝업 장치 없음"))
        .RequestClosePopups(() => _menuDirty = true);

    /// <summary>같은 Guide의 현재 단계 안내·결과·정지 소유권을 적용한다.</summary>
    private void ShowNativeGuideStage(GuideMissionRuntime? runtime, MissionScript? mission)
    {
        if (runtime is null || !runtime.Guided) throw new InvalidOperationException("현재 단계 안내의 실제 Guide 없음");
        GuideStagePresentation.Show(runtime, section => ShowNativeMissionSection(mission, section), CloseNativeGuidePopups,
            () => _clientClock.Clock.IsPaused(), PushNativeGamePause);
    }
}
