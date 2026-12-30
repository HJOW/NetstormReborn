using Netstorm.Core.Original;

// cpppj ClientMain의 PollBattleResources 호출(원문 439b34) 자리의 결선이다. 2026-12-25 DN 2.470
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>마법 결정·주기 SP 수입·간헐천 보충의 기한을 확인하고 만료된 일을 처리한다.</summary>
    /// <remarks>
    /// 사용법: 제품 프레임이 월드 프레임 뒤, 전투 종료 판정 앞에 한 번 부른다. 게임이 일시 정지여도 부르며 기한은 게임 시각으로 잰다.
    /// 월드가 없는 메뉴에서도 같은 기한이 흐른다. 메뉴에서 미뤄진 기한이 첫 미션의 보충 시점을 정하기 때문이다.
    /// 2026-12-25 DN 2.470에서 추가했다. 근거: cpppj UberGump::PollBattleResources.
    /// </remarks>
    private void PollNativeBattleResources()
    {
        if (_missionSession is { } session)
        {
            session.RunPinnedWorldFrame(session.RunBattleResources);
            return;
        }

        if (!_gameplay.PlayerRecords.Initialized)
        {
            return;
        }

        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        byte[] options = _gameplay.BattleOptions;
        RawBattleResourceFrame.Run(new()
        {
            Aux = _gameplay.GameAux, LoginEnd = () => _localState.LoginEnd.Value, Now = () => _clientClock.Frame.Value.Game,
            Boss = () => _gameplay.Authority.Boss, Battle = () => storage.OwnerMode.Battle, Single = () => _gameplay.World.MissionPost,
            Editor = () => _gameplay.World.Editor, Owner = () => _gameplay.Player.BattleOwner,
            Options = options, Players = () => _gameplay.PlayerRecords.Records,
        }, new()
        {
            // 메뉴에는 결정이나 간헐천을 놓을 월드가 없다. 기한과 횟수만 흐르고 배치는 하지 않는다.
            Replenish = () => { },
            Predictable = () => ReadNativeGeyserConfig("predictableGeysers", 0) == 1,
            WallSeconds = _surfaceGlobals.WallSeconds,
            Budget = () => RawWorldGeyserBounds.Budget(storage.Pool.Edition, storage.OwnerMode.Battle, _gameplay.PlayerRecords.Records.Span, options, 0, true),
            GeyserCount = () => storage.SidLists.Geysers.Count,
            TypeCost = () => storage.Types[checked((int)_gameplay.GameAux.GeyserType)].Cost,
            Whole = () => default,
            Populate = (_, _, _, _) => { },
        });
    }
}
