using Netstorm.Assets;
using Netstorm.Assets.Enhanced;
using Netstorm.Upscale;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 EnhancedPackTests 형식이 있다.
namespace Netstorm.Upscale.Tests;

/// <summary>색 번호 RLE·NSEP·PNG 형식 왕복과 실제 게임 데이터의 배율 1 묶음 검사다. (2.385, DN-UPTOOL-2)</summary>
public class EnhancedPackTests
{
    /// <summary>긴 반복·긴 투명·빈 행을 포함한 고정 씨앗 그림이 RLE 를 거쳐 같은 그림이 된다.</summary>
    [Fact]
    public void RleRoundTripsLongRunsAndTransparency()
    {
        var random = new Random(2385);
        // 여러 크기의 그림을 만들어 왕복한다.
        foreach (int width in new[] { 1, 7, 128, 300, 600 })
        {
            // RLE 왕복 시험에 쓰는 그림의 높이(픽셀)이다.
            const int height = 9;
            var indices = new byte[width * height];
            var opaque = new bool[indices.Length];
            // 행 0 은 비우고, 행 1 은 전부 같은 색, 나머지는 무작위 구간이다.
            for (int y = 1; y < height; y++)
                // 첫 행을 뺀 화소에 단색 행과 무작위 투명·색 구간을 채운다.
                for (int x = 0; x < width; x++)
                {
                    bool solid = y == 1 || random.Next(8) != 0 || x >= 280;
                    opaque[y * width + x] = solid;
                    indices[y * width + x] = (byte)(solid ? y == 1 ? 5 : x / 150 + random.Next(2) : 0);
                }
            var image = new IndexedImage(width, height, indices, opaque);
            IndexedImage decoded = IndexRle.Decode(IndexRle.Encode(image), width, height);
            Assert.Equal(opaque, decoded.Opaque);
            Assert.Equal(indices, decoded.Indices);
        }
    }

    /// <summary>잘린 payload·폭 초과·남는 바이트는 손상으로 거부한다.</summary>
    [Fact]
    public void RleRejectsBrokenPayload()
    {
        Assert.Throws<InvalidDataException>(() => IndexRle.Decode([3], 1, 1));
        Assert.Throws<InvalidDataException>(() => IndexRle.Decode([5, 1, 2, 0], 1, 1));
        Assert.Throws<InvalidDataException>(() => IndexRle.Decode([0, 9], 1, 1));
    }

    /// <summary>NSEP 는 같은 그림의 payload 를 한 번만 적고 항목을 그대로 되돌린다.</summary>
    [Fact]
    public void NsepSharesIdenticalPayloads()
    {
        var first = new NsepEntry(1, 2, -3, -4, 1, 1, [3, 7, 0]);
        var second = first with { Frame = 3, XMin = 5 };
        byte[] file = Nsep.Write(1, [first, second]);
        Assert.Equal(16 + 2 * 24 + 3, file.Length);
        var (scale, entries) = Nsep.Read(file);
        Assert.Equal(1, scale);
        Assert.Equal(new[] { 2, 3 }, entries.Select(e => (int)e.Frame));
        Assert.All(entries, e => Assert.Equal(new byte[] { 3, 7, 0 }, e.Payload));
        Assert.Equal(5, entries[1].XMin);
        file[0] = (byte)'X';
        Assert.Throws<InvalidDataException>(() => Nsep.Read(file));
    }

    /// <summary>RGBA PNG 왕복과 CRC 손상 거부다.</summary>
    [Fact]
    public void PngRoundTripsAndDetectsCorruption()
    {
        byte[] rgba = Enumerable.Range(0, 3 * 2 * 4).Select(i => (byte)(i * 11)).ToArray();
        byte[] png = PngRgba.Write(3, 2, rgba);
        var (width, height, decoded) = PngRgba.Read(png);
        Assert.Equal((3, 2), (width, height));
        Assert.Equal(rgba, decoded);
        png[^13] ^= 1;
        Assert.Throws<InvalidDataException>(() => PngRgba.Read(png));
        // 불투명 그림은 RGB로 쓰고, 부드러운 그림은 필터로 크게 줄어든다.
        byte[] smooth = [.. Enumerable.Range(0, 64 * 48 * 4).Select(i => i % 4 == 3 ? (byte)255 : (byte)(i / 256 * 2 + i % 256 / 4 * (i % 4 + 1)))];
        byte[] small = PngRgba.Write(64, 48, smooth);
        Assert.Equal(2, small[25]); Assert.Equal(6, PngRgba.Write(3, 2, rgba)[25]); Assert.Equal(smooth, PngRgba.Read(small).Rgba); Assert.True(small.Length < 700, small.Length.ToString());
    }

    /// <summary>GIF에 입히는 팔레트는 게임 화면처럼 0번을 검정, 255번을 흰색으로 본다. 파일의 0번은 분홍일 수 있다.</summary>
    [Fact]
    public void DisplayPaletteFixesFirstAndLastColors()
    {
        byte[] file = new byte[0x400];
        // 4바이트마다 둘째 값만 0으로 두어 자홍색 팔레트 파일을 만든다.
        for (int i = 0; i < file.Length; i++) file[i] = i % 4 == 1 ? (byte)0 : (byte)250;
        Palette palette = SourceAssets.DisplayPalette(file);
        Assert.Equal((0, 0, 0), (palette[0].R, palette[0].G, palette[0].B)); Assert.Equal((255, 255, 255), (palette[255].R, palette[255].G, palette[255].B));
        Assert.Equal((250, 0, 250), (palette[1].R, palette[1].G, palette[1].B)); Assert.Equal(palette[1], palette[254]);
    }

    /// <summary>채택안은 지형·초상·창 그림과 단색 그림을 AI에서 빼고 나머지에 AI를 쓴다.</summary>
    [Fact]
    public void AdoptedMethodsExcludeTerrainPortraitsAndSingleColors()
    {
        // 지정 크기의 단색 또는 여러 색 시험 그림을 만드는 지역 함수이다.
        IndexedImage Image(int width, int height, bool mixed) => new(width, height, [.. Enumerable.Range(0, width * height).Select(i => mixed ? (byte)(i % 3) : (byte)7)], [.. Enumerable.Repeat(true, width * height)]);
        // 타입 이름에 해당하는 블록 번호를 돌려주는 지역 함수이다.
        ushort Block(string name) => (ushort)TypeLoadOrder.Names.ToList().IndexOf(name);
        // 해당 타입의 그림에 AI 업스케일을 쓰는지 알려 주는 지역 함수이다.
        bool Ai(string name, IndexedImage image) => ShapeMethods.UsesAi(new SourcePicture(Block(name), 0, 0, 0, image));
        Assert.True(Ai("rainCannon", Image(40, 30, true)));
        Assert.False(Ai("rainCannon", Image(40, 30, false))); Assert.False(Ai("rainCannon", Image(152, 122, true))); Assert.False(Ai("rainCannon", Image(153, 122, true)));
        Assert.True(Ai("rainCannon", Image(151, 122, true)));
        Assert.All(ShapeMethods.Terrain.Concat(ShapeMethods.Interface), name => { Assert.Contains(name, TypeLoadOrder.Names); Assert.False(Ai(name, Image(40, 30, true))); });
        Assert.Equal("", ShapeMethods.TypeName(TypeLoadOrder.Names.Count));
    }

    /// <summary>실제 게임 데이터의 배율 1 묶음이 검사를 통과하고, 두 번 만든 결과가 같으며, 손상을 찾아낸다.</summary>
    [Fact]
    public void ScaleOnePackMatchesOriginalAndIsDeterministic()
    {
        string data = GameDataLocator.FindDataDirectory() ?? throw new DirectoryNotFoundException("게임 데이터가 없습니다.");
        string root = Directory.CreateTempSubdirectory("nsupscale-").FullName;
        try
        {
            string first = Path.Combine(root, "a"), second = Path.Combine(root, "b");
            PackSummary summary = EnhancedPack.Build(data, first, PackOptions.Copy);
            EnhancedPack.Build(data, second, PackOptions.Copy);
            Assert.Equal((3692, 34, 18), (summary.ShapeEntries, summary.Gifs, summary.Cursors));
            Assert.Empty(EnhancedPack.Verify(data, first));
            // 두 묶음의 파일 목록과 내용이 같다.
            string[] names = Directory.GetFiles(first, "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(first, p)).Order(StringComparer.Ordinal).ToArray();
            Assert.Equal(names, Directory.GetFiles(second, "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(second, p)).Order(StringComparer.Ordinal));
            Assert.All(names, name => Assert.Equal(File.ReadAllBytes(Path.Combine(first, name)), File.ReadAllBytes(Path.Combine(second, name))));
            // 빈 폴더가 아니면 덮어쓰지 않는다.
            Assert.Throws<IOException>(() => EnhancedPack.Build(data, first, PackOptions.Copy));
            // 출력 한 바이트를 바꾸면 SHA 검사가 잡는다.
            string shapes = Path.Combine(first, "shapes.nsep");
            byte[] bytes = File.ReadAllBytes(shapes);
            bytes[^2] ^= 1;
            File.WriteAllBytes(shapes, bytes);
            Assert.Contains("출력 SHA-256 이 다릅니다: shapes.nsep", EnhancedPack.Verify(data, first));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>필수 값이 없거나 모르는 이름이 있으면 사용법 오류다.</summary>
    [Fact]
    public void ParsesCommandLine()
    {
        Assert.True(Program.TryParse(["pack", "--data", "d", "--out", "o"], out string command, out var options));
        Assert.Equal(("pack", "o"), (command, options["--out"]));
        Assert.True(Program.TryParse(["verify", "--data", "d", "--pack", "p"], out _, out _));
        Assert.False(Program.TryParse(["pack", "--data", "d"], out _, out _));
        Assert.False(Program.TryParse(["pack", "--data", "d", "--out"], out _, out _));
        Assert.False(Program.TryParse(["pack", "--data", "d", "--out", "o", "--bogus", "1"], out _, out _));
        Assert.False(Program.TryParse([], out _, out _));
    }
}
