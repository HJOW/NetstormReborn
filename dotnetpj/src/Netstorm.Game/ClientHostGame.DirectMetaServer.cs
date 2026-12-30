using System.Buffers.Binary;

// 11.01 멀티플레이어 서버 직접 접속(IPv4[:포트] 입력)을 LAN 선택 창·State19·메타 접속 상태에 연결한다.
// 근거: cpppj client/UberLan.inc·UberMeta.inc·UberEditor.inc·MetaConnectionRuntime.cpp(CP1561), AGENTS 3차(`3ab4e9c36`).
// 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>게임 창을 담당하는 부분 클래스다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>직접 서버 접속의 선택 주소·로그인 기한·실패 안내 상태다. State19 정리 뒤에도 유지한다.</summary>
    private readonly ClientDirectMetaServer _directMeta = new();

    /// <summary>형식 오류로 거부한 입력이다. 오류 창의 OK로 입력창을 다시 열 때 이 값을 그대로 채우고 비운다. 없으면 null이다.</summary>
    private string? _directMetaDraft;

    /// <summary>설정에 저장하는 마지막 유효 직접 접속 주소의 키다(cpppj와 같은 options.cfg 키).</summary>
    private const string MultiplayerServerAddressKey = "multiplayerServerAddress";

    /// <summary>
    /// LAN 선택 창의 "Connect to Multiplayer Server"(Connect,7)에서 마지막 유효 IPv4:포트를 공통 입력창에 띄운다.
    /// 확정하면 검사 뒤 설정에 정규화해 저장하고 입력 큐로 Connect,8을 보내 입력창이 닫힌 뒤 실제 State19 준비를 시작한다.
    /// 잘못된 값은 저장·접속하지 않고 LAN 창 자리에 형식 안내를 띄우며, 그 OK(Connect,7)가 거부한 입력을 채운 입력창을 다시 연다. 취소하면 LAN 선택 창으로 돌아간다.
    /// </summary>
    /// <remarks>
    /// cpppj UberGump::OpenMetaServerInput과 같다. DN의 <c>Tell,Blank</c>은 모든 창을 닫아 입력창까지 없애므로(실행 확인),
    /// cpppj의 "입력창 위 안내" 대신 기존 LAN 오류 창 방식으로 같은 결과(안내 뒤 입력 유지)를 낸다. 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.
    /// </remarks>
    private void OpenNativeMetaServerInput()
    {
        if (_missionSession is null) throw new InvalidOperationException("직접 메타 접속의 실제 Fort 없음");
        var dialog = _saveFortDialog ?? throw new InvalidOperationException("직접 메타 접속 입력의 실제 대화상자 없음");
        var config = _startup!.Configuration.Configuration;
        CloseNativeLanLobby();
        string initial = _directMetaDraft ?? config.Get(MultiplayerServerAddressKey) ?? "";
        _directMetaDraft = null;
        _ = dialog.ShowScenarioInput(TranslateOuter("Multiplayer Server IPv4[:port]?"), initial, 80, false, new SaveFortDialogContext
        {
            EditorAccept = text =>
            {
                RootServerEndpoint endpoint;
                try { endpoint = RootServerRecords.ParseMultiplayerServerAddress(text, _startup!.Configuration.GetInt("rootServerBasePort")); }
                catch (ArgumentException error)
                {
                    // 잘못된 값은 저장·접속하지 않는다. 입력창을 닫고 형식 안내를 띄우며, OK가 같은 입력을 채운 입력창을 다시 연다.
                    ErrorLog.Note("직접 메타 접속 주소 거부: " + error.Message);
                    _directMetaDraft = text;
                    ShowNativeLanWindow($"<p>{LanHtmlText(TranslateOuter("Invalid server address. Enter IPv4[:port], port 1-65535."))}\n$Button={TranslateOuter("OK")},Connect,7\n");
                    return true;
                }
                _directMeta.Select(endpoint);
                config.Set(MultiplayerServerAddressKey, _directMeta.Endpoint);
                _driver.Input.PushCommand(0x020000c4, 0, 8);
                return true;
            },
            EditorCancel = OpenNativeLanChoice,
        });
    }

    /// <summary>
    /// 실제 State19(Fort·Core·CS 준비)를 예약한다. <paramref name="direct"/>가 참이면 선택한 주소로 직접 접속하고(Connect,8),
    /// 거짓이면 기존 UDP 검색·필요 시 로컬 서버 실행을 고른다(Connect,9). 접속 성공·ACK를 합성하지 않는다.
    /// </summary>
    /// <param name="direct">직접 접속이면 참이다.</param>
    /// <remarks>cpppj UberGump::RequestMetaServer와 같다. 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    private void RequestNativeMetaServer(bool direct)
    {
        if (_missionSession is null) throw new InvalidOperationException("메타 접속은 일반 Fort에서만 시작 가능합니다");
        if (direct && !_directMeta.Active) throw new InvalidOperationException("직접 메타 접속의 유효 주소 없음");
        if (!direct) _directMeta.Clear();
        CloseNativeLanLobby();
        _multiplayerOptions?.Close();
        RequestNativeLocalServerSelection(fromOptions: true, keepDirect: true);
    }

    /// <summary>
    /// State19가 다음 State를 요청할 때 직접 접속이면 검색(34) 대신 같은 36 블록에 주소·포트를 채워 36을 요청하고, 이 메타 전송에 원격 주소를 허용한다.
    /// 직접 접속이 아니면 원래 요청을 그대로 넘긴다.
    /// </summary>
    /// <param name="next">State19 본체가 요청한 다음 State다.</param>
    /// <remarks>cpppj UberEditor.inc의 hooks.request 분기와 같다. 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    private void RequestNativeMetaStateFrom19(uint next)
    {
        if (next == 34 && _directMeta.Active)
        {
            _directMeta.WriteFound(_localState.State.Immediate.Span, _startup!.Configuration.GetInt("rootServerBasePort"));
            EnsureNativeMetaTransport().Tcp.AllowRemotePeers();
            EnsureNativeStateDispatcher().Request(36);
            return;
        }
        EnsureNativeStateDispatcher().Request(next);
    }

    /// <summary>
    /// 매 메뉴 프레임에 직접 접속의 로그인 기한을 확인한다. 26/27 대기 중 15초가 지나면 연결11을 끊고 다음 State를 20(실패)으로 쓴다.
    /// </summary>
    /// <remarks>cpppj MetaConnectionRuntime::Pump의 기한 검사와 같다. 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    private void PollNativeDirectMetaDeadline()
    {
        uint phase = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Phase.Span);
        if (!_directMeta.TakeExpired(phase, _surfaceGlobals.WallSeconds())) return;
        ErrorLog.Note("직접 메타 접속 로그인 시간 초과: " + _directMeta.Endpoint);
        _connections.Registry.DisconnectNative(11, _surfaceGlobals.Storage.AssertDisplay);
        BinaryPrimitives.WriteUInt32LittleEndian(_localState.State.Next.Span, 20);
    }

    /// <summary>메인 메뉴 공개 뒤 직접 접속 실패 안내를 한 번만 띄운다.</summary>
    /// <remarks>cpppj UberGump의 directMetaFailed 소비와 같다. 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    private void ShowNativeDirectMetaFailure()
    {
        if (_directMeta.TakeFailure()) ShowNativeDirectMetaNotice("Multiplayer server connection failed. Check the address and port.");
        // Linux에서 방을 열지 못한 이유다. 이미 현재 언어 문장이다. 2026-12-28 R10-11
        if (_nodeServerNotice is { } notice) { _nodeServerNotice = null; ShowNativeDirectMetaNotice(notice); }
    }

    /// <summary>번역한 한 줄 안내와 OK 단추를 가진 알림 창을 연다.</summary>
    /// <param name="message">xlat 원문 영어 문장이다.</param>
    private void ShowNativeDirectMetaNotice(string message)
    {
        var menu = _menuInput ?? throw new InvalidOperationException("직접 메타 접속 안내의 실제 메뉴 입력 없음");
        menu.ShowNotice($"<p>{LanHtmlText(TranslateOuter(message))}\n$Button={TranslateOuter("OK")},Tell,Blank\n");
    }
}
