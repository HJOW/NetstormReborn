using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Netstorm.Net;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 ClientPacketDispatch, MetaDisplayDevices 형식이 있다.
namespace Netstorm.Client;

// 장기 기본 표·41h·로그인·설정·버전·기술·변수·Native gameplay·Carrier/Construction·장기 CS·연결 종료·전투 시작·서버 발견·메타 geometry·챌린지 응답·Root 로그인·전투 설명·참가자 제거·참가자 이름·전투 옵션·참가자 추가·참가자 이동·전투 생성·전투 제거·항해 오류 묶음을 같은 분배기에 설치한다.
/// <summary>공통 패킷 분배기의 실제 소유자 조립이다. 장기 기본 표·41h·로그인·설정·버전·기술·변수·Native gameplay·Carrier/Construction·장기 CS·연결 종료·전투 시작·서버 발견·메타 geometry·챌린지 응답·Root 로그인·전투 설명·참가자 제거·참가자 이름·전투 옵션·참가자 추가·참가자 이동·전투 생성·전투 제거·항해 오류 묶음을 같은 분배기에 설치한다.</summary>
public static class ClientPacketDispatch
{
    /// <summary>같은 장기 분배기의 고정 수신기가 현재 표시 장치를 다시 찾도록 보관한다.</summary>
    private sealed class MetaDisplayDevices
    {
        /// <summary>현재 객체의 실제 가상 표시 갱신이다.</summary>
        public Action<uint>? RefreshObject;
        /// <summary>현재 지정 전투의 실제 표시 갱신이다.</summary>
        public Action<uint>? UpdateBattle;
        /// <summary>현재 지정 참가자와 마스크의 실제 표시 갱신이다.</summary>
        public Action<uint, uint>? UpdateParticipant;
        /// <summary>현재 공유 NSInfo의 실제 표시 갱신이다.</summary>
        public Action? RefreshInfo;
        /// <summary>현재 메타 전투 생성의 실제 공장·Rig 장치 조회다.</summary>
        public Func<ClientMetaBattleCreateHooks>? CreateBattle;
        /// <summary>현재 전투 객체의 실제 Rig 하차다.</summary>
        public Action<uint>? LeaveBattle;
        /// <summary>현재 실제 채팅 저장소의 참가자 망각이다.</summary>
        public Action<uint>? ForgetChat;
        /// <summary>현재 참가자 객체의 실제 방향별 Rig 하차다.</summary>
        public Action<uint, bool>? LeaveParticipant;
        /// <summary>현재 언어표와 표시 바이트로 메타 안내와 참가자 이름표를 번역한다.</summary>
        public Func<string, string>? TranslateText;
        /// <summary>현재 객체와 번역된 문구의 실제 안내 표시다.</summary>
        public Action<uint, string>? NoteSail;
        /// <summary>전투 옵션이 선택한 실제 전역 확인 음향이다.</summary>
        public Action? GuySound;
        /// <summary>전투 옵션이 선택한 실제 전체 HUD(Uber) 재생성이다. 2026-12-23 2.398에서 재접속 수신용으로 추가했다.</summary>
        public Action? RecreateUber;
        /// <summary>현재 참가자 기록을 같은 실제 Rig의 이동 목표에 반영한다.</summary>
        public Action<ReadOnlyMemory<byte>>? MoveParticipant;
        /// <summary>현재 메타 참가자 이동의 실제 음향과 음악 장치다.</summary>
        public ClientMetaMoveAudioHooks? MoveAudio;
        /// <summary>현재 전투의 실제 Chat 참가자 목록을 갱신한다.</summary>
        public Action? RefreshBattleChatMembers;
        /// <summary>현재 전투 Chat 대상과 참가자 목록을 갱신한다.</summary>
        public Action<uint>? RefreshBattleChatMode;
        /// <summary>현재 참가자 생성의 실제 장치다.</summary>
        public Action<Memory<byte>, ReadOnlyMemory<byte>>? ConstructParticipant;
        /// <summary>현재 참가자를 실제 Chat 채널에 추가한다.</summary>
        public Action<uint, ReadOnlyMemory<byte>, uint>? AddParticipantChat;
        /// <summary>현재 모든 참가자의 이름표와 NSInfo를 다시 만든다. 2026-12-25 DN 2.461에서 추가했다.</summary>
        public Action? RefreshPlayers;
    }
    /// <summary>분배기 수명과 같은 장치이며 별도 수송이나 UI의 수명을 붙잡지 않는다.</summary>
    private static readonly ConditionalWeakTable<RawPacketDispatch, MetaDisplayDevices> MetaDevices = new();
    /// <summary>서버 메뉴의 RefreshPlayers 명령이 0x88 수신과 같은 장치로 참가자 이름표를 모두 다시 만든다.</summary>
    /// <param name="packet">InstallDefaults를 마친 현재 분배기다.</param>
    /// <remarks>cpppj UberGump의 004d7181과 같다. 참가자가 없으면 아무 일도 하지 않는다. 2026-12-25 DN 2.461에서 추가했다.</remarks>
    public static void RefreshMetaPlayers(RawPacketDispatch packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        if (!MetaDevices.TryGetValue(packet, out MetaDisplayDevices? devices) || devices.RefreshPlayers is null) throw new InvalidOperationException("참가자 이름표의 기본 표 미설치");
        devices.RefreshPlayers();
    }
    /// <summary>같은 장기 Client 장치만 읽으며 실제 수신 UI/진단/활동 장치를 묶는다.</summary>
    /// <param name="dispatch">공통 분배기의 실제 시계/기록/종료 장치다.</param>
    /// <param name="game">같은 실제 Player/권한/현재 세션 소유자다.</param>
    /// <param name="connections">같은 실제 연결 Registry/Source 장부다.</param>
    /// <param name="surface">같은 실제 표면/시계/커널이다.</param>
    /// <param name="chat">창이 없어도 존재하는 실제 마스크/현재 UI 슬롯이다.</param>
    /// <param name="receive">실제 Chat UI 수신 입구다. 41h가 도착하면 호출된다.</param>
    /// <param name="assertion">원문 진단의 실제 선택 줄 소비자다.</param>
    /// <param name="activity">장기 연결 활성의 실제 벽시계/프레임/서버 조회다.</param>
    /// <param name="challenge">같은 Client 수명으로 유지하는 실제 CS 슬롯·할당 owner다. 0x7b·0x7c 후크 결합 수신기가 공유한다.</param>
    /// <param name="refreshMetaObject">현재 객체의 실제 가상 표시 갱신이다.</param>
    /// <param name="updateMetaBattle">지정한 전투 하나의 현재 실제 갱신이다.</param>
    /// <param name="updateMetaParticipant">지정 참가자와 마스크의 현재 실제 갱신이다.</param>
    /// <param name="refreshMetaInfo">현재 공유 NSInfo의 실제 표시 갱신이다.</param>
    /// <param name="createMetaBattle">현재 메타 전투 생성의 실제 공장·Rig 장치다.</param>
    /// <param name="leaveMetaBattle">현재 메타 전투 객체의 실제 Rig 하차다.</param>
    /// <param name="forgetMetaChat">현재 채팅 저장소의 참가자 망각이다.</param>
    /// <param name="leaveMetaParticipant">현재 참가자 객체의 방향별 Rig 하차다.</param>
    /// <param name="noteMetaSail">현재 객체에 항해 오류 안내를 붙인다.</param>
    /// <param name="metaGuySound">메타 전투 옵션 확인 음향을 재생한다.</param>
    /// <param name="translateMetaSail">현재 메타 안내와 참가자 이름표의 표시용 번역이다.</param>
    /// <param name="moveMetaParticipant">현재 참가자 기록의 실제 Rig 이동 장치다.</param>
    /// <param name="metaMoveAudio">현재 참가자 이동의 음향과 음악 장치다.</param>
    /// <param name="refreshMetaBattleChatMembers">현재 전투 Chat 참가자 목록 장치다.</param>
    /// <param name="refreshMetaBattleChatMode">현재 전투 Chat 대상과 목록 장치다.</param>
    /// <param name="constructMetaParticipant">현재 참가자 생성 장치다.</param>
    /// <param name="addMetaParticipantChat">현재 참가자의 Chat 추가 장치다.</param>
    /// <returns>장기 기본 표·41h·로그인·설정·버전·기술·변수·Native gameplay 묶음이 설치된 실제 분배기다.</returns>
    /// <remarks>2026-11-23 0.897에서 R4-6 전송·수신 묶음용으로 추가하고 0.898에서 설정·버전·기술·변수 묶음을, 0.899에서 Native gameplay 6종 묶음을, 0.934에서 장기 기본 18행을, 0.964에서 Carrier/Construction 묶음을, 0.966에서 장기 CS 묶음(0x7b·0x7c)을, 0.969에서 연결 종료 2번을, 0.970에서 전투 시작 1a/1b를, 0.971에서 로컬 서버 발견 0x66·메타 geometry 0x26을, 0.973에서 챌린지 로그인 응답 0x1d를, 0.974에서 Root 로그인 응답 0x0f를, 0.975에서 전투 설명 0x71·참가자 제거 0x21을, 0.977에서 참가자 이름 0x88·전투 옵션 0x67을, 0.978에서 참가자 추가 0x20·참가자 이동 0x22를, 0.979에서 전투 생성 0x23·전투 제거 0x24·항해 오류 0x25를 이었다. 근거: R4-6 남음의 "공통 41h가 Root.ReceiveNativePacketChat을 부르는 전송 설치"와 "NativeLoginPacketReceivers의 실제 MonoGame Root 설치 호출"과 InstallClientPacketDefaults의 기본 18행·Carrier/Construction 고정 F·장기 CS·2번·1a/1b·0x66·0x26·0x1d·0x0f·0x71·0x21·0x88·0x67·0x20·0x22·0x23·0x24·0x25 수신기다. 호스트는 10.78만 다루므로 판본을 고정한다.</remarks>
    public static RawPacketDispatch Build(
        PacketDispatchHooks dispatch,
        ClientGameplayGlobals game,
        ClientConnectionGlobals connections,
        ClientSurfaceGlobals surface,
        ClientChatWindowGlobals chat,
        Action<Memory<byte>> receive,
        Action<string, string, uint> assertion,
        ConnectionActivityHooks activity,
        ClientChallengeGlobals challenge,
        Func<uint>? recordRequested = null,
        Action<string>? openRecord = null,
        Func<string, int>? config = null,
        Action<uint, string>? diagnosticLog = null,
        Action<string>? tell = null,
        ClientNsInfoGlobals? nsInfo = null,
        Action? saveServers = null,
        Action<uint>? refreshMetaObject = null,
        Action<uint>? updateMetaBattle = null,
        Action<uint, uint>? updateMetaParticipant = null,
        Action? refreshMetaInfo = null,
        Func<ClientMetaBattleCreateHooks>? createMetaBattle = null, Action<uint>? leaveMetaBattle = null, Action<uint>? forgetMetaChat = null, Action<uint, bool>? leaveMetaParticipant = null, Func<string, string>? translateMetaSail = null, Action<uint, string>? noteMetaSail = null, Action? metaGuySound = null, Action<ReadOnlyMemory<byte>>? moveMetaParticipant = null, ClientMetaMoveAudioHooks? metaMoveAudio = null, Action? refreshMetaBattleChatMembers = null, Action<uint>? refreshMetaBattleChatMode = null, Action<Memory<byte>, ReadOnlyMemory<byte>>? constructMetaParticipant = null, Action<uint, ReadOnlyMemory<byte>, uint>? addMetaParticipantChat = null)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(connections);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(receive);
        ArgumentNullException.ThrowIfNull(assertion);
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(challenge);
        var packet = new RawPacketDispatch(OriginalEdition.Patch1078, dispatch);
        InstallDefaults(packet, game, connections, surface, chat, receive, assertion, activity, challenge, recordRequested, openRecord, config, diagnosticLog, tell, nsInfo, saveServers, refreshMetaObject, updateMetaBattle, updateMetaParticipant, refreshMetaInfo, createMetaBattle, leaveMetaBattle, forgetMetaChat, leaveMetaParticipant, translateMetaSail, noteMetaSail, metaGuySound, moveMetaParticipant, metaMoveAudio, refreshMetaBattleChatMembers, refreshMetaBattleChatMode, constructMetaParticipant, addMetaParticipantChat);
        return packet;
    }

    /// <summary>같은 장기 기본 표를 채우는 원문 순서로 전체 설치를 한 부모에서 호출한다. 수송 팩토리와 공유한다. 0.967에서 추가됐다.</summary>
    /// <param name="packet">같은 장기 분배기의 실제 공유 표다.</param>
    /// <param name="game">같은 실제 Player/권한/현재 세션 소유자다.</param>
    /// <param name="connections">같은 실제 연결 Registry/Source 장부다.</param>
    /// <param name="surface">같은 실제 표면/시계/커널이다.</param>
    /// <param name="chat">창이 없어도 존재하는 실제 마스크/현재 UI 슬롯이다.</param>
    /// <param name="receive">실제 Chat UI 수신 입구다. 41h가 도착하면 호출된다.</param>
    /// <param name="assertion">원문 진단의 실제 선택 줄 소비자다.</param>
    /// <param name="activity">장기 연결 활성의 실제 벽시계/프레임/서버 조회다.</param>
    /// <param name="challenge">같은 Client 수명으로 유지하는 실제 CS 슬롯·할당 owner다.</param>
    /// <param name="recordRequested">현재 요청 DWORD를 읽는다. 없으면 기록을 열지 않는다.</param>
    /// <param name="openRecord">현재 이름으로 같은 실제 기록을 닫고 새로 연다. 없으면 명시 실패한다.</param>
    /// <param name="config">현재 설정 정수를 읽는다. suppressVersionMessage 조회에 사용한다. 없으면 명시 실패한다.</param>
    /// <param name="diagnosticLog">원문 진단 로그에 쓴다. 없으면 명시 실패한다.</param>
    /// <param name="tell">버전 차이 Tell을 실제 UI에 알린다. 없으면 명시 실패한다.</param>
    /// <param name="nsInfo">같은 실제 NSInfo 서버 목록 owner다. 없으면 받는 즉시 명시 실패한다.</param>
    /// <param name="saveServers">현재 서버 목록을 사용자 홈에 저장한다. 없으면 명시 실패한다.</param>
    /// <param name="refreshMetaObject">현재 객체의 실제 가상 표시 갱신이다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="updateMetaBattle">지정 전투의 실제 갱신이다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="updateMetaParticipant">지정 참가자의 실제 갱신이다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="refreshMetaInfo">현재 공유 NSInfo 갱신이다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="createMetaBattle">현재 메타 전투 생성 장치다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="leaveMetaBattle">현재 전투 객체의 실제 Rig 하차다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="forgetMetaChat">현재 채팅 저장소의 참가자 망각이다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="leaveMetaParticipant">현재 참가자 객체의 방향별 Rig 하차다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="noteMetaSail">현재 객체에 항해 오류 안내를 붙인다.</param>
    /// <param name="metaGuySound">메타 전투 옵션 확인 음향을 재생한다.</param>
    /// <param name="translateMetaSail">현재 메타 안내와 참가자 이름표의 표시용 번역이다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="moveMetaParticipant">현재 참가자 기록의 실제 Rig 이동 장치다. 없으면 선택 위치에서 실패한다.</param>
    /// <param name="metaMoveAudio">현재 참가자 이동의 음향과 음악 장치다. 선택된 효과만 요구한다.</param>
    /// <param name="refreshMetaBattleChatMembers">현재 전투 Chat 참가자 목록 장치다. 선택 시 요구한다.</param>
    /// <param name="refreshMetaBattleChatMode">현재 전투 Chat 대상과 목록 장치다. 선택 시 요구한다.</param>
    /// <param name="constructMetaParticipant">현재 참가자 생성 장치다. 선택 시 요구한다.</param>
    /// <param name="addMetaParticipantChat">현재 참가자의 Chat 추가 장치다. 선택 시 요구한다.</param>
    /// <param name="processDiscoveryState">서버 발견 뒤 같은 현재 State를 즉시 실행하는 실제 Game 부모다.</param>
    /// <param name="processChallengeState">챌린지 로그인 응답 뒤 같은 현재 State를 즉시 실행하는 실제 Game 부모다.</param>
    /// <param name="dispatchNativeBattle">전투 시작의 실제 Source와 현재 State 부모를 연결한다.</param>
    public static void InstallDefaults(
        RawPacketDispatch packet,
        ClientGameplayGlobals game,
        ClientConnectionGlobals connections,
        ClientSurfaceGlobals surface,
        ClientChatWindowGlobals chat,
        Action<Memory<byte>> receive,
        Action<string, string, uint> assertion,
        ConnectionActivityHooks activity,
        ClientChallengeGlobals challenge,
        Func<uint>? recordRequested = null,
        Action<string>? openRecord = null,
        Func<string, int>? config = null,
        Action<uint, string>? diagnosticLog = null,
        Action<string>? tell = null,
        ClientNsInfoGlobals? nsInfo = null,
        Action? saveServers = null,
        Action<uint>? refreshMetaObject = null,
        Action<uint>? updateMetaBattle = null,
        Action<uint, uint>? updateMetaParticipant = null,
        Action? refreshMetaInfo = null,
        Func<ClientMetaBattleCreateHooks>? createMetaBattle = null, Action<uint>? leaveMetaBattle = null, Action<uint>? forgetMetaChat = null, Action<uint, bool>? leaveMetaParticipant = null, Func<string, string>? translateMetaSail = null, Action<uint, string>? noteMetaSail = null, Action? metaGuySound = null, Action<ReadOnlyMemory<byte>>? moveMetaParticipant = null, ClientMetaMoveAudioHooks? metaMoveAudio = null, Action? refreshMetaBattleChatMembers = null, Action<uint>? refreshMetaBattleChatMode = null, Action<Memory<byte>, ReadOnlyMemory<byte>>? constructMetaParticipant = null, Action<uint, ReadOnlyMemory<byte>, uint>? addMetaParticipantChat = null, Action? processDiscoveryState = null, Action? processChallengeState = null, Action<NativeBattleSource, bool>? dispatchNativeBattle = null, Func<(int Width, int Height)>? screenSize = null, Action<Netstorm.Client.Host.HostSession>? saveReconnect = null, Action? metaRecreateUber = null)
    {
        ArgumentNullException.ThrowIfNull(packet);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(connections);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(receive);
        ArgumentNullException.ThrowIfNull(assertion);
        ArgumentNullException.ThrowIfNull(activity);
        ArgumentNullException.ThrowIfNull(challenge);
        MetaDisplayDevices metaDevices = MetaDevices.GetValue(packet, static _ => new());
        metaDevices.RecreateUber = metaRecreateUber;
        metaDevices.RefreshObject = refreshMetaObject; metaDevices.UpdateBattle = updateMetaBattle; metaDevices.UpdateParticipant = updateMetaParticipant; metaDevices.RefreshInfo = refreshMetaInfo; metaDevices.CreateBattle = createMetaBattle; metaDevices.LeaveBattle = leaveMetaBattle; metaDevices.ForgetChat = forgetMetaChat; metaDevices.LeaveParticipant = leaveMetaParticipant; metaDevices.TranslateText = translateMetaSail; metaDevices.NoteSail = noteMetaSail; metaDevices.GuySound = metaGuySound; metaDevices.MoveParticipant = moveMetaParticipant; metaDevices.MoveAudio = metaMoveAudio; metaDevices.RefreshBattleChatMembers = refreshMetaBattleChatMembers; metaDevices.RefreshBattleChatMode = refreshMetaBattleChatMode; metaDevices.ConstructParticipant = constructMetaParticipant; metaDevices.AddParticipantChat = addMetaParticipantChat;
        ClientPacketDefaultObservers.Install18(packet, surface.Storage);
        ClientChatPacketReceiver.Install(game, surface, connections, chat, packet, receive);
        NativeLoginPacketReceivers.Install(game, connections, packet, assertion, activity);
        ClientMissionPacketDefaults.InstallMissionSendObservers(packet, surface.Storage);
        ClientMissionPacketDefaults.InstallSettings(packet, game);
        ClientMissionPacketDefaults.InstallVersionReply(packet, game, connections, surface);
        ClientTechnologyPacketDefaults.Install(packet, game, surface.Storage);
        ClientVariablePacketObservers.Install(packet, surface.Storage);
        // Native는 같은 현재 Session/Runtime을 빌리는 원본 gameplay 26개 고정 수신을 설치한다.
        if (surface.Storage.UsesNativeTransmissionDevices()) NativeGameplayPacketReceivers.Install(packet, game, surface.Storage);
        else
        {
            // 비Native 독립 조립은 기존에 지원한 개별 수신과 관찰기를 그대로 유지한다.
            NativeGameplayPacketReceivers.InstallWindAviary(game, packet);
            NativeGameplayPacketReceivers.InstallSunAviary(game, packet);
            NativeGameplayPacketReceivers.InstallRainAviary(game, packet);
            NativeGameplayPacketReceivers.InstallGun(game, packet);
            NativeGameplayPacketReceivers.InstallFlyer(game, packet);
            NativeGameplayPacketReceivers.InstallArcherAnimation(game, packet);
            NativeGameplayPacketReceivers.InstallTell(game, surface.Storage, packet);
        }
        // 원문 InstallClientPacketDefaults 순서(gameplay26F→carrier15F→construction8F→chat41h…)에서
        // carrier/construction은 chat 뒤가 아닌 gameplay 직후에 둔다. DN 기본 18행·41h 선행 순서는 유지한다.
        // 0x3f/0x5f/0x7d 송신 관찰기는 ClientVariablePacketObservers와 식이 같아 마지막 쓰기가 이긴다.
        NativeCarrierPacketReceivers.Install(packet, game, surface.Storage);
        NativeConstructionPacketReceivers.Install(packet, game, surface.Storage);
        // 같은 장기 CS만으로 묶이는 후크 결합 수신기(0x7b·0x7c)를 잇는다. 세션·메뉴·월드가 필요한 나머지 중 2번을 먼저 잇는다.
        ClientChallengePacketDefaults.Install(packet, challenge, surface.Storage);
        ClientMetaGameLogin.Install(packet, game, connections, challenge, surface.Storage);
        // 원문 앱 전역 2번 연결 종료를 같은 기본 표에 잇는다. 세션 효과는 실제 세션에 묶고 R6 본체까지 명시 실패한다. 0.969에서 추가됐다.
        ClientConnectionEndedReceiver.Install(
            packet,
            game,
            connections,
            connections.Activity,
            () => game.PlayerRecords.Records,
            () =>
            {
                // 실제 9번 장애 저장은 선택된 현재 세션에서만 실제 전체 owner를 보유한다.
                var session = game.RequireSession();
                using var pin = game.PinCurrentRuntime(session);
                session.SaveServerFailure(() => (saveReconnect ?? throw new InvalidOperationException("연결 종료 9번의 재접속 저장 장치 미연결"))(session));
            },
            owner =>
            {
                // 선행 flags 저장 뒤 선택된 현재 세션에서만 실제 방송 하위를 보유한다.
                var session = game.RequireSession();
                using var pin = game.PinCurrentRuntime(session);
                session.BroadcastConnectionPlayer(owner);
            });
        // 1a/1b 전투 시작을 같은 기본 표에 잇는다. 상태·예약·포트·구독자·검사·진단·복제·연결은 실제 장기 장치이며 기록 조회·열기는 호출자가 묶는다. 0.970에서 추가됐다.
        var battleHooks = new ClientStateBattleStartHooks
        {
            // 같은 실제 로컬 상태 블록 owner다.
            State = connections.LocalState.State,
            // 같은 실제 예약 수 owner다.
            ZonePending = connections.LocalState.ZonePending,
            // 현재 게임 포트를 읽는다.
            GamePort = () => game.GameServerPort.Value,
            // 같은 실제 자기 구독자 번호 owner다.
            Subscriber = game.Subscribers?.MySubscriber ?? throw new InvalidOperationException("전투 시작의 실제 구독자 미연결"),
            // 현재 요청 DWORD를 읽는다. 기록 owner가 없으면 열지 않는다.
            RecordRequested = recordRequested ?? (() => 0u),
            // 같은 실제 현재 검사 뷰다.
            Checking = surface.Storage.Checking(),
            // 현재 서버 여부를 읽는다.
            Server = () => game.Authority.Server,
            // 원문 진단의 실제 선택 줄 소비자다.
            Assertion = assertion,
            // 같은 실제 가변 복제 장부 토큰을 반환한다.
            Duplicate = buffer => connections.LocalState.ZonePackets.Duplicate(buffer, packet),
            // 현재 이름으로 같은 실제 기록을 닫고 새로 연다. 기록 owner가 없으면 명시 실패한다.
            OpenRecord = openRecord ?? (_ => throw new InvalidOperationException("전투 시작 기록 열기 미연결(R7)")),
            // 실제 현재 연결을 순서대로 닫는다.
            Disconnect = connections.Registry.Disconnect,
            // 1b의 현재 쓰기 뒤 같은 실제 상태 처리기를 동기 실행한다. 실제 UI State 부모가 없으므로 설치 후크에서 명시 실패한다.
            Run = () => throw new InvalidOperationException("전투 시작의 실제 UI State 부모 미연결"),
        };
        // 실제 배송 connection의 Source 선택 장치다. 비어 있으면 명시 실패한다.
        NativeBattleSource SelectSource(PacketConnection? connection) =>
            connection is null
                ? throw new InvalidOperationException("전투 시작의 실제 Source 미연결")
                : connections.PacketSources.Resolve(connection) ?? throw new InvalidOperationException("전투 시작의 실제 Source 미연결");
        // 실제 UI State 부모가 있으면 같은 배송을 인계하고 없으면 대여를 반납한다.
        void DispatchBattle(NativeBattleSource source, bool peer)
        {
            if (dispatchNativeBattle is null)
            {
                source.Dispose();
                throw new InvalidOperationException("전투 시작의 실제 UI State 부모 미연결");
            }
            dispatchNativeBattle(source, peer);
        }
        ClientStateBattleStart.Install(packet, battleHooks, SelectSource, DispatchBattle);
        // 0x66 로컬 서버 발견을 같은 기본 표에 잇는다. 상태·토큰·기한·벽시각·주소 조회는 실제 장기 장치이며 현재 36 뒤 동기 Run만 메뉴에 묶는다. 0.971에서 추가됐다.
        ClientLocalServerDiscovery.Install(packet, new ClientLocalServerDiscoveryHooks
        {
            // 같은 실제 로컬 상태 블록 owner다.
            State = connections.LocalState.State,
            // 같은 실제 검색 토큰 owner다.
            Token = connections.LocalState.LocalServerToken,
            // 같은 실제 검색 만료 기한 owner다.
            SearchEnd = connections.LocalState.LocalServerSearchEnd,
            // 경쟁 검색의 지연 선택에서만 호출하는 현재 벽시각이다.
            Wall = activity.WallSeconds,
            // 현재 sender의 실제 주소를 원문 IP:포트 BYTE 문자열로 변환한다.
            PeerAddress = sender => System.Text.Encoding.Latin1.GetBytes(CampaignTransportServices.FormatPeerAddress(connections.Registry.Address(unchecked((int)sender)))),
            // 현재 36 작성 뒤 같은 Game State 부모가 있으면 동기 실행한다.
            ProcessState = processDiscoveryState ?? (() => throw new InvalidOperationException("로컬 서버 발견의 실제 UI State 부모 미연결")),
        });
        // 0x26 메타 geometry를 같은 기본 표에 잇는다. 좌표·모드·진단은 실제 장기 장치이며 화면 한계만 후속에 묶는다. 0.971에서 추가됐다.
        ClientMetaGeometry.Install(packet, new ClientMetaGeometryHooks
        {
            // 같은 실제 최초 배치 좌표 owner다.
            Geometry = challenge.Geometry,
            // 005467d4의 같은 현재 모드 owner다.
            Mode = challenge.GeometryMode,
            // 실제 화면 논리 크기와 메타 크기로 현재 한계를 둔다. 화면 장치가 없으므로 명시 실패한다.
            // cpp처럼 현재 화면 크기와 서버가 보낸 메타 크기로 카메라 한계를 둔다. (2026-12-20 2.340)
            Limits = (width, height) =>
            {
                var screen = (screenSize ?? throw new InvalidOperationException("메타 geometry의 실제 화면 한계 미연결(화면 크기 장치 없음)"))();
                game.Camera.UpdateTargetLimits(screen.Width, screen.Height, width, height);
            },
            // 원문 진단의 실제 선택 줄 소비자다.
            Assertion = assertion,
        });
        // 0x1d 챌린지 로그인 응답을 같은 기본 표에 잇는다. 상태·구독자는 실제 장기 장치이며 진단·설정·알림·Run은 호출자가 묶는다. 0.973에서 추가됐다.
        // 원문 진단 로그·설정 조회가 없으면 받는 즉시 명시 실패한다.
        Action<uint, string> challengeLog = diagnosticLog ?? ((_, _) => throw new InvalidOperationException("챌린지 로그인 응답의 실제 진단 로그 미연결"));
        // 버전 차이 확인의 실제 설정·진단·알림 장치다. 없으면 확인 즉시 명시 실패한다.
        ClientMetaVersionHooks versionHooks = new()
        {
            Config = config ?? (_ => throw new InvalidOperationException("챌린지 로그인 응답의 실제 설정 미연결")),
            Log = challengeLog,
            Tell = tell ?? (_ => throw new InvalidOperationException("챌린지 로그인 응답의 실제 Tell 미연결")),
        };
        ClientChallengeLoginReply.Install(packet, new ClientChallengeLoginReplyHooks
        {
            // 원문 수준 1dh의 현재 응답코드 문구를 기록한다.
            Log = text => challengeLog(0x1d, text),
            // 004b4160의 실제 메타 버전 검사다.
            Version = (major, minor) => ClientMetaVersion.Check(major, minor, versionHooks),
            // 현재 블록에 28/12를 쓴 뒤 호출자가 연결한 같은 State 부모를 동기 실행한다.
            Run = processChallengeState ?? (() => throw new InvalidOperationException("챌린지 로그인 응답의 실제 UI State 부모 미연결")),
            // 같은 실제 로컬 상태 블록 owner다.
            State = connections.LocalState.State,
            // 같은 실제 구독자 번호 owner다.
            Subscriber = game.Subscribers?.MySubscriber ?? throw new InvalidOperationException("챌린지 로그인 응답의 실제 구독자 미연결"),
        });
        // 0x0f Root 로그인을 같은 기본 표에 잇는다. 상태·기록·갱신·정리·진단은 실제 장기 장치이며 버전 확인은 0x1d와 같은 호출자 장치를 공유하고 서버 값·목록·저장은 후속에 묶는다. 0.974에서 추가됐다.
        ClientRootLoginReply.Install(packet, new ClientRootLoginReplyHooks
        {
            // 같은 실제 로컬 상태 블록 owner다.
            State = connections.LocalState.State,
            // 00546908의 같은 실제 51×144BYTE 기록이다.
            Zones = connections.LocalState.MetaZoneRecords,
            // 같은 실제 현재 갱신 예약 owner다.
            Refresh = connections.LocalState.MetaRefresh,
            // 004b4160의 실제 버전 확인이다. 0x1d와 같은 호출자 장치를 공유한다.
            Version = (major, minor) => ClientMetaVersion.Check(major, minor, versionHooks),
            // 현재 마커 삭제/표 정리 부모다. 비영 마커 삭제에서만 실제 세션을 pin한다.
            ClearZones = () => RawMetaZoneCleanup.ClearRecords(
                connections.LocalState.MetaFirstReset,
                connections.LocalState.MetaZoneRecords,
                index => RawMetaZoneCleanup.ClearMarker(
                    connections.LocalState.MetaZoneRecords,
                    index,
                    (sid, flags) =>
                    {
                        // 비영 마커의 실제 가상 삭제에서만 현재 전체 Runtime을 선택한다.
                        var session = game.RequireSession();
                        using var pin = game.PinCurrentRuntime(session);
                        if (!ReferenceEquals(session.Pool, surface.Storage.Pool) || !ReferenceEquals(session.LocalState, connections.LocalState))
                        {
                            throw new InvalidOperationException("메타구역 삭제의 현재 Session/Pool/Client 불일치");
                        }

                        if (sid >= surface.Storage.Pool.Capacity || sid > ushort.MaxValue)
                        {
                            throw new ArgumentOutOfRangeException(nameof(sid), "메타구역 DWORD SID의 현재 Pool 물리 범위");
                        }

                        _ = session.DestroyForState((int)sid, flags);
                    })),
            // phase+44 서버 행 값을 갱신한다. 같은 실제 NSInfo 서버 목록에 쓴다.
            Checksum = value => (nsInfo ?? throw new InvalidOperationException("Root 로그인 응답의 실제 NSInfo 저장소 미연결")).SetServerValue(unchecked((int)BinaryPrimitives.ReadUInt32LittleEndian(connections.LocalState.State.Phase.Span.Slice(0x44, 4))), value),
            // 현재 서버 목록에 행을 추가한다. 같은 실제 NSInfo 서버 목록에 쓴다.
            Server = row => (nsInfo ?? throw new InvalidOperationException("Root 로그인 응답의 실제 NSInfo 저장소 미연결")).UpsertServer(row.Span, true),
            // 현재 서버 목록을 사용자 홈에 저장한다. 호출자가 묶은 실제 저장 장치가 없으면 명시 실패한다.
            SaveServers = saveServers ?? (() => throw new InvalidOperationException("Root 로그인 응답의 실제 서버 목록 저장 미연결(R7)")),
            // 원문 진단의 실제 선택 줄 소비자다.
            Assertion = assertion,
        });
        // 0x71 전투 설명을 같은 기본 표에 잇는다. 분배·CS·진단은 실제 장기 장치이며 설명 본문의 표시 장치는 후속에 묶는다. 0.975에서 추가됐다.
        ClientMetaBattleDescriptionReceiver.Install(
            packet,
            challenge,
            surface.Storage,
            (sender, body) => NativeMetaBattleDescription.Receive(challenge, body, new NativeMetaBattleDescriptionHooks
            {
                // 수준9의 무효 전투·설명 길이 진단이다.
                Log = text => challengeLog(9, text),
                // 현재 전투 기록의 실제 가상88이며 복사·정제 뒤 호출한다.
                RefreshObject = sid => (metaDevices.RefreshObject ?? (_ => throw new InvalidOperationException("전투 설명의 실제 표시 갱신 미연결(R6)")))(sid),
                // 현재 패킷이 지정한 전투만 갱신한다.
                UpdateBattle = battle => (metaDevices.UpdateBattle ?? (_ => throw new InvalidOperationException("전투 설명의 실제 전투 번호 갱신 미연결(R6)")))(battle),
            }));
        // 0x21 메타 참가자 제거를 현재 전투·Chat·Rig·NSInfo 장치에 잇는다. 0.975에서 추가하고 1.560에서 실제 하차를 연결했다.
        ClientMetaParticipantRemove.Install(packet, new ClientMetaParticipantRemoveHooks
        {
            // 같은 실제 CS 참가자40 기록 owner다.
            Challenge = challenge,
            // 같은 실제 메타맵 모드 owner다. 거짓이면 수신 전체를 건너뛴다.
            OwnerModeChallenge = () => surface.Storage.OwnerMode.Challenge,
            // 같은 실제 현재 검사 뷰다.
            Checking = surface.Storage.Checking(),
            // 원문 진단의 실제 선택 줄 소비자다.
            Assertion = assertion,
            // 수준9의 실제 진단 로그 장치다.
            Log = text => challengeLog(9, text),
            // 같은 실제 전투 표시 갱신 장치다. 실제 표시 장치가 없으므로 명시 실패한다.
            Battle = battle => (metaDevices.UpdateBattle ?? (_ => throw new InvalidOperationException("메타 참가자 제거의 실제 전투 표시 미연결(R6)")))(battle),
            // 현재 실제 Chat 채널 망각 장치다. 미설치 시 선택 위치에서 명시 실패한다.
            Chat = subscriber => (metaDevices.ForgetChat ?? (_ => throw new InvalidOperationException("메타 참가자 제거의 실제 Chat 망각 미연결(R6)")))(subscriber),
            // 같은 현재 실제 섬 장비 하차 장치다. 미설치 시 선택 위치에서 명시 실패한다.
            Leave = (sid, downward) => (metaDevices.LeaveParticipant ?? ((_, _) => throw new InvalidOperationException("메타 참가자 제거의 실제 섬 장비 하차 미연결(R6)")))(sid, downward),
            // 현재 공유 NSInfo 장치이며 미설치 시 선택 위치에서 실패한다.
            RefreshInfo = () => (metaDevices.RefreshInfo ?? (() => throw new InvalidOperationException("메타 참가자 제거의 실제 NSInfo 갱신 미연결(R6)")))(),
        });
        // 0x88 참가자 이름을 같은 기본 표·현재 번역·TYPE 등급·참가자/NSInfo 장치에 잇는다.
        var participantName = new ClientMetaParticipantNameHooks
        {
            // 같은 실제 CS 참가자40 기록 owner다.
            Challenge = challenge,
            // 항해 오류와 같은 현재 언어표를 매 호출 다시 조회한다.
            Translate = text => (metaDevices.TranslateText ?? (_ => throw new InvalidOperationException("메타 참가자 이름의 실제 번역 미연결(R6)")))(text),
            // 같은 실제 TYPE의 현재 기술 비트와 등급을 원문 순서로 조회한다.
            Weight = core => ClientMetaCoreWeight.Weight(core.Span, () => surface.Storage.Types.Count, index => (surface.Storage.Types[index].TechBitIndex, surface.Storage.Types[index].Level)),
            // 지정 참가자의 현재 실제 표시 장치이며 미설치 시 선택 위치에서 실패한다.
            Update = (id, mask) => (metaDevices.UpdateParticipant ?? ((_, _) => throw new InvalidOperationException("메타 참가자 이름의 실제 표시 갱신 미연결(R6)")))(id, mask),
            // 현재 공유 NSInfo 장치를 조회한다.
            RefreshInfo = () => (metaDevices.RefreshInfo ?? (() => throw new InvalidOperationException("메타 참가자 이름의 실제 NSInfo 갱신 미연결(R6)")))(),
        };
        ClientMetaParticipantName.Install(packet, participantName);
        metaDevices.RefreshPlayers = () => ClientMetaParticipantName.Refresh(participantName);
        // 0x67 전투 옵션을 같은 기본 표와 현재 실제 전역 음향·NSInfo에 잇는다. Uber 재생성은 후속이다.
        ClientMetaBattleOptions.Install(packet, new ClientMetaBattleOptionsHooks
        {
            // 같은 실제 장기 게임 전역 owner다.
            Game = game,
            // 같은 실제 CS owner다.
            Challenge = challenge,
            // 같은 실제 표면 저장소 owner다.
            Storage = surface.Storage,
            // 같은 실제 로컬 상태 owner다.
            Local = connections.LocalState,
            // 원문 진단의 실제 선택 줄 소비자다.
            Assertion = assertion,
            // 원문 수준9의 진단 문자열 장치다.
            Log = text => challengeLog(9, text),
            // 현재 실제 전역 guy.wav 장치를 선택 위치에서 다시 조회한다.
            GuySound = () => (metaDevices.GuySound ?? (() => throw new InvalidOperationException("메타 전투 옵션의 실제 음향 미연결(R6)")))(),
            // 현재 공유 NSInfo 장치를 조회한다.
            RefreshInfo = () => (metaDevices.RefreshInfo ?? (() => throw new InvalidOperationException("메타 전투 옵션의 실제 NSInfo 갱신 미연결(R6)")))(),
            // 최종 전투·비미션·저장 관문을 모두 통과할 때 실제 Uber 재생성 장치다. 제품 부모가 설치하지 않았으면 명시 실패한다.
            Reconnect = () => (metaDevices.RecreateUber ?? (() => throw new InvalidOperationException("메타 전투 옵션의 실제 Uber 재생성 미연결(R11)")))(),
        });
        // 0x20 메타 참가자 추가를 같은 기본 표에 잇는다. CS·모드·구독자·예약·Core·Player·진단은 실제 장기 장치이며 생성·전투·좌석·Chat·표시·NSInfo는 후속에 묶는다. 0.978에서 추가됐다.
        ClientMetaParticipantAdd.Install(packet, new ClientMetaParticipantAddHooks
        {
            // 같은 실제 CS 참가자40 기록 owner다.
            Challenge = challenge,
            // 같은 실제 메타맵 모드 owner다. 거짓이면 수신 전체를 건너뛴다.
            OwnerModeChallenge = () => surface.Storage.OwnerMode.Challenge,
            // 같은 실제 자기 구독자 번호 owner다.
            Subscriber = game.Subscribers?.MySubscriber ?? throw new InvalidOperationException("메타 참가자 추가의 실제 구독자 미연결"),
            // 같은 실제 메타 예약 owner다.
            MetaPending = connections.LocalState.MetaPending,
            // 같은 실제 메타 갱신 예약 owner다.
            MetaRefresh = connections.LocalState.MetaRefresh,
            // 같은 실제 Core/Player owner다.
            CoreData = game.CoreData,
            // 같은 실제 Player 전역이다.
            Player = game.Player,
            // 같은 실제 메타맵 모드를 읽는다.
            Metamap = () => surface.Storage.OwnerMode.Challenge ? 1u : 0u,
            // 원문 진단의 실제 선택 줄 소비자다.
            Assertion = assertion,
            // active 진단 뒤 현재 참가자 생성 장치를 선택한다. 미연결 시 명시 실패한다.
            Construct = (participant, packetBytes) => (metaDevices.ConstructParticipant ?? ((_, _) => throw new InvalidOperationException("메타 참가자 추가의 실제 생성 미연결(R6)")))(participant, packetBytes),
            // 캡처한 전투 실제 식별자의 특정 전투 표시 장치다. 실제 표시 장치가 없으므로 명시 실패한다.
            Battle = battle => (metaDevices.UpdateBattle ?? (_ => throw new InvalidOperationException("메타 참가자 추가의 실제 전투 표시 미연결(R6)")))(battle),
            // 같은 현재 참가자와 전투, 렌더러 및 SHP 포구에서 좌석을 계산한다.
            Seat = (participant, battle, seat) => NativeMetaSeatPosition.CalculateCurrent(challenge, surface.Storage, game.Camera, participant, battle, seat),
            // 원문 packet 이름 주소를 현재 실제 Chat 장치에 보낸다.
            Chat = (subscriber, name, flags) => (metaDevices.AddParticipantChat ?? ((_, _, _) => throw new InvalidOperationException("메타 참가자 추가의 실제 Chat 미연결(R6)")))(subscriber, name, flags),
            // 지정 참가자 ff 갱신이며 현재 장치를 선택한다.
            Update = (id, mask) => (metaDevices.UpdateParticipant ?? ((_, _) => throw new InvalidOperationException("메타 참가자 추가의 실제 표시 갱신 미연결(R6)")))(id, mask),
            // 현재 공유 NSInfo 장치를 조회한다.
            RefreshInfo = () => (metaDevices.RefreshInfo ?? (() => throw new InvalidOperationException("메타 참가자 추가의 실제 NSInfo 갱신 미연결(R6)")))(),
        });
        // 0x22 메타 참가자 이동을 같은 기본 표에 잇는다. CS·모드·구독자·known·소유자·검사·진단은 실제 장기 장치이며 효과·음향·Chat·표시·NSInfo는 후속에 묶는다. 0.978에서 추가됐다.
        ClientMetaParticipantMove.Install(packet, new ClientMetaParticipantMoveHooks
        {
            // 같은 실제 CS 참가자40 기록 owner다.
            Challenge = challenge,
            // 같은 실제 메타맵 모드 owner다. 거짓이면 수신 전체를 건너뛴다.
            OwnerModeChallenge = () => surface.Storage.OwnerMode.Challenge,
            // 같은 실제 자기 구독자 번호 owner다.
            Subscriber = game.Subscribers?.MySubscriber ?? throw new InvalidOperationException("메타 참가자 이동의 실제 구독자 미연결"),
            // 같은 실제 known 값을 읽는다.
            Known = () => game.Player.PlayerKnown,
            // 현재 local owner를 읽는다.
            Owner = () => game.Player.BattleOwner,
            // 원문 Ch.cpp의 현재 battle/좌석 진단 장치다.
            Assertion = assertion,
            // 현재 전투와 슬롯의 실제 지면·위치 음향 장치를 선택한다.
            Kick = (battle, slot) => ClientMetaSlotEffects.Explode(challenge, game, surface.Storage, battle, slot,
                (x, y, name) => (metaDevices.MoveAudio?.SoundAt ?? throw new InvalidOperationException("메타 슬롯 효과의 실제 위치 음향 미연결(R6)"))(x, y, name)),
            // 캡처 Battle+4 식별자의 실제 특정 표시 갱신 장치다. 실제 표시 장치가 없으므로 명시 실패한다.
            Battle = battle => (metaDevices.UpdateBattle ?? (_ => throw new InvalidOperationException("메타 참가자 이동의 실제 전투 표시 미연결(R6)")))(battle),
            // 쫓겨남은 원문 우선순위1의 전역 효과음을 고른다.
            KickedSound = () => (metaDevices.MoveAudio?.Sound ?? throw new InvalidOperationException("메타 참가자 이동의 실제 전역 음향 미연결(R6)"))("kickedoff.wav", 1),
            // 떨굼은 원문 우선순위0의 전역 효과음을 고른다.
            DropSound = () => (metaDevices.MoveAudio?.Sound ?? throw new InvalidOperationException("메타 참가자 이동의 실제 전역 음향 미연결(R6)"))("dropPiece.wav", 0),
            // 실제 장면 음악 감독에 입장 음악을 요청한다.
            Music = () => (metaDevices.MoveAudio?.Music ?? throw new InvalidOperationException("메타 참가자 이동의 실제 음악 미연결(R6)"))("anticipation.mus"),
            // 같은 참가자의 당시 위치로 실제 번개음을 재생한다.
            Thunder = (x, y) => (metaDevices.MoveAudio?.SoundAt ?? throw new InvalidOperationException("메타 참가자 이동의 실제 위치 음향 미연결(R6)"))(x, y, "thundercrack.wav"),
            // 같은 현재 참가자와 전투, 렌더러 및 SHP 포구에서 좌석을 계산한다.
            Seat = (participant, battle, seat) => NativeMetaSeatPosition.CalculateCurrent(challenge, surface.Storage, game.Camera, participant, battle, seat),
            // 현재 좌표를 쓴 같은 참가자의 실제 Rig 장치를 선택한다.
            Animate = participant => (metaDevices.MoveParticipant ?? (_ => throw new InvalidOperationException("메타 참가자 이동의 실제 Rig 미연결(R6)")))(participant),
            // 같은 전투의 실제 87BYTE에 원문 기본값을 쓰고 예약 영역을 보존한다.
            ResetOptions = options => RawMissionBattleOptions.Reset(OriginalEdition.Patch1078, options.Span),
            // 현재 전투 자료를 가변 0x67로 만들어 같은 실제 11번 연결에 전달한다.
            SendOptions = (battle, options) => ClientMetaDataSender.Send(battle, options, 87, payload => connections.Registry.SendMutableNative(11, payload, game.PlayerRecords.Records, surface.Storage.AssertDisplay)),
            // 현재 Chat 대상 표시와 전투 참가자 목록을 갱신한다.
            ChatMode = mode => (metaDevices.RefreshBattleChatMode ?? (_ => throw new InvalidOperationException("메타 참가자 이동의 실제 Chat 모드 미연결(R6)")))(mode),
            // 현재 전투 Chat 참가자 목록을 같은 장기 채널에 갱신한다.
            ChatMembers = () => (metaDevices.RefreshBattleChatMembers ?? (() => throw new InvalidOperationException("메타 참가자 이동의 실제 Chat 일원 미연결(R6)")))(),
            // 조건부로 현재 공유 NSInfo 장치를 조회한다.
            RefreshInfo = () => (metaDevices.RefreshInfo ?? (() => throw new InvalidOperationException("메타 참가자 이동의 실제 NSInfo 갱신 미연결(R6)")))(),
            // 같은 참가자의 현재 표시 장치를 선택한다.
            Update = (id, mask) => (metaDevices.UpdateParticipant ?? ((_, _) => throw new InvalidOperationException("메타 참가자 이동의 실제 표시 갱신 미연결(R6)")))(id, mask),
            // 현재 자기 전투와 같은 CS·Core 장부를 원문 관문에서 갱신한다.
            RefreshCore = () => ClientMetaParticipantAdd.RefreshCore(challenge, game.Player.BattleOwner, game.World.MissionPost, game.Player.PlayerKnown, game.CoreData),
            // 0x88 수신과 같은 현재 번역·TYPE 장치로 지정 참가자 이름표를 다시 쓴다.
            RebuildName = id => ClientMetaParticipantName.Rebuild(challenge.Participant(id), participantName),
        });
        // 0x23 메타 전투 생성은 현재 실제 공장 장치를 선택하며 미설치 시 명시적으로 실패한다. 0.979에서 추가하고 1.555에서 실제 장치를 연결했다.
        var battleCreateFallback = new ClientMetaBattleCreateHooks
        {
            // 같은 실제 CS 전투10 기록 owner다.
            Challenge = challenge,
            // Ch.cpp 1d1의 실제 진단 장치다.
            Assertion = assertion,
            // 수준9의 이미 존재 전투 진단 장치다.
            Log = text => challengeLog(9, text),
            // 같은 현재 전투 TYPE을 객체 생성 직전에 읽는다. 실제 공장 장치가 없으므로 명시 실패한다.
            BattleType = () => throw new InvalidOperationException("메타 전투 생성의 실제 전투 TYPE 미연결(R6)"),
            // 현재 TYPE/flags2의 실제 공장 장치다. 실제 공장 장치가 없으므로 명시 실패한다.
            Create = (_, _) => throw new InvalidOperationException("메타 전투 생성의 실제 공장 미연결(R6)"),
            // 생성한 같은 50BYTE 객체의 현재 물리다. 실제 월드 장치가 없으므로 명시 실패한다.
            Raw = _ => throw new InvalidOperationException("메타 전투 생성의 실제 객체 물리 미연결(R6)"),
            // 현재 종류 WORD 장치다. 실제 표시 장치가 없으므로 명시 실패한다.
            SetKind = (_, _) => throw new InvalidOperationException("메타 전투 생성의 실제 표시 미연결(R6)"),
            // 생성 객체의 가상 부모 장치다. 실제 월드 장치가 없으므로 명시 실패한다.
            Pop = (_, _, _, _) => throw new InvalidOperationException("메타 전투 생성의 실제 가상 부모 미연결(R6)"),
            // 같은 객체/지연10 Rig 생성 장치다. 실제 Rig 장치가 없으므로 명시 실패한다.
            Animate = (_, _) => throw new InvalidOperationException("메타 전투 생성의 실제 Rig 미연결(R6)"),
        };
        ClientMetaBattleCreate.Install(packet, battleCreateFallback, () => surface.Storage.OwnerMode.Challenge,
            () => metaDevices.CreateBattle?.Invoke() ?? battleCreateFallback);
        // 0x24 메타 전투 삭제를 같은 기본 표와 현재 실제 하차 장치에 잇는다. 0.979에서 추가하고 1.557에서 하차를 연결했다.
        ClientMetaBattleRemove.Install(packet, new ClientMetaBattleRemoveHooks
        {
            // 같은 실제 CS 전투10 기록 owner다.
            Challenge = challenge,
            // 수준9의 없는 전투 진단 장치다.
            Log = text => challengeLog(9, text),
            // 같은 현재 실제 섬 장비 하차 장치다. 미설치 시 선택 위치에서 명시 실패한다.
            Leave = sid => (metaDevices.LeaveBattle ?? (_ => throw new InvalidOperationException("메타 전투 제거의 실제 섬 장비 하차 미연결(R6)")))(sid),
            // Ch.cpp 696의 참가자 잔존 진단 장치다.
            Assertion = assertion,
        }, () => surface.Storage.OwnerMode.Challenge);
        // 0x25 메타 항해 오류를 현재 CS·구독자·번역·Tell·표시 장치에 잇는다. 객체 안내는 후속이다. 0.979에서 추가하고 1.562에서 번역을 연결했다.
        ClientMetaSailError.Install(packet, new ClientMetaSailErrorHooks
        {
            // 같은 실제 CS 참가자40 기록 owner다.
            Challenge = challenge,
            // 현재 CS 부재의 원문 진단이다.
            Assertion = assertion,
            // 같은 실제 자기 구독자 번호 owner다.
            Subscriber = game.Subscribers?.MySubscriber ?? throw new InvalidOperationException("메타 항해 오류의 실제 구독자 미연결"),
            // 오류 1~4의 원문을 한 번 번역하는 표시 장치다. 실제 번역 장치가 없으므로 명시 실패한다.
            Translate = message => (metaDevices.TranslateText ?? (_ => throw new InvalidOperationException("메타 항해 오류의 실제 번역 미연결(R6)")))(message),
            // 현재 기록+b8의 같은 객체에 현재 실제 안내 장치를 연결한다.
            Note = (id, text) => (metaDevices.NoteSail ?? ((_, _) => throw new InvalidOperationException("메타 항해 오류의 실제 안내 미연결(R6)")))(id, text),
            // 오류 5~7의 원문 Tell 섹션을 실행한다. 호출자 알림 장치를 공유한다.
            Tell = tell ?? (_ => throw new InvalidOperationException("메타 항해 오류의 실제 Tell 미연결(R6)")),
            // 마지막 현재 기록+0 식별자를 현재 표시 장치에서 ff로 갱신한다.
            Update = (id, mask) => (metaDevices.UpdateParticipant ?? ((_, _) => throw new InvalidOperationException("메타 항해 오류의 실제 표시 갱신 미연결(R6)")))(id, mask),
        }, () => surface.Storage.OwnerMode.Challenge);
    }
}
