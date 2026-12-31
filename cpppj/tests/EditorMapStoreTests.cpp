// 22차 편집 맵 저장소와 시나리오 화면을 임시 폴더의 실제 파일로 검사한다. 게임 창은 열지 않는다. (2026-12-31 CP-NSMAP-3~6)
#include "TestSupport.h"
#include "client/CampaignTemplateStorage.h"
#include "client/EditorMapCatalogFiles.h"
#include "client/EditorMapStore.h"
#include "client/EditorScenarioController.h"
#include "client/KoreanResources.h"
#include "o/BaseFile.h"
#include "o/OriginalText.h"
#include "platform/Utf8Path.h"
#include <atomic>
#include <filesystem>
#include <fstream>
#ifndef NOMINMAX
#define NOMINMAX // 표준 min/max를 가리지 않게 한다.
#endif
#include <windows.h>

using namespace netstorm::client;
namespace fs=std::filesystem;

namespace { // 이 파일의 검사 도우미다.
// 파일을 바이트 그대로 쓴다.
void Put(const fs::path& path,std::span<const std::uint8_t> bytes) { fs::create_directories(path.parent_path());std::ofstream(path,std::ios::binary).write(reinterpret_cast<const char*>(bytes.data()),static_cast<std::streamsize>(bytes.size())); }
// 글자를 파일로 쓴다.
void Put(const fs::path& path,std::string_view text) { Put(path,std::span(reinterpret_cast<const std::uint8_t*>(text.data()),text.size())); }
// 구역 35개가 있는 작은 지도다. chaff와 money만 바꿀 수 있다.
std::vector<std::uint8_t> Fort(std::uint8_t chaff,std::uint8_t money=0) {
    std::vector<std::uint8_t> result{0x46,0};
    for (int index=0;index<35;++index) { const std::vector<std::uint8_t> body=index==4 ? std::vector<std::uint8_t>{chaff} : index==10 ? std::vector<std::uint8_t>{money,0,0,0} : std::vector<std::uint8_t>{};result.push_back(static_cast<std::uint8_t>(body.size()+2));result.push_back(0);result.insert(result.end(),body.begin(),body.end()); } // 4는 지도, 10은 자금 구역이다.
    return result;
}
// 게임 폴더와 사용자 폴더가 있는 한 벌의 저장소다. 끝나면 임시 폴더를 지운다.
struct Scene {
    fs::path root; // 이 시험만 쓰는 임시 폴더다.
    bool editing{true}; // 편집 화면인지 흉내 낸다.
    std::string language{"korean"}; // 지금 게임 언어다.
    std::size_t merged{},changed{}; // 합치지 못한 알림과 목록 갱신 횟수다.
    std::shared_ptr<EditorFiles> files; // 편집 코드가 쓰는 파일 장치다.
    std::shared_ptr<EditorCatalogWorkspace> workspace; // 사용자 맵 폴더다.
    netstorm::o::ConfigInterface config{netstorm::o::ConfigInterface::FileReader{}}; // 경로 설정만 넣은 설정이다.
    std::unique_ptr<EditorMapStore> store; // 검사 대상이다.
    Scene() {
        static std::atomic<int> serial{};root=fs::temp_directory_path()/("nsmap-store-"+std::to_string(::GetCurrentProcessId())+"-"+std::to_string(++serial));fs::remove_all(root);fs::create_directories(root/"game/D");
        files=std::make_shared<EditorFiles>(root/"user/CustomMaps",std::vector<fs::path>{root/"game"});EditorCatalogSourceDevices source;source.root=root/"game";source.metadataRoot=root/"user/Editor";workspace=std::make_shared<EditorCatalogWorkspace>(files,source);
        config.Configuration().Assign("fortSpec=\\D\\{local.1}.fort\nmissionSpec=\\D\\{local.1}.korean\n");EditorMapStoreHooks hooks;hooks.editing=[this] { return editing; };hooks.language=[this] { return language; };hooks.merged=[this](const auto&) { ++merged; };hooks.changed=[this] { ++changed; };
        store=std::make_unique<EditorMapStore>(workspace,config,std::move(hooks));files->BindMapOverlay(store->Overlay());
    }
    ~Scene() { files->BindMapOverlay({});store.reset();workspace.reset();files.reset();std::error_code error;fs::remove_all(root,error); } // 잠금 파일을 닫은 뒤 지운다.
    fs::path Game(std::string_view name) const { return root/"game/D"/name; } // 게임 폴더의 맵 파일이다.
    fs::path User(std::string_view name) const { return root/"user/CustomMaps/D"/name; } // 사용자 폴더의 맵 파일이다.
    void Write(std::string_view name,std::span<const std::uint8_t> bytes) { files->Writer().write(netstorm::platform::PathToUtf8(User(name)),bytes); } // 편집 코드의 지도 저장이다.
    std::vector<std::string> UserFiles() const { std::vector<std::string> result;if (fs::exists(User(""))) for (const auto& entry:fs::directory_iterator(User(""))) result.push_back(entry.path().filename().string());std::sort(result.begin(),result.end());return result; } // 사용자 맵 폴더의 파일 이름이다.
    NsmapDocument Saved(std::string_view name) const { return DecodeNsmap(netstorm::o::ReadFileBytes(User(name))); } // 저장된 nsmap을 읽는다.
};
// 거부하면서 준 오류 코드다. 거부하지 않으면 비어 있다.
template<class Action> std::string Refusal(const Action& action) { try { action(); }catch (const NsmapError& error) { return error.Code(); }catch (const std::exception&) { return "other"; }return {}; }
constexpr std::string_view kEnglish="[Header]\r\ntitle=\"Old\"\r\nmyStartMoney=100\r\n[A.]\r\nHello\r\n$Button=Go!,DoNothing,0\r\n[END]\r\n"; // 기존 영어 대본이다.
constexpr std::string_view kGerman="[Header]\r\ntitle=\"Alt\"\r\nmyStartMoney=999\r\n[A.]\r\nHallo\r\n$Button=Los!,DoNothing,0\r\n[END]\r\n"; // 자금이 다른 기존 독일어 대본이다.
}

// 기존 맵은 열기만 해서는 파일이 생기지 않고, 지도가 바뀌거나 저장할 때 nsmap이 생긴다. 원래 파일은 그대로다.
TEST_CASE(EditorMapStore_LegacyMapConvertsOnlyWhenSaved) {
    Scene scene;Put(scene.Game("OLD.fort"),Fort(1));Put(scene.Game("OLD.english"),kEnglish);Put(scene.Game("OLD.german"),kGerman);auto& store=*scene.store;
    store.Open("OLD");CHECK(!store.Stored() && store.Document().texts.contains("german"));scene.Write("OLD.fort",Fort(1,7));store.FinishOpening();scene.Write("OLD.fort",Fort(1,9));CHECK(scene.UserFiles().empty());store.ThrowFailure();
    scene.Write("OLD.fort",Fort(2,9));store.ThrowFailure();CHECK((scene.UserFiles()==std::vector<std::string>{"OLD.nsmap"}));CHECK(scene.merged==1 && scene.changed==1);
    const auto saved=scene.Saved("OLD.nsmap");CHECK(saved.fort==Fort(2,9) && ExpandNsmap(saved,"german").find("Hallo")!=std::string::npos && ExpandNsmap(saved,"german").find("myStartMoney=100")!=std::string::npos);
    CHECK(netstorm::o::ReadFileBytes(scene.Game("OLD.fort"))==Fort(1));scene.Write("OLD.fort",Fort(3));CHECK(scene.Saved("OLD.nsmap").fort==Fort(3) && scene.merged==1);
    store.Close();store.Open("OLD");CHECK(store.Stored());store.Close();CHECK(fs::remove(scene.User("OLD.nsmap")));store.Open("OLD");CHECK(!store.Stored() && store.Document().fort==Fort(1)); // 지우면 기존 맵이 다시 열린다.
    store.FinishOpening();store.Save();CHECK(scene.Saved("OLD.nsmap").fort==Fort(1));
}
// 새 맵은 여는 순간 기본 시나리오가 든 파일 하나만 생긴다. 대본이 없는 기존 맵도 같은 기본 시나리오로 시작한다.
TEST_CASE(EditorMapStore_NewMapIsOneFile) {
    Scene scene;scene.store->Open("NEW");scene.Write("NEW.fort",Fort(1));CHECK(scene.UserFiles().empty());scene.store->FinishOpening();CHECK((scene.UserFiles()==std::vector<std::string>{"NEW.nsmap"}));
    const auto saved=scene.Saved("NEW.nsmap");CHECK(saved.fort==Fort(1) && saved.defaultLanguage=="english" && saved.texts.at("english").at("title")=="NEW" && ExpandNsmap(saved,"korean").find("myStartMoney=5000")!=std::string::npos);
    Put(scene.Game("BARE.fort"),Fort(1));scene.store->Open("BARE");CHECK(scene.store->Document().texts.at("english").at("title")=="BARE");
}
// 같은 이름은 목록에 한 번만 나오고 nsmap의 지도를 읽는다. 손상되거나 새 버전이면 기존 맵을 대신 열지 않는다.
TEST_CASE(EditorMapStore_ListPrefersNsmapAndKeepsDamagedRow) {
    Scene scene;for (const auto name:{"AAA","MMM","ZZZ"}) Put(scene.Game(std::string(name)+".fort"),Fort(1)); // 기존 맵 세 개다.
    NsmapDocument document;document.fort=Fort(5);document.scenario="[A.]";document.texts["english"];const auto bytes=EncodeNsmap(document);Put(scene.User("mmm.nsmap"),bytes);Put(scene.User("NEW.nsmap"),bytes);Put(scene.User("ZZZ.nsmap"),std::string_view("{broken"));
    std::vector<std::string> names;for (const auto& path:scene.store->Enumerate("\\D\\*.fort")) if (const auto stem=fs::path(path).stem().string();stem!="." && !stem.empty()) names.push_back(stem); // 폴더 항목은 뺀다.
    CHECK((names==std::vector<std::string>{"AAA","MMM","NEW","ZZZ"}));CHECK(scene.store->ReadForList("\\D\\MMM.fort")==Fort(5) && scene.store->ReadForList("\\D\\AAA.fort")==Fort(1));
    const auto damaged=scene.store->ReadForList("\\D\\ZZZ.fort");CHECK(damaged && *damaged!=Fort(1));CHECK(Refusal([&] { scene.store->Check("ZZZ"); })=="badJson");CHECK(Refusal([&] { scene.store->Open("ZZZ"); })=="badJson" && !scene.store->Active());
    auto text=std::string(bytes.begin(),bytes.end());text.replace(text.find("\"formatVersion\": 1"),18,"\"formatVersion\": 2");Put(scene.User("NEW.nsmap"),text);CHECK(Refusal([&] { scene.store->Check("NEW"); })=="newerVersion");CHECK(Refusal([&] { scene.store->Check("AAA"); }).empty());
    document.fort={0x46,0,2,0};Put(scene.User("NEW.nsmap"),EncodeNsmap(document));CHECK(Refusal([&] { scene.store->Check("NEW"); })=="badMap");CHECK(scene.store->ReadForList("\\D\\NEW.fort")==damaged); // 구역이 모자란 지도도 손상된 맵이다.
    CHECK(scene.store->Taken("aaa") && scene.store->Taken("NEW") && !scene.store->Taken("FREE"));
}
// 다른 이름으로 저장하면 새 파일만 생기고 원래 맵은 저장한 내용과 파일이 모두 그대로다.
TEST_CASE(EditorMapStore_SaveAsKeepsOriginal) {
    Scene scene;auto& store=*scene.store;store.Open("ONE");scene.Write("ONE.fort",Fort(1));store.FinishOpening();const auto before=netstorm::o::ReadFileBytes(scene.User("ONE.nsmap"));
    const auto rename=[&] { scene.Write("ONE.fort",Fort(8));scene.Write("TWO.fort",Fort(8));scene.files->Delete(netstorm::platform::PathToUtf8(scene.User("ONE.fort"))); };CHECK(Refusal([&] { store.SaveAs("one",nullptr,rename); })=="nameTaken");
    store.SaveAs("TWO",nullptr,rename);CHECK(store.Name()=="TWO" && scene.Saved("TWO.nsmap").fort==Fort(8));CHECK(netstorm::o::ReadFileBytes(scene.User("ONE.nsmap"))==before);CHECK((scene.UserFiles()==std::vector<std::string>{"ONE.nsmap","TWO.nsmap"}));
}
// Test Battle의 지도는 저장하지 않고, 다른 프로그램이 바꾼 파일은 덮어쓰지 않으며, 편집을 끝내면 기존 방식으로 쓴다.
TEST_CASE(EditorMapStore_ProtectsStoredFile) {
    Scene scene;auto& store=*scene.store;store.Open("MAP");scene.Write("MAP.fort",Fort(1));store.FinishOpening();scene.editing=false;scene.Write("MAP.fort",Fort(4));CHECK(scene.Saved("MAP.nsmap").fort==Fort(1));scene.editing=true;
    const auto path=netstorm::platform::PathToUtf8(scene.User("MAP.fort"));CHECK(scene.files->TryRead(path)==Fort(1) && scene.files->Exists(path)==5 && !scene.files->ReadOnly(path));scene.files->Delete(path);CHECK(fs::exists(scene.User("MAP.nsmap")));
    auto other=scene.Saved("MAP.nsmap");other.texts["english"]["title"]="Changed";const auto bytes=EncodeNsmap(other);Put(scene.User("MAP.nsmap"),bytes);scene.Write("MAP.fort",Fort(6));CHECK(Refusal([&] { store.ThrowFailure(); })=="other");CHECK(Refusal([&] { store.Save(); })=="changedOutside");CHECK(netstorm::o::ReadFileBytes(scene.User("MAP.nsmap"))==bytes);
    store.Close();scene.Write("MAP.fort",Fort(7));CHECK(netstorm::o::ReadFileBytes(scene.User("MAP.fort"))==Fort(7) && netstorm::o::ReadFileBytes(scene.User("MAP.nsmap"))==bytes); // 멀티플레이 요새의 저장이다.
}
// 미션은 지도와 대본을 같은 파일에서 읽고, 도중에 파일이 바뀌어도 처음 내용을 쓴다.
TEST_CASE(EditorMapStore_MissionReadsOneFile) {
    Scene scene;Put(scene.Game("OLD.fort"),Fort(1));Put(scene.Game("OLD.english"),kEnglish);auto& store=*scene.store;store.Open("MAP");scene.Write("MAP.fort",Fort(2));store.FinishOpening();const auto read=store.TestReader();
    CHECK(read("\\D\\MAP.fort")==Fort(2));const auto script=read("\\D\\MAP.korean");CHECK(script && ScenarioDocument::FromBytes(*script).Raw("title")=="MAP");scene.Write("MAP.fort",Fort(3));CHECK(read("\\D\\MAP.fort")==Fort(2) && store.TestReader()("\\D\\MAP.fort")==Fort(3));
    CHECK(read("\\D\\OLD.fort")==Fort(1));const auto old=read("\\D\\OLD.korean");CHECK(old && ScenarioDocument::FromBytes(*old).Raw("title")=="Old");CHECK(!read("\\D\\NONE.fort"));
    std::size_t asked{};const auto mission=store.MissionReader([&](auto) { ++asked;return std::optional<std::vector<std::uint8_t>>{}; });CHECK(mission("\\D\\MAP.german") && !asked);CHECK(!mission("\\D\\MAP.gif") && !mission("\\D\\OLD.fort") && asked==2);CHECK(store.HasMission("map") && !store.HasMission("OLD"));
    CHECK(IsOfficialMissionName("TheWarBegins") && IsOfficialMissionName("tutorial1") && IsOfficialMissionName("KeepIsland3") && !IsOfficialMissionName("MAP") && !IsOfficialMissionName("tell"));
}
// 화면은 여섯 언어에서 40행 안에 들고, 만든 승리 메시지와 번역이 저장된 파일에 남는다.
TEST_CASE(EditorScenarioScreen_EditsMessagesAndTranslations) {
    Scene scene;auto& store=*scene.store;store.Open("MAP");scene.Write("MAP.fort",Fort(1));store.FinishOpening();EditorScenarioContext context;context.knownTechnology=[](auto name) { return name=="Priest"; };
    for (const auto language:kNsmapLanguages) { // 언어마다 모든 페이지를 만들어 본다.
        EditorScenarioController screen(store,context,std::string(language));for (const auto page:{0U,1U,2U,4U,10U,12U,0x1000000U,0x2000000U,0x3000000U,0x3000001U,0x4000000U,0x4000002U,0x5000000U}) { const auto rows=screen.Page(page);CHECK(!rows.empty() && rows.size()<=40);for (const auto& row:rows) CHECK(!row.label.empty() && !netstorm::o::EncodeDisplayText(row.label).empty()); } // 게임 글꼴로 나타낼 수 있는 글자만 써야 한다.
    }
    EditorScenarioController screen(store,context,"korean");const auto find=[&](std::uint32_t page,std::string_view label) { for (const auto& row:screen.Page(page)) if (row.label.starts_with(label)) return row;throw std::runtime_error("행을 찾지 못함: "+std::string(label)); }; // 화면에 보이는 글자로 행을 고른다.
    CHECK(screen.Apply(4,"9000")==EditorScenarioController::kStay);CHECK(screen.Apply(0,"첫 섬")==EditorScenarioController::kStay);CHECK(Refusal([&] { screen.Apply(5,"Nothing"); })=="other");CHECK(screen.Dirty());
    const auto message=screen.Act(find(0x4000000U,"승리").parameter);CHECK(message==(0x2000000U|1U<<8));CHECK(!find(0x4000000U,"승리").enabled);const auto item=find(message,"본문").parameter;screen.Apply(find(item,"문구 편집").parameter,"<h2>이겼습니다</h2>");
    static_cast<void>(screen.Act(find(4,"편집: English").parameter));CHECK(screen.Language()=="english");screen.Apply(find(item,"문구 편집").parameter,"<h2>You win</h2>");const auto button=find(message,"버튼").parameter;CHECK(Refusal([&] { screen.Apply(find(button,"문구 편집").parameter,"a,b"); })=="other");
    CHECK(screen.Act(find(0x5000001U,"지식 보기").parameter)==message);screen.Save();CHECK(!screen.Dirty());const auto saved=scene.Saved("MAP.nsmap");const auto korean=ExpandNsmap(saved,"korean"),english=ExpandNsmap(saved,"english");
    CHECK(korean.find("[Succeeded][BadTeamDead]\n<h2>이겼습니다</h2>\n$Button=미션 나가기,MissionAbort,1\n$Button=Review Knowledge,ShowTechnology,55\n")!=std::string::npos);CHECK(english.find("<h2>You win</h2>")!=std::string::npos && english.find("title=\"MAP\"")!=std::string::npos && korean.find("title=\"첫 섬\"")!=std::string::npos && korean.find("myStartMoney=\"9000\"")!=std::string::npos);
    const auto reason=[&](const auto& action) { try { action(); }catch (const std::exception& error) { return std::string(error.what()); }return std::string{}; }; // 거부 이유는 화면 언어로 나온다.
    CHECK(reason([&] { screen.Apply(5,"Nothing"); })==ScenarioPhrase(ScenarioText::Invalid,"korean"));CHECK(reason([&] { screen.Apply(64,std::string(40,'x')); })==ScenarioPhrase(ScenarioText::TooLong,"korean"));CHECK(reason([&] { screen.Apply(find(button,"문구 편집").parameter,"a,b"); })==ScenarioPhrase(ScenarioText::Rejected,"korean"));
    const auto timed=screen.Apply(find(0x4000000U,"시작하고 몇 초 뒤").parameter,"90");CHECK((timed&0xff000000U)==0x2000000U && screen.Page(timed).front().label.find("90")!=std::string::npos); // 만든 메시지의 화면으로 이어진다.
    CHECK((screen.Act(find(message,"모든 언어에서 삭제").parameter)&0xff000000U)==0x1000000U);screen.Save();CHECK(ExpandNsmap(scene.Saved("MAP.nsmap"),"korean").find("Succeeded")==std::string::npos);
}
