using System.Text;

// 메타 State19에 현재 Game의 장기 전역을 직접 제공한다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/UberMeta.inc의 실제 State19 전역 결선이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 Game의 상태·화면·권한·Player·주변음·CS를 빌리며 상태를 변경하지 않는다.</summary>
    /// <returns>State19 본체가 그대로 사용할 실제 장기 전역이다.</returns>
    public ClientNativeMetaStateGlobals BindNativeMetaStateGlobals()
    {
        var parser = _htmlWindows?.Parser ?? throw new InvalidOperationException("State19의 실제 HTML 배경 없음");
        return new()
        {
            State = _localState.State, Background = parser.Globals.Background, CdPresent = _localState.MetaCdPresent,
            OwnerMode = _surfaceGlobals.Storage.OwnerMode, Authority = _gameplay.Authority, Pending = _localState.MetaPending,
            Player = _gameplay.Player, HudCommand = _localState.HudModeCommand, Ambient = _localState.AmbientSound,
            Challenge = _challenge,
        };
    }

    /// <summary>State19가 도달한 시점에 같은 Game의 실제 하위 장치를 선택한다.</summary>
    /// <returns>생성만으로 상태나 화면을 변경하지 않는 장치 묶음이다.</returns>
    public ClientNativeMetaStateHooks BindNativeMetaStateHooks() => new()
    {
        FortPalette = () => (_startup ?? throw new InvalidOperationException("State19 팔레트의 실제 설정 없음")).Configuration.PathSpec("fortPal"),
        ApplyPalette = path => ChangeNativeFortPalette(Encoding.UTF8.GetBytes(path + '\0')),
        Cleanup = CleanupNativeWorld, CheckCd = CheckNativeCdPresence, InitializeRenderer = InitializeNativeRendererView,
        Assertion = line => _surfaceGlobals.Storage.AssertDisplay("CS->listsInitialized", @".\State.cpp", line),
        // 직접 서버 접속이면 검색(34) 대신 입력 주소의 36으로 보낸다(2026-12-24 DN 2.439 DN-MPIP-1).
        Request = RequestNativeMetaStateFrom19,
        SelectCore = (owner, templateOwner) => _gameplay.CoreData.Select(_gameplay.Player, _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u, owner, templateOwner),
        CurrentFortPath = PrepareNativeMetaFortPath, LoadFort = LoadNativeMetaFort,
        LoadCore = (owner, minimum) => { ReadNativeMetaFortCore(owner, minimum); var session = PrepareNativeMetaWorld(); PrepareNativeMetaWorldDrawing(session); },
        Hud = (command, mode, _, _) => (_mainMenu ?? throw new InvalidOperationException("State19 HUD의 실제 트리 없음")).Tree.Input.Route(command, mode, 0, true),
        WallSeconds = _surfaceGlobals.WallSeconds, LoadNewsTime = LoadNativeChatNewsTime,
        BattleChannel = RefreshNativeMetaBattleChatMode,
        InputVisible = visible =>
        {
            uint current = _chatWindowGlobals.Current.Value;
            if (current != 0) NativeChatWindows.Geometry.SetInputVisible(current, visible);
        },
    };
}
