// 화면 확대 필터의 네임스페이스다. 이 파일에는 Program 형식이 있다.
namespace Netstorm.Upscale;

/// <summary>
/// nsupscale 명령행 진입점이다. 사용법:
/// <c>nsupscale pack --data &lt;게임 데이터&gt; --out &lt;빈 폴더&gt; [--scale 1|2] [--shapes|--gifs|--cursors 방식]</c>
/// (방식 nearest·epx·mmpx·realesrgan-x4plus, AI 는 <c>--ai-tool</c>·<c>--ai-models</c> 필요),
/// (셰이프는 채택안 adopted 도 있다), <c>nsupscale list --data &lt;게임 데이터&gt;</c>(셰이프 블록·프레임 크기),
/// <c>nsupscale verify --data &lt;게임 데이터&gt; --pack &lt;묶음 폴더&gt;</c>,
/// <c>nsupscale sheet --data &lt;게임 데이터&gt; --out &lt;PNG&gt; [--ai-tool … --ai-models …]</c>(방식 비교 시트).
/// 종료 코드는 0 성공, 1 검사 실패·처리 오류, 2 사용법 오류다. (2.385)
/// </summary>
public static class Program
{
    /// <summary>사용법 안내문이다.</summary>
    private const string Usage = "사용법:\n  nsupscale pack   --data <게임 데이터 폴더> --out <빈 출력 폴더> [--scale 1|2]\n"
        + "                   [--shapes nearest|epx|mmpx|realesrgan-x4plus|adopted] [--gifs 같은 목록] [--cursors nearest|epx|mmpx]\n"
        + "                   [--ai-tool <realesrgan-ncnn-vulkan.exe> --ai-models <models 폴더>]\n"
        + "  nsupscale verify --data <게임 데이터 폴더> --pack <묶음 폴더>\n"
        + "  nsupscale list   --data <게임 데이터 폴더>\n"
        + "  nsupscale sheet  --data <게임 데이터 폴더> --out <비교 시트.png> [--ai-tool ... --ai-models ...]";

    /// <summary>명령을 실행하고 종료 코드를 돌려준다.</summary>
    public static int Main(string[] args)
    {
        if (!TryParse(args, out string command, out Dictionary<string, string> options))
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }
        try
        {
            if (command == "pack")
            {
                PackSummary summary = EnhancedPack.Build(options["--data"], options["--out"], PackFrom(options));
                Console.WriteLine($"셰이프 {summary.ShapeEntries}(서로 다른 {summary.UniqueShapes}), GIF {summary.Gifs}, 커서 {summary.Cursors}, {summary.TotalBytes} 바이트");
                return 0;
            }
            if (command == "list")
            {
                // 블록마다 타입 이름과 프레임 크기를 한 줄로 쓴다.
                foreach (var block in SourceAssets.Load(options["--data"]).Shapes.GroupBy(picture => picture.Block))
                    Console.WriteLine($"{block.Key}\t{ShapeMethods.TypeName(block.Key)}\t" + string.Join(' ', block.Select(p => $"{p.Frame}:{p.Image.Width}x{p.Image.Height}")));
                return 0;
            }
            if (command == "sheet")
            {
                int rows = ComparisonSheet.Write(options["--data"], options["--out"], AiFrom(options));
                Console.WriteLine($"비교 {rows}행: {options["--out"]}");
                return 0;
            }
            IReadOnlyList<string> problems = EnhancedPack.Verify(options["--data"], options["--pack"]);
            // 문제를 앞에서부터 몇 개만 보여 준다.
            foreach (string problem in problems.Take(20)) Console.Error.WriteLine(problem);
            Console.WriteLine(problems.Count == 0 ? "검사 통과" : $"검사 실패 {problems.Count}건");
            return problems.Count == 0 ? 0 : 1;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or NotSupportedException or FormatException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    /// <summary>명령행 값에서 묶음 설정을 만든다. 배율 2의 방식 기본값은 셰이프·커서 mmpx, GIF mmpx 다.</summary>
    public static PackOptions PackFrom(Dictionary<string, string> options)
    {
        int scale = options.TryGetValue("--scale", out string? text) ? int.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : 1;
        string fallback = scale == 1 ? PackOptions.CopyMethod : "mmpx";
        return new PackOptions(scale, options.GetValueOrDefault("--shapes", fallback), options.GetValueOrDefault("--gifs", fallback),
            options.GetValueOrDefault("--cursors", fallback), AiFrom(options));
    }

    /// <summary>AI 도구와 모델 경로가 모두 있으면 어댑터를 만든다.</summary>
    private static AiUpscaler? AiFrom(Dictionary<string, string> options) =>
        options.TryGetValue("--ai-tool", out string? tool) && options.TryGetValue("--ai-models", out string? models) ? new AiUpscaler(tool, models) : null;

    /// <summary>명령과 "--이름 값" 쌍을 읽는다. 모르는 이름·빠진 값·필수 값 누락은 false 다.</summary>
    public static bool TryParse(string[] args, out string command, out Dictionary<string, string> options)
    {
        command = args.Length > 0 ? args[0] : "";
        options = new Dictionary<string, string>(StringComparer.Ordinal);
        string[] allowed = command switch
        {
            "pack" => ["--data", "--out", "--scale", "--shapes", "--gifs", "--cursors", "--ai-tool", "--ai-models"],
            "verify" => ["--data", "--pack"],
            "list" => ["--data"],
            "sheet" => ["--data", "--out", "--ai-tool", "--ai-models"],
            _ => [],
        };
        if (allowed.Length == 0 || args.Length % 2 != 1) return false;
        // 이름과 값을 두 개씩 읽는다.
        for (int i = 1; i < args.Length; i += 2)
        {
            if (!allowed.Contains(args[i]) || !options.TryAdd(args[i], args[i + 1])) return false;
        }
        return options.ContainsKey("--data") && (command == "list" || options.ContainsKey(command == "verify" ? "--pack" : "--out"));
    }
}
