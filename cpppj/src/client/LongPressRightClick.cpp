// 길게 눌러 오른쪽 클릭(11.01 추가)의 설정 정규화와 보류 판정 구현이다.
#include "client/LongPressRightClick.h"
#include "client/InputEvent.h"
#include <algorithm>
#include <cctype>
#include <charconv>
#include <string>

namespace netstorm::client { // 값 해석의 구현이다.
// 누락이면 켜짐이고 0만 꺼짐이다. 잘못된 값이 기능을 조용히 끄지 않게 한다.
bool NormalizeLongPressEnabled(std::optional<int> configured) { return !configured || *configured!=0; }
// 선택지에 정확히 일치하는 값만 인정한다. 500의 배수가 아니거나 범위 밖이면 기본값이다.
int NormalizeLongPressMs(std::optional<int> configured) {
    if (configured && std::find(kLongPressMsChoices.begin(),kLongPressMsChoices.end(),*configured)!=kLongPressMsChoices.end()) return *configured;
    return kLongPressDefaultMs;
}
// 원문 ReadInt의 반환은 존재 여부가 아닌 값 변경 여부이므로 문자열 전체를 별도로 해석한다.
std::optional<int> ParseLongPressConfigInt(std::string_view configured) {
    if (configured.empty() || !std::all_of(configured.begin(),configured.end(),[](unsigned char c) { return c>='0' && c<='9'; })) return std::nullopt;
    int value{};const auto [end,error]=std::from_chars(configured.data(),configured.data()+configured.size(),value);
    return error==std::errc{} && end==configured.data()+configured.size() ? std::optional<int>{value} : std::nullopt;
}
namespace { // 이 파일 안에서만 쓰는 Tell 해석 도우미다.
// 소문자로 바꾼 대상이 접두로 시작하고 ')'로 끝나면 사이의 숫자 글자만 돌려준다. 숫자가 아닌 글자나 빈 값은 빈 결과다.
std::optional<int> ParseCommandNumber(std::string_view target,std::string_view prefix) {
    std::string lower(target); // 대소문자를 무시하기 위한 사본이다.
    for (auto& c : lower) c=static_cast<char>(std::tolower(static_cast<unsigned char>(c))); // 글자마다 소문자로 바꾼다.
    if (lower.size()<=prefix.size() || lower.compare(0,prefix.size(),prefix)!=0 || lower.back()!=')') return std::nullopt;
    const std::string_view digits=std::string_view(lower).substr(prefix.size(),lower.size()-prefix.size()-1); // 괄호 안 본문이다.
    if (digits.empty() || digits.size()>6 || (digits.size()>1 && digits.front()=='0')) return std::nullopt; // 선행 0과 지나치게 긴 값을 거부한다.
    int value{};
    const auto [end,error]=std::from_chars(digits.data(),digits.data()+digits.size(),value);
    if (error!=std::errc{} || end!=digits.data()+digits.size()) return std::nullopt; // 부호·공백·글자가 섞이면 거부한다.
    return value;
}
}
// 한 자리 0/1만 인정한다.
std::optional<int> ParseLongPressEnabledTarget(std::string_view target) {
    const auto value=ParseCommandNumber(target,"patch1101.setlongpress(");
    return value && (*value==0 || *value==1) ? value : std::nullopt;
}
// 선택지에 정확히 일치하는 값만 인정한다.
std::optional<int> ParseLongPressMsTarget(std::string_view target) {
    const auto value=ParseCommandNumber(target,"patch1101.setlongpressms(");
    if (value && std::find(kLongPressMsChoices.begin(),kLongPressMsChoices.end(),*value)!=kLongPressMsChoices.end()) return value;
    return std::nullopt;
}
// 정수 초와 소수 첫째 자리만 쓴다(500 단위라 정확하다).
std::string LongPressTimeLabel(int milliseconds) {
    return std::to_string(milliseconds/1000)+"."+std::to_string(milliseconds%1000/100)+" sec";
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
// 보류한 좌표와 수정 키를 원래 왼쪽 누름으로 복원한다.
LongPressEmit LongPressTracker::HeldDown() const { return {InputCode::kLeftButton|modifiers_,originX_,originY_}; }
// 이전 보류가 남았으면 먼저 전달하고 새 물리 누름의 판정을 기억한다.
LongPressTracker::Emits LongPressTracker::LeftDown(std::int32_t x,std::int32_t y,std::uint32_t modifiers,double nowSeconds,LongPressDecision decision,double holdSeconds) {
    auto result=Cancel();originX_=x;originY_=y;modifiers_=modifiers;startSeconds_=nowSeconds;holdSeconds_=holdSeconds;
    state_=decision.hold ? State::Pending : State::Passed;
    if (!decision.hold) result.push_back(HeldDown());return result;
}
// 좌표 차이는 64비트로 비교하여 화면 밖 극단 좌표에서도 넘침을 피한다.
LongPressTracker::Emits LongPressTracker::Move(std::int32_t x,std::int32_t y) {
    const auto dx=std::int64_t{x}-originX_,dy=std::int64_t{y}-originY_;
    if (Pending() && (dx>kLongPressMoveTolerance || dx<-kLongPressMoveTolerance || dy>kLongPressMoveTolerance || dy<-kLongPressMoveTolerance)) return Cancel();return {};
}
// 짧게 눌렀으면 원래 누름/뗌을 보존하고 오른쪽으로 변환했으면 물리 뗌만 소비한다.
LongPressTracker::Emits LongPressTracker::LeftUp(std::int32_t x,std::int32_t y,std::uint32_t modifiers) {
    Emits result;if (Pending()) result.push_back(HeldDown());
    if (state_!=State::Fired) result.push_back({InputCode::kLeftButton|InputCode::kRelease|modifiers,x,y});
    state_=State::Idle;return result;
}
// 취소는 보류만 풀며 이미 변환된 누름의 뗌 삼킴 상태는 유지한다.
LongPressTracker::Emits LongPressTracker::Cancel() { if (!Pending()) return {};state_=State::Passed;return {HeldDown()}; }
// 경계값에 도달한 첫 확인에서만 오른쪽 누름과 뗌을 만든다.
LongPressTracker::Emits LongPressTracker::Tick(double nowSeconds) {
    if (!Pending() || nowSeconds-startSeconds_<holdSeconds_) return {};
    state_=State::Fired;return {{InputCode::kRightButton|modifiers_,originX_,originY_},{InputCode::kRightButton|InputCode::kRelease|modifiers_,originX_,originY_}};
}
// 변환 전후 모두 물리 왼쪽 누름을 논리 입력 소비자에게 숨긴다.
bool LongPressTracker::HidesLeft() const { return state_==State::Pending || state_==State::Fired; }
// 취소 뒤 Passed 상태에서는 원래 폴링/뗌 경로만 사용한다.
bool LongPressTracker::Active() const { return HidesLeft(); }
// 취소 조건 재검사는 보류 중에만 필요하다.
bool LongPressTracker::Pending() const { return state_==State::Pending; }
// 키/다른 버튼의 폴링 비트는 원래 값 그대로 둔다.
std::uint32_t LongPressTracker::FilterPoll(std::uint32_t code) const {
    return HidesLeft() && (code&0x00ff0000U)==InputCode::kLeftButton ? (code|InputCode::kRelease)&~InputCode::kPressedSince : code;
}
}
