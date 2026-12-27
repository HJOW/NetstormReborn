using Netstorm.Core.Original;

// 의식의 대기 결과를 현재 세션의 기술·보상·안내에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>전투 프레임 끝의 Player 결과 알림을 실제 세션 장치로 실행한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 플레이어의 대기 결과를 한 번 처리한다. 전투가 아니거나 대기값이 없으면 아무것도 하지 않는다.</summary>
    /// <param name="tell">이름 붙은 안내를 띄우는 실제 메뉴 장치다.</param>
    /// <remarks>근거: cpppj RawCampaignSession.cpp의 NotifyPlayerResults다. 2026-12-27 DN 2.484(DN-EXP-F-02)에서 추가했다.</remarks>
    public void NotifyPlayerResults(Action<string> tell)
    {
        ArgumentNullException.ThrowIfNull(tell);
        RawPlayerNotification.Notify(new()
        {
            Known = () => Gameplay.Player.PlayerKnown != 0, Battle = () => OwnerMode.Battle, Owner = () => Gameplay.Player.BattleOwner,
            NoIslandType = () => BridgeState.NoIslandType, NuggetType = () => GameAux.NuggetTypeBox.Value,
            Players = () => PlayerRecords, Technology = PlayerWorld.CurrentTechnology,
            Weight = core => ClientMetaCoreWeight.Weight(core.Span, () => ResultTypes.Count, index => (ResultTypes[index].TechBitIndex, ResultTypes[index].Level)),
            Contained = (parent, mask, kind, index) => parent < (uint)Pool.Capacity
                ? unchecked((uint)PriestWorld.Carrier.FindContained(unchecked((int)parent), mask, kind, index))
                : throw new InvalidOperationException("Player 알림의 현재 기술 부모 SID 범위"),
            Tell = tell,
            Grant = (type, owner) => (_daisRegular ?? throw new InvalidOperationException("Player 알림의 실제 다이스 보상 미연결")).GrantCapturedType(type, owner),
            Refresh = RefreshDaisLocal,
        });
    }

    /// <summary>기술 합계가 읽는 현재 TYPE 표다.</summary>
    private IReadOnlyList<OriginalTypeRecord> ResultTypes => _terrainPopTypes ?? throw new InvalidOperationException("Player 알림의 현재 TYPE 미연결");
}
