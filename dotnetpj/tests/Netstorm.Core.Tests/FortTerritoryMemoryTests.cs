using Netstorm.Core.Original;

// State 메모리의 같은 반환 주소와 공통 Territory reader의 선택/부분 효과를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>기존 원문 본체에 추가한 메모리 대여와 World 없는 같은 reader를 검증한다.</summary>
public sealed class FortTerritoryMemoryTests
{
    /// <summary>메모리 getter가 owner를 바꿔도 반환된 같은 부분 메모리의 첫BYTE만 쓰며 배열 fallback은 조회하지 않는다.</summary>
    [Fact]
    public void RecoveryUsesReturnedMemorySliceAfterOwnerChanges()
    {
        byte[] bytes = Enumerable.Repeat((byte)0xa7, 12).ToArray(); uint owner = 1; int reads = 0;
        RawFortTerritoryRecover.RecoverFortTerritory(new()
        {
            Owner = () => { reads++; return owner; }, Read = (slot, _) => Assert.Equal(1u, slot),
            Write = (slot, _) => Assert.Equal(1u, slot), State = _ => throw new IOException("미선택 배열 fallback"),
            StateMemory = slot => { Assert.Equal(1u, slot); owner = 2; return bytes.AsMemory(4, 2); },
        });
        Assert.Equal(3, reads); Assert.Equal(2u, owner); Assert.Equal(0xa3, bytes[4]);
        Assert.Equal(Enumerable.Repeat((byte)0xa7, 4), bytes.Take(4)); Assert.Equal(Enumerable.Repeat((byte)0xa7, 7), bytes.Skip(5));
    }

    /// <summary>빈 현재 State는 실제 기록 쓰기 뒤 물리 경계에서 거부한다.</summary>
    [Fact]
    public void EmptyStateMemoryRejectsAfterWritingRecords()
    {
        bool written = false;
        Assert.Throws<ArgumentOutOfRangeException>(() => RawFortTerritoryRecover.RecoverFortTerritory(new()
        {
            Owner = () => 1, Read = (_, _) => { }, Write = (_, bytes) => { Assert.Equal(120, bytes.Length); written = true; },
            StateMemory = _ => Memory<byte>.Empty,
        }));
        Assert.True(written);
    }

    /// <summary>CD의 깊이는 진단/선택 전에 즉시 복구되며120BYTE 복사와pos 쓰기 뒤 논리 end 진단이 발생한다.</summary>
    [Fact]
    public void SharedReaderPreservesCdDepthAndCopyBeforePastEndDiagnostic()
    {
        uint depth = 7; List<uint> changes = []; byte[] input = Enumerable.Range(0, 120).Select(value => (byte)value).ToArray(), output = new byte[120];
        var stream = new FortTerritoryStream { Bytes = input, End = 119 };
        Assert.Throws<IOException>(() => RawFortWorldLoad.ReadTerritory(OriginalEdition.Cd1072, 2, output, () => depth, value => depth = value, new()
        {
            LoadingDepthChanged = changes.Add, TemplatePresent = slot => { Assert.Equal(7u, depth); Assert.Equal(2u, slot); return true; },
            Territory = _ => stream, Assertion = reason => { Assert.Equal(FortWorldLoadAssertion.TerritoryPastEnd, reason); throw new IOException("원문 end 진단"); },
        }));
        Assert.Equal(new uint[] { 8, 7 }, changes); Assert.Equal(7u, depth); Assert.Equal(input, output); Assert.Equal(120u, stream.Position);
    }

    /// <summary>PATCH는 깊이를 변경하지 않고 선택된 물리 부족에서 출력/pos를 보존한다.</summary>
    [Fact]
    public void SharedReaderPhysicalFailureKeepsOutputAndCursor()
    {
        var stream = new FortTerritoryStream { Bytes = new byte[119], End = 119 }; byte[] output = Enumerable.Repeat((byte)0xa5, 120).ToArray();
        Assert.Throws<ArgumentOutOfRangeException>(() => RawFortWorldLoad.ReadTerritory(OriginalEdition.Patch1078, 1, output,
            () => throw new IOException("미선택 PATCH 깊이 읽기"), _ => throw new IOException("미선택 PATCH 깊이 쓰기"), new()
            {
                TemplatePresent = _ => true, Territory = _ => stream, Assertion = _ => throw new IOException("물리 부족 앞 미선택 진단"),
            }));
        Assert.All(output, value => Assert.Equal(0xa5, value)); Assert.Equal(0u, stream.Position);
    }

    /// <summary>CD에서 깊이 통지 장치가 없으면 깊이를 건드리기 전에 한 번에 거부한다. (2.046, CP1448 선행 관문)</summary>
    [Fact]
    public void SharedReaderRejectsMissingDepthDeviceBeforeChangingDepth()
    {
        uint depth = 7; var stream = new FortTerritoryStream { Bytes = new byte[120], End = 120 }; byte[] output = new byte[120];
        Assert.Throws<ArgumentException>(() => RawFortWorldLoad.ReadTerritory(OriginalEdition.Cd1072, 1, output,
            () => depth, value => depth = value, new()
            {
                TemplatePresent = _ => true, Territory = _ => stream, Assertion = _ => throw new IOException("장치 누락 앞 미선택 진단"),
            }));
        Assert.Equal(7u, depth); Assert.Equal(0u, stream.Position);
    }

    /// <summary>CD에서 조회 장치가 없으면 깊이 증감을 실행하지 않고 거부한다. (2.046, CP1448 선행 관문)</summary>
    [Fact]
    public void SharedReaderRejectsMissingLookupDeviceBeforeChangingDepth()
    {
        uint depth = 5; List<uint> changes = []; byte[] output = new byte[120];
        Assert.Throws<ArgumentException>(() => RawFortWorldLoad.ReadTerritory(OriginalEdition.Cd1072, 1, output,
            () => depth, value => depth = value, new()
            {
                LoadingDepthChanged = changes.Add, Territory = _ => throw new IOException("장치 누락 앞 미선택 stream"),
                Assertion = _ => throw new IOException("장치 누락 앞 미선택 진단"),
            }));
        Assert.Equal(5u, depth); Assert.Empty(changes);
    }
}
