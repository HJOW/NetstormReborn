using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>메타 서버가 보내는 메뉴(길드·관리자·공지)의 입력창과 송신을 잇는다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>서버 메뉴 한 쪽을 요청하는 명령이다.</summary>
    private const uint RequestMenuCommand = 0x0200011cu;

    /// <summary>참가자 이름표를 다시 만드는 명령이다.</summary>
    private const uint RefreshPlayersCommand = 0x0200011eu;

    /// <summary>HTML 창의 <c>$Input</c>과 <c>$Zsend</c>를 실제 입력창과 서버 송신에 잇는다.</summary>
    /// <remarks>사용법: HTML 공장을 만든 뒤 한 번 부른다. cpppj UberGump.cpp LoadingHtmlContext와 같다. 2026-12-25 DN 2.461에서 추가했다.</remarks>
    private void InitializeNativeServerMenu()
    {
        var hooks = (_htmlFactory ?? throw new InvalidOperationException("서버 메뉴의 실제 HTML 공장 없음")).MetadataHooks;
        hooks.Send = (first, second, third) => SendNativeServerMenu(() => HtmlZsend.Packet(first, second, third));
        hooks.Input = (mode, title, section) => (_saveFortDialog ?? throw new InvalidOperationException("서버 메뉴 입력의 실제 입력창 없음"))
            .ShowInput(unchecked((uint)mode), title, section, next => (_menuInput ?? throw new InvalidOperationException("서버 메뉴 입력의 실제 Tell 없음")).ShowTell(next));
    }

    /// <summary>만든 패킷을 메타 서버에 보낸다. 연결이 없으면 원문처럼 아무 일도 하지 않는다.</summary>
    /// <param name="create">패킷을 만드는 처리다. 글자가 칸을 넘으면 보내지 않고 기록만 남긴다.</param>
    /// <remarks>글자는 서버와 사용자가 정하므로 길이 오류로 게임을 끝내지 않는다. 2026-12-25 DN 2.461에서 추가했다.</remarks>
    private void SendNativeServerMenu(Func<byte[]> create)
    {
        byte[] packet;
        try { packet = create(); }
        catch (ArgumentOutOfRangeException error) { ErrorLog.Note("서버 메뉴 요청을 보내지 않음: " + error.Message); return; }
        _ = _connections.Registry.SendMutableNative(HtmlZsend.Target, packet, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay);
    }

    /// <summary>RequestMenu와 RefreshPlayers 명령을 처리한다.</summary>
    /// <param name="input">일반 입력 사건이다.</param><returns>두 명령 중 하나면 참이다. 뗌은 효과 없이 소비한다.</returns>
    private bool DispatchNativeServerMenuCommand(InputEvent input)
    {
        uint code = input.Code & 0x03ffffffu;
        if (code is not (RequestMenuCommand or RefreshPlayersCommand)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (code == RequestMenuCommand) SendNativeServerMenu(() => HtmlZsend.RequestMenuPacket(_scriptStrings.Resolve(unchecked((uint)input.Y))));
        else ClientPacketDispatch.RefreshMetaPlayers(_packetDispatch ?? throw new InvalidOperationException("참가자 이름표의 실제 분배기 없음"));
        return true;
    }
}
