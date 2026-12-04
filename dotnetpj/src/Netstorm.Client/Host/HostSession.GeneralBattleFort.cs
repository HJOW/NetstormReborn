using Netstorm.Core.Original;

// 일반 Login의 자기 Fort 후처리를 같은 실제 Player·Core·배지·기술·Deck에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSessionLogin.inc의 LocalFort가 원문 순서로 현재 고정 슬롯을 소비하는 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>파일 재조회 뒤 배지→현재 Player 생성→Core 최소 병합→기술→Deck을 실행한다. 섬 생성과 로그인 완료는 외곽 수신기가 소유한다.</summary>
    public void LoadGeneralBattleLocalFort(uint slot, FortBadgesGlobalsOwner badges, FortTypeConversionStorage conversion,
        UIntBox seed, Action<uint> reload, Action refreshSp, Action refreshRank)
    {
        RequireGeneralBattleTerrainWorld(); ArgumentNullException.ThrowIfNull(reload);
        reload(slot);
        RawFortObjectLoad objects = _generalBattleFortObjects ?? throw new InvalidOperationException("자기 Fort의 실제 일반 전투 객체 부모 미설치");
        if (!ReferenceEquals(conversion, _generalBattleFortConversion))
            throw new ArgumentException("자기 Fort의 같은 Client TYPE 변환표 필요", nameof(conversion));
        HostExistingFortChildren children = BuildExistingFortChildren(objects, badges, conversion, refreshSp, refreshRank);
        children.LoadBadges(slot);
        _ = PlayerWorld.Create(unchecked((int)MissionPlayer.BattleOwner));
        ReadExistingFortCoreData(slot, seed, minimum: true, refreshRank: refreshRank);
        children.LoadTechnology(slot);
        ReadExistingFortDeck(slot, conversion);
    }
}
