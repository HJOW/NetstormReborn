using System.Diagnostics;
using Netstorm.Assets;

// 화면 확대 필터의 네임스페이스다. 이 파일에는 RgbaImage, AiUpscaler 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>AI 확대에 넣고 받는 RGBA 그림이다. (2.386, DN-UPTOOL-3)</summary>
/// <param name="Width">폭.</param>
/// <param name="Height">높이.</param>
/// <param name="Data">행 우선 RGBA 바이트.</param>
public sealed record RgbaImage(int Width, int Height, byte[] Data);

/// <summary>
/// 이 PC에 이미 있는 Real-ESRGAN ncnn Vulkan 실행 파일을 호출해 RGB 그림을 2배로 만든다(4배 결과를 2×2 평균으로 줄인다).
/// 도구와 모델은 게임·배포 ZIP에 넣지 않으며 manifest 에 SHA-256 만 남긴다. GPU 결과는 장치마다 비트가 다를 수 있다.
/// 사용법: <c>var ai = new AiUpscaler(실행 파일, 모델 폴더);</c> 뒤 <c>ai.Scale2x(그림 목록)</c>. (2.386)
/// </summary>
public sealed class AiUpscaler
{
    /// <summary>사용하는 모델 이름이다. 실행 파일의 -n 인자와 모델 파일 이름이 된다.</summary>
    public const string ModelName = "realesrgan-x4plus";

    /// <summary>AI에 넣는 최소 변 길이다. 더 작은 그림은 가장자리를 연장한다.</summary>
    private const int MinimumSide = 32;

    /// <summary>모델의 확대 배율이다.</summary>
    private const int ModelScale = 4;

    /// <summary>실행 파일 경로다.</summary>
    private readonly string _tool;

    /// <summary>모델 폴더 경로다.</summary>
    private readonly string _models;

    /// <summary>실행 파일의 SHA-256 이다.</summary>
    public string ToolSha256 { get; }

    /// <summary>모델 가중치(.bin)의 SHA-256 이다.</summary>
    public string ModelSha256 { get; }

    /// <summary>실행 파일과 모델이 있는지 확인하고 SHA 를 기록한다.</summary>
    public AiUpscaler(string toolPath, string modelDirectory)
    {
        _tool = Path.GetFullPath(toolPath);
        _models = Path.GetFullPath(modelDirectory);
        string weights = Path.Combine(_models, ModelName + ".bin");
        if (!File.Exists(_tool)) throw new FileNotFoundException("AI 실행 파일이 없습니다: " + _tool, _tool);
        if (!File.Exists(weights) || !File.Exists(Path.Combine(_models, ModelName + ".param"))) throw new FileNotFoundException("AI 모델이 없습니다: " + weights, weights);
        ToolSha256 = SourceAssets.Sha256(File.ReadAllBytes(_tool));
        ModelSha256 = SourceAssets.Sha256(File.ReadAllBytes(weights));
    }

    /// <summary>그림들을 한 번의 실행으로 2배로 만든다. 입력 순서대로 돌려주며 알파는 무시한다(결과는 불투명).</summary>
    public IReadOnlyList<RgbaImage> Scale2x(IReadOnlyList<RgbaImage> images)
    {
        if (images.Count == 0) return [];
        string root = Directory.CreateTempSubdirectory("nsupscale-ai-").FullName;
        try
        {
            string input = Directory.CreateDirectory(Path.Combine(root, "in")).FullName;
            string output = Directory.CreateDirectory(Path.Combine(root, "out")).FullName;
            // 작은 그림은 연장해 한 폴더에 번호 이름으로 쓴다.
            for (int i = 0; i < images.Count; i++)
            {
                RgbaImage padded = Pad(images[i], Math.Max(MinimumSide, images[i].Width), Math.Max(MinimumSide, images[i].Height));
                File.WriteAllBytes(Path.Combine(input, i.ToString("D6") + ".png"), PngRgba.Write(padded.Width, padded.Height, padded.Data));
            }
            Run(input, output);
            var result = new RgbaImage[images.Count];
            // 4배 결과를 2배로 줄이고 원래 크기만 남긴다.
            for (int i = 0; i < images.Count; i++)
            {
                string path = Path.Combine(output, i.ToString("D6") + ".png");
                if (!File.Exists(path)) throw new IOException("AI 결과가 없습니다: " + path);
                var (width, height, rgba) = PngRgba.Read(File.ReadAllBytes(path));
                int expectedWidth = Math.Max(MinimumSide, images[i].Width) * ModelScale, expectedHeight = Math.Max(MinimumSide, images[i].Height) * ModelScale;
                if (width != expectedWidth || height != expectedHeight) throw new InvalidDataException($"AI 결과 크기가 다릅니다: {width}x{height}");
                result[i] = Halve(new RgbaImage(width, height, rgba), images[i].Width * 2, images[i].Height * 2);
            }
            return result;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>실행 파일을 호출하고 실패하면 표준 오류 끝부분을 담아 예외를 던진다.</summary>
    private void Run(string input, string output)
    {
        var start = new ProcessStartInfo(_tool)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        // 업스케일러 실행에 필요한 인자를 하나씩 인자 목록에 넣는다.
        foreach (string argument in new[] { "-i", input, "-o", output, "-n", ModelName, "-m", _models, "-f", "png" }) start.ArgumentList.Add(argument);
        using Process process = Process.Start(start) ?? throw new IOException("AI 실행 파일을 시작하지 못했습니다.");
        Task<string> log = process.StandardError.ReadToEndAsync();
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            string text = log.Result;
            throw new IOException($"AI 확대 실패(종료 {process.ExitCode}): {text[Math.Max(0, text.Length - 600)..]}");
        }
    }

    /// <summary>오른쪽·아래를 가장자리 색으로 연장해 지정한 크기로 만든다.</summary>
    private static RgbaImage Pad(RgbaImage image, int width, int height)
    {
        if (width == image.Width && height == image.Height) return image;
        var data = new byte[width * height * 4];
        // 칸마다 가장 가까운 원본 칸을 복사한다.
        for (int y = 0; y < height; y++)
            // 넓힌 그림의 칸마다 가장 가까운 원본 RGBA를 복사한다.
            for (int x = 0; x < width; x++)
                Array.Copy(image.Data, (Math.Min(y, image.Height - 1) * image.Width + Math.Min(x, image.Width - 1)) * 4, data, (y * width + x) * 4, 4);
        return new RgbaImage(width, height, data);
    }

    /// <summary>2×2 평균으로 절반 크기를 만들고 왼쪽 위 (width×height)만 남긴다.</summary>
    private static RgbaImage Halve(RgbaImage image, int width, int height)
    {
        var data = new byte[width * height * 4];
        // 출력 칸마다 네 칸을 평균한다.
        for (int y = 0; y < height; y++)
        {
            // 반으로 줄인 그림의 칸을 돌며 2×2 원본 화소를 합친다.
            for (int x = 0; x < width; x++)
            {
                int from = (y * 2 * image.Width + x * 2) * 4, to = (y * width + x) * 4;
                // 빨강·초록·파랑 채널을 평균한다.
                for (int channel = 0; channel < 3; channel++)
                {
                    int sum = image.Data[from + channel] + image.Data[from + 4 + channel]
                        + image.Data[from + image.Width * 4 + channel] + image.Data[from + image.Width * 4 + 4 + channel];
                    data[to + channel] = (byte)((sum + 2) / 4);
                }
                data[to + 3] = 255;
            }
        }
        return new RgbaImage(width, height, data);
    }

    /// <summary>
    /// 색 번호 그림을 AI 입력 RGB로 만든다. 투명 칸은 가까운 불투명 색으로 번지게 채워 어두운 테두리를 막는다.
    /// </summary>
    public static RgbaImage ToInput(IndexedImage image, Palette palette)
    {
        var data = new byte[image.Width * image.Height * 4];
        var filled = new bool[image.Indices.Length];
        // 불투명 칸은 팔레트 색을 쓴다.
        for (int i = 0; i < image.Indices.Length; i++)
        {
            data[i * 4 + 3] = 255;
            if (!image.Opaque[i]) continue;
            Rgb color = palette[image.Indices[i]];
            data[i * 4] = color.R;
            data[i * 4 + 1] = color.G;
            data[i * 4 + 2] = color.B;
            filled[i] = true;
        }
        // 가장자리에서 두 칸까지 이웃의 색을 번지게 한다.
        for (int pass = 0; pass < 2; pass++) Spread(data, filled, image.Width, image.Height);
        return new RgbaImage(image.Width, image.Height, data);
    }

    /// <summary>빈 칸에 상하좌우 이웃 중 처음 찾은 색을 한 번 번지게 한다.</summary>
    private static void Spread(byte[] data, bool[] filled, int width, int height)
    {
        bool[] before = (bool[])filled.Clone();
        // 채워진 상태의 사본을 기준으로 모든 행을 살펴 색을 한 칸 번진다.
        for (int y = 0; y < height; y++)
        {
            // 아직 비어 있는 칸은 이미 채워진 이웃의 색을 가져온다.
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                if (before[i]) continue;
                int from = x > 0 && before[i - 1] ? i - 1 : x + 1 < width && before[i + 1] ? i + 1
                    : y > 0 && before[i - width] ? i - width : y + 1 < height && before[i + width] ? i + width : -1;
                if (from < 0) continue;
                Array.Copy(data, from * 4, data, i * 4, 3);
                filled[i] = true;
            }
        }
    }

    /// <summary>
    /// AI RGB를 원본의 색 번호로 되돌린다. 모양(투명)은 MMPX 2배를 따르고, 색은 해당 원본 칸 둘레 3×3의 색 번호 중
    /// 가장 가까운 것을 고른다. 그래서 새 색 번호가 생기지 않고 소유자 색 범위가 국소적으로 지켜진다.
    /// </summary>
    public static IndexedImage Requantize(IndexedImage source, RgbaImage enhanced, Palette palette)
    {
        IndexedImage shape = Upscalers.Scale2x(source, IndexMethod.Mmpx, palette);
        var indices = new byte[shape.Indices.Length];
        // 불투명 출력 칸마다 후보 중 RGB 거리가 가장 가까운 색 번호를 고른다.
        for (int y = 0; y < shape.Height; y++)
        {
            // 불투명 화소마다 원본 색에 맞는 팔레트 번호를 다시 고른다.
            for (int x = 0; x < shape.Width; x++)
            {
                int target = y * shape.Width + x;
                if (!shape.Opaque[target]) continue;
                int best = shape.Indices[target];
                long bestDistance = Distance(enhanced, target, palette[best]);
                // 원본 칸 둘레의 불투명 색을 후보로 본다.
                for (int dy = -1; dy <= 1; dy++)
                {
                    // 대응하는 원본 화소의 좌우 이웃에서 후보 색을 찾는다.
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int sx = Math.Clamp(x / 2 + dx, 0, source.Width - 1), sy = Math.Clamp(y / 2 + dy, 0, source.Height - 1);
                        int offset = sy * source.Width + sx;
                        if (!source.Opaque[offset]) continue;
                        long distance = Distance(enhanced, target, palette[source.Indices[offset]]);
                        if (distance < bestDistance) (best, bestDistance) = (source.Indices[offset], distance);
                    }
                }
                indices[target] = (byte)best;
            }
        }
        return new IndexedImage(shape.Width, shape.Height, indices, shape.Opaque);
    }

    /// <summary>AI 칸의 색과 팔레트 색의 제곱 거리다.</summary>
    private static long Distance(RgbaImage image, int pixel, Rgb color)
    {
        int r = image.Data[pixel * 4] - color.R, g = image.Data[pixel * 4 + 1] - color.G, b = image.Data[pixel * 4 + 2] - color.B;
        return (long)r * r + (long)g * g + (long)b * b;
    }
}
