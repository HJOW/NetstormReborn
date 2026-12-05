using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;

// 실제 풀·보상·TYPE 장치를 쓰는 재접속 63h 정리 검증을 같은 Game 정적 부모에 연결한다.
namespace Netstorm.Client.Tests;

/// <summary>일반 전투 재접속 정리의 실제 환급·가상 파괴 검증을 수행한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class NativeGeneralBattleReconnectTests
{
    /// <summary>188개 TYPE 표를 만든다.</summary>
    private static OriginalTypeRecord[] Types()
    {
        var types = new OriginalTypeRecord[OriginalConstructors.TypeCount];
        // 각 TYPE에 실제 비용 조회가 가능한 기본 값을 채운다.
        for (int index = 0; index < types.Length; index++)
        {
            types[index] = new OriginalTypeRecord
            {
                ConstructorAddress = OriginalConstructors.Address(index),
                Flags1 = OriginalTypeRecord.HasHitPoints,
                MaxHitPoints = 1001,
                FootX = 1,
                FootY = 1,
                Cost = 10f,
            };
        }

        return types;
    }

    /// <summary>실제 풀·보상 몸체를 만든다.</summary>
    private static (RawSidPool Pool, RawSquidReward Reward, RawSpStore Store, OriginalTypeRecord[] Loaded) Scene(
        OriginalTypeRecord[] types,
        OriginalTypeRecord[]? loaded = null)
    {
        var pool = new RawSidPool(HostSession.MissionPoolCapacity, true);
        var bookkeeping = new RawPostPopState();
        var state = new SquidRewardState();
        var store = new RawSpStore(new GameRandom(1), () => 1u);
        // 모든 소유자의 분산 SP를 0으로 준비한다.
        for (uint owner = 0; owner < 9; owner++)
        {
            store.Set(owner, BitConverter.SingleToUInt32Bits(0f));
        }

        var reward = new RawSquidReward(pool, types, bookkeeping, state, store);
        reward.BindCurrentTypes(types);
        OriginalTypeRecord[] loadedCosts = loaded ?? types;
        reward.BindLoadedCosts(loadedCosts);
        return (pool, reward, store, loadedCosts);
    }

    /// <summary>할당 슬롯에 타입·상태·추가를 쓴다.</summary>
    private static void Plant(RawSidPool pool, int sid, uint type, byte state, byte extra)
    {
        Span<byte> raw = pool.AllocatedBytes(sid);
        raw.Clear();
        raw[10] = (byte)type;
        raw[11] = state;
        raw[40] = extra;
    }

    /// <summary>용량이 15000보다 작으면 원문 물리 누락으로 거부한다.</summary>
    [Fact]
    public void SmallPoolThrowsMissingPatchClients()
    {
        var pool = new RawSidPool(HostSession.MissionPoolCapacity, true);
        // 생성자 최소 용량이 23003이므로 리플렉션으로만 15000 미만 용량을 재현한다.
        typeof(RawSidPool).GetProperty("Capacity")!.SetValue(pool, 14000);
        var types = Types();
        var (_, reward, _, _) = Scene(types);
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ClientHostGame.RunNativeGeneralBattleReconnectCleanup(pool, types, reward, _ => 0u, (_, _) => { }, () => 1u));
        Assert.Contains("PATCH", ex.Message);
    }

    /// <summary>고정 5..14999 순회와 free·낮은 타입·미지급 건너뜀을 확인한다.</summary>
    [Fact]
    public void FixedRangeFiltersAndRefundsValidSlot()
    {
        var types = Types();
        types[70].Cost = 500f;
        var loaded = Types();
        loaded[70].Cost = 500f;
        var (pool, reward, store, _) = Scene(types, loaded);
        // 유효 슬롯 3개를 확보한다. 5·6·7 순서다.
        int first = pool.Allocate(SidAllocation.Client);
        int second = pool.Allocate(SidAllocation.Client);
        int third = pool.Allocate(SidAllocation.Client);
        Assert.Equal(5, first);
        Assert.Equal(6, second);
        Assert.Equal(7, third);
        // 두 번째 슬롯은 낮은 타입으로, 세 번째는 미지급으로 둔다.
        Plant(pool, second, 69, 0, 1);
        Plant(pool, third, 70, 0, 0);
        // 첫 슬롯은 유효하다.
        Plant(pool, first, 70, 0, 1);
        var destroyed = new List<int>();
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(
            pool, types, reward, _ => 0u, (sid, flags) => { destroyed.Add(sid); Assert.Equal(0u, flags); }, () => 1u);
        // 유효 5번만 환급·파괴된다.
        Assert.Equal([5], destroyed);
        Assert.Equal(BitConverter.SingleToUInt32Bits(500f), store.Get(1));
        // 낮은 타입·미지급은 SP에 영향을 주지 않는다.
        Assert.Equal(500f, BitConverter.UInt32BitsToSingle(store.Get(1)));
    }

    /// <summary>공장 타입은 가상 개수가 있으면 파괴를 건너뛴다.</summary>
    [Fact]
    public void FactoryWithLevelSkipsDestroyButRefunds()
    {
        var types = Types();
        types[80].Flags2 = 0x4000;
        types[80].Cost = 300f;
        var loaded = Types();
        loaded[80].Flags2 = 0x4000;
        loaded[80].Cost = 300f;
        var (pool, reward, store, _) = Scene(types, loaded);
        int keep = pool.Allocate(SidAllocation.Client);
        int drop = pool.Allocate(SidAllocation.Client);
        Plant(pool, keep, 80, 0, 0x09);
        Plant(pool, drop, 80, 0, 0x09);
        var destroyed = new List<int>();
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(
            pool, types, reward,
            sid => sid == (uint)keep ? 2u : 0u,
            (sid, _) => destroyed.Add(sid),
            () => 2u);
        // 두 슬롯 모두 환급되므로 600이 쌓이고 파괴는 0인 쪽만 된다.
        Assert.Equal([drop], destroyed);
        Assert.Equal(BitConverter.SingleToUInt32Bits(600f), store.Get(2));
    }

    /// <summary>최초 비용표와 현재 TYPE 표를 혼동하지 않는다.</summary>
    [Fact]
    public void LoadedCostsWinOverCurrentTypes()
    {
        var types = Types();
        types[70].Cost = 2000f;
        var loaded = Types();
        loaded[70].Cost = 1000f;
        var (pool, reward, store, _) = Scene(types, loaded);
        int sid = pool.Allocate(SidAllocation.Client);
        Plant(pool, sid, 70, 0, 1);
        var destroyed = new List<int>();
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(
            pool, types, reward, _ => 0u, (id, _) => destroyed.Add(id), () => 1u);
        Assert.Equal([sid], destroyed);
        // 현재 2000이 아니라 최초 1000이 환급된다.
        Assert.Equal(BitConverter.SingleToUInt32Bits(1000f), store.Get(1));
    }

    /// <summary>비용을 먼저 구하고 owner를 읽으며 AddSp 뒤 현재 값을 재조회한다.</summary>
    [Fact]
    public void CostBeforeOwnerAndRereadsAfterAddSp()
    {
        var types = Types();
        types[70].Cost = 100f;
        types[71].Cost = 900f;
        var loaded = Types();
        loaded[70].Cost = 100f;
        loaded[71].Cost = 900f;
        var (pool, reward, store, _) = Scene(types, loaded);
        int sid = pool.Allocate(SidAllocation.Client);
        Plant(pool, sid, 70, 0, 1);
        // 현재 owner를 반환하면서 슬롯 타입을 71로 바꿔 비용 선행과 재조회를 관측한다.
        uint Owner()
        {
            Span<byte> raw = pool.AllocatedBytes(sid);
            raw[10] = 71;
            return 1u;
        }

        var destroyed = new List<int>();
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(
            pool, types, reward, _ => 0u, (id, _) => destroyed.Add(id), Owner);
        Assert.Equal([sid], destroyed);
        // 비용은 변경 전 70의 100이 환급된다.
        Assert.Equal(BitConverter.SingleToUInt32Bits(100f), store.Get(1));
        // 재조회된 현재 타입은 71이다.
        Assert.Equal(71, pool.Slot(sid)[10]);
    }

    /// <summary>일반 VirtualCount 대체 경로를 호출하지 않는다.</summary>
    [Fact]
    public void DoesNotUseRewardVirtualCountFallback()
    {
        var types = Types();
        types[70].Cost = 50f;
        types[70].Flags2 = 0x4000;
        var loaded = Types();
        loaded[70].Cost = 50f;
        var pool = new RawSidPool(HostSession.MissionPoolCapacity, true);
        var bookkeeping = new RawPostPopState();
        var state = new SquidRewardState();
        var store = new RawSpStore(new GameRandom(3), () => 3u);
        // 모든 소유자의 분산 SP를 0으로 준비한다.
        for (uint owner = 0; owner < 9; owner++)
        {
            store.Set(owner, BitConverter.SingleToUInt32Bits(0f));
        }

        var reward = new RawSquidReward(pool, types, bookkeeping, state, store, new SquidRewardHooks
        {
            VirtualCount = _ => throw new InvalidOperationException("대체 경로 호출 금지"),
        });
        reward.BindCurrentTypes(types);
        reward.BindLoadedCosts(loaded);
        int sid = pool.Allocate(SidAllocation.Client);
        Plant(pool, sid, 70, 0, 9);
        var destroyed = new List<int>();
        // 공장 조건이 아니면 level을 묻지 않아도 되지만 공장 조건에서도 명시 level만 쓴다.
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(
            pool, types, reward, _ => 0u, (id, _) => destroyed.Add(id), () => 1u);
        Assert.Equal([sid], destroyed);
        Assert.Equal(BitConverter.SingleToUInt32Bits(50f), store.Get(1));
    }

    /// <summary>실제 SP 갱신 콜백이 슬롯을 바꿔도 갱신 후 TYPE과 공장 조건을 다시 읽는다.</summary>
    [Fact]
    public void RefreshCallbackChangesFactoryDecision()
    {
        var types = Types();
        types[70].Cost = 100f;
        types[71].Flags2 = 0x4000;
        var pool = new RawSidPool(HostSession.MissionPoolCapacity, true);
        var store = new RawSpStore(new GameRandom(1), () => 1u);
        store.Set(1, BitConverter.SingleToUInt32Bits(0f));
        int sid = pool.Allocate(SidAllocation.Client);
        Plant(pool, sid, 70, 0, 1);
        var reward = new RawSquidReward(pool, types, new RawPostPopState(), new SquidRewardState(), store, new SquidRewardHooks
        {
            RefreshSp = () => { Span<byte> raw = pool.AllocatedBytes(sid); raw[10] = 71; raw[40] = 9; },
        });
        reward.BindCurrentTypes(types);
        reward.BindLoadedCosts(types);
        var levels = new List<uint>();
        var destroyed = new List<int>();
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(pool, types, reward,
            number => { levels.Add(number); return 1; }, (number, _) => destroyed.Add(number), () => 1);
        Assert.Equal([(uint)sid], levels);
        Assert.Empty(destroyed);
        Assert.Equal(100f, BitConverter.UInt32BitsToSingle(store.Get(1)));
    }

    /// <summary>파괴 콜백이 실패하면 선행 환급과 파괴만 유지하고 다음 슬롯은 처리하지 않는다.</summary>
    [Fact]
    public void DestroyFailurePreservesCompletedPrefix()
    {
        var types = Types();
        types[70].Cost = 100f;
        var (pool, reward, store, _) = Scene(types);
        int first = pool.Allocate(SidAllocation.Client);
        int second = pool.Allocate(SidAllocation.Client);
        int third = pool.Allocate(SidAllocation.Client);
        Plant(pool, first, 70, 0, 1);
        Plant(pool, second, 70, 0, 1);
        Plant(pool, third, 70, 0, 1);
        var calls = new List<int>();
        Assert.Throws<IOException>(() => ClientHostGame.RunNativeGeneralBattleReconnectCleanup(pool, types, reward,
            _ => 0, (sid, _) => { calls.Add(sid); if (sid == second) throw new IOException("파괴 실패"); }, () => 1));
        Assert.Equal([first, second], calls);
        Assert.Equal(200f, BitConverter.UInt32BitsToSingle(store.Get(1)));
    }

    /// <summary>SP 갱신에서 재진입하면 중첩 순회의 변경을 바깥 순회가 현재 슬롯에서 읽는다.</summary>
    [Fact]
    public void RefreshCallbackReentersWithCurrentSlots()
    {
        var types = Types();
        types[70].Cost = 100f;
        var pool = new RawSidPool(HostSession.MissionPoolCapacity, true);
        var store = new RawSpStore(new GameRandom(1), () => 1u);
        store.Set(1, BitConverter.SingleToUInt32Bits(0f));
        int first = pool.Allocate(SidAllocation.Client);
        int second = pool.Allocate(SidAllocation.Client);
        Plant(pool, first, 70, 0, 1);
        Plant(pool, second, 70, 0, 1);
        var calls = new List<int>();
        RawSquidReward? reward = null;
        bool entered = false;
        var hooks = new SquidRewardHooks
        {
            RefreshSp = () =>
            {
                if (entered) return;
                entered = true;
                pool.AllocatedBytes(first)[40] = 0;
                ClientHostGame.RunNativeGeneralBattleReconnectCleanup(pool, types, reward!, _ => 0,
                    (sid, _) => { calls.Add(sid); pool.AllocatedBytes(sid)[40] = 0; }, () => 1);
            },
        };
        reward = new RawSquidReward(pool, types, new RawPostPopState(), new SquidRewardState(), store, hooks);
        reward.BindCurrentTypes(types);
        reward.BindLoadedCosts(types);
        ClientHostGame.RunNativeGeneralBattleReconnectCleanup(pool, types, reward, _ => 0, (sid, _) => calls.Add(sid), () => 1);
        Assert.Equal([second, first], calls);
        Assert.Equal(200f, BitConverter.UInt32BitsToSingle(store.Get(1)));
    }

    /// <summary>실제 63h 수신에서 정리·환급·파괴가 같은 기록으로 이어진다.</summary>
    [Fact]
    public void ReconnectPacketRunsCleanupWithCurrentRecords()
    {
        var types = Types();
        types[70].Cost = 250f;
        var loaded = Types();
        loaded[70].Cost = 250f;
        var (pool, reward, store, _) = Scene(types, loaded);
        int sid = pool.Allocate(SidAllocation.Client);
        Plant(pool, sid, 70, 0, 1);
        byte[] players = new byte[1620];
        // 실제 참가자 레코드의 지정 위치에 DWORD 값을 기록한다.
        void Put(int at, uint value) => System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(at, 4), value);
        Put(180 + 0x2c, 1);
        Put(180 + 0x50, 3);
        var participation = new RawPlayerParticipation(OriginalEdition.Patch1078, players, new uint[81], new byte[9], new(), new()
        {
            AssignConnection = (_, _) => { },
            RejectLogin = _ => { },
            Disconnect = _ => { },
        });
        var globals = new MissionLoginGlobals
        {
            Server = () => true,
            Boss = () => true,
            Simulconnect = () => false,
            MissionWorld = () => false,
            MissionPost = () => false,
            Metamap = () => false,
            Player = new PlayerWorldState { BattleOwner = 1, TemplateOwner = 1 },
            MySubscriber = () => 1,
            BattleOptions = new byte[87],
            ZoneAddress = new byte[6],
            CachedCoreData = new byte[10],
        };
        var destroyed = new List<int>();
        var trace = new List<string>();
        var login = new RawMissionLogin<PacketConnection>(
            players, participation, globals, new()
            {
                Disconnect = _ => { },
                Send = (_, _) => { },
                Broadcast = _ => { },
                PendingReply = (_, _) => { },
                Flush = () => { },
                WallSeconds = () => 1.0,
                Clock = () => 1u,
                SpBits = _ => BitConverter.SingleToUInt32Bits(0f),
                ApplyOptions = _ => { },
                ClearTypes = () => { },
                SendPlayer = (_, _) => { },
                SendFortMetadata = _ => { },
                SendFort = (_, _, _) => { },
                SendSettings = _ => { },
                RestoreCoreData = _ => { },
                SetSp = (_, _) => { },
                MakeBattleIsland = _ => { },
                SynchronizePeer = _ => { },
                // 실제 정적 부모를 63h 수신에 연결한다.
                CleanupReconnectClients = () => ClientHostGame.RunNativeGeneralBattleReconnectCleanup(
                    pool, types, reward, _ => 0u, (id, flags) => { destroyed.Add(id); Assert.Equal(0u, flags); }, () => globals.Player.BattleOwner),
                CheckingAssertions = () => false,
                Log = trace.Add,
            });
        // 구독자 1의 재접속 63h 8바이트를 보낸다.
        byte[] packet = [1, 0x63, 8, 0, 1, 0, 0, 0];
        login.ReceiveReconnect(-2, packet);
        Assert.Equal([sid], destroyed);
        Assert.Equal(BitConverter.SingleToUInt32Bits(250f), store.Get(1));
        Assert.Contains(trace, item => item.StartsWith("Reconnecting"));
    }
}
