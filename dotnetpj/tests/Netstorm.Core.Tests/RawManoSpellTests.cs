using System.Buffers.Binary;
using Netstorm.Core.Original;

// CPP 본체의 현재 읽기/가상 호출 순서와 공통 원주 함수의 고정 경계를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>세 직접 소환 자격의 항상false·부분 실패·현재 자료 재조회 계약이다.</summary>
public sealed class RawManoSpellTests
{
    /// <summary>원문 계열 순서의 세 가상 표다.</summary>
    private static readonly uint[] Tables = [0x5026a0, 0x502778, 0x502840];
    /// <summary>명시 입력의 새 객체 가상 표다.</summary>
    private const uint InitialTable = 0x11010000;
    /// <summary>소유권 효과가 바꾼 현재 가상 표다.</summary>
    private const uint ChangedTable = 0x11010200;
    /// <summary>명시 물리 DWORD/WORD만 기록한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>게임 규칙을 대신 계산하지 않는 외부 장치/원문 물리 입력이다.</summary>
    private sealed class Scene
    {
        /// <summary>시전자50/운반체60/생성물70부터가 공유하는 실제 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>제품이 빌리는 현재188TYPE signed 생성 개수다.</summary>
        public int[] Counts { get; } = new int[188];
        /// <summary>최초 관문에서 읽는 실제 현재 서버 입력이다.</summary>
        public bool Server { get; set; } = true;
        /// <summary>현재 선택 역할이며 제품이 한 번만 읽어야 한다.</summary>
        public uint Spell { get; set; } = 175;
        /// <summary>매 생성 직전 읽는 현재 플라이어 역할이다.</summary>
        public uint Flyer { get; set; } = 146;
        /// <summary>원문 경계 호출 순서/인자의 관측이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>독립 공장이 돌려준 새 객체 개수다.</summary>
        public int Created { get; private set; }
        /// <summary>명시 계열/owner/QA와 생성 개수만 공급한다.</summary>
        public Scene(int variant = 0)
        {
            Pool.RawSlot(50).Clear(); Pool.RawSlot(60).Clear(); Put(Pool.RawSlot(50), 0, Tables[variant]); Put(Pool.RawSlot(50), 12, 0x1234003c, 4); Pool.RawSlot(60)[34] = 3; Pool.RawSlot(60)[11] = 3; Pool.RawSlot(60)[40] = 1; Counts[175] = 2;
        }
        /// <summary>생성/소유권/헤더/중심/Pop의 명시 외부 효과만 공급한다.</summary>
        public ManoSpellHooks Hooks() => new()
        {
            WallSeconds = () => { Events.Add("clock"); return double.NaN; },
            SpellType = level => { Events.Add($"spell:{level}"); return Spell; },
            FlyerType = () => { Events.Add($"flyer:{Flyer}"); return Flyer; },
            Create = (kind, flags) => { Events.Add($"create:{kind}:{flags}"); int sid = 70 + Created++; Pool.RawSlot(sid).Clear(); Put(Pool.RawSlot(sid), 0, InitialTable); Put(Pool.RawSlot(sid), 36, 0xdeadbeef); return sid; },
            Owner = (sid, table, owner) => { Assert.Equal(InitialTable, table); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)[36..])); Events.Add($"owner:{sid}:{owner}"); Pool.RawSlot(sid)[34] = owner; Put(Pool.RawSlot(sid), 0, ChangedTable); Pool.RawSlot(sid)[40] = 1; },
            Header = (sid, abstractBit, inlined) => { Events.Add($"header:{sid}:{abstractBit}:{(inlined ? 1 : 0)}"); return (30, 5); },
            Center = sid => { Events.Add($"center:{sid}"); return (10, 20); },
            Pop = (sid, table, x, y, flags) => { Assert.Equal(ChangedTable, table); Assert.Equal(0u, flags); Events.Add($"pop:{sid}:{x}:{y}"); },
        };
        /// <summary>같은 현재 풀/한도와 장치를 빌리는 본체다.</summary>
        public RawManoSpell Body(ManoSpellHooks hooks) => new(Pool, () => Server, Counts, hooks);
    }
    /// <summary>세 계열이 dead/추상 운반체도 QA로 처리하며 프레임0·현재 표/소유자·원주를 사용한다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ThreeVariantsSummonBeforeReturningFalse(int variant)
    {
        var scene = new Scene(variant); var body = scene.Body(scene.Hooks()); Assert.Same(scene.Pool, body.Pool); Assert.False(body.MayTarget(50, 60));
        Assert.Equal(new[] { "clock", $"spell:{variant}", "flyer:146", "create:146:0", "owner:70:3", $"header:70:1:{(variant == 0 ? 0 : 1)}", "center:60", "pop:70:9:46", "flyer:146", "create:146:0", "owner:71:3", $"header:71:1:{(variant == 0 ? 0 : 1)}", "center:60", "pop:71:13:46" }, scene.Events);
        Assert.Equal(3, scene.Pool.Slot(70)[34]); Assert.Equal(3, scene.Pool.Slot(71)[34]); Assert.Equal(2, scene.Created);
    }
    /// <summary>서버/QA 자연 생략·음수 한도와 선택된 하위 누락의 실제 위치를 보존한다.</summary>
    [Fact]
    public void LazyGuardsAndSignedCountsKeepOriginalOrder()
    {
        var scene = new Scene(); var hooks = new ManoSpellHooks(); var body = scene.Body(hooks); scene.Server = false; Put(scene.Pool.RawSlot(50), 0, 0); Assert.False(body.MayTarget(50, 60)); scene.Server = true; Assert.False(body.MayTarget(50, 61)); Assert.Throws<ArgumentException>(() => body.MayTarget(50, 60));
        Put(scene.Pool.RawSlot(50), 0, Tables[0]); Assert.Throws<InvalidOperationException>(() => body.MayTarget(50, 60)); hooks.WallSeconds = () => { scene.Events.Add("clock"); return 123; }; hooks.SpellType = _ => { scene.Events.Add("spell"); return scene.Spell; };
        scene.Counts[175] = -1; Assert.False(body.MayTarget(50, 60)); Assert.Equal(new[] { "clock", "spell" }, scene.Events); scene.Events.Clear(); scene.Counts[175] = 1; bool flyerRead = false; hooks.FlyerType = () => { flyerRead = true; return 146; }; Assert.Throws<InvalidOperationException>(() => body.MayTarget(50, 60)); Assert.False(flyerRead); Assert.Equal(new[] { "clock", "spell" }, scene.Events);
        scene.Spell = 0x10000af; Assert.Throws<ArgumentOutOfRangeException>(() => body.MayTarget(50, 60)); Assert.Equal(0, scene.Created);
    }
    /// <summary>선택TYPE 고정·매 생성 flyer/현재 carrier owner·Pop 뒤 현재 한도 재조회를 유지한다.</summary>
    [Fact]
    public void FixedSpellAndCurrentRolesOwnersAndCountFollowEffects()
    {
        var scene = new Scene(); var hooks = scene.Hooks(); var owner = hooks.Owner; var pop = hooks.Pop;
        hooks.Owner = (sid, table, value) => { owner!(sid, table, value); scene.Pool.RawSlot(60)[34] = 7; scene.Server = false; scene.Flyer = 147; scene.Spell = 176; scene.Counts[176] = 0; };
        hooks.Pop = (sid, table, x, y, flags) => { pop!(sid, table, x, y, flags); if (sid == 71) scene.Counts[175] = -1; };
        Assert.False(scene.Body(hooks).MayTarget(50, 60)); Assert.Equal(2, scene.Created); Assert.Equal(1, scene.Events.Count(text => text.StartsWith("spell:"))); Assert.Contains("create:147:0", scene.Events); Assert.Contains("owner:71:7", scene.Events);
    }
    /// <summary>현재 중심 뒤 한도0 실패와 SHP signedWORD 높이를 실제 부분 효과와 확인한다.</summary>
    [Fact]
    public void CenterReentryAndSignedHeaderKeepTheirStoredBoundaries()
    {
        var scene = new Scene(); scene.Counts[175] = 1; var hooks = scene.Hooks(); hooks.Center = _ => { scene.Events.Add("center"); scene.Counts[175] = 0; return (10, 20); };
        Assert.Throws<ArgumentException>(() => scene.Body(hooks).MayTarget(50, 60)); Assert.Equal(1, scene.Created); Assert.Equal(3, scene.Pool.Slot(70)[34]); Assert.Equal("center", scene.Events[^1]); Assert.DoesNotContain(scene.Events, text => text.StartsWith("pop:"));
        scene = new(); scene.Counts[175] = 1; hooks = scene.Hooks(); hooks.Header = (_, _, _) => (short.MinValue, short.MaxValue); (float X, float Y)? point = null; hooks.Pop = (_, table, x, y, flags) => { Assert.Equal(ChangedTable, table); Assert.Equal(0u, flags); point = (x, y); };
        Assert.False(scene.Body(hooks).MayTarget(50, 60)); Assert.Equal((12f, -65514f), point!.Value);
    }
}
