// State3와 Fort checkpoint가 같은 실제 사용자 파일 reader를 빌린다.
namespace Netstorm.Client.Host;

/// <summary>현재 장기 Client와 Windows 실제 FILE을 원문 저장 상태 판독 부모에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>원문 옵션→실제 reader→현재 벽시각→번역/서식→동적 HTML 질문을 같은 실제 Game에 실행한다.</summary>
    public uint CheckNativeStartupState()
    {
        var startup = _startup ?? throw new InvalidOperationException("State startup의 실제 시작 설정 없음");
        return Netstorm.Core.Original.RawStartupStateCheck.CheckStartupState(new()
        {
            // 안내 조회는 저장 시각 판정만 한다. 실제 재접속(RequestNativeBattleReconnect)이 같은 파일을 다시 읽어 반영한다(2026-12-22 2.378).
            ConfigInt = key => startup.Configuration.GetInt(key), ReadSavedState = InspectNativeSavedState, WallSeconds = _surfaceGlobals.WallSeconds,
            Translate = TranslateNativeChatText, FormatButtons = StartupStateText.FormatButtons, FormatWarning = StartupStateText.FormatWarning,
            Tell = (body, width, height) => { (_htmlFactory ?? throw new InvalidOperationException("재접속 질문의 실제 HTML 공장 없음")).Factory.Show(body, 0, width, height); _menuDirty = true; },
        });
    }
    /// <summary>복구 안내용 조회다. 현재 Player/Core/pending 이름을 바꾸지 않고 저장 벽시각만 돌려준다.</summary>
    /// <returns>파일의 signed 저장 벽시각이다. 없거나 부적합하면 0이다.</returns>
    /// <remarks>2026-12-22 2.378, DN-CP1526-1.</remarks>
    public int InspectNativeSavedState()
    {
        var startup = _startup ?? throw new InvalidOperationException("저장 상태 판독의 실제 시작 파일 장치 없음");
        return SavedStateFileRead.Read(_surfaceGlobals, _stateResources.FortNames, startup.Files, SavedStatePath(),
            () => new WindowsBaseFileDevice(), inspect: true);
    }
    /// <summary>부재 관문/부분 읽기/복구 슬롯과 현재 Player/Core/pending 이름을 같은 사용자 파일에서 처리한다.</summary>
    public int ReadNativeSavedState()
    {
        var startup = _startup ?? throw new InvalidOperationException("저장 상태 판독의 실제 시작 파일 장치 없음");
        return SavedStateFileRead.Read(_surfaceGlobals, _stateResources.FortNames, startup.Files, SavedStatePath(),
            () => new WindowsBaseFileDevice(), pendingAssertion: () => ErrorLog.Note("저장상태 pending 이름 점 진단"));
    }
}
