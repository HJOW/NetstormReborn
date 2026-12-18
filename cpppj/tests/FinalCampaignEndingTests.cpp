// 승인된 11.01의 성공/입력/그림 수명을 창 없이 검사한다.
#include "TestSupport.h"
#include "client/FinalCampaignEnding.h"
#include "client/MissionGuideInput.h"
#include <stdexcept>
using namespace netstorm::client;
namespace { // 제품 동작과 독립인 작은 모서리 표식을 사용한다.
IndexedImage Picture() { IndexedImage image;image.width=2;image.height=2;image.indices={1,2,3,4};return image; } // 네 모서리 기대값이다.
void Arm(FinalCampaignEnding& ending) { ending.Arm({"FinalConfrontation",true},"BadTeamDead"); } // 실제 성공 안내 입력을 공급한다.
const InputEvent kConfirm{kMissionAbortCommand,0,1}; // 최종 성공 대본의 실제 확인 명령이다.
}
// 저장 Done 없이도 실제 안내가 필요하고 비공식/실패 경로는 허용하지 않는다.
TEST_CASE(FinalEnding_EligibilityAndFailure) {
    for (const auto c:{FinalEndingContext{"tutorial1",true},{"finalconfrontation",false},{"finalconfrontation",true,true},{"finalconfrontation",true,false,true},{"finalconfrontation",true,false,false,true},{"finalconfrontation",true,false,false,false,true}}) { FinalCampaignEnding ending;ending.Arm(c,"BadTeamDead");CHECK(!ending.Confirm(kConfirm,Picture)); } // 제외 문맥 전체다.
    FinalCampaignEnding ending;CHECK(!ending.Confirm(kConfirm,Picture));Arm(ending);ending.Arm({"finalconfrontation",true},"Failed");CHECK(!ending.Armed());
}
// 성공 메시지 확인 전 표시·잘못된 중단·중복 확인을 거부한다.
TEST_CASE(FinalEnding_ConfirmationOnceAndReset) {
    FinalCampaignEnding ending;Arm(ending);CHECK(ending.Armed() && !ending.Active());CHECK(!ending.Confirm({kMissionAbortCommand,0,0},Picture));CHECK(!ending.Confirm({kMissionAbortCommand,0,2},Picture));
    int loads{};CHECK(ending.Confirm(kConfirm,[&] { ++loads;return Picture(); }));CHECK(!ending.Confirm(kConfirm,Picture));CHECK(loads==1 && ending.Active() && ending.Shown());
    CHECK(ending.Input({27}));CHECK(!ending.Active());Arm(ending);CHECK(!ending.Armed());ending.Reset();Arm(ending);CHECK(ending.Confirm(kConfirm,Picture));
}
// 확인 때 누른 키의 반복은 뗀 뒤 새로 누르기 전까지 엔딩을 닫지 않는다.
TEST_CASE(FinalEnding_HeldInputAndExitKeys) {
    for (const auto key:{InputCode::kLeftButton,InputCode::kRightButton,27U,13U,32U}) { FinalCampaignEnding ending;ending.Input({key});Arm(ending);CHECK(ending.Confirm(kConfirm,Picture));CHECK(!ending.Input({key}));CHECK(!ending.Input({key|InputCode::kRelease}));CHECK(ending.Input({key}));CHECK(!ending.Active()); } // 모든 종료 키의 누름/뗌이다.
}
// 키보드 가상 뗌과 문자 누름을 같은 키로 보고 명령/수정 키는 종료로 보지 않는다.
TEST_CASE(FinalEnding_VirtualReleaseAndOtherCommands) {
    FinalCampaignEnding ending;ending.Input({13});Arm(ending);ending.Confirm(kConfirm,Picture);CHECK(!ending.Input({kMissionAbortCommand,0,1}));CHECK(!ending.Input({13}));CHECK(!ending.Input({(13U<<16)|InputCode::kRelease}));CHECK(ending.Input({13}));
}
// 실패한 그림 적재는 표시/한 번 잠금을 남기지 않는다.
TEST_CASE(FinalEnding_LoadFailurePreservesConfirmation) {
    FinalCampaignEnding ending;Arm(ending);try { ending.Confirm(kConfirm,[]()->IndexedImage { throw std::runtime_error("검사 파일 실패"); });CHECK(false); } catch (const std::runtime_error&) {}CHECK(ending.Armed() && !ending.Active() && !ending.Shown());CHECK(ending.Confirm(kConfirm,Picture));
}
// 비율마다 네 모서리·중앙 경계·불투명 전체 화면과 종료 뒤 반납을 검사한다.
TEST_CASE(FinalEnding_FullScreenAndImageLifetime) {
    FinalCampaignEnding ending;Arm(ending);ending.Confirm(kConfirm,Picture);
    for (const auto size:{std::array<int,2>{1024,768},{1280,720},{1280,800}}) { const auto image=ending.Fit(size[0],size[1]);CHECK(image.indices.front()==1 && image.indices[size[0]-1]==2 && image.indices[image.indices.size()-size[0]]==3 && image.indices.back()==4);CHECK(image.indices[std::size_t(size[1]/2)*size[0]+size[0]/2]==4 && image.opacity.size()==image.indices.size() && image.opacity.front()==255); } // 승인된 세 화면비다.
    ending.Reset();try { ending.Fit(1024,768);CHECK(false); } catch (const std::logic_error&) {}
}
