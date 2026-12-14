// 최초 SP malloc의 입력과 같은 저장소의 초기 물리를 검사 사본에서 보존한다.
#include "observed-sp-allocation.h"
#include "client/ClientSpGlobals.h"
#include "client/CurrentAllocationBytes.h"
#include "platform/UserDataRoot.h"
#include <windows.h>
#include <cerrno>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <stdexcept>
namespace netstorm::client { // 관측은 게임 제품의 장기 소유자와 별개다.
std::uint64_t PeekObservedTimeCalls(); // 이미 소비한 시각 위치만 읽는다.
namespace { // 현재 프로세스의 기록 파일만 보관한다.
class AllocationErrors { // 관측 IO가 기존 오류 상태를 덮지 못하도록 보존한다.
    int crt_{errno}; DWORD windows_{GetLastError()}; // 실제 할당 직후 스레드의 오류 상태다.
public:
    ~AllocationErrors() { errno=crt_; SetLastError(windows_); } // 예외가 나도 같은 오류 상태를 돌려준다.
};
class AllocationTable { // 격리된 새 파일과 할당 순번을 소유한다.
    std::ofstream file_; std::uint32_t sequence_{}; bool initial_{}; // 입력과 초기 물리는 따로 기록한다.
public:
    AllocationTable() {
        const auto* isolated=std::getenv("NETSTORM_USER_DATA"); if(!isolated||!*isolated) throw std::runtime_error("SP 할당 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve(); platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto path=user.Diagnostics()/L"lan-scene-sp-allocation.tsv"; if(std::filesystem::exists(path)) throw std::runtime_error("기존 SP 할당 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit); file_.open(path,std::ios::binary); file_<<"netstorm_sp_allocation\t1\n";
    } // 실제 사용자 디렉터리와 이전 결과는 건드리지 않는다.
    ~AllocationTable() { try { file_<<"end\t"<<sequence_<<'\t'<<initial_<<'\n'; file_.close(); } catch(...) { std::fputs("SP 할당 관측 정상 마감 실패\n",stderr); } } // 부분 파일은 정상 결과로 취급하지 않는다.
    void Record(std::span<const std::uint8_t> bytes) {
        if(sequence_>=32||initial_) throw std::logic_error("최초 SP 할당 횟수 오류");
        constexpr char hex[]="0123456789abcdef"; // 바이트 순서를 바꾸지 않는 16진 문자다.
        file_<<"allocation\t"<<sequence_++<<'\t'<<PeekObservedTimeCalls()<<'\t';
        for(const auto value:bytes) file_<<hex[value>>4]<<hex[value&15]; // 반환된 실제 바이트만 읽는다.
        file_<<'\n';
    }
    void Initial(const ClientSpGlobals& globals) {
        if(sequence_!=32||initial_) throw std::logic_error("SP 초기 물리 관측 순서 오류");
        const auto& store=globals.Store(); const auto& random=*globals.RandomGlobals(); // 현재 같은 Client 소유자를 빌린다.
        file_<<"initial\t"<<PeekObservedTimeCalls()<<'\t'<<store.Initialized()<<'\t'<<store.Offset()<<'\t'<<store.TrackingOffsetCurrent()<<'\t'<<(store.FirstPoolCurrent()!=nullptr)<<'\t'<<random.Game().State()<<'\t'<<random.CrtState()<<'\t'<<random.GameMode()<<'\n';
        file_<<"permutation"; for(const auto value:store.Permutation()) file_<<'\t'<<value; file_<<'\n'; // 기존 순열의 실제 값을 읽는다.
        file_<<"pools"; for(const auto value:store.Pools()) file_<<'\t'<<value; file_<<'\n'; // Get을 부르거나 난수를 소비하지 않는다.
        initial_=true;
    }
};
AllocationTable& Table() { static AllocationTable table; return table; } // 한 실행의 최초 할당부터 정상 종료까지 유지한다.
}
void ReadObservedSpAllocation(std::span<std::uint8_t> bytes) {
    if(bytes.size()!=36) throw std::logic_error("SP 할당 크기 오류");
    CurrentAllocationBytes(bytes); const AllocationErrors errors; Table().Record(bytes); // 원래 공급자를 정확히 한 번만 실행한다.
}
void RecordObservedSpInitial(const ClientSpGlobals& globals) { const AllocationErrors errors; Table().Initial(globals); } // 초기화의 반환 직후 같은 물리만 읽는다.
}
