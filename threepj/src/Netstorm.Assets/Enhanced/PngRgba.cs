using System.Buffers.Binary;
using System.IO.Compression;

// 게임 파일을 읽고 해석하는 네임스페이스다. 이 파일에는 PngRgba 형식이 있다.
namespace Netstorm.Assets.Enhanced;

/// <summary>
/// 향상 GIF 를 담는 8비트 RGBA PNG 읽기·쓰기다. 외부 라이브러리 없이 행마다 가장 작은 필터를 골라 쓰고(불투명이면 RGB),
/// 읽기는 8비트 RGBA·RGB(외부 AI 도구 출력)·비인터레이스·필터 0~4를 받아 RGBA 로 돌려준다.
/// 사용법: <c>byte[] png = PngRgba.Write(폭, 높이, rgba);</c> / <c>var (폭, 높이, rgba) = PngRgba.Read(png);</c> (2.385)
/// </summary>
public static class PngRgba
{
    /// <summary>PNG 서명 8바이트다.</summary>
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>RGBA 픽셀 하나의 바이트 수다.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>RGBA 버퍼를 PNG 파일 내용으로 만든다. 같은 입력은 같은 바이트가 된다.</summary>
    public static byte[] Write(int width, int height, byte[] rgba)
    {
        if (width <= 0 || height <= 0 || rgba.Length != checked(width * height * BytesPerPixel)) throw new ArgumentException("RGBA 크기가 맞지 않습니다.", nameof(rgba));
        bool opaque = true;
        // 모두 불투명하면 알파를 뺀 RGB로 쓴다.
        for (int i = 3; i < rgba.Length && opaque; i += BytesPerPixel) opaque = rgba[i] == 255;
        int channels = opaque ? 3 : BytesPerPixel, stride = width * channels;
        byte[] pixels = rgba;
        if (opaque)
        {
            pixels = new byte[height * stride];
            // 칸마다 세 채널만 옮긴다.
            for (int i = 0; i < width * height; i++) Array.Copy(rgba, i * BytesPerPixel, pixels, i * 3, 3);
        }
        var raw = new byte[height * (stride + 1)];
        // 행마다 다섯 필터 가운데 남는 차이가 가장 작은 것을 쓴다.
        for (int y = 0; y < height; y++) Filter(pixels, raw, y, stride, channels);
        var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(raw);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = opaque ? (byte)2 : (byte)6;
        var output = new MemoryStream();
        output.Write(Signature);
        WriteChunk(output, "IHDR"u8, header);
        WriteChunk(output, "IDAT"u8, compressed.ToArray());
        WriteChunk(output, "IEND"u8, []);
        return output.ToArray();
    }

    /// <summary>한 행에 다섯 필터를 모두 적용해 보고 부호 있는 차이의 절댓값 합이 가장 작은 결과를 쓴다(PNG 규격의 권장 방법).</summary>
    private static void Filter(byte[] pixels, byte[] raw, int y, int stride, int bpp)
    {
        var line = new byte[stride]; long best = long.MaxValue; int start = y * (stride + 1);
        // 필터 번호가 작은 쪽이 같은 값에서 우선한다.
        for (int filter = 0; filter <= 4; filter++)
        {
            long sum = 0;
            // 왼쪽·위·왼쪽 위로 예측한 값과의 차이를 구한다.
            for (int i = 0; i < stride; i++)
            {
                line[i] = (byte)(pixels[y * stride + i] - Predict(filter, pixels, y, stride, bpp, i));
                sum += Math.Abs((int)(sbyte)line[i]);
            }
            if (sum >= best) continue;
            best = sum; raw[start] = (byte)filter; line.CopyTo(raw, start + 1);
        }
    }

    /// <summary>필터 번호에 맞는 예측값을 구한다. 그림 밖은 0이다.</summary>
    private static int Predict(int filter, byte[] pixels, int y, int stride, int bpp, int i)
    {
        int left = i >= bpp ? pixels[y * stride + i - bpp] : 0;
        int up = y > 0 ? pixels[(y - 1) * stride + i] : 0;
        int upLeft = y > 0 && i >= bpp ? pixels[(y - 1) * stride + i - bpp] : 0;
        return filter switch
        {
            1 => left,
            2 => up,
            3 => (left + up) / 2,
            4 => Paeth(left, up, upLeft),
            _ => 0,
        };
    }

    /// <summary>길이·종류·내용·CRC 순서의 청크 하나를 쓴다.</summary>
    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, byte[] data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        output.Write(number);
        output.Write(type);
        output.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc32(type, data));
        output.Write(number);
    }

    /// <summary>PNG 청크 검사합(CRC-32)을 계산한다.</summary>
    private static uint Crc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        // 종류와 내용을 차례로 누적한다.
        foreach (byte b in type) crc = Accumulate(crc, b);
        // 청크 자료의 바이트를 차례로 CRC에 누적한다.
        foreach (byte b in data) crc = Accumulate(crc, b);
        return ~crc;
    }

    /// <summary>CRC 에 바이트 하나를 더한다.</summary>
    private static uint Accumulate(uint crc, byte value)
    {
        crc ^= value;
        // 비트 8개를 차례로 처리한다.
        for (int bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        return crc;
    }

    /// <summary>8비트 RGBA/RGB 비인터레이스 PNG 를 RGBA 로 읽는다. 다른 형식이나 손상은 <see cref="InvalidDataException"/> 이다.</summary>
    public static (int Width, int Height, byte[] Rgba) Read(byte[] png)
    {
        if (png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(Signature)) throw new InvalidDataException("PNG 서명이 아닙니다.");
        int width = 0, height = 0, channels = BytesPerPixel;
        var compressed = new MemoryStream();
        // 청크를 차례로 읽는다.
        for (int pos = 8; pos + 12 <= png.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(pos));
            if (length < 0 || (long)pos + 12 + length > png.Length) throw new InvalidDataException("PNG 청크가 잘렸습니다.");
            ReadOnlySpan<byte> type = png.AsSpan(pos + 4, 4), data = png.AsSpan(pos + 8, length);
            if (BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos + 8 + length)) != Crc32(type, data)) throw new InvalidDataException("PNG CRC 가 다릅니다.");
            if (type.SequenceEqual("IHDR"u8))
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                if (data[8] != 8 || data[9] is not (2 or 6) || data[12] != 0) throw new InvalidDataException("8비트 RGB·RGBA 비인터레이스 PNG 만 읽습니다.");
                channels = data[9] == 6 ? BytesPerPixel : 3;
            }
            else if (type.SequenceEqual("IDAT"u8)) compressed.Write(data);
            else if (type.SequenceEqual("IEND"u8)) break;
            pos += 12 + length;
        }
        if (width <= 0 || height <= 0) throw new InvalidDataException("PNG 크기가 없습니다.");
        int stride = width * channels;
        var raw = new byte[height * (stride + 1)];
        compressed.Position = 0;
        using (var zlib = new ZLibStream(compressed, CompressionMode.Decompress)) zlib.ReadExactly(raw);
        var pixels = new byte[height * stride];
        // 행마다 필터를 되돌린다.
        for (int y = 0; y < height; y++) Unfilter(raw, pixels, y, stride, channels);
        if (channels == BytesPerPixel) return (width, height, pixels);
        var rgba = new byte[width * height * BytesPerPixel];
        // RGB 에 불투명 알파를 붙인다.
        for (int i = 0; i < width * height; i++)
        {
            Array.Copy(pixels, i * 3, rgba, i * 4, 3);
            rgba[i * 4 + 3] = 255;
        }
        return (width, height, rgba);
    }

    /// <summary>한 행의 PNG 필터(0~4)를 되돌린다.</summary>
    private static void Unfilter(byte[] raw, byte[] pixels, int y, int stride, int bpp)
    {
        int filter = raw[y * (stride + 1)];
        if (filter > 4) throw new InvalidDataException("PNG 필터가 범위 밖입니다.");
        // 왼쪽·위·왼쪽 위 값으로 예측한 값에 차이를 더한다.
        for (int i = 0; i < stride; i++) pixels[y * stride + i] = (byte)(raw[y * (stride + 1) + 1 + i] + Predict(filter, pixels, y, stride, bpp, i));
    }

    /// <summary>PNG Paeth 예측자다.</summary>
    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
