using System.Text;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 HtmlZsend 형식이 있다.
namespace Netstorm.Client;

/// <summary>서버 메뉴의 <c>$Zsend</c>와 RequestMenu가 보내는 0x87 패킷을 만든다.</summary>
/// <remarks>
/// cpppj/src/client/HtmlZsend.cpp를 옮겼다. 받는 쪽은 채널 11(메타 서버)이며 연결이 없으면 원문처럼 아무것도 보내지 않는다.
/// 2026-12-25 DN 2.461에서 추가했다. 그 전에는 서버의 길드 메뉴를 누르면 게임이 끝났다.
/// </remarks>
public static class HtmlZsend
{
    /// <summary>패킷 전체 길이(원문 0040a150의 274바이트)다.</summary>
    public const int PacketSize = 0x112;

    /// <summary>받는 채널(메타 서버)이다.</summary>
    public const int Target = 11;

    /// <summary>문자열 칸 하나의 크기다.</summary>
    private const int FieldSize = 80;

    /// <summary>헤더(버전 1, 종류 0x87, 길이 274)를 쓴 빈 패킷을 만든다.</summary>
    private static byte[] Create()
    {
        var packet = new byte[PacketSize];
        packet[0] = 1; packet[1] = 0x87; packet[2] = 0x12; packet[3] = 1;
        return packet;
    }

    /// <summary>첫 NUL까지의 글자를 80바이트 칸에 쓴다.</summary>
    /// <exception cref="ArgumentOutOfRangeException">NUL까지 80바이트를 넘는다.</exception>
    private static void Write(byte[] packet, int offset, string value)
    {
        byte[] text = Encoding.Latin1.GetBytes(Head(value));
        if (text.Length >= FieldSize) throw new ArgumentOutOfRangeException(nameof(value), "HTML Zsend의 원문 80바이트 칸 범위");
        text.CopyTo(packet, offset);
    }

    /// <summary>첫 NUL 앞부분이다.</summary>
    private static string Head(string value) { ArgumentNullException.ThrowIfNull(value); int end = value.IndexOf('\0'); return end < 0 ? value : value[..end]; }

    /// <summary>세 문자열을 보내는 패킷이다. 사용법: 첫째는 서버 명령(예: GUILDJOIN), 나머지는 그 인자다.</summary>
    /// <param name="first">서버 명령이다.</param><param name="second">첫 인자다.</param><param name="third">둘째 인자다.</param>
    /// <returns>표시 바이트를 Latin-1로 담은 글자를 그대로 넣은 274바이트다.</returns>
    public static byte[] Packet(string first, string second, string third)
    {
        byte[] packet = Create();
        Write(packet, 0x22, first); Write(packet, 0x72, second); Write(packet, 0xc2, third);
        return packet;
    }

    /// <summary>서버 메뉴 한 쪽을 달라는 패킷이다. +0x22에 GET을 쓴 뒤 +4에 섹션 이름을 쓴다.</summary>
    /// <param name="section">서버 메뉴의 섹션 이름이다. 길면 원문처럼 GET 칸을 덮는다.</param>
    /// <returns>274바이트 패킷이다.</returns>
    public static byte[] RequestMenuPacket(string section)
    {
        byte[] packet = Create(), text = Encoding.Latin1.GetBytes(Head(section));
        if (4 + text.Length >= PacketSize) throw new ArgumentOutOfRangeException(nameof(section), "RequestMenu의 패킷 밖 문자열 복사");
        "GET\0"u8.CopyTo(packet.AsSpan(0x22));
        text.CopyTo(packet, 4); packet[4 + text.Length] = 0;
        return packet;
    }

    /// <summary><c>$Input</c> 입력창의 글자를 다음 Tell 섹션으로 만든다. 사용법: 돌려준 값을 Tell에 넘긴다.</summary>
    /// <param name="section">입력창이 지닌 다음 섹션 이름이다.</param><param name="entry">편집란의 글자다.</param>
    /// <returns><c>섹션(글자)</c>다. 글자는 첫 줄만 쓴다.</returns>
    /// <remarks>cpppj/src/client/HtmlInputDialog.cpp의 ConfirmHtmlInput이다. 숫자 모드도 값을 고치지 않는다. 2026-12-25 DN 2.461에서 추가했다.</remarks>
    public static string InputSection(string section, string entry)
    {
        string text = Head(entry); int line = text.IndexOf('\n');
        return $"{Head(section)}({(line < 0 ? text : text[..line])})";
    }
}
