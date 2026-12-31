// 파일마다 최초 Config를 등록한 뒤 고유 prefix를 정렬하고 cur 설정 안에서 실제 메뉴를 만든다.
#include "client/TellFileMenus.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <array>
#include <limits>
#include <stdexcept>

namespace netstorm::client { //4ce1b0과4ce580의 공통 수명과 제목 폴백 차이를 유지한다.
namespace { // 원문 좁은 바이트와 실제 Config의 UTF-8 경계만 변환한다.
class PhysicalLimitError final:public std::length_error { // 원본 버퍼 밖 입력의 명시 거부를 실제 행 처리 장치의 C++ 예외와 구별한다.
public:
    explicit PhysicalLimitError(const char* message):std::length_error(message) {} // 기존 length_error 계약을 유지하며 ERROR 링크로 성공 대체하지 않는다.
};
constexpr std::size_t kInlineBudget=7168; // 사용자 안내가 있을 때 % 목록이 쓰는 최대 바이트다. HTML 본문 8,192바이트에서 제목과 단추 자리를 남긴다.
struct InlineRow { // % 목록의 한 줄이다.
    std::size_t start{};bool user{}; // 결과 안의 시작 자리와 사용자 안내인지다.
};
// 본문에 다 들어가지 않으면 뒤쪽 줄부터 통째로 뺀다. 게임 폴더의 캠페인을 먼저 빼서 사용자가 만든 캠페인을 남긴다.
void KeepInlineBudget(std::string& html,std::vector<InlineRow>& rows) {
    for (const bool user:{false,true}) for (auto index=rows.size();index-->0 && html.size()>kInlineBudget;) { // 첫 번째에는 게임 폴더의 줄만, 두 번째에는 남은 줄을 뺀다.
        if (rows[index].user!=user) continue;
        const auto next=index+1<rows.size() ? rows[index+1].start : html.size(),length=next-rows[index].start;html.erase(rows[index].start,length);rows.erase(rows.begin()+static_cast<std::ptrdiff_t>(index));
        for (auto after=index;after<rows.size();++after) rows[after].start-=length; // 뒤 줄의 자리를 당긴다.
    }
}
std::string Extension(std::string_view path) { const auto dot=path.find_last_of('.');return dot==path.npos ? std::string{} : o::AsciiLower(path.substr(dot+1)); } // 언어 확장자를 소문자로 얻는다.
std::string_view CString(std::string_view value) { return value.substr(0,value.find('\0')); } // 첫NUL 뒤의 입력은 사용하지 않는다.
std::string Decode(std::string_view value) { return o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(value.data()),value.size()}); } // Config로 들어갈 때만 원문 바이트를 변환한다.
std::string Narrow(std::string_view value) { const auto bytes=o::EncodeDisplayText(value);return {bytes.begin(),bytes.end()}; } // 실제 메뉴/고리에는 원문 글꼴 바이트를 쓴다.
void Limit(std::string_view value,std::size_t capacity) { if (Narrow(value).size()>=capacity) throw PhysicalLimitError("Tell 파일 목록의 원본 지역 NUL 범위 초과"); } // 원문의 물리 오버런 입력만 거부한다.
std::string FileName(std::string_view path) { //59c40(1)의 첫 점부터 제거와59b20(1)의 마지막 경로 구분자를 보존한다.
    const auto separator=path.find_last_of("\\/:");auto name=std::string(path.substr(separator==path.npos ? 0 : separator+1));const auto dot=name.find('.');if (dot!=name.npos) name.resize(dot);return name;
}
std::string ObjectName(const o::Config& object) { auto name=object.Prefix();if (name.empty()) throw std::logic_error("Tell 파일 목록의 실제 이름 prefix 없음");name.pop_back();return name; } // 정렬한 원문 prefix에서 마지막 점 하나만 제거한다.
// 표시 바이트(NUL 포함 capacity)를 넘지 않도록 마지막 UTF-8 문자부터 줄인다. 원문은 80BYTE 지역 버퍼를 넘는 긴 캠페인 제목을 그대로 복사해 종료했다(알려진 버그 NB24).
std::string FitDisplayLimit(std::string value,std::size_t capacity) {
    while (!value.empty() && Narrow(value).size()>=capacity) { // 한 번에 한 문자씩 줄여 표시 확장열이 중간에 잘리지 않게 한다.
        auto last=value.size();do { --last; } while (last>0 && (static_cast<unsigned char>(value[last])&0xC0U)==0x80U); // 마지막 문자의 선두 바이트를 찾는다.
        value.resize(last);
    }
    return value;
}
std::string Title(o::ConfigInterface& config,std::string_view name,bool fallback) { auto label=FitDisplayLimit(config.SubstituteLocal("{{local.1}.title}",name),80);if (fallback && label.empty()) label=FitDisplayLimit(std::string(name),80);return label; } // NB24: 긴 제목은 종료하지 않고 80BYTE 안으로 줄여 표시한다. // 실제 지역80BYTE 복사 뒤 @/%만 빈 제목을 이름으로 바꾼다.
}
TellFileMenus::TellFileMenus(o::ConfigInterface& config,std::function<std::vector<std::string>(std::string_view)> enumerate):config_(config),enumerate_(std::move(enumerate)) {} // 생성 시 파일이나 메뉴를 만들지 않는다.
void TellFileMenus::InvalidateLanguageFiles() { // 현재안내의officalN.Overview참조가살아있도록같은등록객체를유지한다.
    const auto language=config_.Configuration().Get("currentLanguage").value_or(""); // 실제Client가확정한현재설정이며빈독립입력은다음수집에서재생성한다.
    if (language.empty()) { owned_.clear();return; }
    constexpr std::array<std::string_view,7> languages{"english","french","german","spanish","japanese","portuguese","korean"}; // 언어확장자만교체하며일반cfg/프로필파일명은바꾸지않는다.
    if (std::find(languages.begin(),languages.end(),language)==languages.end()) return;
    for (auto& object:owned_) { // 소유한목록Config만교체하고mission/사용자다른객체에는접근하지않는다.
        const auto path=object->GetRaw("path");if (!path) continue;const auto dot=path->find_last_of('.');if (dot==path->npos) continue;
        if (userGuides_ && UserGuideFiles::Owns(*path)) { static_cast<void>(LoadUserGuide(*object,path->substr(0,dot+1)+language,object->GetRaw("fileName").value_or(ObjectName(*object)),object->GetRaw("index").value_or("0")));continue; } // 사용자 안내는 그 폴더에서 다시 읽는다.
        const auto previous=o::AsciiLower(std::string_view(*path).substr(dot+1));if (std::find(languages.begin(),languages.end(),previous)==languages.end()) continue;
        const auto selected=path->substr(0,dot+1)+language;if (selected==*path) continue;
        const auto name=object->GetRaw("fileName").value_or(ObjectName(*object)),index=object->GetRaw("index").value_or("0"); // prefix주소와원래index/파일이름은보존한다.
        object->Clear();object->Append("path="+selected);object->Append("fileName="+name);object->Append("index="+index);config_.LoadFile(*object,selected); // 실제Config FILE/본문해독만사용하며AI/SP실행을다시시작하지않는다.
    }
}
void TellFileMenus::SetUserGuides(UserGuideFiles files) { userGuides_=std::move(files); } // 다음 목록부터 적용한다.
std::vector<std::string> TellFileMenus::Enumerate(std::string_view pattern) {
    auto files=enumerate_(pattern);if (!userGuides_) return files;
    const auto language=Extension(pattern);const bool translated=std::any_of(files.begin(),files.end(),[&](const auto& path) { return Extension(path)==language; }); // 게임 폴더는 그 언어가 없으면 영어 목록을 준다.
    auto guides=userGuides_->Match(pattern);
    if (!guides.empty() && !translated) files.clear(); // 고른 언어의 안내가 하나라도 있으면 그 언어만 보인다. 게임 폴더끼리의 기존 규칙과 같다.
    else if (guides.empty() && !translated && language!="english") { const auto dot=pattern.find_last_of('.');if (dot!=pattern.npos) guides=userGuides_->Match(std::string(pattern.substr(0,dot))+".english"); } // 둘 다 없으면 영어끼리 합친다.
    guides.insert(guides.end(),std::make_move_iterator(files.begin()),std::make_move_iterator(files.end()));return guides; // 같은 이름은 먼저 나온 사용자 파일이 이긴다.
}
bool TellFileMenus::LoadUserGuide(o::Config& object,const std::string& path,const std::string& name,const std::string& index) {
    const auto bytes=userGuides_->Read(path);if (!bytes) return false;
    object.Clear();object.Append("path="+path);object.Append("fileName="+name);object.Append("index="+index);object.LoadBytes(*bytes);return true;
}
TellFileMenus::~TellFileMenus()=default; // 실제 Config 소멸자가 등록을 반납한다.
std::vector<o::Config*> TellFileMenus::Collect(std::string_view pattern,std::size_t capacity) {
    if (!enumerate_) throw std::logic_error("Tell 파일 목록의 실제 열거 미연결");const auto spec=Decode(CString(pattern));Limit(spec,256);std::vector<o::Config*> objects;std::uint32_t index=1;
    const auto paths=Enumerate(spec);if (!paths.empty() && UserGuideFiles::Owns(paths.front())) capacity=std::numeric_limits<std::size_t>::max(); // 원본의 배열 한도는 게임 폴더만 볼 때 지킨다. 사용자가 캠페인을 많이 만들어도 목록이 열려야 한다.
    for (const auto& path:paths) { // 정렬 전 실제 열거 순서로 Config의 index와 첫 파일 경로를 확정한다.
        Limit(path,256);const auto name=FileName(path);Limit(name,256);auto* object=config_.Registry().FindByName(name);
        if (!object) {
            auto created=std::make_unique<o::Config>(config_.Registry(),name);object=created.get();owned_.push_back(std::move(created)); // 적재 중 실패해도 이미 등록한 원문 객체의 수명을 보존한다.
            if (!UserGuideFiles::Owns(path) || !LoadUserGuide(*object,path,name,std::to_string(index))) { object->Append("path="+path);object->Append("fileName="+name);object->Append("index="+std::to_string(index));config_.LoadFile(*object,path); }
        }
        else if (userGuides_ && std::find(objects.begin(),objects.end(),object)==objects.end() && std::any_of(owned_.begin(),owned_.end(),[&](const auto& item) { return item.get()==object; })) { // 이미 읽은 안내다. 사용자 파일을 고치거나 지운 것을 다음 목록에 반영한다.
            const auto previous=object->GetRaw("path").value_or(""),number=object->GetRaw("index").value_or(std::to_string(index));
            if (UserGuideFiles::Owns(path)) static_cast<void>(LoadUserGuide(*object,path,name,number));
            else if (UserGuideFiles::Owns(previous)) { object->Clear();object->Append("path="+path);object->Append("fileName="+name);object->Append("index="+number);config_.LoadFile(*object,path); } // 사용자 파일이 없어져 게임 폴더의 것으로 돌아간다.
        }
        if (std::find(objects.begin(),objects.end(),object)==objects.end()) { if (objects.size()>=capacity) throw PhysicalLimitError("Tell 파일 목록의 원본 prefix 배열 범위 초과");objects.push_back(object);++index; }
    }
    for (std::size_t first=0;first<objects.size();++first) for (std::size_t next=first;next<objects.size();++next) { // 원문 두 겹 비교/교환 순서를 유지하며 표시 제목으로 정렬하지 않는다.
        if (o::AsciiLower(Narrow(objects[first]->Prefix()))>o::AsciiLower(Narrow(objects[next]->Prefix()))) std::swap(objects[first],objects[next]);
    }
    return objects;
}
void TellFileMenus::Append(std::string_view pattern,std::uint32_t command,std::string_view argument,bool emptyTitleUsesName,
    ScriptStringRing& strings,const std::function<void(const TellFileMenuItem&)>& emit) {
    const auto objects=Collect(pattern,40);
    for (const auto* object:objects) { // 같은 실제 cur 객체 안에서 제목과 메뉴 인자를 처리한다.
        const auto name=ObjectName(*object);o::Config current(config_.Registry(),"cur");current.Append("file="+name);const auto label=Title(config_,name,emptyTitleUsesName);
        TellFileMenuItem item;item.label=Narrow(label);item.separator=item.label.starts_with("--");if (!item.separator) { auto parameter=config_.SubstituteLocal(Decode(CString(argument)));Limit(parameter,1024);item.command=command;item.parameter=strings.Store(Narrow(parameter)); }
        if (!emit) throw std::logic_error("Tell 파일 목록의 실제 메뉴 작성 미연결");emit(item); // 구분선도 같은 cur 객체의 수명 안에서 생성한다.
    }
}
std::string TellFileMenus::Inline(std::string_view pattern,std::string_view command,std::string_view argument) {
    const auto objects=Collect(pattern,80);std::string result;std::vector<InlineRow> rows; // rows는 넘치는 목록을 줄일 때만 쓴다. 원문 String은 빈 본문으로 시작하며 구분선에는 링크를 추가하지 않는다.
    for (const auto* object:objects) { // 각 항목의 두 치환과 링크 조각 추가가 끝날 때까지 같은 cur.file을 유지한다.
        const auto name=ObjectName(*object);o::Config current(config_.Registry(),"cur");current.Append("file="+name);const auto label=Title(config_,name,true);if (label.starts_with("--")) continue;
        rows.push_back({result.size(),UserGuideFiles::Owns(object->GetRaw("path").value_or(""))});
        try { // 원문의 EH 상태6은 제목 처리 뒤 첫 인자 치환부터 현재 링크 작성 끝까지다.
            const auto source=Decode(CString(argument));const auto first=config_.SubstituteLocal(source);Limit(first,1024); // 원문 첫 조회의 반환값은 버리지만 파일/환경 조회 효과는 실행한다.
            result+="\n<a herf=\"cmd:";result+=CString(command);result+=',';const auto second=config_.SubstituteLocal(source);Limit(second,1024);result+=Narrow(second);result+="\">";result+=Narrow(label);result+="</a>"; // 원문 herf 철자·LF 위치와 인용/명령 대소문자를 수정하거나 escape하지 않는다.
        } catch (const PhysicalLimitError&) { throw; } // 원문 지역 오버런에 해당하는 무효 입력은 기존 명시 거부를 유지한다.
        catch (...) { result+="\n<a herf=\"cmd:";result+=CString(command);result+=",\">~rERROR ";result+=Narrow(label);result+="</a>"; } //4ce0ef는 이미 쓴 부분 문자열을 되돌리지 않고 오류 링크를 덧붙이며 다음 행으로 진행한다.
    }
    if (std::any_of(rows.begin(),rows.end(),[](const auto& row) { return row.user; })) KeepInlineBudget(result,rows); // 게임 폴더만 볼 때의 원본 바이트는 바꾸지 않는다.
    return result;
}
}
