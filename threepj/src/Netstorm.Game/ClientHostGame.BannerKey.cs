using Netstorm.Client.Input;

namespace Netstorm.Client.Host; // 현재 미션의 소유권 표시 키를 같은 설정에 전달한다.

/// <summary>실제 Game의 소유권 표시 입력 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>준비된 미션에서 F7을 현재 시계와 설정에 연결한다.</summary>
    /// <param name="input">공통 UI가 소비하지 않은 키 사건이다.</param>
    /// <returns>현재 미션에서 F7을 소비했으면 참이다.</returns>
    private bool DispatchNativeMissionBannerKey(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != 0x760000u || (input.Code & InputCode.Release) != 0) return false;
        HostSession? session = _missionSession;
        if (_nativeLoadingActive || !NativeGameMenuSessionReady(session)) return false;
        return MissionBannerKey.Dispatch(input, _gameplay.HideBuildings, _surfaceGlobals.WorldRedraw,
            () => _clientClock.Clock.IsPaused(), () => ColorSortInput.OwnerTables.Enabled, () => (_startup ?? throw new InvalidOperationException("소유권 표시의 실제 설정 없음")).Configuration);
    }
}
