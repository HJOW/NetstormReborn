// C++ 원격 수입의 최초 할당 입력을 쓰기 전에 별도 격리 기록에 보존한다.
#include "observed-income-allocation.h"
#include "client/CurrentAllocationBytes.h"
#include "platform/UserDataRoot.h"
#include <windows.h>
#include <cerrno>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <limits>
#include <stdexcept>
namespace netstorm::client { // 한 검사 프로세스의 관측 수명이다.
std::uint64_t PeekObservedTimeCalls(); // 기존 시각 호출 횟수만 읽는다.
namespace { // 게임 데이터와 독립된 기록 상태다.
std::uint32_t currentFrame{},currentPhase{(std::numeric_limits<std::uint32_t>::max)()}; // 첫 프레임 전에는 미설치 단계다.
class AllocationErrors { // 기록 과정에서 변경된 스레드 오류를 복구한다.
    int crt_{errno}; DWORD windows_{GetLastError()}; // 원래 공급자 복귀 직후의 오류다.
public:
    ~AllocationErrors() { errno=crt_; SetLastError(windows_); } // 예외에도 호출자의 오류를 보존한다.
};
class AllocationTable { // 격리된 새 파일과 실제 호출 순번을 소유한다.
    std::ofstream file_; std::uint64_t sequence_{}; // 기록은 게임의 패킷 저장소와 분리한다.
public:
    AllocationTable() {
        const auto* isolated=std::getenv("NETSTORM_USER_DATA");
        if(!isolated||!*isolated) throw std::runtime_error("수입 할당 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve(); platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto path=user.Diagnostics()/L"lan-scene-income-allocation.tsv";
        if(std::filesystem::exists(path)) throw std::runtime_error("기존 수입 할당 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit); file_.open(path,std::ios::binary); file_<<"netstorm_income_allocation\t1\n";
    }
    ~AllocationTable() { try { file_<<"end\t"<<sequence_<<'\n'; file_.close(); } catch(...) { std::fputs("수입 할당 관측 정상 마감 실패\n",stderr); } } // 부분 기록은 정상 완료로 취급하지 않는다.
    void Record(std::span<const std::uint8_t> bytes) {
        constexpr char hex[]="0123456789abcdef"; // 입력 순서 그대로 두 자리 16진수로 기록한다.
        file_<<++sequence_<<'\t'<<currentFrame<<'\t'<<currentPhase<<'\t'<<PeekObservedTimeCalls()<<'\t';
        for(const auto value:bytes) { file_<<hex[value>>4]<<hex[value&15]; } // 바이트를 변경하지 않고 읽는다.
        file_<<'\n';
    }
};
AllocationTable& Table() { static AllocationTable table; return table; } // 최초 호출부터 정상 종료까지 소유한다.
}
void SetObservedIncomeAllocationFrame(std::uint32_t frame,std::uint32_t phase) { const AllocationErrors errors; static_cast<void>(Table()); currentFrame=frame; currentPhase=phase; } // 첫 프레임부터 빈 관측을 열어 미설치와 호출 0을 구별한다.
void ReadObservedIncomeAllocation(std::span<std::uint8_t> bytes) {
    if(bytes.size()!=8) throw std::logic_error("수입 할당의 실제 크기는 8바이트여야 합니다");
    CurrentAllocationBytes(bytes); const AllocationErrors errors; Table().Record(bytes); // 원래 공급자를 정확히 한 번 호출한다.
}
}
