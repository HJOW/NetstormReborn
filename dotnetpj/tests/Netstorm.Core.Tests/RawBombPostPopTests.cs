using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원문432행의 접두/난수·공통 깊이와 같은 Native Host의 실제 예약을 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>세 효과의 초기 예약·가상 표 캡처/선택 실패와 실제 단일 공통 후처리다.</summary>
public sealed class RawBombPostPopTests
{
    /// <summary>원문 관측 계열 순서의 실제 가상 표다.</summary>
    private static readonly uint[] Tables = [0x502c38, 0x502cf0, 0x502db0];
    /// <summary>실제 세 효과의 자산 TYPE다.</summary>
    private static readonly int[] Types = [174, 176, 177];
    /// <summary>원문 unsignedDWORD를 읽는다.</summary>
    private static uint N(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>현재 슬롯의 지정 DWORD만 바꾼다.</summary>
    private static void Put(Span<byte> raw, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value);
    /// <summary>사본 없는 원문7열을 입력/관측 그대로 읽는다.</summary>
    private static IEnumerable<string[]> Rows() => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-postpop-x86.tsv")).Where(line => line.Length > 0 && line[0] != '#').Select(line => line.Split('\t'));
    /// <summary>두 원문 정밀도가 같은432행의 효과/난수와 깊이1→0·전체 슬롯 보존을 대조한다.</summary>
    [Fact]
    public void Native432PrefixesMatchThroughRealVirtualDispatcher()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var state = new RawPostPopState { Suppressed = true }; var common = new RawPostPop(pool, types, state); var random = new GameRandom(); int count = 0;
        // 원문 접두 뒤 억제된 실제 공통 부모가 깊이를 한 번만 줄이는지 검사한다.
        foreach (string[] row in Rows())
        {
            Assert.Equal(7, row.Length); uint kind = N(row[0]), flags = N(row[1]); random.SetState(N(row[4])); List<string> events = [];
            var hooks = new BombPostPopHooks { HasRegular = (sid, ev) => { events.Add($"find:{sid}:{ev}"); return N(row[2]) != 0; }, ReserveRegular = () => { events.Add("alloc:40"); return N(row[3]) != 0; }, AddRegular = (sid, ev, delay) => events.Add($"regular:{ev}:{sid}:{BitConverter.SingleToUInt32Bits(delay)}") };
            var body = new RawBombPostPop(pool, random, hooks); common.SetBombPostPop(body); Span<byte> raw = pool.RawSlot(50); raw.Clear(); Put(raw, 0, Tables[kind]); raw[10] = 0; raw[11] = 9; state.Depth = 1; byte[] before = raw.ToArray();
            Assert.True(common.HandlesDerived(50)); common.PostPopVirtual(50, flags); Assert.Equal(0u, state.Depth); Assert.Equal(before, pool.Slot(50).ToArray()); events.Add($"base:50:{flags}");
            Assert.Equal(row[5], string.Join('|', events)); Assert.Equal(N(row[6]), random.State()); common.SetBombPostPop(null); count++;
        }
        Assert.Equal(432, count);
    }
    /// <summary>미도달/확보 실패는 난수를 쓰지 않고 Add 누락은 앞선 소비를 보존하며 최초VT는 고정한다.</summary>
    [Fact]
    public void LazyFailuresAndSavedVtablePreserveOriginalOrder()
    {
        var pool = new RawSidPool(24000); Put(pool.RawSlot(50), 0, Tables[0]); var random = new GameRandom(55); var empty = new RawBombPostPop(pool, random, new()); empty.Prefix(50, 0); Assert.Equal(55u, random.State()); Assert.Throws<InvalidOperationException>(() => empty.Prefix(50, 1));
        var hooks = new BombPostPopHooks { HasRegular = (_, _) => false, ReserveRegular = () => false }; new RawBombPostPop(pool, random, hooks).Prefix(50, 1); Assert.Equal(55u, random.State());
        hooks.ReserveRegular = () => true; Put(pool.RawSlot(50), 0, Tables[1]); Assert.Throws<InvalidOperationException>(() => new RawBombPostPop(pool, random, hooks).Prefix(50, 1)); Assert.NotEqual(55u, random.State());
        uint payload = 0; hooks.HasRegular = (_, _) => { Put(pool.RawSlot(50), 0, Tables[2]); return false; }; hooks.AddRegular = (_, _, delay) => payload = BitConverter.SingleToUInt32Bits(delay); Put(pool.RawSlot(50), 0, Tables[0]); random.SetState(55);
        var body = new RawBombPostPop(pool, random, hooks); Assert.Same(pool, body.Pool); body.Prefix(50, 1); Assert.Equal(0x3d4ccccdu, payload); Assert.Equal(55u, random.State()); Assert.Equal(Tables[2], BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(50)));
        Put(pool.RawSlot(50), 0, 0); Assert.False(body.Handles(50)); Assert.Throws<InvalidOperationException>(() => body.Prefix(50, 0));
    }
    /// <summary>다른 풀 등록을 거부하고 호출 중 대여 반납 뒤에도 선택한 접두와 공통 부모를 마친다.</summary>
    [Fact]
    public void SamePoolAndSelectedBodyLifetimeStayExplicit()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var state = new RawPostPopState { Suppressed = true, Depth = 1 }; var common = new RawPostPop(pool, types, state); var random = new GameRandom(55); Put(pool.RawSlot(50), 0, Tables[0]);
        Assert.Throws<ArgumentException>(() => common.SetBombPostPop(new(new RawSidPool(24000), random, new()))); int added = 0;
        var body = new RawBombPostPop(pool, random, new() { HasRegular = (_, _) => { common.ReleaseRuntimeBindings(); return false; }, ReserveRegular = () => true, AddRegular = (_, _, _) => added++ }); common.SetBombPostPop(body);
        common.PostPopVirtual(50, 1); Assert.Equal(1, added); Assert.Equal(0u, state.Depth); Assert.False(common.HandlesBomb(50)); Assert.Equal(55u, random.State());
    }
    /// <summary>실제 생성자/빈 프레임의 현재188TYPE를 갖는 Native 저장소다.</summary>
    private static RawSurfaceStorage Storage(bool native = true)
    {
        var types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(i), Flags1 = OriginalTypeRecord.HasHitPoints, MaxHitPoints = 1001, FootX = 1, FootY = 1 }).ToArray(); var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); var shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, types, frames, shapes);
        if (native) storage.BindTransmissionDevices(new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } }); return storage;
    }
    /// <summary>예약 이외의 큰 장치는 이 검사에서 선택되면 실패하며 같은 실제 게임 난수만 제공한다.</summary>
    private static RawSurfaceResourceDevices Devices(Func<GameRandom> random) => new()
    {
        Random = random, CarrierCheck = _ => throw new InvalidOperationException("접두의 뜻밖 운반체 검사"), DamageableRegular = (_, _, _, _) => throw new InvalidOperationException("접두의 뜻밖 전투 프레임"), StartConstruction = _ => throw new InvalidOperationException("접두의 뜻밖 건설"), Destroy = (_, _) => throw new InvalidOperationException("접두의 뜻밖 삭제"), GeyserRegistration = (_, _) => throw new InvalidOperationException("접두의 뜻밖 간헐천 등록"),
    };
    /// <summary>Native 세 효과는 같은 실제 Host/시계·공유 난수로 예약하며 중복을 만들지 않는다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void NativeStorageUsesRealHostAndSingleCommonDepth(int kind)
    {
        var storage = Storage(); var random = new GameRandom(55); int reads = 0; storage.BindResourceDevices(Devices(() => { reads++; return random; })); int sid = storage.FactoryExecutor().Create((uint)Types[kind]); Assert.Equal(Tables[kind], BinaryPrimitives.ReadUInt32LittleEndian(storage.Pool.Slot(sid)));
        var host = storage.Processes().Host(); storage.Processes().State().Now = 123.5; var common = storage.PostPopExecutor(); storage.PostPopState.Suppressed = true;
        // 실제 Native 분배 관문을 명시 설치하고 억제된 공통 장부 밖의 큰 장치는 요구하지 않는다.
        common.BindDefaultPatchDevices(new() { AiNotice = (_, _, _) => throw new InvalidOperationException("억제된 공통 통지"), LocalOwner = () => 0, RecheckSelection = () => throw new InvalidOperationException("억제된 공통 선택") });
        string[] row = Rows().Single(row => N(row[0]) == kind && N(row[1]) == 1 && N(row[2]) == 0 && N(row[3]) == 1 && N(row[4]) == 55); uint delayBits = N(row[5].Split('|').Single(text => text.StartsWith("regular:")).Split(':')[3]);
        try
        {
            storage.PostPopState.Depth = 1; common.PostPopVirtual(sid, 1); var regular = Assert.IsType<RegularProcess>(host.FindEvent(sid, 1)); Assert.Equal(delayBits, BitConverter.SingleToUInt32Bits(regular.Payload())); Assert.Equal(N(row[6]), random.State()); Assert.Equal(123.5, regular.Time()); Assert.Equal(0u, regular.Count()); Assert.Equal(0u, storage.PostPopState.Depth); Assert.Equal(1, storage.Processes().Kernel().Size());
            var body = storage.BombPostPop(); Assert.Same(body, storage.BombPostPop()); Assert.Same(storage.Pool, body.Pool); Assert.Equal(1, reads); byte[] before = storage.Pool.Slot(sid).ToArray(); uint seed = random.State();
            storage.PostPopState.Depth = 1; common.PostPopVirtual(sid, 1); Assert.Same(regular, host.FindEvent(sid, 1)); Assert.Equal(before, storage.Pool.Slot(sid).ToArray()); Assert.Equal(seed, random.State()); Assert.Equal(0u, storage.PostPopState.Depth); Assert.Equal(1, storage.Processes().Kernel().Size());
            common.ReleaseRuntimeBindings(); using (storage.AcquirePrepared()) Assert.Same(body, storage.BombPostPop()); Assert.Same(body, storage.BombPostPop()); Assert.Equal(1, reads);
        }
        finally { storage.Processes().Kernel().DrainOwnedForShutdown(); }
    }
    /// <summary>Native/같은 게임 난수 누락은 빈 객체를 만들지 않고 getter 위치에서 실패한다.</summary>
    [Fact]
    public void NativeGetterRequiresExplicitTransmissionAndRandom()
    {
        Assert.Throws<InvalidOperationException>(() => Storage(false).BombPostPop()); var storage = Storage(); Assert.Throws<InvalidOperationException>(() => storage.BombPostPop()); var random = new GameRandom(55); storage.BindResourceDevices(Devices(() => random)); Assert.Same(storage.BombPostPop(), storage.BombPostPop()); Assert.Equal(55u, random.State());
    }
}
