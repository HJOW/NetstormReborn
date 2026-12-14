// 제목 뒤 또는 선택 프레임의 소수 시각 호출만 실제 스택과 함께 원인 판정에 남긴다.
#include "observed-title-callers.h"
#include "platform/UserDataRoot.h"
#include <windows.h>
#include <array>
#include <cstdlib>
#include <cstdio>
#include <fstream>
#include <stdexcept>

namespace netstorm::client { // 이 프로세스가 실제로 실행한 시각 조회의 읽기 관측만 소유한다.
namespace { // 한 프로세스의 진단 파일을 제품의 장기 소유권과 분리한다.
class TitleCallers { // 새 격리 파일·최초 종료/관측 단계·실제 출력 수를 관리한다.
    std::ofstream file_;bool active_{},finished_{},due_{};std::uint32_t calls_{},target_{},limit_{}; // 진단 수명·실제 기한 선택과 명시 접두 호출 수다. limit0은 기존 전체 구간/128건 가드다.
    std::uint64_t frame_{}; // 선택한 실제 프레임 번호이며0은 해당 Native의 첫 프레임이다. 게임 프레임을 전진시키지 않는다.
    std::uint32_t phase_{2}; // 기본2→1 입력 뒤 관측이며 명시0은 같은 프레임의 Capture 뒤→입력 직전2를 관측한다.
public:
    // 생성만으로 파일은 열지 않고 첫 실제 타이틀 종료까지 기다린다.
    TitleCallers() {
        if(const auto* value=std::getenv("NETSTORM_CALLERS_STATE")) {
            char* end{};const auto number=std::strtoul(value,&end,10);
            if(!*value||*end||number<1||number>43)throw std::runtime_error("호출자 관측 Native 상태는1..43 정수여야 합니다");
            target_=static_cast<std::uint32_t>(number);
        }
        if(const auto* value=std::getenv("NETSTORM_CALLERS_FRAME")) {
            char* end{};const auto number=std::strtoull(value,&end,10);
            if(!target_||!*value||*end||*value=='-'||number<1)throw std::runtime_error("호출자 관측 FRAME에는 선택 Native 상태와 양의 프레임이 필요합니다");
            frame_=number;
        }
        if(const auto* value=std::getenv("NETSTORM_CALLERS_LIMIT")) {
            char* end{};const auto number=std::strtoul(value,&end,10);
            if(!target_||!*value||*end||number<1||number>128)throw std::runtime_error("호출자 접두 관측 LIMIT에는 선택 Native 상태와1..128 정수가 필요합니다");
            limit_=static_cast<std::uint32_t>(number);
        }
        if(const auto* value=std::getenv("NETSTORM_CALLERS_PHASE")) {
            if(!target_||!frame_||(value[0]!='0'&&value[0]!='2')||value[1]!='\0')throw std::runtime_error("호출자 PHASE에는 선택 STATE/FRAME과0 또는2가 필요합니다");
            phase_=static_cast<std::uint32_t>(value[0]-'0');
        }
        if(const auto* value=std::getenv("NETSTORM_CALLERS_DUE")) {
            if(value[0]!='1'||value[1]!='\0'||target_!=14||phase_!=2)throw std::runtime_error("기한 호출자 선택은 STATE14·PHASE2·값1이 필요합니다");
            due_=true; // 선택 시 FRAME은 정확한 프레임이 아닌 최소 프레임이다.
        }
    }
    // 미완료 프로세스 종료를 정상 관측 마감으로 바꾸지 않는다.
    ~TitleCallers() { try { if(file_.is_open())file_.close(); } catch (...) { std::fputs("제목 호출자 파일 반납 실패\n",stderr); } }
    // 재생한 Intro나 같은 파일을 덮지 않고 최초 실제 제목의 꼬리만 연다.
    void Begin() { if(!target_)Open(); }
    // 제목은 첫2에서 닫는다. 선택 Native는 지정 프레임 또는 두 기한 도달의 첫2→1과 명시0→2만 관측한다.
    void Boundary(std::uint32_t state,std::uint32_t phase,std::uint64_t frame,bool deadlinesDue) {
        if(!target_) { if(phase==2)End();return; }
        const bool selectedFrame=!frame_||(due_ ? frame>=frame_ : frame_==frame); // 기존 선택은 정확 일치로 유지한다.
        if(phase==phase_&&state==target_&&selectedFrame&&(!due_||deadlinesDue))Open();
        else if(phase==(phase_==0?2U:1U))End();
    }
    // 기존 호환 파일 형식을 유지한다. 선택 지점은 실행 인수와 별도 프레임 표로 식별한다.
    void Open() {
        if(active_||finished_)return;
        const auto* isolated=std::getenv("NETSTORM_USER_DATA");if(!isolated||!*isolated)throw std::runtime_error("제목 호출자 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve();platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto path=user.Diagnostics()/L"lan-title-callers.tsv";if(std::filesystem::exists(path))throw std::runtime_error("이전 제목 호출자는 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit);file_.open(path,std::ios::binary);file_<<"netstorm_title_callers\t1\n";active_=true;
    }
    // 실제 입력 직전에서만 정상 종료 표지를 남기며 새 시각을 조회하지 않는다.
    void End() { if(!active_)return;file_<<"end\t"<<calls_<<'\n';file_.flush();active_=false;finished_=true; }
    // ASLR과 독립적인 실행 이미지 상대 주소로 호출 스택을 보존한다. 게임 값을 쓰거나 추가 시각을 읽지 않는다.
    void Record(std::uint32_t kind,std::uint32_t value,std::uint64_t offset) {
        if(!active_)return;if(calls_>=128)throw std::runtime_error("제목 후반 호출자 관측128건 초과");
        std::array<void*,12> frames{};const auto count=CaptureStackBackTrace(1,static_cast<DWORD>(frames.size()),frames.data(),nullptr);
        const auto base=reinterpret_cast<std::uintptr_t>(GetModuleHandleW(nullptr));file_<<++calls_<<'\t'<<offset<<'\t'<<kind<<'\t'<<value;
        for(std::size_t index=0;index<count;++index) { // 관측된 스택의 실제 주소만 순서대로 쓴다.
            const auto address=reinterpret_cast<std::uintptr_t>(frames[index]);file_<<'\t'<<std::hex<<(address-base)<<std::dec;
        }
        file_<<'\n';
        if(limit_&&calls_==limit_)End(); // 명시한 접두만 닫는다. 전체 시각/프레임 기록과 게임은 계속 정상 진행한다.
    }
};
TitleCallers& Callers() { static TitleCallers callers;return callers; } // 같은 한스레드 Client의 첫 타이틀만 관측한다.
}
void BeginObservedTitleCallers() { Callers().Begin(); } // 실제 원문 정상 반환 위치에서만 호출한다.
void EndObservedTitleCallers() { Callers().End(); } // 같은 주루프의 실제 BeforeInput 위치다.
void ObserveClientCallersBoundary(std::uint32_t state,std::uint32_t phase,std::uint64_t frame,bool deadlinesDue) { Callers().Boundary(state,phase,frame,deadlinesDue); } // 추가 시각/난수 조회 없이 실제 상태/프레임 경계만 전달한다.
void RecordObservedTitleCaller(std::uint32_t kind,std::uint32_t value,std::uint64_t offset) { Callers().Record(kind,value,offset); } // 기록기의 반환값을 재조회하지 않는다.
}
