using System.Globalization;

// 최초 Edit 이관 로딩 창을 같은 HTML 진행 창과 화면 출력에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>
/// DN-EDLOAD-2의 실제 Game 표시 장치다. 이관이 필요할 때만 시작하고 복사 진행4개/마지막에서 같은 창만 갱신한다.
/// 2026-12-05 1.792에서 CP1440 계약(Loading/Please Wait, 0%~100%, Cancel 생략, 복사 전 출력)을 DN에 옮겼다.
/// 실제 Present는 같은 프레임의 메뉴 그리기와 화면 출력을 한 번 실행하며 게임 논리/난수 루프를 다시 돌리지 않는다.
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Edit 이관 안내를 표시 중인지다. 중복 시작은 같은 창을 갱신한다.</summary>
    private bool _nativeEditImportLoading;

    /// <summary>HostEditorSelection이 공유할 시작·진행·닫기 장치를 만든다.</summary>
    public EditorImportLoading NativeEditorImportLoading() =>
        new(StartNativeEditImportLoading, UpdateNativeEditImportLoading, CloseNativeEditImportLoading);

    /// <summary>복사 전0% 창을 만들고 같은 프레임 화면까지 출력한다.</summary>
    private void StartNativeEditImportLoading()
    {
        _nativeEditImportLoading = true;
        ShowNativeEditImportLoading(0, 0, forceZero: true);
        WriteNativeDiagnosticLog(29, "Edit catalog loading: presented 0%\n");
    }

    /// <summary>현재 완료 수/분모로 같은 창의 퍼센트만 갱신하고 화면까지 출력한다.</summary>
    /// <param name="done">복사 성공 수다.</param>
    /// <param name="total">실제 복사 대상 수다.</param>
    private void UpdateNativeEditImportLoading(int done, int total)
    {
        if (!_nativeEditImportLoading) return;
        ShowNativeEditImportLoading(done, total, forceZero: false);
        WriteNativeDiagnosticLog(29, "Edit catalog progress: completed=" + done + " total=" + total + "\n");
    }

    /// <summary>현재 이관 창만 지연 정리하고 목록 표시로 돌아가게 한다.</summary>
    private void CloseNativeEditImportLoading()
    {
        if (!_nativeEditImportLoading) return;
        _nativeEditImportLoading = false;
        CloseNativeMissionLoading(); _menuDirty = true;
        WriteNativeDiagnosticLog(29, "Edit catalog loading: closed\n");
    }

    /// <summary>번역 문구와 퍼센트로 같은 HTML 창을 만들거나 갱신한 뒤 현재 화면을 한 번 출력한다.</summary>
    /// <param name="done">복사 성공 수다.</param>
    /// <param name="total">실제 복사 대상 수다. 0이면100%로 본다.</param>
    /// <param name="forceZero">시작 호출은 분모와 무관하게0%를 표시한다.</param>
    private void ShowNativeEditImportLoading(int done, int total, bool forceZero)
    {
        int percent = forceZero ? 0 : total == 0 ? 100 : Math.Min(100, done * 100 / total);
        string body = "~." + TranslateNativeChatText("Loading") + "\n" + TranslateNativeChatText("Please Wait")
            + " (" + percent.ToString(CultureInfo.InvariantCulture) + "%)";
        _ = ShowNativeLoginWaiting(body);
        _menuDirty = true;
        _gumpDrawing?.Draw();
        // 같은 프레임의 실제 출력까지 끝내 복사 전0%가 화면에 보이게 한다. 논리/입력 루프는 다시 돌리지 않는다.
        if (_batch is not null && _output is not null) PresentNativeImmediate();
        _driver.EndFrame();
    }
}
