// 도움말·팁의 중단 사이트 안내를 표시 단계에서 교정한다. DN2.401/WB E2989와 같은 문구 규칙이다.
#include "client/RetiredSiteText.h"
#include "o/OriginalText.h"
#include <functional>
#include <regex>
#include <string>

namespace netstorm::client { // 표시 문구만 바꾸며 주소에 접속하지 않는다.
namespace { // 안내 파일과 표시 요소의 고정 문법이다.
const std::regex kTarget(R"((?:^|[/\\])(?:help|tell|guide[a-z0-9]*)\.([a-z]+)$)",std::regex::icase); // 논리/실제 경로의 안내만 선택한다.
const std::regex kTip(R"rx(((?:^|\n)tip[0-9]+=")([^\r\n]*netstormhq[^\r\n]*)("[ \t]*)(?=\r?(?:\n|$)))rx",std::regex::icase); // MSVC가 지원하는 명시 줄 경계로 번호와 명령을 남기는 팁이다.
const std::regex kPatchSite(R"rx(((?:^|\n))(?:[ \t]*<a href="http://te\.netstormhq\.com[^"]*">[^\r\n]*</a>[ \t]*\r?\n(?:<br>[ \t]*\r?\n)?)+)rx",std::regex::icase); // 선행 줄바꿈을 보존하며 연속된 패치 사이트 목록 행까지 고른다. (CP1576)
const std::regex kSiteItem(R"rx(<a href="http://(?:www\.)?netstormhq\.com[^"]*">\*[^\r\n]*?</a>)rx",std::regex::icase); // 도움말 목차 항목이다.
const std::regex kSiteLink(R"rx(<a href="http://(?:[a-z]+\.)?netstormhq\.com[^"]*">([\s\S]*?)</a>)rx",std::regex::icase); // 본문의 옛 링크와 표시 글이다.
const std::regex kSupport(R"rx(((?:^|\n)\[TechSupport\][ \t]*\r?\n<h2>[^\r\n]*\r?\n)((?:(?!\[)[^\n]*\n)*(?:(?!\[)[^\n]+$)?))rx"); // 다음 절 앞까지 완전한 줄을 소비하고 마지막 절의 개행 없는 본문도 포함해 재적용 때 빈 줄이 늘지 않게 한다.

// 좁은 창에서 주소가 잘리지 않도록 표시만 줄을 나눈다.
std::string SupportSentence(std::string_view language) {
    const std::string address="<br>https://github.com/<br>HJOW/NetstormReborn"; // 태그를 제거하면 공개 주소와 같다.
    if (language=="korean") return "업데이트와 기술 지원:"+address;
    if (language=="japanese") return "アップデートとサポート:"+address;
    if (language=="german") return "Updates und Unterstützung:"+address;
    if (language=="french") return "Mises à jour et assistance :"+address;
    if (language=="spanish") return "Actualizaciones y asistencia:"+address;
    return "For updates and technical support:"+address;
}
// 콜백이 만든 표시 문구를 정규식 치환 문법으로 다시 해석하지 않고 이어 붙인다.
std::string Replace(const std::string& text,const std::regex& pattern,const std::function<std::string(const std::smatch&)>& replacement) {
    std::string result;std::size_t offset{}; // 원문에서 아직 복사하지 않은 위치다.
    for (std::sregex_iterator it(text.begin(),text.end(),pattern),end;it!=end;++it) { // 원문 매치만 소비하며 삽입 문구는 재검색하지 않는다.
        const auto& match=*it;const auto position=static_cast<std::size_t>(match.position()); // 현재 원문 매치의 시작 바이트다.
        result.append(text,offset,position-offset);result+=replacement(match);offset=position+match.length();
    }
    result.append(text,offset);return result;
}
// 마지막 팁의 완료 문장과 기존 <$Config,...>를 남기며 일반 팁에는 새 지원 안내를 넣는다.
std::string TipText(std::string body,std::string_view language) {
    const auto command=body.find("<$"); // 팁 번호 초기화 등 명령의 시작이다.
    if (command==body.npos) return SupportSentence(language);
    const auto half=body.find('!'),full=body.find("！"); // 일본어 전각 느낌표는 UTF-8 세 바이트다.
    const auto finish=half!=body.npos && (full==body.npos || half<full) ? half+1 : full!=body.npos ? full+3 : 0;
    return body.substr(0,finish)+body.substr(command);
}
}
std::optional<std::vector<std::uint8_t>> RewriteRetiredSiteBytes(std::string_view path,std::span<const std::uint8_t> bytes) {
    const std::string name(path.substr(0,path.find('\0')));std::smatch target; // 파일을 열거나 쓰지 않는 논리 경로다.
    if (!std::regex_search(name,target,kTarget)) return {};
    const auto language=o::AsciiLower(target[1].str());const auto original=o::DecodeOriginalText(bytes);auto text=original; // 기존 BOM/1252 판독만 사용한다.
    if (o::AsciiLower(text).find("netstormhq")!=text.npos) {
        text=Replace(text,kTip,[&](const auto& match) { return match[1].str()+TipText(match[2].str(),language)+match[3].str(); });
        text=Replace(text,kPatchSite,[](const auto& match) { return match[1].str(); });
        text=Replace(text,kSiteItem,[](const auto&) { return "<a href=\""+std::string(kSupportUrl)+"\">* NetstormReborn ("+std::string(kSupportUrl)+")</a>"; });
        text=Replace(text,kSiteLink,[](const auto& match) { const auto shown=match[1].str(),lower=o::AsciiLower(shown);return lower.find("netstormhq.com")!=lower.npos ? std::string() : lower.find("netstorm")!=lower.npos ? std::string(kSupportUrl) : shown; });
    }
    if (text.find("[TechSupport]")!=text.npos) {
        const std::string newline=text.find("\r\n")!=text.npos ? "\r\n":"\n"; // 파일의 기존 줄바꿈이다.
        text=Replace(text,kSupport,[&](const auto& match) { return match[1].str()+"<p>{Text}"+newline+SupportSentence(language)+newline+"<p>"+newline+newline+newline; });
    }
    if (text==original) return {};
    text.insert(0,"\xef\xbb\xbf");return std::vector<std::uint8_t>(text.begin(),text.end());
}
}
