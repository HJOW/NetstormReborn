// 길게 눌러 오른쪽 클릭(CP-LPRC-1)의 설정 정규화와 보류 판정을 창·게임 없이 검사한다.
#include "TestSupport.h"
#include "client/LongPressRightClick.h"
#include "client/InputEvent.h" // 실제 큐/폴링과 같은 비트로 사건열을 검사한다.
#include <limits>
#include <string>

using namespace netstorm::client;

namespace { // 이 파일의 검사 도우미다.
// 월드 지도 위의 일반 물리 입력 기본 사실이다. 각 사례가 필요한 필드만 바꾼다.
LongPressFacts WorldFacts() {
    LongPressFacts facts; // 반환할 기본 사실이다.
    facts.enabled=true;facts.physical=true;facts.surface=LongPressSurface::World;return facts;
}
// UI 위의 일반 물리 입력 기본 사실이다.
LongPressFacts UiFacts() {
    LongPressFacts facts; // 반환할 기본 사실이다.
    facts.enabled=true;facts.physical=true;facts.surface=LongPressSurface::Ui;return facts;
}
}

// 켜짐 값은 0만 끄고 누락·그 밖의 값은 켠다.
TEST_CASE(LongPress_NormalizeEnabled) {
    CHECK(NormalizeLongPressEnabled(std::nullopt));
    CHECK(NormalizeLongPressEnabled(1));
    CHECK(!NormalizeLongPressEnabled(0));
    CHECK(NormalizeLongPressEnabled(2) && NormalizeLongPressEnabled(-1)); // 잘못된 값이 기능을 조용히 끄지 않는다.
}

// 기준 시간은 5개 선택지만 인정하고 나머지는 1500이다.
TEST_CASE(LongPress_NormalizeMs) {
    for (const int value:kLongPressMsChoices) CHECK(NormalizeLongPressMs(value)==value); // 선택지는 그대로 유지된다.
    CHECK(NormalizeLongPressMs(std::nullopt)==1500);
    for (const int bad:{0,500,999,1001,1250,3500,3001,-1500,100000}) CHECK(NormalizeLongPressMs(bad)==1500); // 범위 밖/500의 배수가 아닌 값이다.
    CHECK(kLongPressMsChoices.front()==1000 && kLongPressMsChoices.back()==3000 && kLongPressDefaultMs==1500 && kLongPressMoveTolerance==8);
}
// 실제 Config의 값 변경 반환에 의존하지 않고 0과 잘못된 문자열을 구별한다.
TEST_CASE(LongPress_ConfigStringParsing) {
    CHECK(ParseLongPressConfigInt("0")==0 && !NormalizeLongPressEnabled(ParseLongPressConfigInt("0")));
    CHECK(ParseLongPressConfigInt("2500")==2500 && NormalizeLongPressMs(ParseLongPressConfigInt("2500"))==2500);
    for (const auto text:{"","no","0bad","1.5","-1","+0"," 0","1500 ","99999999999999999999999"}) { // 누락·무효 문자열은 기본값으로 읽는다.
        CHECK(!ParseLongPressConfigInt(text));CHECK(NormalizeLongPressEnabled(ParseLongPressConfigInt(text)));CHECK(NormalizeLongPressMs(ParseLongPressConfigInt(text))==1500);
    }
}

// 일반 조건(설정·입력 출처·다른 버튼·조각·캡처)은 좌표의 대상보다 앞서 즉시 전달로 정한다.
TEST_CASE(LongPress_GeneralGatesPassThrough) {
    auto facts=WorldFacts();facts.pickedObject=true;
    CHECK(DecideLongPress(facts).hold && DecideLongPress(facts).reason==LongPressReason::ObjectTarget); // 기준: 대상이면 보류다.
    auto off=facts;off.enabled=false;CHECK(!DecideLongPress(off).hold && DecideLongPress(off).reason==LongPressReason::Disabled);
    auto synthetic=facts;synthetic.physical=false;CHECK(!DecideLongPress(synthetic).hold && DecideLongPress(synthetic).reason==LongPressReason::Synthetic);
    auto other=facts;other.otherButtonDown=true;CHECK(!DecideLongPress(other).hold && DecideLongPress(other).reason==LongPressReason::OtherButton);
    auto piece=facts;piece.pieceHeld=true;CHECK(!DecideLongPress(piece).hold && DecideLongPress(piece).reason==LongPressReason::PieceHeld);
    auto captured=facts;captured.captured=true;CHECK(!DecideLongPress(captured).hold && DecideLongPress(captured).reason==LongPressReason::Captured);
    auto uiPiece=UiFacts();uiPiece.uiRightEffect=true;uiPiece.pieceHeld=true;CHECK(!DecideLongPress(uiPiece).hold); // 조각을 든 동안은 UI 위에서도 변환하지 않는다.
}

// 월드: 객체 위와 선택 모드에서만 보류하며 빈 땅은 원본처럼 즉시 전달한다.
TEST_CASE(LongPress_WorldTargets) {
    auto empty=WorldFacts();CHECK(!DecideLongPress(empty).hold && DecideLongPress(empty).reason==LongPressReason::NotTarget); // 일반 모드의 빈 땅이다.
    auto object=WorldFacts();object.pickedObject=true;CHECK(DecideLongPress(object).hold); // Ctrl 강제를 반영한 Pick이 객체를 돌려준 경우다.
    for (const std::uint32_t mode:{1U,2U,5U,6U}) { // 선택·이동·편집 취득·항해 위치 모드의 오른쪽은 해제/취소다.
        auto selecting=WorldFacts();selecting.inputMode=mode;
        CHECK(DecideLongPress(selecting).hold && DecideLongPress(selecting).reason==LongPressReason::SelectionTarget);
    }
    auto paused=WorldFacts();paused.pickedObject=true;paused.paused=true;CHECK(!DecideLongPress(paused).hold && DecideLongPress(paused).reason==LongPressReason::Paused);
    auto modal=WorldFacts();modal.pickedObject=true;modal.modal=true;CHECK(!DecideLongPress(modal).hold && DecideLongPress(modal).reason==LongPressReason::Modal);
    auto none=WorldFacts();none.surface=LongPressSurface::None;none.pickedObject=true;CHECK(!DecideLongPress(none).hold); // 지도 밖은 Pick 결과가 있어도 대상이 아니다.
}

// 편집 모드는 일반 월드와 같은 사실 구조를 쓰며 Ctrl 강제 Pick 결과만 달라진다.
TEST_CASE(LongPress_EditorUsesWorldFacts) {
    auto editorEmpty=WorldFacts();CHECK(!DecideLongPress(editorEmpty).hold); // 편집 모드의 빈 땅도 객체가 없으면 즉시 전달이다.
    auto editorForced=WorldFacts();editorForced.pickedObject=true;CHECK(DecideLongPress(editorForced).hold); // Ctrl 강제 Pick이 객체를 돌려준 경우다.
}

// 메타맵: 객체와 항해 메뉴 위치가 대상이고 항해 메뉴는 메타에서만 인정한다.
TEST_CASE(LongPress_MetaTargets) {
    auto meta=WorldFacts();meta.surface=LongPressSurface::Meta;CHECK(!DecideLongPress(meta).hold);
    meta.pickedObject=true;CHECK(DecideLongPress(meta).hold && DecideLongPress(meta).reason==LongPressReason::ObjectTarget);
    auto sail=WorldFacts();sail.surface=LongPressSurface::Meta;sail.metaSailMenu=true;CHECK(DecideLongPress(sail).hold && DecideLongPress(sail).reason==LongPressReason::SailTarget);
    auto world=WorldFacts();world.metaSailMenu=true;CHECK(!DecideLongPress(world).hold); // 일반 월드에서는 항해 사실이 의미 없다.
}

// UI: 도움말/오른쪽 태그 같은 오른쪽 동작이 있는 대상만 보류하고 끌기·입력 UI는 제외한다.
TEST_CASE(LongPress_UiTargets) {
    auto plain=UiFacts();CHECK(!DecideLongPress(plain).hold && DecideLongPress(plain).reason==LongPressReason::NotTarget); // 오른쪽 동작이 없는 UI다.
    auto help=UiFacts();help.uiRightEffect=true;CHECK(DecideLongPress(help).hold && DecideLongPress(help).reason==LongPressReason::UiTarget);
    auto drag=UiFacts();drag.uiRightEffect=true;drag.uiExcluded=true;CHECK(!DecideLongPress(drag).hold && DecideLongPress(drag).reason==LongPressReason::ExcludedUi);
    auto paused=UiFacts();paused.uiRightEffect=true;paused.paused=true;CHECK(DecideLongPress(paused).hold); // UI 도움말은 정지 중에도 열린다.
    auto modal=UiFacts();modal.uiRightEffect=true;modal.modal=true;CHECK(DecideLongPress(modal).hold); // 모달 안의 UI는 계속 판정한다.
}

// Tell 대상 해석: 정확한 형식만 인정하고 대소문자는 무시하며 선택지 밖·공백·부호·선행 0은 거부한다.
TEST_CASE(LongPress_ParseTargets) {
    CHECK(ParseLongPressEnabledTarget("Patch1101.SetLongPress(0)")==0 && ParseLongPressEnabledTarget("patch1101.SETLONGPRESS(1)")==1);
    // 형식이 어긋난 길게 누르기 켜기 명령은 모두 거부되는지 확인한다.
    for (const char* bad:{"Patch1101.SetLongPress(2)","Patch1101.SetLongPress(01)","Patch1101.SetLongPress( 1)","Patch1101.SetLongPress(-1)","Patch1101.SetLongPress()","Patch1101.SetLongPress(1","Patch1101.SetLongPressMs(1000)","Patch1101.SetDifficulty(1)","SetLongPress(1)"}) CHECK(!ParseLongPressEnabledTarget(bad));
    // 허용된 지속 시간 선택지가 모두 해석되는지 확인한다.
    for (const int ms:kLongPressMsChoices) CHECK(ParseLongPressMsTarget("Patch1101.SetLongPressMs("+std::to_string(ms)+")")==ms);
    // 허용 범위 밖이거나 형식이 틀린 지속 시간 명령은 거부되는지 확인한다.
    for (const char* bad:{"Patch1101.SetLongPressMs(1250)","Patch1101.SetLongPressMs(500)","Patch1101.SetLongPressMs(3500)","Patch1101.SetLongPressMs(01500)","Patch1101.SetLongPressMs(+1500)","Patch1101.SetLongPressMs(1500 )","Patch1101.SetLongPressMs(1500.0)","Patch1101.SetLongPressMs()","Patch1101.SetLongPress(1500)","Patch1101.SetLongPressMs(99999999999)"}) CHECK(!ParseLongPressMsTarget(bad));
}

// 메뉴 문구는 영어 번역 키 형식이다.
TEST_CASE(LongPress_TimeLabels) {
    CHECK(LongPressTimeLabel(1000)=="1.0 sec" && LongPressTimeLabel(1500)=="1.5 sec" && LongPressTimeLabel(2000)=="2.0 sec" && LongPressTimeLabel(2500)=="2.5 sec" && LongPressTimeLabel(3000)=="3.0 sec");
}

// 기능을 끄면 누름 시점·좌표·수정 키·뗌 사건열을 지연 없이 보존한다.
TEST_CASE(LongPress_TrackerDisabledSequence) {
    LongPressTracker tracker;
    const auto down=tracker.LeftDown(10,20,InputCode::kControl,5,{false,LongPressReason::Disabled},1.5);
    CHECK(down.size()==1 && down[0].code==(InputCode::kLeftButton|InputCode::kControl) && down[0].x==10 && down[0].y==20);
    CHECK(!tracker.Active() && tracker.Tick(100).empty() && tracker.Move(200,300).empty());
    const auto up=tracker.LeftUp(200,300,InputCode::kShift);
    CHECK(up.size()==1 && up[0].code==(InputCode::kLeftButton|InputCode::kRelease|InputCode::kShift) && up[0].x==200 && up[0].y==300);
}
// 짧은 클릭도 원래 누름 좌표와 수정 키를 복원한다.
TEST_CASE(LongPress_TrackerShortClick) {
    LongPressTracker tracker;
    CHECK(tracker.LeftDown(10,20,InputCode::kControl,10,{true,LongPressReason::ObjectTarget},1.5).empty());
    CHECK(tracker.Pending() && tracker.Tick(11.499).empty());
    CHECK(tracker.Move(18,12).empty()); // 정확히 허용치만큼 이동한 경우다.
    const auto up=tracker.LeftUp(18,12,0);
    CHECK(up.size()==2 && up[0].code==(InputCode::kLeftButton|InputCode::kControl) && up[0].x==10 && up[0].y==20);
    CHECK(up[1].code==(InputCode::kLeftButton|InputCode::kRelease) && up[1].x==18 && up[1].y==12 && !tracker.Active());
}
// 선택한 다섯 기한마다 바로 전에는 보류하고 경계에 정확히 한 번만 오른쪽 클릭을 낸다.
TEST_CASE(LongPress_TrackerTimeBoundaries) {
    for (const int milliseconds:kLongPressMsChoices) { // 모든 Options 기한을 같은 상태기계로 확인한다.
        LongPressTracker tracker;const double seconds=milliseconds/1000.0;
        CHECK(tracker.LeftDown(11,22,InputCode::kAlt|InputCode::kShift,0,{true,LongPressReason::UiTarget},seconds).empty());
        CHECK(tracker.Tick(seconds-0.000001).empty());
        const auto click=tracker.Tick(seconds);
        CHECK(click.size()==2 && click[0].code==(InputCode::kRightButton|InputCode::kAlt|InputCode::kShift));
        CHECK(click[1].code==(click[0].code|InputCode::kRelease) && click[0].x==11 && click[1].y==22);
        CHECK(tracker.HidesLeft() && !tracker.Pending() && tracker.Tick(seconds+100).empty());
        CHECK(tracker.Move(100,200).empty() && tracker.Cancel().empty() && tracker.LeftUp(100,200,0).empty() && !tracker.Active());
    }
}
// 허용치를 넘으면 즉시 원래 누름을 내고 이후 이동/기한에서 다시 변환하지 않는다.
TEST_CASE(LongPress_TrackerMovementCancels) {
    for (const auto delta:{-9,9}) { // 가로/세로와 양방향 모두 같은 경계를 따른다.
        // 가로와 세로 이동 각각에서 경계를 넘으면 보류가 취소되는지 확인한다.
        for (const bool vertical:{false,true}) {
            LongPressTracker tracker;tracker.LeftDown(0,0,0,0,{true,LongPressReason::ObjectTarget},1.5);
            const auto moved=tracker.Move(vertical ? 0:delta,vertical ? delta:0);
            CHECK(moved.size()==1 && moved[0].code==InputCode::kLeftButton && moved[0].x==0 && moved[0].y==0);
            CHECK(!tracker.HidesLeft() && tracker.Tick(10).empty());
            CHECK(tracker.LeftUp(0,0,0).size()==1);
        }
    }
    LongPressTracker extreme;extreme.LeftDown(std::numeric_limits<int>::min(),0,0,0,{true,LongPressReason::ObjectTarget},1.5);
    CHECK(extreme.Move(std::numeric_limits<int>::max(),0).size()==1); // 차이 계산 넘침 회귀다.
}
// 다른 버튼/포커스/문맥 취소는 원래 누름을 한 번 내고 물리 뗌을 유지한다.
TEST_CASE(LongPress_TrackerCancellation) {
    LongPressTracker tracker;tracker.LeftDown(10,20,InputCode::kShift,0,{true,LongPressReason::UiTarget},1.5);
    const auto cancelled=tracker.Cancel();CHECK(cancelled.size()==1 && cancelled[0].code==(InputCode::kLeftButton|InputCode::kShift));
    CHECK(tracker.Cancel().empty() && tracker.Tick(10).empty() && tracker.LeftUp(30,40,0).size()==1);
    CHECK(tracker.LeftDown(30,40,0,20,{true,LongPressReason::UiTarget},1.5).empty() && tracker.Pending());
}
// 보류/우클릭 변환 중에만 왼쪽 폴링의 누름/지난 누름 비트를 숨기며 다른 키는 보존한다.
TEST_CASE(LongPress_TrackerPollingAgreement) {
    const auto physical=InputCode::kLeftButton|InputCode::kPressedSince|InputCode::kOutside;
    LongPressTracker tracker;CHECK(tracker.FilterPoll(physical)==physical);
    tracker.LeftDown(0,0,0,0,{true,LongPressReason::ObjectTarget},1.5);
    CHECK(tracker.FilterPoll(physical)==(InputCode::kLeftButton|InputCode::kRelease|InputCode::kOutside));
    CHECK(tracker.FilterPoll(InputCode::kRightButton|InputCode::kPressedSince)==(InputCode::kRightButton|InputCode::kPressedSince));
    tracker.Tick(1.5);CHECK(tracker.FilterPoll(physical)&InputCode::kRelease);
    tracker.LeftUp(0,0,0);CHECK(tracker.FilterPoll(physical)==physical);
}
// 대상 판정이 거절한 합성 입력/조각/빈 땅은 즉시 왼쪽 클릭으로 전달한다.
TEST_CASE(LongPress_TrackerRejectedTargetsImmediate) {
    for (const auto reason:{LongPressReason::Synthetic,LongPressReason::PieceHeld,LongPressReason::NotTarget,LongPressReason::ExcludedUi}) { // 변환 제외마다 사건 시점이 같다.
        LongPressTracker tracker;const auto down=tracker.LeftDown(1,2,0,0,{false,reason},1.5);
        CHECK(down.size()==1 && down[0].code==InputCode::kLeftButton && !tracker.Active() && tracker.Tick(10).empty());
    }
}
