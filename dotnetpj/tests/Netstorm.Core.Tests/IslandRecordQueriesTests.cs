using System.Buffers.Binary;
using Netstorm.Core.Original;

// World 없이도 실제3204BYTE의 현재 논리/물리 경계와 진단 뒤 변경을 읽는지 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>원래 owner DWORD·논리 부재의 float 범위와 signed count를 검증한다.</summary>
public sealed class IslandRecordQueriesTests
{
    /// <summary>존재 진단이 복귀한 뒤 같은 바이트의 현재 count/존재/전체 owner를 다시 읽는다.</summary>
    [Fact]
    public void OwnerRechecksCurrentRecordsAfterMissingDiagnostic()
    {
        byte[] records = new byte[RawIslandStorage.Bytes]; int calls = 0;
        uint owner = RawIslandRecordQueries.Owner(records, 1, () => { calls++; BinaryPrimitives.WriteUInt32LittleEndian(records, 2); BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(40), 0x80000001); BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(44), uint.MaxValue); records[49] = 3; });
        Assert.Equal(uint.MaxValue, owner); Assert.Equal(1, calls); Assert.Equal(0x80000001u, RawIslandRecordQueries.Exists(records, 1)); Assert.Equal(0u, RawIslandRecordQueries.Owner(records, 2, () => calls++)); Assert.Equal(2, calls);
    }
    /// <summary>논리 부재 진단 뒤에도 실제 네 float 비트와 진단의 현재 쓰기를 보존한다.</summary>
    [Fact]
    public void BoundsReadsPhysicalRecordAfterLogicalMissingDiagnostic()
    {
        byte[] records = new byte[RawIslandStorage.Bytes]; int calls = 0;
        var area = RawIslandRecordQueries.Bounds(records, 99, () => { calls++; BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(20 + 99 * 32), 0x7fc00111); BinaryPrimitives.WriteSingleLittleEndian(records.AsSpan(24 + 99 * 32), -3.5f); BinaryPrimitives.WriteSingleLittleEndian(records.AsSpan(28 + 99 * 32), 7.25f); BinaryPrimitives.WriteSingleLittleEndian(records.AsSpan(32 + 99 * 32), 255f); });
        Assert.Equal(1, calls); Assert.Equal(0x7fc00111u, BitConverter.SingleToUInt32Bits(area.Left)); Assert.Equal(-3.5f, area.Top); Assert.Equal(7.25f, area.Right); Assert.Equal(255f, area.Bottom);
    }
    /// <summary>signed 논리 범위가 먼저이고 실제100행 밖 접근/진단 누락은 선택된 위치에서 실패한다.</summary>
    [Fact]
    public void SignedCountAndSelectedPhysicalBoundariesMatchOriginal()
    {
        byte[] records = new byte[RawIslandStorage.Bytes]; BinaryPrimitives.WriteUInt32LittleEndian(records, uint.MaxValue); Assert.Equal(0u, RawIslandRecordQueries.Exists(records, 100));
        BinaryPrimitives.WriteUInt32LittleEndian(records, 101); Assert.Throws<ArgumentOutOfRangeException>(() => RawIslandRecordQueries.Exists(records, 100));
        BinaryPrimitives.WriteUInt32LittleEndian(records, 0); Assert.Throws<InvalidOperationException>(() => RawIslandRecordQueries.Owner(records, 1, null)); Assert.Throws<ArgumentOutOfRangeException>(() => RawIslandRecordQueries.Bounds(records, -1, () => { })); Assert.Throws<ArgumentException>(() => RawIslandRecordQueries.Exists(new byte[3203], 0));
    }
}
