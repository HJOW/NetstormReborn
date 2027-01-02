using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// RU-4b 같은 지도 owner의 HUD 전역을 만든다. 0.993에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 메뉴 트리/화면과 FullDeck/MapRevision을 빌리는 HUD 전역이다. 미션보다 오래 산다.</summary>
    private HudDockGlobals? _hudDockGlobals;

    /// <summary>같은 실제 공통 트리/현재 Deck/MapRevision owner를 빌리는 HUD 전역이다.</summary>
    public HudDockGlobals NativeHudDockGlobals => _hudDockGlobals ?? throw new InvalidOperationException("실제 HUD 도킹 전역 미설치");

    /// <summary>같은 실제 메뉴/트리 저장소로 HUD 전역을 만들고 현재 지도 getter와 같은 owner를 공유한다.</summary>
    /// <remarks>2026-11-25 0.993에서 RU-4b용으로 추가했다. 근거: cpppj UberHud.inc 20행의 같은 MapViewRect/MapRevision owner 공유다.
    /// 도킹 처리기는 구분선을 만드는 ClientHostGame.HudDividers.cs가 월드마다 만들어 쓴다. 여기에 있던 처리기는 훅이 비었거나 예외였고
    /// 제품에서 부르는 곳이 없어 2026-12-27 2.485 DN-EXP-H-06에서 지웠다.</remarks>
    private void InitializeNativeHudDock()
    {
        if (_hudDockGlobals is not null) throw new InvalidOperationException("HUD 도킹 전역 중복 설치");
        var menu = _mainMenu ?? throw new InvalidOperationException("HUD 도킹의 실제 공통 트리 없음");
        // FullDeckBox와 MapRevision은 생성자에 같은 owner를 직접 넘기므로 사본이나 기본 viewport를 만들지 않는다.
        _hudDockGlobals = new HudDockGlobals(menu.Tree.Create, menu.Tree.TreeState, _gameplay.FullDeckBox, _gameplay.MapRevision);
    }
}
