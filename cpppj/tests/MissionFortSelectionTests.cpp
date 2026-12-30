// 미션 파일 선택이 I/O 없이 이름을 고정하고 같은 source의 지연 읽기를 보유하는지 검사한다.
#include "TestSupport.h"
#include "client/Mission.h"
#include "o/OriginalText.h"
#include <memory>
#include <stdexcept>

using namespace netstorm::client;
using namespace netstorm::o;
namespace { // 실제 Config 치환을 사용하고 파일 장치는 명시 메모리 입력으로 제한한다.
template<class Function> std::string SelectionFailure(Function function) { // 지연 파일 부재와 reader 예외가 선택 시점의 성공과 구별되는지 진단 문자열로 확인한다.
    try { function(); }catch (const std::exception& error) { return error.what(); }return {};
}

TEST_CASE(PriestTrainingProgress_SuccessRecordsCanonicalMenuKeysWithoutChangingOtherSections) { // 성공 사건만 공식 목록 키를 기록하며 구판 이름·대소문자와 언어 변경에도 같은 계약을 적용한다.
    // 첫 단계의 여섯 포획 분기와 둘째 단계의 성공 별칭을 각각 검사한다.
    for (const auto name: {"bc1menu76","BC1Menu","bc2bridging76","BC2Bridging"}) {
        ConfigInterface config(ConfigInterface::FileReader{});config.Configuration().Assign("missionSpec=\"d/{local.1}.english\"\n[END]\n");
        const bool menu=AsciiLower(name).find("bc1menu")==0; // 공식 파일명과 구판 별칭을 독립 기대값의 두 그룹으로 나눈다.
        const std::string key=menu ? "Donebc1menu76" : "Donebc2bridging76"; // 공식 캠페인 목록이 조회하는 완료 키다.
        const std::string source="[Header]\nmissionType=tutorial\n[A.]\nBriefing\n[@120]\nToo slow\n[DemoAI2PriestCaptured]\nDemo\n[Succeeded]\nSuccess\n[AI2PriestCaptured]\nNext\n[AI3PriestCaptured]\nNext\n[AI4PriestCaptured]\nNext\n[AI5PriestCaptured]\nNext\n[AI6PriestCaptured]\nNext\n[AI7PriestCaptured]\nNext\n[END]\n"; // 원본과 같은 사건 이름을 가진 독립 본문이다.
        MissionScript mission(config,name,{},[&](auto)->std::optional<std::vector<std::uint8_t>> { return std::vector<std::uint8_t>(source.begin(),source.end()); });
        CHECK(mission.Section("AI2PriestCaptured")=="<$Config,"+key+"=1>Next\n");
        if (menu) { // 첫 단계는 어느 기술의 사제를 포획해도 통과한다.
            // AI3~AI7 사제 포획 구역도 모두 같은 통과 본문을 갖는지 확인한다.
            for (const auto section: {"ai3priestcaptured","AI4PriestCaptured","AI5PriestCaptured","AI6PriestCaptured","AI7PriestCaptured"}) CHECK(mission.Section(section)=="<$Config,"+key+"=1>Next\n");
        } else CHECK(mission.Section("Succeeded")=="<$Config,"+key+"=1>Success\n");
        CHECK(mission.Section("A.")=="Briefing\n" && mission.Section("@120")=="Too slow\n" && mission.Section("DemoAI2PriestCaptured")=="Demo\n" && !mission.Section("Missing"));
        CHECK(config.GetInt(key)==0); // 본문을 조회한 것만으로 저장 상태를 바꾸면 안 된다.
    }
}

TEST_CASE(PriestTrainingProgress_LocalizedBodyAndUnrelatedMissionStaySeparate) { // 표시 언어가 바뀌어도 완료 명령을 유지하고 사용자 미션의 동명 사건에는 삽입하지 않는다.
    ConfigInterface config(ConfigInterface::FileReader{});config.Configuration().Assign("missionSpec=\"d/{local.1}.english\"\n[END]\n");
    MissionScript mission(config,"bc1menu76",{},[](std::string_view path)->std::optional<std::vector<std::uint8_t>> {
        const std::string source="[Header]\nmissionType=tutorial\n[AI3PriestCaptured]\n"+std::string(path.ends_with(".korean") ? "Korean" : "English")+"\n[END]\n"; // 언어별 다른 본문을 같은 명시 reader에서 반환한다.
        return std::vector<std::uint8_t>(source.begin(),source.end());
    });
    config.Configuration().Set("missionSpec","d/{local.1}.korean");CHECK(mission.Section("AI3PriestCaptured")=="<$Config,Donebc1menu76=1>Korean\n");
    MissionScript other(config,"CustomTraining",{},[](auto)->std::optional<std::vector<std::uint8_t>> { const std::string source="[Header]\nmissionType=tutorial\n[AI3PriestCaptured]\nUnchanged\n[END]\n";return std::vector<std::uint8_t>(source.begin(),source.end()); }); // 같은 사건 이름을 가진 다른 미션이다.
    CHECK(other.Section("AI3PriestCaptured")=="Unchanged\n");
}
}

TEST_CASE(MissionFortSelection_SeparatesChoiceFromReadAndFreezesSelectedPath) { // 선택 뒤 Config가 바뀌어도 보관한 read는 앞선 경로를 읽으며 새 선택만 현재 경로를 쓴다.
    std::vector<std::string> reads,mapped;ConfigInterface config([](auto)->std::optional<std::vector<std::uint8_t>> { throw std::logic_error("전역 reader 우회 호출"); });
    config.Configuration().Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"first/{local.1}.fort\"\n[END]\n");
    MissionScript mission(config,"Choice",{},[&](std::string_view path)->std::optional<std::vector<std::uint8_t>> {
        reads.emplace_back(path);return std::vector<std::uint8_t>(path.begin(),path.end());
    }); // 생성자의 script 읽기는 선택기 검사 시작 전에 분리한다.
    reads.clear();auto select=mission.FortFileSelector([&](std::string_view path) { mapped.emplace_back(path);return "physical/"+std::string(path); });
    auto first=select("Picked");CHECK(reads.empty() && mapped==std::vector<std::string>{"first/Picked.fort"} && first.fileName=="physical/first/Picked.fort");
    config.Set("fortSpec","second/{local.1}.fort");const auto bytes=first.read();CHECK(reads==std::vector<std::string>{"first/Picked.fort"} && std::string(bytes.begin(),bytes.end())=="first/Picked.fort");
    const auto second=select("Picked");CHECK(reads.size()==1 && mapped.back()=="second/Picked.fort" && second.fileName=="physical/second/Picked.fort");
    const auto next=second.read();CHECK(reads.size()==2 && reads.back()=="second/Picked.fort" && std::string(next.begin(),next.end())=="second/Picked.fort");
}

TEST_CASE(MissionFortSelection_ReadOwnsSourceAfterScriptAndConfigRetirement) { // 이미 선택한 지연 읽기는 Script와 Config를 빌리지 않고 source의 소유 수명만 유지한다.
    MissionFortFileSelection selected;std::weak_ptr<std::vector<std::string>> weak;
    {
        auto owner=std::make_shared<std::vector<std::string>>();weak=owner;ConfigInterface config({});
        config.Configuration().Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"chosen/{local.1}.fort\"\n[END]\n");
        MissionScript mission(config,"Choice",{},[owner](std::string_view path)->std::optional<std::vector<std::uint8_t>> { owner->emplace_back(path);return std::vector<std::uint8_t>{7,8,9}; });
        selected=mission.FortFileSelector()("Held");CHECK(selected.fileName=="chosen/Held.fort");
    }
    CHECK(!weak.expired() && selected.read()==std::vector<std::uint8_t>({7,8,9}) && weak.lock()->back()=="chosen/Held.fort");selected={};CHECK(weak.expired());
}

TEST_CASE(MissionFortSelection_DefersMissingEmptyAndThrowWithoutFallback) { // 파일 부재·빈 파일·reader 예외는 실제 read를 호출한 순간에 기존 계약대로 구별된다.
    std::size_t reads{};ConfigInterface config([](auto)->std::optional<std::vector<std::uint8_t>> { throw std::logic_error("선택 source의 전역 fallback"); });
    config.Configuration().Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"d/{local.1}.fort\"\n[END]\n");
    MissionScript mission(config,"Choice",{},[&](std::string_view path)->std::optional<std::vector<std::uint8_t>> {
        ++reads;if (path=="d/empty.fort") return std::vector<std::uint8_t>{};if (path=="d/throw.fort") throw std::runtime_error("selected reader failure");return std::nullopt;
    });
    reads=0;const auto select=mission.FortFileSelector();const auto missing=select("missing"),empty=select("empty"),failure=select("throw");CHECK(!reads);
    CHECK(SelectionFailure([&] { static_cast<void>(missing.read()); })=="Game file not found: d/missing.fort" && reads==1);
    CHECK(empty.read().empty() && reads==2);CHECK(SelectionFailure([&] { static_cast<void>(failure.read()); })=="selected reader failure" && reads==3);
}
