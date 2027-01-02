// 미션 HUD 왼쪽 생산 덱 틀을 실제 세션과 같은 트리에 부착한다.
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// R5-4c2 생산 덱 부착용 실제 호스트 장치다.
public sealed partial class ClientHostGame
{
    /// <summary>미션에 부착한 실제 생산 패널이다. 미션이 없으면 null이다.</summary>
    private HostProductionWindows? _missionProduction;
    /// <summary>미션 생산 패널이 공유하는 실제 장기 전역이다. 미션보다 오래 산다.</summary>
    private readonly ProductionMaintenanceGlobals _productionGlobals = new();
    /// <summary>생산 우클릭 About 메뉴의 실제 현재 본문/사건/주제다.</summary>
    private readonly GumpHelpState _productionHelpState = new();
    /// <summary>미션 생산 패널의 실제 우클릭 도움말 처리기다. 미션 진입 때 만든다.</summary>
    private GumpHelp? _productionHelp;
    /// <summary>실제 UI 등록표와 장기 GumpForm 통지 대여다.</summary>
    private HostGumpFormRuntime? _gumpFormRuntime;

    /// <summary>생산 파생의 부모 소실은 해당 패널에, 그 밖의 노드는 공통 수명에 전달한다.</summary>
    private void InitializeNativeGumpForms()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("Gump Form의 실제 메뉴 트리 없음")).Tree;
        _gumpFormRuntime = new HostGumpFormRuntime(_surfaceGlobals.Storage, tree, (token, parent) =>
        {
            if (_missionProduction?.Node(token) is null) return false;
            _missionProduction.ParentGone(token, unchecked((uint)parent));
            return true;
        }, () => _menuDirty = true);
    }

    /// <summary>미션 진입에 생산 덱 틀을 만들고 실제 HUD 왼쪽에 부착해 그린다.</summary>
    /// <remarks>2026-11-26 1.079에서 R5-4c2용으로 추가했다. 근거: cpppj RawProductionControls.cpp 184~186행의 예산/격자/배경 생성과 UberRootGump.cpp 86행의 생산 공장 부착, HudDock.cpp의 왼쪽 도킹이다. DN-MP-01 우클릭 메뉴 표시는 이 틀의 HELP 포인터로 검증한다.</remarks>
    private void EnsureMissionProductionDeck()
    {
        if (CurrentNativeMissionHud() is { } native)
        {
            var nativePanel = _missionProduction ?? throw new InvalidOperationException("현재 HUD의 실제 생산 공장 없음");
            var nativeTree = (_mainMenu ?? throw new InvalidOperationException("현재 HUD의 실제 공통 트리 없음")).Tree;
            var nativePanelRoot = HostUberRoot.RequireChild(nativeTree, native, native.Production, nativePanel.RootToken, nativePanel) as ProductionRootNode
                ?? throw new InvalidOperationException("현재 HUD의 실제 생산 자식 종류 불일치");
            nativePanel.SetPalette(_driver.Screen.LogicalPalette);
            nativePanel.Idle(nativePanelRoot.Budget);
            // 이 함수는 미션 본체 적재를 마친 BuildMissionSession이 부른다. 통합 HUD에서도 생산 유지 Idle을 켠다.
            // 꺼진 채면 메뉴로 시작한 미션의 덱에 다리 조각·유닛이 채워지지 않는다(2026-12-19 2.297). 편집 덱은 편집 설치가 따로 관리한다.
            if (_gameplay.World.Editor == 0) nativeTree.Lifetime.SetIdle(nativePanel.RootToken, true);
            _menuDirty = true;
            return;
        }
        if (_missionProduction is { RootToken: not 0 })
        {
            int height = _driver.Screen.Height;
            if (height > 80)
            {
                _missionProduction.Resize(height);
            }

            return;
        }

        uint token = CreateNativeProductionPanel();
        var panel = _missionProduction ?? throw new InvalidOperationException("생산 덱 실제 공장 결과 없음");
        var tree = (_mainMenu ?? throw new InvalidOperationException("생산 덱 실제 공통 트리 없음")).Tree;
        var root = panel.Node(token) as ProductionRootNode ?? throw new InvalidOperationException("생산 덱 실제 부모 없음");
        root.BaseWidth = root.Width = 80;
        float deckHeight = _driver.Screen.Height - 80;
        root.BaseHeight = root.Height = deckHeight;
        panel.Attach(token, 0, 0, tree.Create.Entries[0], 0);
        panel.Idle(root.Budget);
        // 실제 세션 적재가 끝난 뒤 원문 생산 유지 Idle을 켜 현재 기술의 재고·다리 조각 ContentForm을 갱신한다. (2026-12-18 2.273)
        tree.Lifetime.SetIdle(token, true);
        _menuDirty = true;
    }

    /// <summary>실제 생산 패널을 원문 Construct로 생성해 토큰을 돌려준다. 부착/크기는 호출한 HUD 부모가 정하며 반납된 이전 출력 대여만 먼저 정리한다.</summary>
    private uint CreateNativeProductionPanel()
    {
        if (_missionProduction is { RootToken: not 0 }) throw new InvalidOperationException("살아 있는 생산 패널의 공장 중복 호출");
        _missionProduction?.Dispose();
        _missionProduction = null;
        _productionHelp = null;
        var menu = _mainMenu ?? throw new InvalidOperationException("생산 덱의 실제 공통 트리 없음");
        var text = _htmlText ?? throw new InvalidOperationException("생산 덱의 실제 문자 owner 없음");
        var menus = _htmlMenus ?? throw new InvalidOperationException("생산 덱의 실제 메뉴 열 없음");
        var startup = _startup ?? throw new InvalidOperationException("생산 덱의 실제 시작 장면 없음");
        var tree = menu.Tree;
        var context = NativeProductionContext;
        _productionGlobals.BackgroundType = menu.BackgroundType;
        var help = new GumpHelp(tree.Create, _productionHelpState, new GumpHelpHooks
        {
            Node = tree.Node,
            Text = token => tree.ReadOwnedText(token),
            BeginMenu = _ => menus.Widgets.BeginVertical(0),
            Title = token => menus.Controls.AddTitle(Encoding.Latin1.GetBytes(tree.ReadOwnedText(token))),
            Entry = (_, _, topic, _, _, _) => menus.Controls.AddText(Encoding.Latin1.GetBytes(topic), 0, 0),
            AttachMenu = (x, y, parent) => { uint current = menus.Menu.TakeCurrent(); menus.Widgets.Attach(current, x, y, parent, 0); _menuDirty = true; },
            Sound = name => _missionAudio?.PlayGlobal(name),
        });
        _productionHelp = help;
        var devices = new HostProductionDevices
        {
            Now = () => _clock.NowSeconds,
            Sound = name => _missionAudio?.PlayGlobal(name),
            Tell = target => _menuInput?.ShowTell(target),
            ConfigInt = (key, fallback) => { int value = fallback; startup.Configuration.ReadInt(key, ref value); return value; },
            Translate = value => TranslateOuter(value),
            Changed = () => _menuDirty = true,
            BaseHandle = (token, code, first, second) => help.Handle(token, code, first, second),
            Redraw = (_, _) => _menuDirty = true,
            ClosePopups = () => _htmlMenus?.RequestClosePopups(() => _menuDirty = true),
            MenuInstances = () => _htmlMenus?.State.Instances ?? throw new InvalidOperationException("생산 구분선 실제 메뉴 수 미연결"),
            BindForm = (token, parent) => HostProductionFormBinding.Bind(_surfaceGlobals.Storage, tree, token, parent),
            Synchronize = () => ClientProductionSync.SynchronizeProductionControlContents(context),
            UpdateContents = () => context.Gameplay.RequireSession().UpdateProductionContents(),
            Maintenance = (panel, refresh) => context.Gameplay.RequireSession().MakeProductionMaintenance(_productionGlobals, panel, () => _clock.NowSeconds, refresh),
            CancelCursor = CancelNativeProductionCursor,
            Take = TakeNativeProductionContent,
            About = OpenNativeProductionAbout,
            // 생산 구분선도 미니맵과 같은 현재 입력과 Client의 실제 커서를 사용한다.
            Poll = Poll,
            Cursor = SelectNativeCursor,
        };
        var panel = new HostProductionWindows(tree, text, context, _productionGlobals, devices);
        // 부분 생성 실패도 같은 현재 소유자가 반납할 수 있도록 생성 전에 기록한다.
        _missionProduction = panel;
        uint token = panel.Construct();
        // 실제 세션 완전 적재와 생산 유지를 연결하기 전까지 루트 유지 Idle을 끈다. 예산 Idle은 그대로 둬 SP 표시를 갱신한다.
        tree.Lifetime.SetIdle(token, false);
        panel.SetPalette(_driver.Screen.LogicalPalette);
        _menuDirty = true;
        return token;
    }

    /// <summary>같은 현재 등록표에서 예산 창을 찾아 실제 가상 부착으로 갱신한다.</summary>
    private void RefreshNativeStormPower()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("SP 표시의 실제 현재 메뉴 장치 미연결")).Tree;
        StormPowerRefresh.Refresh(tree.Create.Entries, _productionGlobals.BudgetSerial, new()
        {
            Node = tree.Node,
            Push = tree.Tree.Push,
            Attach = (token, x, y, parent, mode) => (tree.TreeHooks.Attach ?? throw new InvalidOperationException("SP 표시의 실제 가상 부착 미연결"))(token, x, y, parent, mode),
        });
    }

    /// <summary>현재 생산 내용물의 정보를 같은 미션·메뉴·번역·음향 장치로 연다.</summary>
    private uint OpenNativeProductionAbout(InventoryItemNode item, ScreenPoint point, Func<uint, bool> affordable)
    {
        HostSession session = _gameplay.RequireSession();
        using var pin = _gameplay.PinCurrentRuntime(session);
        var menus = _htmlMenus ?? throw new InvalidOperationException("생산 정보의 실제 메뉴 없음");
        var startup = _startup ?? throw new InvalidOperationException("생산 정보의 실제 설정 없음");
        var types = _surfaceGlobals.Storage.Types;
        // 원문 바이트 문자열을 해독해 현재 언어로 번역한다.
        string TranslateBytes(string value) => TranslateNativeChatText(ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value)));
        return HostProductionAbout.Open(session, AssetTables.Definitions, menus, item, point, affordable, new()
        {
            Description = type => type < types.Count ? TranslateNativeChatText(types[(int)type].Description) : throw new ArgumentOutOfRangeException(nameof(type)),
            OwnerName = owner => (_nativeChatIdentity ?? throw new InvalidOperationException("생산 정보의 실제 소유자 이름 없음")).NameForOwner(owner),
            Translate = TranslateBytes,
            Substitute = value => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(startup.Configuration.SubstituteLocal(ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(value))))),
            HelpWord = () => _localState.HelpWord.Value,
            Sound = name => (_missionAudio ?? throw new InvalidOperationException("생산 정보의 실제 음향 없음")).PlayGlobal(name),
            Changed = () => _menuDirty = true,
        });
    }

    /// <summary>공통 xlat 표의 같은 현재 언어 번역이다. 없으면 원문을 보존한다.</summary>
    private string TranslateOuter(string value)
    {
        var startup = _startup ?? throw new InvalidOperationException("번역의 실제 시작 장면 없음");
        byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + (startup.Configuration.Configuration.Get("currentLanguage") ?? "english"));
        var table = bytes is null ? null : Netstorm.Assets.XlatTable.FromFileBytes(bytes);
        return table?.Translate(value) ?? value;
    }
}
