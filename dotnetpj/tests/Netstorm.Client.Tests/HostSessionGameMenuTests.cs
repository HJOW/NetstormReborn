using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 게임 메뉴 준비가 실제 세션의 장기 SP를 사용하는지 확인한다.

/// <summary>메뉴 준비의 적재 관문과 공유 SP 회전·검산 주소를 검사한다.</summary>
public sealed class HostSessionGameMenuTests
{
    /// <summary>같은 난수와 추적 주소를 가진 실제 세션을 준비한다.</summary>
    private static HostSession Scene()
    {
        var random = new GameRandom(71); var sp = new ClientSpGlobals(random, new(), new(), () => 946684800);
        return new HostSession(new Kernel(), random, new CrtRandom(), sharedSp: sp.Store);
    }

    /// <summary>적재 전 메뉴 준비와 검산 주소를 요청해도 SP 초기화가 발생하지 않는다.</summary>
    [Fact]
    public void UnloadedSessionRejectsMenuBeforeTouchingSp()
    {
        var session = Scene();
        Assert.Throws<InvalidOperationException>(session.PrepareGameMenus);
        Assert.Throws<InvalidOperationException>(session.GameMenuTrackingOffset);
        Assert.False(session.Sp.Initialized);
    }

    /// <summary>공개된 세션의 메뉴 준비는 같은 SP 배열만 회전하고 모든 값과 검산 주소를 유지한다.</summary>
    [Fact]
    public void LoadedSessionRotatesSameSpAndSharesTrackingAddress()
    {
        var session = Scene();
        // 적재 관문의 순서와 공개를 실제 Session 본체로 실행하며 각 하위 장치는 이 단위에서 검증하지 않는다.
        session.Load(new HostSessionLoadHooks
        {
            Building = () => { }, Motion = () => { }, RuntimeLoad = () => { }, Devastation = () => { },
            CarrierDrop = () => { }, PriestPrayer = () => { }, Builder = () => { }, Placement = () => { }, Cursor = () => { }
        });
        session.Sp.Initialize(); session.Sp.Set(1, BitConverter.SingleToUInt32Bits(1234.5f));
        uint[] amounts = Enumerable.Range(0, 9).Select(index => session.Sp.Get((uint)index)).ToArray();
        uint offset = session.Sp.Offset, advanced = offset + 3; uint[] pools = session.Sp.Pools.ToArray();
        IntBox tracking = session.GameMenuTrackingOffset(); int before = tracking.Value;
        session.PrepareGameMenus();
        Assert.Equal(unchecked((int)advanced) > 9600 ? advanced - 9600 : advanced, session.Sp.Offset);
        Assert.False(pools.SequenceEqual(session.Sp.Pools.ToArray()));
        // 회전 뒤 현재 아홉 SP 비트는 모두 보존된다.
        for (uint owner = 0; owner < 9; owner++) Assert.Equal(amounts[owner], session.Sp.Get(owner));
        Assert.Equal(before, tracking.Value); Assert.Same(session.Sp.TrackingOffsetCurrent, tracking);
        var menu = new GameMenuBarState(tracking); menu.Checksum.Value = unchecked(before + 3);
        Assert.Equal(unchecked(before + 3), session.Sp.TrackingOffsetCurrent.Value);
    }
}
