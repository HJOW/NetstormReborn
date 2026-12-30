using Netstorm.Client.Gump;
using Netstorm.Core.Original;
using Xunit;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 NativeBattleTypeAliasesTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>전투 방 유닛 제외 메뉴의 TYPE 별칭 조회를 검사한다. 2026-12-23 RU-3a에서 추가했다.</summary>
public sealed class NativeBattleTypeAliasesTests
{
    /// <summary>제외 메뉴가 읽는 13개 주소가 모두 풀리고 임의 주소는 거부한다.</summary>
    [Theory]
    [InlineData(0x5412d0u, 158u)]
    [InlineData(0x54126cu, 133u)]
    [InlineData(0x5411e8u, 100u)]
    [InlineData(0x5411ecu, 101u)]
    [InlineData(0x5411f0u, 102u)]
    [InlineData(0x5411a8u, 84u)]
    [InlineData(0x541240u, 122u)]
    [InlineData(0x54123cu, 121u)]
    [InlineData(0x541280u, 138u)]
    [InlineData(0x541298u, 144u)]
    [InlineData(0x5412b0u, 150u)]
    [InlineData(0x54117cu, 73u)]
    [InlineData(0x5412f8u, 168u)]
    public void ReadsCurrentTypeAlias(uint address, uint expected)
    {
        Assert.True(NativeBattleTypeAliases.TryRead(new RawGameAuxState(), address, out uint type));
        Assert.Equal(expected, type);
    }

    /// <summary>별칭이 아닌 주소는 다음 분기가 처리하도록 거짓을 돌려준다.</summary>
    [Fact]
    public void RejectsUnknownAddress() => Assert.False(NativeBattleTypeAliases.TryRead(new RawGameAuxState(), 0x540000u, out _));
}
