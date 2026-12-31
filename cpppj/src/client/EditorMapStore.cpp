// 편집 맵 저장소의 구현이다. 실제 쓰기는 모두 사용자 맵 폴더의 원자적 저장을 거친다. (2026-12-31 CP-NSMAP-3)
#include "client/EditorMapStore.h"
#include "client/EditorMapCatalogFiles.h"
#include "client/ScenarioDocument.h"
#include "o/OriginalText.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <array>
#include <stdexcept>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 EditorMapStore의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다.
namespace {
constexpr std::string_view kExtension=".nsmap"; // 새 포맷의 확장자다.
constexpr int kFortSections=35; // `.fort`가 이름을 붙여 쓰는 구역 수다.
// 경로의 마지막 확장자를 바꾼다. 폴더 이름의 점은 건드리지 않는다.
std::string WithExtension(std::string_view path,std::string_view extension) {
    const auto slash=path.find_last_of("\\/"),dot=path.find_last_of('.');const bool has=dot!=path.npos && (slash==path.npos || dot>slash);return std::string(path.substr(0,has ? dot : path.size()))+std::string(extension);
}
// 경로의 소문자 확장자다. 점은 빼고, 없으면 비어 있다.
std::string Extension(std::string_view path) {
    const auto slash=path.find_last_of("\\/"),dot=path.find_last_of('.');return dot==path.npos || (slash!=path.npos && dot<slash) ? std::string{} : o::AsciiLower(path.substr(dot+1));
}
// 게임이 읽는 여섯 언어의 확장자인지 본다.
bool Language(std::string_view name) { return std::find(std::begin(kNsmapLanguages),std::end(kNsmapLanguages),name)!=std::end(kNsmapLanguages); }
// 열거한 경로의 맵 이름이다. 원본 목록처럼 첫 점 앞까지다.
std::string Stem(std::string_view path) { const auto slash=path.find_last_of("\\/");const auto leaf=path.substr(slash==path.npos ? 0 : slash+1);return std::string(leaf.substr(0,leaf.find('.'))); }
// 바이트를 LF 대본으로 바꾼다. 암호화된 원본과 Windows-1252도 읽는다.
std::string Script(std::span<const std::uint8_t> bytes) {
    try { auto text=ScenarioDocument::FromBytes(bytes).Text();if (text.starts_with("mQdsT")) text.erase(0,5);return NormalizeNsmapNewlines(text); } // 암호화 서명은 대본의 내용이 아니다.
    catch (const std::invalid_argument& error) { throw NsmapError("badScript",error.what()); }
}
// `.fort`를 구역으로 나눈다. 잘못된 뒤쪽은 버린다.
std::vector<std::span<const std::uint8_t>> Sections(std::span<const std::uint8_t> fort) {
    std::vector<std::span<const std::uint8_t>> result;
    for (std::size_t at=2;at+2<=fort.size() && result.size()<kFortSections;) { const auto length=static_cast<std::size_t>(fort[at]|fort[at+1]<<8);if (length<2 || at+length>fort.size()) break;result.push_back(fort.subspan(at+2,length-2));at+=length; } // 이름이 있는 구역만 모은다.
    return result;
}
// nsmap을 읽고, 게임이 읽을 이름 있는 구역이 모두 있는지도 본다. 모자라면 손상된 지도다. 형식 검사는 짧은 지도도 받지만 게임은 열 수 없다(2026-12-31 1605).
NsmapDocument DecodeMap(std::span<const std::uint8_t> bytes) { auto document=DecodeNsmap(bytes);if (Sections(document.fort).size()<kFortSections) throw NsmapError("badMap","지도의 구역이 모자랍니다");return document; }
// 사용자가 고치는 내용이 달라졌는지 본다. 저장할 때마다 바뀌는 자금 난수·상태·소유자 구역은 보지 않는다.
bool MapChanged(std::span<const std::uint8_t> left,std::span<const std::uint8_t> right) {
    const auto first=Sections(left),second=Sections(right);if (first.size()!=second.size()) return true;
    for (std::size_t index=0;index<first.size();++index) { // 지도·배지·영역·타입·기술·덱과 영역별 구역이다.
        const bool content=index==4 || index==5 || index==6 || index==7 || index==9 || index==11 || index>=15;if (content && !std::ranges::equal(first[index],second[index])) return true;
    }
    return false;
}
// 원본 목록이 "손상"으로 표시하는 빈 지도다. 손상된 nsmap의 이름을 목록에 남길 때만 쓴다.
std::vector<std::uint8_t> DamagedFort() {
    std::vector<std::uint8_t> result{0x46,0};
    for (int index=0;index<kFortSections;++index) { // 소유자와 상태 구역만 최소 길이로 채운다.
        const std::size_t size=index==0 ? 6 : index==1 ? 28 : 0;result.push_back(static_cast<std::uint8_t>(size+2));result.push_back(0);const auto start=result.size();result.resize(start+size);
        if (index==1) { result[start]=1;result[start+17]=2; } // 첫 바이트의 1은 손상 표시, 17번째의 2는 편집할 수 있는 단독 맵이다.
    }
    return result;
}
}
// 열어 둔 맵 하나의 상태다.
struct EditorMapStore::Session {
    std::string name,key; // 맵 이름과 비교용 `.fort` 경로다.
    std::string target; // nsmap 설정 경로다.
    NsmapDocument document; // 마지막으로 저장했거나 처음 읽은 문서다.
    std::vector<NsmapMergeIssue> issues; // 기존 맵을 합치지 못한 구역이다. 한 번 알리면 비운다.
    std::optional<std::vector<std::uint8_t>> disk; // 마지막으로 본 nsmap 파일 바이트다. 다른 프로그램이 바꿨는지 볼 때 쓴다.
    std::vector<std::uint8_t> latest,baseline; // 편집 코드가 마지막으로 저장하려던 지도와, 연 직후의 지도다.
    bool fresh{},opening{true},renaming{}; // 새로 만든 맵인지, 여는 중인지, 다른 이름으로 저장하는 중인지다.
    std::string previous; // 다른 이름으로 저장하는 동안의 원래 `.fort` 경로다.
    std::string failure; // 지도 저장 요청 안에서 생긴 오류다.
};
EditorMapStore::EditorMapStore(std::shared_ptr<EditorCatalogWorkspace> workspace,o::ConfigInterface& config,EditorMapStoreHooks hooks):workspace_(std::move(workspace)),config_(config),hooks_(std::move(hooks)),overlay_(std::make_shared<EditorMapOverlay>()) {
    if (!workspace_ || !hooks_.editing || !hooks_.language) throw std::invalid_argument("편집 맵 저장소의 연결 누락");
    const auto mine=[this](const std::filesystem::path& path) { return session_ && Extension(platform::PathToUtf8(path))=="fort" && Key(platform::PathToUtf8(path))==session_->key; }; // 열어 둔 맵의 경로만 바꾼다. 멀티플레이 요새는 여기에 오지 않는다.
    overlay_->read=[this,mine](const auto& path)->std::optional<std::vector<std::uint8_t>> { return mine(path) && session_->disk ? std::optional(session_->document.fort) : std::nullopt; };
    overlay_->target=[this,mine](const auto& path)->std::optional<std::filesystem::path> { return mine(path) && session_->disk ? std::optional(workspace_->Resolve(session_->target)) : std::nullopt; };
    overlay_->write=[this](const auto& path,auto bytes) { return Write(path,bytes); };
    overlay_->remove=[this,mine](const auto& path) { return session_ && Extension(platform::PathToUtf8(path))=="fort" && ((mine(path) && (session_->disk || session_->renaming)) || (session_->renaming && Key(platform::PathToUtf8(path))==session_->previous)); }; // 기존 파일과 저장한 nsmap은 편집 코드가 지울 수 없다.
}
EditorMapStore::~EditorMapStore()=default;
std::shared_ptr<const EditorMapOverlay> EditorMapStore::Overlay() const { return overlay_; }
std::string EditorMapStore::FortPath(std::string_view name) const { return config_.PathSpec("fortSpec",name); }
std::string EditorMapStore::Key(std::string_view fortPath) const { return o::AsciiLower(platform::PathToUtf8(workspace_->Resolve(fortPath),true)); }
// 기존 목록의 순서를 지키고, nsmap만 있는 이름은 이름순 자리에 끼워 넣는다.
std::vector<std::string> EditorMapStore::Enumerate(std::string_view fortPattern) {
    auto result=workspace_->Enumerate(fortPattern);const auto order=[](std::string_view path) { auto name=Stem(path);std::transform(name.begin(),name.end(),name.begin(),[](char value) { return value>='a' && value<='z' ? static_cast<char>(value-32) : value; });return name; }; // Windows의 폴더 순서처럼 대문자로 비교한다.
    for (const auto& path:workspace_->Enumerate(WithExtension(fortPattern,kExtension))) { // 같은 이름의 기존 맵이 있으면 그 줄을 함께 쓴다.
        const auto name=order(path);if (name.empty() || std::any_of(result.begin(),result.end(),[&](const auto& other) { return order(other)==name; })) continue;
        result.insert(std::find_if(result.begin(),result.end(),[&](const auto& other) { return order(other)>name; }),WithExtension(path,".fort"));
    }
    return result;
}
// nsmap이 있으면 같은 이름의 기존 지도를 대신 읽지 않는다.
std::optional<std::vector<std::uint8_t>> EditorMapStore::ReadForList(std::string_view fortPath) {
    if (const auto bytes=workspace_->Peek(WithExtension(fortPath,kExtension))) {
        try { return DecodeMap(*bytes).fort; }catch (const NsmapError& error) { if (hooks_.log) hooks_.log(std::string(fortPath)+": "+error.what());return DamagedFort(); }
    }
    return workspace_->Read(fortPath);
}
bool EditorMapStore::HasMission(std::string_view name) const { return workspace_->Peek(WithExtension(FortPath(name),kExtension)).has_value(); }
bool EditorMapStore::Taken(std::string_view name) const { return HasMission(name) || workspace_->Peek(FortPath(name)).has_value(); }
void EditorMapStore::Check(std::string_view name) const {
    const auto bytes=workspace_->Peek(WithExtension(FortPath(name),kExtension));if (!bytes) return;
    try { static_cast<void>(DecodeMap(*bytes)); }catch (const NsmapError& error) { if (hooks_.log) hooks_.log(std::string(name)+kExtension.data()+": "+error.what());throw; }
}
// 언어별 파일은 사용자 폴더를 먼저, 없으면 게임 폴더를 본다. 읽기만 하고 복사하지 않는다.
std::optional<NsmapDocument> EditorMapStore::Legacy(std::string_view name,std::vector<NsmapMergeIssue>& issues) const {
    const auto path=FortPath(name);const auto fort=workspace_->Peek(path);if (!fort) return std::nullopt;std::map<std::string,std::string> scripts;
    for (const auto language:kNsmapLanguages) if (const auto bytes=workspace_->Peek(WithExtension(path,"."+std::string(language)))) scripts.emplace(language,Script(*bytes)); // 있는 언어만 모은다.
    if (scripts.empty()) scripts.emplace("english",NormalizeNsmapNewlines(CreateDefaultEditorScenario(name).Text())); // 대본이 없는 맵은 새 맵과 같은 기본 시나리오로 시작한다.
    auto result=ConvertNsmap(*fort,scripts,hooks_.language());issues=std::move(result.issues);return std::move(result.document);
}
// 같은 맵을 여는 중에 다시 부르면 그대로 둔다.
void EditorMapStore::Open(std::string_view name) {
    const auto path=FortPath(name);const auto key=Key(path);if (session_ && session_->opening && session_->key==key) return;
    auto next=std::make_unique<Session>();next->name=name;next->key=key;next->target=WithExtension(path,kExtension);next->disk=workspace_->Read(next->target); // 게임 폴더에 든 nsmap은 이때 사용자 폴더로 한 번 복사된다.
    if (next->disk) next->document=DecodeMap(*next->disk);
    else if (auto legacy=Legacy(name,next->issues)) next->document=std::move(*legacy);
    else { next->fresh=true;const auto script=NormalizeNsmapNewlines(CreateDefaultEditorScenario(name).Text());next->document=ConvertNsmap(DamagedFort(),{{"english",script}}).document;next->document.fort.clear(); } // 지도는 편집 코드가 새로 만들어 보낸다.
    session_=std::move(next);
}
void EditorMapStore::FinishOpening() {
    if (!session_ || !session_->opening) return;session_->opening=false;session_->baseline=session_->latest;if (session_->fresh) Persist(); // 새 맵만 여는 순간 파일을 만든다.
}
void EditorMapStore::Close() { session_.reset(); }
bool EditorMapStore::Active() const { return session_!=nullptr; }
const std::string& EditorMapStore::Name() const { if (!session_) throw std::logic_error("열어 둔 편집 맵이 없습니다");return session_->name; }
bool EditorMapStore::Stored() const { return session_ && session_->disk; }
const NsmapDocument& EditorMapStore::Document() const { if (!session_) throw std::logic_error("열어 둔 편집 맵이 없습니다");return session_->document; }
// 편집 코드는 저장 실패를 처리하지 못하므로 오류를 적어 두고 ThrowFailure에서 던진다.
bool EditorMapStore::Write(const std::filesystem::path& path,std::span<const std::uint8_t> bytes) {
    if (!session_ || Extension(platform::PathToUtf8(path))!="fort") return false;const auto key=Key(platform::PathToUtf8(path));
    if (session_->renaming && key==session_->previous) return true; // 다른 이름으로 저장할 때 원래 맵은 바꾸지 않는다.
    if (key!=session_->key) return false;if (!hooks_.editing()) return true; // Test Battle의 지도는 저장하지 않는다.
    session_->latest.assign(bytes.begin(),bytes.end());if (session_->opening || session_->renaming || !MapChanged(session_->baseline,session_->latest)) return true;
    try { Persist(); }catch (const std::exception& error) { session_->failure=error.what(); }return true;
}
void EditorMapStore::ThrowFailure() { if (session_ && !session_->failure.empty()) throw std::runtime_error(std::exchange(session_->failure,{})); }
// 오류가 있는 문서는 저장하지 않고, 여는 동안 다른 곳에서 바뀐 파일은 덮어쓰지 않는다.
void EditorMapStore::Persist() {
    auto& session=*session_;auto next=session.document;if (!session.latest.empty()) next.fort=session.latest;CheckNsmapFort(next.fort);
    for (const auto& issue:InspectNsmap(next)) if (issue.error) throw NsmapError(issue.code,issue.language+"/"+issue.where); // 첫 오류의 자리를 알린다.
    const auto bytes=EncodeNsmap(next);if (bytes.size()>kNsmapMaximumBytes) throw NsmapError("tooLarge","파일이 4MB를 넘습니다");
    const auto actual=workspace_->Files().TryRead(platform::PathToUtf8(workspace_->Resolve(session.target)));if (actual!=session.disk) throw NsmapError("changedOutside","편집하는 동안 다른 곳에서 파일이 바뀌었습니다");
    if (!session.disk || bytes!=*session.disk) workspace_->Files().WriteAtomic(platform::PathToUtf8(workspace_->Resolve(session.target)),bytes);
    const bool created=!session.disk;session.document=std::move(next);session.disk=bytes;session.baseline=session.latest;session.fresh=false;session.failure.clear();
    if (created && hooks_.changed) hooks_.changed();if (auto issues=std::exchange(session.issues,{});!issues.empty() && hooks_.merged) hooks_.merged(issues);
}
void EditorMapStore::Save() { if (!session_) throw std::logic_error("저장할 편집 맵이 없습니다");Persist(); }
// 저장하지 못하면 문서를 되돌려 화면의 보류 내용과 어긋나지 않게 한다.
void EditorMapStore::SaveScenario(const NsmapDocument& document) {
    if (!session_) throw std::logic_error("저장할 편집 맵이 없습니다");auto previous=session_->document;auto next=document;next.fort=previous.fort;session_->document=std::move(next);
    try { Persist(); }catch (...) { session_->document=std::move(previous);throw; }
}
// 게임 안의 이름을 바꾸는 동안 두 경로의 쓰기와 지우기를 모두 받아 두고, 끝난 뒤 새 파일을 만든다.
void EditorMapStore::SaveAs(std::string_view name,const NsmapDocument* scenario,const std::function<void()>& rename) {
    if (!session_) throw std::logic_error("저장할 편집 맵이 없습니다");if (Taken(name)) throw NsmapError("nameTaken","같은 이름의 맵이 이미 있습니다");
    auto old=std::make_unique<Session>(*session_);auto& session=*session_;if (scenario) { auto next=*scenario;next.fort=session.document.fort;session.document=std::move(next); }
    const auto path=FortPath(name);session.previous=session.key;session.name=name;session.key=Key(path);session.target=WithExtension(path,kExtension);session.disk.reset();session.renaming=true;
    try { rename(); }catch (...) { session_=std::move(old);throw; }session.renaming=false;session.previous.clear();Persist(); // 새 파일을 쓰지 못하면 다음 저장에서 다시 시도한다.
}
// 이름마다 처음 찾은 결과를 기억해, 미션 도중 파일이 바뀌어도 지도와 대본이 섞이지 않는다.
o::ConfigInterface::FileReader EditorMapStore::MissionReader(o::ConfigInterface::FileReader fallback) const {
    using Cache=std::map<std::string,std::shared_ptr<const NsmapDocument>>;const auto cache=std::make_shared<Cache>();
    return [workspace=workspace_,cache,fallback=std::move(fallback),log=hooks_.log](std::string_view path)->std::optional<std::vector<std::uint8_t>> {
        const auto extension=Extension(path);if (extension!="fort" && !Language(extension)) return fallback ? fallback(path) : std::nullopt; // 그림·음악·설정은 nsmap과 관계없다.
        auto key=o::AsciiLower(WithExtension(path,{}));std::replace(key.begin(),key.end(),'\\','/');auto found=cache->find(key);
        if (found==cache->end()) {
            std::shared_ptr<const NsmapDocument> document;
            if (const auto bytes=workspace->Peek(WithExtension(path,kExtension))) { try { document=std::make_shared<const NsmapDocument>(DecodeMap(*bytes)); }catch (const NsmapError& error) { if (log) log(std::string(path)+": "+error.what());throw; } } // 손상된 파일 대신 기존 맵을 쓰지 않는다.
            found=cache->emplace(key,std::move(document)).first;
        }
        if (!found->second) return fallback ? fallback(path) : std::nullopt;return extension=="fort" ? found->second->fort : NsmapScriptBytes(*found->second,extension);
    };
}
o::ConfigInterface::FileReader EditorMapStore::TestReader() const {
    return MissionReader([workspace=workspace_](std::string_view path) { auto bytes=workspace->Read(path);if (!bytes && Language(Extension(path))) bytes=workspace->Read(WithExtension(path,".english"));return bytes; });
}
}
