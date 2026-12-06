// 길게 눌러 오른쪽 클릭(11.01 추가)의 설정 정규화와 보류 판정 구현이다.
#include "client/LongPressRightClick.h"
#include <algorithm>

namespace netstorm::client { // 값 해석의 구현이다.
// 누락이면 켜짐이고 0만 꺼짐이다. 잘못된 값이 기능을 조용히 끄지 않게 한다.
bool NormalizeLongPressEnabled(std::optional<int> configured) { return !configured || *configured!=0; }
// 선택지에 정확히 일치하는 값만 인정한다. 500의 배수가 아니거나 범위 밖이면 기본값이다.
int NormalizeLongPressMs(std::optional<int> configured) {
    if (configured && std::find(kLongPressMsChoices.begin(),kLongPressMsChoices.end(),*configured)!=kLongPressMsChoices.end()) return *configured;
    return kLongPressDefaultMs;
}
// 앞선 일반 조건이 하나라도 걸리면 원본처럼 즉시 전달한다. 좌표 종류는 마지막에 본다.
LongPressDecision DecideLongPress(const LongPressFacts& facts) {
    if (!facts.enabled) return {false,LongPressReason::Disabled};
    if (!facts.physical) return {false,LongPressReason::Synthetic};
    if (facts.otherButtonDown) return {false,LongPressReason::OtherButton};
    if (facts.pieceHeld) return {false,LongPressReason::PieceHeld}; // 조각을 든 상태의 오른쪽 클릭은 회전이므로 변환하지 않는다(D11).
    if (facts.captured) return {false,LongPressReason::Captured};
    switch (facts.surface) {
    case LongPressSurface::Ui:
        if (facts.uiExcluded) return {false,LongPressReason::ExcludedUi}; // 끌기·입력 중인 UI는 원래 동작을 우선한다.
        return facts.uiRightEffect ? LongPressDecision{true,LongPressReason::UiTarget} : LongPressDecision{false,LongPressReason::NotTarget};
    case LongPressSurface::World:
    case LongPressSurface::Meta:
        if (facts.modal) return {false,LongPressReason::Modal}; // 모달이 월드 입력을 막는 동안 월드 오른쪽 동작은 없다.
        if (facts.paused) return {false,LongPressReason::Paused};
        if (facts.inputMode!=0) return {true,LongPressReason::SelectionTarget}; // 선택 모드의 오른쪽 누름은 선택 해제/취소다.
        if (facts.pickedObject) return {true,LongPressReason::ObjectTarget};
        if (facts.surface==LongPressSurface::Meta && facts.metaSailMenu) return {true,LongPressReason::SailTarget};
        return {false,LongPressReason::NotTarget};
    case LongPressSurface::None:
    default:
        return {false,LongPressReason::NotTarget};
    }
}
}
