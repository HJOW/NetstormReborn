using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 불꽃과 Streak 생성·색·등록·반납의 원문 관측을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원본 생성자의 모든 보존 필드와 부분 효과를 검사한다.</summary>
public sealed class RawFieryTailLifetimeTests
{
    /// <summary>원문 필드 순서를 호스트 구조체 배치와 무관하게 little endian으로 기록한다.</summary>
    private static string Fields(FieryTailFrameFields f, int allocated)
    {
        using var buffer = new MemoryStream(); using var writer = new BinaryWriter(buffer); RenderProcessFields r = f.Registration;
        writer.Write(r.Form); writer.Write(r.Parent); writer.Write(r.Left); writer.Write(r.Top); writer.Write(r.Right); writer.Write(r.Bottom); writer.Write(r.Slot); writer.Write(r.ZOrder);
        writer.Write(allocated); writer.Write(f.Total); writer.Write(f.LastTime); writer.Write(f.Elapsed); writer.Write(f.Delta); writer.Write(f.ScaledDelta); writer.Write(f.First ? 1 : 0); writer.Write(f.Palette);
        writer.Write(f.MaximumLife); writer.Write(f.PreviousX); writer.Write(f.PreviousY); writer.Write(f.Offset); return Convert.ToHexString(buffer.ToArray()).ToLowerInvariant();
    }
    /// <summary>모든 입자 슬롯의 24바이트를 원문 순서로 기록한다.</summary>
    private static string Particles(FieryTailParticle[] particles)
    {
        using var buffer = new MemoryStream(); using var writer = new BinaryWriter(buffer);
        // 사용하지 않는 속도와 마지막 DWORD도 함께 기록한다.
        foreach (FieryTailParticle item in particles) { writer.Write(item.X); writer.Write(item.Y); writer.Write(item.VelocityX); writer.Write(item.VelocityY); writer.Write(item.Life); writer.Write(item.Spare); }
        return Convert.ToHexString(buffer.ToArray()).ToLowerInvariant();
    }
    /// <summary>공유 색 DWORD들을 원문 바이트로 기록한다.</summary>
    private static string Colors(uint[] colors)
    {
        byte[] bytes = new byte[colors.Length * 4];
        // 같은 색 순서대로 낮은 바이트부터 기록한다.
        for (int index = 0; index < colors.Length; index++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * 4), colors[index]);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
    /// <summary>입력 팔레트 256DWORD를 같은 색 순서로 복원한다.</summary>
    private static uint[] Palette(string value)
    {
        byte[] raw = Convert.FromHexString(value); if (raw.Length != 1024) throw new InvalidDataException("불꽃 팔레트 크기 오류"); uint[] colors = new uint[256];
        // 각 RGBX의 비트 전체를 보존한다.
        for (int index = 0; index < colors.Length; index++) colors[index] = BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(index * 4));
        return colors;
    }
    /// <summary>표시 목록의 구멍과 기존 토큰을 모두 기록한다.</summary>
    private static string Slots(RawRenderRegistry registry) => registry.Slots.Length == 0 ? "-" : string.Join(',', registry.Slots.ToArray());

    /// <summary>두 정밀도의 불꽃62행에서 생성·색·반납 전체를 원문과 비교한다.</summary>
    [Fact]
    public void MatchesOriginalFieryLifetimeAndRelease()
    {
        string[][] rows = X86Fixture.Read("fierytail-lifetime"); Assert.Equal(62, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            string[] args = row[2].Split(','); if (args.Length != 8 || row.Length != 12) throw new InvalidDataException("불꽃 입력 열 오류");
            bool warm = int.Parse(args[1]) != 0; int capacity = int.Parse(args[2]), hole = int.Parse(args[3]), parent = int.Parse(args[4]), depth = int.Parse(args[5]), mutate = int.Parse(args[6]); uint flags = uint.Parse(args[7]);
            var pool = new RawSidPool(32768, false); pool.RawSlot(0)[35] = 255; pool.RawSlot(50)[35] = unchecked((byte)depth); pool.RawSlot(51)[35] = 127;
            uint[] initial = Enumerable.Range(0, capacity).Select(index => index == hole ? 0u : (uint)(100 + index)).ToArray(); var events = new List<string>();
            var registry = new RawRenderRegistry(pool, new()
            {
                Reserve = bytes => { events.Add("N:" + bytes); return true; }, ReleaseArray = () => events.Add("F:R"),
                Attach = (fields, type, target, attachFlags) => { events.Add($"B:{type}:{target}:0:{attachFlags}:{fields.Slot}:{fields.ZOrder}"); fields.Form = 7; fields.Parent = mutate == 2 ? 51 : target; if (mutate == 1) pool.RawSlot(50)[35] = 128; },
            }, initial);
            var state = new FieryTailLifetimeState { Palette = warm ? 1u : 0u }; uint[] colors = warm ? Enumerable.Range(31, 11).Select(index => (uint)index).ToArray() : [];
            var hooks = new FieryTailLifetimeHooks
            {
                Reserve = bytes => { events.Add("N:" + bytes); return true; }, CreatePalette = () => 1,
                BuildPalette = token => { if (token != 1) throw new InvalidOperationException("불꽃 색 토큰 오류"); events.Add("N:44"); colors = ParticleGradients.FieryTail(Palette(row[3])); },
            };
            var body = new RawFieryTailLifetime(pool, registry, state, hooks); var fields = new FieryTailFrameFields { Delta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5), ScaledDelta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5) };
            body.Initialize(fields, 1, parent); int allocated = fields.Particles.Length;
            bool same = Fields(fields, allocated) == row[4] && Particles(fields.Particles) == row[5] && Colors(colors) == row[6] && Slots(registry) == row[7] && string.Join(';', events) == row[8] && state.Palette == 1;
            events.Clear(); body.Destroy(fields, flags, released =>
            {
                if (released == FieryTailRelease.Particles) { if (registry.Slots[fields.Registration.Slot] != 1) throw new InvalidOperationException("입자 반납 전 등록 누락"); events.Add("F:P"); }
                else { if (registry.Slots[fields.Registration.Slot] != 0) throw new InvalidOperationException("객체 반납 전 등록 잔류"); events.Add("F:O"); }
            });
            return same && fields.Particles.Length == 0 && Fields(fields, allocated) == row[9] && Slots(registry) == row[10] && string.Join(';', events) == row[11] && state.Palette == 1;
        });
    }

    /// <summary>Streak8행은 같은 빔 색 owner를 유지하며 현재 부모와 파생 필드를 비교한다.</summary>
    [Fact]
    public void MatchesOriginalStreakAndSharedBeamPalette()
    {
        string[][] rows = X86Fixture.Read("streak-lifetime"); Assert.Equal(8, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            int parent = int.Parse(row[0]); bool mutate = int.Parse(row[1]) != 0; var pool = new RawSidPool(32768, false); pool.RawSlot(50)[35] = 255; pool.RawSlot(51)[35] = 127;
            uint[] initial = Enumerable.Range(0, 40).Select(index => index == 20 ? 0u : (uint)(100 + index)).ToArray();
            var registry = new RawRenderRegistry(pool, new()
            {
                Reserve = _ => true, ReleaseArray = () => { }, Attach = (fields, type, target, flags) => { if (type != 12 || target != parent || flags != 16) throw new InvalidOperationException("Streak 등록 인자 오류"); fields.Form = 7; fields.Parent = mutate ? 51 : parent; },
            }, initial);
            var shared = new LightningLifetimeState { Palette = 1 }; var state = new FieryTailLifetimeState { Palette = 999, SharedPalette = shared };
            var body = new RawFieryTailLifetime(pool, registry, state, new() { Reserve = bytes => bytes == 2880 }, FieryTailVariant.Streak);
            var fields = new FieryTailFrameFields { Delta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5), ScaledDelta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5) }; body.Initialize(fields, 1, parent);
            return Fields(fields, fields.Particles.Length) == row[3] && fields.Particles.Length == 120 && shared.Palette == 1 && state.Palette == 999;
        });
    }

    /// <summary>현재 TYPE는 등록 전에 읽고 다음 생성에서는 다시 읽는다.</summary>
    [Fact]
    public void CapturesCurrentTypeBeforeRegistrationAndRechecksForNextCreation()
    {
        var pool = new RawSidPool(32768, false); var type = new UIntBox { Value = 56 }; var attached = new List<uint>();
        var registry = new RawRenderRegistry(pool, new() { Reserve = _ => { type.Value = 57; return true; }, ReleaseArray = () => { }, Attach = (fields, value, _, _) => { attached.Add(value); fields.Parent = 50; fields.Form = 7; } });
        var state = new FieryTailLifetimeState { Palette = 1, SharedProcessType = type }; var body = new RawFieryTailLifetime(pool, registry, state, new() { Reserve = _ => { type.Value = 58; return true; } }, FieryTailVariant.Streak);
        var first = new FieryTailFrameFields(); body.Initialize(first, 1, 50); var second = new FieryTailFrameFields(); body.Initialize(second, 2, 50);
        Assert.Equal(new uint[] { 56, 58 }, attached); Assert.Equal(2, first.MaximumLife); Assert.Equal(2, second.MaximumLife);
        body.Destroy(first, 1, _ => { }); body.Destroy(second, 1, _ => { });
    }

    /// <summary>색 객체 확보 콜백이 공유 owner를 바꿔도 원문이 보관한 이전 참조에 결과를 쓴다.</summary>
    [Fact]
    public void PaletteOwnerIsCapturedBeforePaletteAllocationCallback()
    {
        var pool = new RawSidPool(32768, false); var first = new LightningLifetimeState(); var replacement = new LightningLifetimeState { Palette = 99 };
        var state = new FieryTailLifetimeState { Palette = 77, SharedPalette = first }; uint built = 0;
        var registry = new RawRenderRegistry(pool, new() { Reserve = _ => true, ReleaseArray = () => { }, Attach = (fields, _, parent, _) => { fields.Parent = parent; fields.Form = 7; } });
        var body = new RawFieryTailLifetime(pool, registry, state, new()
        {
            Reserve = bytes => { if (bytes == 8) state.SharedPalette = replacement; return true; }, CreatePalette = () => 1, BuildPalette = value => built = value,
        }, FieryTailVariant.Streak);
        var fields = new FieryTailFrameFields(); body.Initialize(fields, 1, 50);
        Assert.Equal(1u, first.Palette); Assert.Equal(99u, replacement.Palette); Assert.Equal(77u, state.Palette); Assert.Equal(1u, fields.Palette); Assert.Equal(1u, built);
        body.Destroy(fields, 1, _ => { });
    }

    /// <summary>새 World 초기화가 장기 불꽃·Streak TYPE 주소와 현재 값을 바꾸지 않는다.</summary>
    [Fact]
    public void TailProcessTypesSurviveGeneralWorldReset()
    {
        var owner = new RawGameAuxState(); UIntBox fiery = owner.FieryTailProcessTypeBox, streak = owner.StreakProcessTypeBox;
        Assert.Equal(11u, fiery.Value); Assert.Equal(12u, streak.Value); fiery.Value = 56; streak.Value = 57; owner.ResetForGeneralWorld();
        Assert.Same(fiery, owner.FieryTailProcessTypeBox); Assert.Same(streak, owner.StreakProcessTypeBox); Assert.Equal(56u, fiery.Value); Assert.Equal(57u, streak.Value);
    }
}
