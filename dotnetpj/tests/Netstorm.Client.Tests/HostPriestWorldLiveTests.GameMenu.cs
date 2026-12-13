using System.Buffers.Binary;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;

namespace Netstorm.Client.Tests; // 실제 자산의 TYPE과 세션 메뉴 조회를 함께 검사한다.

/// <summary>참가자 목록이 같은 실제 TYPE 표의 변경을 읽는지 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>기술 비트에 해당하는 첫 TYPE의 현재 등급과 Player 바이트를 합산한다.</summary>
    [Fact]
    public void GameMenuLevelReadsActualTypeTable()
    {
        var (session, types) = Scene();
        session.Load(new HostSessionLoadHooks
        {
            Building = () => { }, Motion = () => { }, RuntimeLoad = () => { }, Devastation = () => { },
            CarrierDrop = () => { }, PriestPrayer = () => { }, Builder = () => { }, Placement = () => { }, Cursor = () => { }
        });
        var hooks = new GameMenuGameHooks(); session.BindGameMenuSession(hooks);
        var type = types.First(record => record.TechBitIndex is >= 0 and < 32);
        var first = types.First(record => record.TechBitIndex == type.TechBitIndex);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(180 + 0x6c + 6, 4), 1u << type.TechBitIndex);
        session.PlayerRecords[180 + 0x6c + 5] = 3;
        Assert.Equal(unchecked((byte)(4 + first.Level)), hooks.Level!(1));
        int oldLevel = first.Level;
        try { first.Level = 7; Assert.Equal(11, hooks.Level(1)); }
        finally { first.Level = oldLevel; }
    }

    /// <summary>신전 비용은 같은 현재 전역과 실제 TYPE의 비용을 다시 읽는다.</summary>
    [Fact]
    public void GameMenuTempleCostReadsActualCurrentType()
    {
        var (session, types) = Scene();
        session.Load(new HostSessionLoadHooks
        {
            Building = () => { }, Motion = () => { }, RuntimeLoad = () => { }, Devastation = () => { },
            CarrierDrop = () => { }, PriestPrayer = () => { }, Builder = () => { }, Placement = () => { }, Cursor = () => { }
        });
        var hooks = new GameMenuGameHooks(); session.BindGameMenuSession(hooks);
        Assert.Equal(types[123].Cost, hooks.TempleCost!());
        session.GameAux.TempleTypes[0] = 124;
        float oldCost = types[124].Cost;
        try { types[124].Cost = 456.5f; Assert.Equal(456.5f, hooks.TempleCost()); }
        finally { types[124].Cost = oldCost; }
        session.GameAux.TempleTypes[0] = uint.MaxValue;
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.TempleCost());
    }
}
