// 운반체 입력 상태가 현재 TYPE 표의 사제·골렘 번호와 지도 한계를 그대로 쓰는지 창 없이 검증한다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CarrierInputStateSetupTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 같은 실제 TYPE 표를 빌리는 운반체 상태 집중 검사다.
public sealed class CarrierInputStateSetupTests
{
    /// <summary>같은 표 항목을 만드는 최소 기록이다.</summary>
    private static OriginalTypeRecord Record(string name, string asset) => new() { Name = name, AssetName = asset };

    /// <summary>이름 조회는 파일·유형 이름 모두 대소문자 없이 찾는다.</summary>
    [Theory]
    [InlineData("sunWalker", 1)]
    [InlineData("SUNWALKER", 1)]
    [InlineData("SunWalker", 1)]
    public void FindTypeByName_MatchesBothNamesCaseInsensitively(string name, int expected)
    {
        IReadOnlyList<OriginalTypeRecord> types = [Record("priest", "priest"), Record("walker", "sunWalker")];
        Assert.Equal(expected, CarrierInputStateSetup.FindTypeByName(types, name));
    }

    /// <summary>없는 이름은 음수다.</summary>
    [Fact]
    public void FindTypeByName_MissingReturnsNegative()
    {
        IReadOnlyList<OriginalTypeRecord> types = [Record("priest", "priest")];
        Assert.True(CarrierInputStateSetup.FindTypeByName(types, CarrierInputStateSetup.GolemTypeName) < 0);
    }

    /// <summary>상태 결정은 사제·골렘·지도 한계를 그대로 쓴다.</summary>
    [Fact]
    public void Resolve_WritesPriestGolemAndMapLimit()
    {
        var state = new CarrierInputState();
        var drop = new CarrierDropPointState();
        IReadOnlyList<OriginalTypeRecord> types = [Record("priest", "priest"), Record("walker", "sunWalker")];
        CarrierInputStateSetup.Resolve(state, drop, types, 158, 240);
        Assert.Equal(158u, state.PriestType);
        Assert.Equal(1u, state.GolemType);
        Assert.Equal(240, drop.MapLimit);
    }

    /// <summary>골렘 조회 실패는 원문처럼 명시 거부한다.</summary>
    [Fact]
    public void Resolve_RejectsMissingGolem()
    {
        var state = new CarrierInputState();
        var drop = new CarrierDropPointState();
        IReadOnlyList<OriginalTypeRecord> types = [Record("priest", "priest")];
        Assert.Throws<InvalidOperationException>(() => CarrierInputStateSetup.Resolve(state, drop, types, 158, 240));
    }
}
