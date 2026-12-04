using Netstorm.Core.Original;
using Netstorm.Net;

// Login의 metadata·Fort·설정 writer를 같은 실제 Client 물리와 수송에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>한 Login 수명에서 같은 실제 저장소를 빌리는 세 writer다.</summary>
public sealed record HostGeneralBattlePacketWriters
{
    /// <summary>같은 Player9·Zone·중앙섬의 서버 writer/수신 본체다.</summary>
    public required RawMissionServerPackets Metadata { get; init; }
    /// <summary>현재 Template 이미지와 가변 2a 예약의 writer다.</summary>
    public required RawMissionLoginPackets Forts { get; init; }
    /// <summary>같은 현재7DWORD 설정의 writer/수신 본체다.</summary>
    public required RawMissionSettingsPacket Settings { get; init; }
}

/// <summary>RawCampaignSessionLogin.inc의 세 writer 생성과 현재 장치 대여를 수행한다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 현재 일반 Login에 생성한 세 writer이며 값 사본을 보관하지 않는다.</summary>
    private HostGeneralBattlePacketWriters? _generalBattleWriters;

    /// <summary>살아 있는 실제 월드에서 이미 준비한 writer만 빌린다.</summary>
    public HostGeneralBattlePacketWriters GeneralBattlePacketWriters
    {
        get { RequireGeneralBattleTerrainWorld(); return _generalBattleWriters ?? throw new InvalidOperationException("일반 Login writer 미설치"); }
    }

    /// <summary>현재 State7의 옵션·섬 장치 뒤 세 writer를 한 번 생성한다. 생성만으로 송신·중앙섬·설정을 변경하지 않는다.</summary>
    public HostGeneralBattlePacketWriters PrepareGeneralBattlePacketWriters(Action creatingIslands, Action surroundedCentral, Action<string> log, Action<string> assertion)
    {
        RequireGeneralBattleWorld(); RequireGeneralBattleTerrainWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing || _generalBattleZoneStarted || _generalBattleOptions is null || _generalBattleIslands is null
            || _generalBattleWriters is not null || _campaignTransport is null
            || _campaignTransport.Transport.Role is not (CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new InvalidOperationException("일반 Login writer의 실제 준비/Zone 이전/한 번 생성 계약");
        var metadata = new RawMissionServerPackets(PlayerRecords, new()
        {
            Server = () => Gameplay.Authority.Server, Metamap = () => OwnerMode.Challenge, LocalOwner = () => MissionPlayer.BattleOwner,
            CentralCreated = () => LocalState.CentralCreated.Value, Archipelago = () => GameAux.ArchipelagoPercent,
            ZoneAddress = LocalState.ZoneStorage[..6],
        }, new()
        {
            Assertion = assertion, PeerAddress = owner => CampaignTransport.PeerAddress(unchecked((int)owner)),
            Send = (target, bytes) => { _ = CampaignTransport.SendMutable(target, bytes); }, Log = log, CreatingIslands = creatingIslands,
            SetArchipelago = value => GameAux.ArchipelagoPercent = value, SetCentralCreated = value => LocalState.CentralCreated.Value = value,
            Layout = () => BattleOptions[5], RandomCentral = record => BuildGeneralBattleCentralIsland(record.Span),
            SurroundedCentral = surroundedCentral, PredictableCount = () => Pool.PredictableCursor,
        });
        var forts = new RawMissionLoginPackets(OriginalEdition.Patch1078, PlayerRecords, new()
        {
            Current = owner => owner < 9 && Templates.HasManager(owner) ? Templates.Template(owner) : null,
            InitialLength = () => 4,
        }, new() { TypeCount = () => unchecked((uint)_surfaceStorage!.Types.Count) }, new()
        {
            Log = (_, _) => log("로컬 Fort 전송\n"), Send = (target, bytes) => { _ = CampaignTransport.SendMutable(target, bytes); },
        });
        var settings = new RawMissionSettingsPacket(OriginalEdition.Patch1078, new()
        {
            Current = field => GameAux.MissionSettings[(int)field], SetCurrent = (field, value) => GameAux.MissionSettings[(int)field] = value,
            Send = (target, bytes) => { _ = CampaignTransport.Send(target, bytes); },
        });
        return _generalBattleWriters = new() { Metadata = metadata, Forts = forts, Settings = settings };
    }
}
