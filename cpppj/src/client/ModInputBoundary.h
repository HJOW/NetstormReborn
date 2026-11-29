// 공통 모드의 값 사본과 정규화 입력 출력을 원래39유효칸 FIFO에 연결한다.
#pragma once
#include "client/InputEvent.h"
#include "platform/Json.h"
#include <optional>
#include <stdexcept>
#include <string>

namespace netstorm::client::modding { // 모드는 이 호스트 처리기나 InputQueue 참조를 받지 않는다.
// 호스트 경계의 검증 실패다. 관리자는 해당 모드만 끄고 공통 코드를 기록한다.
class ModBoundaryError : public std::runtime_error {
public:
    explicit ModBoundaryError(std::string message); // 첫 효과 전에 실패 원인을 전달한다.
    const char* Code() const; // 잘못된 경계 값은 공통 invalidArgument다.
};
// OS 커서 조작 없이 사건 좌표와 다음 예약 키 입력에 쓰는 포인터 사본이다.
struct ModPointer {
    std::int32_t x = 0; // 논리 X 좌표다.
    std::int32_t y = 0; // 논리 Y 좌표다.
};
// 다음 원래 입력 단계의 확정 결과다. 성공은 큐 수용이며 생산/건설 성공을 뜻하지 않는다.
struct ModInputResult {
    platform::Json results = platform::Json::MakeArray(); // 원래 요청 사건/명령 번호를 보존한 결과 배열이다.
    std::optional<ModPointer> pointer; // 성공한 클릭이 있을 때만 마지막 좌표를 돌려준다.
};
// 같은 공개 상태 스키마를 검사해 독립 사본으로 반환한다. 게임 상태/RNG를 변경하지 않는다.
platform::Json ValidateModSnapshot(const platform::Json& snapshot);
// 미션 없는 기본 조회값이다. 화면 크기만 실제 논리 크기이며 mapRect는 전체 화면이다.
platform::Json EmptyModSnapshot(int width = 1, int height = 1);
// 모든 명령/로그를 먼저 검사한다. 뒤의 잘못된 요청 때문에 앞 요청만 반영되는 일이 없다.
platform::Json ValidateModOutput(const platform::Json& output, std::uint64_t eventSequence, const std::string& sessionId);
// Guide 뒤 원래 입력 직전에 호출한다. 현재 세션/정지/모달/크기를 재검사하고 누름/뗌을 원자 추가한다.
ModInputResult QueueModOutput(const platform::Json& output, std::uint64_t eventSequence, const std::string& sessionId,
    const platform::Json& currentSnapshot, InputQueue& queue, bool blocked = false, ModPointer pointer = {});
} // namespace netstorm::client::modding
