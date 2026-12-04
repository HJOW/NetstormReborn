using Netstorm.Core.Original;

// 일반 Login의 자기 Fort 후처리를 같은 실제 Player·Core·배지·기술·Deck에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSessionLogin.inc의 LocalFort가 원문 순서로 현재 고정 슬롯을 소비하는 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>원격 Fort의 경로 조회 뒤 같은 Template 슬롯에 원문 신규 manager와 저장 억제+16=1을 준비한다.</summary>
    public void OpenGeneralBattleRemoteFort(uint owner, EditorFiles files, Func<uint, uint, string> path, Action<string> assertion)
    {
        RequireGeneralBattleTerrainWorld(); ArgumentNullException.ThrowIfNull(files); ArgumentNullException.ThrowIfNull(path);
        string selected = path(owner, MissionPlayer.BattleOwner);
        NewFortManagerDevices.CreateNewEditorFortManager(Templates, files, owner, selected, 1, new()
        {
            TemplateAssertion = _ => assertion("!tm"),
            InitializeAssertion = _ => assertion("원격 Fort manager 초기화 진단"),
        });
    }

    /// <summary>현재 자산 전투 모드·실제 TYPE 개수와 같은 Player Template Changed로 원격 수신 이미지를 병합한다.</summary>
    public void ReadGeneralBattleRemoteFort(uint owner, ReadOnlySpan<byte> image, EditorFiles files, Action<string> assertion)
    {
        RequireGeneralBattleTerrainWorld(); ArgumentNullException.ThrowIfNull(files);
        var assetState = _vortexAssetState ?? throw new InvalidOperationException("원격 Fort의 실제 자산 전투 상태 없음");
        Templates.ReadImage(owner, image, () => assetState.InBattle, new()
        {
            Assertion = kind => assertion(kind == TemplateImageAssertion.MissingManager ? "tm" : kind == TemplateImageAssertion.NotInBattle ? "inBattleMode" : "valid"),
            TypeCount = () => _surfaceStorage!.Types.Count,
            TooManyTypes = () => assertion("numTypes < 256"),
            RejectFile = files.Delete,
            Changed = () => NotifyPlayerTemplateState(owner),
        });
    }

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
