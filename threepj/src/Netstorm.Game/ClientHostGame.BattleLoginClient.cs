using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Net;

// 일반 전투 로그인 상태기계와 클라이언트 큰 효과를 같은 Game 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>
/// 원문 CampaignClientServices/StateHooks의 로그인8~18 상태와 2b/28/67 수신 효과를 실제 Game 소유자에 결선한다.
/// 사용법: 일반 전투 준비 뒤 <see cref="PrepareNativeBattleLoginState"/>로 같은 720BYTE 분배기를 만들고
/// <see cref="CreateNativeGeneralBattleLoginClientEffects"/>를 <see cref="HostGeneralBattleLoginServices.Client"/>로 넘긴 뒤
/// <see cref="HostSession.PrepareGeneralBattleLogin"/>을 호출한다. 자연 State7→8 프레임 소비는 b3f가 이 RunState를 부른다.
/// 2026-12-05 1.785에서 분배기/클라이언트 효과를 시작했고, 1.786에서 연결·송신·진행·Fort/주소 갈래를 같은 장치에 이었다.
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>이번 일반 전투가 소유하는 로그인 상태 분배기다. 준비 전 조회는 명시 실패한다.</summary>
    private RawLocalMissionState? _nativeBattleLoginState;

    /// <summary>State13의 Commander 연결이 State7 Zone 설치와 같은 시계 보정을 쓰도록 보관한다.</summary>
    private RawClockSynchronization? _nativeBattleClockSynchronization;

    /// <summary>이번 일반 전투의 State8 접속이 현재 0x54의 40바이트 문자열을 쓰면 참이다.</summary>
    /// <remarks>2026-12-07 1.812에서 H-1f3a3b4(b4)의 1b 텍스트 접속을 잇려고 추가했다. cpppj RawCampaignSessionLogin.inc의 textAddress·재접속 분기에 대응하며, 1a·LAN 바이너리면 거짓이다. 로그인 분배기와 같은 수명을 공유하고 반납 때 지운다.</remarks>
    private bool _nativeBattleUsesTextAddress;

    /// <summary>
    /// 같은 720BYTE 블록과 HTML 배경으로 로그인 상태8~18 분배기를 실제 Game 장치에 결선한다.
    /// </summary>
    /// <param name="session">같은 준비된 일반 전투 Session이다.</param>
    /// <remarks>
    /// 실제 연결/상태/해제, 로그인 송신, 진행 창, Fort 존재·Core·주소·갱신, 서버 연결/Commander, 재접속 SP와 HUD 모드를
    /// 현재 Game/Session/수송에 연결한다. State15 서버 인수는 b4/R11, 미션 전용 World 설치는 R6이다.
    /// </remarks>
    public void PrepareNativeBattleLoginState(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        if (_nativeBattleLoginState is not null) throw new InvalidOperationException("일반 전투 로그인 상태 분배기 중복 준비");
        Memory<byte> background = (_htmlWindows?.Parser ?? throw new InvalidOperationException("일반 전투 로그인 상태의 실제 HTML 배경 없음")).Globals.Background;
        _nativeBattleLoginState = new RawLocalMissionState(OriginalEdition.Patch1078, _localState.State,
            CampaignMissionStarting.BindGlobals(_surfaceGlobals, background), new()
            {
                LogState = value => WriteNativeDiagnosticLog(29, "로컬 미션 상태 " + value + "\n"),
                Assertion = () => throw new InvalidOperationException("로그인 Native 즉시 요청의 기존 첫DWORD 비영"),
                InvalidState = value => throw new InvalidOperationException("로그인 Native 상태 미연결:" + value),
                WallSeconds = _surfaceGlobals.WallSeconds,
                // State17/18과 같은 레벨1d 결과 로그를 현재 진단 장치에 남긴다.
                ReconnectResult = accepted => WriteNativeDiagnosticLog(29, accepted ? "Reconnection accepted\n" : "Reconnection denied\n"),
                // State13의 실제 로그인 타이머 시작은 같은 장기 Login이 소유한다.
                LoginTimer = start => session.GeneralBattleLogin.Timer.Run(start),
                CloseProgress = CloseNativeMissionLoading,
                Progress = ShowNativeLoginProgress,
                ConnectServer = (address, port) =>
                {
                    // 한 PC 두 참가자 시험(--test-peer-port)만 상대 접속 포트를 바꾼다. 일반 실행은 원래 포트 그대로다(2.384).
                    if (_options.TestPeerPort is int testPeerPort) port = unchecked((uint)testPeerPort);
                    // 원문 general textAddress·재접속은 40바이트 문자열로 접속하고 1a·LAN은 20바이트 바이너리로 접속한다.
                    if (_nativeBattleUsesTextAddress)
                    {
                        ReadOnlySpan<byte> field = _localState.State.Current.Span.Slice(0x54, 40);
                        int end = field.IndexOf((byte)0);
                        if (end < 0) throw new InvalidOperationException("일반 전투 텍스트 주소의 실제 NUL 누락");
                        string target = System.Text.Encoding.Latin1.GetString(field[..end]);
                        session.CampaignTransport.ConnectPeerText(target, port);
                        return;
                    }

                    session.CampaignTransport.Connect(address, port);
                },
                ConnectionStatus = target => session.CampaignTransport.Status(target),
                ConnectionOpen = target => session.CampaignTransport.IsOpen(target),
                CloseConnection = target => session.CampaignTransport.Close(target),
                RenameConnection = (pending, owner) => session.CampaignTransport.Assign(pending, owner),
                LogConnection = (line, value) => WriteNativeDiagnosticLog(29, "연결 진단 " + line + ":" + value + "\n"),
                SendLogin = () => SendNativeGeneralBattleLoginPacket(session),
                ConnectedProgress = () => ShowNativeLoginProgress(_gameplay.World.MissionPost
                    ? LocalMissionProgress.MissionTransferring : _localState.SavedGame.Value ? LocalMissionProgress.ReconnectTransferring : LocalMissionProgress.Transferring, 0),
                ServerConnection = () => session.CampaignTransport.Registry.Cleanup().Transceivers[9],
                AttachCommander = token => (_nativeBattleClockSynchronization
                    ?? throw new InvalidOperationException("로그인 Commander의 실제 시계 보정 미설치")).Attach(session.CampaignTransport.Dispatch, token),
                FortAvailable = owner => owner < 9 && BinaryPrimitives.ReadUInt32LittleEndian(session.WorldTemplates.AsSpan(unchecked((int)owner) * 20, 4)) != 0,
                LoadCurrentFort = () => ReloadNativeGeneralBattleFort(session, session.MissionPlayer.TemplateOwner),
                FortCore = session.CurrentPlayerTemplateState,
                LocalAddress = () => session.CampaignTransport.Address(9),
                TouchFort = owner => session.NotifyPlayerTemplateState(owner),
                UiMode = ApplyNativeHudMode,
                RefreshFort = RefreshNativeWindowTitle,
                SetReconnectSp = amount =>
                {
                    float value = _gameplay.World.Editor != 0 ? 194162f : amount;
                    if (session.MissionPlayer.PlayerKnown != 0) session.Sp.Set(session.MissionPlayer.BattleOwner, BitConverter.SingleToUInt32Bits(value));
                    RefreshNativeGeneralBattleLogin();
                },
                InputMode = _ => RefreshNativeGeneralBattleLogin(),
                TakeServer = () => TakeNativeGeneralBattleServer(session),
            });
    }

    /// <summary>현재 로그인 상태 분배기의 공통144BYTE 실행이다. 28h 응답·2b·67 등이 같은 RunState로 부른다.</summary>
    public void RunNativeBattleLoginState() =>
        (_nativeBattleLoginState ?? throw new InvalidOperationException("일반 전투 로그인 상태 분배기 미준비")).Run();

    /// <summary>
    /// 연결 중 프레임이 예약된 로그인 상태(8~18)를 실제 공통 Poll로 소비한다.
    /// </summary>
    /// <remarks>
    /// 사용법: 제품 프레임이 입력 뒤 한 번 부른다. 준비 전이거나 예약 상태가 로그인 범위 밖이면 아무 것도 하지 않으며,
    /// 메뉴3/메타19~42 예약은 같은 720BYTE를 쓰는 기존 메뉴 분배기가 소비한다. 2026-12-05 1.787에서 b3f의 연결 중 프레임
    /// 관문 중 로그인 상태 소비를 먼저 연결했다. 자연 State7→8 생성 호출자 전체는 아직 b3f 후속이다.
    /// </remarks>
    public void PollNativeGeneralBattleLoginFrame()
    {
        if (_nativeBattleLoginState is null) return;
        uint next = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span);
        if (next is < 8 or > 18) return;
        _nativeBattleLoginState.Poll();
    }

    /// <summary>원문 UberGump::ShowLoginProgress의 번역·%s 제거·%d 치환·현재 진행 창 표시다.</summary>
    /// <param name="kind">현재 LocalMissionProgress 종류다.</param>
    /// <param name="remaining">카운트다운 남은 초이며 다른 종류에서는 쓰지 않는다.</param>
    /// <remarks>
    /// 2026-12-05 1.786에서 State7/8/9/10과 13의 진행 안내를 실제 HostMissionLoading에 연결하려고 추가했다.
    /// 주소 formatter 결과 대신 원문처럼 빈 %s를 지우고, %d만 정수 문자열로 바꾼 뒤 Cancel을 붙인다.
    /// </remarks>
    public void ShowNativeLoginProgress(LocalMissionProgress kind, int remaining)
    {
        string source = kind switch
        {
            LocalMissionProgress.MissionStarting => "Initializing.",
            LocalMissionProgress.ReconnectStarting => "Game Server disconnected.  Reconnecting to new Game Server.",
            LocalMissionProgress.ConnectingCountdown => "Connecting to Game Server %s - Countdown %d.",
            LocalMissionProgress.ReconnectCountdown => "Reconnecting to Game Server %s - Countdown %d.",
            LocalMissionProgress.ServerLost => "Connection to Game Server lost.",
            LocalMissionProgress.ConnectingStarting => "Connecting to Game Server. %s",
            LocalMissionProgress.Connecting => "Connecting to Game Server %s",
            LocalMissionProgress.Reconnecting => "Reconnecting to Game Server %s",
            LocalMissionProgress.Transferring => "Connected to server %s - Transferring.",
            LocalMissionProgress.ReconnectTransferring => "Reconnecting to new Game Server. Transferring.",
            LocalMissionProgress.MissionTransferring => "Starting Mission...",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), "현재 로그인 안내 종류 범위"),
        };
        string text = FormatNativeLoginProgressText(TranslateNativeChatText(source), remaining);
        _ = ShowNativeLoginWaiting(text);
    }

    /// <summary>번역된 로그인 진행 문구에서 빈 %s를 지우고 %d를 남은 초로 바꾼다.</summary>
    /// <param name="translated">현재 표시 부호화로 번역된 원문 문구다.</param>
    /// <param name="remaining">%d에 넣을 정수다.</param>
    /// <returns>원문처럼 두 치환만 마친 문구다.</returns>
    /// <remarks>2026-12-05 1.786에서 UberGump::ShowLoginProgress의 치환 규칙을 검사 가능한 순수 경계로 분리했다.</remarks>
    public static string FormatNativeLoginProgressText(string translated, int remaining)
    {
        ArgumentNullException.ThrowIfNull(translated);
        int address = translated.IndexOf("%s", StringComparison.Ordinal);
        string text = address >= 0 ? translated.Remove(address, 2) : translated;
        int countdown = text.IndexOf("%d", StringComparison.Ordinal);
        return countdown >= 0 ? text.Remove(countdown, 2).Insert(countdown, remaining.ToString(CultureInfo.InvariantCulture)) : text;
    }

    /// <summary>원문 State9의 지역 readonly Fort 이미지 27h 로그인 패킷을 만든다.</summary>
    /// <param name="session">같은 일반 전투 Session이다.</param>
    /// <returns>현재 구독자·이름·Fort 로그인 이미지로 작성한 완성 패킷 사본이다.</returns>
    /// <remarks>2026-12-05 1.786에서 SendLogin의 실제 본체를 검사 가능한 경계로 분리했다. 파일 읽기·임시 Template 반납은 ReadLoginImage가 맡는다.</remarks>
    public byte[] CreateNativeGeneralBattleLoginPacket(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("로그인 27h의 실제 VFS 없음");
        string path = PrepareNativeMetaFortPath();
        // 원문 템플릿 덤프는 같은 Client 레벨29 로그를 쓰며, 장치가 없으면 이미지 읽기가 거부된다.
        session.Templates.BindDiagnosticLog((level, text) => WriteNativeDiagnosticLog(level, text));
        FortImageData image = session.Templates.ReadLoginImage(path,
            DataManagerFileRead.Bind(NativeMetaFortLoadHooks(), startup.Files, () => new WindowsBaseFileDevice()), _localState.BattleTerritory.Value);
        int end = Array.IndexOf(session.HandleBuffer, (byte)0);
        if (end < 0) throw new InvalidOperationException("로그인 27h 이름의 NUL 누락");
        string handle = Encoding.Latin1.GetString(session.HandleBuffer, 0, end);
        uint subscriber = session.Gameplay.Subscribers?.MySubscriber.Value ?? throw new InvalidOperationException("로그인 27h의 실제 구독자 없음");
        return LocalMissionPackets.MakeLocalMissionLogin(subscriber, handle, image.Bytes()).Bytes().ToArray();
    }

    /// <summary>같은 완성 27h 패킷을 현재 서버9 연결에 실제 송신한다.</summary>
    /// <param name="session">같은 일반 전투 Session이다.</param>
    private void SendNativeGeneralBattleLoginPacket(HostSession session)
    {
        byte[] packet = CreateNativeGeneralBattleLoginPacket(session);
        if (!session.CampaignTransport.SendMutable(9, packet)) throw new InvalidOperationException("로그인 27h의 실제 연결 송신 실패");
        session.CampaignTransport.Flush();
    }

    /// <summary>
    /// 같은 Session의 로그인 클라이언트 큰 효과를 실제 Game 장치로 만든다.
    /// </summary>
    /// <param name="session">같은 준비된 일반 전투 Session이다.</param>
    /// <returns>고정 수신 2b/67/81 등이 사용할 효과 묶음이다. 아직 결선하지 않은 갈래는 null로 남겨 도달 시 명시 실패한다.</returns>
    /// <remarks>2026-12-05 1.785~1.786에서 나머지 클라이언트 효과 중 실제 장치가 있는 항목을 연결했다.</remarks>
    public MissionClientPacketHooks CreateNativeGeneralBattleLoginClientEffects(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("일반 전투 로그인 효과의 실제 설정 없음");
        return new()
        {
            Assertion = WriteNativeGeneralBattleLoginAssertion,
            ConfigInt = key => { int value = 0; startup.Configuration.ReadInt(key, ref value); return value; },
            // 버전 차이 Tell은 실제 공장에 알리고 섹션이 없으면 원문 로그만 남긴다.
            Tell = target =>
            {
                var input = _menuInput ?? throw new InvalidOperationException("로그인 Tell의 실제 메뉴 입력 없음");
                if (!input.TryShowTell(target)) ErrorLog.Note("TELL cannot find \"" + target + "\".");
            },
            WallSeconds = _surfaceGlobals.WallSeconds,
            Clock = WindowsCrtClock.Read,
            ResetCamera = () => ResetNativeGeneralBattleCamera(session),
            RefreshSp = RefreshNativeGeneralBattleLogin,
            OutpostOptions = (_, packet) => ClientNativeMetaBattleOptions.Receive(_challenge, packet, new ClientNativeMetaBattleOptionsHooks
            {
                Owner = () => _gameplay.Player.BattleOwner,
                Log = text => WriteNativeDiagnosticLog(9, text),
                GuySound = () => (_missionAudio ?? throw new InvalidOperationException("일반 67h의 실제 음향 없음")).PlayGlobal("guy.wav"),
                RefreshInfo = RefreshNativeMetaNsInfo,
            }),
            ReconnectUi = () => { NativeUberRoot.Recreate(); _menuDirty = true; },
            LocalFort = owner => LoadNativeGeneralBattleLocalFort(session, owner),
            OpenFortImage = owner => OpenNativeGeneralBattleRemoteFort(session, owner),
            ReadFortImage = (owner, image) => ReadNativeGeneralBattleRemoteFort(session, owner, image.Span),
            PeerAddress = owner => session.CampaignTransport.PeerAddress(unchecked((int)owner)),
            SaveReconnect = () => WriteNativeSavedState(session),
            PlayerUiBusy = () => _surfaceGlobals.Storage.OwnerMode.Battle && !_gameplay.World.MissionPost
                && _localState.ScriptBreak.Value == 0 && session.BattleFinished(),
            // 로그인 수신의 참가자 안내(접속함 3·응답 없음 2·끊김 5)는 cpppj `CampaignClientServices.cpp`(337행)·웹/elecpj처럼 기록과 다시 그리기만 한다.
            // 접속한 참가자마다 (3, 참가자, 1)이 와서 DN만 전투 시작 직후 10초짜리 "… is present"를 띄우던 차이(DN-MP-03-01)를 없앤다.
            // 2.381의 표시/지우기 배선(원본 004d3090 근거)은 연결 활동의 지우기(RemoveNativeConnectionStatus)에만 남는다. (2026-12-24 2.411)
            PlayerNotice = (kind, owner, value) => { ErrorLog.Note($"Player UI {kind} {owner} {value}"); _menuDirty = true; },
            AddChat = (subscriber, name, channel) => _ = _chatGlobals.Channels.AddToChannel(subscriber, name, channel),
            RemoveChat = (subscriber, channel) => _chatGlobals.Channels.RemoveFromChannel(subscriber, channel),
            ObserverAssertion = (expression, file, line) => _surfaceGlobals.Storage.AssertDisplay(expression, file, line),
            RunState = RunNativeBattleLoginState,
        };
    }
}
