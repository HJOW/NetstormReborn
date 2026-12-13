// 결과 State가 아닌 실제 malloc 입력을 복사 직후/초기화 전에 보존한다.
#include "observed-state-allocation.h"
#include "client/CurrentAllocationBytes.h"
#include "platform/UserDataRoot.h"
#include <windows.h>
#include <cerrno>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <limits>
#include <stdexcept>
namespace netstorm::client { // 같은 검사 프로세스의 장치만 소유한다.
std::uint64_t PeekObservedTimeCalls(); // 기존 게임 시각의 소비 위치이며 조회를 추가하지 않는다.
namespace { // 실제 입력과 기록 파일의 수명을 이 번역 단위에 한정한다.
std::uint32_t currentFrame{},currentPhase{(std::numeric_limits<std::uint32_t>::max)()}; // 첫 캡처 전의 미설치 위치다.
class AllocationErrors { // 기록 IO가 실제 할당 직후의 오류 상태를 덮지 않게 한다.
    int crt_{errno};DWORD windows_{GetLastError()}; // 호출 직후의 같은 스레드 오류다.
public:
    ~AllocationErrors(){errno=crt_;SetLastError(windows_);} // 예외 복귀에도 원래 오류를 돌려준다.
};
class AllocationTable { // 새 격리 파일과 실제 호출 순번만 소유한다.
    std::ofstream file_;std::uint64_t sequence_{}; // 게임/할당 결과와 독립된 기록 장부다.
public:
    AllocationTable(){
        const auto* isolated=std::getenv("NETSTORM_USER_DATA");if(!isolated||!*isolated)throw std::runtime_error("State 할당 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve();platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto path=user.Diagnostics()/L"lan-scene-state-allocation.tsv";if(std::filesystem::exists(path))throw std::runtime_error("기존 State 할당 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit);file_.open(path,std::ios::binary);file_<<"netstorm_state_allocation\t1\n";
    } // 실제 사용자 경로나 기존 관측에는 쓰지 않는다.
    ~AllocationTable(){try{file_<<"end\t"<<sequence_<<'\n';file_.close();}catch(...){std::fputs("State 할당 관측 정상 마감 실패\n",stderr);}} // 부분 파일을 정상 자료로 간주하지 않는다.
    void Record(std::span<const std::uint8_t> bytes,std::uint32_t site,std::uint32_t slot){
        constexpr char hex[]="0123456789abcdef"; // 원래 BYTE를 숫자 변환 없이 두 문자로 보존한다.
        file_<<++sequence_<<'\t'<<currentFrame<<'\t'<<currentPhase<<'\t'<<PeekObservedTimeCalls()<<'\t'<<site<<'\t'<<slot<<'\t'<<bytes.size()<<'\t';
        for(const auto value:bytes){file_<<hex[value>>4]<<hex[value&15];} // 입력을 쓰거나 해석하지 않고 원래 순서만 읽는다.
        file_<<'\n';
    } // 초기화된 State나 전송 결과를 입력으로 재사용하지 않는다.
};
AllocationTable& Table(){static AllocationTable table;return table;} // 첫 실제 입력부터 정상 종료까지 같은 기록 owner다.
}
void SetObservedStateAllocationFrame(std::uint32_t frame,std::uint32_t phase){currentFrame=frame;currentPhase=phase;} // 게임 시계/프레임을 변경하지 않는다.
void ReadObservedStateAllocation(std::span<std::uint8_t> bytes,std::uint32_t site,std::uint32_t slot){
    if(bytes.size()!=28||site>1||(site==0&&slot>=9)||(site==1&&slot!=0xffffffffU))throw std::logic_error("State 할당 관측의 실제 호출 계약 불일치");
    CurrentAllocationBytes(bytes);const AllocationErrors errors;Table().Record(bytes,site,slot); // 원래 현재 할당 입력 공급은 정확히 한 번이다.
}
}
