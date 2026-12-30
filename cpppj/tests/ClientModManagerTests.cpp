// 실제 Store와 VM을 통해 관리 취소/다음 미션/오류 수명/원문 표시 경계를 검사한다.
#include "TestSupport.h"
#include "client/ClientModManager.h"
#include "client/ResetAllSettings.h"
#include "client/HtmlTextParser.h"
#include "client/ClientMain.h"
#include "client/ClientTimeSource.h"
#include "client/RawGameMenus.h"
#include "client/LanRecoveryCapsule.h" // 현재 설치와 독립적인 실제 고정 원문 직렬화 경계다.
#include "client/ModLanBattle.h" // 최초 선언과 로컬 오류 중지의 분리 계약을 사용한다.
#include "o/OriginalText.h"
#include <array>
#include <chrono>
#include <fstream>
#include <iterator>

namespace { // 새 검사 사용자 폴더만 쓰고 기존 게임 자료는 읽지 않는다.
using namespace netstorm; // 제품 JSON/Client 모듈 이름의 공통 접두어다.
using namespace platform::modding; // 실제 패키지/저장/실행 장치를 사용한다.
using namespace client::modding; // 검사 대상 관리 화면이다.
// 고정 신뢰 자산과 새 검사 파일의 바이트를 읽는다.
std::string Read(const std::filesystem::path& path) { std::ifstream file(path,std::ios::binary); CHECK(file.good());return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()}; }
// 검사에서 만든 경로에만 원문을 쓴다.
void Write(const std::filesystem::path& path,std::string_view text) { std::filesystem::create_directories(path.parent_path());std::ofstream file(path,std::ios::binary);file<<text;CHECK(file.good()); }
// 매 실행 독립적인 한글 사용자 루트다.
platform::UserDataRoot Scratch(std::string_view label) { return platform::UserDataRoot(std::filesystem::path(NETSTORM_MOD_MANAGER_ROOT)/"cpppj/build/test-data"/("mod-manager-"+std::string(label)+'-'+std::to_string(std::chrono::steady_clock::now().time_since_epoch().count()))/L"한글 사용자"); }
// 제품과 같은 실제 API/Acorn/수학을 공급한다.
ClientModSources Sources() { const auto root=std::filesystem::path(NETSTORM_MOD_MANAGER_ROOT);ClientModSources sources;sources.validation={Read(root/"cpppj/assets/modding/v0/mod-api.js"),Read(root/"cpppj/assets/modding/v0/mod-package.js"),Read(root/"cpppj/third_party/acorn/acorn.mjs")};sources.runtime={sources.validation.api,Read(root/"cpppj/assets/modding/v0/mod-math.js")};return sources; }
// 실행 결과를 구분할 수 있는 정상 패키지다.
std::string Package(std::string version="1.0.0",std::string name="관리 검사") { return platform::Json::MakeObject().Set("format","netstorm-mod-package").Set("formatVersion",1).Set("manifest",platform::Json::MakeObject().Set("id","test.mod").Set("name",std::move(name)).Set("version",version).Set("apiVersion","0.1.0").Set("entry","main.js")).Set("modules",platform::Json::MakeObject().Set("main.js","export default ns => ns.log('info','"+version+"');")).Dump(); }
} // namespace

// 모드 가져오기는 꺼진 상태로 두고 켠 뒤에만 다음 미션용 목록에 담기는지 검사한다.
TEST_CASE(ClientModManager_ImportOffEnableAndNextMissionCopy) {
    const auto user=Scratch("next");const auto sources=Sources();const auto file=user.Root()/L"선택.nsmod.json";Write(file,Package());std::vector<ModPackageResult> next;
    ClientModManager manager(user,sources,[&](auto packages,auto){next=std::move(packages);},[&]{return std::optional(file);});
    const auto detail=manager.Handle("Patch1101.Mods(import)",7);CHECK(detail.find("켜기")!=detail.npos);CHECK(next.empty());
    static_cast<void>(manager.Handle("Patch1101.Mods(enable,test.mod)",7));CHECK(next.size()==1);const auto active=next;
    static_cast<void>(manager.Handle("Patch1101.Mods(disable,test.mod)",7));CHECK(next.empty());CHECK(active.size()==1);
    auto runtime=CreateValidatedModRuntime(active.front(),17,sources.runtime);CHECK(runtime->Register().succeeded);CHECK(!runtime->Disabled()); // 복사해 넘긴 옛 미션은 다음 설정 변경으로 반납되지 않는다.
    ClientModManager restart(user,sources,[&](auto packages,auto){next=std::move(packages);},{});restart.Initialize();CHECK(next.empty());
}
// 같은 모드 교체는 확인을 거쳐야 하고 취소하거나 기존 원본이 바뀌면 반영되지 않는지 검사한다.
TEST_CASE(ClientModManager_ReplaceConfirmCancelAndChangedOldSource) {
    const auto user=Scratch("replace");const auto sources=Sources();const auto file=user.Root()/"choice.nsmod.json";Write(file,Package());ClientModManager manager(user,sources,{},[&]{return std::optional(file);});
    static_cast<void>(manager.Handle("Patch1101.Mods(import)",0));Write(file,Package("2.0.0"));const auto confirm=manager.Handle("Patch1101.Mods(import)",0);CHECK(confirm.find("replaceConfirm,test.mod")!=confirm.npos);
    manager.CancelPending();static_cast<void>(manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)",0));ModStore view(user,sources.validation);view.Load();CHECK(view.List().front().package.package["manifest"]["version"].AsString()=="1.0.0");
    static_cast<void>(manager.Handle("Patch1101.Mods(import)",0));view.SetEnabled("test.mod",true);const auto stale=manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)",0);CHECK(stale.find("Error")!=stale.npos);view.Load();CHECK(view.List().front().enabled);
    static_cast<void>(manager.Handle("Patch1101.Mods(refresh)",0));static_cast<void>(manager.Handle("Patch1101.Mods(import)",0));static_cast<void>(manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)",0));view.Load();CHECK(!view.List().front().enabled);CHECK(view.List().front().package.package["manifest"]["version"].AsString()=="2.0.0");
}
// 모드 오류 기록은 유지되고 이전 판본이나 정리 뒤의 오류는 반영되지 않는지 검사한다.
TEST_CASE(ClientModManager_FaultPersistsAndOldOrDisposedFaultDoesNotReturn) {
    const auto user=Scratch("fault");const auto sources=Sources();ModStore initial(user,sources.validation);initial.Load();initial.Install(Package());initial.SetEnabled("test.mod",true);std::vector<ModPackageResult> next;
    ClientModManager manager(user,sources,[&](auto packages,auto){next=std::move(packages);},{});manager.Initialize();CHECK(next.size()==1);const auto old=next.front().normalized;manager.Fault("test.mod",old,"tick failed");CHECK(next.empty());
    const auto detail=manager.Handle("Patch1101.Mods(detail,test.mod)",0);CHECK(detail.find("tick failed")!=detail.npos);
    static_cast<void>(manager.Handle("Patch1101.Mods(removeConfirm,test.mod)",0));manager.Fault("test.mod",old,"late");initial.Load();CHECK(initial.List().empty());
    manager.Dispose();manager.Fault("test.mod",old,"disposed");CHECK(manager.Handle("Patch1101.Mods",0).empty());initial.Load();CHECK(initial.List().empty());
}
// 파일 선택 취소나 선택 중 닫힘에서는 모드가 설치되지 않는지 검사한다.
TEST_CASE(ClientModManager_CancelAndReentrantCloseNeverInstall) {
    const auto user=Scratch("picker");const auto sources=Sources();const auto file=user.Root()/"choice.nsmod.json";Write(file,Package());int picks=0;ClientModManager* current=nullptr;
    ClientModManager manager(user,sources,{},[&]()->std::optional<std::filesystem::path>{++picks;if(picks==1)return {};current->Dispose();return file;});current=&manager;
    CHECK(!manager.Handle("Patch1101.Mods(import)",0).empty());CHECK(!std::filesystem::exists(ModStatePath(user)));CHECK(manager.Handle("Patch1101.Mods(import)",0).empty());CHECK(!std::filesystem::exists(ModStatePath(user)));
}
// 손상된 모드 상태 파일의 오류 표시와 Reset All 뒤의 복구, 커스텀 맵 보존을 검사한다.
TEST_CASE(ClientModManager_CorruptLoadRefreshAndActualResetAll) {
    const auto user=Scratch("reset");const auto sources=Sources();Write(ModStatePath(user),"broken");std::size_t count=99;ClientModManager manager(user,sources,[&](auto packages,auto){count=packages.size();},{});
    const auto failed=manager.Handle("Patch1101.Mods",7);CHECK(count==0);CHECK(failed.find("오류")!=failed.npos);ResetAllModData(user);const auto good=manager.Handle("Patch1101.Mods(refresh)",7);CHECK(good.find("오류:")==good.npos);
    ModStore view(user,sources.validation);view.Load();view.Install(Package());Write(user.OptionsFile(),"options");Write(user.SavedStateFile(),"progress");Write(user.CustomMaps()/"keep.fort","map");manager.Dispose();client::ResetAllUserSettings(user);
    view.Load();CHECK(view.List().empty());CHECK(!std::filesystem::exists(user.SavedStateFile()));CHECK(Read(user.CustomMaps()/"keep.fort")=="map");CHECK(std::filesystem::is_empty(ModRootPath(user)));
}
// 여섯 언어에서 같은 고정 버튼만 생기고 모드 메타데이터가 명령으로 해석되지 않는지 검사한다.
TEST_CASE(ClientModManager_SixLanguagesAndMetadataCannotCreateCommands) {
    const auto user=Scratch("literal");const auto sources=Sources();auto package=*platform::Json::Parse(Package("1.0.0","<h2>bad</h2>\n$Button=HACK,Tell,Quit~X{param.1}"));auto manifest=package["manifest"];manifest.Set("description","<$Quit,1>\n$Menu=Injected,Tell,Quit\n{global.money}~[B]");package.Set("manifest",manifest);ModStore store(user,sources.validation);store.Load();store.Install(package.Dump());ClientModManager manager(user,sources,{},{});
    // 여섯 언어 모두 같은 안전한 고정 버튼을 만들며 메타데이터는 명령이 되지 않는다.
    for (const auto language:{0U,7U,5U,3U,2U,4U}) {
        const auto body=manager.Handle("Patch1101.Mods(detail,test.mod)",language);CHECK(body.find("$Button=HACK")==body.npos);CHECK(body.find("<$Quit")==body.npos);CHECK(body.find("{global.money}")==body.npos);CHECK(body.find("~[B]")==body.npos);CHECK(body.find("[U+0024]")!=body.npos);CHECK(body.find(ModManagementLabel(language))!=body.npos);CHECK(!ModResetNotice(language).empty());
        client::HtmlTextParserState state;state.shown=1;client::HtmlTextParserGlobals globals;client::HtmlTextParserHooks hooks;int commands=0;hooks.command=[&](auto&,auto){++commands;};const auto parsed=client::HtmlTextParser(state,globals,hooks).Parse(body);CHECK(commands==0);CHECK(!parsed.empty());
    }
}
// 가져오기 때 모듈 최상위 코드를 실행하지 않고 제거 확인을 취소할 수 있는지 검사한다.
TEST_CASE(ClientModManager_ImportDoesNotEvaluateTopLevelAndRemoveCanCancel) {
    const auto user=Scratch("no-eval");const auto sources=Sources();const auto file=user.Root()/"choice.nsmod.json";auto package=*platform::Json::Parse(Package());package.Set("modules",platform::Json::MakeObject().Set("main.js","throw new Error('must not run at import');export default ns => {};"));Write(file,package.Dump());ClientModManager manager(user,sources,{},[&]{return std::optional(file);});
    const auto detail=manager.Handle("Patch1101.Mods(import)",0);CHECK(detail.find("enable,test.mod")!=detail.npos);CHECK(detail.find("must not run at import")==detail.npos);static_cast<void>(manager.Handle("Patch1101.Mods(remove,test.mod)",0));static_cast<void>(manager.Handle("Patch1101.Mods(detail,test.mod)",0));ModStore view(user,sources.validation);view.Load();CHECK(view.List().size()==1);CHECK(!view.List().front().enabled);
}
// 옵션 메뉴의 모드 관리 항목이 여섯 언어로 보이고 강제 꺼짐에서 막히는지 검사한다.
TEST_CASE(ClientModManager_NativeOptionsLabelsAndForcedOffGate) {
    // 실제 원문 번역 훅의 바이트 변환을 거쳐도 모드 이름이 여섯 언어로 보이고 Reset All은 마지막이다.
    for (const auto language:{0U,7U,5U,3U,2U,4U}) {
        client::GameMenusHooks hooks;std::vector<std::pair<std::string,std::string>> rows;const auto label=ModManagementLabel(language);const auto bytes=o::EncodeDisplayText(label);hooks.modsOptionLabel={bytes.begin(),bytes.end()};hooks.resetAllOption=true;
        hooks.global=[](auto address){return address==0x542948 ? 0x02000095U:0U;};hooks.config=[](auto){return 0;};hooks.readInt=[](auto,std::int32_t&){};
        hooks.translate=[](auto text){return o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()});};hooks.vertical=[]{};hooks.separator=[]{};hooks.take=[]{return 1U;};hooks.submenu=[](auto,auto,auto,auto){};hooks.checked=[](auto,auto,auto,const auto&,auto){};
        hooks.item=[&](auto text,auto,const client::GameMenuParameter& parameter,auto,auto){rows.emplace_back(text,std::holds_alternative<std::string>(parameter)?std::get<std::string>(parameter):"");};static_cast<void>(client::RawGameMenus(std::move(hooks)).Options());CHECK(rows.back().second=="Patch1101.ResetAll");CHECK(rows[rows.size()-2]==std::make_pair(label,std::string("Patch1101.Mods")));
    }
    const auto user=Scratch("gate");client::ClientOptions options;options.userData=user;options.noAudio=true;{client::Client normal(options);CHECK(ModManagementAllowed(normal));}options.forceModsOff=true;{client::Client oracle(options);CHECK(!ModManagementAllowed(oracle));}options.forceModsOff=false;options.edition=o::OriginalEdition::Cd1072;{client::Client cd(options);CHECK(!ModManagementAllowed(cd));}options.edition=o::OriginalEdition::Patch1078;
    client::EnableFixedClientTime({16});{client::Client fixed(options);CHECK(!ModManagementAllowed(fixed));}client::DisableFixedClientTimeForTests();CHECK(!std::filesystem::exists(ModStatePath(user)));
}
// 라틴 문자 안내문의 줄 바꿈이 단어 경계에서 일어나는지 검사한다.
TEST_CASE(ClientModManager_LatinNoticeWrapsAtWordBoundary) {
    const auto user=Scratch("word-wrap");ClientModManager manager(user,Sources(),{},{});
    const auto german=manager.Handle("Patch1101.Mods",3);CHECK(german.find("nächsten<br>Mission.")!=german.npos);CHECK(german.find("Mi<br>ssion")==german.npos);
    const auto spanish=manager.Handle("Patch1101.Mods",4);CHECK(spanish.find("la<br>siguiente misión.")!=spanish.npos);CHECK(spanish.find("siguen<br>te")==spanish.npos);
}

// 전투 원문/신뢰 자료는 다음 설정의 비활성화/삭제 뒤에도 유지된다.
TEST_CASE(ClientModManager_LanFreezeKeepsValidatedSourcesAfterRemoval) {
    const auto user=Scratch("lan-frozen");const auto sources=Sources();const auto file=user.Root()/"choice.nsmod.json";Write(file,Package());
    ClientModManager manager(user,sources,{},[&]{return std::optional(file);});static_cast<void>(manager.Handle("Patch1101.Mods(import)",0));static_cast<void>(manager.Handle("Patch1101.Mods(enable,test.mod)",0));
    const auto frozen=manager.FreezeForLan();CHECK(frozen->packages.size()==1&&frozen->config.packages.size()==1);CHECK(frozen->sources.api==sources.runtime.api&&frozen->sources.math==sources.runtime.math);
    static_cast<void>(manager.Handle("Patch1101.Mods(disable,test.mod)",0));static_cast<void>(manager.Handle("Patch1101.Mods(remove,test.mod)",0));static_cast<void>(manager.Handle("Patch1101.Mods(removeConfirm,test.mod)",0));
    CHECK(manager.FreezeForLan()->packages.empty());CHECK(frozen->packages.size()==1&&frozen->config.packages.front().id=="test.mod");CHECK(!frozen->sources.api.empty());
}
// 실제 교체/삭제 뒤 복구는 옛 원문/seed/오류를 유지하고 다음 실행만 새 원문을 사용한다.
TEST_CASE(ClientModManager_LanRecoverySeparatesReplacementRemovalAndLateOldFault) {
    const auto user=Scratch("lan-recovery-replace");const auto sources=Sources();const auto file=user.Root()/"choice.nsmod.json";Write(file,Package());
    std::vector<ModPackageResult> next; // 실제 관리 성공 콜백이 넘긴 다음 세션의 값 사본이다.
    ClientModManager manager(user,sources,[&](auto packages,auto){next=std::move(packages);},[&]{return std::optional(file);});
    static_cast<void>(manager.Handle("Patch1101.Mods(import)",0));static_cast<void>(manager.Handle("Patch1101.Mods(enable,test.mod)",0));
    const auto frozen=manager.FreezeForLan();CHECK(frozen->packages.size()==1&&next.size()==1);
    const std::array<std::pair<std::uint32_t,std::uint32_t>,2> routes{{{0x610001,16799},{0x610002,16801}}}; // 두 실제 ID의 광고 포트를 같은 사본으로 저장한다.
    client::LanRecoveryCapsule capsule;capsule.routes=std::make_shared<const client::LanBattleRoutes>(routes);capsule.frozen=frozen;capsule.battleId=77;capsule.seed=0;
    const auto original=client::EncodeLanRecoveryCapsule(capsule); // 유효 seed0과 최초 원문을 교체 전에 고정한다.
    Write(file,Package("2.0.0"));static_cast<void>(manager.Handle("Patch1101.Mods(import)",0));static_cast<void>(manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)",0));CHECK(next.empty());
    static_cast<void>(manager.Handle("Patch1101.Mods(enable,test.mod)",0));CHECK(next.size()==1&&next.front().package["manifest"]["version"].AsString()=="2.0.0");
    CHECK(manager.FreezeForLan()->config.sha256!=frozen->config.sha256&&client::EncodeLanRecoveryCapsule(capsule)==original);
    manager.Fault("test.mod",frozen->packages.front().normalized,"late old battle fault");CHECK(next.size()==1); // 옛 전투 오류로 새 설치를 끄지 않는다.
    auto oldRuntime=CreateValidatedModRuntime(frozen->packages.front(),capsule.seed,sources.runtime);auto nextRuntime=CreateValidatedModRuntime(next.front(),capsule.seed,sources.runtime);
    const auto oldOutput=oldRuntime->Register(),nextOutput=nextRuntime->Register();CHECK(oldOutput.succeeded&&nextOutput.succeeded);
    CHECK(oldOutput.output["logs"].Items().front()["text"].AsString()=="1.0.0"&&nextOutput.output["logs"].Items().front()["text"].AsString()=="2.0.0");
    capsule.faultedIds.insert("test.mod");const auto faulted=client::EncodeLanRecoveryCapsule(capsule); // 같은 전투의 로컬 오류는 다음 저장과 별도로 남는다.
    static_cast<void>(manager.Handle("Patch1101.Mods(remove,test.mod)",0));static_cast<void>(manager.Handle("Patch1101.Mods(removeConfirm,test.mod)",0));CHECK(next.empty()&&manager.FreezeForLan()->packages.empty());
    manager.Fault("test.mod",frozen->packages.front().normalized,"late removed fault");CHECK(next.empty()&&client::EncodeLanRecoveryCapsule(capsule)==faulted);
    const auto restored=client::DecodeLanRecoveryCapsule(faulted,sources.validation,sources.runtime);CHECK(restored.seed==0&&restored.battleId==77&&restored.frozen->config.sha256==frozen->config.sha256&&restored.faultedIds.contains("test.mod"));
    CHECK(restored.frozen->packages.front().normalized==frozen->packages.front().normalized&&restored.routes->Find(0x610002)==16801);
    auto battle=std::make_shared<ModLanBattle>(restored.frozen,restored.battleId,false,restored.seed,true);battle->MarkFault("test.mod",restored.frozen->packages.front().normalized);
    const auto policy=battle->Policy();const auto offer=policy->offer(false);CHECK(offer.has_value()&&!battle->Ready());policy->accepted(false,*offer);
    CHECK(battle->Ready()&&battle->Seed()==0U&&battle->SessionPackages().empty()&&policy->offer(false)->config.sha256==frozen->config.sha256);
    ModStore finalStore(user,sources.validation);finalStore.Load();CHECK(finalStore.List().empty()); // 제거한 설치를 복구 원문이나 늦은 오류가 되살리지 않는다.
}
// 초기 UI 로드가 실패해 빈 다음 설정을 보냈어도 LAN은 그 실패를 숨기지 않는다.
TEST_CASE(ClientModManager_LanFreezeRejectsFailedOrDisposedStore) {
    const auto user=Scratch("lan-invalid");Write(ModStatePath(user),"broken");std::size_t next=99;
    ClientModManager manager(user,Sources(),[&](auto packages,auto){next=packages.size();},{});manager.Initialize();CHECK(next==0);
    bool failed=false;try{static_cast<void>(manager.FreezeForLan());}catch(const std::exception&){failed=true;}CHECK(failed);
    manager.Dispose();failed=false;try{static_cast<void>(manager.FreezeForLan());}catch(const std::exception&){failed=true;}CHECK(failed);
}
// 이미 성공한 관리 캐시가 있어도 입장 직전의 손상된 저장을 재검증해 거부한다.
TEST_CASE(ClientModManager_LanFreezeRevalidatesDiskAndEmptySkipsRuntime) {
    const auto user=Scratch("lan-changed");ClientModManager manager(user,Sources(),{},{});const auto empty=manager.FreezeForLan();
    CHECK(empty->packages.empty()&&empty->sources.api.empty()&&empty->sources.math.empty());Write(ModStatePath(user),"broken");
    bool failed=false;try{static_cast<void>(manager.FreezeForLan());}catch(const std::exception&){failed=true;}CHECK(failed);CHECK(empty->config.packages.empty());
}
