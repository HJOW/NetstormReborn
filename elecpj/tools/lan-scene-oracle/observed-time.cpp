// 검사 실행본에서 원래 OS 시각 반환값과 프레임 경계만 기록한다. 시계/시드/게임 결과는 바꾸지 않는다.
#include "client/ClientTimeSource.h"
#include "platform/UserDataRoot.h"
#include <array>
#include <cstdlib>
#include <cstdio>
#include <fstream>
#include <limits>
#include <stdexcept>
#ifdef LAN_SCENE_TITLE_CALLERS
#include "observed-title-callers.h" // 선택한 검사 빌드만 첫 제목의 후반 호출자를 읽는다.
#endif

namespace netstorm::client { // 원래 제품 함수는 검사 빌드 사본에서 이름만 달리 링크한다.
std::uint32_t ObservedRealClientMilliseconds(); // 원래 OS/고정 시각 몸체를 그대로 실행한다.
std::int32_t ObservedRealClientUnixSeconds(); // 원래 time32 검증을 그대로 실행한다.
void ObservedRealAdvanceFixedClientTime(); // 원래 프레임 경계 효과를 그대로 실행한다.
namespace { // 이 프로세스의 순서 있는 관측 파일과 압축 중인 한 레코드만 소유한다.
class TimeTape {
    std::ofstream file_; // 격리된 Diagnostics에만 쓰는 바이너리 출력이다.
    std::uint8_t firstKind_{}, secondKind_{}, pendingKind_{}; // 연속 두 호출과 아직 짝이 없는 호출의 종류다(1=밀리초·2=유닉스초·3=전진).
    std::uint32_t firstValue_{}, secondValue_{}, pendingValue_{}, count_{}; // 순서가 같은 두 호출 묶음의 값·반복 횟수다.
    std::uint64_t calls_{}; // 압축 여부와 무관한 전체 실제 호출 수이며 프레임 관측이 같은 위치를 읽는다.
    // 반복 중인 두 호출을14BYTE로 기록해 시작 화면 바쁜 대기의3/1 교대를 손실 없이 압축한다.
    void Flush() {
        if (!count_) return;
        std::array<char,14> bytes{};bytes[0]=static_cast<char>(firstKind_);bytes[5]=static_cast<char>(secondKind_);
        for (std::size_t index=0;index<4;++index) { // 두 반환값과 묶음 반복 DWORD의 모든 바이트를 보존한다.
            bytes[index+1]=static_cast<char>(firstValue_>>(index*8));bytes[index+6]=static_cast<char>(secondValue_>>(index*8));bytes[index+10]=static_cast<char>(count_>>(index*8));
        }
        file_.write(bytes.data(),bytes.size());count_=0;
    }
public:
    // 실제 사용자 폴더의 우연한 사용과 이전 관측 덮어쓰기를 먼저 거부한다.
    TimeTape() {
        const auto* isolated=std::getenv("NETSTORM_USER_DATA"); // 수집기가 지정한 격리 경로가 필수다.
        if (!isolated || !*isolated) throw std::runtime_error("시각 관측에는 NETSTORM_USER_DATA 격리가 필요합니다");
        const auto user=platform::UserDataRoot::Resolve(); // 제품과 같은 OS 경로 해석만 빌린다.
        platform::UserDataRoot::EnsureDirectory(user.Diagnostics());
        const auto output=user.Diagnostics()/L"lan-scene-time.dat"; // 이 실행만 소유하는 고정 이름이다.
        if (std::filesystem::exists(output)) throw std::runtime_error("이전 시각 관측은 덮어쓰지 않습니다");
        file_.exceptions(std::ios::badbit|std::ios::failbit);file_.open(output,std::ios::binary);
        file_.write("NSTIME02",8);
    }
    // 정상 종료에서 마지막 반복 구간을 반납하고 기록 실패는 stderr에 남긴다.
    ~TimeTape() { try { Flush();if (pendingKind_) { firstKind_=pendingKind_;firstValue_=pendingValue_;secondKind_=0;secondValue_=0;count_=1;Flush(); }std::array<char,14> end{};end[0]=127;file_.write(end.data(),end.size());file_.close(); } catch (...) { std::fputs("LAN 시각 관측 파일 마감 실패\n",stderr); } }
    // 인접한 같은 두 호출 묶음만 합친다. 호출·반복 횟수·프레임 사이 순서는 모두 보존한다.
    void Record(std::uint8_t kind,std::uint32_t value) {
        ++calls_;
        if (!pendingKind_) { pendingKind_=kind;pendingValue_=value;return; }
        if (count_ && (firstKind_!=pendingKind_ || firstValue_!=pendingValue_ || secondKind_!=kind || secondValue_!=value || count_==(std::numeric_limits<std::uint32_t>::max)())) Flush();
        firstKind_=pendingKind_;firstValue_=pendingValue_;secondKind_=kind;secondValue_=value;++count_;pendingKind_=0;
    }
    // 프레임 표가 현재 시각 기록 위치를 연결할 때 읽으며 시각/난수를 소비하지 않는다.
    std::uint64_t Calls() const { return calls_; }
};
// 같은 한스레드 Client의 최초 호출부터 종료까지 단일 관측 순서를 유지한다.
TimeTape& Tape() { static TimeTape tape;return tape; }
}
// 원래 함수가 한 번 반환한 결과만 기록하며 다시 OS 시계를 조회하지 않는다.
std::uint32_t ClientMilliseconds() { const auto value=ObservedRealClientMilliseconds();Tape().Record(1,value);
#ifdef LAN_SCENE_TITLE_CALLERS
    RecordObservedTitleCaller(1,value,Tape().Calls()); // 같은 반환값·관측 위치의 스택만 추가로 읽는다.
#endif
    return value; }
// 오류는 원래 몸체에서 그대로 전파하고 유효한 time32 반환만 기록한다.
std::int32_t ClientUnixSeconds() { const auto value=ObservedRealClientUnixSeconds();Tape().Record(2,static_cast<std::uint32_t>(value));
#ifdef LAN_SCENE_TITLE_CALLERS
    RecordObservedTitleCaller(2,static_cast<std::uint32_t>(value),Tape().Calls()); // 재시드 조회도 실제 선택된 경우에만 읽는다.
#endif
    return value; }
// 꺼진 고정 시각의 no-op도 실제 프레임 경계로 기록하고 가상 시각 전진을 추가하지 않는다.
void AdvanceFixedClientTime() { ObservedRealAdvanceFixedClientTime();Tape().Record(3,0);
#ifdef LAN_SCENE_TITLE_CALLERS
    RecordObservedTitleCaller(3,0,Tape().Calls()); // 메시지 펌프의 no-op도 실제 호출자로 구별한다.
#endif
}
// 선택된 실제 프레임 경계를4번 사건으로 기록하고 같은 위치를 별도 프레임 표에 제공한다.
std::uint64_t RecordObservedFrameBoundary(std::uint32_t phase) { Tape().Record(4,phase);return Tape().Calls(); }
// 소켓 관측은 이미 소비한 기록 위치만 읽고 새 시각/경계 사건을 만들지 않는다.
std::uint64_t PeekObservedTimeCalls() { return Tape().Calls(); }
}
