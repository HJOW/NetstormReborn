using Netstorm.Core.Original;

namespace Netstorm.Client.Input; // 일반 미션의 소유권 표시 키를 현재 설정에 연결한다.

/// <summary>F7을 원본 표시 키와 같은 설정 변경 통지에 전달한다.</summary>
public static class MissionBannerKey
{
    /// <summary>현재 키가 F7이면 정지 관문 뒤 실제 설정을 읽고 쓴다.</summary>
    /// <param name="input">공통 UI 관문을 통과한 키 사건이다.</param>
    /// <param name="hidden">같은 현재 건물 숨김 전역이다.</param>
    /// <param name="redraw">같은 현재 월드 갱신 전역이다.</param>
    /// <param name="paused">현재 시계의 정지 여부다.</param>
    /// <param name="enabled">현재 소유권 색상표의 실제 표시 값이다.</param>
    /// <param name="configuration">현재 게임의 설정 소유자를 가져온다.</param>
    /// <returns>F7을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, UIntBox hidden, UIntBox redraw, Func<bool> paused, Func<uint> enabled, Func<ConfigInterface> configuration)
    {
        if ((input.Code & 0x03ffffffu) != 0x760000u || (input.Code & InputCode.Release) != 0) return false;
        return ViewKeyInput.Dispatch(input, hidden, redraw, new()
        {
            Paused = paused,
            UseBanners = enabled,
            WriteBanners = value => configuration().SetInt("useBanners", unchecked((int)value))
        });
    }
}
