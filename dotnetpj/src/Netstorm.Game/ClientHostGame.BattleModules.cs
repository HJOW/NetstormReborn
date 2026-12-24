using Netstorm.Core.Original;

// 같은 실제 Runtime의 Editor 또는 일반 전투 게임 모듈을 원문 위치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Editor checkpoint와 일반 전투의 State7 동기 범위를 구별하는 공통 Game 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 일반 전투 Runtime의 Login 옵션 장치를 생성한다. 생성만으로 옵션/난수/범위를 초기화하지 않는다.</summary>
    public RawMissionBattleOptions PrepareNativeGeneralBattleOptions(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || _missionRuntime is null || _missionRuntime.Released
            || !ReferenceEquals(_missionRuntime.Session, session) || !ReferenceEquals(session.Gameplay, _gameplay)
            || !ReferenceEquals(session.LocalState, _localState) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool))
            throw new ArgumentException("일반 전투 Login 옵션의 같은 Game/Session/Runtime 필요", nameof(session));
        return session.PrepareGeneralBattleOptionDevices();
    }

    /// <summary>같은 실제 Runtime의 완료 Editor 또는 실행 중인 일반 전투 모듈 범위만 허용한다.</summary>
    /// <param name="module">실제 호출 지점의 이름이며 종전 Editor 진단을 유지한다.</param>
    private HostSession RequireNativeWorldModulePreparation(string module)
    {
        var session = _missionSession ?? throw new InvalidOperationException(module + " 준비의 실제 Session 미설치");
        if (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session)
            || !ReferenceEquals(_gameplay.RequireSession(), session) || session.PlayerRecordViewsReleased)
            throw new InvalidOperationException(module + " 준비의 같은 완료 checkpoint와 Runtime 필요");
        if (session.GeneralBattleModulesPreparing) { session.RequireGeneralBattleModuleScope(); return session; }
        // 메뉴 경로 미션 월드(튜토리얼 등)는 캠페인 전체 적재(Load)나 Editor checkpoint를 거치지 않으므로 같은 Runtime 공개를 미션 모듈 범위로 허용한다. Editor 월드(적재됨)는 기존 checkpoint 관문을 유지한다. 근거: `NativeGameMenuSessionReady`의 미션 Runtime 분기와 R6-G5c2b4 실제 창 `세션 커서 수명 미연결` 해소다. 2026-12-14 R6-G5c2b4에서 추가했다.
        if (!session.OwnerMode.Challenge && !session.EditorWorldLoaded) return session;
        if (!session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException(module + " 준비의 같은 완료 checkpoint와 Runtime 필요");
        return session;
    }

    /// <summary>현재 State7 Session의 실제 건설·이동과 여섯 게임 모듈을 준비한다. Zone/로그인·상태 전환은 호출자가 이어간다.</summary>
    public void PrepareNativeGeneralBattleModules(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || _missionRuntime is null || !ReferenceEquals(_missionRuntime.Session, session)
            || !ReferenceEquals(session.LocalState, _localState) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool))
            throw new ArgumentException("일반 전투 게임 모듈의 같은 Game/Session/Runtime 필요", nameof(session));
        session.PrepareGeneralBattleModules(new()
        {
            Building = () =>
            {
                _ = RequireNativeWorldModulePreparation("Building");
                (_missionBurning ?? throw new InvalidOperationException("일반 전투 Building의 실제 연소 owner 미설치")).PrepareConstruction();
                // 일반 피해의 섬 정리는 같은 실제 건설/파편 후처리가 연결된 뒤에만 조립한다.
                BindNativeGeneralDamageWorld(session);
                var audio = _missionAudio ?? throw new InvalidOperationException("일반 전투 Building의 실제 비행 음향 미설치");
                audio.BindFlyerWorld(session, () => _clientClock.Clock.IsPaused());
                session.BuildObjectCommandWorldDevices();
                BindNativeVortexWorld(session);
                // 건설 모듈 준비가 업그레이드 본체를 만든 뒤 시설 업그레이드 요청·회수 장치를 설치한다(cpppj 일반 Session 조립과 같은 장치). 2026-12-24 DN 2.420에서 추가했다.
                InstallNativeUpgradeSalvageCommands(session);
                // 애시드 포획(0x61)과 애시드 바리케이드 정기(회전·공격)가 쓰는 장치도 cpppj 일반 Session처럼 LAN 전투에 설치한다.
                // 2026-12-24 DN 2.435(NB15·DN-MP-12): 미션 경로에만 있어 LAN 전투의 애시드 바리케이드가 원격에서 회전하지 않았다.
                BindNativeAcidZapWorld(session);
            },
            Motion = () =>
            {
                _ = RequireNativeWorldModulePreparation("Motion");
                (_missionAudio ?? throw new InvalidOperationException("일반 전투 Motion의 실제 음향 owner 미설치")).BindDudeMotion(session, AssetTables.Definitions);
                session.BuildCarrierEscapeWorldDevices();
                // cpppj RawCampaignSession ConnectMotion처럼 운반체 이동 요청·수신 장치도 같은 Motion 모듈에서 설치한다.
                // 2026-12-24 DN 2.419: 그전에는 미션 경로에만 있어 LAN 전투에서 운반체 이동 요청·수신이 "이동 수신 장치 미연결"로 종료할 수 있었다.
                session.BuildProductCarrierMoveWorldDevices(_surfaceGlobals.Storage.Types);
                // 다리 붕괴 장치도 cpppj 일반 Session(RawCampaignSession.cpp 4000행)처럼 설치한다. 이동 기준점이 있어야 하므로 Motion 모듈 끝이다.
                // 2026-12-24 DN 2.435: 미션 경로에만 있어 LAN 전투에서 지지를 잃은 다리가 무너질 때 "미연결"로 종료할 수 있었다.
                BindNativeBridgeDecay(session, _missionBurning ?? throw new InvalidOperationException("일반 전투 다리 붕괴의 실제 연소 owner 미설치"));
            },
            Devastation = PrepareNativeDevastationWorld, CarrierDrop = PrepareNativeCarrierDropWorld, PriestPrayer = PrepareNativePriestPrayerWorld,
            Builder = PrepareNativeBuilderWorld, Placement = PrepareNativePlacementWorld, Cursor = PrepareNativeCursorWorld,
        });
    }

    /// <summary>시설 업그레이드 요청(58h)과 회수(Salvage) 요청·수신 장치를 같은 Session에 설치한다.</summary>
    /// <param name="session">업그레이드 본체(BuildFactoryUpgradeWorldDevices)가 이미 설치된 Session이다.</param>
    /// <remarks>사용법은 개인 Fort·Edit 편집 Session 조립 끝과 LAN 전투 Building 모듈에서 부른다. 미션 경로(ClientHostGame.cs)와 같은 송신·방송·로그 장치다.
    /// 근거: cpppj RawCampaignSession.cpp 3181~3184행 FactoryUpgradeCommandHooks와 ConnectMotion의 salvage 송신 조회. 2026-12-24 DN 2.420에서 추가했다.</remarks>
    private void InstallNativeUpgradeSalvageCommands(HostSession session)
    {
        session.BuildFactoryUpgradeCommandWorldDevices(new()
        {
            Send = (target, packet) => _ = session.SendMissionRequest(unchecked((int)target), packet.ToArray()),
            Broadcast = packet => _surfaceGlobals.Storage.BroadcastAssetPacket(packet.ToArray()),
            Log = (kind, text) => ErrorLog.Note($"편집/전투 업그레이드 요청 종류{kind}: {text}"),
        });
        session.BuildProductSalvageCommandWorldDevices(_surfaceGlobals.Storage.Types, ShowNativeConstructionTell);
    }
}
