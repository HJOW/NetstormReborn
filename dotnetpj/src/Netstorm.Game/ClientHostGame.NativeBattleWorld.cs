using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 예약된 일반 전투 State7을 실제 제품 프레임에서 소비하고 Zone/새 Session/즉시8 접속까지 잇는다.
/// </summary>
/// <remarks>
/// 사용법은 제품 프레임의 입력 앞 <see cref="PrepareNativeFrameInput"/> 마지막에서
/// <see cref="RunPendingNativeBattleStartFrame"/>을 한 번 부르는 것이다. 예약이 없으면 아무 것도 하지 않는다.
/// 2026-12-05 1.801에서 b3f의 자연 State7→8 생성 소비자와 H-2c Zone/즉시8 부모를 이었다.
/// 실제 월드 설치 순서는 ClientNativeMetaEnterGameTests의 검증된 수동 호출 순서를 그대로 제품 호출로 옮겼다.
/// </remarks>
public sealed partial class ClientHostGame
{
    /// <summary>현재 프레임에 예약된 State7 전투 시작을 실제 Source와 함께 소비한다.</summary>
    /// <returns>예약을 소비했으면 참이다. 예약이 없으면 거짓이다.</returns>
    /// <remarks>
    /// 2026-12-05 1.801에서 b3f 자연 프레임 호출자로 추가했다. 직접 API 호출이나 7/8 합성으로 대신하지 않고,
    /// 원래 예약 Source를 약한 장치에서 다시 잠근 뒤 같은 원문 순서의 월드 설치로 넘긴다.
    /// </remarks>
    public bool RunPendingNativeBattleStartFrame()
    {
        if (!NativeBattleStartPending()) return false;
        NativeBattleSource source = _pendingNativeBattleSource!.Lock()
            ?? throw new InvalidOperationException("전투 시작 State7의 원래 Source 반납");
        _pendingNativeBattleSource = null; _pendingNativeBattleZone = 0;
        try
        {
            LoadOwnedNativeBattleWorld(source);
        }
        finally
        {
            // 월드/수송이 같은 Network 대여를 보유하므로 이번 배송 참조만 반납한다.
            source.Dispose();
        }
        return true;
    }

    /// <summary>같은 State7의 정리·캡처·CD·전투 prefix 뒤 새 전투 Session과 Zone·즉시8을 원문 순서로 설치한다.</summary>
    /// <param name="source">원래 예약 Source가 다시 잠근 실제 장치/네트워크다.</param>
    private void LoadOwnedNativeBattleWorld(NativeBattleSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        LocalMissionStateStorage state = _localState.State;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span) != 7)
            throw new InvalidOperationException("전투 State7 월드의 실제 다음7 예약 필요");

        // 원문 공통부는 부모 몸체 전에 next7을 current로 복사하고 다음 첫DWORD를 지운다.
        state.Next.Span.CopyTo(state.Current.Span);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
        bool reconnect = BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[0x84..]) != 0;
        var request = new ClientNativeBattleStartingRequest { Reconnect = reconnect, TextAddress = false };
        InstallOwnedNativeBattleWorldCore(source, request);
    }

    /// <summary>상대 1b가 쓴 현재7을 같은 동기 호출에서 실제 World 설치로 소비한다.</summary>
    /// <param name="source">현재 패킷이 실제로 빌린 같은 장치/네트워크다.</param>
    /// <remarks>
    /// 2026-12-07 1.812에서 H-1f3a3b4(b4)용으로 추가했다. cpppj UberGump::RunNativeBattleState의
    /// RunStarting→LoadNativeBattleWorldBody와 같은 본체이며, ReceivePeer가 이미 현재 블록에
    /// 주소·포트·7을 썼으므로 다음7 복사 없이 같은 설치 본체에 진입한다. 실패 시 다음7 예약과 같은
    /// 반납(진행 창·로딩 구간·미완성 Session/Runtime/수송 대여 회수)을 수행하고 호출자가 빌린 배송만 반납한다.
    /// </remarks>
    private void RunOwnedNativeBattleDirect(NativeBattleSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        LocalMissionStateStorage state = _localState.State;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span) != 7)
            throw new InvalidOperationException("전투 State7 월드의 실제 현재7 필요");
        bool reconnect = BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[0x84..]) != 0;
        var request = new ClientNativeBattleStartingRequest { Reconnect = reconnect, TextAddress = true };
        InstallOwnedNativeBattleWorldCore(source, request);
    }

    /// <summary>현재7이 확정된 뒤의 실제 전투 World 설치 본체다. 다음7·현재7 두 진입이 공유한다.</summary>
    /// <param name="source">실제 장치/네트워크를 빌린 같은 배송이다. 소유권을 넘기지 않는다. LAN 대기실에서 시작하면 null이며 새 TCP를 만든다(2.397).</param>
    /// <param name="request">같은 진입이 한 번 사용하는 실제 지역값이다.</param>
    /// <remarks>
    /// 2026-12-07 1.812에서 LoadOwnedNativeBattleWorld와 RunOwnedNativeBattleDirect가 공유하도록 분리했다.
    /// 호출 전에 현재 블록이 7이어야 하며(request.Starting 미캡처), 이 본체는 정리·캡처·Session·수송·모듈·로그인·Zone·즉시8을 원문 순서로 설치한다.
    /// </remarks>
    private void InstallOwnedNativeBattleWorldCore(NativeBattleSource? source, ClientNativeBattleStartingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("전투 State7 월드의 실제 시작 자료 없음");
        LocalMissionStateStorage state = _localState.State;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span) != 7)
            throw new InvalidOperationException("전투 State7 월드의 실제 현재7 필요");
        if (request.Starting is not null)
            throw new InvalidOperationException("전투 State7 월드의 실제 중복 캡처 오류");
        bool reconnect = request.Reconnect;
        try
        {
            // BeginLoading은 선택된 실제 로딩 UI를 검증하고 원문 LoadingMission 구간으로 진입한다.
            // 정리(Cleanup)가 이전 메타 Runtime 반납 때 텍스트 플래그를 지우므로, 플래그는 정리 뒤에 둔다.
            PrepareOwnedNativeBattleStarting(request, BeginNativeLoading);
            _nativeBattleUsesTextAddress = request.TextAddress || reconnect;
            PrepareOwnedNativeBattleWorldHandoff(request, source);

            HostSession session = PrepareNativeGeneralBattleSession(request);
            HostMissionRuntime runtime = _missionRuntime ?? throw new InvalidOperationException("전투 State7 월드의 실제 Runtime 없음");
            bool host = request.StoredZone;
            CompositeMissionTransport transport = BindNativeCampaignTransport(session, runtime, source?.Network,
                host ? CompositeTransportRole.LanHost : CompositeTransportRole.LanClient);
            // 신규 생성된 수송은 이제 Session의 CampaignTransportServices 대여가 수명을 보유하므로 초기 소유권을 반납해 세션 종료 시 함께 해제한다.
            if (source?.Network.Composite is null) transport.Dispose();
            // LAN 대기실에서 시작한 전투만 모드를 합의한다. 접속을 받기 전에 정책을 지정해야 한다(2026-12-25 DN 2.457 MOD-5b3).
            if (source is null) PrepareLanModBattle(host, transport);
            else { _lanModStart = null; _lanContext = null; } // 서버 메타맵의 전투는 일반 저장이다. 2026-12-25 DN 2.458(MOD-5b4)

            // 검증된 순서: 모듈→옵션→지형→섬→writer→시계 보정→로그인 상태/효과→Login→동시접속/Zone.
            PrepareNativeGeneralBattleModules(session);
            _ = PrepareNativeGeneralBattleOptions(session);
            PrepareNativeGeneralBattleTerrain(session);
            PrepareNativeGeneralBattleIslands(session);
            _ = PrepareNativeGeneralBattlePacketWriters(session);
            // LanClient의 State13 AttachCommander와 프레임 Poll도 같은 시계 보정을 사용한다.
            _nativeBattleClockSynchronization = CreateNativeClockSynchronization();
            PrepareNativeBattleLoginState(session);
            HostGeneralBattleLoginServices services = new()
            {
                Participation = session.GeneralBattleParticipation,
                RequestPhase = _stateResources.Music.ResultStateBox,
                Outpost = () => _challenge.Current,
                Clock = WindowsCrtClock.Read,
                WallSeconds = () => _surfaceGlobals.WallSeconds(),
                ConfigInt = (key, fallback) => { startup.Configuration.ReadInt(key, ref fallback); return fallback; },
                Server = CreateNativeGeneralBattleLoginServerEffects(session),
                Status = (kind, owner, parameter) => NativeWarnings.BattleStatus(unchecked((int)kind), unchecked((int)owner), unchecked((int)parameter)),
                Client = CreateNativeGeneralBattleLoginClientEffects(session),
                Timer = CreateNativeGeneralBattleLoginTimerEffects(session),
                // 저장 게임(서버 인수 뒤)의 Core 복원은 Chat 관리자를 다시 만든다. 메타 로그인과 같은 함수다. (2026-12-20 2.352)
                InitializeChat = () => ClientChatRuntime.InitializeClientChatManager(_chatManagerGlobals, _dotCommandGlobals,
                    _subscriberGlobals, _gameplay.CoreData.ActiveBox, startup.Configuration,
                    line => ErrorLog.RecordAssertion("Chat 원문 진단", @".\Chat.cpp", line)),
            };
            _ = session.PrepareGeneralBattleLogin(services);
            if (_localState.Simulconnect.Value)
            {
                int listenPort = 6799; startup.Configuration.ReadInt("gameServerPort", ref listenPort);
                session.CampaignTransport.Transport.ListenLan(unchecked((uint)listenPort));
            }
            // 동시접속 listener와 호스트 Zone 설치만 수행하며 자기 Fort 적재는 2Ah 수신으로 남긴다.
            if (host) InstallNativeGeneralBattleZone(session);

            // State7 tail과 즉시8 요청은 같은 로그인 상태 분배기의 공통 확정 안에서 실행한다.
            RawLocalMissionState login = _nativeBattleLoginState ?? throw new InvalidOperationException("전투 State7 로그인 분배기 미준비");
            login.RunStarting(() =>
            {
                // 원문 State7의 004993c0 위치다. 전투 월드 크기로 카메라 한계를 다시 정한다. 2026-12-20 2.347에서 추가했다.
                // 없으면 메타맵의 한계가 남아 참가자 카메라가 자기 섬에 닿지 못했다.
                InitializeNativeRendererView();
                _localState.ActivityEnd.Value = _surfaceGlobals.WallSeconds() + 10;
                BinaryPrimitives.WriteUInt32LittleEndian(state.Immediate.Span.Slice(4, 4), 20);
                login.Request(8);
                if (reconnect)
                {
                    _localState.SavedGame.Value = true;
                    SelectNativeReconnectFortName(session);
                    ShowNativeLoginProgress(LocalMissionProgress.ReconnectStarting, 0);
                }
                else
                {
                    if (_gameplay.Authority.Server)
                        session.GeneralBattleOptions.InitializeDensity(session.Game,
                            _gameplay.GameAux.ArchipelagoMinimumBox, _gameplay.GameAux.ArchipelagoMaximumBox, _gameplay.GameAux.ArchipelagoPercentBox);
                    _chatGlobals.Channels.Clear(0x40);
                    _chatGlobals.Channels.Clear(0x80);
                    ShowNativeLoginProgress(LocalMissionProgress.ConnectingStarting, 0);
                }
                ChangeNativeFortPalette(Encoding.UTF8.GetBytes(startup.Configuration.PathSpec("battlePal") + '\0'));
                FreezeLanModSeed(session, host);
            });
            // 팔레트가 정해진 뒤 월드 화면 영역·수집·그리기 장치를 묶는다. 2026-12-20 2.346에서 추가했다.
            // 없으면 전투 Session이 만들어져도 월드를 그리지 않아 이전 메타맵 화면이 남았다.
            BindNativeBattleWorldDrawing(session);
            // 검사 전용 session-dump가 cpppj(SessionStateDump는 현재 World가 있으면 모드와 무관)처럼 LAN 전투 World도 덤프한다. 반납은 RetireAbortedNativeBattleWorld·정리 경로의 UnbindSession이 한다.
            // 2026-12-24 DN 2.418: 그전에는 미션 경로만 묶어 LAN 전투의 덤프가 world 0이었다(DN-CP1529-1-02 HP 교차 대조용).
            _sessionDump?.BindSession(session);
            // 송금(0x6c) 수신의 안내·가산·재방송을 묶는다.
            session.BindBattleMoneyNotice((message, player, value) => NativeWarnings.BattleStatus(unchecked((int)message), unchecked((int)player), value));
        }
        catch
        {
            // State7/즉시8 실패 시 열린 진행 창과 로딩 구간을 자연 반납하고 즉시8 잔여 예약을 지운다.
            // 앞선 PrepareOwnedNativeBattleStarting의 부분 실패 접두(OwnerMode.Battle 등)는 보존하되 반제품 Session/Runtime/수송 대여는 즉시 회수한다.
            CloseNativeLoadingAtGate();
            BinaryPrimitives.WriteUInt32LittleEndian(state.Immediate.Span, 0);
            RetireAbortedNativeBattleWorld();
            throw;
        }
    }

    /// <summary>전투 월드의 화면 영역·수집·그리기 장치를 미션 진입과 같은 순서로 묶는다.</summary>
    /// <param name="session">방금 설치한 전투 Session이다.</param>
    /// <remarks>2026-12-20 2.346에서 추가했다.</remarks>
    private void BindNativeBattleWorldDrawing(HostSession session)
    {
        // 카메라 프레임 장치는 Session 조립이 이미 묶었다.
        ConfigureMissionCameraViewport(session);
        var storage = _surfaceGlobals.Storage;
        session.BuildWorldDrawingDevices(storage.Hash, storage.Pool, storage.Types, storage.Shapes, NativeMapView, _driver.Screen.Width, _driver.Screen.Height);
        BindMissionWorldDrawing(AssetTables.ShapeImage, session, AssetTables.Definitions);
        // 생산 덱의 유지 Idle을 켠다. 내용물은 로그인 완료 뒤 채워진다.
        EnsureMissionProductionDeck();
    }

    /// <summary>State7/즉시8 도중 실패한 미완성 Session·Runtime·수송·로그인 분배기를 앞선 부분 실패 접두 보존과 함께 반납한다.</summary>
    private void RetireAbortedNativeBattleWorld()
    {
        if (_missionRuntime is { } runtime)
        {
            HostSession session = runtime.Session;
            EndMods("replace");
            RetireLanModBattle();
            ReleaseNativeEditorPackets();
            _sessionDump?.UnbindSession(session);
            _worldSprites = null; _worldSpriteState = null; _worldTileModes = null;
            _worldPrelude = null; _worldCloudQueue = null; _worldShapesDb = null; _worldLogicalPalette = null;
            NativeMinimap.UnbindWorld();
            _missionBurning?.Dispose();
            _missionBurning = null;
            _missionAudio?.UnbindAbortedMission(session);
            session.BindFixedLoginPackets(null);
            session.ReleasePlayerRecordViews();
            session.ReleaseMissionFortLoginTimer();
            runtime.Dispose();
            _missionRuntime = null;
            _missionSession = null;
        }
        _nativeBattleLoginState = null;
        _nativeBattleClockSynchronization = null;
        _nativeMissionFortClockSynchronization = null;
        _nativeBattleUsesTextAddress = false;
        ClearNativeUserSelectionOwner();
    }
}
