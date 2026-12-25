using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Host.Modding;
using Netstorm.Core.Original;
using Netstorm.Net;

// Multiplayer Options의 Connect 뒤에 열리는 11.01 LAN 선택·대기실 창과 전투 설치 연결이다.
// 근거: cpppj src/client/UberLan.inc다. 종료된 공식 매칭 화면 대신 같은 일반 Fort 위에서 Host/Join을 고른다.
// 2026-12-23 DN 2.397에서 추가했다.
namespace Netstorm.Client.Host;

public sealed partial class ClientHostGame
{
    /// <summary>열어 둔 LAN 대기실이다. 없으면 null이다.</summary>
    private LanBattleLobby? _lanLobby;

    /// <summary>주소 입력이 LAN 선택 창에서 열렸으면 참이다. 입력이 끝나면 그 선택 창으로 돌아간다.</summary>
    private bool _lanChoosing;

    /// <summary>열어 둔 LAN 창의 본문이다. 같으면 창을 다시 만들지 않는다.</summary>
    private string _lanBody = "";

    /// <summary>자기 LAN 창의 생성 serial이다.</summary>
    private readonly UIntBox _lanSerial = new();

    /// <summary>합의가 끝나 다음 프레임에 설치할 전투 요청이다.</summary>
    private LanLobbyBattle? _lanBattle;

    /// <summary>마지막으로 시작한 LAN 전투의 참가자별 게임 포트다. 재접속할 상대의 포트를 고른다.</summary>
    private LanBattleRoutes? _lanRoutes;

    /// <summary>원문 재접속이 다음 상태 7을 써 설치를 기다리면 참이다.</summary>
    private bool _lanReconnect;

    /// <summary>설정의 LAN 주최자 주소다. 비어 있으면 같은 PC 주소다.</summary>
    private string NativeLanServerAddress()
        => _startup!.Configuration.Configuration.Get("lanServerAddress") is { Length: > 0 } address ? address : "127.0.0.1";

    /// <summary>사용자·원격 문자열의 태그 문법을 본문 글자로만 보이게 바꾼다.</summary>
    private static string LanHtmlText(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>원문 Connect 명령의 1~6 인자를 LAN 선택·대기실 동작에 연결한다.</summary>
    /// <param name="choice">1 선택 창, 2 Host, 3 Join, 4 주소 입력, 5 Start, 6 취소, 7 멀티플레이어 서버 주소 입력, 8 직접 접속 시작, 9 기존 서버 검색이다(7~9는 2026-12-24 DN 2.439 DN-MPIP-1).</param>
    /// <remarks>cpppj UberGump::MultiplayerOptionsEvent의 인자 분기다. 일반 Fort 월드가 없으면 기록만 남긴다.</remarks>
    private void DispatchNativeLanCommand(int choice)
    {
        if (_missionSession is null || _lanBattle is not null)
        {
            ErrorLog.Note("LAN 명령 무시: 일반 Fort 월드 없음 choice=" + choice);
            return;
        }

        switch (choice)
        {
            case 1: OpenNativeLanChoice(); break;
            case 2: StartNativeLanLobby(host: true, startOnly: false); break;
            case 3: StartNativeLanLobby(host: false, startOnly: false); break;
            case 4: ShowNativeLanAddressInput(); break;
            case 5: StartNativeLanLobby(host: true, startOnly: true); break;
            case 6:
                CloseNativeLanLobby();
                OpenNativeMultiplayerOptions();
                break;
            case 7: OpenNativeMetaServerInput(); break;
            case 8: RequestNativeMetaServer(direct: true); break;
            case 9: RequestNativeMetaServer(direct: false); break;
            default: ErrorLog.Note("LAN Connect 선택 인자 범위: " + choice); break;
        }
    }

    /// <summary>Host·Join·서버 주소를 고르는 창을 연다.</summary>
    private void OpenNativeLanChoice()
    {
        CloseNativeLanLobby();
        _lanChoosing = true;
        ShowNativeLanWindow($"<h2>{LanHtmlText(TranslateOuter("Local TCP/IP Battle"))}</h2><p>{LanHtmlText(TranslateOuter("Server"))}: {LanHtmlText(NativeLanServerAddress())}\n"
            // 여섯 선택을 세로 $Menu 목록으로 둔다. 가로 단추는 좁은 화면에서 Cancel이 밖으로 나갔다(cpppj CP1561, 2026-12-24 DN 2.439 DN-MPIP-1).
            + $"$Menu={TranslateOuter("Host Local Battle")},Connect,2\n$Menu={TranslateOuter("Join Local Battle")},Connect,3\n"
            + $"$Menu={TranslateOuter("Server Address")},Connect,4\n$Menu={TranslateOuter("Connect to Multiplayer Server")},Connect,7\n"
            + $"$Menu={TranslateOuter("Find Multiplayer Server")},Connect,9\n$Menu={TranslateOuter("Cancel")},Connect,6\n");
    }

    /// <summary>주최 또는 참가 대기실을 열고, 열린 주최 대기실에는 시작을 요청한다.</summary>
    private void StartNativeLanLobby(bool host, bool startOnly)
    {
        if (_lanLobby is { } opened)
        {
            if (!host || !opened.IsHost || opened.Starting || opened.Failed)
            {
                ErrorLog.Note("LAN 대기실 명령 무시: 이미 다른 상태의 대기실");
                return;
            }

            opened.Start();
            ShowNativeLanLobby();
            return;
        }

        if (startOnly)
        {
            ErrorLog.Note("LAN Start 무시: 열린 주최 대기실 없음");
            return;
        }

        CloseNativeLanLobby();
        var startup = _startup!;
        HostSession session = _missionSession!;
        int lobbyPort = 6800;
        startup.Configuration.ReadInt("lanLobbyPort", ref lobbyPort);
        uint gamePort = _gameplay.GameServerPort.Value;
        LanBattleLobby? lobby = null;
        try
        {
            // 대기실을 연 때의 모드를 고정한다. 뒤에 관리 화면에서 바꿔도 이 전투는 그대로다(2026-12-25 DN 2.457 MOD-5b2).
            _lanFrozen = FreezeLanMods();
            lobby = new LanBattleLobby(() => _surfaceGlobals.WallSeconds(), () => _gameplay.PlayerRecords.Records, _lanFrozen?.Config);
            uint subscriber = session.WorldGlobals.MySubscriber;
            byte[] handle = session.HandleBuffer;
            int end = Array.IndexOf(handle, (byte)0);
            ReadOnlySpan<byte> name = handle.AsSpan(0, end < 0 ? handle.Length : end);
            if (host) lobby.Host(subscriber, name, unchecked((uint)lobbyPort), gamePort, unchecked((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds()) ^ subscriber);
            else lobby.Join(subscriber, name, NativeLanServerAddress(), unchecked((uint)lobbyPort), gamePort);
            _lanLobby = lobby;
            ShowNativeLanLobby();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or SocketException or IOException or UnauthorizedAccessException)
        {
            // 실제 주소·포트·장치 실패를 창에 보여 주며 연결된 것처럼 꾸미지 않는다.
            lobby?.Dispose();
            ErrorLog.Note("LAN 대기실 열기 실패: " + error.Message);
            ShowNativeLanWindow($"<h2>LAN</h2><p>{LanHtmlText(error.Message)}\n$Button={TranslateOuter("Back")},Connect,1\n");
        }
    }

    /// <summary>현재 명단·상태의 대기실 창을 보여 준다. 내용이 같고 창이 살아 있으면 그대로 둔다.</summary>
    private void ShowNativeLanLobby()
    {
        if (_lanLobby is not { } lobby) return;
        var body = new StringBuilder($"<h2>{LanHtmlText(TranslateOuter("Local TCP/IP Battle"))}</h2>");
        // 원격 문자열은 HTML로 실행하지 않는다.
        foreach (LanLobbyParticipant participant in lobby.Participants)
            body.Append($"<p>{participant.Slot + 1}. {LanHtmlText(ExtendedText.DecodeDisplayText(participant.Name))} {LanHtmlText(participant.Address)}");
        if (lobby.Error.Length != 0) body.Append($"<p>{LanHtmlText(ModLanErrorText.Describe(lobby.Error, TranslateOuter))}");
        if (!lobby.Failed)
        {
            if (lobby.Starting) body.Append($"<p>{LanHtmlText(TranslateOuter("Waiting for all players..."))}");
            else if (lobby.IsHost) body.Append($"\n$Button={TranslateOuter("Start Battle")},Connect,5\n");
            else body.Append($"<p>{LanHtmlText(TranslateOuter("Waiting for host..."))}");
        }

        body.Append($"\n$Button={TranslateOuter("Cancel")},Connect,6\n");
        ShowNativeLanWindow(body.ToString());
    }

    /// <summary>자기 LAN 창만 갱신한다.</summary>
    private void ShowNativeLanWindow(string body)
    {
        var menus = _htmlMenus ?? throw new InvalidOperationException("LAN 창의 실제 HTML 메뉴 없음");
        if (body == _lanBody && menus.ReferenceLiveSerial(_lanSerial.Value) != 0) return;
        menus.CloseHtmlSerial(_lanSerial, () => _menuDirty = true);
        _lanSerial.Value = (_menuInput ?? throw new InvalidOperationException("LAN 창의 실제 메뉴 입력 없음")).ShowLanLobbyWindow(body);
        _lanBody = body;
    }

    /// <summary>자기 대기실 소켓과 창만 닫는다. 게임 연결은 건드리지 않는다.</summary>
    private void CloseNativeLanLobby()
    {
        _lanLobby?.Dispose();
        _lanLobby = null;
        if (_lanSerial.Value != 0) _htmlMenus?.CloseHtmlSerial(_lanSerial, () => _menuDirty = true);
        _lanBody = "";
        _lanChoosing = false;
    }

    /// <summary>서버 주소를 입력받아 설정에 저장한다.</summary>
    private void ShowNativeLanAddressInput()
    {
        var dialog = _saveFortDialog ?? throw new InvalidOperationException("주소 입력의 실제 대화상자 없음");
        bool resume = _lanChoosing;
        _ = dialog.ShowScenarioInput(TranslateOuter("Local TCP/IP Server Address?"),
            _startup!.Configuration.Configuration.Get("lanServerAddress") ?? "", 40, false, new SaveFortDialogContext
            {
                EditorAccept = address =>
                {
                    _startup!.Configuration.Configuration.Set("lanServerAddress", address.Trim());
                    _multiplayerOptions?.Refresh();
                    if (resume) OpenNativeLanChoice();
                    return true;
                },
                EditorCancel = () => { if (resume) OpenNativeLanChoice(); },
            });
    }

    /// <summary>대기실의 송수신을 진행하고, 합의가 끝나면 다음 프레임의 전투 설치를 예약한다.</summary>
    private void PollNativeLanLobby()
    {
        if (_lanLobby is not { } lobby) return;
        lobby.Poll();
        if (lobby.TakeBattle() is { } battle) RequestNativeLanBattle(battle);
        else ShowNativeLanLobby();
    }

    /// <summary>합의한 역할·주소·포트·Zone을 원문과 같은 다음 State7 블록에 쓴다.</summary>
    private void RequestNativeLanBattle(LanLobbyBattle battle)
    {
        Span<byte> next = _localState.State.Next.Span;
        if (BinaryPrimitives.ReadUInt32LittleEndian(next) != 0 || _pendingNativeBattleSource is not null)
            throw new InvalidOperationException("LAN 시작 앞의 실제 다음 State 잔존");
        CloseNativeLanLobby();
        _multiplayerOptions?.Close();
        uint token = 0;
        if (battle.Host)
        {
            token = _localState.ZonePackets.Adopt(battle.Zone);
            // 주최자는 "zlocal,*"로 자기 자신에게 접속한다.
            "zlocal,*\0"u8.CopyTo(next[0x54..]);
            _localState.ZonePending.Value++;
        }
        else
        {
            battle.ServerAddress.CopyTo(next[0x54..]);
            _localState.ZonePending.Value = 0;
        }

        BinaryPrimitives.WriteUInt32LittleEndian(next, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(next[0x7c..], battle.GamePort);
        BinaryPrimitives.WriteUInt32LittleEndian(next[0x80..], token);
        BinaryPrimitives.WriteUInt32LittleEndian(next[0x84..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(next[0x88..], 0);
        _lanRoutes = battle.Routes;
        _lanModStart = _lanFrozen is { } mods ? (battle.BattleId, mods, null, []) : null;
        _lanBattle = battle;
    }

    /// <summary>원문 재접속이 작성한 다음 상태 7을 다음 프레임의 전투 설치에 넘긴다.</summary>
    /// <param name="remoteSubscriber">원문이 고른 새 주최자의 구독자 ID다.</param>
    /// <remarks>cpppj QueueReconnectBattleWorld와 같다. 대기실에서 알게 된 포트가 있으면 다음 상태의 포트만 바꾼다. 2026-12-23 DN 2.398.</remarks>
    private void QueueNativeReconnectBattle(uint remoteSubscriber)
    {
        CloseNativeLanLobby();
        _multiplayerOptions?.Close();
        Span<byte> port = _localState.State.Next.Span[0x7c..];
        if (_lanRoutes is { } routes)
            BinaryPrimitives.WriteUInt32LittleEndian(port, routes.Resolve(remoteSubscriber, BinaryPrimitives.ReadUInt32LittleEndian(port)));
        _lanReconnect = true;
        CarryLanModBattle();
        ErrorLog.Note("새 서버로 재접속을 예약했다.");
    }

    /// <summary>예약한 LAN 전투의 State7 설치를 실행한다.</summary>
    /// <returns>예약을 소비했으면 참이다.</returns>
    private bool RunPendingNativeLanBattleFrame()
    {
        bool reconnect = _lanReconnect;
        if (_lanBattle is null && !reconnect) return false;
        LocalMissionStateStorage state = _localState.State;
        _lanBattle = null;
        _lanReconnect = false;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span) != 7)
        {
            ErrorLog.Note("LAN 전투 예약 취소: 다음 State가 바뀜");
            return false;
        }

        state.Next.Span.CopyTo(state.Current.Span);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
        var request = new ClientNativeBattleStartingRequest { Reconnect = reconnect, TextAddress = false };
        // 복구가 되돌린 현재 이름을 그대로 넘긴다. 비우면 다시 들어온 쪽 이름이 ++Nameless++가 된다(2026-12-23 2.398).
        if (reconnect) request.CaptureCurrentHandle(_subscriberGlobals.Handle);
        InstallOwnedNativeBattleWorldCore(null, request);
        return true;
    }
}
