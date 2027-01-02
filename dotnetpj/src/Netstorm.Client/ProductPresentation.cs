using Netstorm.Core.Original;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 ProductPresentation, EuropeanText 형식이 있다.
namespace Netstorm.Client;

/// <summary>
/// 사용자 요청의 제품 표기는 원본 데이터 판본과 분리하고 같은 HTML·Config·Tell 경로를 사용한다
/// (cpppj <c>client/ProductPresentation.cpp</c>의 제품 전용 표시 경계).
/// </summary>
/// <remarks>2026-11-03 11.01 요구에서 추가했다. 원본 파일에 쓰지 않는 제품 전용 표시 경계다.</remarks>
public static class ProductPresentation
{
    /// <summary>추가 Credits의 고정 본문이며 기존 HTML 창 공장을 그대로 사용한다.</summary>
    /// <remarks>2026-11-03 11.01 요구에서 추가했고, 2026-11-11 0.342에서 cpppj 제품 1291의 Copyright 2026 HJOW 줄을 반영했다.</remarks>
    public const string PatchCreditsBody = "[Credits]\n<background=\"nsstart\">\n<h2>{H2}NetStorm 11.01 Patch Credits</h2>\n<p>{Text}\nVersion: {version}<br>\nDevelopment and Netstorm 11.01 patch: HJOW.<br>\nCopyright 2026 HJOW<br>\n<p>\nDeveloped with AI assistance using OpenAI Codex and ChatGPT.<br>\nAI was used to assist analysis, programming, documentation, and verification.<br>\n<p>\nThe original game creators are acknowledged in the original Credits entries.\n$Button=Back,Tell,Credits\n$Button=Cancel,Tell,Blank\n";

    /// <summary>패치 크레딧의 버튼 위에 더할 그래픽 기술 표기다. 비어 있으면 더하지 않는다.</summary>
    /// <remarks>배포본에 그 기술이 들어 있을 때만 게임이 시작하면서 정한다. 고유 표기라 번역하지 않는다. 2027-01-02 DN-DLSS-3(2.527)에서 NVIDIA 표기용으로 추가했다.</remarks>
    public static string GraphicsNotice { get; set; } = "";

    /// <summary>새 Credits 항목의 표시 이름이다.</summary>
    public const string PatchCreditsLabel = "Netstorm 11.01 Patch Credits";

    /// <summary>원문 언어 번호의 한국어다. cpppj <c>client/LanguageOptions.h</c>와 같은 값이다.</summary>
    /// <remarks>2026-11-11 0.358에서 11차·13차 언어 분기에 썼다.</remarks>
    public const uint KoreanLanguage = 7;

    /// <summary>원문 언어 번호의 일본어다. cpppj <c>client/LanguageOptions.h</c>와 같은 값이다.</summary>
    /// <remarks>2026-11-11 0.358에서 11차·13차 언어 분기에 썼다.</remarks>
    public const uint JapaneseLanguage = 5;

    /// <summary>한국어 모드의 11.01 패치 크레딧 본문이다. 영어 본문과 같은 구성이며 새 항목 이름과 제목은 사용자 지정 표기를 따른다.</summary>
    /// <remarks>2026-11-11 0.358에서 cpppj 제품 1291 이후의 K4 번역본을 반영했다. 한국어 UI 글꼴로 표시한다.</remarks>
    public const string PatchCreditsKoreanBody = "<background=\"nsstart\">\n<h2>{H2}NetStorm 11.01 패치 크레딧</h2>\n<p>{Text}\n버전: {version}<br>\n개발 및 NetStorm 11.01 패치: HJOW.<br>\nCopyright 2026 HJOW<br>\n<p>\nOpenAI Codex와 ChatGPT를 활용한 AI 지원으로 개발했습니다.<br>\nAI는 분석, 프로그래밍, 문서화, 검증을 돕는 데 사용했습니다.<br>\n<p>\n원작 제작자는 원본 크레딧 항목에서 확인할 수 있습니다.\n$Button=뒤로,Tell,Credits\n$Button=취소,Tell,Blank\n";

    /// <summary>일본어 모드의 11.01 패치 크레딧 본문이다. 한국어 본문과 같은 구성이며 제목·버튼 이름만 일본어다.</summary>
    /// <remarks>2026-11-11 0.358에서 cpppj 11차 일본어 번역본을 반영했다.</remarks>
    public const string PatchCreditsJapaneseBody = "<background=\"nsstart\">\n<h2>{H2}NetStorm 11.01 パッチ クレジット</h2>\n<p>{Text}\nバージョン: {version}<br>\n開発およびNetStorm 11.01パッチ: HJOW。<br>\nCopyright 2026 HJOW<br>\n<p>\nOpenAI Codexと<br>ChatGPTを活用した<br>AI支援で開発しました。<br>\nAIは分析、プログラミング、<br>ドキュメント作成、<br>検証の補助に使用しました。<br>\n<p>\n原作の制作者は、<br>元のクレジット項目で<br>確認できます。\n$Button=戻る,Tell,Credits\n$Button=キャンセル,Tell,Blank\n";

    /// <summary>15차 Reset All 확인 창의 영어 본문이다. 근거: cpppj ProductPresentation.cpp의 [ResetAll].</summary>
    public const string ResetAllBody = "[ResetAll]\n<h2>Reset All</h2>\n<p>Reset all settings and campaign progress?<br>\nThe game will close after resetting.\n$Button=Reset All,Tell,Patch1101.ResetAllConfirmed\n$Button=Cancel,Tell,Blank\n";
    /// <summary>Reset All 확인 창의 한국어 본문이다.</summary>
    public const string ResetAllKoreanBody = "<h2>설정 초기화</h2>\n<p>모든 설정과 캠페인 진행 상황을 초기화하시겠습니까?<br>초기화 후 게임을 종료합니다.\n$Button=초기화,Tell,Patch1101.ResetAllConfirmed\n$Button=취소,Tell,Blank\n";
    /// <summary>Reset All 확인 창의 일본어 본문이다.</summary>
    public const string ResetAllJapaneseBody = "<h2>すべてリセット</h2>\n<p>設定とキャンペーンの<br>進行状況をすべて<br>リセットしますか？<br>リセット後に<br>ゲームを終了します。\n$Button=リセット,Tell,Patch1101.ResetAllConfirmed\n$Button=キャンセル,Tell,Blank\n";

    /// <summary>미션 중 논리 크기가 다른 해상도를 골랐을 때의 안내 본문(영어)이다.</summary>
    /// <remarks>2026-12-19 2.321에서 DN-RES용으로 추가했다.</remarks>
    public const string ResolutionRestartBody = "[ResolutionRestart]\n<h2>Resolution</h2>\n<p>The new resolution will be used the next time you start the game.\n$Button=OK,Tell,Blank\n";

    /// <summary>원문 언어 번호의 프랑스어·독일어·스페인어다. cpppj <c>client/LanguageOptions.h</c>와 같은 값이다.</summary>
    /// <remarks>2026-12-19 2.316에서 13차 유럽어 분기에 추가했다.</remarks>
    public const uint FrenchLanguage = 2, GermanLanguage = 3, SpanishLanguage = 4;

    /// <summary>유럽어 한 언어의 11.01 추가 문구다. 공통 자료 assets/lang/&lt;언어&gt;/ui.json에서 읽는다.</summary>
    /// <param name="Product">추가 Config 섹션 전체다. [Credits]와 [ResetAll]을 담는다.</param>
    /// <param name="CreditsLabel">Credits 목록의 새 항목 이름이다.</param>
    /// <param name="AboutPatch">About 창에 더할 개발자 줄이다.</param>
    /// <param name="Skirmish">Campaign 목록의 스커미시 이름이다.</param>
    private sealed record EuropeanText(string Product, string CreditsLabel, string AboutPatch, string Skirmish);

    /// <summary>언어 번호별로 한 번 읽어 보관한 유럽어 문구다.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<uint, EuropeanText> European = new();

    /// <summary>포함 자원의 ui.json을 읽어 그 언어의 추가 문구를 돌려준다.</summary>
    /// <param name="language">프랑스어·독일어·스페인어 번호다.</param>
    /// <returns>유럽어가 아니면 null이다.</returns>
    private static EuropeanText? Europe(uint language)
    {
        string? name = language switch { FrenchLanguage => "french", GermanLanguage => "german", SpanishLanguage => "spanish", _ => null };
        if (name is null) return null;
        return European.GetOrAdd(language, _ =>
        {
            using Stream stream = typeof(ProductPresentation).Assembly.GetManifestResourceStream("ui." + name + ".json")
                ?? throw new InvalidOperationException("유럽어 UI 자료 누락: " + name);
            using var document = System.Text.Json.JsonDocument.Parse(stream);
            var root = document.RootElement;
            return new EuropeanText(root.GetProperty("productNative").GetString()!.Replace("\r\n", "\n"), root.GetProperty("creditsLabel").GetString()!,
                root.GetProperty("aboutPatch").GetString()!, root.GetProperty("skirmish").GetProperty("title").GetString()!);
        });
    }

    /// <summary>추가 Config 전체에서 한 섹션의 본문만 잘라 낸다.</summary>
    /// <param name="product">추가 Config 전체다.</param>
    /// <param name="header">섹션 머리 줄이다.</param>
    private static string Section(string product, string header)
    {
        int start = product.IndexOf(header, StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("유럽어 UI 섹션 누락: " + header.Trim());
        start += header.Length;
        int end = product.IndexOf("\n[", start, StringComparison.Ordinal);
        return end < 0 ? product[start..] : product[start..end];
    }

    /// <summary>
    /// Startup의 원문 v주.부 정수 표기 뒤 제품 표기 11.01의 선행 0을 명시적으로 보존한다.
    /// </summary>
    /// <param name="config">제품 버전을 적용할 설정 경계다.</param>
    /// <exception cref="ArgumentNullException">설정 경계가 null이다.</exception>
    public static void ApplyProductVersion(ConfigInterface config)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.SetInt("MAJOR_VERSION", ProductVersion.Major);
        config.SetInt("MINOR_VERSION", ProductVersion.Minor);
        config.Set("version", ProductVersion.ConfigValue);
    }

    /// <summary>
    /// 원본 두 항목·Cancel을 유지하고 중복 확장도 피한다. 새 항목의 대소문자는 사용자 지정 표기다.
    /// 12차 스커미시 Campaign 항목과 11차·13차 언어별 본문·이름도 같은 규칙으로 더한다.
    /// </summary>
    /// <param name="target">Tell 대상 이름이다.</param>
    /// <param name="original">원본 Credits 본문이다.</param>
    /// <param name="language">현재 원문 언어 번호다. 0·1 영어, 5 일본어, 7 한국어이며 그 밖은 영어와 같다.</param>
    /// <returns>확장된 본문이다.</returns>
    /// <remarks>2026-11-11 0.358에서 cpppj HEAD의 언어·스커미시 분기를 반영했다.</remarks>
    public static string TellBody(string target, string original, uint language = 0)
    {
        ArgumentNullException.ThrowIfNull(target);
        string body = ProductBody(target, original, language);
        if (GraphicsNotice.Length != 0 && IsCreditsTarget(target))
        {
            int end = body.IndexOf("$Button=", StringComparison.Ordinal);
            return body.Insert(end < 0 ? body.Length : end, "<p>\n" + GraphicsNotice + "<br>\n");
        }
        if (Lower(target) != Lower(ProductVersion.CreditsObject + ".resetall")) return body;
        // 확인하기 전에 모드도 지운다는 것을 알린다. 2026-12-25 MOD-5a2
        int buttons = body.IndexOf("$Button=", StringComparison.Ordinal);
        return body.Insert(buttons < 0 ? body.Length : buttons, "<p>" + ModResetNotice(language) + "<br>\n");
    }

    /// <summary>설정 초기화가 모드도 지운다는 언어별 안내다.</summary>
    /// <param name="language">현재 원문 언어 번호다.</param>
    /// <remarks>2026-12-25 MOD-5a2(2.456)에서 cpppj <c>ModResetNotice</c>를 옮겼다.</remarks>
    private static string ModResetNotice(uint language) => language switch
    {
        KoreanLanguage => "설치한 모드 원문과 활성 설정, 모드 오류 기록도 삭제합니다.",
        JapaneseLanguage => "インストールしたMod、設定、Modのエラー記録も削除します。",
        GermanLanguage => "Installierte Mods, ihre Einstellungen und Fehler werden ebenfalls gelöscht.",
        FrenchLanguage => "Les mods installés, leurs réglages et leurs erreurs seront aussi supprimés.",
        SpanishLanguage => "También se eliminarán los mods instalados, sus ajustes y sus errores.",
        _ => "Installed mod sources, enable settings and mod errors will also be deleted.",
    };

    /// <summary>제품 본문 규칙이다. <see cref="TellBody"/>가 부른다.</summary>
    /// <param name="target">Tell 대상 이름이다.</param><param name="original">원본 본문이다.</param><param name="language">현재 원문 언어 번호다.</param>
    private static string ProductBody(string target, string original, uint language)
    {
        ArgumentNullException.ThrowIfNull(original);
        bool korean = language == KoreanLanguage, japanese = language == JapaneseLanguage;
        // 유럽어는 공통 생성 자료를 쓴다. 근거: cpppj ProductPresentation.cpp의 european 분기.
        EuropeanText? europe = Europe(language);
        if (europe is not null)
        {
            if (Lower(target) == Lower(ProductVersion.CreditsTarget)) return Section(europe.Product, "[Credits]\n");
            if (Lower(target) == Lower(ProductVersion.CreditsObject + ".resetall")) return Section(europe.Product, "[ResetAll]\n");
        }
        // 15차 Reset All 확인 창의 한국어·일본어 본문이다. 근거: cpppj ProductPresentation.cpp 101~102행.
        if (Lower(target) == Lower(ProductVersion.CreditsObject + ".resetall"))
        {
            if (korean) return ResetAllKoreanBody;
            if (japanese) return ResetAllJapaneseBody;
        }
        // 해상도 다음 실행 안내의 언어별 본문이다.
        if (Lower(target) == Lower(ProductVersion.CreditsObject + ".resolutionrestart"))
        {
            if (language == FrenchLanguage) return "<h2>Résolution</h2>\n<p>La nouvelle résolution sera utilisée au prochain démarrage du jeu.\n$Button=OK,Tell,Blank\n";
            if (language == GermanLanguage) return "<h2>Auflösung</h2>\n<p>Die neue Auflösung gilt ab dem nächsten Spielstart.\n$Button=OK,Tell,Blank\n";
            if (language == SpanishLanguage) return "<h2>Resolución</h2>\n<p>La nueva resolución se usará la próxima vez que inicie el juego.\n$Button=OK,Tell,Blank\n";
            if (korean) return "<h2>해상도</h2>\n<p>새 해상도는 게임을 다시 실행할 때 적용됩니다.\n$Button=확인,Tell,Blank\n";
            if (japanese) return "<h2>解像度</h2>\n<p>新しい解像度は<br>次の起動から<br>適用されます。\n$Button=OK,Tell,Blank\n";
        }
        // 한국어·일본어의 새 항목 본문은 고정 번역본이다
        if (korean && IsCreditsTarget(target))
        {
            return PatchCreditsKoreanBody;
        }
        if (japanese && IsCreditsTarget(target))
        {
            return PatchCreditsJapaneseBody;
        }
        string body = original;
        // 버전 창의 기존 저작권과 확인 버튼을 보존하면서 제품 패치 정보를 한 번만 추가한다.
        if (Lower(target) == "about" && !body.Contains("Copyright 2026 HJOW", StringComparison.Ordinal))
        {
            string patch = europe is not null ? europe.AboutPatch + "\n" : language switch
            {
                KoreanLanguage => "NetStorm 11.01 패치: HJOW.<br>\n",
                JapaneseLanguage => "NetStorm 11.01 パッチ: HJOW。<br>\n",
                _ => "NetStorm 11.01 Patch by HJOW.<br>\n"
            };
            int buttons = body.IndexOf("$Button=", StringComparison.Ordinal);
            body = body.Insert(buttons < 0 ? body.Length : buttons, patch + "Copyright 2026 HJOW<br>\n");
        }
        // 12차 스커미시: Campaign 목록에 Skirmish 항목을 더한다(원문 목록과 Back 버튼 사이)
        if (IsUCampaign(target))
        {
            string entry = "$Menu=" + (korean ? "스커미시" : japanese ? "スカーミッシュ" : europe?.Skirmish ?? "Skirmish") + ",Tell," + ProductVersion.CreditsObject + ".Skirmish\n";
            int back = body.IndexOf("$Button=", StringComparison.Ordinal);
            if (!body.Contains(ProductVersion.CreditsObject + ".Skirmish", StringComparison.Ordinal))
            {
                body = back < 0 ? body + entry : body.Insert(back, entry);
            }
        }
        // 21차 캠페인은 맨 아래에 두고 바로 위에 구분선을 넣는다. 이름은 그 언어의 목록 대본 제목을 쓴다. (2026-12-29 DN 2.495, DN-KYIS-01)
        if (IsUCampaign(target) && !body.Contains("KeepIsland.", StringComparison.Ordinal))
        {
            string file = language switch { KoreanLanguage => "korean", JapaneseLanguage => "japanese", GermanLanguage => "german", FrenchLanguage => "french", SpanishLanguage => "spanish", _ => "english" };
            string entry = "$Menu=@\\D\\offical5sep." + file + ",Tell,{cur.file}.overview\n$Menu=@\\D\\KeepIsland." + file + ",Tell,{cur.file}.overview\n";
            int back = body.IndexOf("$Button=", StringComparison.Ordinal); body = back < 0 ? body + entry : body.Insert(back, entry);
        }
        if (!IsCredits(target) || body.Contains(ProductVersion.CreditsTarget, StringComparison.Ordinal))
        {
            return body;
        }
        return body + (korean ? "\n$Menu=NetStorm 11.01 패치 크레딧,Tell," + ProductVersion.CreditsTarget + "\n" : japanese ? "\n$Menu=NetStorm 11.01 パッチ クレジット,Tell," + ProductVersion.CreditsTarget + "\n" : europe is not null ? "\n$Menu=" + europe.CreditsLabel + ",Tell," + ProductVersion.CreditsTarget + "\n" : "\n$Menu=" + PatchCreditsLabel + ",Tell," + ProductVersion.CreditsTarget + "\n");
    }

    /// <summary>
    /// ASCII 문자만 소문자로 바꿔 원본 이력 이름과 비교한다.
    /// </summary>
    /// <param name="text">비교할 대상 이름이다.</param>
    /// <returns>Credits 대상이면 참이다.</returns>
    private static bool IsCredits(string text)
    {
        return Lower(text) == "credits";
    }

    /// <summary>추가 Credits 항목의 Tell 대상과 같은지 비교한다.</summary>
    /// <param name="text">비교할 대상 이름이다.</param>
    /// <returns>새 항목 대상이면 참이다.</returns>
    private static bool IsCreditsTarget(string text)
    {
        return Lower(text) == Lower(ProductVersion.CreditsTarget);
    }

    /// <summary>Campaign 목록 대상과 같은지 비교한다.</summary>
    /// <param name="text">비교할 대상 이름이다.</param>
    /// <returns>Campaign 목록이면 참이다.</returns>
    private static bool IsUCampaign(string text)
    {
        return Lower(text) == "ucampaign";
    }

    /// <summary>ASCII 대문자만 소문자로 바꾼다.</summary>
    /// <param name="text">바꿀 이름이다.</param>
    /// <returns>소문자 이름이다.</returns>
    private static string Lower(string text)
    {
        return string.Concat(text.Select(c => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c));
    }
}
