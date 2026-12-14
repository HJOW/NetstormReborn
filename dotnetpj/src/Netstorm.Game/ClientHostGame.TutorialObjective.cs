using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 실제 Game의 튜토리얼 목표 표시 호출자와 공통 노드 결선 영역이다.

/// <summary>매 프레임·화면 구성 뒤 지도 우측 하단에 다음 단계 조건을 갱신한다.
/// 근거: cpppj/src/client/UberGump.cpp의 UpdateTutorialObjective(CP1372, 매 프레임 Frame과 화면 구성 Compose 끝의 두 호출).</summary>
public sealed partial class ClientHostGame
{
    /// <summary>실제 공통 노드를 소유하는 목표 표시 본체다. 없으면 표시하지 않는다.</summary>
    private TutorialObjectiveGump? _nativeTutorialObjective;
    /// <summary>목표 표시 줄이 쓰는 실제 한 줄 Text 처리기다. 같은 Style 저장소를 HTML 본문과 공유한다.</summary>
    private TextGump? _tutorialObjectiveText;

    /// <summary>같은 실제 트리·저장소로 목표 표시 줄의 Text 처리기를 만든다. HTML 본문과 같은 Style 조각을 쓴다.</summary>
    private TextGump TutorialObjectiveText()
    {
        if (_tutorialObjectiveText is not null) return _tutorialObjectiveText;
        var tree = (_mainMenu ?? throw new InvalidOperationException("튜토리얼 목표의 실제 Gump 트리 없음")).Tree;
        var style = (_htmlText ?? throw new InvalidOperationException("튜토리얼 목표의 실제 Style 저장소 없음")).Style;
        var text = new TextGump(tree.Create, new TextGumpState(), tree.Factory, tree.Lifetime, tree.Collection, new GumpDrawState(), style,
            new() { Node = token => tree.Node(token) as TextGumpNode, BaseNode = tree.Node });
        return _tutorialObjectiveText = text;
    }

    /// <summary>같은 실제 트리·수명·선택·출력 경계로 목표 표시 호스트를 묶는다.</summary>
    private TutorialObjectiveGumpHosts TutorialObjectiveHosts()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("튜토리얼 목표의 실제 Gump 트리 없음")).Tree;
        TextGump text = TutorialObjectiveText();
        return new()
        {
            Create = color =>
            {
                uint token = tree.AllocateNode(new TextGumpNode());
                try { text.Construct(token, 0, 0, 0, 0); return token; }
                catch { tree.ReleaseUnregistered(token); throw; }
            },
            TryGetNode = token => tree.Node(token) is TextGumpNode node ? (node.Serial, (node.Flags & 0x10000u) == 0) : null,
            SetDisplayOnly = (token, serial, enabled) => tree.Events.SetDisplayOnly(token, serial, enabled),
            Kill = token => tree.Lifetime.Kill(token),
            AppendText = (token, bytes, context, length) => text.AppendText(token, bytes, context, length),
            Fit = (token, padWidth, padHeight) => text.Fit(token, padWidth, padHeight),
            Attach = (token, x, y, parent, mode) => tree.Tree.Attach(token, x, y, parent, mode),
        };
    }

    /// <summary>원본과 같은 위치(매 프레임 그리기 전, 화면 구성을 포함한 그리기 경로 안)에서 다음 단계 조건을 갱신한다.
    /// DN 그리기 경로가 수집·정렬·분배를 한 번에 수행하므로 두 원본 호출 지점을 한 번의 프레임 호출로 잇는다.
    /// 가림 관문은 <see cref="TutorialObjectiveGates"/>와 같다. 2026-12-15 2.191 DN-TUT-3a에서 팝업·메뉴 관문과 미션 밖 정리를 이었다.</summary>
    private void UpdateNativeTutorialObjective()
    {
        var menu = _mainMenu;
        // 메뉴 자체가 없으면 트리도 함께 사라졌으므로 참조만 버린다.
        if (menu is null) { _nativeTutorialObjective = null; return; }
        // 미션 밖·공장 미비에서는 이전 문구·노드·표시 전용 표식이 남지 않게 지운다. 원본 key.empty()의 Clear와 같다.
        // 2026-12-15 2.191 DN-TUT-3a에서 미반납 return을 정리로 바꿨다.
        if (_htmlText is null || _htmlWindows is null || _missionSession is null) { ClearNativeTutorialObjective(); return; }
        var tree = menu.Tree;
        GuideMissionRuntime? runtime = _nativeTutorialRuntime;
        // 원본의 팝업·대화창·HTML·지식/도움말·게임 메뉴 관문을 DN 소유로 읽는다. DN 지식 대화창·도움말(지식 주제) 창은
        // 같은 대화창·HTML 소유에 묶이며, 지식 카드·조각 메뉴 등 호스트 팝업은 controlled 메뉴 수로 읽는다.
        // 2026-12-15 2.191 DN-TUT-3a에서 MenusOpen을 더했다.
        var gates = new TutorialObjectiveGates.Conditions(
            EditionOk: tree.Create.Collection.Edition == OriginalEdition.Patch1078,
            Guided: runtime is not null && runtime.Guided,
            FramePresent: CurrentNativeTutorialFrame() is not null,
            DialogOpen: tree.LifeState.CurrentDialog != 0 || tree.LifeState.DialogCount != 0,
            HtmlOpen: _htmlWindows.State.Instances != 0,
            GameMenuOpen: NativeGameMenuOpen(),
            MenusOpen: (_htmlMenus?.State.Instances ?? 0) != 0);
        if (!TutorialObjectiveGates.ShouldDisplay(gates)) { ClearNativeTutorialObjective(); return; }
        // 공식 초기 미션의 현재 단계·예약을 읽어 표시 바이트를 만든다. 대상이 아니면 지운다.
        // 관문을 통과했으면 Guided이므로 runtime은 null이 아니다.
        byte[]? bytes = TutorialObjectiveFrame.TryResolve(runtime!.Init.Name, runtime.Gate, runtime.Mode, TranslateNativeChatText);
        if (bytes is null) { ClearNativeTutorialObjective(); return; }
        BitmapFont font = tree.Fonts.Get(0);
        PaletteColorTable palette = _driver.Screen.Colors();
        _nativeTutorialObjective ??= new TutorialObjectiveGump();
        _nativeTutorialObjective.Sync(TutorialObjectiveHosts(), tree.Create.Entries[0], font, bytes, NativeMapView(),
            unchecked((byte)palette.Basic[7]), unchecked((byte)palette.Basic[0]));
    }

    /// <summary>목표 표시 노드가 있으면 지운다. 없으면 아무 것도 하지 않는다.</summary>
    private void ClearNativeTutorialObjective()
    {
        TutorialObjectiveGump? gump = _nativeTutorialObjective;
        if (gump is null || _mainMenu is null) return;
        gump.Clear(TutorialObjectiveHosts());
        _nativeTutorialObjective = null;
    }
}
