using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// PE 관측의 전체 입자·시계·요청 순서를 현재 물리와 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>EvilRay 프레임·타원·선택 효과를 게임 없이 검증한다.</summary>
public sealed class RawEvilRayFrameTests
{
    /// <summary>원문 little endian DWORD다.</summary>
    private static uint U(byte[] b, int at) => BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(at));
    /// <summary>원문 단정도 비트다.</summary>
    private static float F(byte[] b, int at) => BitConverter.UInt32BitsToSingle(U(b, at));
    /// <summary>원문 배정도 비트다.</summary>
    private static double D(byte[] b, int at) => BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(at)));
    /// <summary>요청 DWORD 배열을 원문 소문자 바이트로 표현한다.</summary>
    private static string Blob(params uint[] values)
    {
        byte[] bytes = new byte[values.Length * 4];
        // 각 요청 인자의 전체 비트를 작은 바이트부터 보존한다.
        for (int i = 0; i < values.Length; i++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), values[i]);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
    /// <summary>공통 등록과 파생 필드를 원문 의미 순서로 직렬화한다.</summary>
    private static string Fields(EvilRayFields f)
    {
        using var memory = new MemoryStream(); using var w = new BinaryWriter(memory); var r = f.Registration;
        w.Write(r.Form); w.Write(r.Parent); w.Write(r.Left); w.Write(r.Top); w.Write(r.Right); w.Write(r.Bottom); w.Write(r.Slot); w.Write(r.ZOrder); w.Write(f.Particles.Length); w.Write(f.Total);
        w.Write(f.LastTime); w.Write(f.Elapsed); w.Write(f.Delta); w.Write(f.ScaledDelta); w.Write(f.First ? 1 : 0); w.Write(f.NextEmission); w.Write(f.Source); w.Write(f.Stopping);
        return Convert.ToHexString(memory.ToArray()).ToLowerInvariant();
    }
    /// <summary>사용하지 않는 용량까지 전체 입자 바이트를 직렬화한다.</summary>
    private static string Particles(EvilRayFields fields)
    {
        using var memory = new MemoryStream(); using var w = new BinaryWriter(memory);
        // 속도와 마지막 DWORD도 원문 순서로 쓴다.
        foreach (var p in fields.Particles) { w.Write(p.X); w.Write(p.Y); w.Write(p.VelocityX); w.Write(p.VelocityY); w.Write(p.Life); w.Write(p.Spare); }
        return memory.Length == 0 ? "-" : Convert.ToHexString(memory.ToArray()).ToLowerInvariant();
    }
    /// <summary>기본53비트 원본18행의 상태·입자·외부 효과를 전부 비교한다.</summary>
    [Fact]
    public void NativeFrameAndDrawMatchOriginal()
    {
        string[][] all = X86Fixture.Read("evilray-frame"); string[][] rows = all.Where(r => r[2] == "639").ToArray(); Assert.Equal(18, rows.Length); Assert.Equal(18, all.Count(r => r[2] == "895"));
        X86Fixture.CheckRows(rows, row =>
        {
            byte[] raw = X86Fixture.Bytes(row[3]), particles = X86Fixture.Bytes(row[4]), parents = X86Fixture.Bytes(row[5]), stateBytes = X86Fixture.Bytes(row[6]); string[] parameters = row[7].Split(',');
            var pool = new RawSidPool(32768, false); int offset = 0;
            // 원문이 읽는 세 물리 슬롯의 50바이트를 각각 복원한다.
            foreach (int sid in new[] { 0, 50, 51 }) { parents.AsSpan(offset, 50).CopyTo(pool.RawSlot(sid)); offset += 50; }
            var f = new EvilRayFields { Total = unchecked((int)U(raw, 40)), LastTime = D(raw, 48), Elapsed = D(raw, 56), Delta = F(raw, 64), ScaledDelta = F(raw, 68), First = U(raw, 72) != 0, NextEmission = F(raw, 80), Source = U(raw, 84), Stopping = U(raw, 88) };
            var reg = f.Registration; reg.Form = unchecked((int)U(raw, 4)); reg.Parent = unchecked((int)U(raw, 8)); reg.Left = F(raw, 12); reg.Top = F(raw, 16); reg.Right = F(raw, 20); reg.Bottom = F(raw, 24); reg.Slot = unchecked((int)U(raw, 28)); reg.ZOrder = unchecked((int)U(raw, 32));
            f.Particles = new FieryTailParticle[particles.Length / 24];
            // 원문 입력의 전체 용량을 속도·여분 DWORD까지 읽는다.
            for (int i = 0; i < f.Particles.Length; i++) { int at = i * 24; f.Particles[i] = new() { X = F(particles, at), Y = F(particles, at + 4), VelocityX = F(particles, at + 8), VelocityY = F(particles, at + 12), Life = F(particles, at + 16), Spare = U(particles, at + 20) }; }
            var state = new FieryTailFrameState { Now = D(stateBytes, 0), PixelScaleX = F(stateBytes, 8), PixelScaleY = F(stateBytes, 12), Rate = F(stateBytes, 16), CameraX = F(stateBytes, 20), CameraY = F(stateBytes, 24) };
            var events = new List<string>(); bool killed = false;
            var hooks = new EvilRayFrameHooks
            {
                ShapeWidth = sid => { ReadOnlySpan<byte> current = pool.Slot(sid); events.Add($"M:{current[10]}:{current[40] & 1}:{BinaryPrimitives.ReadUInt32LittleEndian(current[36..])}"); return short.Parse(parameters[0]); },
                SoundId = (sid, end) => { events.Add($"T:{sid}:{(end ? 1 : 0)}"); return uint.Parse(parameters[end ? 3 : sid == 51 ? 2 : 1]); },
                Sound = (x, y, id) => events.Add("S:" + Blob(BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), id, 0, 0)),
                Invalidate = rect => events.Add("D:" + Blob(unchecked((uint)rect.Left), unchecked((uint)rect.Top), unchecked((uint)rect.Right), unchecked((uint)rect.Bottom), 0)),
                Kill = flags => { events.Add("K:" + flags); killed = true; }, Clip = (a, b, c, d) => events.Add($"C:{a},{b},{c},{d}"),
                Circle = circle => events.Add("R:" + Blob(unchecked((uint)circle.X), unchecked((uint)circle.Y), unchecked((uint)circle.Radius), circle.Color)),
                Assertion = (expression, file, number) => { if (file != @".\Evilray.cpp") throw new InvalidOperationException("프레임 진단 파일 오류"); events.Add($"A:{number}:{expression}"); if (parameters[4] != "0") f.Source = 51; },
            };
            var body = new RawEvilRayFrame(pool, state, new uint[] { 17, 0x12345678, 0xabcdef01 }, hooks); if (row[1] == "frame") body.Step(f); if (!killed) body.Draw(f);
            return Fields(f) == row[8] && Particles(f) == row[9] && (events.Count == 0 ? "-" : string.Join(';', events)) == row[10];
        });
    }
    /// <summary>진단 뒤 저장한 부모를 사용하고 draw의 진단과 clip이 범위 실패보다 앞선다.</summary>
    [Fact]
    public void ParentDiagnosticAndDrawKeepSelectedOrder()
    {
        var pool = new RawSidPool(32768, false); var state = new FieryTailFrameState { Now = 1 }; var f = new EvilRayFields { Source = 50, First = true, LastTime = 1 }; f.Registration.Parent = 51; int diagnosed = 0, dirty = 0;
        var body = new RawEvilRayFrame(pool, state, ReadOnlyMemory<uint>.Empty, new() { ShapeWidth = _ => 9, Assertion = (expression, file, line) => { Assert.Equal("parent->getHead() != 0", expression); Assert.Equal(@"\Ns\O\Baseprocess.cpp", file); Assert.Equal(0xa4u, line); diagnosed++; pool.RawSlot(51)[10] = 74; f.Registration.Parent = 52; }, SoundId = (sid, end) => { Assert.False(end); if (sid == 50) return 0; Assert.Equal(51, sid); Assert.Equal(74, pool.Slot(sid)[10]); return 17; }, Sound = (_, _, id) => Assert.Equal(17u, id), Invalidate = _ => dirty++ });
        body.Step(f); Assert.Equal(1, diagnosed); Assert.Equal(2, dirty); Assert.Equal(15, f.NextEmission); Assert.Equal(0, f.Total);
        var order = new List<int>(); var draw = new RawEvilRayFrame(pool, state, ReadOnlyMemory<uint>.Empty, new() { Assertion = (_, _, _) => order.Add(1), Clip = (_, _, _, _) => order.Add(2) });
        Assert.Throws<IndexOutOfRangeException>(() => draw.Draw(new() { Total = 1 })); Assert.Equal(new[] { 1, 2 }, order);
    }
    /// <summary>정확히 0이 된 수명은 끝 소리를 낸 다음 프레임에 종료한다.</summary>
    [Fact]
    public void ExactZeroDeathSoundsBeforeNextEmptyStop()
    {
        var pool = new RawSidPool(32768, false); var state = new FieryTailFrameState { Now = 1.1 }; var f = new EvilRayFields { Source = 50, First = true, LastTime = 1, Stopping = 1, Total = 1, Particles = [new() { X = 1, Y = 2, Life = 1 }] }; f.Registration.Parent = 51; int sounds = 0, dirty = 0, killed = 0;
        var body = new RawEvilRayFrame(pool, state, ReadOnlyMemory<uint>.Empty, new() { ShapeWidth = _ => 9, SoundId = (sid, end) => { Assert.Equal(51, sid); Assert.True(end); return 31; }, Sound = (_, _, id) => { Assert.Equal(31u, id); sounds++; }, Invalidate = _ => dirty++, Kill = flags => { Assert.Equal(0u, flags); killed++; } });
        body.Step(f); Assert.Equal(0, f.Particles[0].Life); Assert.Equal(1, sounds); Assert.Equal(2, dirty); Assert.Equal(0, killed); body.Step(f); Assert.Equal(1, sounds); Assert.Equal(2, dirty); Assert.Equal(1, killed);
    }
}
