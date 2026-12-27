using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;

// 메타 접속 상태를 같은 실제 TCP 소켓과 관찰기 표에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 TCP와 Game의 현재 접속 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 메타 접속 상태 20~27을 같은 Game의 실제 TCP 장치로 실행한다.</summary>
    public LocalMissionParentResult RunOwnedNativeMetaConnectionState(uint selected)
    {
        if (selected is < 20 or > 27 || BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != selected)
            throw new InvalidOperationException("메타 접속 부모의 실제 현재 상태 계약");
        return ClientMetaConnectionState.Run(selected, _localState.State, BindOwnedNativeMetaConnectionHooks());
    }

    /// <summary>같은 Game의 현재 등록표와 메타 TCP 소유자를 접속 상태 장치로 연결한다.</summary>
    public ClientMetaConnectionHooks BindOwnedNativeMetaConnectionHooks()
    {
        RawPacketDispatch dispatch = PacketDispatch;
        return BindNativeMetaTcpConnectionHooks(EnsureNativeMetaTransport().Tcp, dispatch,
            id => _connections.Registry.DisconnectNative(id, _surfaceGlobals.Storage.AssertDisplay));
    }

    /// <summary>로컬 검색 진행 문구를 번역하고 선택된 TCP/IP 자리만 채운다.</summary>
    private void ShowNativeMetaSearchProgress(string source, bool protocol)
    {
        string text = TranslateNativeChatText(source);
        if (protocol)
        {
            int at = text.IndexOf("%s", StringComparison.Ordinal);
            if (at >= 0) text = text[..at] + "TCP/IP" + text[(at + 2)..];
        }
        ShowNativeLoginWaiting(text);
    }

    /// <summary>현재 State34·35를 같은 Game의 UDP 검색·시간·난수와 표시 장치에 연결한다.</summary>
    public LocalMissionParentResult RunOwnedNativeMetaSearchState(uint selected)
    {
        if (selected is < 34 or > 35 || BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != selected)
            throw new InvalidOperationException("메타 검색의 실제 현재 상태 계약");
        var startup = _startup ?? throw new InvalidOperationException("메타 검색의 실제 설정 없음");
        LocalUdpTransport udp = BindOwnedNativeMetaUdp();
        var search = new ClientLocalServerSearchHooks
        {
            State = _localState.State, Token = _localState.LocalServerToken, SearchEnd = _localState.LocalServerSearchEnd,
            RetryEnd = _localState.LocalServerRetryEnd, Wall = _surfaceGlobals.WallSeconds,
            Open = () => { _ = udp.Open(unchecked((uint)_nsInfoGlobals.RootServerBroadcastPort.Value)); },
            Broadcast = packet => { _ = udp.Broadcast(packet, unchecked((uint)_nsInfoGlobals.RootServerBroadcastPort.Value)); },
            Progress = () => ShowNativeMetaSearchProgress("Searching for local %s server.", true),
            Palette = () => ChangeNativeFortPalette(System.Text.Encoding.UTF8.GetBytes(startup.Configuration.PathSpec("chalPal") + '\0')),
            // Windows 밖에서는 서버 창이 없으므로 포트로 본다. 2026-12-28 R10-11
            ServerWindowExists = OperatingSystem.IsWindows() ? WindowsLocalServerProcess.RootServerWindowExists
                : () => NodeLocalServerProcess.PortInUse(startup.Configuration.GetInt("rootServerBasePort")),
        };
        return ClientMetaSearchState.Run(selected, _localState.State, new() { Search = search, Random = _crtRandom });
    }

    /// <summary>현재 State36의 발견 주소를 같은 Game의 UDP·TCP와 상태 저장소에 연결한다.</summary>
    public LocalMissionParentResult RunOwnedNativeMetaFoundState()
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 36)
            throw new InvalidOperationException("메타 서버 발견의 실제 현재 상태 계약");
        var source = EnsureNativeMetaTransport(); var connection = BindOwnedNativeMetaConnectionHooks();
        return ClientMetaSearchState.Run(36, _localState.State, new()
        {
            Progress = ShowNativeMetaSearchProgress, CloseDiscovery = source.Udp.Close, Direct = () => _directMeta.Active,
            Disconnect = id => _connections.Registry.DisconnectNative(id, _surfaceGlobals.Storage.AssertDisplay), Connect = connection.Connect,
        });
    }

    /// <summary>현재 State37의 파일 후보를 같은 Game 설정과 실제 Windows 서버 장치에 연결한다.</summary>
    public LocalMissionParentResult RunOwnedNativeMetaLaunchState()
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 37)
            throw new InvalidOperationException("메타 서버 실행의 실제 현재 상태 계약");
        var startup = _startup ?? throw new InvalidOperationException("메타 서버 실행의 실제 설정 없음");
        var source = EnsureNativeMetaTransport();
        if (!OperatingSystem.IsWindows()) return RunNativeNodeServerLaunch();
        return ClientLocalServerLaunch.Run(_localState.State, new()
        {
            Progress = () => ShowNativeMetaSearchProgress("Becoming local %s server.", true),
            CloseDiscovery = () => { source.Udp.Close(); _connections.Registry.DisconnectNative(13, _surfaceGlobals.Storage.AssertDisplay); },
            // 설정이 비면 배포판이 실행 파일 옆에 두는 R.exe 를 쓴다. 원본 자료에는 이 설정이 없어 서버를 열 수 없었다. (2026-12-20 2.350)
            Executable = () => { string name = ""; startup.Configuration.ReadString("rootServerExe", ref name); return name.Length == 0 ? "R.exe" : name; },
            Format = (prefix, name) => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, prefix, name)),
            Exists = path => WindowsLocalServerProcess.IsRebuilt(path) ? 1u : 0u,
            Launch = (path, arguments, wait) => { _ = WindowsLocalServerProcess.Start(path, arguments, wait, startup.Files.BaseDirectory); },
        });
    }

    /// <summary>이 게임이 연 Node.js 서버다. Windows에서는 쓰지 않는다.</summary>
    private NodeLocalServerProcess? _nodeServer;
    /// <summary>방을 열지 못했을 때 메인 메뉴에 한 번 띄울 문장이다. 없으면 null이다.</summary>
    private string? _nodeServerNotice;

    /// <summary>R.exe가 없는 운영체제에서 State37을 실행한다. 열 수 없으면 이유를 예약하고 기존 접속 실패 State20으로 메뉴에 돌아간다.</summary>
    /// <remarks>후보 순서와 다음 상태는 원문 State37 그대로이고 실행 장치만 다르다. 2026-12-28 DN 2.492 R10-11에서 추가했다.</remarks>
    private LocalMissionParentResult RunNativeNodeServerLaunch()
    {
        var startup = _startup ?? throw new InvalidOperationException("메타 서버 실행의 실제 설정 없음"); var source = EnsureNativeMetaTransport();
        _nodeServer ??= new NodeLocalServerProcess(AppContext.BaseDirectory);
        NodeServerProblem problem = _nodeServer.Find(); bool started = false;
        LocalMissionParentResult result = ClientLocalServerLaunch.Run(_localState.State, new()
        {
            Progress = () => ShowNativeMetaSearchProgress("Becoming local %s server.", true),
            CloseDiscovery = () => { source.Udp.Close(); _connections.Registry.DisconnectNative(13, _surfaceGlobals.Storage.AssertDisplay); },
            Executable = () => NodeLocalServerProcess.ScriptPath(AppContext.BaseDirectory), Format = (_, script) => script,
            Exists = _ => problem == NodeServerProblem.None ? 1u : 0u,
            Launch = (_, _, _) => started = _nodeServer.Start(startup.Configuration.GetInt("rootServerBasePort"), unchecked((int)(uint)_nsInfoGlobals.RootServerBroadcastPort.Value)),
        });
        if (started) return result;
        if (problem == NodeServerProblem.None) problem = NodeServerProblem.MissingServer;
        ErrorLog.Note("로컬 서버를 열지 못함: " + problem + "\n" + _nodeServer.LastOutput());
        _nodeServerNotice = NodeLocalServerProcess.Message(problem, ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage")));
        EnsureNativeStateDispatcher().Request(20);
        return result;
    }

    /// <summary>현재 State38의 실제 로컬 주소와 같은 TCP·상태 장치를 연결한다.</summary>
    public LocalMissionParentResult RunOwnedNativeMetaLocalAddressState()
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 38)
            throw new InvalidOperationException("메타 로컬 주소의 실제 현재 상태 계약");
        var source = EnsureNativeMetaTransport(); var connection = BindOwnedNativeMetaConnectionHooks();
        return ClientMetaSearchState.Run(38, _localState.State, new()
        {
            LocalAddress = source.Udp.LocalAddress, Progress = ShowNativeMetaSearchProgress,
            Request = state => EnsureNativeStateDispatcher().Request(state), Connect = connection.Connect,
        });
    }

    /// <summary>현재 Game의 CS·Player·진단과 실제 메타 TCP를 게임 로그인 장치에 묶는다.</summary>
    public ClientMetaGameLoginHooks BindOwnedNativeMetaGameLoginHooks()
    {
        LocalTcpTransport tcp = EnsureNativeMetaTransport().Tcp;
        tcp.BindPacketReceiver(PacketDispatch);
        return new()
        {
            Challenge = _challenge, BattleOwner = () => _gameplay.Player.BattleOwner,
            CurrentSubscriber = () => CurrentSubscriber, Assertion = _surfaceGlobals.Storage.AssertDisplay,
            Send = (id, bytes) => id == 9 ? tcp.SendMutable(id, bytes)
                : _connections.Registry.SendMutableNative(id, bytes, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay),
        };
    }

    /// <summary>현재 State29~32의 연결 상태를 같은 Game의 실제 UI와 TCP에서 실행한다.</summary>
    /// <param name="selected">현재 선택된 연결 상태 번호다.</param>
    public LocalMissionParentResult RunOwnedNativeMetaConnectedState(uint selected)
    {
        if (selected is < 29 or > 32 || BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != selected)
            throw new InvalidOperationException("메타 연결 완료의 실제 현재 상태 계약");
        LocalTcpTransport tcp = EnsureNativeMetaTransport().Tcp; tcp.BindPacketReceiver(PacketDispatch);
        return ClientMetaConnectedState.Run(selected, BindNativeMetaConnectedGlobals(),
            BindNativeMetaConnectedHooks(id => ClientMetaRootLogin.Send(unchecked((int)id), BindNativeMetaRootLoginHooks(tcp.SendMutable)),
                port => tcp.Listen(port)));
    }

    /// <summary>현재 State33의 전투방 감시를 같은 Game의 실제 CS·Player와 TCP에서 실행한다.</summary>
    public LocalMissionParentResult RunOwnedNativeMetaPeerState()
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 33)
            throw new InvalidOperationException("메타 전투방의 실제 현재 상태 계약");
        return ClientMetaPeerState.Run(BindNativeMetaConnectedGlobals(), _challenge, _gameplay.Player, BindOwnedNativeMetaPeerHooks());
    }

    /// <summary>현재 메타 전투방의 실제 연결·로그인·표시 장치를 선택한다.</summary>
    public ClientMetaPeerHooks BindOwnedNativeMetaPeerHooks()
    {
        LocalTcpTransport tcp = EnsureNativeMetaTransport().Tcp;
        tcp.BindPacketReceiver(PacketDispatch);
        return new()
        {
            Open = id => tcp.IsOpen(unchecked((int)id)), Status = id => tcp.Status(unchecked((int)id)),
            ClosePending = _connections.Registry.ClosePending,
            CloseConnection = id => _connections.Registry.DisconnectNative(unchecked((int)id), _surfaceGlobals.Storage.AssertDisplay),
            // 주최자 확인 접속은 한 PC 두 참가자 시험(--test-peer-port)에서만 상대 포트를 바꾼다. 일반 실행은 원래 포트 그대로다(2.384).
            Connect = (id, address, port) => { _ = tcp.ConnectPeerText(ClientMetaPeerState.ReachableMaster(System.Text.Encoding.Latin1.GetString(address.Span), _connections.Registry.Address(11)), _options.TestPeerPort is int testPeerPort ? unchecked((uint)testPeerPort) : port, unchecked((int)id)); },
            NotifyMaster = () => ClientMetaGameLogin.NotifyMaster(BindOwnedNativeMetaGameLoginHooks()),
            SendLogin = () => ClientMetaGameLogin.SendRequest(BindOwnedNativeMetaGameLoginHooks()),
            Translate = TranslateNativeChatText, Progress = text => ShowNativeLoginWaiting(text),
        };
    }

    /// <summary>현재 실제 TCP에 같은 패킷 등록표의 관찰기와 실제 수명 수신기를 연결한다.</summary>
    /// <param name="disconnect">현재 연결과 초기 버퍼를 정리할 장치며 생략하면 단독 TCP를 닫는다.</param>
    public ClientMetaConnectionHooks BindNativeMetaTcpConnectionHooks(LocalTcpTransport tcp, RawPacketDispatch dispatch, Action<int>? disconnect = null)
    {
        ArgumentNullException.ThrowIfNull(tcp); ArgumentNullException.ThrowIfNull(dispatch);
        tcp.RegisterPacketObservers(dispatch);
        tcp.BindPacketReceiver(dispatch);
        return BindNativeMetaConnectionHooks(
            (address, port, challenge) => ClientMetaTcpConnect.Connect(tcp, address, port, challenge,
                () => (_startup ?? throw new InvalidOperationException("메타 TCP의 실제 설정 없음")).Configuration.GetInt("rootServerBasePort"),
                message => WriteNativeDiagnosticLog(9, message)),
            tcp.Status, tcp.IsOpen, disconnect ?? new Action<int>(tcp.Close), tcp.SendMutable);
    }
}
