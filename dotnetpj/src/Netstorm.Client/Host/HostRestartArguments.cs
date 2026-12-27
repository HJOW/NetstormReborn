// 해상도나 그래픽 모드를 바꾸려고 게임을 다시 실행할 때 넘길 인자를 정한다. 2026-12-19 2.321에서 추가했고 2026-12-22 DN-GFX-7에서 그래픽 모드를 더했다.
namespace Netstorm.Client.Host;

/// <summary>다시 실행에서 저장한 해상도·그래픽 모드·업스케일링 방법을 덮어쓰거나 자동 조작을 반복하는 인자를 뺀다.</summary>
public static class HostRestartArguments
{
    /// <summary>값을 하나 가지며 통째로 빼는 인자다.</summary>
    private static readonly string[] Dropped = ["--width", "--height", "--ui-script", "--ui-report"];

    /// <summary>원래 인자에서 크기·자동 조작 인자와 --set의 크기·그래픽 모드·업스케일링 방법 항목을 뺀다.</summary>
    /// <param name="arguments">실행 파일 이름을 뺀 원래 인자다.</param>
    /// <returns>다시 실행에 넘길 인자다.</returns>
    public static IReadOnlyList<string> Filter(IEnumerable<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var result = new List<string>();
        using var source = arguments.GetEnumerator();
        // 값을 함께 소비해야 하므로 열거자를 직접 옮긴다.
        while (source.MoveNext())
        {
            string argument = source.Current;
            if (Dropped.Contains(argument)) { source.MoveNext(); continue; }
            if (argument == "--set")
            {
                if (!source.MoveNext()) break;
                string kept = string.Join(';', source.Current.Split(';').Where(pair =>
                    !pair.StartsWith("SCREENW=", StringComparison.OrdinalIgnoreCase) && !pair.StartsWith("SCREENH=", StringComparison.OrdinalIgnoreCase)
                    && !pair.StartsWith(Display.GraphicsApiOption.ConfigKey + "=", StringComparison.OrdinalIgnoreCase)
                    && !pair.StartsWith(Display.UpscalerOption.ConfigKey + "=", StringComparison.OrdinalIgnoreCase)));
                if (kept.Length != 0) { result.Add(argument); result.Add(kept); }
                continue;
            }
            result.Add(argument);
        }
        return result;
    }
}
