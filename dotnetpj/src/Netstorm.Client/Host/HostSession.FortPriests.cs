using System.Buffers.Binary;
using Netstorm.Core.Original;

// 일반 Fort의 사제 후반을 같은 현재 Player/Template/기술/목록/지형/배치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession PrepareExistingFortPriests의 실제 현재 owner와 하위 장치 조립이다.</summary>
public sealed partial class HostSession
{
    /// <summary>0046f530의 거의 올림 float 저장/두 번째 절삭 뒤 같은 실제 지면 지역을 조회한다.</summary>
    private int FortPriestRegion(float x, float y)
    {
        // 원문 CRT 정상 signed 범위에서만 절삭한다. 상태를 대체 좌표로 보정하지 않는다.
        static int Integer(double value)
        {
            if (!double.IsFinite(value) || value < int.MinValue || value >= 2147483648d)
                throw new ArgumentOutOfRangeException(nameof(value), "Fort 사제 지역 좌표 signed 범위");
            return (int)value;
        }
        var terrain = _regionTerrain ?? throw new InvalidOperationException("Fort 사제 실제 지역 조회 미연결");
        return unchecked((int)terrain.RegionAt(Integer((float)Integer((double)x + .99999f)), Integer((float)Integer((double)y + .99999f))));
    }

    /// <summary>신전 삭제와 사제 준비가 같은0046f530 좌표 변환/현재 지면 지역을 사용한다.</summary>
    public int ExistingFortRegionAt(float x, float y) => FortPriestRegion(x, y);

    /// <summary>World/Deck 뒤 실제 기본 기술·지역 사제 후반을 실행한다. Editor/post 생략은 원문 본체가 판정한다.</summary>
    public void PrepareExistingFortPriests(ClientSurfaceGlobals surface, Action<uint>? tellPriests, Action? refreshProduction, Action<uint, string>? log)
    {
        RequireEditorFileLifetime();
        if (!_editorWorldLoaded || _editorWorldLoading || !ReferenceEquals(surface.Storage, _surfaceStorage))
            throw new InvalidOperationException("Fort 사제 후반의 같은 실제 World 완료 필요");
        var contained = _fortContained ?? throw new InvalidOperationException("Fort 사제 실제 기술 생성 미연결");
        _ = TerrainBinding ?? throw new InvalidOperationException("Fort 사제 실제 섬 조회 미연결");
        var globals = new FortPriestPreparationGlobals
        {
            CurrentMissionPost = () => WorldGlobals.MissionPost, CurrentEditor = () => WorldGlobals.Editor,
            CurrentSubscriber = () => WorldGlobals.MySubscriber, CurrentTemplateOwner = () => MissionPlayer.TemplateOwner,
            CurrentPlayerOwner = () => MissionPlayer.BattleOwner,
        };
        var preparation = new RawFortPriestPreparation(Pool, PriestState.Priests, globals, new()
        {
            BaseType = index => index == 0 ? GameAux.TempleProductTypeBox.Value : index == 1 ? GameAux.SunArcherTypeBox.Value : GameAux.SunCannonTypeBox.Value,
            ThemeType = theme => GameAux.FortThemeTypeBoxes[checked((int)theme)].Value,
            Technology = PlayerWorld.CurrentTechnology,
            Contains = (parent, type) =>
            {
                int found = PriestWorld.Carrier.FindContained(FortContentSid(parent), 4, type, 0);
                return found == 0 ? 0u : BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(found)[18..]);
            },
            CreateTechnology = (parent, type) => { _ = contained.Create(FortContentSid(parent), type, 0, 4, 0x10, 0); },
            TemplatePresent = owner => EditorTemplateManager(owner) != 0,
            State = owner => CurrentPlayerTemplateState(owner).ToArray(), Territory = (owner, bytes) => ReadExistingFortTerritory(owner, bytes),
            Island = (owner, index) => RawFortTerritorySave.FindFortTerritoryIsland(IslandRecords, OwnerMode.Fort, unchecked((int)owner), unchecked((int)index)),
            Region = FortPriestRegion, SetOwner = (sid, owner) => SetFortObjectOwner(FortContentSid(sid), owner),
            Populate = region => PopulateInitialEditorFortPriest(surface, region, refreshProduction, log),
            TellPriests = count => (tellPriests ?? throw new InvalidOperationException("Fort 사제 수 실제 번역/서식/설정 미연결"))(count),
        });
        preparation.Run();
    }

    /// <summary>미션 설치의 실제 기본 기술·지역 사제 후반을 실행한다. 설치 본체의 기술/사제 준비 부모다.</summary>
    /// <param name="tellPriests">남은 사제 수를 알리는 효과다. 원문 번역·서식 후 설정에 쓴다.</param>
    /// <remarks>
    /// 사용법은 미션 월드 적재 본체의 기술/사제 준비 갈고리에서 한 번 부른다. 원문 004923e0의 미션 경로 연결이며
    /// 기술 4종은 설치 본체보다 먼저 확인한다. 지역 사제 정리는 편집기가 아닐 때만 수행하고 초기 사제 배치는
    /// H-3a3에서 잇는다. 2026-12-07 H-3a2에서 메뉴 경로 미션 설치를 위해 추가했다.
    /// </remarks>
    public void PrepareMissionFortPriests(Action<uint> tellPriests)
    {
        ArgumentNullException.ThrowIfNull(tellPriests);
        var globals = new FortPriestPreparationGlobals
        {
            CurrentMissionPost = () => WorldGlobals.MissionPost,
            CurrentEditor = () => WorldGlobals.Editor,
            CurrentSubscriber = () => WorldGlobals.MySubscriber,
            CurrentTemplateOwner = () => MissionPlayer.TemplateOwner,
            CurrentPlayerOwner = () => MissionPlayer.BattleOwner,
        };
        var preparation = new RawFortPriestPreparation(Pool, PriestState.Priests, globals, new()
        {
            BaseType = index => index == 0 ? GameAux.TempleProductTypeBox.Value : index == 1 ? GameAux.SunArcherTypeBox.Value : GameAux.SunCannonTypeBox.Value,
            ThemeType = theme => GameAux.FortThemeTypeBoxes[checked((int)theme)].Value,
            Technology = PlayerWorld.CurrentTechnology,
            Contains = (parent, type) =>
            {
                int found = PriestWorld.Carrier.FindContained(FortContentSid(parent), 4, type, 0);
                return found == 0 ? 0u : BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(found)[18..]);
            },
            CreateTechnology = (parent, type) => { _ = (_fortContained ?? throw new InvalidOperationException("미션 사제 실제 기술 생성 미연결")).Create(FortContentSid(parent), type, 0, 4, 0x10, 0); },
            TemplatePresent = owner => Templates.HasManager(owner),
            State = owner => CurrentPlayerTemplateState(owner).ToArray(),
            Territory = (owner, bytes) => Templates.SelectTerritory(owner).Bytes.Span.CopyTo(bytes),
            Island = (owner, index) => RawFortTerritorySave.FindFortTerritoryIsland(IslandRecords, OwnerMode.Fort, unchecked((int)owner), unchecked((int)index)),
            Region = FortPriestRegion,
            SetOwner = (sid, owner) => SetFortObjectOwner(FortContentSid(sid), owner),
            Populate = region => throw new InvalidOperationException("미션 초기 사제 배치 미연결(H-3a3)"),
            TellPriests = tellPriests,
        });
        preparation.Run();
    }
}
