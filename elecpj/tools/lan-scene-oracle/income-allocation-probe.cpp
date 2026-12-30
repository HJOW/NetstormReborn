// 관측기의 입력 바이트와 오류 보존을 게임 실행 없이 확인한다.
#include "observed-income-allocation.h"
#include <windows.h>
#include <array>
#include <cerrno>
#include <cstdio>
#include <stdexcept>
#include <string_view>
namespace netstorm::client { // 독립 검사에서만 시각 호출 위치를 고정한다.
// 시각 호출 횟수를 17로 고정해 돌려주는 시험용 정의이다.
std::uint64_t PeekObservedTimeCalls() { return 17; }
}
// 반환 바이트를 표준 출력에 남겨 정상 종료 뒤 관측 파일과 비교한다.
int main(int argc,char** argv) {
    std::array<std::uint8_t,8> bytes{}; // 관측 장치가 실제 공급자로 채울 버퍼다.
    try { netstorm::client::ReadObservedIncomeAllocation(std::span(bytes).first(7)); return 2; } catch (const std::logic_error&) {} // 잘못된 크기는 할당 전에 거부한다.
    netstorm::client::SetObservedIncomeAllocationFrame(11,2);
    if(argc==2 && std::string_view(argv[1])=="--empty") return 0; // 호출 없는 정상 종료의 빈 기록을 검사한다.
    errno=13; SetLastError(42); // 기록 전후에 보존할 호출자의 오류 상태다.
    netstorm::client::ReadObservedIncomeAllocation(bytes);
    if(errno!=13 || GetLastError()!=42) return 3;
    for(const auto value:bytes) std::printf("%02x",value); // 동일 순서의 16진 바이트를 대조한다.
    std::puts(""); return 0;
}
