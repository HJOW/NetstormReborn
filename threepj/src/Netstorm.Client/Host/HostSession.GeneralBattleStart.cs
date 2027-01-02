using Netstorm.Core.Original;

// 일반 Login 완료가 같은 Core·Template·실제 metadata·현재 시각을 소비한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSessionLogin.inc의 InitializeGeneral과 같은 실제 일반 시작 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 월드의 실제 장치로만 일반 초기화를 수행한다. Login 완료/다음 상태는 이 함수가 합성하지 않는다.</summary>
    public void InitializeGeneralBattleStart(Action<uint> writeCore, Action<uint, uint, uint> status,
        Action<uint> queueAlliance, Action<uint, string> log, Action<string> assertion)
    {
        RequireGeneralBattleTerrainWorld();
        HostGeneralBattlePacketWriters writers = GeneralBattlePacketWriters;
        new RawOrdinaryBattleStart(new()
        {
            Players = PlayerRecords, Options = BattleOptions, Server = () => PlayerProcessClock.Server, Battle = () => OwnerMode.Battle,
            TemplateOwner = () => MissionPlayer.TemplateOwner, BattleOwner = () => MissionPlayer.BattleOwner,
            SpellCount = GameAux.SpellCountBox, SpellDeadline = GameAux.SpellDeadlineBox,
        }, new()
        {
            Core = () => Gameplay.CoreData.Read(MissionPlayer, OwnerMode.Challenge ? 1u : 0u,
                new() { Assertion = _ => assertion("_myCoreData == &lastKnownCoreData") }),
            WriteCore = writeCore, TouchFort = NotifyPlayerTemplateState, Status = status, QueueAlliance = queueAlliance,
            GameSeconds = () => PlayerProcessClock.Now, Log = log,
            BroadcastPlayer = owner =>
            {
                // 원문00491270의 각 송신 뒤 다음 현재 활성 BYTE를 다시 읽는다.
                for (int target = 1; target < 9; target++) if ((PlayerRecords[target * 180 + 0x50] & 1) != 0) writers.Metadata.SendPlayer(owner, target);
            },
        }).Run();
    }
}
