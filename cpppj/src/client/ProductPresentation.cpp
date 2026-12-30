// 사용자 요청의 제품 표기는 원문 데이터 판본과 분리하고 같은 HTML/Config/Tell 경로를 사용한다.
#include "client/ProductPresentation.h"
#include "o/OriginalText.h"

namespace netstorm::client { // 원본 파일에 쓰지 않는 제품 전용 표시 경계다.
namespace { // 추가 Credits의 고정 본문이며 기존 HTML 창 공장을 그대로 사용한다.
#include "client/EuropeanProductCatalog.inc"
constexpr std::string_view kPatchCredits=R"([Credits]
<background="nsstart">
<h2>{H2}NetStorm 11.01 Patch Credits</h2>
<p>{Text}
Version: {version}<br>
Development and NetStorm 11.01 patch: HJOW.<br>
Copyright 2026 HJOW<br>
<p>
Developed with AI assistance using OpenAI Codex and ChatGPT.<br>
AI was used to assist analysis, programming, documentation, and verification.<br>
<p>
The original game creators are acknowledged in the original Credits entries.
$Button=Back,Tell,Credits
$Button=Cancel,Tell,Blank

[SetDifficulty]
<$Config,difficulty={param.1}>
<$MenuJustClosed,0>

[ResetAll]
<h2>Reset All</h2>
<p>Reset all settings and campaign progress?<br>
The game will close after resetting.
$Button=Reset All,Tell,Patch1101.ResetAllConfirmed
$Button=Cancel,Tell,Blank

[Skirmish]
<h2>Skirmish</h2>
[SkirmishCount]
<h2>Skirmish</h2>
[SkirmishAi]
<h2>Skirmish</h2>
[SkirmishBans]
<h2>Skirmish</h2>
[Mods]
<h2>Manage Mods</h2>
)"; // 요청한 제목/HJOW 개발/AI 사용 설명을 현재 영문 UI 글꼴로 표시한다. 11차: 같은 객체에 옵션 메뉴 난이도 선택 구간(Patch1101.SetDifficulty(1|2|3))을 둔다.
// 한국어 모드의 11.01 패치 크레딧 본문이다. 영어 본문과 같은 구성이며 새 항목 이름과 제목은 사용자 지정 표기를 따른다.
constexpr std::string_view kPatchCreditsKorean=R"(<background="nsstart">
<h2>{H2}NetStorm 11.01 패치 크레딧</h2>
<p>{Text}
버전: {version}<br>
개발 및 NetStorm 11.01 패치: HJOW.<br>
Copyright 2026 HJOW<br>
<p>
OpenAI Codex와 ChatGPT를 활용한 AI 지원으로 개발했습니다.<br>
AI는 분석, 프로그래밍, 문서화, 검증을 돕는 데 사용했습니다.<br>
<p>
원작 제작자는 원본 크레딧 항목에서 확인할 수 있습니다.
$Button=뒤로,Tell,Credits
$Button=취소,Tell,Blank
)"; // 한국어 UI 글꼴로 표시하며 K4에서 영어 잔재로 남아 있던 세 번째 항목을 번역했다.
// 일본어 모드의 11.01 패치 크레딧 본문이다. 한국어 본문과 같은 구성이며 제목/버튼 이름만 일본어다(11차 일본어).
constexpr std::string_view kPatchCreditsJapanese=R"(<background="nsstart">
<h2>{H2}NetStorm 11.01 パッチ クレジット</h2>
<p>{Text}
バージョン: {version}<br>
開発およびNetStorm 11.01パッチ: HJOW。<br>
Copyright 2026 HJOW<br>
<p>
OpenAI Codexと<br>ChatGPTを活用した<br>AI支援で開発しました。<br>
AIは分析、プログラミング、<br>ドキュメント作成、<br>検証の補助に使用しました。<br>
<p>
原作の制作者は、<br>元のクレジット項目で<br>確認できます。
$Button=戻る,Tell,Credits
$Button=キャンセル,Tell,Blank
)";
}
// Startup의 원문 v주.부 정수 표기 뒤 제품 표기11.01의 선행0을 명시적으로 보존한다.
void ApplyProductVersion(o::ConfigInterface& config) {
    config.SetInt("MAJOR_VERSION",kProductMajorVersion);config.SetInt("MINOR_VERSION",kProductMinorVersion);
    config.Set("version",std::string("v")+std::string(kProductVersion)); // 원문과 다른 제품 표기는 사용자 요청에 따른다.
}
// 등록한 이름의 실제 Config를 반환하므로 별도 호스트 팝업이나 HTML 파서를 만들지 않는다.
std::unique_ptr<o::Config> MakeProductCreditsConfig(o::ConfigRegistry& registry) {
    auto credits=std::make_unique<o::Config>(registry,kProductCreditsObject);credits->Append(kPatchCredits);return credits;
}
// 원문 두 항목/Cancel을 유지하고 중복 확장도 피한다. 새 항목의 대소문자는 사용자 지정 표기다.
std::string ProductTellBody(std::string_view target,std::string_view original,std::uint32_t language) {
    const bool korean=language==7U,japanese=language==5U; // 원문 언어 번호(LanguageOptions.h의 한국어 7, 일본어 5)다.
    const bool european=language>=2U && language<=4U; // 기존 원문 번호의 유럽어는 공통 생성 자료를 쓴다.
    const auto europeanBody=language==2U ? kFrenchProduct : language==3U ? kGermanProduct : kSpanishProduct; // 언어별 추가 Config이며 영어 동작 명령을 보존한다.
    const auto creditsLabel=language==2U ? kFrenchCreditsLabel : language==3U ? kGermanCreditsLabel : kSpanishCreditsLabel; // 목록 이름이다.
    const auto aboutPatch=language==2U ? kFrenchAboutPatch : language==3U ? kGermanAboutPatch : kSpanishAboutPatch; // 개발자와 저작권 줄을 분리한다.
    const auto skirmishLabel=language==2U ? kFrenchSkirmishLabel : language==3U ? kGermanSkirmishLabel : kSpanishSkirmishLabel; // 스커미시 이름이다.
    if (european) {
        const auto lower=o::AsciiLower(target); // 실제 표시할 추가 섹션만 같은 Config 형식에서 고른다.
        const auto header=lower=="patch1101.credits" ? "[Credits]\n" : lower=="patch1101.resetall" ? "[ResetAll]\n" : ""; // 다른 원본 섹션에는 적용하지 않는다.
        if (*header) { const auto start=europeanBody.find(header)+std::char_traits<char>::length(header),end=europeanBody.find("\n[",start);return std::string(europeanBody.substr(start,end==europeanBody.npos ? end:end-start)); }
    }
    if (korean && o::AsciiLower(target)==o::AsciiLower(kProductCreditsTarget)) return std::string(kPatchCreditsKorean); // 한국어의 새 항목 본문은 고정 번역본이다.
    if (japanese && o::AsciiLower(target)==o::AsciiLower(kProductCreditsTarget)) return std::string(kPatchCreditsJapanese); // 11차 일본어: 같은 구성의 고정 번역본이다.
    if (o::AsciiLower(target)=="patch1101.resetall") { // 15차: 원문 HTML 창·일반 Tell 링크를 세 UI 언어에서 공유한다.
        if (korean) return "<h2>설정 초기화</h2>\n<p>모든 설정과 캠페인 진행 상황을 초기화하시겠습니까?<br>초기화 후 게임을 종료합니다.\n$Button=초기화,Tell,Patch1101.ResetAllConfirmed\n$Button=취소,Tell,Blank\n";
        if (japanese) return "<h2>すべてリセット</h2>\n<p>設定とキャンペーンの<br>進行状況をすべて<br>リセットしますか？<br>リセット後に<br>ゲームを終了します。\n$Button=リセット,Tell,Patch1101.ResetAllConfirmed\n$Button=キャンセル,Tell,Blank\n";
    }
    std::string body(original);
    if (o::AsciiLower(target)=="about" && body.find("Copyright 2026 HJOW")==body.npos) {
        // 버전 창은 원작 저작권/기존 패치 치환을 유지하고 확인 버튼 앞에 새 패치의 개발자와 저작권을 더한다.
        const std::string patch=korean ? "NetStorm 11.01 패치: HJOW.<br>\nCopyright 2026 HJOW<br>\n"
            : japanese ? "NetStorm 11.01 パッチ: HJOW。<br>\nCopyright 2026 HJOW<br>\n"
            : european ? std::string(aboutPatch)+"\nCopyright 2026 HJOW<br>\n" : "NetStorm 11.01 Patch by HJOW.<br>\nCopyright 2026 HJOW<br>\n"; // Patch Credits와 같은 개발자/연도이며 기존 10.78 작성자를 대체하지 않는다.
        const auto buttons=body.find("$Button="); // 기존 번역본의 확인 버튼 이름과 명령은 그대로 남긴다.
        body.insert(buttons==body.npos ? body.size() : buttons,patch);
    }
    if (o::AsciiLower(target)=="ucampaign") { // 12차 스커미시: Campaign 목록에 Skirmish 항목을 더한다(원문 목록과 Back 버튼 사이).
        const std::string entry=std::string("$Menu=")+std::string(korean ? std::string_view("스커미시") : japanese ? std::string_view("スカーミッシュ") : european ? skirmishLabel : std::string_view("Skirmish"))+",Tell,Patch1101.Skirmish\n";
        const auto back=body.find("$Button=");
        if (body.find("Patch1101.Skirmish")==body.npos) {
            constexpr std::array<std::string_view,8> kNames{"english","english","french","german","spanish","japanese","english","korean"};const std::string name(kNames[language<kNames.size() ? language : 0]); // 목록 대본의 언어 확장자다.
            const auto island="$Menu=@\\D\\offical5sep."+name+",Tell,{cur.file}.overview\n$Menu=@\\D\\KeepIsland."+name+",Tell,{cur.file}.overview\n"; // 21차 캠페인: 원본 구분선과 새 캠페인을 목록 맨 아래에 놓는다(2026-12-30 CP1595).
            body.insert(back==body.npos ? body.size() : back,entry+island);
        }
    }
    if (o::AsciiLower(target)=="credits" && original.find(kProductCreditsTarget)==original.npos)
        body+=korean ? "\n$Menu=NetStorm 11.01 패치 크레딧,Tell,Patch1101.Credits\n" : japanese ? "\n$Menu=NetStorm 11.01 パッチ クレジット,Tell,Patch1101.Credits\n" : european ? "\n$Menu="+std::string(creditsLabel)+",Tell,Patch1101.Credits\n" : "\n$Menu=Netstorm 11.01 Patch Credits,Tell,Patch1101.Credits\n";
    return body;
}
}
