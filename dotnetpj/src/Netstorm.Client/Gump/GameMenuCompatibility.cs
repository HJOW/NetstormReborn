using System.Text;
using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 원본에 없던 Options 하위 호환 행의 같은 목록을 제품·검사가 공유한다.

// 인게임 Options의 원본 외 호환 행 목록이다.
public static class GameMenuCompatibility
{
    /// <summary>원본 세 행 뒤에 추가하는 1280 폭 네 화면비다. 그래픽 크기는 그대로다.</summary>
    /// <remarks>사용법은 게임 메뉴 작성이 호환 해상도 체크 행을 쓸 때 빌린다. 근거: cpppj ScreenResolutions.h의 kCompatibilityScreenResolutions다.</remarks>
    public static IReadOnlyList<(uint Width, uint Height)> Resolutions { get; } =
        [(1280, 720), (1280, 800), (1280, 960), (1280, 1024)];

    /// <summary>설정의 UTF-8 문자열을 원본 글꼴 바이트로 되돌린다.</summary>
    /// <param name="text">표시할 언어 이름이다.</param>
    /// <returns>원문 글꼴 바이트의 Latin1 문자열이다.</returns>
    /// <remarks>사용법은 호환 언어 행 라벨을 만들 때 호출한다. 근거: cpppj UberGump.cpp의 FontBytes다.</remarks>
    public static string FontBytes(string text) => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(text));

    /// <summary>옵션 메뉴 Language 하위 메뉴 항목이다. 영어(원문 번호0/1)와 한국어를 각 언어 자신의 이름으로 보이고 현재 언어에 체크한다.</summary>
    /// <param name="current">현재 언어 번호다. 0과 1은 둘 다 영어에 체크한다.</param>
    /// <returns>원문 번호 순이 아닌 표시 순서(영어·한국어·일본어·독일어·프랑스어·스페인어)의 여섯 행이다.</returns>
    /// <remarks>사용법은 게임 메뉴 작성이 호환 언어 체크 행을 쓸 때 빌린다. 근거: cpppj UberGump.cpp의 LanguageMenuChoices다. 원문 번호와 기존 세 언어 설정을 보존한다.</remarks>
    public static IReadOnlyList<GameMenuLanguage> LanguageChoices(uint current) =>
    [
        new(FontBytes("English"), 0u, current is 0 or 1),
        new(FontBytes("한국어"), 7u, current == 7),
        new(FontBytes("日本語"), 5u, current == 5),
        new(FontBytes("Deutsch"), 3u, current == 3),
        new(FontBytes("Français"), 2u, current == 2),
        new(FontBytes("Español"), 4u, current == 4),
    ];
}
