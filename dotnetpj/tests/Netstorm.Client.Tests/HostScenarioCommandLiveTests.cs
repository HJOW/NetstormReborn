using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;

// 대본의 월드 명령을 실제 Native 세션의 객체·지면에 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>창 없는 같은 실제 Session에서 DestroyAt·객체 명령·연기 대상 판정을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>점에 걸친 객체만 소유자·타입 조건대로 지우고, 없는 번호는 살아 있지 않다고 답한다.</summary>
    /// <remarks>2026-12-25 DN 2.462에서 추가했다.</remarks>
    [Fact, SupportedOSPlatform("windows")]
    public void ScenarioDestroyAtRemovesOnlyMatchingObjectAtPoint()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int priest = PlacePriest(session, scene.Types, 0, 9); ReadOnlySpan<byte> raw = session.Pool.Slot(priest); int type = raw[10], owner = raw[34];
        string point = $"({(int)BinaryPrimitives.ReadSingleLittleEndian(raw[14..])}x{(int)BinaryPrimitives.ReadSingleLittleEndian(raw[18..])})";
        // 시험에서 쓰는 타입 이름을 타입 번호로 바꿔 주며 모르는 이름은 -1이다.
        int Find(string name) => name switch { "" => 0, "target" => type, "other" => type + 1, _ => -1 };
        session.DestroyWorldObjectsAt(point + "other", Find); session.DestroyWorldObjectsAt(point + "target#" + (owner + 1), Find); session.DestroyWorldObjectsAt(point + "missing", Find);
        Assert.True(session.HasLiveWorldObject(priest)); session.DestroyWorldObjectsAt(point + "target/9", Find); Assert.False(session.HasLiveWorldObject(priest));
        Assert.False(session.HasLiveWorldObject(0)); Assert.False(session.HasLiveWorldObject(session.Pool.Capacity)); session.StartWorldSmoke((ushort)priest, 0, 0);
    }

    /// <summary>일반 객체의 명령은 공통 본체로 가서 현재 로컬 소유자가 된다.</summary>
    /// <remarks>2026-12-25 DN 2.462에서 추가했다.</remarks>
    [Fact, SupportedOSPlatform("windows")]
    public void ScenarioObjectCommandReachesCommonBody()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; session.BuildObjectCommandWorldDevices(); using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        int priest = PlacePriest(session, scene.Types, 0, 9); session.Gameplay.Player.BattleOwner = 4;
        Assert.Equal(1u, session.CommandWorldObject(priest, 0x030000af)); Assert.Equal(4, session.Pool.Slot(priest)[34]); Assert.Equal(0u, session.CommandWorldObject(priest, 0x03000074)); session.AssignWorldObjectOwner((uint)priest, 3); Assert.Equal(3, session.Pool.Slot(priest)[34]);
    }
}
