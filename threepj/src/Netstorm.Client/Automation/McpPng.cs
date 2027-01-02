using System.Buffers.Binary;
using System.IO.Compression;

// 4차 MCP 화면 캡처·녹화용 인덱스 PNG 인코더다(cpppj platform/Png.cpp의 EncodePngIndexed와 같은 8비트 팔레트 PNG).
// (2026-12-24 DN 2.424 DN-MCP-01에서 추가)
namespace Netstorm.Client.Automation;

/// <summary>8비트 인덱스 화면을 PLTE가 있는 PNG(색 형식 3)로 만든다.</summary>
/// <remarks>사용법은 <see cref="EncodeIndexed"/>에 폭·높이·행 간격·픽셀·256색 RGB를 넘긴다. 2026-12-24 DN 2.424에서 추가했다.</remarks>
public static class McpPng
{
    /// <summary>PNG CRC32 표다.</summary>
    private static readonly uint[] CrcTable = BuildCrc();

    /// <summary>표준 CRC32(0xEDB88320) 표를 만든다.</summary>
    private static uint[] BuildCrc()
    {
        var table = new uint[256];
        // 바이트 값마다 8비트를 차례로 나눈다.
        // CRC32 조회표의 256개 값을 바이트마다 8비트씩 계산해 채운다.
        for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; }
        return table;
    }
    /// <summary>청크 형식과 자료의 CRC32다.</summary>
    private static uint Crc(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint c = 0xFFFFFFFFu;
        // 형식 4바이트를 먼저 넣는다.
        foreach (byte b in type) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        // 자료 바이트를 이어서 넣는다.
        foreach (byte b in data) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
    /// <summary>길이·형식·자료·CRC 순서의 청크를 쓴다.</summary>
    private static void Chunk(Stream output, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> head = stackalloc byte[8]; BinaryPrimitives.WriteUInt32BigEndian(head, (uint)data.Length); byte[] name = System.Text.Encoding.ASCII.GetBytes(type); name.CopyTo(head[4..]);
        output.Write(head); output.Write(data); Span<byte> crc = stackalloc byte[4]; BinaryPrimitives.WriteUInt32BigEndian(crc, Crc(name, data)); output.Write(crc);
    }
    /// <summary>인덱스 픽셀과 팔레트로 PNG 바이트를 만든다.</summary>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="pitch">한 행의 바이트 간격이다.</param>
    /// <param name="pixels">행 간격을 포함한 인덱스 버퍼다.</param>
    /// <param name="palette">256색 RGB(768바이트)다.</param>
    public static byte[] EncodeIndexed(int width, int height, int pitch, ReadOnlySpan<byte> pixels, ReadOnlySpan<byte> palette)
    {
        if (width <= 0 || height <= 0 || pitch < width || pixels.Length < (long)pitch * (height - 1) + width || palette.Length != 768) throw new ArgumentException("PNG 화면 크기/팔레트 오류");
        using var output = new MemoryStream();
        output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Span<byte> header = stackalloc byte[13]; BinaryPrimitives.WriteUInt32BigEndian(header, (uint)width); BinaryPrimitives.WriteUInt32BigEndian(header[4..], (uint)height); header[8] = 8; header[9] = 3; header[10] = header[11] = header[12] = 0;
        Chunk(output, "IHDR", header); Chunk(output, "PLTE", palette);
        using var raw = new MemoryStream();
        using (var zlib = new ZLibStream(raw, CompressionLevel.Fastest, leaveOpen: true))
        {
            // 행마다 필터 0(없음) 바이트 뒤에 픽셀을 쓴다.
            for (int y = 0; y < height; y++) { zlib.WriteByte(0); zlib.Write(pixels.Slice(y * pitch, width)); }
        }
        Chunk(output, "IDAT", raw.ToArray()); Chunk(output, "IEND", []);
        return output.ToArray();
    }
}
