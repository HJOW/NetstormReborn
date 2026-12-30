using System.Buffers.Binary;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 RiffWaveHeader 형식이 있다.
namespace Netstorm.Client.Audio;

/// <summary>WAVE 파일의 형식 18바이트와 표본 구간이다.</summary>
/// <param name="Format">WAVEFORMATEX 18바이트다.</param>
/// <param name="DataOffset">표본의 파일 위치다.</param>
/// <param name="DataBytes">표본 바이트 수다.</param>
/// <remarks>2026-12-27 R10-02(2.489)에서 Winmm이 없는 운영체제용으로 추가했다. 거부 조건은 WindowsSoundFiles.ReadWave와 같다.</remarks>
public sealed record RiffWaveHeader(byte[] Format, uint DataOffset, uint DataBytes)
{
    /// <summary>현재 스트림의 처음부터 RIFF/WAVE·fmt·data 묶음을 읽는다.</summary>
    /// <param name="stream">탐색 가능한 파일 스트림이다.</param>
    /// <param name="report">PCM이 아닌 짧은 형식의 진단이다. null이면 알리지 않는다.</param>
    /// <returns>읽은 정보다. 형식이 맞지 않으면 null이다.</returns>
    public static RiffWaveHeader? Read(Stream stream, Action<string, int>? report = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        Span<byte> head = stackalloc byte[12]; stream.Position = 0;
        if (stream.ReadAtLeast(head, 12, false) != 12 || !head[..4].SequenceEqual("RIFF"u8) || !head[8..].SequenceEqual("WAVE"u8)) return null;
        if (FindChunk(stream, "fmt "u8) is not { } formatSize || formatSize < 16) return null;
        var format = new byte[18]; int size = (int)Math.Min(formatSize, 18);
        if (stream.ReadAtLeast(format.AsSpan(0, size), size, false) != size) return null;
        ushort tag = BinaryPrimitives.ReadUInt16LittleEndian(format);
        if (size < 18)
        {
            if (tag != 1) report?.Invoke("wfFormat.wFormatTag == WAVE_FORMAT_PCM", 0xeb);
            uint denominator = unchecked((uint)BinaryPrimitives.ReadUInt16LittleEndian(format.AsSpan(2)) * BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(4)));
            if (denominator == 0) return null;
            uint bits = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(8)) << 3) / denominator;
            BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(16), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(14), unchecked((ushort)bits));
        }
        if (BinaryPrimitives.ReadUInt16LittleEndian(format.AsSpan(2)) == 0 || BinaryPrimitives.ReadUInt32LittleEndian(format.AsSpan(4)) == 0
            || BinaryPrimitives.ReadUInt16LittleEndian(format.AsSpan(14)) == 0 || (tag != 1 && BinaryPrimitives.ReadUInt16LittleEndian(format.AsSpan(16)) != 0)) return null;
        // fmt의 남은 바이트와 짝수 맞춤을 건너뛴다.
        stream.Position += formatSize - size + (formatSize & 1);
        if (FindChunk(stream, "data"u8) is not { } bytes || bytes == 0 || bytes > int.MaxValue || stream.Position > int.MaxValue || bytes > stream.Length - stream.Position) return null;
        return new(format, (uint)stream.Position, bytes);
    }

    /// <summary>현재 위치부터 지정한 이름의 묶음을 찾아 그 내용의 처음에 선다.</summary>
    /// <param name="stream">읽을 스트림이다.</param>
    /// <param name="name">네 글자 이름이다.</param>
    /// <returns>묶음 크기다. 없으면 null이다.</returns>
    private static uint? FindChunk(Stream stream, ReadOnlySpan<byte> name)
    {
        Span<byte> chunk = stackalloc byte[8];
        // 파일 끝까지 묶음을 차례로 건너뛴다. 홀수 크기는 한 바이트를 더 넘긴다.
        while (stream.ReadAtLeast(chunk, 8, false) == 8)
        {
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
            if (chunk[..4].SequenceEqual(name)) return size;
            stream.Position += (long)size + (size & 1);
        }
        return null;
    }
}
