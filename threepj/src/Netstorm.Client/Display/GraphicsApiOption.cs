// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 GraphicsApi, GraphicsApiOption 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>dotnetpj 전용 그래픽 API 선택지다.</summary>
/// <remarks>2026-12-22 DN-GFX-7에서 AGENTS의 Vulkan·DirectX 12 양쪽 지원 요구로 추가했다.</remarks>
public enum GraphicsApi
{
    /// <summary>Vulkan 출력이다. 범용성을 위해 기본값이다.</summary>
    Vulkan,

    /// <summary>DirectX 12 출력이다. Windows에서만 쓴다.</summary>
    DirectX12,
}

/// <summary>
/// 그래픽 API 선택의 설정 키·명령·표시 문구·초기화 시도 순서다.
/// 사용법: 옵션 메뉴와 시작 장치 준비가 같은 해석을 쓰도록 이 형식만 거친다.
/// </summary>
/// <remarks>2026-12-22 DN-GFX-7에서 추가했다. 원본·cpppj에는 없는 dotnetpj 전용 설정이라 번역 문구도 공통 번역 자산이 아닌 여기에 둔다.</remarks>
public static class GraphicsApiOption
{
    /// <summary>options.cfg의 키다. 값은 "vulkan" 또는 "directx12"이며 누락·무효 값은 Vulkan이다.</summary>
    public const string ConfigKey = "graphicsApi";

    /// <summary>선택 명령의 접두다. 인자는 설정 값과 같다.</summary>
    private const string TargetPrefix = "patch1101.setgraphicsapi(";

    /// <summary>메뉴에 나오는 순서다. 기본값이 먼저 온다.</summary>
    public static IReadOnlyList<GraphicsApi> Choices { get; } = [GraphicsApi.Vulkan, GraphicsApi.DirectX12];

    /// <summary>설정 문자열을 해석한다. 대소문자와 앞뒤 공백은 무시한다.</summary>
    /// <param name="value">저장된 문자열이며 없으면 null이다.</param>
    /// <returns>"directx12"만 DirectX 12이고 나머지는 모두 Vulkan이다.</returns>
    public static GraphicsApi Parse(string? value) =>
        string.Equals(value?.Trim(), ToConfig(GraphicsApi.DirectX12), StringComparison.OrdinalIgnoreCase) ? GraphicsApi.DirectX12 : GraphicsApi.Vulkan;

    /// <summary>설정 파일과 명령에 쓰는 값이다.</summary>
    /// <param name="api">저장할 API다.</param>
    public static string ToConfig(GraphicsApi api) => api == GraphicsApi.DirectX12 ? "directx12" : "vulkan";

    /// <summary>고유 이름이라 번역하지 않는 메뉴 표기다.</summary>
    /// <param name="api">표시할 API다.</param>
    public static string Name(GraphicsApi api) => api == GraphicsApi.DirectX12 ? "DirectX 12" : "Vulkan";

    /// <summary>메뉴가 보내는 Tell 대상 문자열을 만든다.</summary>
    /// <param name="api">고른 API다.</param>
    public static string Target(GraphicsApi api) => $"Patch1101.SetGraphicsApi({ToConfig(api)})";

    /// <summary>"Patch1101.SetGraphicsApi(vulkan|directx12)"만 해석한다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>해석한 API이며 다른 대상이면 null이다.</returns>
    public static GraphicsApi? ParseTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.StartsWith(TargetPrefix, StringComparison.OrdinalIgnoreCase) || target[^1] != ')') return null;
        string argument = target[TargetPrefix.Length..^1];
        // 두 설정 값과 정확히 같은 인자만 명령으로 인정한다.
        foreach (GraphicsApi api in Choices)
            if (string.Equals(argument, ToConfig(api), StringComparison.OrdinalIgnoreCase)) return api;
        return null;
    }

    /// <summary>요청한 API에서 시작해 장치를 만들어 볼 순서를 돌려준다.</summary>
    /// <param name="requested">설정에서 읽은 API다.</param>
    /// <returns>Vulkan 요청은 DirectX 12를 복구 후보로 두고, DirectX 12 요청은 다른 API를 대신 고르지 않는다.</returns>
    public static IReadOnlyList<GraphicsApi> Order(GraphicsApi requested) =>
        requested == GraphicsApi.DirectX12 ? [GraphicsApi.DirectX12] : [GraphicsApi.Vulkan, GraphicsApi.DirectX12];

    /// <summary>옵션 메뉴 행의 현재 언어 표기다.</summary>
    /// <param name="language">원문 언어 번호다(2 프랑스어·3 독일어·4 스페인어·5 일본어·7 한국어, 그 밖은 영어).</param>
    public static string MenuLabel(uint language) => language switch
    {
        ProductPresentation.FrenchLanguage => "Mode graphique",
        ProductPresentation.GermanLanguage => "Grafikmodus",
        ProductPresentation.SpanishLanguage => "Modo gráfico",
        ProductPresentation.JapaneseLanguage => "グラフィックモード",
        ProductPresentation.KoreanLanguage => "그래픽 모드",
        _ => "Graphics Mode",
    };

    /// <summary>요청한 API를 쓸 수 없어 다른 출력으로 시작했을 때의 안내 창 본문이다.</summary>
    /// <param name="language">원문 언어 번호다.</param>
    /// <param name="requested">설정에서 요청한 API다.</param>
    /// <param name="actual">실제로 쓰는 API이며 둘 다 못 만들면 null(OpenGL 호환 출력)이다.</param>
    /// <returns>HTML 창 공장에 바로 넘길 수 있는 본문이다.</returns>
    public static string FallbackBody(uint language, GraphicsApi requested, GraphicsApi? actual)
    {
        string wanted = Name(requested), used = actual is { } api ? Name(api) : "OpenGL";
        (string title, string message, string ok) = language switch
        {
            ProductPresentation.FrenchLanguage => ("Mode graphique", $"{wanted} n'est pas disponible.<br>{used} est utilisé à la place.", "OK"),
            ProductPresentation.GermanLanguage => ("Grafikmodus", $"{wanted} ist nicht verfügbar.<br>Stattdessen wird {used} verwendet.", "OK"),
            ProductPresentation.SpanishLanguage => ("Modo gráfico", $"{wanted} no está disponible.<br>Se usa {used} en su lugar.", "OK"),
            ProductPresentation.JapaneseLanguage => ("グラフィックモード", $"{wanted}は使用できません。<br>代わりに{used}を使用します。", "OK"),
            ProductPresentation.KoreanLanguage => ("그래픽 모드", $"{wanted}을 사용할 수 없습니다.<br>대신 {used}을 사용합니다.", "확인"),
            _ => ("Graphics Mode", $"{wanted} is not available.<br>{used} is used instead.", "OK"),
        };
        return $"<h2>{title}</h2>\n<p>{message}\n$Button={ok},Tell,Blank\n";
    }
}
