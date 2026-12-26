// 실제 여섯 언어 안내의 표시 사본과 원본/명령 보존을 검사한다.
#include "OriginalInputs.h"
#include "QuickHelpFileReadTestSupport.h"
#include "client/RetiredSiteText.h"
#include "client/QuickHelpFileRead.h"
#include "o/OriginalText.h"
#include <regex>

namespace { // 원본 파일의 내용과 독립적인 보존 조건을 모은다.
using namespace netstorm; // 실제 Client 파일/설정 읽기를 사용한다.
// 대본 명령과 절/팁 번호를 순서대로 모아 표시 교정 전후를 대조한다.
std::vector<std::string> Markers(const std::string& text) {
    const std::regex pattern(R"((<\$[^>]*>)|(?:^|\n)(\[[^\r\n]*\]|tip[0-9]+=))"); // 표시 문장과 구별되는 대본 구조다. MSVC 14.44에 multiline이 없어 줄 경계를 명시한다. (CP1576)
    std::vector<std::string> result; // 원문 순서를 보존하는 기대값이다.
    for (std::sregex_iterator it(text.begin(),text.end(),pattern),end;it!=end;++it) result.push_back((*it)[1].matched ? (*it)[1].str() : (*it)[2].str()); // 줄 경계 문자를 뺀 표지만 담고, 원본 명령도 사본과 같은 방식으로 수집한다.
    return result;
}
}

TEST_CASE(RetiredSiteText_AllSixActualLanguagesKeepSourceAndScriptMarkers) { // 번역본과 원본 TAFF를 실제 제품 경계에서 읽는다.
    using namespace netstorm::test::helpread;
    const auto repo=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path(); // 이 검사 소스의 저장소 루트다.
    o::BaseFileSystem originals(::netstorm::test::PatchRoot());originals.RegisterArchives(); // 원본 아카이브를 읽기 전용으로 명시 등록한다.
    for (const std::string language:{"english","korean","japanese","german","french","spanish"}) { // 모든 제품 언어의 실제 안내를 확인한다.
        const auto root=Work(); // 쓰기는 원본과 분리한 새 검사 폴더에 한정한다.
        for (const std::string stem:{"help","tell"}) { // F1 직접 읽기와 Config의 팁 읽기를 모두 준비한다.
            const auto name="d/"+stem+"."+language; // 제품의 논리 파일 이름이다.
            const auto raw=language=="english" ? originals.Read(name):o::ReadFileBytes(repo/"assets/lang"/language/name); // 기존 자료의 정확한 바이트다.
            const auto before=o::DecodeOriginalText(raw);const auto replacement=client::RewriteRetiredSiteBytes(name,raw); // 원문과 표시 사본을 각각 판독한다.
            CHECK(replacement.has_value());if (!replacement) continue;
            const auto after=o::DecodeOriginalText(*replacement); // Unicode 사본의 표시 문장이다.
            CHECK(o::AsciiLower(after).find("netstormhq")==std::string::npos);
            CHECK(after.find("https://github.com/")!=std::string::npos && after.find("HJOW/NetstormReborn")!=std::string::npos);
            CHECK(Markers(before)==Markers(after));CHECK(!client::RewriteRetiredSiteBytes(name,*replacement));
            Text(root/name,std::string_view(reinterpret_cast<const char*>(raw.data()),raw.size()));
        }
        client::Client instance(Options(root)); // 실제 Config/Help FILE 완료 경계가 정책을 적용해야 한다.
        const auto helpName="d/help."+language,tellName="d/tell."+language; // 각 소비자의 대상 이름이다.
        const auto raw=instance.Files().Read(helpName);const auto help=client::ReadClientQuickHelpFile(instance,helpName); // snapshot은 그대로이고 표시만 교정한다.
        CHECK(help && o::AsciiLower(*help).find("netstormhq")==std::string::npos && help->find("HJOW/NetstormReborn")!=std::string::npos);
        o::Config config(instance.Configuration().Registry());instance.Configuration().LoadFile(config,tellName);
        CHECK(o::AsciiLower(config.Text()).find("netstormhq")==std::string::npos && config.Text().find("HJOW/NetstormReborn")!=std::string::npos);
        CHECK(instance.Files().Read(helpName)==raw && o::ReadFileBytes(root/helpName)==raw);
    }
}

TEST_CASE(RetiredSiteText_UnrelatedAndAlreadyCurrentFilesKeepExactBytes) { // 다른 대본/설정과 변경 없는 안내는 새 사본을 만들지 않는다.
    const std::string text="value=netstormhq\n<$Config,tipNumber=0>\n"; // 대상 밖 문자열도 임의로 지우면 안 된다.
    const auto bytes=std::span<const std::uint8_t>(reinterpret_cast<const std::uint8_t*>(text.data()),text.size()); // NUL을 넣지 않은 원래 길이다.
    CHECK(!client::RewriteRetiredSiteBytes("d/MISSION.english",bytes));CHECK(!client::RewriteRetiredSiteBytes("d/options.cfg",bytes));
    const std::string current="[TechSupport]\n<h2>Support</h2>\n<p>{Text}\nFor updates and technical support:<br>https://github.com/<br>HJOW/NetstormReborn\n<p>\n\n\n[Next]\n"; // 이미 교정된 표준 문구다.
    CHECK(!client::RewriteRetiredSiteBytes("d/help.english",{reinterpret_cast<const std::uint8_t*>(current.data()),current.size()}));
}

TEST_CASE(RetiredSiteText_AdjacentPatchSiteLinesAreAllRemoved) { // 연속된 패치 사이트 행은 모두 지우고 앞뒤 줄은 남긴다. (CP1576)
    const std::string row="<a href=\"http://te.netstormhq.com\">* old</a>\n<br>\n"; // 중단된 사이트의 목록 두 줄이다.
    const std::string text="head\n"+row+row+"tail\n"; // 사이 문장 없이 이어 붙인 입력이다.
    const auto result=client::RewriteRetiredSiteBytes("d/help.english",{reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); // 표시 사본이다.
    CHECK(result && o::DecodeOriginalText(*result)=="head\ntail\n");
}

TEST_CASE(RetiredSiteText_FinalAndImmediatelyFollowingSectionsRemainStable) { // 마지막 절과 빈 본문에서도 지원 문구와 절 경계가 한 번만 바뀐다.
    for (const std::string newline:{"\n","\r\n"}) { // 두 기존 파일 줄바꿈을 각각 보존한다.
        for (const std::string tail:{"Old support without final newline","Old support\n","[Next]\nKeep this body\n"}) { // EOF와 제목 바로 다음 절을 독립 입력으로 검사한다.
            const auto text="[TechSupport]"+newline+"<h2>Support</h2>"+newline+tail;
            const auto result=client::RewriteRetiredSiteBytes("d/help.english",{reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); // 실제 표시 정책에 원문을 전달한다.
            CHECK(result);if (!result) continue;const auto after=o::DecodeOriginalText(*result);
            CHECK(after.find("HJOW/NetstormReborn")!=after.npos && after.find("Old support")==after.npos);
            CHECK(Markers(text)==Markers(after) && !client::RewriteRetiredSiteBytes("d/help.english",*result));
            if (tail.starts_with("[Next]")) CHECK(after.ends_with(tail));
        }
    }
}
