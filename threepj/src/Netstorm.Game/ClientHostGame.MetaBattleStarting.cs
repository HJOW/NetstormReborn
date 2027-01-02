// 실제 Game의 State7 전투 준비 장치를 현재 Client 소유자에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타에서 일반 전투로 진입하는 State7 앞부분의 실제 Game 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 상태·배경·구역·시각·CD 상자를 변경하지 않고 빌린다.</summary>
    public ClientNativeBattleStartingGlobals BindNativeBattleStartingGlobals() => new()
    {
        State = _localState.State, ZonePending = _localState.ZonePending,
        Background = (_htmlWindows?.Parser ?? throw new InvalidOperationException("전투 State7의 실제 HTML 배경 없음")).Globals.Background,
        GameTicks = _localState.GameTicks, SourceType = _localState.SourceType, CdPresent = _localState.CdPresent,
    };

    /// <summary>현재 Game의 카메라·정리·CD·명령·모드·음향 장치를 순서대로 빌린다.</summary>
    /// <param name="beginLoading">실제 호스트의 로딩 상태 전환이다.</param>
    public ClientNativeBattleStartingHooks BindNativeBattleStartingHooks(Action beginLoading)
    {
        ArgumentNullException.ThrowIfNull(beginLoading);
        var startup = _startup ?? throw new InvalidOperationException("전투 State7의 실제 시작 자산 없음");
        return new()
        {
            BeginLoading = beginLoading,
            SelectDenominator = () => _gameplay.Camera.SelectDenominator(0, startup.Cloud.WorldRedrawBox),
            Cleanup = CleanupNativeWorld, CheckCd = CheckNativeCdPresence,
            RefreshCommands = () => { if (_nativeChatWindows is not null) HideNativeCommandWindow(); },
            SetBattle = () => { _surfaceGlobals.Storage.OwnerMode.Battle = true; _surfaceGlobals.Storage.Links.Battle = true; },
            StartBattleScene = () => _missionAudio?.StartScene(true),
        };
    }

    /// <summary>현재 State7에서 같은 Game 소유자의 전투 준비 앞부분을 실행한다.</summary>
    /// <param name="request">같은 진입의 실제 지역값이다.</param>
    /// <param name="beginLoading">실제 호스트의 로딩 상태 전환이다.</param>
    public void PrepareOwnedNativeBattleStarting(ClientNativeBattleStartingRequest request, Action beginLoading) =>
        ClientNativeBattleStarting.Prepare(BindNativeBattleStartingGlobals(), request, BindNativeBattleStartingHooks(beginLoading));
}
