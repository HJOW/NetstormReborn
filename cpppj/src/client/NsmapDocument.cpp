// nsmap 문서의 구현이다. tools/nsmap_check.py와 같은 순서로 나누고 검사해 결과가 바이트까지 같다. (2026-12-31 CP-NSMAP-1)
#include "client/NsmapDocument.h"
#include "client/ScenarioDocument.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <array>
#include <charconv>
#include <cmath>
#include <optional>
#include <tuple>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 nsmap 문서 함수의 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다.
namespace {
using platform::Json;
constexpr std::string_view kFormat="netstorm-map"; // 파일 식별자다.
constexpr std::int64_t kVersion=1; // 지금 쓰는 형식 번호다.
constexpr std::string_view kBom="\xef\xbb\xbf"; // 읽을 때만 받아 주는 UTF-8 BOM이다. 대본을 로더에 넘길 때는 앞에 붙인다.
constexpr std::string_view kMark="{t:"; // 문구 표시의 앞부분이다.
constexpr std::string_view kBase64="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"; // 표준 Base64 글자표다.
constexpr int kFortSections=35; // `.fort`가 이름을 붙여 쓰는 구역 수다.
constexpr std::array<std::string_view,9> kCommands{"ButtonInstant","Button","Menu","Checked","Timeout","OnExit","Key","Input","Zsend"}; // 원본 대본 해석기가 찾는 명령이다. 대소문자를 구별한다.

// 공백과 탭인지 본다.
bool Blank(char value) { return value==' ' || value=='\t'; }
// 앞뒤에서 지정한 글자를 떼어 낸다.
std::string_view Strip(std::string_view text,std::string_view characters) {
    const auto first=text.find_first_not_of(characters);if (first==text.npos) return {};return text.substr(first,text.find_last_not_of(characters)-first+1);
}
// 지정한 글자를 모두 뺀다.
std::string Without(std::string_view text,std::string_view characters) { std::string result;for (const char value:text) if (characters.find(value)==characters.npos) result+=value;return result; }
// 언어 이름은 소문자 영문 2~20자다.
bool ValidLanguage(std::string_view name) { return name.size()>=2 && name.size()<=20 && std::all_of(name.begin(),name.end(),[](char value) { return value>='a' && value<='z'; }); }
// 명령의 첫 인자가 화면 문구면 ID에 쓰는 이름을, 아니면 빈 값을 준다.
std::string_view LabelNoun(std::string_view command) { return command=="Button" || command=="ButtonInstant" ? "button":command=="Menu" ? "menu":command=="Checked" ? "checked":command=="Input" ? "input":std::string_view{}; }
// 찾은 명령의 위치다.
struct CommandAt {
    std::size_t begin{},end{}; // '$'부터 '=' 뒤 공백까지의 범위다.
    std::string_view name; // kCommands에 있는 이름이다.
};
// at부터 첫 명령을 찾는다. 이름 뒤에 공백과 '='가 와야 명령이다.
std::optional<CommandAt> FindCommand(std::string_view text,std::size_t at) {
    for (at=text.find('$',at);at!=text.npos;at=text.find('$',at+1)) { // '$'마다 아홉 이름을 비교한다.
        for (const auto name:kCommands) { // 긴 이름을 먼저 비교한다.
            if (text.substr(at+1,name.size())!=name) continue;
            auto end=at+1+name.size();while (end<text.size() && Blank(text[end])) ++end; // 이름과 '=' 사이의 공백이다.
            if (end>=text.size() || text[end]!='=') continue;
            ++end;while (end<text.size() && Blank(text[end])) ++end; // '='와 첫 인자 사이의 공백이다.
            return CommandAt{at,end,name};
        }
    }
    return std::nullopt;
}
// 줄 전체가 [..][..] 모양이고 뒤에 주석만 있을 수 있는지 본다.
bool FullSection(std::string_view line) {
    std::size_t at{},count{};
    const auto blanks=[&] { while (at<line.size() && Blank(line[at])) ++at; }; // 구역 이름 사이의 공백을 건너뛴다.
    blanks();
    while (at<line.size() && line[at]=='[') { const auto close=line.find(']',at);if (close==line.npos) return false;at=close+1;++count;blanks(); } // 이어진 구역 이름을 센다.
    return count && (at==line.size() || line.substr(at).starts_with("//"));
}
// 줄이 구역 머리면 이름들을 준다. 첫 글자가 '['이거나 줄 전체가 구역 모양이어야 한다.
std::optional<std::vector<std::string>> SectionNames(std::string_view line) {
    if (!line.starts_with('[') && !FullSection(line)) return std::nullopt;
    std::vector<std::string> names;
    for (auto at=line.find('[');at!=line.npos;) { // '['마다 다음 ']'나 줄 끝까지가 이름이다.
        auto close=line.find(']',at+1);if (close==line.npos) close=line.size();names.emplace_back(line.substr(at+1,close-at-1));at=close<line.size() ? line.find('[',close) : line.npos;
    }
    return names;
}
// 줄 앞의 title·aiName·ai1Name~ai8Name 키를 찾아 {소문자 키, '=' 다음 위치}를 준다.
std::optional<std::pair<std::string,std::size_t>> NameKey(std::string_view line) {
    std::size_t begin{};while (begin<line.size() && Blank(line[begin])) ++begin; // 들여쓰기를 건너뛴다.
    auto end=begin;while (end<line.size() && ((line[end]>='a' && line[end]<='z') || (line[end]>='A' && line[end]<='Z') || (line[end]>='0' && line[end]<='9'))) ++end; // 키 글자를 모은다.
    const auto key=o::AsciiLower(line.substr(begin,end-begin));
    const bool known=key=="title" || key=="ainame" || (key.size()==7 && key.starts_with("ai") && key[2]>='1' && key[2]<='8' && key.ends_with("name"));
    if (!known) return std::nullopt;
    while (end<line.size() && Blank(line[end])) ++end; // 키와 '=' 사이의 공백이다.
    if (end>=line.size() || line[end]!='=') return std::nullopt;return std::pair{key,end+1};
}
// 보호하지 않은 따옴표가 있는지 본다.
bool HasPlainQuote(std::string_view text) {
    for (std::size_t at=0;at<text.size();++at) { // `" 는 글자로 쓴 따옴표라 건너뛴다.
        if (text[at]=='`' && at+1<text.size() && text[at+1]=='"') ++at;else if (text[at]=='"') return true;
    }
    return false;
}
// 설정 줄에서 이름 값의 글자 범위를 구한다. 따옴표가 섞였거나 값이 없으면 빈 값이다.
std::optional<std::pair<std::size_t,std::size_t>> NameSpan(std::string_view line,std::size_t begin) {
    while (begin<line.size() && (line[begin]=='=' || Blank(line[begin]))) ++begin; // 원본처럼 이어진 '='와 공백을 건너뛴다.
    auto end=begin;bool quoted=false;char previous{};
    for (;end<line.size();++end) { // 따옴표 밖의 주석 앞까지가 값이다.
        if (!quoted && line.substr(end).starts_with("//")) break;
        if (line[end]=='"' && previous!='`') quoted=!quoted;previous=line[end];
    }
    if (quoted) return std::nullopt;
    while (end>begin && Blank(line[end-1])) --end; // 뒤쪽 공백은 값이 아니다.
    if (end-begin>=2 && line[begin]=='"' && line[end-1]=='"') { ++begin;--end; }
    const auto value=line.substr(begin,end-begin);if (value.empty() || HasPlainQuote(value) || value.back()=='`') return std::nullopt;return std::pair{begin,end};
}
// text[at]에서 시작하는 올바른 문구 표시의 ID를 준다.
std::optional<std::string_view> MarkAt(std::string_view text,std::size_t at) {
    if (!text.substr(at).starts_with(kMark)) return std::nullopt;
    const auto close=text.find('}',at);if (close==text.npos) return std::nullopt;const auto id=text.substr(at+kMark.size(),close-at-kMark.size());
    return ValidNsmapId(id) ? std::optional(id) : std::nullopt;
}
// 문구 표시를 replace가 준 글자로 한 번만 바꾼다.
template<class Replace> std::string ReplaceMarks(std::string_view text,const Replace& replace) {
    std::string result;std::size_t at{};
    for (auto found=text.find(kMark);found!=text.npos;found=text.find(kMark,at)) { // 표시마다 앞 글자를 옮기고 문구를 붙인다.
        result+=text.substr(at,found-at);
        if (const auto id=MarkAt(text,found)) { result+=replace(*id);at=found+kMark.size()+id->size()+1; }else { result+=kMark;at=found+kMark.size(); }
    }
    result+=text.substr(at);return result;
}
// `{t:`로 시작하는 것이 모두 올바른지 확인한다.
void CheckMarks(std::string_view text,const std::string& where) {
    for (auto at=text.find(kMark);at!=text.npos;at=text.find(kMark,at+1)) if (!MarkAt(text,at)) throw NsmapError("badId",where+"의 문구 표시가 잘못되었습니다"); // 잘린 표시와 문법에 맞지 않는 ID를 거부한다.
}
// JSON 문자열 값을 꺼낸다. NUL은 게임 문자열로 쓸 수 없어 거부한다.
std::string Text(const Json& value,const std::string& where) {
    if (!value.IsString()) throw NsmapError("badField",where+"가 문자열이 아닙니다");auto text=value.AsString();
    if (text.find('\0')!=text.npos) throw NsmapError("badField",where+"에 쓸 수 없는 문자가 있습니다");return text;
}
// 정규 Base64만 받아 바이트로 바꾼다. 공백과 남는 비트는 거부한다.
std::vector<std::uint8_t> DecodeBase64(std::string_view text) {
    const auto fail=[]()->std::vector<std::uint8_t> { throw NsmapError("badMap","지도 Base64 오류"); };
    if (text.empty() || text.size()%4) return fail();
    const std::size_t padding=text.ends_with("==") ? 2 : text.ends_with('=') ? 1 : 0;std::vector<std::uint8_t> result;result.reserve(text.size()/4*3);
    for (std::size_t at=0;at<text.size();at+=4) { // 네 글자를 세 바이트로 바꾼다.
        std::uint32_t value{};const auto missing=at+4==text.size() ? padding : 0;
        for (std::size_t index=0;index<4;++index) { // 마지막 묶음의 '='만 0으로 읽는다.
            const auto digit=index>=4-missing ? 0 : kBase64.find(text[at+index]);if (digit==kBase64.npos) return fail();value=value<<6|static_cast<std::uint32_t>(digit);
        }
        if (value&((1U<<(missing*8))-1U)) return fail();
        for (std::size_t index=0;index<3-missing;++index) result.push_back(static_cast<std::uint8_t>(value>>(16-index*8))); // 위쪽 바이트부터 넣는다.
    }
    return result;
}
// 바이트를 표준 Base64로 쓴다.
std::string EncodeBase64(std::span<const std::uint8_t> bytes) {
    std::string result;result.reserve((bytes.size()+2)/3*4);
    for (std::size_t at=0;at<bytes.size();at+=3) { // 세 바이트를 네 글자로 바꾼다.
        const auto count=std::min<std::size_t>(3,bytes.size()-at);std::uint32_t value{};
        for (std::size_t index=0;index<3;++index) value=value<<8|(index<count ? bytes[at+index] : 0U); // 모자란 바이트는 0으로 채운다.
        for (std::size_t index=0;index<4;++index) result+=index<=count ? kBase64[value>>(18-index*6)&63U] : '='; // 채운 자리는 '='로 표시한다.
    }
    return result;
}
// 문자열을 JSON으로 쓴다. 한글은 그대로 두고 제어 문자만 바꾼다.
void WriteString(std::string& out,std::string_view text) { out+=Json(text).Dump(); }
// 줄을 바꾸고 깊이만큼 두 칸씩 들여 쓴다.
void Indent(std::string& out,int depth) { out+='\n';out.append(static_cast<std::size_t>(depth)*2,' '); }
// 모르는 항목을 들여쓰기 두 칸의 JSON으로 쓴다. 객체의 키는 이름순이다.
void WriteValue(std::string& out,const Json& value,int depth) {
    if (value.IsArray() && !value.Items().empty()) {
        out+='[';bool first=true;
        for (const auto& item:value.Items()) { if (!first) out+=',';first=false;Indent(out,depth+1);WriteValue(out,item,depth+1); } // 배열은 원래 순서를 지킨다.
        Indent(out,depth);out+=']';
    } else if (value.IsObject() && !value.Members().empty()) {
        out+='{';bool first=true;
        for (const auto& [key,item]:value.Members()) { if (!first) out+=',';first=false;Indent(out,depth+1);WriteString(out,key);out+=": ";WriteValue(out,item,depth+1); } // std::map이 이름순을 보장한다.
        Indent(out,depth);out+='}';
    } else out+=value.Dump();
}
// 최상위나 map 안에 모르는 항목을 이어 쓴다.
void WriteExtra(std::string& out,const Json::Object& extra,int depth) { for (const auto& [key,value]:extra) { out+=',';Indent(out,depth);WriteString(out,key);out+=": ";WriteValue(out,value,depth); } } // 아는 항목 뒤에 이름순으로 둔다.
// 구역 하나의 비교 자료다. 언어끼리 같은 구역인지 볼 때만 쓴다.
struct SectionShape {
    std::string name; // 비교용 구역 이름이다. 첫 구역 앞은 비어 있다.
    int occurrence{}; // 같은 이름 가운데 몇 번째인지다.
    std::vector<std::string> shape; // 문구를 T로 바꾼 명령과 설정이다.
    std::vector<std::string> ids; // 이 구역의 문구 ID를 나온 순서로 둔다.
    bool Settings() const { return name.empty() || name=="[header]" || name=="[options]"; } // 메시지가 아닌 설정 구역인지다.
};
// 대본 하나를 나눈 결과다.
struct SplitScript {
    std::string scenario; // 문구를 표시로 바꾼 대본이다.
    NsmapTable texts; // 떼어 낸 문구다.
    std::vector<SectionShape> sections; // 나온 순서의 구역이다.
};
// 이름 값 줄의 앞뒤 조각이면 참이다. 따옴표와 키만 남은 조각은 비교하지 않는다.
bool NameRemainder(std::string_view shape) {
    if (shape.find_first_not_of('"')==shape.npos) return true;
    const auto key=NameKey(shape);if (!key) return false;auto at=key->second;while (at<shape.size() && shape[at]=='=') ++at; // 이어진 '='를 건너뛴다.
    return at==shape.size() || (at+1==shape.size() && shape[at]=='"');
}
// 설정 조각에서 주석과 공백을 빼고 소문자로 만든다.
std::string SettingShape(std::string_view text) {
    std::string plain;
    for (std::size_t at=0;at<text.size();) { // "//"부터 줄 끝까지를 건너뛴다.
        if (text.substr(at).starts_with("//")) { at=text.find('\n',at);if (at==text.npos) break; }else plain+=text[at++];
    }
    auto shape=o::AsciiLower(Without(plain," \t\n\f\v"));return NameRemainder(shape) ? std::string{} : shape;
}
// 대본을 공통 뼈대와 문구로 나눈다.
SplitScript Split(std::string_view text) {
    if (text.find(kMark)!=text.npos) throw NsmapError("badId","대본에 이미 문구 표시와 같은 글자가 있습니다");
    SplitScript result;result.sections.push_back({});std::map<std::string,int> seen,counts;std::set<std::string> slugs;std::string prefix="s";
    const auto add=[&](const std::string& identity,const std::string& value) { // 이미 쓴 ID면 뒤에 번호를 붙인다.
        auto id=identity;for (int number=2;result.texts.contains(id);++number) id=identity+'-'+std::to_string(number); // 같은 이름의 설정이 두 번 나올 때만 돈다.
        result.texts.emplace(id,value);result.sections.back().ids.push_back(id);result.scenario+=std::string(kMark)+id+'}';
    };
    for (const auto& token:TokenizeNsmapScenario(text)) { // 조각을 차례로 이어 뼈대를 만든다.
        if (token.kind==NsmapPiece::Section) {
            SectionShape section;section.name=NsmapSectionKey(token.sections);section.occurrence=++seen[section.name];result.sections.push_back(std::move(section));
            const auto base=NsmapSectionSlug(token.sections);prefix=base;for (int number=2;slugs.contains(prefix);++number) prefix=base+'-'+std::to_string(number); // 같은 이름의 구역이 또 나오면 번호를 붙인다.
            slugs.insert(prefix);counts.clear();result.scenario+=token.text;
        } else if (token.kind==NsmapPiece::Name) {
            add(token.name=="title" ? "title" : token.name.substr(0,token.name.size()-4)+".name",token.text);result.sections.back().shape.push_back(token.name+"=T");
        } else if (token.kind==NsmapPiece::Body || token.kind==NsmapPiece::Label) {
            const std::string noun(token.kind==NsmapPiece::Body ? "body" : LabelNoun(token.name));add(prefix+'.'+noun+std::to_string(++counts[noun]),token.text);result.sections.back().shape.push_back("T");
        } else {
            result.scenario+=token.text;auto& section=result.sections.back();
            auto shape=token.kind==NsmapPiece::Raw && section.Settings() ? SettingShape(token.text) : o::AsciiLower(Without(token.text," \t\n"));if (!shape.empty()) section.shape.push_back(std::move(shape));
        }
    }
    for (auto& section:result.sections) if (section.Settings()) std::sort(section.shape.begin(),section.shape.end()); // 설정은 순서가 달라도 같은 것으로 본다.
    return result;
}
// 같은 이름과 순번의 구역을 찾는다.
const SectionShape* FindSection(const std::vector<SectionShape>& sections,const SectionShape& key) {
    for (const auto& section:sections) if (section.name==key.name && section.occurrence==key.occurrence) return &section; // 구역 수가 적어 차례로 찾는다.
    return nullptr;
}
// 본문 안의 <$명령>과 링크를 나온 순서로 모은다.
std::vector<std::string> InlineCommands(std::string_view text) {
    std::vector<std::string> result;
    for (std::size_t at=0;at<text.size();) { // 앞에서부터 겹치지 않게 찾는다.
        if (text.substr(at).starts_with("<$")) { const auto close=text.find('>',at+2);if (close!=text.npos) { result.emplace_back(text.substr(at,close+1-at));at=close+1;continue; } }
        if (o::AsciiLower(text.substr(at,4))=="href") {
            auto end=at+4;while (end<text.size() && Blank(text[end])) ++end; // href와 '=' 사이의 공백이다.
            if (end<text.size() && text[end]=='=') { end=std::min(text.find('>',end),text.size());result.emplace_back(text.substr(at,end-at));at=end;continue; }
        }
        ++at;
    }
    return result;
}
// 본문 문구가 대본의 구조를 바꾸는지 본다. 구역 머리나 명령이 있으면 참이다.
bool BreaksStructure(std::string_view text) {
    if (FindCommand(text,0)) return true;
    for (std::size_t at=0;;) { // 줄마다 구역 머리인지 본다.
        const auto end=std::min(text.find('\n',at),text.size());const auto line=text.substr(at,end-at);if (line.starts_with('[') || FullSection(line)) return true;
        if (end==text.size()) return false;at=end+1;
    }
}
}

// 소문자 영문이나 숫자로 시작하는 64자까지의 이름이다.
bool ValidNsmapId(std::string_view id) {
    const auto plain=[](char value) { return (value>='a' && value<='z') || (value>='0' && value<='9'); };
    return !id.empty() && id.size()<=64 && plain(id.front()) && std::all_of(id.begin(),id.end(),[&](char value) { return plain(value) || value=='.' || value=='_' || value=='-'; });
}
// 줄바꿈만 바꾸고 다른 글자는 그대로 둔다.
std::string NormalizeNsmapNewlines(std::string_view text) {
    std::string result;result.reserve(text.size());
    for (std::size_t at=0;at<text.size();++at) { if (text[at]!='\r') result+=text[at];else { result+='\n';if (at+1<text.size() && text[at+1]=='\n') ++at; } } // CR 하나도 줄바꿈으로 본다.
    return result;
}
// Windows-1252로 쓸 수 있는 글자는 한 바이트, 나머지는 확장 표시 네 바이트다.
std::size_t NsmapDisplayBytes(std::string_view text) {
    static constexpr std::array<std::uint32_t,32> kSpecial{0x20ac,0x81,0x201a,0x192,0x201e,0x2026,0x2020,0x2021,0x2c6,0x2030,0x160,0x2039,0x152,0x8d,0x17d,0x8f,0x90,0x2018,0x2019,0x201c,0x201d,0x2022,0x2013,0x2014,0x2dc,0x2122,0x161,0x203a,0x153,0x9d,0x17e,0x178}; // 1252의 0x80~0x9f가 나타내는 글자다.
    std::size_t total{};
    for (std::size_t at=0;at<text.size();) { // 검증된 UTF-8을 한 글자씩 읽는다.
        const auto first=static_cast<unsigned char>(text[at++]);const int more=first<0x80 ? 0 : first<0xe0 ? 1 : first<0xf0 ? 2 : 3;std::uint32_t point=more ? first&(0x3fU>>more) : first;
        for (int index=0;index<more && at<text.size();++index) point=point<<6|(static_cast<unsigned char>(text[at++])&0x3fU); // 뒤따르는 바이트를 합친다.
        total+=point<0x80 || (point>=0xa0 && point<=0xff) || std::find(kSpecial.begin(),kSpecial.end(),point)!=kSpecial.end() ? 1U : 4U;
    }
    return total;
}
// 나온 순서를 지킨다.
std::vector<std::string> NsmapMarks(std::string_view text) {
    std::vector<std::string> result;static_cast<void>(ReplaceMarks(text,[&](auto id) { result.emplace_back(id);return std::string_view{}; }));return result;
}
// 이름 안의 공백을 빼고 소문자로 쓴다.
std::string NsmapSectionKey(const std::vector<std::string>& sections) {
    std::string result;for (const auto& name:sections) result+='['+o::AsciiLower(Without(name," \t"))+']';return result; // 이름마다 대괄호를 붙인다.
}
// [@300]은 at300, 글자·숫자·밑줄이 아닌 것은 '-'로 쓴다.
std::string NsmapSectionSlug(const std::vector<std::string>& sections) {
    std::string result;
    for (const auto& section:sections) { // 구역 이름마다 ID에 쓸 수 있는 글자만 남긴다.
        auto name=o::AsciiLower(Strip(section," \t"));if (name.starts_with('@')) name="at"+name.substr(1);
        std::string part;for (const char value:name) { if ((value>='a' && value<='z') || (value>='0' && value<='9') || value=='_') part+=value;else if (!part.ends_with('-')) part+='-'; } // 이어진 다른 글자는 '-' 하나로 줄인다.
        const auto plain=Strip(part,"-_");if (!plain.empty()) { if (!result.empty()) result+='-';result+=plain; }
    }
    if (result.size()>40) result.resize(40);while (result.ends_with('-') || result.ends_with('_')) result.pop_back(); // 잘린 끝의 기호를 뗀다.
    return result.empty() ? "s" : result;
}
// 줄 단위로 구역 머리와 설정을 가르고, 모은 본문은 명령 단위로 다시 나눈다.
std::vector<NsmapToken> TokenizeNsmapScenario(std::string_view text) {
    std::vector<NsmapToken> result;std::string body;bool settings=true;
    const auto put=[&](NsmapPiece kind,std::string_view value,std::string_view name={}) { if (!value.empty()) result.push_back({kind,std::string(value),std::string(name),{}}); }; // 빈 조각은 만들지 않는다.
    const auto flush=[&] {
        const std::string block=std::exchange(body,{});const std::string_view view(block);
        for (std::size_t at=0;at<view.size();) { // 명령 앞의 본문과 명령을 번갈아 꺼낸다.
            const auto found=FindCommand(view,at);const auto piece=view.substr(at,(found ? found->begin : view.size())-at);const auto core=Strip(piece," \t\n");
            if (core.empty()) put(NsmapPiece::Raw,piece);
            else { const auto left=static_cast<std::size_t>(core.data()-piece.data());put(NsmapPiece::Raw,piece.substr(0,left));put(NsmapPiece::Body,core);put(NsmapPiece::Raw,piece.substr(left+core.size())); }
            if (!found) break;
            const auto end=std::min(view.find_first_of("\n$",found->end),view.size());const auto span=view.substr(found->end,end-found->end);const auto comma=span.find(',');
            auto label=comma==span.npos ? std::string_view{} : span.substr(0,comma);while (!label.empty() && Blank(label.back())) label.remove_suffix(1); // 쉼표 앞 공백은 문구가 아니다.
            put(NsmapPiece::Command,view.substr(found->begin,found->end-found->begin),found->name);
            if (label.empty() || LabelNoun(found->name).empty() || std::string_view("*@#%").find(label.front())!=std::string_view::npos) label={}; // 목록 이름과 숫자 인자는 대본에 남긴다.
            put(NsmapPiece::Label,label,found->name);put(NsmapPiece::Tail,span.substr(label.size()),found->name);at=end;
        }
    };
    for (std::size_t at=0;at<text.size();) { // 줄바꿈은 그 줄에 붙여 둔다.
        const auto feed=text.find('\n',at);const auto end=feed==text.npos ? text.size() : feed+1;const auto line=text.substr(at,end-at),plain=text.substr(at,(feed==text.npos ? end : feed)-at);at=end;
        if (auto names=SectionNames(plain)) {
            flush();const auto single=names->size()==1 ? o::AsciiLower(Strip(names->front()," \t")) : std::string{};settings=single=="header" || single=="options";
            result.push_back({NsmapPiece::Section,std::string(line),{},std::move(*names)});
        } else if (settings) {
            const auto key=NameKey(plain);const auto span=key ? NameSpan(plain,key->second) : std::nullopt;
            if (span) { put(NsmapPiece::Raw,line.substr(0,span->first));put(NsmapPiece::Name,line.substr(span->first,span->second-span->first),key->first);put(NsmapPiece::Raw,line.substr(span->second)); }
            else put(NsmapPiece::Raw,line);
        } else body+=line;
    }
    flush();return result;
}
// 구역 길이만 따라가며 내용은 해석하지 않는다. 원본 일부에는 이름 있는 구역 뒤에 남는 바이트가 있다.
void CheckNsmapFort(std::span<const std::uint8_t> fort) {
    if (fort.size()<4 || fort[0]!=0x46) throw NsmapError("badMap","지도의 첫 바이트가 다르거나 너무 짧습니다");
    std::size_t at=2;
    for (int index=0;index<kFortSections;++index) { // 이름이 있는 구역만 확인한다.
        if (at==fort.size() && index) break;const auto length=at+2<=fort.size() ? static_cast<std::size_t>(fort[at]|fort[at+1]<<8) : 0U;
        if (length<2 || at+length>fort.size()) throw NsmapError("badMap","지도 구역 "+std::to_string(index)+"의 길이가 잘못되었습니다");at+=length;
    }
}
// 필수 항목과 문법을 확인하며, 모르는 항목은 그대로 보관한다.
NsmapDocument DecodeNsmap(std::span<const std::uint8_t> bytes) {
    if (bytes.size()>kNsmapMaximumBytes) throw NsmapError("tooLarge","파일이 4MB를 넘습니다");
    std::string_view source(reinterpret_cast<const char*>(bytes.data()),bytes.size());if (source.starts_with(kBom)) source.remove_prefix(kBom.size());
    try { ScenarioDocument::ValidateUtf8(source); }catch (const std::invalid_argument& error) { throw NsmapError("badJson",error.what()); }
    const auto root=Json::Parse(source);if (!root || !root->IsObject()) throw NsmapError("badJson","JSON 객체로 읽을 수 없습니다");
    if ((*root)["format"].AsString()!=kFormat) throw NsmapError("badFormat","nsmap 파일이 아닙니다");
    const auto& version=(*root)["formatVersion"];const auto number=version.AsDouble();if (!version.IsNumber() || number<1 || std::floor(number)!=number) throw NsmapError("badFormat","형식 번호가 없습니다");
    if (number>static_cast<double>(kVersion)) throw NsmapError("newerVersion","새 버전에서 만든 맵입니다");
    NsmapDocument document;document.defaultLanguage=(*root)["defaultLanguage"].AsString();if (!ValidLanguage(document.defaultLanguage)) throw NsmapError("badField","defaultLanguage가 없습니다");
    const auto& map=(*root)["map"];if (!map.IsObject() || map["encoding"].AsString()!="base64" || !map["data"].IsString()) throw NsmapError("badField","map이 없거나 모르는 방식입니다");
    document.fort=DecodeBase64(map["data"].AsString());CheckNsmapFort(document.fort);
    const auto& lines=(*root)["scenario"];if (!lines.IsArray() || lines.Items().empty()) throw NsmapError("badField","scenario가 없습니다");
    for (std::size_t index=0;index<lines.Items().size();++index) { // 한 항목이 한 줄이어야 구역 판정이 판본마다 같다.
        const auto line=Text(lines.Items()[index],"scenario "+std::to_string(index+1)+"번째 줄");if (line.find_first_of("\r\n")!=line.npos) throw NsmapError("badField","scenario "+std::to_string(index+1)+"번째 줄에 줄바꿈이 있습니다");
        if (index) document.scenario+='\n';document.scenario+=line;
    }
    CheckMarks(document.scenario,"scenario");
    const auto& texts=(*root)["texts"];if (!texts.IsObject() || !texts.Has(document.defaultLanguage)) throw NsmapError("badField","texts에 기본 언어가 없습니다");
    for (const auto& [language,table]:texts.Members()) { // 모르는 언어도 문법만 맞으면 보존한다.
        if (!ValidLanguage(language) || !table.IsObject()) throw NsmapError("badField","texts의 언어 "+language+"가 잘못되었습니다");auto& target=document.texts[language];
        for (const auto& [id,value]:table.Members()) { // 문구마다 ID와 내용을 확인한다.
            if (!ValidNsmapId(id)) throw NsmapError("badId","문구 ID "+id+"가 잘못되었습니다");auto text=NormalizeNsmapNewlines(Text(value,language+"/"+id));
            if (text.find(kMark)!=text.npos) throw NsmapError("badId",language+"/"+id+" 안에 문구 표시가 있습니다");target.emplace(id,std::move(text));
        }
    }
    for (const auto& [key,value]:root->Members()) if (key!="format" && key!="formatVersion" && key!="defaultLanguage" && key!="map" && key!="scenario" && key!="texts") document.extra.emplace(key,value); // 새 버전이 더한 항목을 잃지 않는다.
    for (const auto& [key,value]:map.Members()) if (key!="encoding" && key!="data") document.mapExtra.emplace(key,value); // map 안의 모르는 항목도 같다.
    return document;
}
// 항목 순서와 서식을 고정해 같은 내용이면 어느 판본에서나 같은 바이트가 된다.
std::vector<std::uint8_t> EncodeNsmap(const NsmapDocument& document) {
    std::string out="{\n  \"format\": \"netstorm-map\",\n  \"formatVersion\": 1,\n  \"defaultLanguage\": ";WriteString(out,document.defaultLanguage);
    out+=",\n  \"map\": {\n    \"encoding\": \"base64\",\n    \"data\": \""+EncodeBase64(document.fort)+'"';WriteExtra(out,document.mapExtra,2);out+="\n  },\n  \"scenario\": [";
    for (std::size_t at=0;;) { // 대본을 한 줄씩 쓴다.
        const auto end=document.scenario.find('\n',at);if (at) out+=',';Indent(out,2);WriteString(out,std::string_view(document.scenario).substr(at,end==std::string::npos ? end : end-at));if (end==std::string::npos) break;at=end+1;
    }
    out+="\n  ],\n  \"texts\": {";
    std::vector<std::string> used;std::set<std::string> known;for (const auto& id:NsmapMarks(document.scenario)) if (known.insert(id).second) used.push_back(id); // 처음 나오는 순서다.
    std::vector<std::string> languages{document.defaultLanguage};
    for (const auto name:kNsmapLanguages) if (name!=document.defaultLanguage) languages.emplace_back(name); // 기본 언어 다음은 정해진 순서다.
    for (const auto& [name,table]:document.texts) if (std::find(languages.begin(),languages.end(),name)==languages.end()) languages.push_back(name); // 모르는 언어는 이름순으로 뒤에 둔다.
    bool firstLanguage=true;
    for (const auto& name:languages) { // 표가 있는 언어만 쓴다.
        const auto found=document.texts.find(name);if (found==document.texts.end()) continue;if (!firstLanguage) out+=',';firstLanguage=false;Indent(out,2);WriteString(out,name);out+=": {";bool first=true;
        const auto write=[&](const std::string& id,const std::string& value) { if (!first) out+=',';first=false;Indent(out,3);WriteString(out,id);out+=": ";WriteString(out,value); };
        for (const auto& id:used) if (const auto text=found->second.find(id);text!=found->second.end()) write(id,text->second); // 대본에 나오는 순서다.
        for (const auto& [id,value]:found->second) if (!known.contains(id)) write(id,value); // 쓰지 않는 문구는 뒤에 이름순으로 둔다.
        if (!first) Indent(out,2);out+='}';
    }
    if (!firstLanguage) Indent(out,1);out+='}';WriteExtra(out,document.extra,1);out+="\n}\n";return {out.begin(),out.end()};
}
// 바꾼 문구 안은 다시 바꾸지 않는다.
std::string ExpandNsmap(const NsmapDocument& document,std::string_view language) {
    const auto current=document.texts.find(std::string(language)),base=document.texts.find(document.defaultLanguage);
    return ReplaceMarks(document.scenario,[&](std::string_view id)->std::string { const std::string key(id);
        for (const auto& table:{current,base}) if (table!=document.texts.end()) if (const auto text=table->second.find(key);text!=table->second.end()) return text->second; // 현재 언어, 기본 언어 순서로 찾는다.
        return key;
    });
}
// 원본 파일과 같은 CRLF로 바꾸고 UTF-8임을 알리는 BOM을 붙인다.
std::vector<std::uint8_t> NsmapScriptBytes(const NsmapDocument& document,std::string_view language) {
    std::vector<std::uint8_t> result(kBom.begin(),kBom.end());
    for (const char value:ExpandNsmap(document,language)) { if (value=='\n') result.push_back('\r');result.push_back(static_cast<std::uint8_t>(value)); } // 원본 해석기의 줄 판정은 LF와 CRLF에서 같다.
    return result;
}
// 문구가 놓인 자리에 따라 원본 대본 문법의 한계를 확인한다.
std::vector<NsmapIssue> InspectNsmap(const NsmapDocument& document) {
    enum Place:unsigned { kSection=1,kName=2,kBody=4,kLabel=8 }; // 한 ID가 여러 자리에 있을 수 있어 비트로 모은다.
    std::vector<NsmapIssue> issues;std::map<std::string,unsigned> places;
    for (const auto& token:TokenizeNsmapScenario(document.scenario)) for (const auto& id:NsmapMarks(token.text)) // 표시가 놓인 조각의 종류를 모은다.
        places[id]|=token.kind==NsmapPiece::Section ? kSection : token.kind==NsmapPiece::Body ? kBody : token.kind==NsmapPiece::Raw || token.kind==NsmapPiece::Name ? kName : kLabel;
    static const NsmapTable kEmpty;const auto found=document.texts.find(document.defaultLanguage);const auto& base=found==document.texts.end() ? kEmpty : found->second;
    for (const auto& [id,place]:places) { // 대본에 있는 문구마다 모든 언어를 확인한다.
        if (place&kSection) issues.push_back({true,"badPlace",{},id});
        if (!base.contains(id)) issues.push_back({true,"missingText",document.defaultLanguage,id});
        for (const auto& [language,table]:document.texts) { // 번역이 없으면 기본 언어로 나오므로 알리기만 한다.
            const auto entry=table.find(id);if (entry==table.end()) { if (language!=document.defaultLanguage) issues.push_back({false,"untranslated",language,id});continue; }const auto& text=entry->second;
            if ((place&kLabel) && (text.find_first_of(",\n$")!=text.npos || Strip(text," \t").empty())) issues.push_back({true,"badLabel",language,id});
            if ((place&kLabel) && NsmapDisplayBytes(text)>=kNsmapLabelBytes) issues.push_back({false,"longLabel",language,id});
            if ((place&kName) && (text.find('\n')!=text.npos || HasPlainQuote(text) || text.ends_with('`'))) issues.push_back({true,"badName",language,id});
            if (place&kBody) { if (BreaksStructure(text)) issues.push_back({true,"badBody",language,id});if (const auto original=base.find(id);original!=base.end() && InlineCommands(text)!=InlineCommands(original->second)) issues.push_back({false,"inlineCommand",language,id}); }
        }
    }
    for (const auto& [language,table]:document.texts) { // 쓰지 않는 문구와 너무 긴 구역을 알린다.
        for (const auto& [id,value]:table) if (!places.contains(id)) issues.push_back({false,"unusedText",language,id}); // 지워도 되는 문구다.
        auto tokens=TokenizeNsmapScenario(ExpandNsmap(document,language));tokens.push_back({NsmapPiece::Section,{},{},{}});std::string name;std::size_t size{};
        for (const auto& token:tokens) { // 구역이 끝날 때마다 표시 바이트 합을 확인한다.
            if (token.kind!=NsmapPiece::Section) { size+=NsmapDisplayBytes(token.text);continue; }
            if (size>=kNsmapSectionBytes && name!="[header]" && name!="[options]") issues.push_back({false,"longSection",language,name});name=NsmapSectionKey(token.sections);size=0;
        }
    }
    std::sort(issues.begin(),issues.end(),[](const auto& left,const auto& right) { if (left.error!=right.error) return left.error;return std::tie(left.code,left.language,left.where)<std::tie(right.code,right.language,right.where); });return issues; // error가 warning보다 앞이다.
}
// 기준 언어의 뼈대를 쓰고, 다른 언어는 모양이 같은 구역의 문구만 가져온다.
NsmapConversion ConvertNsmap(std::span<const std::uint8_t> fort,const std::map<std::string,std::string>& scripts,std::string_view current) {
    CheckNsmapFort(fort);std::vector<std::string> order;
    const auto take=[&](std::string_view name) { const std::string key(name);if (scripts.contains(key) && std::find(order.begin(),order.end(),key)==order.end()) order.push_back(key); };
    take("english");take(current);for (const auto name:kNsmapLanguages) take(name); // 영어, 현재 언어, 나머지 순서다.
    if (order.empty()) throw NsmapError("badScript","합칠 대본이 없습니다");
    NsmapConversion result;auto& document=result.document;document.fort.assign(fort.begin(),fort.end());document.defaultLanguage=order.front();const auto base=Split(scripts.at(order.front()));document.scenario=base.scenario;document.texts[order.front()]=base.texts;
    for (std::size_t index=1;index<order.size();++index) { // 기준이 아닌 언어를 하나씩 합친다.
        const auto& language=order[index];const auto other=Split(scripts.at(language));NsmapTable table;
        const auto report=[&](const SectionShape& section,const char* reason) { result.issues.push_back({language,section.name.empty() ? "[]" : section.name,section.occurrence,reason}); };
        for (const auto& mine:base.sections) { // 기준 언어의 구역 순서를 따른다.
            const auto* theirs=FindSection(other.sections,mine);if (!theirs) { if (!mine.shape.empty()) report(mine,"missing");continue; }
            if (mine.shape!=theirs->shape) { report(mine,mine.Settings() ? "settings" : "layout");if (!mine.Settings()) continue; }
            if (mine.Settings()) { for (const auto& id:theirs->ids) if (std::find(mine.ids.begin(),mine.ids.end(),id)!=mine.ids.end()) table[id]=other.texts.at(id); } // 이름은 값이 달라도 키로 짝을 짓는다.
            else for (std::size_t at=0;at<mine.ids.size() && at<theirs->ids.size();++at) table[mine.ids[at]]=other.texts.at(theirs->ids[at]); // 메시지는 순서로 짝을 짓는다.
        }
        for (const auto& section:other.sections) if (!FindSection(base.sections,section) && !section.shape.empty()) report(section,"extra"); // 기준 언어에 없는 구역은 옮길 자리가 없다.
        if (std::any_of(table.begin(),table.end(),[&](const auto& entry) { return base.texts.at(entry.first)!=entry.second; })) document.texts[language]=std::move(table); // 기준 언어와 모두 같은 사본은 넣지 않는다.
    }
    return result;
}
}
