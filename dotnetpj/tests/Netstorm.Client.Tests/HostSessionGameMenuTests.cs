using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using System.Buffers.Binary;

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

    /// <summary>검사에 필요한 적재 공개 관문을 실제 Session 본체에서 통과한다.</summary>
    private static void Publish(HostSession session) => session.Load(new HostSessionLoadHooks
    {
        Building = () => { }, Motion = () => { }, RuntimeLoad = () => { }, Devastation = () => { },
        CarrierDrop = () => { }, PriestPrayer = () => { }, Builder = () => { }, Placement = () => { }, Cursor = () => { }
    });

    /// <summary>적재 전 메뉴 준비와 검산 주소를 요청해도 SP 초기화가 발생하지 않는다.</summary>
    [Fact]
    public void UnloadedSessionRejectsMenuBeforeTouchingSp()
    {
        var session = Scene();
        Assert.Throws<InvalidOperationException>(session.PrepareGameMenus);
        Assert.Throws<InvalidOperationException>(session.GameMenuTrackingOffset);
        Assert.Throws<InvalidOperationException>(() => session.BindGameMenuSession(new()));
        Assert.Throws<InvalidOperationException>(session.EnablePreparedMissionGameMenus);
        session.OwnerMode.Challenge = true;
        Assert.Throws<InvalidOperationException>(session.EnablePreparedMetaGameMenus);
        Assert.Throws<InvalidOperationException>(session.GameMenuTrackingOffset);
        Assert.False(session.Sp.Initialized);
    }

    /// <summary>공개된 세션의 메뉴 준비는 같은 SP 배열만 회전하고 모든 값과 검산 주소를 유지한다.</summary>
    [Fact]
    public void LoadedSessionRotatesSameSpAndSharesTrackingAddress()
    {
        var session = Scene();
        // 적재 관문의 순서와 공개를 실제 Session 본체로 실행하며 각 하위 장치는 이 단위에서 검증하지 않는다.
        Publish(session);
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

    /// <summary>바인딩한 메뉴 조회는 실제 세션의 현재 전역과 Player·SP 변경을 즉시 관측한다.</summary>
    [Fact]
    public void BoundSessionReadsCurrentPlayersModesAndMoney()
    {
        var session = Scene(); Publish(session);
        var hooks = new GameMenuGameHooks { Global = _ => 0x12345678, EditingMission = () => 33, Demo = () => 44 };
        session.BindGameMenuSession(hooks);
        Assert.Equal(0x12345678u, hooks.Global!(0x531860)); Assert.Equal(33u, hooks.EditingMission!()); Assert.Equal(44u, hooks.Demo!());
        session.WorldGlobals.Editor = 7; session.WorldGlobals.MissionPost = true; session.MissionPlayer.PlayerKnown = 3;
        session.MissionPlayer.BattleOwner = 2; session.Gameplay.DenyAscendBox.Value = -17;
        Assert.Equal(7u, hooks.Global(0x5c85a4)); Assert.Equal(1u, hooks.Global(0x594fa4));
        Assert.Equal(3u, hooks.Global(0x595344)); Assert.Equal(2u, hooks.Global(0x540c70)); Assert.Equal(unchecked((uint)-17), hooks.Global(0x59507c));
        ReadOnlyMemory<byte> record = hooks.Player!(2); Assert.Equal(180, record.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x2c, 4), 808);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x50, 4), 3);
        Assert.Equal(808u, BinaryPrimitives.ReadUInt32LittleEndian(record.Span.Slice(0x2c, 4))); Assert.Equal(1u, hooks.LoggedIn!());
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Player(9));
        Assert.Equal(0u, hooks.Priest!(2));
        session.Sp.Set(2, BitConverter.SingleToUInt32Bits(1234.5f)); Assert.Equal(1234.5f, hooks.Money!(2));
        session.Gameplay.UserCheat.Value = 0x88; session.HiddenPlayers.Span[2] = 0x81;
        Assert.Equal(0x88u, hooks.Global(0x5cab30)); Assert.Equal(0x81u, hooks.Global(0x52f820));
        session.OwnerMode.Battle = false;
        Assert.Equal(0u, hooks.Ritual!()); Assert.Equal(0u, hooks.OtherRitual!());
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.PriestBusy!(65536));
        Assert.Throws<InvalidOperationException>(() => hooks.TempleCost!());
    }

    /// <summary>참가자의 랭크와 기술 합계는 현재 전투 옵션과 Player 바이트를 다시 읽는다.</summary>
    [Fact]
    public void BoundPlayersReadCurrentRankAndTechnologyBytes()
    {
        var session = Scene(); Publish(session); var hooks = new GameMenuGameHooks(); session.BindGameMenuSession(hooks);
        session.BattleOptions[0x4f + 2] = 11;
        Assert.Equal(15, hooks.Rank!(2));
        session.BattleOptions[0x4f + 2] = 23;
        Assert.Equal(100, hooks.Rank(2)); Assert.Equal(0, hooks.Rank(8));
        Assert.Equal(", Level 17", hooks.Format!(", Level %d", 17));
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Format(new string('x', 256), 17));
        session.PlayerRecords[2 * 180 + 0x6c + 5] = 7;
        Assert.Equal(7, hooks.Level!(2));
        session.PlayerRecords[2 * 180 + 0x6c + 5] = 9;
        Assert.Equal(9, hooks.Level(2));
        session.PlayerRecords[2 * 180 + 0x6c + 6] = 1;
        Assert.Throws<InvalidOperationException>(() => hooks.Level(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Level(9));
        Assert.NotNull(hooks.RefreshPriest);
        Assert.Throws<ObjectDisposedException>(() => hooks.RefreshPriest(2));
    }

    /// <summary>개별 참가자 메뉴는 실제 세션의 Player·동맹·사제·현재 SP를 다시 읽는다.</summary>
    [Fact]
    public void PlayerMenuUsesActualSessionRecordsAndMoney()
    {
        var random = new GameRandom(71); var sp = new ClientSpGlobals(random, new(), new(), () => 946684800);
        var subscribers = new ClientSubscriberGlobals(); subscribers.MySubscriber.Value = 101;
        var session = new HostSession(new Kernel(), random, new CrtRandom(), sharedSp: sp.Store,
            sharedGameplay: new ClientGameplayGlobals(subscribers));
        Publish(session); session.OwnerMode.Battle = true; session.OwnerMode.Challenge = false;
        session.WorldGlobals.MissionPost = true; session.BridgeState.Mission = false; session.MissionPlayer.BattleOwner = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(180 + 0x2c, 4), 101);
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(2 * 180 + 0x2c, 4), 202);
        System.Text.Encoding.ASCII.GetBytes("Local\0").CopyTo(session.PlayerRecords, 180 + 0x0c);
        System.Text.Encoding.ASCII.GetBytes("Enemy\0").CopyTo(session.PlayerRecords, 2 * 180 + 0x0c);
        session.PlayerRecords[180 + 0x50] = 0x23; session.PlayerRecords[2 * 180 + 0x50] = 0x23;
        session.Alliances[2 * 9 + 1] = 1; session.PriestState.Priests.GetOwnerState()[2] = 1;
        session.Sp.Set(1, BitConverter.SingleToUInt32Bits(500));
        var headers = new List<string>(); var items = new List<string>(); uint next = 0;
        var hooks = new PlayerMenuHooks
        {
            Mission = () => false, Fort = () => true, Money = _ => throw new InvalidOperationException("기존 SP 사용 오류"),
            AllowSend = () => true, AllowOffer = () => true, AllowBreak = () => true,
            Translate = text => text, Print = PlayerMenuText.Format, Assertion = _ => { },
            BeginFancy = () => { }, BeginVertical = () => { }, Separator = () => { }, Title = _ => { }, Header = headers.Add,
            Item = (text, _, _, _, _) => items.Add(text), Checked = (_, _, _, _) => { },
            TakeMenu = () => ++next, Submenu = (_, _) => { }
        };
        var identity = new PlayerIdentityReads { Address = () => 0, UnknownName = () => "SOMEONE" };
        var state = new PlayerMenuState();
        Assert.NotEqual(0u, session.OpenSessionPlayerMenu(202, [], new byte[4800], identity, state, hooks));
        Assert.Contains(headers, text => text.Contains("Captured")); Assert.Contains(headers, text => text.Contains("Local"));
        Assert.Contains(items, text => text.Contains("~r700")); Assert.DoesNotContain(items, text => text.Contains("~r300"));
        headers.Clear(); items.Clear(); session.Alliances[2 * 9 + 1] = 0; session.PriestState.Priests.GetOwnerState()[2] = 0;
        session.Sp.Set(1, BitConverter.SingleToUInt32Bits(1000));
        Assert.NotEqual(0u, session.OpenSessionPlayerMenu(202, [], new byte[4800], identity, state, hooks));
        Assert.Contains(headers, text => text.Contains("Alive")); Assert.Contains(headers, text => text.Contains("nobody"));
        Assert.DoesNotContain(items, text => text.Contains("~r700"));
        Assert.Equal("asksend(2)", System.Text.Encoding.Latin1.GetString(state.SendMission.AsSpan(0, 10)));
    }
}
