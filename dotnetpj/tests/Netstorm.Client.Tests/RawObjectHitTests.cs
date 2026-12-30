using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 원본 객체의 화면 픽셀 판정과 가상 그림 호출 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 608개 픽셀 관측을 현재 풀과 프레임 헤더로 재생한다.</summary>
public sealed class RawObjectHitTests
{
    /// <summary>버퍼 범위 안의 선택된 픽셀만 지정된 색으로 바꾼다.</summary>
    private static void Pixel(Memory<byte> target, int x, int y, byte color)
    {
        if (x >= 0 && x < 200 && y >= 0 && y < 200) target.Span[y * 200 + x] = color;
    }

    /// <summary>원본 호출·반환·캡처 버퍼와 현재 슬롯 불변성을 모두 대조한다.</summary>
    [Fact]
    public void HitMatchesOriginal608Rows()
    {
        string[][] rows = X86Fixture.Read("object-hit"); Assert.Equal(608, rows.Length);
        var pool = new RawSidPool(24000, false); int allocated = 0;
        // 원본 관측 대상 50번까지 클라이언트 풀을 확보한다.
        while (allocated < 50) allocated = pool.Allocate(SidAllocation.Client);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();
        int accepted = 0;
        // 각 독립 관측의 실제 슬롯과 헤더·카메라를 준비한다.
        foreach (string[] row in rows)
        {
            string[] values = row[0].Split(','); Assert.Equal(17, values.Length);
            // 관측 행의 index번째 값을 정수로 읽는다.
            int Number(int index) => int.Parse(values[index]);
            Span<byte> raw = pool.AllocatedBytes(50); raw.Clear(); raw[10] = 80; raw[40] = unchecked((byte)Number(7));
            BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(14, 4), uint.Parse(values[0])); BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(18, 4), uint.Parse(values[1]));
            BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(36, 4), uint.Parse(values[8]));
            types[80].Flags1 = uint.Parse(values[6]); types[80].HotspotX = 3; types[80].HotspotY = -2;
            shapes[80].Loaded = true; shapes[80].FrameCount = 4; shapes[80].Frames.Clear();
            // 같은 signed 헤더 네 개를 원본 물리 프레임 순서로 보관한다.
            for (int index = 0; index < 4; index++) shapes[80].Frames.Add(new() { Width = (short)Number(12), Height = (short)Number(13), HotspotX = (short)Number(14), HotspotY = (short)Number(15) });
            byte[] before = raw.ToArray(), capture = Enumerable.Repeat((byte)173, 40000).ToArray(); var trace = new List<string>(); int getter = 0;
            var hooks = new ObjectHitHooks
            {
                Frame = sid => { Assert.Equal(50, sid); int frame = Number(9 + Math.Min(getter++, 2)); trace.Add($"frame:{frame}"); return frame; },
                Plain = (type, frame, x, y, target) =>
                {
                    Assert.Equal(80u, type); Assert.Equal(40000, target.Length); trace.Add($"plain:{frame},{x},{y}");
                    byte color = new byte[] { 255, 9, 0, 255 }[frame]; Pixel(target, x, y, color); Pixel(target, x + 1, y + 1, color); target.Span.CopyTo(capture);
                },
                Additional = (sid, x, y, target) =>
                {
                    Assert.Equal(50, sid); trace.Add($"extra:{x},{y}"); int color = Number(16); if (color != 0) Pixel(target, x + 2, y + 2, color == 1 ? (byte)7 : (byte)255); target.Span.CopyTo(capture);
                },
            };
            var camera = new RawCameraViewState(); camera.Pixels[0] = Number(2); camera.Pixels[1] = Number(3);
            bool actual = new RawObjectHit(pool, types, shapes, hooks).Hit(50, Number(4), Number(5), camera);
            Assert.Equal(row[1] != "0", actual); Assert.Equal(row[2], string.Join(';', trace)); Assert.Equal(uint.Parse(row[3]), X86Fixture.Adler32(capture));
            Assert.True(before.AsSpan().SequenceEqual(pool.Slot(50))); if (actual) accepted++;
        }
        Assert.InRange(accepted, 1, rows.Length - 1);
    }

    /// <summary>불투명·음수·범위 밖 경계는 실제로 도달한 그림 장치만 요구한다.</summary>
    [Fact]
    public void HitRequiresOnlyReachedDrawingDevices()
    {
        var pool = new RawSidPool(24000, false); int sid = pool.Allocate(SidAllocation.Client); pool.AllocatedBytes(sid)[10] = 80;
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();
        shapes[80].FrameCount = 1; shapes[80].Loaded = true; shapes[80].Frames.Add(new() { Width = 20, Height = 20 }); types[80].Flags1 = 0x800000;
        var hooks = new ObjectHitHooks { Frame = _ => 0 }; var camera = new RawCameraViewState();
        Assert.True(new RawObjectHit(pool, types, shapes, hooks).Hit(sid, 1, 1, camera));
        types[80].Flags1 = 0; Assert.False(new RawObjectHit(pool, types, shapes, hooks).Hit(sid, -1, -1, camera));
        Assert.Throws<InvalidOperationException>(() => new RawObjectHit(pool, types, shapes, hooks).Hit(sid, 200, 200, camera));
        shapes[80].Loaded = false; Assert.Throws<InvalidOperationException>(() => new RawObjectHit(pool, types, shapes, hooks).Hit(sid, -1, -1, camera));
    }
}
