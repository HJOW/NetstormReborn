using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 전투 자원 프레임(원본 00486bc0)을 같은 월드의 실제 장치에 잇는다.
namespace Netstorm.Client.Host;

/// <summary>마법 결정·주기 SP 수입·간헐천 보충을 현재 월드에서 실행하는 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>수입 패킷의 크기다.</summary>
    private const int IncomePacketBytes = 11;

    /// <summary>수입 패킷의 종류 번호다. 사람이 보낸 돈은 0이다.</summary>
    private const byte IncomeKind = 2;

    /// <summary>현재 월드에서 자원 프레임을 한 번 실행한다.</summary>
    /// <remarks>
    /// 사용법: 월드 프레임 뒤에 프레임마다 한 번 부른다. 로그인 중이거나 기한 전이면 아무 일도 하지 않는다.
    /// 2026-12-25 2.470에서 추가했다. 근거: cpppj RawCampaignSession::RunBattleResources.
    /// </remarks>
    public void RunBattleResources()
    {
        if (_keepIsland is not null) return; // 21차 캠페인은 처음 놓은 간헐천만 쓰고 보충하지 않는다. 2026-12-29 DN 2.495
        ClientConstructionGlobals? owner = _worldConstructionConfirmOwner;
        RawBattleResourceFrame.Run(new()
        {
            Aux = GameAux, LoginEnd = () => LocalState.LoginEnd.Value, Now = () => PlayerProcessClock.Now,
            Boss = () => Gameplay.Authority.Boss, Battle = () => OwnerMode.Battle, Single = () => WorldGlobals.MissionPost,
            Editor = () => WorldGlobals.Editor, Owner = () => MissionPlayer.BattleOwner,
            Options = BattleOptions, Players = () => PlayerRecords,
        }, new()
        {
            Replenish = () => (owner ?? throw new InvalidOperationException("자원 프레임의 실제 건설 owner 미설치")).ReplenishNuggets(),
            Income = SendIncome,
            Predictable = () => ResourceServices().ConfigInt("predictableGeysers", 0) == 1,
            WallSeconds = () => ResourceServices().WallSeconds(),
            Budget = () => WorldGeyserBudget(_worldGeyserServices?.SkirmishPlayers?.Invoke() ?? 0, true),
            Density = () => RawWorldGeyser.Density(BattleOptions[17]), Spacing = () => RawWorldGeyserSpacing.Spacing(BattleOptions[6]),
            Whole = WorldGeyserWholeBounds, Partition = cell => WorldGeyserPartitionBounds(cell, 3),
            Count = CountGeysers, GeyserCount = () => SidLists.Geysers.Count,
            TypeCost = () => (_terrainPopTypes ?? throw new InvalidOperationException("자원 프레임의 실제 타입 미설치"))[checked((int)GameAux.GeyserType)].Cost,
            Choose = Game.Next, Populate = PopulateGeysers,
        });
    }

    /// <summary>이번 월드가 빌린 설정과 벽시각 장치를 돌려준다.</summary>
    private HostWorldGeyserServices ResourceServices() => _worldGeyserServices ?? throw new InvalidOperationException("자원 프레임의 실제 Game 하위 미설치");

    /// <summary>수입 통지를 서버에 보낸다. 서버는 받는 쪽의 돈을 늘리고 참가자에게 다시 알린다.</summary>
    /// <param name="target">받는 플레이어다.</param>
    /// <param name="source">보내는 플레이어다.</param>
    /// <param name="amount">금액이다.</param>
    private void SendIncome(uint target, uint source, int amount)
    {
        byte[] packet = [1, 0x6c, IncomePacketBytes, 0, unchecked((byte)target), unchecked((byte)source), IncomeKind, 0, 0, 0, 0];
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(7), amount);
        _ = SendMissionRequest(9, packet);
    }

    /// <summary>한 범위 안의 간헐천 수를 원문 탐색기의 순서와 중복 그대로 센다.</summary>
    /// <param name="area">셀 범위다.</param>
    /// <returns>현재 간헐천 타입의 수다.</returns>
    private uint CountGeysers(FortRandomRectangle area)
    {
        (float lowerX, float lowerY) = RawCursorPosition.TruncatePoint(area.Left, area.Top);
        (float upperX, float upperY) = RawCarrierDropPoint.Snap((area.Right, area.Bottom));
        var finder = new RawSquidFinder(Pool, _terrainHash ?? throw new InvalidOperationException("자원 프레임의 실제 공간 해시 미설치"),
            _terrainPopTypes ?? throw new InvalidOperationException("자원 프레임의 실제 타입 미설치"));
        uint count = 0;
        // 표면을 뺀 후보를 끝까지 돌며 현재 간헐천 타입만 센다.
        for (int sid = finder.Begin(new(RawFortObjectSave.FortSaveCoordinate(lowerX), RawFortObjectSave.FortSaveCoordinate(lowerY),
                 RawFortObjectSave.FortSaveCoordinate(upperX), RawFortObjectSave.FortSaveCoordinate(upperY)), 1); sid != 0; sid = finder.Next())
        {
            if (Pool.Slot(sid)[10] == GameAux.GeyserType)
            {
                count++;
            }
        }

        return count;
    }
}
