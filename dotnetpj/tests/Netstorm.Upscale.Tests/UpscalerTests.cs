using Netstorm.Assets;
using Netstorm.Assets.Enhanced;
using Netstorm.Upscale;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 UpscalerTests 형식이 있다.
namespace Netstorm.Upscale.Tests;

/// <summary>색 번호 확대 규칙과 AI 되돌림·배율 2 묶음 검사다. (2.386, DN-UPTOOL-3)</summary>
public class UpscalerTests
{
    /// <summary>검사용 회색조 팔레트(색 번호 = 밝기)다.</summary>
    private static Palette Gray() => new(Enumerable.Range(0, 256).Select(i => new Rgb((byte)i, (byte)i, (byte)i)).ToArray());

    /// <summary>문자 표로 그림을 만든다. '.' 은 투명, 숫자·문자는 색 번호(16진)다.</summary>
    private static IndexedImage Art(params string[] rows)
    {
        int width = rows[0].Length;
        var indices = new byte[width * rows.Length];
        var opaque = new bool[indices.Length];
        // 문자마다 칸을 채운다.
        for (int y = 0; y < rows.Length; y++)
            // 문자 그림의 '.'이 아닌 칸을 팔레트 번호와 불투명 화소로 옮긴다.
            for (int x = 0; x < width; x++)
            {
                if (rows[y][x] == '.') continue;
                indices[y * width + x] = (byte)(Convert.ToInt32(rows[y][x].ToString(), 16) * 16);
                opaque[y * width + x] = true;
            }
        return new IndexedImage(width, rows.Length, indices, opaque);
    }

    /// <summary>그림을 문자 표로 되돌린다.</summary>
    private static string[] Text(IndexedImage image) => Enumerable.Range(0, image.Height).Select(y => new string(Enumerable.Range(0, image.Width)
        .Select(x => image.Opaque[y * image.Width + x] ? "0123456789abcdef"[image.Indices[y * image.Width + x] / 16] : '.').ToArray())).ToArray();

    /// <summary>EPX 는 계단 모서리를 채우고 평평한 곳은 복제한다.</summary>
    [Fact]
    public void EpxRoundsDiagonalCorners()
    {
        IndexedImage result = Upscalers.Scale2x(Art("1..", ".1.", "..1"), IndexMethod.Epx, Gray());
        // 손으로 계산한 값이다. 그림 밖을 가장자리로 연장하므로 양 끝 모서리는 안쪽처럼 처리된다.
        Assert.Equal(["11....", "1.1...", ".111..", "..111.", "...1.1", "....11"], Text(result));
        Assert.Equal(["1122", "1122"], Text(Upscalers.Scale2x(Art("12"), IndexMethod.Nearest, Gray())));
    }

    /// <summary>MMPX 는 대각선을 끊지 않고 잇는다. 색 번호는 새로 만들지 않는다.</summary>
    [Fact]
    public void MmpxKeepsPaletteAndSmoothsDiagonals()
    {
        IndexedImage source = Art(".....", ".3...", "..3..", "...3.", ".....");
        IndexedImage result = Upscalers.Scale2x(source, IndexMethod.Mmpx, Gray());
        Assert.Equal((10, 10), (result.Width, result.Height));
        Assert.All(Enumerable.Range(0, result.Indices.Length), i => Assert.True(!result.Opaque[i] || result.Indices[i] == 48));
        // 대각선 사이 칸(원본 1,2 의 오른쪽 위)이 채워져 계단이 완만해진다.
        Assert.True(result.Opaque[3 * 10 + 4] || result.Opaque[4 * 10 + 3]);
    }

    /// <summary>모든 방식의 결과는 원본 둘레의 색 번호와 투명만 쓴다(무작위 그림).</summary>
    [Fact]
    public void IndexMethodsOnlyCopyNeighborValues()
    {
        var random = new Random(2386);
        var indices = new byte[20 * 17];
        var opaque = new bool[indices.Length];
        // 적은 색과 투명이 섞인 그림이어야 규칙이 자주 발동한다.
        for (int i = 0; i < indices.Length; i++)
        {
            opaque[i] = random.Next(4) != 0;
            indices[i] = (byte)(opaque[i] ? 1 + random.Next(3) : 0);
        }
        var source = new IndexedImage(20, 17, indices, opaque);
        // 방식마다 검사한다.
        foreach (IndexMethod method in Enum.GetValues<IndexMethod>())
        {
            IndexedImage big = Upscalers.Scale2x(source, method, Gray());
            // 확대 결과의 모든 화소를 검사한다.
            for (int y = 0; y < big.Height; y++)
                // 현재 행의 각 화소가 원본 이웃에서 복사된 값인지 확인한다.
                for (int x = 0; x < big.Width; x++)
                {
                    int t = y * big.Width + x;
                    bool found = false;
                    // 대응하는 원본 화소의 위아래 이웃 행을 살핀다.
                    for (int dy = -1; dy <= 1; dy++)
                        // 좌우 이웃 가운데 색과 투명도가 같은 화소가 있는지 찾는다.
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int s = Math.Clamp(y / 2 + dy, 0, 16) * 20 + Math.Clamp(x / 2 + dx, 0, 19);
                            found |= source.Opaque[s] == big.Opaque[t] && (!big.Opaque[t] || source.Indices[s] == big.Indices[t]);
                        }
                    Assert.True(found, $"{method} ({x},{y})");
                }
        }
    }

    /// <summary>AI 색 되돌림은 MMPX 모양을 따르고 둘레 색 번호 중 가까운 것을 고른다.</summary>
    [Fact]
    public void RequantizeUsesOnlyLocalColors()
    {
        IndexedImage source = Art("18", "..");
        // AI 결과를 전부 밝기 100 으로 두면 16·128 중 128 쪽(차이 28)이 가깝다.
        var enhanced = new RgbaImage(4, 4, Enumerable.Range(0, 64).Select(i => (byte)(i % 4 == 3 ? 255 : 100)).ToArray());
        IndexedImage result = AiUpscaler.Requantize(source, enhanced, Gray());
        IndexedImage shape = Upscalers.Scale2x(source, IndexMethod.Mmpx, Gray());
        Assert.Equal(shape.Opaque, result.Opaque);
        Assert.All(Enumerable.Range(0, 16).Where(i => result.Opaque[i]), i => Assert.Equal(128, result.Indices[i]));
    }

    /// <summary>AI 없이도 비교 시트와 확대 시트를 만든다(셰이프 12·타일 1·GIF 3행).</summary>
    [Fact]
    public void ComparisonSheetWritesActualSizeAndZoom()
    {
        string data = GameDataLocator.FindDataDirectory() ?? throw new DirectoryNotFoundException("게임 데이터가 없습니다.");
        string root = Directory.CreateTempSubdirectory("nsupscale-sheet-").FullName;
        try
        {
            string path = Path.Combine(root, "sheet.png");
            Assert.Equal(16, ComparisonSheet.Write(data, path, null));
            var (width, height, _) = PngRgba.Read(File.ReadAllBytes(path));
            Assert.True(width > 0 && height > 0);
            Assert.True(File.Exists(Path.Combine(root, "sheet-zoom.png")));
            Assert.True(Program.TryParse(["sheet", "--data", "d", "--out", "o"], out _, out _));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>AI 입력은 투명 칸을 이웃 색으로 채워 검은 테두리를 막는다.</summary>
    [Fact]
    public void AiInputBleedsColorIntoTransparency()
    {
        RgbaImage input = AiUpscaler.ToInput(Art("8..."), Gray());
        Assert.Equal(new byte[] { 128, 128, 128, 255 }, input.Data.AsSpan(4, 4).ToArray());
        Assert.Equal(new byte[] { 128, 128, 128, 255 }, input.Data.AsSpan(8, 4).ToArray());
        Assert.Equal(new byte[] { 0, 0, 0, 255 }, input.Data.AsSpan(12, 4).ToArray());
    }

    /// <summary>실제 게임 데이터의 MMPX 2배 묶음이 좌표 2배·둘레 색 검사를 통과하고 다시 만들면 같다.</summary>
    [Fact]
    public void ScaleTwoPackIsValidAndDeterministic()
    {
        string data = GameDataLocator.FindDataDirectory() ?? throw new DirectoryNotFoundException("게임 데이터가 없습니다.");
        string root = Directory.CreateTempSubdirectory("nsupscale2-").FullName;
        try
        {
            var options = new PackOptions(2, "mmpx", "epx", "mmpx");
            string first = Path.Combine(root, "a"), second = Path.Combine(root, "b");
            EnhancedPack.Build(data, first, options);
            EnhancedPack.Build(data, second, options);
            Assert.Empty(EnhancedPack.Verify(data, first));
            // 출력이 비트까지 같다.
            foreach (string path in Directory.GetFiles(first, "*", SearchOption.AllDirectories))
                Assert.Equal(File.ReadAllBytes(path), File.ReadAllBytes(Path.Combine(second, Path.GetRelativePath(first, path))));
            PackManifest manifest = PackManifest.Parse(File.ReadAllBytes(Path.Combine(first, "manifest.json")));
            Assert.Equal(["epx", "mmpx"], manifest.Methods.Select(m => m.Id));
            Assert.Throws<NotSupportedException>(() => EnhancedPack.Build(data, Path.Combine(root, "c"), new PackOptions(2, "copy", "mmpx", "mmpx")));
            Assert.Throws<NotSupportedException>(() => EnhancedPack.Build(data, Path.Combine(root, "d"), new PackOptions(2, PackOptions.AiMethod, "mmpx", "mmpx")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
