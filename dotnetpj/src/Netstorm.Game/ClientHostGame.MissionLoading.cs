// 실제 Game의 현재 HTML 공장과 진행 창을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 로그인·일반 전투·Edit 이관이 공유하는 선택된 실제 로딩 UI의 Game 장치다.</summary>
/// <remarks>2026-12-06 1.809 H-1f3c·H-1f3a3b3d2에서 단일 선택 로딩 UI 보유·반납 후 재호출 거부·자연 닫힘 관문을 결선했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Game이 소유하는 선택된 실제 로딩 UI 본체다.</summary>
    private HostMissionLoading? _nativeMissionLoading;

    /// <summary>현재 Game의 로딩 UI 수명이 이미 영구 반납됐는지다.</summary>
    private bool _nativeMissionLoadingRetired;

    /// <summary>현재 미션·전투 로딩 구간이 진행 중인지(원문 ClientPhase::LoadingMission 대응)다.</summary>
    private bool _nativeLoadingActive;

    /// <summary>현재 Game이 미션·전투 로딩 구간 안에 있는지 조회한다.</summary>
    public bool NativeLoadingActive => _nativeLoadingActive;

    /// <summary>현재 Game의 선택된 로딩 UI가 이미 반납됐는지 조회한다.</summary>
    public bool NativeMissionLoadingRetired => _nativeMissionLoadingRetired;

    /// <summary>현재 살아 있는 진행·로딩 창이 열려 있는지 조회한다.</summary>
    public bool NativeMissionLoadingOpen() => _nativeMissionLoading is { Retired: false } loading && loading.IsOpen;

    /// <summary>반납 전의 단일 선택 <see cref="HostMissionLoading"/> 장치를 반환하거나 최초 선택 시 생성한다.</summary>
    private HostMissionLoading EnsureNativeMissionLoading()
    {
        if (_nativeMissionLoadingRetired || _nativeMissionLoading is { Retired: true })
        {
            _nativeMissionLoadingRetired = true;
            throw new InvalidOperationException("이미 반납한 Game 로딩 UI 재호출");
        }
        return _nativeMissionLoading ??= new(
            _mainMenu ?? throw new InvalidOperationException("진행 안내의 실제 메뉴 없음"),
            _htmlWindows ?? throw new InvalidOperationException("진행 안내의 실제 HTML 창 없음"),
            _htmlFactory ?? throw new InvalidOperationException("진행 안내의 실제 HTML 공장 없음"),
            () => _menuDirty = true);
    }

    /// <summary>원문 State7 BeginLoading 관문에서 선택된 실제 로딩 UI 장치를 검증하고 로딩 구간으로 진입한다.</summary>
    public void BeginNativeLoading()
    {
        _ = EnsureNativeMissionLoading();
        _nativeLoadingActive = true;
        _menuDirty = true;
    }

    /// <summary>이미 원문 BYTE로 서식화한 메시지를 선택된 실제 진행 창에 표시하고 serial을 반환한다.</summary>
    public uint ShowNativeLoginWaiting(string formatted)
    {
        ArgumentNullException.ThrowIfNull(formatted);
        HostMissionLoading loading = EnsureNativeMissionLoading();
        (_htmlWindows ?? throw new InvalidOperationException("진행 안내의 실제 HTML 창 없음")).SetMapView(NativeMapView);
        return loading.Show(formatted, () => TranslateNativeChatText("Cancel"));
    }

    /// <summary>현재 진행 창을 지연 정리하고 transient serial을 비운다.</summary>
    public void CloseNativeMissionLoading() => EnsureNativeMissionLoading().Close();

    /// <summary>진행 창과 로그인 대기 창을 닫되 현재 로딩 구간 상태(_nativeLoadingActive)는 유지한다(State7 Cleanup용).</summary>
    private void CloseNativeLoadingUi()
    {
        if (!_nativeMissionLoadingRetired && _htmlMenus is not null && _localState.LoginProgressSerial.Value != 0)
            _htmlMenus.CloseHtmlSerial(_localState.LoginProgressSerial, () => _menuDirty = true);
        if (_nativeMissionLoading is { Retired: false } loading && loading.IsOpen) loading.Close();
    }

    /// <summary>State3/6 복귀·State7 실패·로그인 종료 관문에서 열린 진행 창을 자연 반납하고 로딩 구간을 닫는다.</summary>
    private void CloseNativeLoadingAtGate()
    {
        CloseNativeLoadingUi();
        _nativeLoadingActive = false;
    }

    /// <summary>선택된 실제 로딩 UI 수명을 영구 반납한다. 반납 뒤 Show/Close/BeginLoading/Retire 재호출은 거부한다.</summary>
    public void RetireNativeMissionLoading()
    {
        if (_nativeMissionLoadingRetired) throw new InvalidOperationException("이미 반납한 Game 로딩 UI 재호출");
        if (_htmlMenus is not null && _localState.LoginProgressSerial.Value != 0)
            _htmlMenus.CloseHtmlSerial(_localState.LoginProgressSerial, () => _menuDirty = true);
        if (_nativeMissionLoading is not null) _nativeMissionLoading.Retire();
        _nativeLoadingActive = false;
        _nativeMissionLoadingRetired = true;
    }

    /// <summary>Game Dispose에서 선택된 로딩 UI가 남아 있을 때만 멱등 반납한다.</summary>
    private void DisposeNativeMissionLoading()
    {
        if (!_nativeMissionLoadingRetired) RetireNativeMissionLoading();
    }
}
