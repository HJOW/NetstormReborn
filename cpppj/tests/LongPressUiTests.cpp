// 실제 Gump 저장소/도움말을 조회하되 입력 부작용을 실행하지 않는지 검사한다.
#include "TestSupport.h"
#include "DudeSpawnSupport.h"
#include "client/RawButtonControls.h"
#include "client/RawMenuControls.h"
#include "client/BitmapFont.h"

using namespace netstorm::client;

// 실제 메뉴 도움말과 비활성 버튼·배경 자식·누름 캡처는 조회만으로 바뀌지 않는다.
TEST_CASE(LongPress_UiActualHelpAndDisabledButton) {
    const auto& assets=netstorm::test::dudespawn::Assets(netstorm::o::OriginalEdition::Patch1078);
    FontStore fonts(assets.files,"Arial");
    RawButtonControls controls(netstorm::o::OriginalEdition::Patch1078);
    const std::array<GumpControl,2> buttons{{{0,{10,20,100,45},false,true,false},{1,{110,20,200,45},false,false,false}}}; // 활성·비활성 도움말 버튼이다.
    const std::array<std::string,2> labels{{"Help","Disabled"}}; // 원본 바이트 라벨이다.
    controls.SetControls(buttons,labels,640,480,{90,0,20,16,{7,255,13}});
    std::size_t commands{},sounds{};RawMenuHooks hooks; // 입력 조회가 통지/음향을 만들지 않는지 관측한다.
    hooks.command=[&](auto,auto,auto) { ++commands; };hooks.readInt=[](auto,std::int32_t&) {};hooks.sound=[&](auto) { ++sounds; };
    hooks.poll=[](auto code) { return InputEvent{code|InputCode::kRelease,0,0}; };hooks.cursor=[](auto) {};
    auto& menus=controls.EnableMenus(assets.game,fonts,std::move(hooks));
    menus.SetHelpWord(controls.ControlGump(0),"moneyGump");menus.SetHelpWord(controls.ControlGump(1),"moneyGump");
    const auto before=controls.Report(); // 조회 전의 실제 등록/캡처 상태다.
    const auto target=controls.LongPressAt({30,30});
    CHECK(target.present && target.rightEffect && !target.excluded && target.token==controls.ControlGump(0));
    CHECK(!controls.LongPressAt({130,30}).rightEffect && !controls.LongPressAt({300,300}).present);
    CHECK(before==controls.Report() && !controls.HasCapture() && !menus.HelpOpen() && commands==0 && sounds==0);
    controls.Event({InputCode::kLeftButton,30,30});const auto captured=controls.Report();
    CHECK(controls.HasCapture());static_cast<void>(controls.LongPressAt({30,30}));CHECK(captured==controls.Report() && controls.HasCapture());
    controls.Cancel();
    LongPressTracker tracker; // 짧은 클릭과 길게 누르기의 사건을 실제 Gump에 전달한다.
    CHECK(tracker.LeftDown(30,30,0,0,{true,LongPressReason::UiTarget},1.5).empty() && !controls.HasCapture());
    std::optional<int> activated; // 짧은 클릭에서 원래 버튼 명령이 확정되는지 확인한다.
    for (const auto& event:tracker.LeftUp(30,30,0)) { const auto action=controls.Event({event.code,event.x,event.y});if (action) activated=action; } // 누름과 뗌은 실제 원본 처리기가 소비한다.
    CHECK(activated==0 && !controls.HasCapture());
}
