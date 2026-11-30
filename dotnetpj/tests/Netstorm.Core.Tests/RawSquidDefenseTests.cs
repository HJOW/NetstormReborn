using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 두 PE의48개 직접 반환과 실제 Factory/current-vtable 분배를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>기본 방어만 false로 처리하고 다른 파생을 엄격히 남기는 계약이다.</summary>
public sealed class RawSquidDefenseTests
{
    /// <summary>각 판본의 실제24행/PATCH50·CD36BYTE와 관리 물리50BYTE 불변을 각각 대조한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void Native24PerEditionIgnoreArgumentsAndPreserveRaw(OriginalEdition edition)
    {
        var pool = new RawSidPool(24000, edition: edition); int count = 0;
        // PE가 남긴 padding 패턴도 실제 전체 슬롯으로 비교한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "squiddefense-x86.tsv")).Where(line => line.Length > 0 && line[0] != '#'))
        {
            string[] row = line.Split('\t'); if ((row[0] == "originals") != (edition == OriginalEdition.Patch1078)) continue; int sid = int.Parse(row[1]), attacker = int.Parse(row[2]); Span<byte> raw = pool.RawSlot(sid);
            // 원문 실행이 보존한 입력 패턴을 같은50BYTE에 설치한다.
            for (int index = 0; index < raw.Length; index++) raw[index] = unchecked((byte)(index * 11 + sid));
            byte[] before = raw.ToArray(); int nativeBytes = edition == OriginalEdition.Patch1078 ? RawSidPool.Stride : RawSidPool.CdStride;
            Assert.Equal(nativeBytes * 2, row[4].Length); Assert.Equal(row[3] == "1", RawSquidDefense.Default(sid, attacker)); Assert.Equal(before, pool.Slot(sid).ToArray()); Assert.Equal(row[4], Convert.ToHexStringLower(pool.Slot(sid)[..nativeBytes])); count++;
        }
        Assert.Equal(24, count);
    }
    /// <summary>실제 판본별 생성자가 만든 현재 가상표를 기본 방어 몸체로 분배한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void ActualFactoryTablesUseOnlyVerifiedDefaultBody(OriginalEdition edition)
    {
        var pool = new RawSidPool(24000, edition: edition); var types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(edition, i) }).ToArray(); var factory = new RawSquidFactory(pool, types); uint address = edition == OriginalEdition.Patch1078 ? 0x43d9b0u : 0x4aed90u;
        uint[] tables = edition == OriginalEdition.Patch1078 ? [0x501dd0, 0x50b888, 0x50b9b8, 0x50f210, 0x509758] : [0x5058d8, 0x5014f8, 0x501120, 0x5003e0, 0x503b30]; int fallback = 0, last = 0;
        var original = new DamageableHitHooks { RejectDamage = (_, _) => { fallback++; return true; } }; var hooks = RawSquidDefense.MakeHooks(pool, tables.Select(table => new SquidDefenseEntry(table, address)).ToArray(), original);
        // 생성된 raw VT가 타입 이름에 의존하지 않고 같은 몸체를 선택하는지 확인한다.
        foreach (uint type in new uint[] { 71, 128, 158, 160 }) { last = factory.Create(type, SidAllocation.Client); Assert.False(hooks.RejectDamage!(last, 65535)); Assert.Equal(0, fallback); }
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(last), 0xdead1234); Assert.True(hooks.RejectDamage!(last, 60)); Assert.Equal(1, fallback); Assert.True(original.RejectDamage!(last, 60)); Assert.Equal(2, fallback);
    }
    /// <summary>기본 본체와 달리 실제 분배는 물리 SID/대응 표를 요구하고 다른 파생을 대신하지 않는다.</summary>
    [Fact]
    public void MissingEntriesAndOtherDerivedCannotBecomeDefaultSuccess()
    {
        var pool = new RawSidPool(24000); SquidDefenseEntry[] entries = [new(0x501dd0, 0x43d9b0)]; var hooks = RawSquidDefense.MakeHooks(pool, entries, new());
        Assert.Throws<ArgumentException>(() => RawSquidDefense.MakeHooks(pool, ReadOnlyMemory<SquidDefenseEntry>.Empty, new())); Assert.Throws<InvalidOperationException>(() => hooks.RejectDamage!(50, 0)); Assert.Throws<ArgumentOutOfRangeException>(() => hooks.RejectDamage!(0, 0)); Assert.Throws<ArgumentOutOfRangeException>(() => hooks.RejectDamage!(24000, 0));
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x501dd0); pool.RawSlot(50)[10] = 255; pool.RawSlot(50)[11] = 7; Assert.False(hooks.RejectDamage!(50, 65535)); Assert.False(RawSquidDefense.Default(-1, -1));
    }
    /// <summary>반환된 hook은 함수 값을 복사하되 현재 진입 표의 같은 저장소는 계속 빌린다.</summary>
    [Fact]
    public void CallbackCopyAndBorrowedCurrentEntriesStayDistinct()
    {
        var pool = new RawSidPool(24000); SquidDefenseEntry[] entries = [new(0x501dd0, 0x43d9b0)]; var original = new DamageableHitHooks { RejectDamage = (_, _) => true }; var hooked = RawSquidDefense.MakeHooks(pool, entries, original); original.RejectDamage = (_, _) => throw new IOException("교체된 원래 함수"); BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x501dd0);
        Assert.False(hooked.RejectDamage!(50, 0)); entries[0] = new(0x501dd0, 0x48ef70); Assert.True(hooked.RejectDamage!(50, 0));
    }
}
