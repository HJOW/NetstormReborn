// 왼쪽 버튼을 오래 누르면 오른쪽 클릭으로 처리하는 기능(11.01 추가, 터치·펜 환경용)의 값 해석과 보류 판정이다.
// 이 파일은 창·게임 규칙에 의존하지 않는다. 게임 쪽이 좌표의 대상 정보를 모아 넘기면 "왼쪽 누름을 보류할지"만 정한다.
// 공통 계약: docs/long-press-right-click-20261206.md (CP-LPRC-1에서 확정).
#pragma once
#include <array>
#include <cstdint>
#include <optional>
#include <string>
#include <string_view>
#include <vector>

namespace netstorm::client { // 게임 규칙·UI 없이 값 해석만 둔다.
// 켜짐/꺼짐 설정 키다. 0 꺼짐, 1 켜짐이며 누락이나 그 밖의 값은 켜짐이다.
inline constexpr std::string_view kLongPressConfigKey="longPressRightClick";
// 기준 시간(밀리초) 설정 키다. 선택지 밖의 값은 기본 1500으로 복구한다.
inline constexpr std::string_view kLongPressMsConfigKey="longPressRightClickMs";
// 기준 시간 선택지(밀리초)다. 1.0~3.0초를 0.5초 단위로 고른다.
inline constexpr std::array<int,5> kLongPressMsChoices{1000,1500,2000,2500,3000};
// 기본 기준 시간(밀리초)이다.
inline constexpr int kLongPressDefaultMs=1500;
// 누름 뒤 포인터가 이 논리 화면 픽셀(가로·세로 각각)을 넘으면 길게 누르기를 취소한다. 터치의 손떨림을 허용하는 값이다.
inline constexpr int kLongPressMoveTolerance=8;

// 켜짐/꺼짐 값을 정규화한다. 값이 없으면(누락) 기본 켜짐이고, 0만 꺼짐이며 그 밖은 켜짐이다.
bool NormalizeLongPressEnabled(std::optional<int> configured);
// 기준 시간을 정규화한다. 선택지(1000·1500·2000·2500·3000) 밖이나 누락이면 1500이다.
int NormalizeLongPressMs(std::optional<int> configured);
// 설정 문자열 전체가 부호 없는 정수일 때만 읽는다. 빈 값·부호·공백·뒷글자·넘침은 누락처럼 정규화한다.
std::optional<int> ParseLongPressConfigInt(std::string_view configured);

// "Patch1101.SetLongPress(0|1)" Tell 대상을 해석한다. 대소문자는 무시하고 한 자리 0/1만 인정하며 그 밖은 빈 값이다. 메인 Options 토글이 쓴다(CP-LPRC-2).
std::optional<int> ParseLongPressEnabledTarget(std::string_view target);
// "Patch1101.SetLongPressMs(1000|1500|2000|2500|3000)" Tell 대상을 해석한다. 선택지 밖의 값·부호·공백·선행 0은 빈 값이다(CP-LPRC-2).
std::optional<int> ParseLongPressMsTarget(std::string_view target);
// 메뉴에 표시할 기준 시간 문구의 영어 키다(예: 1500 → "1.5 sec"). 번역 키와 같아야 하므로 형식을 바꾸지 않는다(CP-LPRC-2).
std::string LongPressTimeLabel(int milliseconds);

// 왼쪽 누름 좌표 아래에 무엇이 있는지 구별한다.
enum class LongPressSurface : std::uint8_t {
    // 지도/창 어디에도 오른쪽 동작이 걸리지 않는 곳(창 밖·HUD 장식 등)이다.
    None,
    // 일반 미션/편집 모드의 월드 지도 영역이다.
    World,
    // 멀티플레이 메타맵 지도 영역이다.
    Meta,
    // Gump(UI) 영역이다.
    Ui,
};

// 보류 판정에 필요한 사실이다. 게임 쪽이 부작용 없는 조회로 채운다.
struct LongPressFacts {
    // enabled: 설정이 켜져 있다.
    bool enabled{};
    // physical: 창 메시지에서 온 물리 입력이다. MOD·스크립트·MCP가 넣은 합성 입력은 거짓이다.
    bool physical{};
    // otherButtonDown: 왼쪽 외의 마우스 버튼이 이미 눌려 있다.
    bool otherButtonDown{};
    // pieceHeld: 조각(다리 등)을 든 상태다(커서 드롭 미리보기 활성). 이때 오른쪽은 회전이므로 변환하지 않는다.
    bool pieceHeld{};
    // paused: 게임이 정지 중이다. 월드 오른쪽 동작은 정지 중 실행되지 않는다.
    bool paused{};
    // captured: 다른 Gump가 이미 포인터를 캡처 중이다(진행 중인 끌기).
    bool captured{};
    // modal: 월드 입력을 막는 모달 대화가 열려 있다. UI 대상만 판정한다.
    bool modal{};
    // surface: 누른 좌표 아래의 종류다.
    LongPressSurface surface{LongPressSurface::None};
    // uiRightEffect: surface가 Ui일 때 도움말 문자열 또는 오른쪽 태그처럼 오른쪽 누름이 실제로 동작하는 대상이 있다.
    bool uiRightEffect{};
    // uiExcluded: surface가 Ui일 때 누르는 동안 의미가 있어 원래 동작을 우선하는 대상(슬라이더·스크롤 막대 끌기·텍스트 입력)이다.
    bool uiExcluded{};
    // inputMode: 월드 선택 모드다. 0이 일반이고 0이 아니면 오른쪽 누름이 선택 해제/취소로 동작한다.
    std::uint32_t inputMode{};
    // pickedObject: Ctrl 강제 여부를 반영한 Pick이 유효 객체를 돌려준다.
    bool pickedObject{};
    // metaSailMenu: 메타맵의 빈 바다에서 오른쪽 누름이 항해 메뉴를 여는 상태다.
    bool metaSailMenu{};
};

// 판정 사유다. 시험과 진단 기록에서 이유를 구별하는 용도다.
enum class LongPressReason : std::uint8_t {
    // 설정이 꺼져 있다.
    Disabled,
    // 합성 입력이다.
    Synthetic,
    // 다른 버튼이 눌려 있다.
    OtherButton,
    // 조각을 든 상태다.
    PieceHeld,
    // 다른 Gump가 캡처 중이다.
    Captured,
    // 월드 입력이 정지로 막혔다.
    Paused,
    // 모달 때문에 월드 대상이 아니다.
    Modal,
    // 오른쪽 동작이 없는 곳이다.
    NotTarget,
    // 누르는 동안 의미가 있는 UI라서 원래 동작을 우선한다.
    ExcludedUi,
    // 오른쪽 누름이 동작하는 UI 대상이다.
    UiTarget,
    // 월드(또는 메타) 객체 대상이다.
    ObjectTarget,
    // 선택 모드에서 오른쪽 누름이 선택 해제/취소가 되는 월드 위치다.
    SelectionTarget,
    // 메타맵 항해 메뉴 위치다.
    SailTarget,
};

// 보류 판정 결과다.
struct LongPressDecision {
    // hold: 참이면 왼쪽 누름을 보류하고 길게 누르기를 기다린다. 거짓이면 원본처럼 즉시 전달한다.
    bool hold{};
    // reason: 결정한 사유다.
    LongPressReason reason{LongPressReason::NotTarget};
};

// 사실로부터 왼쪽 누름을 보류할지 정한다. 순서는 설정→입력 출처→다른 버튼→조각→캡처→좌표 종류 순이다.
LongPressDecision DecideLongPress(const LongPressFacts& facts);

// UI의 실제 입력 대상을 실행 없이 조회한 결과다. 토큰과 생성 일련번호로 보류 중 대상 교체를 구별한다.
struct LongPressUiTarget {
    bool present{},rightEffect{},excluded{}; // UI 존재·오른쪽 효과·끌기/입력 제외 여부다.
    std::uint32_t token{},serial{}; // 현재 실제 노드와 생성 일련번호다.
};

// 큐에 넣을 입력 사건 하나다. 코드는 InputCode 비트(버튼·뗌·수정 키)를 이미 합친 값이다.
struct LongPressEmit {
    // code: 큐 사건 코드다.
    std::uint32_t code{};
    // x, y: 사건의 논리 화면 좌표다.
    std::int32_t x{}, y{};
};

// 물리 왼쪽 버튼의 누름/뗌을 받아 길게 누르기 변환 결과를 큐 사건 열로 돌려주는 상태기계다(CP-LPRC-3).
// 창·시계·게임 상태를 직접 읽지 않으며 시간은 호출자가 단조 초로 넘긴다. 꺼짐이거나 보류하지 않은 누름은 원본과 같은 순서로 즉시 사건을 낸다.
class LongPressTracker {
public:
    // 변환이 만든 사건 열이다. 보통 0~2개다.
    using Emits = std::vector<LongPressEmit>;
    // 왼쪽 누름이다. decision.hold가 거짓이면 즉시 누름 사건을 내고, 참이면 보류하며 아무것도 내지 않는다. holdSeconds는 기준 시간이다.
    Emits LeftDown(std::int32_t x,std::int32_t y,std::uint32_t modifiers,double nowSeconds,LongPressDecision decision,double holdSeconds);
    // 포인터 이동이다. 보류 중 허용치(가로·세로 각각 kLongPressMoveTolerance)를 넘으면 보류한 왼쪽 누름을 즉시 낸다.
    Emits Move(std::int32_t x,std::int32_t y);
    // 왼쪽 뗌이다. 보류 중이면 누름과 뗌을 차례로 내고, 기준 시간 뒤라면 뗌을 삼키며, 그 밖은 뗌을 그대로 낸다.
    Emits LeftUp(std::int32_t x,std::int32_t y,std::uint32_t modifiers);
    // 다른 버튼 누름·창 비활성·포인터 취소다. 보류 중이면 왼쪽 누름을 즉시 낸다.
    Emits Cancel();
    // 시간 경과 확인이다. 보류 중 기준 시간에 닿으면 같은 좌표·수정 키로 오른쪽 누름과 뗌을 낸다.
    Emits Tick(double nowSeconds);
    // 왼쪽 버튼의 물리 상태 보고를 숨겨야 하는가(보류 중과 오른쪽으로 바꾼 뒤 뗄 때까지). 폴링 경로가 큐와 어긋나지 않게 한다.
    bool HidesLeft() const;
    // 보류 중이거나 뗌을 기다리는 중인가. 이 동안은 매 프레임 Move/Tick과 실제 버튼 상태 확인이 필요하다.
    bool Active() const;
    // 시간 도달 전의 보류 상태인지 읽는다. 취소 뒤 같은 누름을 다시 보류하지 않는다.
    bool Pending() const;
    // 물리 폴링 코드에서 보류/변환 중인 왼쪽 누름과 지난 누름 비트를 숨긴다.
    std::uint32_t FilterPoll(std::uint32_t code) const;
private:
    // 상태다. Idle 대기, Passed 왼쪽 누름이 이미 전달됨, Pending 보류 중, Fired 오른쪽으로 바꿈(왼쪽 뗌 삼킴 대기).
    enum class State : std::uint8_t { Idle, Passed, Pending, Fired };
    // state_: 현재 상태다.
    State state_{State::Idle};
    // originX_, originY_: 누름 좌표다.
    std::int32_t originX_{}, originY_{};
    // modifiers_: 누름 때의 수정 키 비트다.
    std::uint32_t modifiers_{};
    // startSeconds_: 누름 시각이다.
    double startSeconds_{};
    // holdSeconds_: 이번 누름의 기준 시간이다.
    double holdSeconds_{};
    // 보류한 왼쪽 누름 사건이다.
    LongPressEmit HeldDown() const;
};
}
