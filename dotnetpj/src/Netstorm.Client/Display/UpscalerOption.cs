// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 Upscaler, UpscalerOption 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>큰 출력 해상도에서 화면을 확대하는 방법이다.</summary>
/// <remarks>2026-12-28 DN-FSR31-5(2.491)에서 사용자 지시로 추가했다. 게임이 속도를 보고 스스로 바꾸지 않는다.</remarks>
public enum Upscaler
{
    /// <summary>여러 화면을 모아 확대하는 FSR 3.1이다. 기본값이며 GPU를 더 쓴다.</summary>
    Fsr31,

    /// <summary>한 화면만 확대하는 FSR 1.0이다. 느린 GPU에서도 가볍다.</summary>
    Fsr1,
}

/// <summary>
/// 업스케일링 방법의 설정 키·명령·표시 문구다.
/// 사용법: 옵션 메뉴와 화면 출력이 같은 해석을 쓰도록 이 형식만 거친다.
/// </summary>
/// <remarks>2026-12-28 DN-FSR31-5(2.491)에서 추가했다. 원본·cpppj에는 없는 설정이라 번역 문구도 여기에 둔다.</remarks>
public static class UpscalerOption
{
    /// <summary>options.cfg의 키다. 값은 "fsr31" 또는 "fsr1"이며 누락·무효 값은 FSR 3.1이다.</summary>
    public const string ConfigKey = "upscaler";

    /// <summary>선택 명령의 접두다. 인자는 설정 값과 같다.</summary>
    private const string TargetPrefix = "patch1101.setupscaler(";

    /// <summary>메뉴에 나오는 순서다. 기본값이 먼저 온다.</summary>
    public static IReadOnlyList<Upscaler> Choices { get; } = [Upscaler.Fsr31, Upscaler.Fsr1];

    /// <summary>설정 문자열을 해석한다. 대소문자와 앞뒤 공백은 무시한다.</summary>
    /// <param name="value">저장된 문자열이며 없으면 null이다.</param>
    public static Upscaler Parse(string? value) =>
        string.Equals(value?.Trim(), ToConfig(Upscaler.Fsr1), StringComparison.OrdinalIgnoreCase) ? Upscaler.Fsr1 : Upscaler.Fsr31;

    /// <summary>설정 파일과 명령에 쓰는 값이다.</summary>
    /// <param name="upscaler">저장할 방법이다.</param>
    public static string ToConfig(Upscaler upscaler) => upscaler == Upscaler.Fsr1 ? "fsr1" : "fsr31";

    /// <summary>고유 이름이라 번역하지 않는 메뉴 표기다.</summary>
    /// <param name="upscaler">표시할 방법이다.</param>
    public static string Name(Upscaler upscaler) => upscaler == Upscaler.Fsr1 ? "FSR 1.0" : "FSR 3.1";

    /// <summary>메뉴가 보내는 Tell 대상 문자열을 만든다.</summary>
    /// <param name="upscaler">고른 방법이다.</param>
    public static string Target(Upscaler upscaler) => $"Patch1101.SetUpscaler({ToConfig(upscaler)})";

    /// <summary>"Patch1101.SetUpscaler(fsr31|fsr1)"만 해석한다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>해석한 방법이며 다른 대상이면 null이다.</returns>
    public static Upscaler? ParseTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.StartsWith(TargetPrefix, StringComparison.OrdinalIgnoreCase) || target[^1] != ')') return null;
        string argument = target[TargetPrefix.Length..^1];
        // 두 설정 값과 정확히 같은 인자만 명령으로 인정한다.
        foreach (Upscaler upscaler in Choices)
            if (string.Equals(argument, ToConfig(upscaler), StringComparison.OrdinalIgnoreCase)) return upscaler;
        return null;
    }

    /// <summary>옵션 메뉴 행의 현재 언어 표기다.</summary>
    /// <param name="language">원문 언어 번호다(2 프랑스어·3 독일어·4 스페인어·5 일본어·7 한국어, 그 밖은 영어).</param>
    public static string MenuLabel(uint language) => language switch
    {
        ProductPresentation.FrenchLanguage => "Mise à l'échelle",
        ProductPresentation.GermanLanguage => "Hochskalierung",
        ProductPresentation.SpanishLanguage => "Método de escalado",
        ProductPresentation.JapaneseLanguage => "アップスケーリング方式",
        ProductPresentation.KoreanLanguage => "업스케일링 방법",
        _ => "Upscaling Method",
    };
}
