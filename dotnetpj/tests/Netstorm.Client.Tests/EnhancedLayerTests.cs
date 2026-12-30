using System.Buffers.Binary;
using System.Security.Cryptography;
using Netstorm.Assets.Enhanced;
using Netstorm.Client.Display;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 EnhancedLayerTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>「향상된 에셋」 두 배 층이 논리 화면을 바꾸지 않고 위치가 어긋나지 않는지 확인한다.</summary>
/// <remarks>2026-12-25 DN-ENH-2에서 추가했다.</remarks>
public class EnhancedLayerTests
{
    /// <summary>시험 화면의 크기다. 행 간격이 폭과 다르도록 4의 배수가 아닌 폭을 쓴다.</summary>
    private const int Width = 61, Height = 47;

    /// <summary>그림 두 장(7×5, 12×9)이 있는 작은 SHP 파일을 만든다. 투명 칸을 섞는다.</summary>
    private static byte[] ShapeFile()
    {
        var random = new Random(7);
        var records = new List<byte[]>();
        // 프레임마다 헤더와 행 토큰을 만든다.
        foreach (var (width, height, left, top) in new[] { (7, 5, -3, -2), (12, 9, -5, -8) })
        {
            var indices = new byte[width * height]; var opaque = new bool[indices.Length];
            // 난수로 색 번호와 불투명 여부를 채운다.
            for (int i = 0; i < indices.Length; i++) { indices[i] = (byte)random.Next(1, 200); opaque[i] = random.Next(4) != 0; }
            var record = new byte[24];
            BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(8), left); BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(12), top);
            BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(16), left + width - 1); BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(20), top + height - 1);
            records.Add([.. record, .. IndexRle.Encode(new(width, height, indices, opaque))]);
        }
        var file = new List<byte>();
        // 32비트 값을 리틀 엔디언으로 파일에 덧붙인다.
        void Number(uint value) { Span<byte> bytes = stackalloc byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(bytes, value); file.AddRange(bytes); }
        Number(0x30312e31); Number((uint)records.Count);
        uint offset = 8 + (uint)records.Count * 8;
        // 레코드마다 시작 오프셋을 색인에 쓴다.
        foreach (byte[] record in records) { Number(offset); Number(0); offset += (uint)record.Length; }
        // 색인 뒤에 레코드 본문을 차례로 붙인다.
        foreach (byte[] record in records) file.AddRange(record);
        return [.. file];
    }

    /// <summary>각 픽셀을 2×2로 복제한 묶음을 만든다. 어긋남이 없으면 두 배 결과가 논리 화면의 정확한 복제가 된다.</summary>
    /// <param name="database">원본 SHP다.</param>
    /// <param name="recolor">참이면 두 배 그림의 왼쪽 위 칸만 색 250으로 바꿔 두 배 그림을 실제로 썼는지 구별한다.</param>
    private static byte[] Doubled(ShapeDatabase database, bool recolor = false)
    {
        var entries = new List<NsepEntry>();
        // 프레임마다 두 배 그림을 만든다.
        for (int frame = 0; frame < database.Blocks()[0].Frames.Count; frame++)
        {
            IndexedImage image = database.Decode(0, frame); int width = image.Width * 2, height = image.Height * 2;
            var indices = new byte[width * height]; var opaque = new bool[indices.Length];
            // 원본 그림의 각 화소를 2×2로 늘린다.
            for (int y = 0; y < height; y++)
                // 두 배 그림의 열마다 원본 화소를 옮긴다.
                for (int x = 0; x < width; x++)
                {
                    int from = y / 2 * image.Width + x / 2;
                    indices[y * width + x] = recolor && x % 2 == 0 && y % 2 == 0 ? (byte)250 : image.Indices[from]; opaque[y * width + x] = image.Opacity[from] != 0;
                }
            ShapeRect rect = database.Blocks()[0].Frames[frame].Rect;
            entries.Add(new(0, (ushort)frame, rect.Left * 2, rect.Top * 2, (ushort)width, (ushort)height, IndexRle.Encode(new(width, height, indices, opaque))));
        }
        return Nsep.Write(2, entries);
    }

    /// <summary>색 번호마다 구별되는 팔레트의 화면을 만든다.</summary>
    private static Screen CreateScreen()
    {
        var screen = new Screen(Width, Height);
        Assert.True(screen.SetMode(ScreenMode.ModeSet | ScreenMode.BackBufferDib));
        var colors = new ScreenColor[256];
        // 번호마다 구별되는 색으로 팔레트를 만든다.
        for (int i = 0; i < colors.Length; i++) colors[i] = new((byte)(i * 7), (byte)(i * 13), (byte)i, 0);
        screen.SetPalette(0, 256, colors, true);
        screen.SetClip(0, 0, Width, Height);
        return screen;
    }

    /// <summary>두 배 화면을 합성한다.</summary>
    private static uint[] Compose(Screen screen)
    {
        var colors = new uint[Width * Height * 4];
        screen.Enhanced.Compose(screen, colors);
        return colors;
    }

    /// <summary>논리 화면을 2×2로 키운 색이다.</summary>
    private static uint[] Replicate(Screen screen)
    {
        byte[] rgba = Netstorm.Client.Host.ScreenTextureConverter.ConvertToRgba(screen, new(0, 0, Width, Height));
        uint[] logical = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(rgba).ToArray(), result = new uint[logical.Length * 4];
        // 논리 화면의 픽셀마다 가로세로 두 배 자리에 같은 색을 복제해 향상 층의 기준 그림을 만든다.
        for (int y = 0; y < Height * 2; y++) for (int x = 0; x < Width * 2; x++) result[y * Width * 2 + x] = logical[y / 2 * Width + x / 2];
        return result;
    }

    /// <summary>일반·색표·그림자·뒤집기 그리기, 채우기, 스크롤, 층이 모르는 직접 쓰기, 커서, 배경 다시 그리기를 섞어도
    /// 논리 화면은 꺼짐과 같고 두 배 화면은 논리 화면의 정확한 복제다.</summary>
    [Fact]
    public void MixedDrawingKeepsLogicalPixelsAndNeverMisplacesBlocks()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file);
        Screen off = CreateScreen(), on = CreateScreen();
        on.Enhanced.Shapes = new(Doubled(database), Convert.ToHexStringLower(SHA256.HashData(file)));
        var random = new Random(20261225); var table = new byte[256];
        // 그리기에 쓸 색 변환표 256칸을 번호마다 다른 값으로 채운다.
        for (int i = 0; i < table.Length; i++) table[i] = (byte)(i * 5 + 3);
        var cursor = new IndexedImage { Width = 3, Height = 3, Indices = [9, 9, 9, 9, 9, 9, 9, 9, 9], Opacity = [255, 0, 255, 255, 255, 0, 0, 255, 255] };
        // 같은 난수 순서를 두 화면에 똑같이 적용한다.
        for (int step = 0; step < 4000; step++)
        {
            int kind = random.Next(9), x = random.Next(-8, Width + 8), y = random.Next(-8, Height + 8), frame = random.Next(2), dx = random.Next(-6, 7), dy = random.Next(-6, 7);
            byte color = (byte)random.Next(256); var rect = new ScreenRect(x, y, x + random.Next(20), y + random.Next(20));
            // 향상 층을 끈 화면과 켠 화면에 같은 그리기 명령을 차례로 적용한다.
            foreach (Screen screen in new[] { off, on })
            {
                screen.SetClip(0, 0, Width, Height);
                var full = new ScreenRect(0, 0, Width, Height); IndexedImage image = database.Decode(0, frame); ShapeFrame shape = database.Blocks()[0].Frames[frame];
                byte[] pixels = screen.Lock();
                switch (kind)
                {
                    case 0: RendererDraw.DrawIndexedImage(pixels, screen.Pitch, Height, image, x, y, full); break;
                    case 1: RendererDraw.DrawIndexedImage(pixels, screen.Pitch, Height, image, x, y, full, table); break;
                    case 2: RendererDraw.DrawIndexedImage(pixels, screen.Pitch, Height, image, x, y, full, table, true); break;
                    case 3: VfxTransform.DrawTranslatedVfxImage(pixels, screen.Pitch, Height, image, shape, new(x, y), 0x10000, 0x10000, full, table); break;
                    case 4: VfxTransform.DrawScaledVfxImage(pixels, screen.Pitch, Height, image, shape, new(x, y), -0x10000, 0x10000, full); break;
                    case 5: screen.FillRect(rect, color); break;
                    case 6: screen.Scroll(3, 2, Width - 5, Height - 4, dx, dy); break;
                    case 7: if (x >= 0 && x < Width && y >= 0 && y < Height) pixels[y * screen.Pitch + x] = color; break;
                    default: var overlay = new SoftwareCursorOverlay(); overlay.Draw(screen, cursor, new(x, y)); overlay.Remove(); break;
                }
                screen.Unlock();
            }
            if (step % 50 == 0)
            {
                Assert.Equal(off.Pixels.ToArray(), on.Pixels.ToArray());
                Assert.Equal(Replicate(on), Compose(on));
            }
        }
        Assert.Equal(off.Pixels.ToArray(), on.Pixels.ToArray());
        Assert.Equal(Replicate(on), Compose(on));
    }

    /// <summary>21차 캠페인의 일그러진 적은 논리 화면이 꺼짐과 같고, 그려진 자리에만 물들인 색의 두 배 그림이 놓인다. 다시 그리는 영역을 나눠도 결과가 같다. 2026-12-29 DN 2.495(DN-KYIS-04)</summary>
    [Fact]
    public void DistortedShapesUseTheEnhancedPictureInTheSamePlace()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file); Screen off = CreateScreen(), on = CreateScreen(), split = CreateScreen();
        on.Enhanced.Shapes = new(Doubled(database), Convert.ToHexStringLower(SHA256.HashData(file)));
        var tint = new byte[256]; for (int i = 0; i < 255; i++) tint[i] = (byte)(200 + i % 40); tint[255] = 255; // 물들인 색은 200~239만 쓴다.
        var shape = new KeepIslandShape(0x18000, 0x1C000, 2, 4, row => row % 3, _ => tint);
        // 주어진 클립 안에 왜곡 모양 스프라이트 한 장을 화면에 그린다.
        void Draw(Screen screen, ScreenRect clip)
        {
            byte[] pixels = screen.Lock();
            new SpritePixelTarget(pixels, screen.Pitch, Height, clip, _ => new(database, 0), null).ShapeDistorted(new(0, 1, new(25, 25), SpriteShapeMode.Plain), shape);
            screen.Unlock();
        }
        Draw(off, new(0, 0, Width, Height)); Draw(on, new(0, 0, Width, Height)); Draw(split, new(0, 0, Width, 21)); Draw(split, new(0, 21, 24, Height)); Draw(split, new(24, 21, Width, Height));
        Assert.Equal(off.Pixels.ToArray(), on.Pixels.ToArray()); Assert.Equal(off.Pixels.ToArray(), split.Pixels.ToArray());
        uint[] drawn = Compose(on); int painted = 0, enlarged = 0;
        // 물들인 색 번호의 화면 색을 따로 그려 얻는다.
        // 물들인 색 40개를 기준 화면에 직접 써서 실제 화면 색 값을 얻는다.
        Screen reference = CreateScreen(); byte[] inks = reference.Lock(); for (int i = 0; i < 40; i++) inks[i] = (byte)(200 + i); reference.Unlock();
        HashSet<uint> tinted = [.. Replicate(reference).Take(80)]; uint empty = Replicate(reference)[^1];
        // 논리 화면의 해당 좌표가 범위 안이고 색이 칠해졌는지 돌려준다.
        bool Inked(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && off.Pixels[y * off.Pitch + x] != 0;
        // 두 배 그림의 윤곽은 반 칸쯤 다를 수 있으므로 물든 색은 논리 그림에서 한 칸 안에만 있어야 한다.
        for (int y = 0; y < Height; y++)
            // 논리 화면의 모든 칸을 돌며 두 배 그림의 칠한 위치와 색을 검사한다.
            for (int x = 0; x < Width; x++)
            {
                bool near = false; if (Inked(x, y)) painted++;
                // 현재 칸과 이웃 여덟 칸 가운데 논리 그림에 칠해진 칸이 있는지 확인한다.
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) near |= Inked(x + dx, y + dy);
                // 논리 칸 하나에 대응하는 두 배 그림의 네 픽셀을 검사한다.
                for (int part = 0; part < 4; part++)
                {
                    uint color = drawn[(y * 2 + part / 2) * Width * 2 + x * 2 + part % 2];
                    if (color != empty) { enlarged++; Assert.True(near); Assert.Contains(color, tinted); }
                }
            }
        Assert.InRange(enlarged, painted * 3, painted * 5);
        Assert.InRange(painted, 100, 400);
    }

    /// <summary>두 배 그림이 실제로 쓰이고, 층이 모르는 쓰기는 그 칸만 논리 색으로 돌아가며, 커서를 지우면 두 배 그림이 남는다.</summary>
    [Fact]
    public void EnhancedPixelsAreShownUntilAnotherPathOverwritesThem()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file); Screen screen = CreateScreen();
        screen.Enhanced.Shapes = new(Doubled(database, recolor: true), Convert.ToHexStringLower(SHA256.HashData(file)));
        IndexedImage image = database.Decode(0, 0); int solid = Array.FindIndex(image.Opacity, value => value != 0); int px = 10 + solid % image.Width, py = 10 + solid / image.Width;
        byte[] pixels = screen.Lock(); RendererDraw.DrawIndexedImage(pixels, screen.Pitch, Height, image, 10, 10, new(0, 0, Width, Height)); screen.Unlock();
        int block = py * 2 * Width * 2 + px * 2; uint special = Compose(screen)[block];
        Assert.NotEqual(Replicate(screen)[block], special);
        Assert.Equal(Replicate(screen)[block + 1], Compose(screen)[block + 1]);
        var overlay = new SoftwareCursorOverlay();
        overlay.Draw(screen, new() { Width = 1, Height = 1, Indices = [9], Opacity = [255] }, new(px, py));
        Assert.Equal(Replicate(screen)[block], Compose(screen)[block]);
        overlay.Remove();
        Assert.Equal(special, Compose(screen)[block]);
        pixels = screen.Lock(); pixels[py * screen.Pitch + px] ^= 1; screen.Unlock();
        Assert.Equal(Replicate(screen)[block], Compose(screen)[block]);
        screen.Enhanced.Shapes = null;
        Assert.Equal(Replicate(screen), Compose(screen));
    }

    /// <summary>원천이 다른 SHP에서 푼 그림에는 두 배 그림을 쓰지 않는다.</summary>
    [Fact]
    public void ShapesFromAnotherFileAreNotReplaced()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file);
        var shapes = new EnhancedShapes(Doubled(database), Convert.ToHexStringLower(SHA256.HashData(file)));
        Assert.NotNull(shapes.Find(database.Decode(0, 1)));
        byte[] changed = [.. file, 0];
        Assert.Null(shapes.Find(new ShapeDatabase(changed).Decode(0, 1)));
        Assert.Null(shapes.Find(new IndexedImage { Width = 7, Height = 5, Indices = new byte[35], Opacity = new byte[35] }));
    }

    /// <summary>묶음은 모든 파일의 SHA-256과 셰이프 원천이 맞을 때만 읽고, 아니면 이유를 알려 준다.</summary>
    [Fact]
    public void PackIsRejectedWhenAnyFileOrSourceDiffers()
    {
        string folder = Path.Combine(Path.GetTempPath(), "nsenh-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            byte[] file = ShapeFile(), shapes = Doubled(new ShapeDatabase(file)), extra = [1, 2, 3];
            // 바이트의 SHA-256 값을 소문자 16진 문자열로 돌려주어 묶음 명세에 넣는다.
            string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
            Assert.Null(EnhancedAssets.Load(folder, _ => file, out string reason)); Assert.StartsWith("묶음 없음", reason);
            File.WriteAllBytes(Path.Combine(folder, "shapes.nsep"), shapes); File.WriteAllBytes(Path.Combine(folder, "extra.bin"), extra);
            var manifest = new PackManifest(1, 2, new("nsupscale", "test"), [], [new("d/_shapes.shp", Hash(file), file.Length)],
                [new("extra.bin", Hash(extra), 3), new("shapes.nsep", Hash(shapes), shapes.Length)], [], []);
            File.WriteAllBytes(Path.Combine(folder, "manifest.json"), manifest.Serialize());
            Assert.Equal(2, EnhancedAssets.Load(folder, _ => file, out reason)!.Shapes.Count); Assert.Equal("", reason);
            Assert.Null(EnhancedAssets.Load(folder, _ => [0], out reason)); Assert.StartsWith("원천 셰이프가 묶음과 다름", reason);
            File.WriteAllBytes(Path.Combine(folder, "extra.bin"), [1, 2, 4]);
            Assert.Null(EnhancedAssets.Load(folder, _ => file, out reason)); Assert.Equal("묶음 파일 손상: extra.bin", reason);
            File.Delete(Path.Combine(folder, "extra.bin"));
            Assert.Null(EnhancedAssets.Load(folder, _ => file, out reason)); Assert.Equal("묶음 파일 없음: extra.bin", reason);
            File.WriteAllBytes(Path.Combine(folder, "manifest.json"), (manifest with { Outputs = [new("../x", "", 0)] }).Serialize());
            Assert.Null(EnhancedAssets.Load(folder, _ => file, out reason)); Assert.Equal("묶음 밖 경로: ../x", reason);
            File.WriteAllText(Path.Combine(folder, "manifest.json"), "{");
            Assert.Null(EnhancedAssets.Load(folder, _ => file, out reason)); Assert.StartsWith("묶음 읽기 실패", reason);
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    /// <summary>RGB 그림은 화면 팔레트가 그림의 팔레트와 같은 번호에서만 쓰고, 투명 칸과 다른 그리기로 덮인 칸은 논리 색을 쓴다.</summary>
    [Fact]
    public void PictureColorsFollowPaletteAndCoverage()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file); Screen screen = CreateScreen();
        screen.Enhanced.Shapes = new(Doubled(database), Convert.ToHexStringLower(SHA256.HashData(file)));
        var palette = new PaletteColor[256];
        // 번호마다 구별되는 색을 가진 256색 팔레트를 만든다.
        for (int i = 0; i < 256; i++) palette[i] = new((byte)i, (byte)(i * 13), (byte)(i * 7));
        uint[] colors = [.. Enumerable.Range(0, 4 * 4 * 4).Select(i => 0xff101010u + (uint)i)]; colors[1] = 0;
        var picture = new EnhancedPicture(8, 8, colors, palette);
        byte[] source = [.. Enumerable.Repeat((byte)9, 16)];
        screen.Lock();
        screen.BlitBuffer(10, 6, source, 4, new(0, 0, 4, 4)); screen.EnhancePicture(picture, 10, 6, 4, 4, new(10, 6, 14, 10));
        screen.Unlock();
        int at = 6 * 2 * Width * 2 + 20; uint[] shown = Compose(screen), logical = Replicate(screen);
        Assert.Equal(colors[0], shown[at]); Assert.Equal(logical[at], shown[at + 1]); Assert.Equal(colors[8], shown[at + Width * 2]);
        ScreenColor[] entries = [.. screen.Palette.ToArray()]; entries[9] = new(1, 2, 3, 0); screen.SetPalette(0, 256, entries, true);
        Assert.Equal(Replicate(screen), Compose(screen)); // 번개처럼 팔레트가 바뀐 동안에는 논리 색을 따른다.
        entries[9] = new((byte)(9 * 7), (byte)(9 * 13), 9, 0); screen.SetPalette(0, 256, entries, true);
        // 현재 팔레트에서 빨강 값이 원래 팔레트와 다른 색은 빨강과 파랑을 서로 바꾼다.
        for (int i = 0; i < 256; i++) if (entries[i].Red != palette[i].Red) entries[i] = new(entries[i].Blue, entries[i].Green, entries[i].Red, 0);
        screen.Lock(); screen.FillRect(new(11, 6, 12, 7), 9); screen.Unlock();
        Assert.Equal(colors[0], Compose(screen)[at]); Assert.Equal(Replicate(screen)[at + 2], Compose(screen)[at + 2]); // 같은 색으로 덮어도 그림이 비치지 않는다.
    }

    /// <summary>두 배 구름은 원본 구름 버퍼의 이동을 그대로 따라간다. 최근접 두 배 그림이면 항상 논리 화면의 정확한 두 배다.</summary>
    [Fact]
    public void CloudCellsFollowBufferRotation()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file); Screen screen = CreateScreen();
        screen.Enhanced.Shapes = new(Doubled(database), Convert.ToHexStringLower(SHA256.HashData(file)));
        var random = new Random(3); var buffer = new byte[64 * 64]; random.NextBytes(buffer);
        uint[] cells = [.. buffer.Select(value => value * 0x01010101u)]; int[] origin = [.. Enumerable.Range(0, buffer.Length)];
        // 원본처럼 일부 구간만 한 칸씩 밀고 같은 순서로 위치를 옮긴다.
        for (int step = 0; step < 200; step++)
        {
            buffer[^1] = buffer[0]; origin[^1] = origin[0];
            int from = random.Next(1, 3000), length = random.Next(1, 1000);
            Array.Copy(buffer, from, buffer, from - 1, length); Array.Copy(origin, from, origin, from - 1, length);
        }
        var rect = new ScreenRect(3, 5, 60, 41);
        screen.Lock(); screen.BlitBuffer(-2, 1, buffer, 64, rect); screen.EnhanceBlit(-2, 1, cells, origin, 64, rect); screen.Unlock();
        Assert.Equal(Replicate(screen), Compose(screen)); Assert.Contains(origin.Select((value, index) => value - index), shift => shift != 0);
        screen.Lock(); screen.EnhanceBlit(-2, 1, [.. cells.Select(cell => cell & 0xffffff00u | 7)], origin, 64, rect); screen.Unlock();
        Assert.NotEqual(Replicate(screen), Compose(screen)); // 두 배 칸을 실제로 표시한다.
    }

    /// <summary>두 배 커서는 바탕을 되돌린 화면 위에 그려지고, 숨기면 바탕만 남는다.</summary>
    [Fact]
    public void EnhancedCursorKeepsBackground()
    {
        byte[] file = ShapeFile(); var database = new ShapeDatabase(file); Screen screen = CreateScreen();
        screen.Enhanced.Shapes = new(Doubled(database), Convert.ToHexStringLower(SHA256.HashData(file)));
        screen.Lock(); screen.FillRect(new(0, 0, Width, Height), 5); screen.Unlock();
        uint[] before = Compose(screen);
        byte[] indices = [1, 1, 1, 1], opacity = [255, 255, 255, 0];
        var image = new IndexedImage { Width = 2, Height = 2, Indices = indices, Opacity = opacity };
        var large = new EnhancedShape(4, 4, [0, .. Enumerable.Repeat((byte)1, 15)], [255, 255, .. new byte[14]]);
        var overlay = new SoftwareCursorOverlay();
        overlay.Draw(screen, image, new(-1, 3), large); uint[] clipped = Compose(screen);
        Assert.Equal(before, clipped); // 화면 밖으로 나간 두 칸만 불투명하므로 보이는 부분은 바탕 그대로다.
        overlay.Remove(); overlay.Draw(screen, image, new(4, 3), large); uint[] drawn = Compose(screen);
        int at = 6 * Width * 2 + 8;
        Assert.Equal(0xff000000u, drawn[at]); Assert.Equal(0xffffffffu, drawn[at + 1]); Assert.Equal(2, drawn.Where((color, index) => color != before[index]).Count());
        overlay.Remove(); Assert.Equal(before, Compose(screen));
    }

    /// <summary>넓이 평균 축소는 단색을 바꾸지 않고, 정수 배에서는 정확한 평균이며, 3/4에서는 가중치 합이 1이다.</summary>
    [Fact]
    public void ReductionUsesExactAreaAverages()
    {
        var resample = new EnhancedResample();
        // BGRA 바이트 배열을 32비트 색 값 배열로 바꾼다.
        uint[] Colors(byte[] bytes) => System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(bytes).ToArray();
        Assert.All(Colors(resample.Reduce(Enumerable.Repeat(0xffc86432u, 64).ToArray(), 8, 8, 6, 6)), color => Assert.Equal(0xffc86432u, color));
        Assert.Equal([0xff040404u], Colors(resample.Reduce([0xff000000u, 0xff080808u, 0xff080808u, 0xff000000u], 2, 2, 1, 1)));
        Assert.Throws<ArgumentException>(() => resample.Reduce(new uint[4], 2, 2, 3, 2));
    }

    /// <summary>두 배 중간 그림은 논리 중간 그림과 같은 방법·같은 이동을 쓴다. 짝수 이동이면 논리 결과의 정확한 두 배다.</summary>
    [Fact]
    public void ScaledMidpointFollowsLogicalMotion()
    {
        // 보간 시험에 쓰는 논리 화면의 너비와 높이(픽셀)다.
        const int width = 96, height = 64;
        var random = new Random(7);
        var wide = new uint[(width + 16) * height];
        // 카메라 이동 시험에 쓸 넓은 그림을 불투명한 난수 색으로 채운다.
        for (int i = 0; i < wide.Length; i++) wide[i] = 0xff000000u | (uint)random.Next(0x1000000);
        // 가로 이동량만큼 어긋난 창을 잘라 카메라 이동 전후의 그림을 만든다.
        // 넓은 그림에서 지정한 가로 위치부터 화면 너비만큼 잘라 낸 그림을 돌려준다.
        uint[] Window(int left) { var image = new uint[width * height]; for (int y = 0; y < height; y++) Array.Copy(wide, y * (width + 16) + left, image, y * width, width); return image; }
        // 그림을 가로세로 두 배로 복제해 향상 층 크기의 그림을 돌려준다.
        uint[] Double(uint[] image) { var result = new uint[image.Length * 4]; for (int y = 0; y < height * 2; y++) for (int x = 0; x < width * 2; x++) result[y * width * 2 + x] = image[y / 2 * width + x / 2]; return result; }
        // 색 값의 아래 바이트만 취해 보간 입력용 색 번호 배열로 바꾼다.
        byte[] Indices(uint[] image) => [.. image.Select(color => (byte)color)];
        var frames = new FrameInterpolation(); uint[] first = Window(0), second = Window(8), output = new uint[width * height * 4];
        frames.Push(Indices(first), width, width, height, first);
        frames.ScaledMidpoint([], Double(first), output); Assert.Equal(Double(first), output); // 첫 그림은 이력이 없다.
        frames.Push(Indices(second), width, width, height, second);
        frames.ScaledMidpoint(Double(first), Double(second), output);
        Assert.Equal(Double(frames.Midpoint), output); Assert.NotEqual(Double(second), output);
        Assert.Equal(Window(4)[10 * width + 40], output[20 * width * 2 + 80]); // 8픽셀 이동의 중간은 4픽셀 위치다.
        uint[] faded = [.. second.Select(color => (color >> 1 & 0x7f7f7fu) | 0xff000000u)];
        frames.Push(Indices(second), width, width, height, faded); // 색 번호가 같으면 색만 섞는다.
        frames.ScaledMidpoint(Double(second), Double(faded), output); Assert.Equal(Double(frames.Midpoint), output);
        Assert.Throws<ArgumentException>(() => frames.ScaledMidpoint(Double(second), Double(faded), new uint[4]));
    }
}
