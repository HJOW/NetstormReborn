// 게임 밀리초/프레임 전진과 다른 실제 CRT clock 호출을 순서/위치와 함께 보존한다.
#include "observed-crt-clock.h"
#include "platform/UserDataRoot.h"
#include <windows.h>
#include <cerrno>
#include <cstdlib>
#include <cstdio>
#include <fstream>
#include <limits>
#include <stdexcept>
namespace netstorm::client { // 현재 검사 프로세스의 장치만 소유한다.
std::uint64_t PeekObservedTimeCalls(); // 시각 기록의 이미 소비한 위치이며 새 조회가 아니다.
namespace { // 한 스레드 Client의 진단 파일/프레임 수명이다.
std::uint32_t currentFrame{},currentPhase{(std::numeric_limits<std::uint32_t>::max)()}; // 캡처 전의 미설치 phase를 구별한다.
class CrtErrors { // 기록 파일 IO가 실제 CRT/Win32 오류를 덮지 않게 한다.
    int crt_{errno};DWORD windows_{GetLastError()}; // 실제 clock 호출 직후의 원래 오류다.
public:
    ~CrtErrors(){errno=crt_;SetLastError(windows_);} // 예외 복귀에서도 원래 스레드 오류를 돌려준다.
};
class CrtClockTable { // 새 격리 TSV와 실제 호출 순서만 소유한다.
    std::ofstream file_;std::uint64_t sequence_{}; // 동일 프로세스의 순서이며 게임 시계를 전진시키지 않는다.
public:
    CrtClockTable(){
        const auto* isolated=std::getenv("NETSTORM_USER_DATA");if(!isolated||!*isolated)throw std::runtime_error("CRT 관측에는 사용자 데이터 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve();platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto path=user.Diagnostics()/L"lan-scene-crt-clock.tsv";if(std::filesystem::exists(path))throw std::runtime_error("기존 CRT 시각 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit);file_.open(path,std::ios::binary);file_<<"netstorm_crt_clock\t1\n";
    } // 기존 결과나 원본 경로에 쓰지 않는다.
    ~CrtClockTable(){try{file_<<"end\t"<<sequence_<<'\n';file_.close();}catch(...){std::fputs("CRT 관측 정상 마감 실패\n",stderr);}} // 비정상/부분 파일을 정상 자료와 구별한다.
    void Record(std::clock_t value){file_<<++sequence_<<'\t'<<currentFrame<<'\t'<<currentPhase<<'\t'<<PeekObservedTimeCalls()<<'\t'<<static_cast<std::int64_t>(value)<<'\n';} // 반환된 값과 실제 기존 경계만 읽는다.
};
CrtClockTable& Table(){static CrtClockTable table;return table;} // 실제 첫 CRT 호출부터 정상 종료까지 같은 owner다.
}
void SetObservedCrtClockFrame(std::uint32_t frame,std::uint32_t phase){currentFrame=frame;currentPhase=phase;} // GameClock을 호출하지 않는다.
std::clock_t ReadObservedCrtClock(){const auto value=std::clock();const CrtErrors errors;Table().Record(value);return value;} // 실제 호출은 정확히 한 번이다.
}
