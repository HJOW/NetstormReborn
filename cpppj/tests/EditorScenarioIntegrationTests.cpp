// 창/게임/통신 없이 실제 보존형 문서/모델/파일 정책/패널 동작을 대조한다.
#include "TestSupport.h"
#include "client/EditorScenarioController.h"
#include "client/EditorScenarioFiles.h"
#include "client/DisplayTextInput.h"
#include "client/RawGameMenus.h" // 원문 기본 메뉴와 명시 Scenario 확장 유무를 확인한다.
#include <map>
#include <memory>
#include <set>
#include <stdexcept>

using namespace netstorm::client;
namespace { // 디스크 대신 명시 입력/실제 저장 바이트를 소유한다.
// 새 UI가 실제 기술 표에 이름을 물어보는 경계를 제공한다.
EditorScenarioContext Context() { EditorScenarioContext context;context.knownTechnology=[](auto name) { return name=="Priest" || name=="Temple"; };return context; }
}

// 실제 Config 사본은 편집 중인 값을 해석하면서 현재 Registry/언어를 바꾸지 않는다.
TEST_CASE(EditorScenarioIntegration_ActualConfigSnapshotAndStagedValues) {
    netstorm::o::ConfigInterface config(netstorm::o::ConfigInterface::FileReader{});config.Configuration().Assign("DataDir=D\ncurrentLanguage=korean\nwhere={DataDir}/{local.1}.{currentLanguage}\nmissionSpec={where}\nbase=42\n");const auto text=config.Configuration().Text();const auto count=config.Registry().Objects().size();
    auto document=ScenarioDocument::FromUtf8("[Header]\nmyStartMoney={base}\n");CHECK(ResolveEditorScenarioField(config,document,"myStartMoney")=="42");document.SetLiteral("myStartMoney","500");CHECK(ResolveEditorScenarioField(config,document,"myStartMoney")=="500");CHECK(config.Configuration().Text()==text && config.Registry().Objects().size()==count);
}

// 새 AI 이름은 한글4BYTE/29BYTE 상한이며 실제 기존 settings 소비자의 실효값을 읽는다.
TEST_CASE(EditorScenarioIntegration_KoreanAiNameAndActualSettings) {
    EditorScenarioModel model(CreateDefaultEditorScenario("MAP"),Context());model.Set("ai2Name","가나다라마바사");model.Set("ai2StartMoney","6500");model.Set("ai2Tech","Priest;Temple");model.Set("ai2AllyList","1;3");model.Set("ai2Off","0");const auto ai=model.Ai(2);
    CHECK(ai.fields.at("Name").effective=="가나다라마바사");CHECK(ai.fields.at("StartMoney").effective=="6500");CHECK(ai.fields.at("Tech").effective=="Priest;Temple");CHECK(ai.allyMask==10);
    bool rejected{};try { model.Set("ai2Name","가나다라마바사아"); }catch (const std::length_error&) { rejected=true; }CHECK(rejected);CHECK(model.Ai(2).fields.at("Name").effective=="가나다라마바사");
}

// 브리핑 편집은 다른 섹션/미지 대본을 보존하고 섹션 삽입·길이 초과는 거부한다.
TEST_CASE(EditorScenarioIntegration_BriefingPreservesUnselectedScript) {
    auto document=ScenarioDocument::FromUtf8("[Header]\nunknown={script}\n[A.]\nold\n[Won.]\nDoNotChange\n[END]\n");document.SetSection("A.","새 안내\n$Button=Go!,DoNothing,0\n");CHECK(document.Text().find("[Won.]\nDoNotChange\n[END]")!=std::string::npos);CHECK(document.Raw("unknown")=="{script}");
    const auto saved=document.Serialize();bool rejected{};try { document.SetSection("A.","[Won.]\nnew"); }catch (const std::invalid_argument&) { rejected=true; }CHECK(rejected && document.Serialize()==saved);
    auto missing=ScenarioDocument::FromUtf8("[Header]\nunknown=keep\n[END]\n");missing.SetSection("A.","brief\n");CHECK(missing.Section("A.")=="brief\n");CHECK(missing.Text().ends_with("[END]\n"));
}

// 기본 훅은 원문 Edit행 그대로이고 실제 클론에서만 Scenario 일반 명령이 추가된다.
// 메뉴 명령 관문이 허용하는 Scenario 확장 명령 범위가 정확한지 검사한다. 원문 명령(0x0300e0ff, 0x0300e107)은 거부하고 일곱 명령은 모두 허용해야 한다. S1 실제 확인에서 Scenario 행 클릭이 미연결 명령으로 거부되던 결함의 회귀 검사다.
TEST_CASE(EditorScenarioIntegration_CommandGateAcceptsOnlyExtensionRange) {
    CHECK(!IsEditorScenarioCommand(0x0300e0ffU));
    for (auto code=kEditorScenarioOpen;code<=kEditorScenarioAction;++code) CHECK(IsEditorScenarioCommand(code)); // 열기부터 상속까지 연속 일곱 명령이다.
    CHECK(!IsEditorScenarioCommand(0x0300e107U));
}
// 시나리오 편집 명령을 지정했을 때만 Edit 메뉴에 확장 항목이 추가되는지 검사한다.
TEST_CASE(EditorScenarioIntegration_EditMenuExtensionIsExplicit) {
    GameMenusHooks hooks;std::vector<std::pair<std::string,std::uint32_t>> rows;std::uint32_t next{};
    hooks.vertical=[] {};hooks.global=[](auto address) { return address; };hooks.translate=[](auto value) { return std::string(value); };hooks.take=[&] { return ++next; };hooks.submenu=[](auto,auto,auto,auto) {};
    hooks.item=[&](auto label,auto command,const auto&,auto,auto) { rows.emplace_back(label,command); };
    RawGameMenus(hooks).Edit();CHECK(rows.size()==5);CHECK(rows[0].first=="Save as...");rows.clear();hooks.scenarioCommand=kEditorScenarioOpen;RawGameMenus(hooks).Edit();CHECK(rows.size()==6 && rows[2].first=="Scenario..." && rows[2].second==kEditorScenarioOpen);
}
