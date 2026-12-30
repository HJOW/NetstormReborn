// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 FrameQualityOption 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>
/// 출력 프레임 품질(기본 0 / 향상 1)의 설정 키와 명령 해석이다.
/// 근거: cpppj client/FrameRateOption.cpp(제품1390). 2026-12-19 2.317에서 옛 숫자 FPS 선택을 대신해 추가했다.
/// </summary>
public static class FrameQualityOption
{
    /// <summary>options.cfg의 키다. 누락·무효 값은 기본이다.</summary>
    public const string ConfigKey = "frameQuality";

    /// <summary>원본 게임과 같은 출력이다.</summary>
    public const int Basic = 0;

    /// <summary>원본 논리를 그대로 두고 중간 그림을 더 보여 준다.</summary>
    public const int Enhanced = 1;

    /// <summary>두 모드가 함께 쓰는 원본 논리 프레임 수다.</summary>
    public const int LogicFramesPerSecond = 75;

    /// <summary>설정 문자열을 해석한다. "1"만 향상이며 "1.5"·"1bad" 같은 값은 기본이다.</summary>
    /// <param name="value">저장된 문자열이며 없으면 null이다.</param>
    public static int Parse(string? value) => value?.Trim() == "1" ? Enhanced : Basic;

    /// <summary>"Patch1101.SetFrameQuality(0|1)"만 해석한다. 옛 FPS 숫자·부호·공백은 명령으로 인정하지 않는다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>해석한 모드이며 다른 대상이면 null이다.</returns>
    public static int? ParseTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        // 프레임 품질을 설정하는 명령의 앞부분 문자열이다.
        const string prefix = "patch1101.setframequality(";
        if (target.Length != prefix.Length + 2 || !target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || target[^1] != ')') return null;
        return target[^2] switch { '0' => Basic, '1' => Enhanced, _ => null };
    }
}
