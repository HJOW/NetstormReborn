// 도움말·팁의 중단 사이트 안내를 표시 단계에서 교정한다. DN2.401/WB E2989와 같은 문구 규칙이며, 팁은 CP1593부터 바꾸지 않고 지운다.
#include "client/RetiredSiteText.h"
#include "o/OriginalText.h"
#include <functional>
#include <regex>
#include <string>

namespace netstorm::client { // 표시 문구만 바꾸며 주소에 접속하지 않는다.
namespace { // 안내 파일과 표시 요소의 고정 문법이다.
const std::regex kTarget(R"((?:^|[/\\])(?:help|tell|guide[a-z0-9]*)\.([a-z]+)$)",std::regex::icase); // 논리/실제 경로의 안내만 선택한다.
const std::regex kTipLine(R"rx(tip([0-9]{1,4})="(.*)"[ \t]*)rx",std::regex::icase); // 줄바꿈을 뗀 팁 한 줄 전체이며 1번은 번호, 2번은 본문이다. (CP1593)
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
// 마지막 팁에서 옛 사이트 안내만 지우고 완료 문장과 기존 <$Config,...>를 남긴다.
std::string LastTipText(const std::string& body) {
    const auto command=body.find("<$"); // 팁 번호 초기화 명령의 시작이다.
    const auto half=body.find('!'),full=body.find("！"); // 일본어 전각 느낌표는 UTF-8 세 바이트다.
    const auto finish=half!=body.npos && (full==body.npos || half<full) ? half+1 : full!=body.npos ? full+3 : 0;
    return body.substr(0,finish)+body.substr(command);
}
// 옛 사이트 방문을 권하던 팁을 줄째 지우고 뒤 번호를 하나씩 당긴다. 번호 0이 비면 첫 실행부터 "팁이 없습니다"가 나오기 때문이다.
// 번호를 처음으로 되돌리는 마지막 팁은 원래 번호에도 남긴다. 이전 판본이 저장한 그 번호로 시작해도 초기화가 실행된다. 지울 팁이 없으면 그대로 돌려준다.
// (2026-12-30 CP1593: 업데이트·기술 지원 팁을 지워 달라는 사용자 요청 CP-TIP-1. 그 전에는 새 지원 주소 문장으로 바꿨다)
std::string RemoveSiteTips(const std::string& text) {
    std::string result;result.reserve(text.size()+256);int removed{}; // removed는 지금까지 지운 팁 수다.
    for (std::size_t start=0;start<text.size();) { // 줄바꿈을 포함한 한 줄씩 옮긴다.
        const auto newline=text.find('\n',start);const auto end=newline==text.npos ? text.size():newline+1; // 다음 줄의 시작이다.
        auto body=end;while (body>start && (text[body-1]=='\n' || text[body-1]=='\r')) --body; // 줄바꿈 문자를 뺀 끝이다.
        const auto line=text.substr(start,body-start),ending=text.substr(body,end-body);start=end;std::smatch match; // 현재 줄과 그 줄바꿈이다.
        if (o::AsciiLower(line.substr(0,3))!="tip" || !std::regex_match(line,match,kTipLine)) { result+=line+ending;continue; }
        const auto number=std::stoi(match[1].str());auto tip=match[2].str();const bool site=o::AsciiLower(tip).find("netstormhq")!=tip.npos,command=tip.find("<$")!=tip.npos;
        if (site && !command) { ++removed;continue; }
        if (site) tip=LastTipText(tip);
        const auto write=[&](int value) { result+=line.substr(0,3)+std::to_string(value)+"=\""+tip+"\""+ending; }; // 같은 본문을 주어진 번호로 쓴다.
        if (!removed && !site) { result+=line+ending;continue; } // 바뀌지 않은 줄은 원래 바이트를 지킨다.
        write(number-removed);
        if (removed && command) { if (ending.empty()) result+='\n';write(number); }
    }
    return result;
}
}
// 도움말 파일의 중단된 사이트 안내를 교정한 바이트를 돌려주며 대상이 아니면 비어 있다.
std::optional<std::vector<std::uint8_t>> RewriteRetiredSiteBytes(std::string_view path,std::span<const std::uint8_t> bytes) {
    const std::string name(path.substr(0,path.find('\0')));std::smatch target; // 파일을 열거나 쓰지 않는 논리 경로다.
    if (!std::regex_search(name,target,kTarget)) return {};
    const auto language=o::AsciiLower(target[1].str());const auto original=o::DecodeOriginalText(bytes);auto text=original; // 기존 BOM/1252 판독만 사용한다.
    if (o::AsciiLower(text).find("netstormhq")!=text.npos) {
        text=RemoveSiteTips(text);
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
