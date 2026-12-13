using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Netstorm.Client; // 참가자 메뉴의 주소 구문을 외부 연결 없이 해석한다.

/// <summary>cpppj root/AddressCodec.cpp의 원본 80바이트 입력과 20바이트 주소 해석이다.</summary>
public static class ClientPlayerMenuAddress
{
    /// <summary>첫 NUL까지 원본 배열에서 문자를 찾는다. 배열 밖 검색은 거부한다.</summary>
    private static int Find(byte[] bytes, int start, byte value)
    {
        if ((uint)start >= bytes.Length) throw new ArgumentOutOfRangeException(nameof(start), "주소 검색의 실제 80바이트 범위");
        // 원본 strchr처럼 첫 NUL을 넘지 않는다.
        for (int index = start; index < bytes.Length; index++)
        {
            if (bytes[index] == value) return index;
            if (bytes[index] == 0) return -1;
        }
        throw new ArgumentException("주소 문자열 NUL 없음");
    }

    /// <summary>첫 NUL 앞의 실제 바이트를 문자열로 빌린다.</summary>
    private static string Text(byte[] bytes, int start)
    {
        int end = Array.IndexOf(bytes, (byte)0, start);
        return end >= 0 ? Encoding.Latin1.GetString(bytes, start, end - start) : throw new ArgumentException("주소 문자열 NUL 없음");
    }

    /// <summary>ASCII 십진수 앞의 공백·부호와 숫자를 CRT atoi 순서로 읽는다.</summary>
    private static int Atoi(string value)
    {
        int index = 0;
        // 원본 CRT의 앞쪽 ASCII 공백을 건너뛴다.
        while (index < value.Length && value[index] is ' ' or '\t' or '\n' or '\r' or '\v' or '\f') index++;
        bool negative = index < value.Length && value[index] == '-';
        if (index < value.Length && value[index] is '+' or '-') index++;
        uint result = 0;
        // 숫자가 끝나는 첫 위치에서 원본처럼 중단한다.
        while (index < value.Length && value[index] is >= '0' and <= '9') result = unchecked(result * 10 + (uint)(value[index++] - '0'));
        return negative ? unchecked(-(int)result) : unchecked((int)result);
    }

    /// <summary>원본 잘못된 nibble의 -1도 보존한다.</summary>
    private static int Hex(byte value) => value is >= (byte)'0' and <= (byte)'9' ? value - '0'
        : value is >= (byte)'A' and <= (byte)'F' ? value - 'A' + 10
        : value is >= (byte)'a' and <= (byte)'f' ? value - 'a' + 10 : -1;

    /// <summary>family에 맞는 위치에 하위 16비트 포트를 네트워크 바이트 순서로 쓴다.</summary>
    private static void Port(Span<byte> result, int port)
    {
        int offset = BinaryPrimitives.ReadUInt16LittleEndian(result) == 6 ? 12 : 2;
        BinaryPrimitives.WriteUInt16BigEndian(result.Slice(offset, 2), unchecked((ushort)port));
    }

    /// <summary>원본 프로토콜·플래그·숫자 주소를 실제 20바이트 배치로 해석한다.</summary>
    /// <param name="text">첫 NUL 앞 원본 표시 바이트다. 79바이트까지만 복사한다.</param>
    /// <param name="port">0이 아니면 문자열 내 포트보다 우선한다.</param>
    /// <param name="resolveLocalName">선택적 로컬 이름 해석이며 미설치 시 이름은 0이다. 이 메서드는 네트워크 조회를 직접 하지 않는다.</param>
    /// <returns>원본과 같은 20바이트 주소다.</returns>
    public static byte[] Parse(string text, int port = 0, Func<string, uint?>? resolveLocalName = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        int nul = text.IndexOf('\0'); string source = nul >= 0 ? text[..nul] : text;
        if (source.Any(character => character > byte.MaxValue)) throw new ArgumentException("주소의 실제 표시 바이트 범위 오류", nameof(text));
        byte[] input = new byte[80]; byte[] encoded = Encoding.Latin1.GetBytes(source);
        encoded.AsSpan(0, Math.Min(encoded.Length, 79)).CopyTo(input); byte[] result = new byte[20];
        int host = 0, comma = Find(input, 0, (byte)',');
        if (comma >= 0) { input[comma] = 0; host = comma + 1; }
        string extra = ""; comma = Find(input, host + 1, (byte)',');
        if (comma >= 0) { input[comma] = 0; extra = Text(input, comma + 1); }
        string protocol = Text(input, 0);
        uint mode = protocol switch { "tcp" => 0x10, "udp" => 0x20, "spx" => 0x400, "ipx" => 0x200, "zlocal" => 8, _ => 0 };
        if (extra.Contains('c')) mode |= 4; if (extra.Contains('s')) mode |= 0x82;
        if (extra.Contains('n')) mode |= 0x100; if (extra.Contains('b')) mode |= 1; if (extra.Contains('r')) mode |= 0x800;
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(16, 4), mode);
        int colon = Find(input, host, (byte)':'); int parsedPort = 0;
        if (colon >= 0) { input[colon] = 0; parsedPort = Atoi(Text(input, colon + 1)); }
        if (port == 0) port = parsedPort;
        ushort family = (mode & 0x30) != 0 ? (ushort)2 : (mode & 0x600) != 0 ? (ushort)6 : Text(input, 0) == "zlocal" ? (ushort)20 : (ushort)0;
        BinaryPrimitives.WriteUInt16LittleEndian(result, family);
        if (input[host] == '*')
        {
            if (family == 0) { BinaryPrimitives.WriteUInt16LittleEndian(result, 20); BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(16, 4), mode | 8); }
            Port(result, port); return result;
        }
        string address = Text(input, host);
        if (address.Count(character => character == '.') == 1)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(result, 6);
            int dot = Find(input, host, (byte)'.'); int node = dot + 1;
            if (node + 12 > input.Length) throw new ArgumentOutOfRangeException(nameof(text), "주소 IPX 노드의 실제 80바이트 범위");
            // 원본은 점 위치에서 strtol을 시작하므로 네트워크 DWORD는 0이다.
            for (int index = 0; index < 6; index++) result[6 + index] = unchecked((byte)(Hex(input[node + index * 2]) * 16 + Hex(input[node + index * 2 + 1])));
        }
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(result, 2);
            if (IPAddress.TryParse(address, out IPAddress? ip) && ip.AddressFamily == AddressFamily.InterNetwork && !ip.Equals(IPAddress.Broadcast))
                ip.GetAddressBytes().CopyTo(result, 4);
            else BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4, 4), resolveLocalName?.Invoke(address) ?? 0);
        }
        Port(result, port); return result;
    }
}
