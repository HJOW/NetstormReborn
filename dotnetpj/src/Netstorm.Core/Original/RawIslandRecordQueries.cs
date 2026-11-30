using System.Buffers.Binary;

// 원문 RawIslandExists/Owner/Bounds를 Session 없는 현재3204BYTE 소비자도 공유한다.
namespace Netstorm.Core.Original;

/// <summary>같은 실제100행의 signed 논리 범위·진단 재조회와 float 비트를 읽는다.</summary>
public static class RawIslandRecordQueries
{
    /// <summary>현재 DWORD의 지정 네 바이트만 little endian으로 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> records, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(records[offset..]);
    /// <summary>signed count 관문 뒤에만 실제100행 경계를 검사하고 존재 DWORD를 반환한다.</summary>
    public static uint Exists(ReadOnlySpan<byte> records, int island)
    {
        if (records.Length != RawIslandStorage.Bytes) throw new ArgumentException("Island Exists 실제3204BYTE 범위 오류");
        if (island < 0 || island >= unchecked((int)Read(records, 0))) return 0;
        if (island >= 100) throw new ArgumentOutOfRangeException(nameof(island), "IslandRuntime 물리기록범위오류");
        return Read(records, 8 + island * 32);
    }
    /// <summary>현재 존재 진단이 복귀한 뒤 다시 Exists를 읽고 현재 owner DWORD를 선택한다.</summary>
    public static uint Owner(ReadOnlySpan<byte> records, int island, Action? missing)
    {
        if (Exists(records, island) == 0) (missing ?? throw new InvalidOperationException("Island Owner 실제 부재 진단 미결합"))();
        return Exists(records, island) != 0 ? Read(records, 12 + island * 32) : 0;
    }
    /// <summary>논리 부재 진단 뒤에도 물리 기록 안의 현재 네 float를 읽는다.</summary>
    public static FortRandomRectangle Bounds(ReadOnlySpan<byte> records, int island, Action? missing)
    {
        if (Exists(records, island) == 0) (missing ?? throw new InvalidOperationException("Island Bounds 실제 부재 진단 미결합"))();
        if (island < 0 || island >= 100) throw new ArgumentOutOfRangeException(nameof(island), "IslandRuntime 물리기록범위오류");
        int offset = 4 + island * 32;
        return new(BitConverter.UInt32BitsToSingle(Read(records, offset + 16)), BitConverter.UInt32BitsToSingle(Read(records, offset + 20)), BitConverter.UInt32BitsToSingle(Read(records, offset + 24)), BitConverter.UInt32BitsToSingle(Read(records, offset + 28)));
    }
}
