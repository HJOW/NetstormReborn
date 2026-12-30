using System.Buffers.Binary;
using System.Security.Cryptography;

// 게임 파일을 읽고 해석하는 네임스페이스다. 이 파일에는 NsepEntry, Nsep 형식이 있다.
namespace Netstorm.Assets.Enhanced;

/// <summary>NSEP 파일의 항목 하나다. 같은 그림을 쓰는 항목은 같은 payload 를 가리킨다. (2.385)</summary>
/// <param name="Block">셰이프 블록 번호(커서는 0).</param>
/// <param name="Frame">블록 안 프레임 번호(커서는 RT_CURSOR 번호).</param>
/// <param name="XMin">기준점 대비 왼쪽 끝(배율 적용).</param>
/// <param name="YMin">기준점 대비 위쪽 끝(배율 적용).</param>
/// <param name="Width">폭(배율 적용).</param>
/// <param name="Height">높이(배율 적용).</param>
/// <param name="Payload">행 토큰 RLE 바이트.</param>
public sealed record NsepEntry(ushort Block, ushort Frame, int XMin, int YMin, ushort Width, ushort Height, byte[] Payload);

/// <summary>
/// 향상 에셋 묶음의 색 번호 파일(shapes.nsep·cursors.nsep) 형식이다. 머리 16바이트, 항목 24바이트 표, payload 순서다.
/// 사용법: <c>byte[] file = Nsep.Write(배율, 항목들);</c> / <c>var (배율, 항목들) = Nsep.Read(file);</c> (2.385)
/// </summary>
public static class Nsep
{
    /// <summary>파일 첫 4바이트다.</summary>
    private static readonly byte[] Magic = "NSEP"u8.ToArray();

    /// <summary>이 코드가 쓰고 읽는 형식 판이다.</summary>
    public const int FormatVersion = 1;

    /// <summary>머리 크기(매직·판·배율·항목 수)다.</summary>
    private const int HeaderSize = 16;

    /// <summary>항목 표 한 칸의 크기다.</summary>
    private const int EntrySize = 24;

    /// <summary>항목을 파일 내용으로 만든다. 같은 payload 는 한 번만 적는다. 입력 순서가 같으면 결과도 같다.</summary>
    public static byte[] Write(int scale, IReadOnlyList<NsepEntry> entries)
    {
        var payload = new MemoryStream();
        var offsets = new Dictionary<string, int>(StringComparer.Ordinal);
        var placed = new int[entries.Count];
        int dataStart = HeaderSize + entries.Count * EntrySize;
        // 같은 내용의 payload 는 처음 적은 위치를 함께 쓴다.
        for (int i = 0; i < entries.Count; i++)
        {
            NsepEntry entry = entries[i];
            string key = entry.Width + "x" + entry.Height + ":" + Convert.ToHexString(SHA256.HashData(entry.Payload));
            if (!offsets.TryGetValue(key, out int offset))
            {
                offset = dataStart + (int)payload.Length;
                offsets.Add(key, offset);
                payload.Write(entry.Payload);
            }
            placed[i] = offset;
        }
        var file = new byte[dataStart + (int)payload.Length];
        Magic.CopyTo(file, 0);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(4), FormatVersion);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(8), scale);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(12), entries.Count);
        // 항목 표를 채운다.
        for (int i = 0; i < entries.Count; i++)
        {
            NsepEntry entry = entries[i];
            Span<byte> row = file.AsSpan(HeaderSize + i * EntrySize, EntrySize);
            BinaryPrimitives.WriteUInt16LittleEndian(row, entry.Block);
            BinaryPrimitives.WriteUInt16LittleEndian(row[2..], entry.Frame);
            BinaryPrimitives.WriteInt32LittleEndian(row[4..], placed[i]);
            BinaryPrimitives.WriteInt32LittleEndian(row[8..], entry.Payload.Length);
            BinaryPrimitives.WriteInt32LittleEndian(row[12..], entry.XMin);
            BinaryPrimitives.WriteInt32LittleEndian(row[16..], entry.YMin);
            BinaryPrimitives.WriteUInt16LittleEndian(row[20..], entry.Width);
            BinaryPrimitives.WriteUInt16LittleEndian(row[22..], entry.Height);
        }
        payload.ToArray().CopyTo(file, dataStart);
        return file;
    }

    /// <summary>파일 내용을 배율과 항목으로 읽는다. 매직·판·범위가 틀리면 <see cref="InvalidDataException"/> 을 던진다.</summary>
    public static (int Scale, IReadOnlyList<NsepEntry> Entries) Read(byte[] file)
    {
        if (file.Length < HeaderSize || !file.AsSpan(0, 4).SequenceEqual(Magic)) throw new InvalidDataException("NSEP 매직이 아닙니다.");
        int version = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(4));
        int scale = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(8));
        int count = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(12));
        if (version != FormatVersion || scale < 1 || count < 0 || (long)HeaderSize + (long)count * EntrySize > file.Length)
            throw new InvalidDataException("NSEP 머리가 손상되었습니다.");
        var entries = new NsepEntry[count];
        // 항목 표를 읽고 payload 범위를 검사한다.
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> row = file.AsSpan(HeaderSize + i * EntrySize, EntrySize);
            int offset = BinaryPrimitives.ReadInt32LittleEndian(row[4..]);
            int length = BinaryPrimitives.ReadInt32LittleEndian(row[8..]);
            if (offset < HeaderSize + count * EntrySize || length < 0 || (long)offset + length > file.Length)
                throw new InvalidDataException("NSEP payload 범위가 파일 밖입니다.");
            entries[i] = new NsepEntry(
                BinaryPrimitives.ReadUInt16LittleEndian(row), BinaryPrimitives.ReadUInt16LittleEndian(row[2..]),
                BinaryPrimitives.ReadInt32LittleEndian(row[12..]), BinaryPrimitives.ReadInt32LittleEndian(row[16..]),
                BinaryPrimitives.ReadUInt16LittleEndian(row[20..]), BinaryPrimitives.ReadUInt16LittleEndian(row[22..]),
                file.AsSpan(offset, length).ToArray());
        }
        return (scale, entries);
    }
}
