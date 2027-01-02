using System.Buffers.Binary;
using System.IO.Compression;

// 게임 화면을 PNG 파일로 저장하는 부분이다. 2027-01-02 TP-1에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>RGBA 그림을 PNG로 쓴다. 바깥 라이브러리를 쓰지 않는다.</summary>
public static class PngFile
{
    /// <summary>그림을 파일로 저장한다. 폴더가 없으면 만든다.</summary>
    /// <param name="path">저장할 경로다.</param>
    /// <param name="rgba">위에서 아래로 놓인 RGBA 픽셀이다.</param>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    public static void Write(string path, byte[] rgba, int width, int height)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(path)) is { } folder) Directory.CreateDirectory(folder);
        using FileStream file = File.Create(path);
        file.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, width);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height);
        (head[8], head[9]) = (8, 6);
        Chunk(file, "IHDR", head);
        using var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.Fastest, true))
        {
            // 줄마다 거르기 방식 0을 앞에 붙인다
            for (int y = 0; y < height; y++)
            {
                zip.WriteByte(0);
                zip.Write(rgba, y * width * 4, width * 4);
            }
        }
        Chunk(file, "IDAT", packed.ToArray());
        Chunk(file, "IEND", []);
    }

    /// <summary>길이, 이름, 내용, 검사값으로 된 조각 하나를 쓴다.</summary>
    private static void Chunk(Stream file, string name, byte[] data)
    {
        var body = new byte[4 + data.Length];
        System.Text.Encoding.ASCII.GetBytes(name, body);
        data.CopyTo(body, 4);
        var number = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(body);
        uint sum = uint.MaxValue;
        // 바이트마다 CRC-32를 이어 계산한다
        foreach (byte value in body)
        {
            sum ^= value;
            // 한 바이트는 여덟 비트다
            for (int bit = 0; bit < 8; bit++) sum = (sum & 1) != 0 ? sum >> 1 ^ 0xEDB88320u : sum >> 1;
        }
        BinaryPrimitives.WriteUInt32BigEndian(number, ~sum);
        file.Write(number);
    }
}
