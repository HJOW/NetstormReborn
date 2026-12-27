using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// checkpoint 뒤 실제 커서가 같은 실제 세션의 취득·취소·조회·위치 본체를 사용하도록 준비한다.
namespace Netstorm.Client.Host;

// 기존 Editor의 실제 커서 장치를 준비한다. DI-3 커서 호출자와 같은 장치를 잇는다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>완료된 Editor 또는 실행 중인 일반 전투 범위의 같은 세션에 실제 커서 본체를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 Cursor 단계에서 원문 위치(여섯 중 여섯째)에 호출한다. 같은 실제 자산·글자·Renderer·커서·메뉴와 연결하며 선택과 같은 강조 몸체를 빌리며 나머지 UI·프로세스 하위는 R6 명시 실패로 남긴다.</remarks>
    public void PrepareNativeCursorWorld() => PrepareNativeCursorWorld(RequireNativeWorldModulePreparation("커서"));

    /// <summary>이미 현재 월드로 확인된 세션에 같은 실제 커서 장치를 설치한다.</summary>
    /// <param name="session">현재 Game과 Runtime이 소유한 세션이다.</param>
    private void PrepareNativeCursorWorld(HostSession session)
    {
        if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased)
            throw new InvalidOperationException("커서 준비의 현재 실제 Session 필요");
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
            Translate = TranslateNativeChatText, // 폭을 재는 글도 그리는 글과 같은 표시 바이트여야 한다. 한글 경고가 오른쪽으로 밀리던 원인이다. 2026-12-27 2.485
            // Take 꼬리는 커서 그림 기준점이 아닌 현재 논리 마우스 입력을 다시 읽는다.
            Mouse = () => { var pointer = Poll(0xffff); return (pointer.X, pointer.Y); },
            Sound = name => (_missionAudio ?? throw new InvalidOperationException("커서 효과음의 실제 음향 미설치")).PlayGlobal(name),
        };
        HostCursorLifecycleAssets.Bind(effects, AssetTables, new GumpText(menu.Tree.Fonts));
        CursorPlacementHooks placement = renderer.CursorPrepareHooks();
        // 같은 세션의 Builder가 준비한 공급 본체에 원래 문자열 참조를 전달한다.
        placement.Describe = (ref string text, float x, float y, uint type, uint owner) =>
            session.EnergySupply.EvaluateCurrent(ref text, x, y, type, owner);
        // 같은 전체 게임 배치 본체의 결과와 그 호출이 갱신한 공간 차단 값을 함께 사용한다.
        placement.MayPlace = query =>
        {
            if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased)
                throw new InvalidOperationException("커서 배치의 현재 실제 Session 반납 또는 교체");
            var owner = _surfaceGlobals.Construction;
            bool allowed = owner.MayPlace(query);
            _gameplay.CursorGlobals.Placement.Obstruction = owner.PlacementState().Placement.BlockedRelation;
            return allowed ? 1u : 0u;
        };
        HostCursorPlacementAssets.Bind(placement, AssetTables, _surfaceGlobals.Storage.PlacementAssets().Geometry);
        BindNativeCursorGumpHooks(session, menu.Tree, placement);
        // 현재 카메라 픽셀을 같은 커서 표시 전역이 직접 읽는다.
        _gameplay.CursorGlobals.Placement.SharedScreenOrigin = _gameplay.Camera.Snapshot.Pixels;
        // GUI의 조회·수신은 재귀 Dispatch가 아닌 실제 대상의 직접 가상 처리다.
        uint HandleDropGump(uint token, uint code, uint first, uint second)
        {
            if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased) throw new InvalidOperationException("커서 내려놓기 Gump의 현재 실제 Session 반납 또는 교체");
            _ = menu.Tree.Node(token) ?? throw new ArgumentOutOfRangeException(nameof(token), "커서 내려놓기 Gump 토큰 없음");
            return (menu.Tree.InputHooks.Handle ?? throw new InvalidOperationException("커서 내려놓기 직접 Gump 미연결"))(token, code, first, second);
        }
        var dropping = new CursorDropHooks
        {
            GuiFlags = token => HandleDropGump(token, 0x0200005f, 0, 0),
            GuiReceive = (token, form) => { _ = HandleDropGump(token, 0x0200005e, unchecked((uint)form), 0); },
            ShowSp = ShowNativeFloatingSp,
            BattleRefresh = () => WriteNativeCursorSavedState(session),
        };
        // 생산 조각 유지 설정도 호출 시점의 실제 시작 설정에서 읽는다.
        var returning = new CursorReturnPieceHooks
        {
            ProductTimers = () =>
            {
                if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased) throw new InvalidOperationException("커서 조각 유지 설정의 Session 반납 또는 교체");
                return unchecked((uint)(_startup ?? throw new InvalidOperationException("커서 조각 유지 실제 설정 미연결")).Configuration.GetInt("useProductTimers"));
            },
        };
        // 같은 실제 연결의 서버 채널과 현재 Session만 사용한다.
        void SendConstruction(uint destination, byte[] packet)
        {
            if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased) throw new InvalidOperationException("커서 건설 송신의 Session 반납 또는 교체");
            // 건설 확정 요청은 단일 미션에서 로컬 서버가 다음 프레임에 처리한다. (2026-12-19 2.287)
            if (_gameplay.World.MissionPost) _ = session.SendMissionRequest(unchecked((int)destination), packet);
            else ClientConstructionPacketSender.SendRequest(_gameplay, _surfaceGlobals, _connections, destination, packet);
        }
        ApplyNativeCursorTextColors();
        session.BuildCursorDevices(_surfaceGlobals.Storage.Types, effects, placement, dropping, returning, SendConstruction);
    }

    /// <summary>커서가 같은 실제 트리의 최상위 대상·재귀 수신·게임 부모 SID를 조회하도록 연결한다.</summary>
    /// <param name="session">현재 Game의 같은 실제 Session이다.</param>
    /// <param name="tree">현재 HUD와 같은 실제 Gump 트리다.</param>
    /// <param name="placement">설치 전 실제 커서 배치 장치다.</param>
    /// <remarks>사용법은 커서 장치 조립 전에 호출한다. 트리 부모 토큰이 아닌 노드의 +24 게임 SID를 읽으며 반납된 Session의 호출은 거부한다.</remarks>
    private void BindNativeCursorGumpHooks(HostSession session, GumpButtonTree tree, CursorPlacementHooks placement)
    {
        // 장치가 보관될 때의 세션이 현재 세션과 다르면 새 트리에 접근하지 않는다.
        void RequireCurrent()
        {
            if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased)
                throw new InvalidOperationException("커서 Gump의 현재 실제 Session 반납 또는 교체");
        }
        placement.GumpAt = (x, y) => { RequireCurrent(); return tree.Events.PickTopLevel(new ScreenPoint(x, y)); };
        placement.Accept = (token, ev, first, second, hidden) => { RequireCurrent(); return tree.Events.Dispatch(token, ev, first, second, hidden != 0); };
        placement.Parent = token =>
        {
            RequireCurrent();
            return (tree.Node(token) ?? throw new ArgumentOutOfRangeException(nameof(token), "현재 Gump 부모 SID 조회 대상 없음")).Object;
        };
    }
}
