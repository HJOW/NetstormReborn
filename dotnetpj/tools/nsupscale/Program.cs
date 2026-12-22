namespace Netstorm.Upscale;

/// <summary>
/// nsupscale 명령행 진입점이다. 사용법:
/// <c>nsupscale pack --data &lt;게임 데이터&gt; --out &lt;빈 폴더&gt; [--scale 1]</c>,
/// <c>nsupscale verify --data &lt;게임 데이터&gt; --pack &lt;묶음 폴더&gt;</c>.
/// 종료 코드는 0 성공, 1 검사 실패·처리 오류, 2 사용법 오류다. (2.385)
/// </summary>
public static class Program
{
    /// <summary>사용법 안내문이다.</summary>
    private const string Usage = "사용법:\n  nsupscale pack   --data <게임 데이터 폴더> --out <빈 출력 폴더> [--scale 1]\n  nsupscale verify --data <게임 데이터 폴더> --pack <묶음 폴더>";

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
                int scale = options.TryGetValue("--scale", out string? text) ? int.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : 1;
                PackSummary summary = EnhancedPack.Build(options["--data"], options["--out"], scale);
                Console.WriteLine($"셰이프 {summary.ShapeEntries}(서로 다른 {summary.UniqueShapes}), GIF {summary.Gifs}, 커서 {summary.Cursors}, {summary.TotalBytes} 바이트");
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

    /// <summary>명령과 "--이름 값" 쌍을 읽는다. 모르는 이름·빠진 값·필수 값 누락은 false 다.</summary>
    public static bool TryParse(string[] args, out string command, out Dictionary<string, string> options)
    {
        command = args.Length > 0 ? args[0] : "";
        options = new Dictionary<string, string>(StringComparer.Ordinal);
        string[] allowed = command switch
        {
            "pack" => ["--data", "--out", "--scale"],
            "verify" => ["--data", "--pack"],
            _ => [],
        };
        if (allowed.Length == 0 || args.Length % 2 != 1) return false;
        // 이름과 값을 두 개씩 읽는다.
        for (int i = 1; i < args.Length; i += 2)
        {
            if (!allowed.Contains(args[i]) || !options.TryAdd(args[i], args[i + 1])) return false;
        }
        return options.ContainsKey("--data") && options.ContainsKey(command == "pack" ? "--out" : "--pack");
    }
}
