using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// checkpoint 뒤 실제 커서가 같은 실제 세션의 취득·취소·조회·위치 본체를 사용하도록 준비한다.
namespace Netstorm.Client.Host;

// 기존 Editor의 실제 커서 장치를 준비한다. DI-3 커서 호출자와 같은 장치를 잇는다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>정상 완료된 checkpoint의 같은 세션에 실제 커서 본체를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 Cursor 단계에서 원문 위치(여섯 중 여섯째)에 호출한다. 같은 실제 자산·글자·Renderer·커서·메뉴와 연결하며 선택과 같은 강조 몸체를 빌리며 나머지 UI·프로세스 하위는 R6 명시 실패로 남긴다.</remarks>
    public void PrepareNativeCursorWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("커서 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("커서 준비의 같은 완료 checkpoint와 Runtime 필요");
        var menu = _mainMenu ?? throw new InvalidOperationException("커서 준비의 실제 메뉴 트리 미설치");
        var renderer = _nativeRendererDevices ?? throw new InvalidOperationException("커서 준비의 실제 Renderer 미설치");
        var highlight = _nativeUserHighlight ?? throw new InvalidOperationException("커서 준비의 실제 선택 강조 미설치");
        var effects = new CursorLifecycleHooks
        {
            // 선택과 같은 강조 몸체를 사용하며 반납된 세션이 새 세션의 상태를 바꾸지 못하게 한다.
            Highlight = mode =>
            {
                if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased)
                    throw new InvalidOperationException("커서 강조의 현재 실제 Session 반납 또는 교체");
                highlight.Highlight(mode);
            },
            SelectCursor = SelectNativeCursor,
            ClosePopups = () => (_htmlMenus ?? throw new InvalidOperationException("커서 팝업의 실제 메뉴 미설치")).RequestClosePopups(() => _menuDirty = true),
            Translate = TranslateOuter,
            Sound = name => (_missionAudio ?? throw new InvalidOperationException("커서 효과음의 실제 음향 미설치")).PlayGlobal(name),
        };
        HostCursorLifecycleAssets.Bind(effects, AssetTables, new GumpText(menu.Tree.Fonts));
        CursorPlacementHooks placement = renderer.CursorPrepareHooks();
        HostCursorPlacementAssets.Bind(placement, AssetTables, _surfaceGlobals.Storage.PlacementAssets().Geometry);
        // 현재 카메라 픽셀을 같은 커서 표시 전역이 직접 읽는다.
        _gameplay.CursorGlobals.Placement.SharedScreenOrigin = _gameplay.Camera.Snapshot.Pixels;
        session.BuildCursorDevices(_surfaceGlobals.Storage.Types, effects, placement);
    }
}
