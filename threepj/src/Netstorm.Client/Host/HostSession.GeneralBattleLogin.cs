using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Netstorm.Core.Original;
using Netstorm.Net;

// 일반 Login의 세 원문 모듈이 같은 실제 Session/Client 전역과 고정 수신기를 빌린다.
namespace Netstorm.Client.Host;

/// <summary>바깥 Game/World가 소유하는 실제 참여·시각·UI·파일·큰 효과다. 선택된 누락은 원문 위치에서 실패한다.</summary>
public sealed record HostGeneralBattleLoginServices
{
    /// <summary>같은 Player/방향 동맹/숨김과 실제 AI·Chat 수명을 가진 참여 부모다.</summary>
    public required RawPlayerParticipation Participation { get; init; }
    /// <summary>SceneMusic/State3와 공유하는 실제005c85ac 결과 주소다.</summary>
    public required UIntBox RequestPhase { get; init; }
    /// <summary>같은 ClientChallenge 소유자의 현재 CS 존재 DWORD를 조회한다.</summary>
    public required Func<uint> Outpost { get; init; }
    /// <summary>현재 벽시각을 호출하며 프레임 게임 시각과 합치지 않는다.</summary>
    public required Func<double> WallSeconds { get; init; }
    /// <summary>실제 CRT clock32비트 장치다.</summary>
    public required Func<uint> Clock { get; init; }
    /// <summary>같은 실제 Config에서 키/기본값을 조회한다.</summary>
    public required Func<string, int, int> ConfigInt { get; init; }
    /// <summary>SavedGame Core 복원에서만 선택하는 실제 Chat 재구성이다.</summary>
    public Action? InitializeChat { get; init; }
    /// <summary>동맹 등의 실제 MessageBoard 상태 안내다. 일반 참가자 알림과 서로 다른 함수 슬롯이다.</summary>
    public Action<uint, uint, uint>? Status { get; init; }
    /// <summary>World·파일·현재 SP/UI·재접속의 바깥 서버 효과다.</summary>
    public required MissionLoginHooks<PacketConnection> Server { get; init; }
    /// <summary>실제 State 실행·LocalFort 파일·Chat·복구 화면/저장·안내 효과다.</summary>
    public required MissionClientPacketHooks Client { get; init; }
    /// <summary>실제 간헐천·사제·중단·카메라·진행 창·복구 저장 효과다.</summary>
    public required MissionLoginTimerHooks Timer { get; init; }
}

/// <summary>한 Login 수명이 소유하는 실제 서버·클라이언트·타이머와 지역 시드/제한 값이다.</summary>
public sealed record HostGeneralBattleLogin
{
    /// <summary>27h/63h와 Ready writer의 같은 실제 서버다.</summary>
    public required RawMissionLogin<PacketConnection> Server { get; init; }
    /// <summary>같은 Player/옵션/상태 블록에8종 응답을 적용한다.</summary>
    public required RawMissionClientPackets Client { get; init; }
    /// <summary>같은 실제 Player 집계/기한/Begin을 쓰는 완료 타이머다.</summary>
    public required RawMissionLoginTimer Timer { get; init; }
    /// <summary>로그인 생성 때 최초0인 별도005409c4이며 두 수신 부모가 공유한다.</summary>
    public required UIntBox BeginSeed { get; init; }
    /// <summary>로그인 타이머 설정을 보관하는005c8938 지역 값이다.</summary>
    public required IntBox Timeout { get; init; }
}

/// <summary>RawCampaignSessionLogin.inc의 server→client→timer 생성과 고정 F 대여를 복원한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 실제 Login만 보관하며 전역 값 사본이나 완료 표시는 두지 않는다.</summary>
    private HostGeneralBattleLogin? _generalBattleLogin;
    /// <summary>실패한 생성의 선행 효과를 보존하고 같은 Session의 중복 진입을 거부한다.</summary>
    private bool _generalBattleLoginStarted;
    /// <summary>살아 있는 같은 World에서 이미 준비한 Login을 빌린다.</summary>
    public HostGeneralBattleLogin GeneralBattleLogin
    {
        get { RequireGeneralBattleTerrainWorld(); return _generalBattleLogin ?? throw new InvalidOperationException("일반 Login 본문 미설치"); }
    }
    /// <summary>현재 Session이 실제 Login 타이머를 소유하는지 값 조회로 확인한다. 시작/진행을 실행하지 않는다.</summary>
    /// <remarks>2026-12-05 1.780에서 원문439ae3 자연 프레임 호출자가 Login 없는 메타/편집 Session에서도 안전하게 조회하도록 추가했다.</remarks>
    public bool HasGeneralBattleLogin => _generalBattleLogin is not null;

    /// <summary>004922e0의 현재 활성 플래그와 사제 상태 DWORD로 지정 플레이어의 사제 사망 여부를 조회한다.</summary>
    /// <param name="owner">조회할 플레이어 번호(1..8)다.</param>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 `RawBattleCompletion` 및 `2bh`의 `PlayerUiBusy` 결선을 위해 추가했다.</remarks>
    public bool MissionPriestDead(uint owner)
    {
        if (owner < 1 || owner > 8) return true;
        return (PlayerRecords[(int)owner * 180 + 0x50] & 0x22) == 0 || PriestState.Priests.GetOwnerState()[owner] == 2;
    }

    /// <summary>현재 Session의 실제 Player·동맹·옵션·연결을 빌리는 전투 종료 관문을 만든다.</summary>
    private RawBattleCompletion CurrentBattleCompletion() => new(new BattleCompletionGlobals
    {
        Players = PlayerRecords,
        Options = BattleOptions,
        Alliances = Alliances,
        Battle = () => OwnerMode.Battle,
        MissionPost = () => WorldGlobals.MissionPost,
        Boss = () => Gameplay.Authority.Boss,
        ScriptBreak = () => LocalState.ScriptBreak.Value,
        LoginEnd = () => LocalState.LoginEnd.Value,
    }, new BattleCompletionHooks
    {
        ServerConnection = () => CampaignTransport.Exists(9),
        PriestDead = MissionPriestDead,
        CurrentPlayers = () => PlayerRecords,
    });

    /// <summary>00449200의 팀/플래그 종료 관문을 현재 Session의 실제 Player·동맹·옵션·연결로 판정한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 `2bh` `PlayerUiBusy` 원문 결선을 위해 추가했다.</remarks>
    public bool BattleFinished() => CurrentBattleCompletion().Finished();

    /// <summary>cpppj `LocalConnectionReady`와 같이 실제 Phase14·적재 완료·PlayerKnown·접속 플래그1을 모두 만족할 때만 참을 반환한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 로그인 완료 관문 확인을 위해 추가했다.
    /// 2026-12-08 1.918에서 미션 Fort 로그인 갈래를 같은 이름으로 통합했다. 미션 로그인이 시작했으면 그 판정을 쓰고 아니면 일반 전투 판정을 유지한다.</remarks>
    public bool LocalConnectionReady()
    {
        if (_missionFortLogin is not null) return MissionFortLoginReady();
        if (_generalBattleLogin is null || !_nativeLoaded) return false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Phase.Span) != 14 || MissionPlayer.PlayerKnown == 0) return false;
        uint owner = MissionPlayer.BattleOwner;
        return owner < 9 && (PlayerRecords[(int)owner * 180 + 0x50] & 1) != 0;
    }
    /// <summary>
    /// 원문 RawCampaignSession::RunConnectionLoginTimer(4285행)의 실제 Login 타이머 한 번 실행이다.
    /// </summary>
    /// <remarks>
    /// 사용법: 제품 프레임이 입력 뒤·주변음 앞(원문439ae3)에서 매 프레임 한 번 부른다. Login이 없으면 아무 것도 하지 않고,
    /// 있으면 같은 <see cref="RawMissionLoginTimer.Run"/>에 start=false를 넘긴다. 타이머 자체가 현재 LoginEnd 0 관문과
    /// 진행/중단/완료 효과를 결정하므로 여기서 상태를 합성하지 않는다. 2026-12-05 1.780 H-1f3a3b3d에서 추가했다.
    /// </remarks>
    public void RunGeneralBattleLoginTimer() => _generalBattleLogin?.Timer.Run(false);
    /// <summary>기존 writer 뒤·Zone 이전에 실제 모듈을 한 번 조립한다. 생성 자체는 시계·Player·상태·난수를 쓰지 않는다.</summary>
    public HostGeneralBattleLogin PrepareGeneralBattleLogin(HostGeneralBattleLoginServices services)
    {
        ArgumentNullException.ThrowIfNull(services); RequireGeneralBattleWorld(); RequireGeneralBattleTerrainWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing || _generalBattleZoneStarted || _generalBattleLoginStarted
            || _campaignTransport is null || _generalBattleWriters is null || _generalBattleOptions is null)
            throw new InvalidOperationException("일반 Login의 실제 writer/준비/Zone 이전/한 번 생성 계약");
        if (!ReferenceEquals(services.Participation, _generalBattleParticipation) || !ReferenceEquals(services.Participation, _fixedAllianceParticipation)
            || !services.Participation.Players.Equals((Memory<byte>)PlayerRecords) || !ReferenceEquals(services.Participation.Alliances, Alliances)
            || !services.Participation.Hidden.Equals(HiddenPlayers)) throw new ArgumentException("일반 Login의 같은 실제 Player/동맹/숨김 필요", nameof(services));
        HostGeneralBattleLoginServices effects = services with { }; HostGeneralBattlePacketWriters writers = _generalBattleWriters;
        _generalBattleLoginStarted = true;
        var beginSeed = new UIntBox(); var timeout = new IntBox(); RawMissionClientPackets? client = null;
        // Source의 const 모드 지역 값과 같은 복원 형식을 빌리며 진단 뒤 실제 owner/base를 재조회한다.
        void Restore(uint owner) => Gameplay.CoreData.Restore(Pool.Edition, MissionPlayer, OwnerMode.Challenge ? 1u : 0u,
            new() { MissionPost = new(() => WorldGlobals.MissionPost ? 1u : 0u), SavedGame = new(() => LocalState.SavedGame.Value ? 1u : 0u), Checking = new(() => AiChecking.Read()) }, owner,
            new() { Assertion = (expression, _, _) => FixedPacketNeed(effects.Server.Assertion)(expression), InitializeChat = effects.InitializeChat });
        var server = new RawMissionLogin<PacketConnection>(PlayerRecords, effects.Participation, new()
        {
            Server = () => PlayerProcessClock.Server, Boss = () => Gameplay.Authority.Boss, Simulconnect = () => LocalState.Simulconnect.Value,
            MissionWorld = () => _fortState!.Mission, MissionPost = () => WorldGlobals.MissionPost, Metamap = () => OwnerMode.Challenge,
            Player = MissionPlayer, MySubscriber = () => Gameplay.Subscribers!.MySubscriber.Value,
            FortCount = FortCountBox, LastLoginPlayer = LastLoginPlayerBox, PredictableCount = Pool.PredictableCursorBox,
            Begin = LocalState.Begin, BeginSeed = () => beginSeed.Value, SharedBattleSeed = GameAux.ResourcePoolBox, DebugBurst = () => LocalState.DebugBurst.Value,
            DebugPacketHeader = GameAux.Packet0cHeader, DebugPacketInitialLength = () => GameAux.Packet0cInitialLength,
            ClockStamp = Gameplay.BattleClockStamp, BaseClock = () => Gameplay.BattleClockOrigin.Value, CaptureEnd = () => LocalState.CaptureEnd.Value,
            ReadCoreData = () => Gameplay.CoreData.Current, StoreCoreData = value => Gameplay.CoreData.Current = value, CachedCoreData = Gameplay.CoreData.Cached(),
            ZoneAddress = LocalState.Zone, BattleOptions = BattleOptions, SavedGame = () => LocalState.SavedGame.Value, InBattle = () => OwnerMode.Battle,
        }, effects.Server with
        {
            Disconnect = CampaignTransport.Close,
            PendingReply = (connection, packet) =>
            {
                int id = unchecked((int)connection.Sender);
                if (!ReferenceEquals(CampaignTransport.Connection(id), connection)) throw new InvalidOperationException("거부 응답의 현재 연결 정체성 불일치");
                _ = CampaignTransport.Send(id, packet);
            },
            PeerAddress = owner => CampaignTransport.PeerAddress(unchecked((int)owner)), Send = (target, packet) => { _ = CampaignTransport.SendMutable(target, packet); },
            Broadcast = BroadcastGeneralBattleLoginPacket,
            Flush = CampaignTransport.Flush, WallSeconds = effects.WallSeconds, Clock = effects.Clock, SpBits = Sp.Get,
            ApplyOptions = bytes => FixedPacketNeed(client).Options(0, bytes), ClearTypes = _generalBattleOptions.ClearTypes,
            SendPlayer = (owner, target) => writers.Metadata.SendPlayer(owner, unchecked((int)target)), SendFortMetadata = target => writers.Metadata.SendMetadata(unchecked((int)target)),
            SendFort = (owner, target, count) => { _ = writers.Forts.SendFort(owner, unchecked((int)target), count); },
            SendSettings = target => writers.Settings.Send(unchecked((int)target)), RestoreCoreData = Restore, MakeBattleIsland = BuildGeneralBattleIsland,
            SynchronizePeer = SynchronizeGeneralBattlePeer,
            CheckingAssertions = () => AiChecking.Read() != 0,
        });
        client = new(PlayerRecords, effects.Participation, Sp, new()
        {
            Server = () => PlayerProcessClock.Server, Boss = () => Gameplay.Authority.Boss, MissionPost = () => WorldGlobals.MissionPost,
            SavedGame = () => LocalState.SavedGame.Value, Metamap = () => OwnerMode.Challenge, InBattle = () => OwnerMode.Battle, Editor = () => WorldGlobals.Editor,
            Outpost = effects.Outpost, Player = MissionPlayer, BeginSeed = beginSeed, SharedBattleSeed = GameAux.ResourcePoolBox,
            Revision = Gameplay.MapRevision, OptionValue = GameAux.RefundPercentBox, Begin = LocalState.Begin,
            ClockStamp = Gameplay.BattleClockStamp, BaseClock = Gameplay.BattleClockOrigin,
            Phase = () => BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Phase.Span), CurrentState = new(LocalState.State.Current[..4]),
            CurrentAux = new(LocalState.State.Current.Slice(56, 4)), PendingState = new(LocalState.State.Next[..4]), SourceTicks = LocalState.SourceType,
            CoreDataActive = Gameplay.CoreData.ActiveBox, CaptureEnd = LocalState.CaptureEnd, LoginEnd = () => LocalState.LoginEnd.Value,
            ReadCoreData = () => Gameplay.CoreData.Current, StoreCoreData = value => Gameplay.CoreData.Current = value, CachedCoreData = Gameplay.CoreData.Cached(),
            ZoneAddress = LocalState.Zone, BattleOptions = BattleOptions, CurrentHandle = HandleBuffer, Hidden = HiddenPlayers,
        }, effects.Client with
        {
            Clock = effects.Clock, WallSeconds = effects.WallSeconds, ConfigInt = key => effects.ConfigInt(key, 0),
            PeerAddress = peer => CampaignTransport.PeerAddress(unchecked((int)peer)), BuildFort = BuildGeneralBattleIsland,
            UpdateRange = _generalBattleOptions.UpdateRange,
            RequiredEnergy = () =>
            {
                int original = _generalBattleOptions.TypeCost();
                return Gameplay.DifficultyGeyserCapacity?.Invoke(original) ?? original;
            },
            SetEnergyType = _generalBattleOptions.SetSelectedTypeCost, ReadOptionValue = _generalBattleOptions.CurrentValue,
            Send = (target, packet) => { _ = CampaignTransport.Send(target, packet); }, SendReady = server.SendReady, RestoreCoreData = Restore,
        });
        var timer = new RawMissionLoginTimer(Pool.Edition, new()
        {
            End = LocalState.LoginEnd, Timeout = timeout, Begin = LocalState.Begin, ScriptBreak = LocalState.ScriptBreak,
            RequestPhase = effects.RequestPhase, Clock = Gameplay.BattleClockOrigin,
        }, new(Pool.Edition, PlayerRecords), new()
        {
            SavedGame = () => LocalState.SavedGame.Value, Server = () => PlayerProcessClock.Server, Mission = () => _fortState!.Mission,
            MissionPost = () => WorldGlobals.MissionPost, InitialGeysers = () => Gameplay.Authority.Boss, CheckingAssertions = () => AiChecking.Read() != 0,
        }, effects.Timer with
        {
            ConfigInt = key => effects.ConfigInt(key, 30), WallSeconds = effects.WallSeconds, Clock = effects.Clock,
            Connection = peer => peer == 9 && CampaignTransport.Exists(9),
            PriestRefresh = RefreshPriestParticipation,
            // wire64h와 같은 현재 장기 본체를 사용하며 미사용 Native 두 인자는 상태 쓰기로 합성하지 않는다.
            RemoteStatus = (peer, _, _) => { RequireWorldEffectLifetime(); Connections.Activity.ReceiveNative(peer); },
            // Begin과 서버 Ready가 같은 Native 예약/현재 연결 선택/가상 송신을 공유한다.
            Broadcast = BroadcastGeneralBattleLoginPacket,
        });
        var login = new HostGeneralBattleLogin { Server = server, Client = client, Timer = timer, BeginSeed = beginSeed, Timeout = timeout };
        try
        {
            BindFixedLoginPackets(new() { Server = server, Client = client, Metadata = writers.Metadata, Status = effects.Status });
            // 현재 장기 F/observer를 그대로 같은 Session 등록 세대에 대여한다. 67h의 App F도 교체하지 않는다.
            foreach (uint type in new uint[] { 0x27, 0x63, 0x29, 0x67, 0x2b, 0x2a, 0x28, 0x81, 0x84, 0x6e, 0x72, 0x3d, 0x78 })
                NativeLoginPacketReceivers.Bind(CampaignTransport.Dispatch, type);
            return _generalBattleLogin = login;
        }
        catch { BindFixedLoginPackets(null); CampaignTransport.DetachSession(); throw; }
    }
    /// <summary>서버 Ready와 타이머 Begin의 같은 전체8BYTE 배열을 현재 Native 송신 장치에 복사 없이 빌린다.</summary>
    private void BroadcastGeneralBattleLoginPacket(ReadOnlyMemory<byte> packet)
    {
        RequireWorldEffectLifetime();
        (_surfaceStorage ?? throw new InvalidOperationException("일반 Login 방송의 실제 Native 저장소 없음"))
            .BroadcastAssetPacket(MemoryMarshal.AsMemory(packet));
    }

}
