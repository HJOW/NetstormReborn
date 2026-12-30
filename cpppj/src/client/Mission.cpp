// 원본: FUN_00482fb0 @ 00482fb0 (패치판 10.78, Mission.cpp) [신뢰도 A] ↔ CD판 FUN_00481020 (string/strong)
// 범위: `mission` 설정 객체 만들기, 추가 설정과 스크립트 읽기, `mission.loadFort`·`mission.missionType` 조회,
//       `fortSpec` 경로 계산까지. 그 뒤의 미션 종류 표 검색과 미션 객체 생성(+4 이름, +0x5c 설정)은 옮기지 않았다.
#include "client/Mission.h"
#include "o/OriginalText.h"
#include <stdexcept>
#include <utility>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MissionScript 형식의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: ReadFortPath, ReadFortSource, PriestTrainingProgressBody.
namespace {
// 원본이 조회하는 키의 접두어. 설정 객체 이름 "mission"에 구분자 '.'을 붙인 것이다.
constexpr std::string_view kMissionPrefix = "mission.";
//이미 선택한 같은 경로의 명시 부재/예외를 다른 자산 reader로 우회하지 않는다.
std::vector<std::uint8_t> ReadFortPath(const o::ConfigInterface::FileReader& source,std::string_view path) {
    auto bytes=source ? source(path) : std::nullopt;
    if (!bytes) throw std::runtime_error("Game file not found: "+std::string(path));return std::move(*bytes);
}
//최초 설치와 기존 로그인 reader도 같은 현재 fortSpec을 한 번 선택한다.
std::vector<std::uint8_t> ReadFortSource(o::ConfigInterface& configuration,const o::ConfigInterface::FileReader& source,std::string_view selectedFort) {
    return ReadFortPath(source,configuration.PathSpec("fortSpec",selectedFort));
}
// 사제 훈련의 성공 안내에 공식 목록용 완료 명령을 보완한다. 조회 자체는 설정을 쓰지 않으며 실제 Tell의 기존 Config 경로에서 저장한다(11.01 결함 수정1433).
std::string PriestTrainingProgressBody(std::string_view missionName,std::string_view sectionName,std::string_view body) {
    const auto mission=o::AsciiLower(missionName),section=o::AsciiLower(sectionName); // 파일명·사건명은 원본처럼 대소문자를 구별하지 않는다.
    std::string_view key; // 구판 별칭으로 시작해도 10.78의 공식 목록이 읽는 같은 완료 키를 사용한다.
    if ((mission=="bc1menu76" || mission=="bc1menu") && section.size()==17 && section.starts_with("ai") && section[2]>='2' && section[2]<='7' && section.substr(3)=="priestcaptured") key="Donebc1menu76";
    else if ((mission=="bc2bridging76" || mission=="bc2bridging") && (section=="ai2priestcaptured" || section=="succeeded")) key="Donebc2bridging76";
    return key.empty() ? std::string(body) : "<$Config,"+std::string(key)+"=1>"+std::string(body); // 태그 제거 뒤 원래 줄바꿈과 버튼·본문 배치를 유지한다.
}
}

// 원본 순서: 객체 생성 → 추가 설정(FUN_00440410) → `missionSpec` 경로의 파일(FUN_00440380).
MissionScript::MissionScript(o::ConfigInterface& configuration, std::string_view name, std::string_view extraSettings,o::ConfigInterface::FileReader source)
    : configuration_(configuration), name_(name),explicitSource_(static_cast<bool>(source)),source_(source ? std::move(source) : configuration.Reader()), script_(configuration.Registry(), "mission") {
    if (explicitSource_) script_.AppendArguments(extraSettings,source_);else configuration_.AppendConfigArguments(script_,extraSettings); // 명시작업source는같은namespace를유지하고일반Native만Config부모를쓴다.
    scriptPath_ = configuration_.PathSpec("missionSpec", name_);
    if (explicitSource_) { if (source_) if (const auto bytes=source_(scriptPath_)) script_.LoadBytes(*bytes); }else configuration_.LoadFile(script_,scriptPath_);
    if (script_.IsValid()) script_.Set("fileName", name_);
}
// 원본은 미션 설정 객체를 this로 FUN_004409d0을 부른다. 스크립트를 읽지 못했으면 찾지 못한다.
std::optional<std::string> MissionScript::Get(std::string_view key) {
    if (key=="title") if (auto display=LocalizedDisplayScript()) if (auto title=display->Get("title")) return title; // 표시제목만현재언어를읽고AI/SP등의실행키는기존객체를유지한다.
    return script_.Get(std::string(kMissionPrefix) + std::string(key));
}
// 미션 이름을 돌려준다.
const std::string& MissionScript::Name() const { return name_; }
// 스크립트 경로를 돌려준다.
const std::string& MissionScript::ScriptPath() const { return scriptPath_; }
// 버퍼가 만들어졌는지로 판단한다.
bool MissionScript::Loaded() const { return script_.IsValid(); }
// 값이 비어 있으면(없거나 빈 문자열) 미션 이름을 쓴다(원본은 출력 버퍼의 첫 글자로 판단한다).
std::string MissionScript::FortName() {
    const auto fort = Get("loadFort").value_or(std::string());
    return fort.empty() ? name_ : fort;
}
// `fortSpec`에 요새 이름을 넣어 경로를 만든다.
std::string MissionScript::FortPath() { return configuration_.PathSpec("fortSpec", FortName()); }
//같은 source의 명시 부재/예외를 다른 자산 reader로 우회하지 않는다. 기존 BaseFileSystem::Read의 부재 진단을 유지한다.
std::vector<std::uint8_t> MissionScript::ReadFortImage(std::string_view selectedFort) {
    return ReadFortSource(configuration_,source_,selectedFort);
}
//Config는 실제 Client 수명을 빌리고, 파일 namespace는 미션 객체 자체와 독립된 소유 복사로 유지한다.
std::function<std::vector<std::uint8_t>(std::string_view)> MissionScript::FortReader() const {
    return [configuration=&configuration_,source=source_](auto selectedFort) { return ReadFortSource(*configuration,source,selectedFort); };
}
// 파일 열기 전에 현재 fortSpec과 mapper를 한 번 적용한다. 반환한 읽기는 Config를 다시 조회하지 않는다.
MissionFortFileSelector MissionScript::FortFileSelector(std::function<std::string(std::string_view)> fileName) const {
    return [configuration=&configuration_,source=source_,fileName=std::move(fileName)](auto selectedFort) {
        const auto path=configuration->PathSpec("fortSpec",selectedFort);
        return MissionFortFileSelection{fileName ? fileName(path) : path,[source,path] { return ReadFortPath(source,path); }};
    };
}
// 같은 선택기를 즉시 읽는 기존 호출용 경계다. I/O가 Config를 바꿔도 이미 선택한 이름과 바이트를 함께 반환한다.
MissionFortFileReader MissionScript::FortFileReader(std::function<std::string(std::string_view)> fileName) const {
    return [select=FortFileSelector(std::move(fileName))](auto selectedFort) {
        auto selection=select(selectedFort);auto bytes=selection.read();
        return MissionFortSourceImage{std::move(bytes),std::move(selection.fileName)};
    };
}
//Guide 교체는 명시 작업 namespace를 유지하고 기본 자산 경계는 새 미션의 현재 Config에 맡긴다.
o::ConfigInterface::FileReader MissionScript::FileSource() const { return explicitSource_ ? source_ : o::ConfigInterface::FileReader{}; }
// 없으면 빈 문자열이다.
std::string MissionScript::MissionType() { return Get("missionType").value_or(std::string()); }
// Section은 접두어 없이 현재 언어의 본문을 조회하고 사제 훈련 1·2단계의 성공 기록만 보완한다.
std::optional<std::string> MissionScript::Section(std::string_view name) const {
    if (auto display=LocalizedDisplayScript()) if (const auto body=display->Section(name)) return PriestTrainingProgressBody(name_,name,*body); // 표시 언어와 무관하게 같은 성공 기록을 보완하며 부재는 기존 본문으로 돌아간다.
    const auto section = script_.Section(name);
    return section ? std::optional<std::string>(PriestTrainingProgressBody(name_,name,*section)) : std::nullopt;
}
// 스크립트 본문의 원래 섹션 순서와 끝 세미콜론을 그대로 반환한다.
std::string MissionScript::SectionNames(std::string_view prefix) const { return script_.SectionNames(prefix); }
// 객체 접두어를 더하지 않고 현재 미션 Config에 직접 기록하여 Start의 실제 설정 쓰기를 연결한다.
bool MissionScript::Set(std::string_view key,std::string_view value) { return script_.Set(key,value); }
// 원문00482bf0의00594fa0/Config 쓰기를 현재 Guide가 소유한 실제 미션 생성에 연결한다.
std::unique_ptr<MissionScript> CreateGuideMissionScript(o::ConfigInterface& configuration,std::string_view name,bool& missionMode,o::ConfigInterface::FileReader source) {
    auto mission=std::make_unique<MissionScript>(configuration,name,std::string_view{},std::move(source));missionMode=true;configuration.Set("global.inMission","1");return mission;
}
// 원문00483210/00483260은 보유 Config 해제 뒤 Native0,그 뒤 global.inMission0을 공개한다.
void ReleaseGuideMissionScript(std::unique_ptr<MissionScript>& mission,bool& missionMode,o::ConfigInterface& configuration) {
    if (!mission) return;mission.reset();missionMode=false;configuration.Set("global.inMission","0"); //전체 State cleanup이나 Editor prefix에서 원문에 없는 모드 초기화를 추가하지 않는다.
}
}

namespace netstorm::client { // 표시언어가바뀌어도현재월드의실행대본을교체하지않는다.
std::unique_ptr<o::Config> MissionScript::LocalizedDisplayScript() const {
    const auto path=configuration_.PathSpec("missionSpec",name_);if (path.empty() || path==scriptPath_) return {}; // 같은파일은기존캐시/원문조회만사용한다.
    auto display=std::make_unique<o::Config>(configuration_.Registry()); // 익명객체라현재mission의등록이름/우선권을덮지않는다.
    if (explicitSource_) { if (source_) if (const auto bytes=source_(path)) display->LoadBytes(*bytes); }else configuration_.LoadFile(*display,path); // 명시작업source의부재를공식번들로우회하지않는다.
    return display->IsValid() ? std::move(display):std::unique_ptr<o::Config>{};
}
}
