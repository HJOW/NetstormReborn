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

    /// <summary>여러 화면을 모아 확대하는 DLSS 4.5다. NVIDIA RTX GPU에서만 고를 수 있다.</summary>
    /// <remarks>2027-01-02 DN-DLSS-2(2.527)에서 추가했다. 다음 세대(5.0 등)는 이 값을 바꾸지 말고 새 값과 새 설정 문자열로 더한다.</remarks>
    Dlss,
}

/// <summary>
/// 업스케일링 방법의 설정 키·명령·표시 문구다.
/// 사용법: 옵션 메뉴와 화면 출력이 같은 해석을 쓰도록 이 형식만 거친다.
/// </summary>
/// <remarks>2026-12-28 DN-FSR31-5(2.491)에서 추가했다. 원본·cpppj에는 없는 설정이라 번역 문구도 여기에 둔다.</remarks>
public static class UpscalerOption
{
    /// <summary>options.cfg의 키다. 값은 "fsr31", "dlss", "fsr1" 가운데 하나이며 누락·무효 값은 FSR 3.1이다. "dlss"는 DLSS 4.5를 뜻한다.</summary>
    public const string ConfigKey = "upscaler";

    /// <summary>선택 명령의 접두다. 인자는 설정 값과 같다.</summary>
    private const string TargetPrefix = "patch1101.setupscaler(";

    /// <summary>메뉴에 나오는 순서다. 기본값이 먼저 온다.</summary>
    public static IReadOnlyList<Upscaler> Choices { get; } = [Upscaler.Fsr31, Upscaler.Dlss, Upscaler.Fsr1];

    /// <summary>설정 문자열을 해석한다. 대소문자와 앞뒤 공백은 무시한다.</summary>
    /// <param name="value">저장된 문자열이며 없으면 null이다.</param>
    public static Upscaler Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "fsr1" => Upscaler.Fsr1,
        "dlss" => Upscaler.Dlss,
        _ => Upscaler.Fsr31,
    };

    /// <summary>지금 쓸 수 없는 방법이 저장돼 있을 때 대신 저장할 값을 구한다.</summary>
    /// <param name="stored">저장된 문자열이며 고른 적이 없으면 null이나 빈 문자열이다.</param>
    /// <param name="available">현재 출력 장치에서 그 방법을 쓸 수 있는지 답하는 함수다. 바꿀 수 있는 값일 때만 부른다.</param>
    /// <returns>바꿔 저장할 "fsr1"이며 그대로 두어야 하면 null이다.</returns>
    /// <remarks>
    /// 고른 적이 없으면 적지 않는다. 그래야 나중에 쓸 수 있게 됐을 때 기본값 FSR 3.1로 돌아온다(cpppj 1608과 같다).
    /// AGENTS 16차의 "사용이 불가능해진 경우는 기본값 (FSR 1.0) 으로 설정을 자동으로 변경한다"에 맞춰 2027-01-01 DN-FSR31-6(2.521)에서 추가했다.
    /// DLSS도 같은 규칙을 따른다. 2027-01-02 DN-DLSS-2(2.527)
    /// </remarks>
    public static string? ReplaceUnavailable(string? stored, Func<Upscaler, bool> available) =>
        !string.IsNullOrWhiteSpace(stored) && Parse(stored) is var upscaler and not Upscaler.Fsr1 && !available(upscaler) ? ToConfig(Upscaler.Fsr1) : null;

    /// <summary>설정 파일과 명령에 쓰는 값이다.</summary>
    /// <param name="upscaler">저장할 방법이다.</param>
    public static string ToConfig(Upscaler upscaler) => upscaler switch { Upscaler.Fsr1 => "fsr1", Upscaler.Dlss => "dlss", _ => "fsr31" };

    /// <summary>고유 이름이라 번역하지 않는 메뉴 표기다. 기술 이름과 판을 함께 적으며 로그에도 쓴다.</summary>
    /// <param name="upscaler">표시할 방법이다.</param>
    /// <remarks>2027-01-03 2.530에서 DLSS에도 판을 적었다(사용자 요청).</remarks>
    public static string Name(Upscaler upscaler) => upscaler switch { Upscaler.Fsr1 => "FSR 1.0", Upscaler.Dlss => "DLSS 4.5", _ => "FSR 3.1" };

    /// <summary>메뉴가 보내는 Tell 대상 문자열을 만든다.</summary>
    /// <param name="upscaler">고른 방법이다.</param>
    public static string Target(Upscaler upscaler) => $"Patch1101.SetUpscaler({ToConfig(upscaler)})";

    /// <summary>"Patch1101.SetUpscaler(fsr31|dlss|fsr1)"만 해석한다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>해석한 방법이며 다른 대상이면 null이다.</returns>
    public static Upscaler? ParseTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.StartsWith(TargetPrefix, StringComparison.OrdinalIgnoreCase) || target[^1] != ')') return null;
        string argument = target[TargetPrefix.Length..^1];
        // 설정 값과 정확히 같은 인자만 명령으로 인정한다.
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
