using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// cpppj ClientMain의 PollBattleCompletion 호출(원문 439b3e) 자리의 결선이다. 2026-12-23 DN 2.394
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    // 종료 판정 전에 기다리는 프레임 수(원문 0055a44c)다. 판정이 끝날 때만 판정기가 지운다.
    private readonly UIntBox _battleSettleFrames = new();

    /// <summary>네트워크 전투의 승리·패배·무승부를 판정하고 끝났으면 결과를 적어 전투에서 나간다.</summary>
    /// <remarks>
    /// 사용법: 제품 프레임이 월드 프레임 뒤에 한 번 부른다. 단독 미션·메타맵·편집기에서는 아무 것도 하지 않는다.
    /// 결과 창(BattleOver)은 나가기 명령이 예약하는 State6 복귀가 띄운다. 2026-12-23 DN 2.394에서 추가했다.
    /// </remarks>
    private void PollNativeBattleCompletion()
    {
        if (_missionSession is not { HasCampaignTransport: true } session || session.OwnerMode.Challenge || !session.OwnerMode.Battle
            || _gameplay.World.MissionPost || _gameplay.World.Editor != 0 || session.MissionPlayer.PlayerKnown == 0) return;
        session.RunBattleCompletionFrame(_localState.CaptureEnd, _battleSettleFrames, _stateResources.Music.ResultStateBox, new BattleCompletionFrameHooks
        {
            WallSeconds = () => _surfaceGlobals.WallSeconds(),
            CurrentDialog = () => _mainMenu?.Tree.LifeState.CurrentDialog ?? 0u,
            Assertion = (expression, file, line) => _surfaceGlobals.Storage.AssertDisplay(expression, file, line),
            DeleteSavedState = DeleteNativeSavedState,
            RejectDraw = session.RejectDraw,
            QueueMainMenu = () => _driver.Input.PushCommand(MissionGuideInput.LeaveBattleCommand, 1, 1),
        });
    }
}
