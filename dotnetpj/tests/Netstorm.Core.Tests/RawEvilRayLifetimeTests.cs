using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원본 생성·중단·색·반납의 실제 관측과 현재 전역 읽기를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>PE 원본의 생성과 진단 순서를 게임 없이 비교한다.</summary>
public sealed class RawEvilRayLifetimeTests
{
    /// <summary>호스트 구조체 배치 대신 원문 의미 필드를 직렬화한다.</summary>
    private static string Fields(EvilRayFields f, int capacity)
    {
        using var buffer = new MemoryStream(); using var w = new BinaryWriter(buffer); var r = f.Registration;
        w.Write(r.Form); w.Write(r.Parent); w.Write(r.Left); w.Write(r.Top); w.Write(r.Right); w.Write(r.Bottom); w.Write(r.Slot); w.Write(r.ZOrder);
        w.Write(capacity); w.Write(f.Total); w.Write(f.LastTime); w.Write(f.Elapsed); w.Write(f.Delta); w.Write(f.ScaledDelta); w.Write(f.First ? 1 : 0); w.Write(f.NextEmission); w.Write(f.Source); w.Write(f.Stopping);
        return Convert.ToHexString(buffer.ToArray()).ToLowerInvariant();
    }
    /// <summary>공유 색 배열의 원문 DWORD 바이트다.</summary>
    private static string Colors(uint[] colors)
    {
        byte[] bytes = new byte[colors.Length * 4];
        // 각 색을 원문 순서의 작은 바이트부터 기록한다.
        for (int i = 0; i < colors.Length; i++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), colors[i]);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
    /// <summary>원본 RGBX 256색을 같은 순서로 읽는다.</summary>
    private static uint[] Palette(string hex)
    {
        byte[] bytes = Convert.FromHexString(hex); if (bytes.Length != 1024) throw new InvalidDataException("EvilRay 팔레트 크기 오류"); uint[] colors = new uint[256];
        // 예약 바이트까지 보존하여 원문과 같은 DWORD를 만든다.
        for (int i = 0; i < colors.Length; i++) colors[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i * 4));
        return colors;
    }
    /// <summary>표시 배열의 빈 칸과 기존 항목을 보존한다.</summary>
    private static string Slots(RawRenderRegistry registry) => registry.Slots.Length == 0 ? "-" : string.Join(',', registry.Slots.ToArray());
    /// <summary>기본53비트 생성12행의 모든 필드·색·호출·반납을 비교한다.</summary>
    [Fact]
    public void NativeCreationPaletteAndReleaseMatchOriginal()
    {
        string[][] all = X86Fixture.Read("evilray-lifetime"); string[][] rows = all.Where(r => r[0] == "create" && r[7] == "639").ToArray(); Assert.Equal(12, rows.Length); Assert.Equal(12, all.Count(r => r[0] == "create" && r[7] == "895"));
        X86Fixture.CheckRows(rows, row =>
        {
            bool warm = row[2] != "0", mutate = row[4] != "0"; int parent = int.Parse(row[3]); var pool = new RawSidPool(32768, false);
            pool.RawSlot(0)[35] = 255; pool.RawSlot(50)[35] = 127; pool.RawSlot(51)[35] = 64;
            var state = new EvilRayLifetimeState { Palette = warm ? 1u : 0u, ProcessType = uint.Parse(row[5]), Source = uint.Parse(row[6]) }; var events = new List<string>();
            uint[] initial = Enumerable.Range(0, 40).Select(i => i == 20 ? 0u : (uint)(100 + i)).ToArray();
            var registry = new RawRenderRegistry(pool, new() { Reserve = n => { events.Add("N:" + n); return true; }, ReleaseArray = () => events.Add("F:R"), Attach = (f, type, sid, flags) => { events.Add($"B:{type}:{sid}:0:{flags}:{f.Slot}:{f.ZOrder}"); f.Form = 7; f.Parent = mutate ? 51 : parent; if (mutate) { state.ProcessType = 88; state.Source = uint.MaxValue; pool.RawSlot(parent)[35] = 128; } } }, initial);
            uint[] colors = [31, 32, 33]; var body = new RawEvilRayLifetime(pool, registry, state, new() { Reserve = n => { events.Add("N:" + n); return true; }, CreatePalette = () => 1, BuildPalette = token => { if (token != 1) throw new InvalidOperationException("EvilRay 색 토큰 오류"); events.Add("N:12"); colors = ParticleGradients.EvilRay(Palette(row[8])); } });
            var fields = new EvilRayFields { Delta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5), ScaledDelta = BitConverter.UInt32BitsToSingle(0xa5a5a5a5) }; body.Initialize(fields, 1, parent); int capacity = fields.Particles.Length;
            bool same = capacity == 50 && fields.Particles.All(p => p.X == 0 && p.Y == 0 && p.VelocityX == 0 && p.VelocityY == 0 && p.Life == 0 && p.Spare == 0) && Fields(fields, capacity) == row[9] && Colors(colors) == row[10] && Slots(registry) == row[11] && string.Join(';', events) == row[12];
            events.Clear(); body.Destroy(fields, 1, part => { if (part == EvilRayRelease.Particles) { if (registry.Slots[20] != 1) throw new InvalidOperationException("입자 반납 전 등록 누락"); events.Add("F:P"); } else { if (registry.Slots[20] != 0) throw new InvalidOperationException("객체 반납 전 등록 잔류"); events.Add("F:O"); } });
            return same && fields.Particles.Length == 0 && Fields(fields, capacity) == row[13] && Slots(registry) == row[14] && string.Join(';', events) == row[15] && state.Palette == 1;
        });
    }
    /// <summary>기본53비트 중단5행의 전체 DWORD와 진단을 비교한다.</summary>
    [Fact]
    public void NativeStopMatchesOriginal()
    {
        string[][] all = X86Fixture.Read("evilray-lifetime"); string[][] rows = all.Where(r => r[0] == "stop" && r[3] == "639").ToArray(); Assert.Equal(5, rows.Length); Assert.Equal(5, all.Count(r => r[0] == "stop" && r[3] == "895"));
        var pool = new RawSidPool(32768, false); var registry = new RawRenderRegistry(pool, new() { Reserve = _ => true, ReleaseArray = () => { }, Attach = (_, _, _, _) => { } });
        X86Fixture.CheckRows(rows, row =>
        {
            string diagnostic = "[]"; var body = new RawEvilRayLifetime(pool, registry, new(), new() { Assertion = (expression, file, line) => { if (file != @".\Evilray.cpp") throw new InvalidOperationException("EvilRay 진단 파일 오류"); diagnostic = "[[\"" + expression + "\",\".\\\\Evilray.cpp\"," + line + "]]"; } });
            var fields = new EvilRayFields { Stopping = uint.Parse(row[2]) }; body.Stop(fields, uint.Parse(row[1])); return fields.Stopping == uint.Parse(row[4]) && diagnostic == row[5];
        });
    }
    /// <summary>부착 앞 TYPE과 부착 뒤 원천을 읽고 누락된 장치는 선택 위치에서 실패한다.</summary>
    [Fact]
    public void CurrentTypeSourceAndPartialFailurePreserveOrdering()
    {
        var pool = new RawSidPool(32768, false); var type = new UIntBox { Value = 57 }; var source = new UIntBox { Value = 77 }; uint attached = 0;
        var registry = new RawRenderRegistry(pool, new() { Reserve = _ => true, ReleaseArray = () => { }, Attach = (f, value, _, _) => { attached = value; type.Value = 88; source.Value = 99; f.Form = 7; f.Parent = 50; } });
        var state = new EvilRayLifetimeState { Palette = 1, SharedProcessType = type, SharedSource = source }; var body = new RawEvilRayLifetime(pool, registry, state, new() { Reserve = _ => { source.Value = 101; return true; } });
        var fields = new EvilRayFields(); body.Initialize(fields, 1, 50); Assert.Equal(57u, attached); Assert.Equal(99u, fields.Source); Assert.Equal(101u, source.Value); body.Stop(fields, 3); Assert.Equal(1u, fields.Stopping); body.Destroy(fields, 0, _ => { });
        state.Palette = 0; var requests = new List<uint>(); var partial = new RawEvilRayLifetime(pool, registry, state, new() { Reserve = n => { requests.Add(n); return true; } }); var unfinished = new EvilRayFields();
        Assert.Throws<InvalidOperationException>(() => partial.Initialize(unfinished, 2, 50)); Assert.Equal(new uint[] { 1200, 8 }, requests); Assert.Equal(50, unfinished.Particles.Length); Assert.True(unfinished.Registration.Slot >= 0); Assert.Equal(0u, state.Palette); partial.Destroy(unfinished, 1, _ => { });
    }
}
