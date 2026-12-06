// 길게 눌러 오른쪽 클릭(CP-LPRC-1)의 설정 정규화와 보류 판정을 창·게임 없이 검사한다.
#include "TestSupport.h"
#include "client/LongPressRightClick.h"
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
    for (const char* bad:{"Patch1101.SetLongPress(2)","Patch1101.SetLongPress(01)","Patch1101.SetLongPress( 1)","Patch1101.SetLongPress(-1)","Patch1101.SetLongPress()","Patch1101.SetLongPress(1","Patch1101.SetLongPressMs(1000)","Patch1101.SetDifficulty(1)","SetLongPress(1)"}) CHECK(!ParseLongPressEnabledTarget(bad));
    for (const int ms:kLongPressMsChoices) CHECK(ParseLongPressMsTarget("Patch1101.SetLongPressMs("+std::to_string(ms)+")")==ms);
    for (const char* bad:{"Patch1101.SetLongPressMs(1250)","Patch1101.SetLongPressMs(500)","Patch1101.SetLongPressMs(3500)","Patch1101.SetLongPressMs(01500)","Patch1101.SetLongPressMs(+1500)","Patch1101.SetLongPressMs(1500 )","Patch1101.SetLongPressMs(1500.0)","Patch1101.SetLongPressMs()","Patch1101.SetLongPress(1500)","Patch1101.SetLongPressMs(99999999999)"}) CHECK(!ParseLongPressMsTarget(bad));
}

// 메뉴 문구는 영어 번역 키 형식이다.
TEST_CASE(LongPress_TimeLabels) {
    CHECK(LongPressTimeLabel(1000)=="1.0 sec" && LongPressTimeLabel(1500)=="1.5 sec" && LongPressTimeLabel(2000)=="2.0 sec" && LongPressTimeLabel(2500)=="2.5 sec" && LongPressTimeLabel(3000)=="3.0 sec");
}
