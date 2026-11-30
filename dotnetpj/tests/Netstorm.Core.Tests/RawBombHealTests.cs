using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// CPP의 독립 HP/재진입 기대와 실제 Frame/Host·그라비테이션122입력을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 힐의 현재 HP/TYPE·배치 순서와 실제 버스트 정기 부착을 확인한다.</summary>
public sealed class RawBombHealTests
{
    /// <summary>명시 원문 DWORD를 현재 물리 슬롯에 쓴다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    /// <summary>현재 물리 DWORD를 해석 없이 읽는다.</summary>
    private static uint Read(RawSidPool pool, int sid, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(sid)[offset..]);
    /// <summary>같은 실제 풀/HP setter·Frame·Kernel/Host를 가진 독립 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 현재 물리 저장소다.</summary>
        public RawSidPool Pool { get; } = new(32768);
        /// <summary>같은 실제188TYPE다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 A 구간을 읽는 실제 프레임 표다.</summary>
        public RiftTypeFrames[] Frames { get; } = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        /// <summary>실제 후속 Regular를 소유하는 커널이다.</summary>
        public Kernel Kernel { get; } = new(512);
        /// <summary>부착 때 읽는 현재 실제 게임 시각이다.</summary>
        public SquidProcessState State { get; } = new() { Now = 44.25 };
        /// <summary>실제 Form/부모/예약을 만드는 공통 Host다.</summary>
        public SquidProcessHost Host { get; }
        /// <summary>원문 시전자 번호다.</summary>
        public int Parent { get; }
        /// <summary>원문 대상 번호다.</summary>
        public int Target { get; }
        /// <summary>실제 프레임 지정의 갱신 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>프레임 지정 안의 두 표시 갱신을 구별한다.</summary>
        public int Updates;
        /// <summary>힐 본체가 빌릴 명시 큰 하위 장치다.</summary>
        public BombHealHooks Hooks { get; }
        /// <summary>현재 원문 입력과 실제 Host만 준비하며 결과를 계산하지 않는다.</summary>
        public Scene()
        {
            Types[2].ConstructorAddress = OriginalConstructors.Address(OriginalEdition.Patch1078, 2);
            var destroy = new RawSquidDestroy(Pool, new RawUnpop(Pool, new(), new byte[65536]), Types); Host = new(Pool, Types, Kernel, destroy, State);
            Parent = Asset(116); Target = Asset(70); Types[70].Flags2 = 4;
            Hooks = new() { HasHitPoints = _ => false, FenceType = () => uint.MaxValue, Refresh = (_, _) => Trace.Add("R") };
        }
        /// <summary>실제 풀에서 독립 원문 자산 입력을 확보한다.</summary>
        public int Asset(byte kind)
        {
            int sid = Pool.Allocate(SidAllocation.Client); Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); raw[10] = kind; Put(raw, 0, 0x502c38); return sid;
        }
        /// <summary>현재 실제 표와 원문 두 갱신만 빌린 공통 프레임 지정기를 만든다.</summary>
        public SquidFrame Setter()
        {
            var setter = new SquidFrame(Pool, Types, new()
            {
                FrameSize = (_, _) => throw new InvalidOperationException("표면은 크기 조회 금지"),
                Unpop = (_, _) => throw new InvalidOperationException("같은0레벨은 재배치 금지"),
                Pop = (_, _, _, _) => throw new InvalidOperationException("같은0레벨은 재배치 금지"),
                Update = (_, flags) => { Assert.Equal(0u, flags); if (++Updates == 2) Trace.Add("S"); },
            });
            setter.BindCurrentTypes(Types); return setter;
        }
        /// <summary>단일 현재 몸체가 같은 실제 HP setter를 사용하게 한다.</summary>
        public RawBombHeal Body() => new(Pool, Types, Hooks);
    }

    /// <summary>자격의 전체 마스크와 QA 자연 반환·독립 PE로 확인한 signed 평균 경계7개를 유지한다.</summary>
    [Fact]
    public void EligibilityCarrierAndSignedWrappedAverageMatchOriginal()
    {
        var scene = new Scene(); var body = scene.Body(); scene.Pool.RawSlot(scene.Target)[11] = 3; scene.Pool.RawSlot(scene.Target)[34] = 255;
        scene.Types[70].Flags2 = uint.MaxValue; Assert.Equal(0x81574204u, body.MayTarget(scene.Target)); scene.Types[70].Flags2 = 0x200000; Assert.Equal(0u, body.MayTarget(scene.Target));
        scene.Types[70].Flags2 = 0x80000000; Assert.Equal(0x80000000u, body.MayTarget(scene.Target)); Assert.Same(scene.Pool, body.Pool);
        BinaryPrimitives.WriteUInt16LittleEndian(scene.Pool.RawSlot(scene.Parent)[12..], (ushort)scene.Target); scene.Pool.RawSlot(scene.Target)[10] = 255;
        new RawBombHeal(scene.Pool, scene.Types, new()).Apply(scene.Parent, scene.Target);
        BinaryPrimitives.WriteUInt16LittleEndian(scene.Pool.RawSlot(scene.Parent)[12..], 0); scene.Pool.RawSlot(scene.Target)[10] = 70; scene.Pool.RawSlot(scene.Target)[11] = 0; scene.Types[70].Flags2 = 4;
        int maximum = 0; scene.Hooks.HasHitPoints = _ => true; scene.Hooks.MaximumHitPoints = _ => maximum;
        (int Health, int Maximum, int Expected)[] cases = [(100, 301, 200), (-4, 1, -1), (-3, 0, -1), (0, 1, 0), (int.MaxValue, 1, -1073741824), (int.MinValue, -1, 1073741823), (int.MaxValue, int.MaxValue, -1)];
        // 32비트 합/0방향 절삭으로 동결된 독립 기대값만 비교한다.
        foreach (var row in cases) { Put(scene.Pool.RawSlot(scene.Target), 26, unchecked((uint)row.Health)); maximum = row.Maximum; body.Apply(scene.Parent, scene.Target); Assert.Equal(row.Expected, unchecked((int)Read(scene.Pool, scene.Target, 26))); }
    }
    /// <summary>최대 HP 조회 전 값 캡처와 선택 누락 뒤 선행 HP/상태 쓰기 보존을 확인한다.</summary>
    [Fact]
    public void HealthSnapshotAndMissingRefreshKeepReachedWrites()
    {
        var scene = new Scene(); Put(scene.Pool.RawSlot(scene.Target), 26, 101); scene.Hooks.HasHitPoints = _ => true;
        scene.Hooks.MaximumHitPoints = target => { Put(scene.Pool.RawSlot(target), 26, 9999); return 300; }; scene.Body().Apply(scene.Parent, scene.Target); Assert.Equal(200u, Read(scene.Pool, scene.Target, 26));
        scene.Pool.RawSlot(scene.Target)[40] = 0x30; Put(scene.Pool.RawSlot(scene.Target), 26, 100); scene.Hooks.MaximumHitPoints = _ => 300; scene.Hooks.Refresh = null;
        Assert.Throws<InvalidOperationException>(() => scene.Body().Apply(scene.Parent, scene.Target)); Assert.Equal(200u, Read(scene.Pool, scene.Target, 26)); Assert.Equal(0, scene.Pool.Slot(scene.Target)[40]);
        scene.Hooks.HasHitPoints = _ => false; scene.Hooks.Refresh = (_, _) => scene.Trace.Add("R"); scene.Pool.RawSlot(scene.Target)[40] = 0xff; Put(scene.Pool.RawSlot(scene.Target), 26, 0xabcdef12);
        scene.Body().Apply(scene.Parent, scene.Target); Assert.Equal(0xcf, scene.Pool.Slot(scene.Target)[40]); Assert.Equal(0xabcdef12u, Read(scene.Pool, scene.Target, 26));
    }
    /// <summary>펜스 뒤 현재 genus·해제 뒤 표와 생성 뒤 현재 TYPE/중심/새 표를 순서대로 읽는다.</summary>
    [Fact]
    public void CurrentFenceRepopAndCreatedBurstUseOriginalReadOrder()
    {
        var scene = new Scene(); scene.Hooks.FenceType = () => 70;
        scene.Hooks.Fence = target => { Assert.Equal(scene.Target, target); scene.Trace.Add("F"); scene.Types[70].Flags2 = 0x200004; Put(scene.Pool.RawSlot(target), 0, 0x11111111); };
        scene.Hooks.Unpop = (target, table, flags) => { Assert.Equal(0x11111111u, table); Assert.Equal(0u, flags); scene.Trace.Add("U"); Put(scene.Pool.RawSlot(target), 0, 0x22222222); };
        scene.Hooks.Repop = (_, table, flags) => { Assert.Equal(0x22222222u, table); Assert.Equal(0x40u, flags); scene.Trace.Add("P"); };
        scene.Body().Apply(scene.Parent, scene.Target); Assert.Equal("FUP", string.Concat(scene.Trace));
        var current = new Scene(); int created = current.Asset(177); uint burst = 176;
        current.Hooks.Refresh = (_, _) => { current.Trace.Add("R"); current.Types[70].Flags2 = 0; burst = 177; }; current.Hooks.BurstType = () => burst;
        current.Hooks.Create = (kind, flags) => { Assert.Equal(177u, kind); Assert.Equal(2u, flags); current.Trace.Add("C"); current.Pool.RawSlot(current.Target)[10] = 117; current.Types[117].FootX = 6; current.Types[117].FootY = 10; Put(current.Pool.RawSlot(current.Target), 14, BitConverter.SingleToUInt32Bits(30)); Put(current.Pool.RawSlot(current.Target), 18, BitConverter.SingleToUInt32Bits(50)); Put(current.Pool.RawSlot(created), 0, 0x12345678); return created; };
        current.Hooks.Pop = (sid, table, x, y, flags) => { Assert.Equal(created, sid); Assert.Equal(0x12345678u, table); Assert.Equal(27, x); Assert.Equal(45, y); Assert.Equal(0u, flags); current.Trace.Add("P"); };
        current.Body().Apply(current.Parent, current.Target); Assert.Equal("RCP", string.Concat(current.Trace));
    }
    /// <summary>공통 실제 프레임이 현재값+1로 진행하고 NaN payload 비트/종료 전 실제 Regular2 부착을 유지한다.</summary>
    [Fact]
    public void HealBurstAdvancesAndAttachesRealEventTwoBeforeDestroy()
    {
        var scene = new Scene(); int sid = scene.Asset(174); scene.Types[174].Flags2 = 4; scene.Frames[174] = new(Enumerable.Repeat(new RiftFrameCode(65, 65, 0, 0), 4)); Put(scene.Pool.RawSlot(sid), 36, 1);
        SquidFrame setter = scene.Setter(); float payload = BitConverter.UInt32BitsToSingle(0x7fc12345);
        float result = BombBurstRegular.Heal(scene.Pool, scene.Frames, setter, scene.Host, target => { Assert.Equal(sid, target); Assert.Equal(2u, Read(scene.Pool, sid, 36)); scene.Trace.Add("R"); }, null, sid, 0, payload);
        Assert.Equal(0x7fc12345u, BitConverter.SingleToUInt32Bits(result)); Assert.Equal("SR", string.Concat(scene.Trace)); bool destroyed = false;
        result = BombBurstRegular.Heal(scene.Pool, scene.Frames, setter, scene.Host, null, (target, flags) =>
        {
            Assert.Equal(sid, target); Assert.Equal(0x100048u, flags); RegularProcess next = Assert.IsType<RegularProcess>(scene.Host.FindEvent(sid, 2));
            Assert.Equal(.05f, next.Payload()); Assert.Equal(0u, next.Count()); Assert.Equal(scene.State.Now, next.Time()); destroyed = true;
        }, sid, 3, .25f);
        Assert.Equal(-1f, result); Assert.True(destroyed); scene.Kernel.DrainOwnedForShutdown();
    }
    /// <summary>독립 PE122입력의 signed 횟수/감김·역방향·0프레임 종료와 NaN 반환을 실제 Host에 대조한다.</summary>
    [Fact]
    public void GravityRegularMatchesNative122InputsAndActualHostAttach()
    {
        var scene = new Scene(); scene.Types[174].Flags2 = 4; int rows = 0;
        // 동결 원문7열의 실제 출력만 비교한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-gravity-regular-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(7, row.Length); uint[] a = row.Take(6).Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            int sid = scene.Asset(174); Put(scene.Pool.RawSlot(sid), 36, a[2]); scene.Frames[174] = new(Enumerable.Repeat(new RiftFrameCode(65, 65, 0, 0), (int)a[0])); scene.Trace.Clear(); scene.Updates = 0; SquidFrame setter = scene.Setter();
            float result = BombBurstRegular.Gravity(scene.Pool, scene.Frames, setter, scene.Host,
                target => { Assert.Equal(sid, target); Assert.Equal(2, scene.Updates); scene.Trace.Add("R"); },
                (target, flags) => { Assert.Equal(sid, target); Assert.Equal(0x100048u, flags); RegularProcess next = Assert.IsType<RegularProcess>(scene.Host.FindEvent(sid, 2)); Assert.Equal(.05f, next.Payload()); Assert.Equal(0u, next.Count()); scene.Trace.Add("ND"); }, sid, a[1], BitConverter.UInt32BitsToSingle(a[3]));
            Assert.Equal(a[4], Read(scene.Pool, sid, 36)); Assert.Equal(a[5], BitConverter.SingleToUInt32Bits(result)); Assert.Equal(row[6], string.Concat(scene.Trace)); rows++;
        }
        Assert.Equal(122, rows); scene.Kernel.DrainOwnedForShutdown();
    }
}
