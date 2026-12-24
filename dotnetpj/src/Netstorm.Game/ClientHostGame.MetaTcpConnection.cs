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
            ServerWindowExists = WindowsLocalServerProcess.RootServerWindowExists,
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
            Connect = (id, address, port) => { _ = tcp.ConnectPeerText(System.Text.Encoding.Latin1.GetString(address.Span), _options.TestPeerPort is int testPeerPort ? unchecked((uint)testPeerPort) : port, unchecked((int)id)); },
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
