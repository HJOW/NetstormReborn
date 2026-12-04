using Netstorm.Core.Original;

// 중앙섬 생성의 조건 분기가 복사한 최초 값 대신 같은 현재 전역을 읽는지 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>생성 후 바뀐 권한/지형/군도/지역과 같은 중심 두 float의 별칭을 검사한다.</summary>
public sealed class CentralIslandGlobalsTests
{
    /// <summary>Native owner 결합은 값을 초기화하지 않고 각 후속 분기에서 현재 값을 읽는다.</summary>
    [Fact]
    public void NativeBindingsReadCurrentOwnersAndShareCentralPosition()
    {
        var mode = new SquidOwnerMode { Battle = false }; var authority = new RawAuthorityState { Boss = false };
        var roles = new RawGameAuxState { TerrainEnabled = 5, Archipelago = 7 }; var islands = new FortFinishOwnerState { InvalidRegion = 123 };
        roles.CentralPosition[0] = 17; var globals = new CentralIslandGlobals(mode, authority, roles, islands);
        Assert.False(globals.CurrentBattle()); Assert.False(globals.CurrentBoss()); Assert.Equal(5u, globals.CurrentTerrainEnabled()); Assert.Equal(7u, globals.CurrentArchipelago());
        Assert.Equal(123, globals.CurrentUnassignedTerritory()); Assert.Same(roles.CentralPosition, globals.Position); Assert.Equal(17, globals.Position[0]);
        mode.Battle = true; authority.Boss = true; roles.TerrainEnabled = 0; roles.Archipelago = 1; islands.InvalidRegion = 127;
        Assert.True(globals.CurrentBattle()); Assert.True(globals.CurrentBoss()); Assert.Equal(0u, globals.CurrentTerrainEnabled()); Assert.Equal(1u, globals.CurrentArchipelago()); Assert.Equal(127, globals.CurrentUnassignedTerritory());
        globals.Position[1] = 23; Assert.Equal(23, roles.CentralPosition[1]);
    }
}
