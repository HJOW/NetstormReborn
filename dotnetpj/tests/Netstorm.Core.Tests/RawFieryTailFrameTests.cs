using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 불꽃과 Streak 공통 프레임의 원문 입자·난수·출력 요청을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>입력과 기대값을 분리해 원문 기본 정밀도 관측을 재생한다.</summary>
public sealed class RawFieryTailFrameTests
{
    /// <summary>빈 표기 또는 원본 바이트를 복원한다.</summary>
    private static byte[] Hex(string value) => value == "-" ? [] : Convert.FromHexString(value);
    /// <summary>입력의 비정렬 DWORD를 읽는다.</summary>
    private static uint Word(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset));
    /// <summary>입력 DWORD의 단정도 비트를 읽는다.</summary>
    private static float Float(byte[] bytes, int offset) => BitConverter.UInt32BitsToSingle(Word(bytes, offset));
    /// <summary>입력 QWORD의 배정도 비트를 읽는다.</summary>
    private static double Double(byte[] bytes, int offset) => BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(offset)));
    /// <summary>생성된 바이트를 원문 소문자 16진 문자열로 기록한다.</summary>
    private static string Encode(byte[] bytes) => bytes.Length == 0 ? "-" : Convert.ToHexString(bytes).ToLowerInvariant();
    /// <summary>원본 68바이트 의미 필드를 같은 순서로 기록한다.</summary>
    private static string Fields(FieryTailFrameFields fields)
    {
        using var bytes = new MemoryStream(); using var writer = new BinaryWriter(bytes); RenderProcessFields rect = fields.Registration;
        writer.Write(rect.Left); writer.Write(rect.Top); writer.Write(rect.Right); writer.Write(rect.Bottom); writer.Write(fields.Particles.Length); writer.Write(fields.Total);
        writer.Write(fields.LastTime); writer.Write(fields.Elapsed); writer.Write(fields.Delta); writer.Write(fields.ScaledDelta); writer.Write(fields.First ? 1 : 0);
        writer.Write(fields.MaximumLife); writer.Write(fields.PreviousX); writer.Write(fields.PreviousY); writer.Write(fields.Offset); return Encode(bytes.ToArray());
    }
    /// <summary>용량 전체 입자와 보존 필드를 24바이트 순서로 기록한다.</summary>
    private static string Particles(FieryTailParticle[] particles)
    {
        using var bytes = new MemoryStream(); using var writer = new BinaryWriter(bytes);
        // 활성 여부와 관계없이 모든 물리 슬롯을 기록한다.
        foreach (FieryTailParticle particle in particles) { writer.Write(particle.X); writer.Write(particle.Y); writer.Write(particle.VelocityX); writer.Write(particle.VelocityY); writer.Write(particle.Life); writer.Write(particle.Spare); }
        return Encode(bytes.ToArray());
    }
    /// <summary>기본 정밀도 65입력의 필드·입자·난수·색·dirty·선을 비교한다.</summary>
    [Fact]
    public void MatchesOriginalDefaultPrecisionFramesAndDraw()
    {
        string[][] all = X86Fixture.Read("fierytail-frame"); string[][] rows = all.Where(row => row[1] == "639").ToArray(); Assert.Equal(65, rows.Length); Assert.Equal(65, all.Count(row => row[1] == "895"));
        X86Fixture.CheckRows(rows, row =>
        {
            byte[] before = Hex(row[2]), particles = Hex(row[3]), parent = Hex(row[4]), globals = Hex(row[5]), colors = Hex(row[6]);
            if (row.Length != 14 || before.Length != 68 || parent.Length != 50 || globals.Length != 40 || colors.Length != 260) throw new InvalidDataException("불꽃 원문 입력 폭 오류");
            var pool = new RawSidPool(32768, false); parent.CopyTo(pool.RawSlot(50)); var fields = new FieryTailFrameFields(); RenderProcessFields rect = fields.Registration; rect.Parent = 50;
            rect.Left = Float(before, 0); rect.Top = Float(before, 4); rect.Right = Float(before, 8); rect.Bottom = Float(before, 12);
            fields.Particles = new FieryTailParticle[Word(before, 16)]; fields.Total = unchecked((int)Word(before, 20)); fields.LastTime = Double(before, 24); fields.Elapsed = Double(before, 32);
            fields.Delta = Float(before, 40); fields.ScaledDelta = Float(before, 44); fields.First = Word(before, 48) != 0; fields.MaximumLife = unchecked((int)Word(before, 52)); fields.PreviousX = Float(before, 56); fields.PreviousY = Float(before, 60); fields.Offset = unchecked((int)Word(before, 64));
            if (particles.Length != fields.Particles.Length * 24) throw new InvalidDataException("불꽃 원문 입자 폭 오류");
            // 기대 결과와 분리된 현재 입자 입력을 한 슬롯씩 복원한다.
            for (int index = 0; index < fields.Particles.Length; index++)
            {
                int offset = index * 24; fields.Particles[index] = new() { X = Float(particles, offset), Y = Float(particles, offset + 4), VelocityX = Float(particles, offset + 8), VelocityY = Float(particles, offset + 12), Life = Float(particles, offset + 16), Spare = Word(particles, offset + 20) };
            }
            var state = new FieryTailFrameState { Now = Double(globals, 0), PixelScaleX = Float(globals, 8), PixelScaleY = Float(globals, 12), Rate = Float(globals, 16), CameraX = Float(globals, 20), CameraY = Float(globals, 24), Diagnostic = unchecked((int)Word(globals, 36)) };
            uint[] readable = new uint[64];
            // 색수 다음의 실제 인접 DWORD도 관측 입력에서만 공급한다.
            for (int index = 0; index < readable.Length; index++) readable[index] = Word(colors, 4 + index * 4);
            var palette = new FieryTailFramePalette { Count = unchecked((int)Word(colors, 0)), Readable = readable }; var random = new GameRandom(uint.Parse(row[7]));
            using var dirty = new MemoryStream(); using var lines = new MemoryStream(); using var dirtyWriter = new BinaryWriter(dirty); using var lineWriter = new BinaryWriter(lines);
            var frame = new RawFieryTailFrame(pool, random, state, palette, new()
            {
                Invalidate = r => { dirtyWriter.Write(r.Left); dirtyWriter.Write(r.Top); dirtyWriter.Write(r.Right); dirtyWriter.Write(r.Bottom); dirtyWriter.Write(0); },
                Line = line => { lineWriter.Write(line.X1); lineWriter.Write(line.Y1); lineWriter.Write(line.X2); lineWriter.Write(line.Y2); lineWriter.Write(line.Color); },
            });
            frame.Step(fields); frame.Draw(fields, unchecked((int)Word(globals, 28)), unchecked((int)Word(globals, 32))); byte[] after = (byte[])colors.Clone(); BinaryPrimitives.WriteInt32LittleEndian(after, palette.Count);
            Assert.Equal(row[8], Fields(fields)); Assert.Equal(row[9], Particles(fields.Particles)); Assert.Equal(row[10], Encode(after)); Assert.Equal(uint.Parse(row[11]), random.State());
            Assert.Equal(row[12], Encode(dirty.ToArray())); Assert.Equal(row[13], Encode(lines.ToArray())); Assert.Equal(parent, pool.Slot(50).ToArray()); return true;
        });
    }

    /// <summary>최대 수명이 선택하는 인접 색이 없으면 가짜 색을 출력하지 않는다.</summary>
    [Fact]
    public void RejectsMissingAdjacentPaletteColor()
    {
        var fields = new FieryTailFrameFields { Particles = [new() { Life = 4 }], Total = 1 }; int output = 0;
        var frame = new RawFieryTailFrame(new(32768, false), new GameRandom(), new(), new() { Count = 11, Readable = new uint[11] }, new() { Invalidate = _ => { }, Line = _ => output++ });
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Draw(fields, 0, 0)); Assert.Equal(0, output);
    }
}
