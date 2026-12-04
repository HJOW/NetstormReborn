// 실제 Game의 현재 HTML 공장과 진행 창을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 로그인 등이 공유하는 진행 HTML의 Game 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 UI 소유자의 실제 진행 창을 얻는다.</summary>
    private HostMissionLoading NativeMissionLoading() => new(
        _mainMenu ?? throw new InvalidOperationException("진행 안내의 실제 메뉴 없음"),
        _htmlWindows ?? throw new InvalidOperationException("진행 안내의 실제 HTML 창 없음"),
        _htmlFactory ?? throw new InvalidOperationException("진행 안내의 실제 HTML 공장 없음"),
        () => _menuDirty = true);

    /// <summary>이미 원문 BYTE로 서식화한 메시지를 현재 진행 창에 표시하고 serial을 반환한다.</summary>
    public uint ShowNativeLoginWaiting(string formatted)
    {
        var windows = _htmlWindows ?? throw new InvalidOperationException("진행 안내의 실제 HTML 창 없음");
        windows.SetMapView(NativeMapView);
        return NativeMissionLoading().Show(formatted, () => TranslateNativeChatText("Cancel"));
    }

    /// <summary>현재 진행 창을 지연 정리하고 transient serial을 비운다.</summary>
    public void CloseNativeMissionLoading() => NativeMissionLoading().Close();
}
