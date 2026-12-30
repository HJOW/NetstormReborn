using System.Text;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>대전의 희생 보상 창을 실제 메뉴와 세션에 잇는다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>사제를 바친 제단의 보상 창을 연다.</summary>
    /// <param name="session">현재 전투 세션이다.</param><param name="dais">제단 SID다.</param>
    /// <remarks>cpppj RawCampaignSession::ShowSacrificeMenu와 같다. 2026-12-25 DN 2.460에서 추가했다.</remarks>
    private void ShowNativeSacrificeMenu(HostSession session, uint dais)
    {
        uint level = new NativeFortSaveVirtual(_surfaceGlobals).Level(dais);
        (_menuInput ?? throw new InvalidOperationException("희생 보상 창의 실제 Tell 없음")).ShowTell(HostSession.SacrificeMenuSection(dais, level));
    }

    /// <summary>이른 희생 안내를 사제 소유자에게 보낸다.</summary>
    /// <param name="owner">안내를 받을 소유자다.</param>
    private void SendNativeEarlySacrifice(uint owner) => ClientConstructionPacketSender.SendTell(_gameplay, _surfaceGlobals, _connections, owner,
        Encoding.Latin1.GetBytes("EarlySacrifice"), false);

    /// <summary>HTML 창의 기술 목록 메타를 현재 세션에 잇는다.</summary>
    /// <remarks>사용법: HTML 공장을 만든 뒤 한 번 부른다. 2026-12-25 DN 2.460에서 추가했다. 그 전에는 희생 보상 창을 열 수 없었다.</remarks>
    private void InitializeNativeSacrificeMenu()
    {
        var hooks = (_htmlFactory ?? throw new InvalidOperationException("희생 보상 창의 실제 HTML 공장 없음")).MetadataHooks;
        hooks.Tech = target => NativeTechnologyMenu().AppendAll(target);
        hooks.ThemeTech = (target, theme) => NativeTechnologyMenu().AppendTheme(target, theme);
    }

    /// <summary>현재 세션과 열린 메뉴 열로 기술 목록 작성기를 만든다.</summary>
    private Gump.TechnologyListMenu NativeTechnologyMenu()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("기술 목록의 현재 Session 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("기술 목록의 실제 메뉴 없음");
        var virtuals = new NativeFortSaveVirtual(_surfaceGlobals);
        return session.CreateSacrificeTechnologyMenu(_surfaceGlobals.Storage.Types, new SacrificeMenuDevices
        {
            Translate = TranslateNativeChatText,
            Item = (label, command, parameter, enabled) => menus.Controls.AddText(Encoding.Latin1.GetBytes(label), command, parameter, true, enabled, false),
            Separator = menus.Controls.AddSeparator, Reference = target => menus.Widgets.Reference(menus.Menu.Current(), target),
            Rank = () => _gameplay.CoreData.Read(_gameplay.Player, _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u,
                new() { Assertion = line => ErrorLog.RecordAssertion("_myCoreData == &lastKnownCoreData", ".\\Player.cpp", line) }).Span[4],
            MaximumRank = NativeMaximumRank, Assertion = line => ErrorLog.RecordAssertion("level", @"\Ns\O\Ui.cpp", line),
        }, virtuals.Level);
    }

    /// <summary>보상 창에서 고른 기술·업그레이드·스톰 파워를 현재 세션의 서버 요청으로 보낸다.</summary>
    /// <param name="input">일반 입력 사건이다.</param><returns>보상 선택 명령이면 참이다.</returns>
    private bool DispatchNativeRitualChoice(InputEvent input)
    {
        if (!RitualChoiceInput.IsCommand(input.Code & 0x03ffffffu)) return false;
        if (_nativeLoadingActive || _missionSession is not { } session) return true;
        return session.DispatchRitualChoice(input, line => ErrorLog.RecordAssertion("dais", @"\Ns\O\UserInput.cpp", line));
    }
}
