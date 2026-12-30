// 같은 Root의 실제 채팅 창·관계표·설정·음향과 뉴스 생성기를 수신에 연결한다.
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>UberHud.inc의 실제 UI 수신 소비자와 Root 수명 결선이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Session 교체 뒤에도 같은 현재 장기 소유자를 조회하는 실제 UI 수신 부모다.</summary>
    private HostChatReceive? _nativeChatReceive;
    /// <summary>이미 생성한 실제 창/설정/Identity/HTML 장치를 연결한다. 공통 패킷 표의 설치는 별도 부모다.</summary>
    private void InitializeNativeChatReceive()
    {
        var startup = _startup ?? throw new InvalidOperationException("Chat 수신 실제 시작 설정 없음");
        var menu = _mainMenu ?? throw new InvalidOperationException("Chat 수신 실제 공통 트리 없음");
        _nativeChatReceive = new(_gameplay, _surfaceGlobals, _subscriberGlobals, _chatWindowGlobals, startup.Configuration,
            subscriber => (_nativeChatIdentity ?? throw new InvalidOperationException("Chat 수신 실제 Identity 없음")).FindSenderOwner(subscriber), menu.Tree, _driver.Screen, NativeChatWindows,
            () => (_missionSession ?? throw new InvalidOperationException("Chat 관계 관전자의 현재 월드 없음")).HiddenPlayers, new()
            {
                Sound = name => (_missionAudio ?? throw new InvalidOperationException("Chat 실제 장기 음향 장치 없음")).PlayGlobal(name),
                SaveNewsTime = SaveNativeChatNewsTime,
                News = (body, width, height) =>
                {
                    _ = NativeMapView();
                    var windows = _htmlWindows ?? throw new InvalidOperationException("Chat 뉴스 실제 HTML 소유자 없음");
                    var factory = _htmlFactory ?? throw new InvalidOperationException("Chat 뉴스 실제 HTML 생성기 없음");
                    windows.SetMapView(NativeMapView); factory.Factory.Show(body, 0, width, height); _menuDirty = true;
                },
                Log = (level, text) => ErrorLog.Note("Chat 원문 진단 " + level.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + text),
            });
    }
    /// <summary>공통41h 수신기와 로컬 fallback이 같은 현재 UI/패킷 물리를 사용한다.</summary>
    public void ReceiveNativePacketChat(Memory<byte> packet) => (_nativeChatReceive ?? throw new InvalidOperationException("실제 Root Chat 수신 미설치")).Receive(packet);
    /// <summary>R11 송수신 펌프가 소비하는 실제 패킷 분배기다.</summary>
    public RawPacketDispatch PacketDispatch => _packetDispatch ?? throw new InvalidOperationException("패킷 분배기 미설치");
    /// <summary>공통 패킷 분배기에 41h·로그인·설정·버전·기술·변수 묶음을 설치한다.</summary>
    /// <remarks>2026-11-23 0.897·0.898에서 R4-6 전송·수신 묶음용으로 추가했다. 근거: R4-6 남음의 "공통 41h가 Root.ReceiveNativePacketChat을 부르는 전송 설치"와 "NativeLoginPacketReceivers의 실제 MonoGame Root 설치 호출"이다. 0.970에서 실제 기록 조회·열기를 묶어 1a/1b의 기록 갈래를 Root에 연결했고, 0.973에서 실제 설정 조회·진단 로그를 묶어 0x1d의 진단·버전 갈래를 Root에 연결했으며, 0.974에서 실제 송신 기록·Player 조회·지연 분포를 묶어 수송 팩토리와 같은 후크 모양으로 맞췄고, 0.981에서 실제 NSInfo 서버 목록·저장을 묶어 0x0f의 서버 목록 갈래를 Root에 연결했으며, 0.990에서 실제 메뉴 Tell을 묶어 0x0f·0x1d의 버전 안내 갈래를 Root에 연결했다(Tell 없음은 진단만 남긴다. 1.732에서 챌린지 응답 Run을 같은 Game State 부모에 연결). 종료·닫기·반납은 수송이 없어 명시 거부한다.</remarks>
    private void InstallClientPacketDispatch()
    {
        _packetDispatch = new RawPacketDispatch(Netstorm.Core.Original.OriginalEdition.Patch1078,
            new PacketDispatchHooks
            {
                Now = () => unchecked((uint)_clientClock.Frame.Value.Number),
                Record = (connection, packet, length) => PacketRecordOwner.Write(false, connection, packet, length),
                Terminate = _ => throw new InvalidOperationException("패킷 종료 미연결(R11)"),
                Close = _ => throw new InvalidOperationException("패킷 닫기 미연결(R11)"),
                Release = _ => throw new InvalidOperationException("패킷 반납 미연결(R11)"),
                // 실제 송신 복사/쓰기 뒤 방향1 기록이다. 수송 backend가 붙기 전까지 호출되지 않는다.
                Sent = (connection, packet, length) => PacketRecordOwner.Write(true, connection, packet, length),
                // 재할당 뒤에도 같은 현재 Player9 기록을 조회한다.
                Players = () => _gameplay.PlayerRecords.Records,
                // 실제 Client 장기 분포/벽시각/CRT를 TCP/UDP Poll만 선택한다. 수송 backend가 붙기 전까지 호출되지 않는다.
                Delay = _connections.PacketDelays(),
            });
        InstallClientPacketDefaults(_packetDispatch);
    }

    /// <summary>이미 소유/공개한 실제 전송의 같은 분배기에 기존 Client 기본 표를 설치한다. 새 분배기/Source를 만들지 않는다.</summary>
    private void InstallClientPacketDefaults(RawPacketDispatch packet)
    {
        _packetDispatch = packet;
        ClientPacketDispatch.InstallDefaults(packet, _gameplay, _connections, _surfaceGlobals, _chatWindowGlobals, ReceiveNativePacketChat,
            (expression, file, line) => _surfaceGlobals.Storage.AssertDisplay(expression, file, line),
            NativeConnectionActivityHooks(),
            _challenge,
            () => PacketRecordOwner.Requested.Value,
            PacketRecordOwner.Open,
            key => (_startup ?? throw new InvalidOperationException("Chat 수신 실제 시작 설정 없음")).Configuration.GetInt(key),
            (code, text) => ErrorLog.Note($"원문 진단 0x{code:X}: {text}"),
            // 0x0f·0x1d 버전 차이 Tell을 실제 메뉴 HTML 공장에 알린다. 없으면 진단만 남긴다. 챌린지 응답 Run은 같은 Game State 부모를 사용한다.
            section =>
            {
                var input = _menuInput ?? throw new InvalidOperationException("버전 안내의 실제 메뉴 입력 없음");
                if (!input.TryShowTell(section)) ErrorLog.Note("원문 진단 0x1d: TELL cannot find \"" + section + "\".");
            },
            _nsInfoGlobals,
            SaveRootServerList, RefreshNativeMetaObject, UpdateNativeMetaBattle, UpdateNativeMetaParticipant, RefreshNativeMetaNsInfo, NativeMetaBattleCreateDevices, LeaveNativeMetaBattle, _chatGlobals.Channels.Forget, LeaveNativeMetaParticipant, TranslateNativeChatText, ShowNativeObjectNote,
            () => (_missionAudio ?? throw new InvalidOperationException("메타 전투 옵션의 실제 장기 음향 미설치")).PlayGlobal("guy.wav"), MoveNativeMetaParticipant,
            new ClientMetaMoveAudioHooks
            {
                // 전역 소리의 원문 우선순위와 실제 재생 장치를 유지한다.
                Sound = (name, priority) => { _ = (_missionAudio ?? throw new InvalidOperationException("메타 이동의 실제 장기 음향 미설치")).PlayAmbient(name, 0, 0, 0, priority, 0); },
                // 현재 음향 시야에서 같은 좌표의 번개 소리를 재생한다.
                SoundAt = (x, y, name) => (_missionAudio ?? throw new InvalidOperationException("메타 이동의 실제 위치 음향 미설치")).PlayEffectAt(x, y, name, 0),
                // 같은 실제 장면 음악 감독에 현재 곡을 요청한다.
                Music = name => NativeStateAudio.RequestSceneMusic(name),
            },
            // 현재 같은 CS·Player·Chat 채널의 전투 참가자를 다시 구성한다.
            () => ClientMetaBattleChat.RefreshMembers(_challenge, _gameplay, _chatGlobals.Channels), RefreshNativeMetaBattleChatMode,
            // 추가 참가자를 현재 실제 구독자와 Chat 채널에 전달한다.
            constructMetaParticipant: ConstructNativeMetaParticipant,
            addMetaParticipantChat: (subscriber, name, flags) => ClientMetaBattleChat.AddParticipant(_chatGlobals.Channels, () => _subscriberGlobals.MySubscriber.Value, subscriber, name, flags),
            processDiscoveryState: () => EnsureNativeStateDispatcher().Run(),
            processChallengeState: () => EnsureNativeStateDispatcher().Run(),
            dispatchNativeBattle: DispatchOwnedNativeBattleStart,
            // 메타 geometry(0x26)의 카메라 한계가 읽는 현재 화면 크기다.
            screenSize: () => (_driver.Screen.Width, _driver.Screen.Height),
            // 서버 연결이 끊길 때의 재접속 자료는 커서와 같은 저장 상태 작성자가 쓴다.
            saveReconnect: WriteNativeCursorSavedState,
            // 0x67 전투 옵션이 저장 전투(재접속)에서 선택하는 전체 HUD 재생성이다(2026-12-23 2.398).
            metaRecreateUber: () => { NativeUberRoot.Recreate(); _menuDirty = true; });
    }

    /// <summary>연결 활성 수신이 현재 Client의 벽시계·프레임·서버와 정리 장치를 읽도록 묶는다.</summary>
    private ConnectionActivityHooks NativeConnectionActivityHooks() => new()
    {
        // 연결 감시(RawConnectionHealth)가 프레임 게임 벽시각과 빼므로 같은 기준으로 적는다. 앱 경과 시각(_clock.NowSeconds)을 쓰면
        // 일반 실행에서 참가자가 서버 장애로 오판한다. cpppj client->WallSeconds()에 대응한다(2026-12-22 2.380).
        WallSeconds = () => _surfaceGlobals.WallSeconds(),
        FrameNumber = () => unchecked((uint)_clientClock.Frame.Value.Number),
        Server = () => _gameplay.Authority.Server,
        EraseStatus = RemoveNativeConnectionStatus,
    };

    /// <summary>004d3090의 미션 선행관문 뒤에만 실제 WarningMessages의 같은 키를 지연 제거한다.</summary>
    private void RemoveNativeConnectionStatus(uint kind, uint player) => SetNativeParticipantStatus(kind, player, false);

    /// <summary>
    /// 004d3090(kind, participant, enabled, 0, "")이다. 미션 선행관문을 지난 뒤 enabled면 안내를 표시하고 아니면 같은 키를 제거한다.
    /// cpppj SetNativeMetaParticipantStatus에 대응하며 로그인 수신의 안내와 연결 활동의 지우기가 함께 쓴다(2026-12-22 2.381).
    /// </summary>
    private void SetNativeParticipantStatus(uint kind, uint participant, bool enabled)
    {
        if (_gameplay.World.MissionPost && kind is not (11 or 16)) return;
        NativeWarnings.ShowText(unchecked((int)kind), unchecked((int)participant), enabled, 0, "");
    }
}
