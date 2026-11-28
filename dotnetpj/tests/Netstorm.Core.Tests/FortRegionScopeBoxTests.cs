using System.Buffers.Binary;
using Netstorm.Core.Original;

// Region 본체가 같은 외부 DWORD 주소를 현재 읽기 위치에서 사용하는지 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>공유 scope의 사본 동기화가 없는 실제 참조 경계를 확인한다.</summary>
public sealed class FortRegionScopeBoxTests
{
    /// <summary>높이 조회 뒤 같은 외부 DWORD를 쓰며 청크 콜백의 후속 변경을 덮지 않는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RegionWritesSameBorrowedDwordAndKeepsCallbackEffects(bool territory)
    {
        byte[] memory = new byte[4]; var scope = new UIntBox(memory); scope.Value = 77;
        List<string> effects = [];
        FortRegionSaveHooks hooks = new()
        {
            ChunksY = () => { effects.Add($"height:{scope.Value}"); return 1; }, ChunksX = () => 1,
            ChunkRegion = (_, _) => { effects.Add($"cell:{BinaryPrimitives.ReadUInt32LittleEndian(memory)}"); return 0; },
            Allowed = (_, _, _) => 1, Chunk = (_, _, _) => scope.Value = 99,
        };
        if (territory) RawFortRegionSave.SaveFortTerritoryChunks(1, 1, 0, scope, hooks);
        else RawFortRegionSave.SaveFortChaffChunks(1, scope, hooks);
        Assert.Equal(new[] { "height:77", $"cell:{(territory ? 1 : 2)}", "height:99" }, effects);
        Assert.Equal(99u, BinaryPrimitives.ReadUInt32LittleEndian(memory));
    }
}
