// 실제 호스트의 값 사본/입력 단계에 동기 모드 수명과 공통 사건 순서를 연결한다.
#pragma once
#include "platform/ModRuntime.h"
#include <functional>
#include <memory>
#include <string>
#include <vector>

namespace netstorm::o { class PacketExecutionLedger; } // 실제 guest 진입 사실만 Client 수명에 누계한다.

namespace netstorm::client::modding { // 게임 객체 참조 대신 실제 호스트의 제한된 장치를 받는다.
// 실제 Client가 제공하는 장치다. 모드에는 이 함수/큐/시계 참조를 공개하지 않는다.
struct ModSessionHost {
    std::function<platform::Json()> snapshot; // 같은 경계의 실제 값 사본이다.
    std::function<std::uint32_t()> sessionSeed; // 최초 미션 seed의 사본이며 게임 난수를 소비하지 않는다.
    std::function<void()> beginInput; // 한 입력 단계의 실제 포인터 사본을 준비한다.
    std::function<platform::Json(const platform::Json&, std::uint64_t, const std::string&)> commit; // 원래 입력 직전 확정 결과다.
    std::function<void()> holdClock; // JS 처리 동안 게임 시계 한 깊이를 보유한다.
    std::function<void()> releaseClock; // 자기 시계 보유만 반납한다.
    std::function<void(const std::string&, const std::string&, const std::string&)> fault; // id/같은 실행 패키지 원문/오류를 관리 계층에 전달한다.
    std::shared_ptr<o::PacketExecutionLedger> execution; // runner End/Dispose와 별개인 선택 진입 장부다.
};
// 한 Client의 미션 전환·구독·결과/tick 순서와 다음 입력 예약을 소유한다.
class ModSessionRunner {
public:
    explicit ModSessionRunner(ModSessionHost host, bool forcedOff = false); // 오라클/고정 입력 검사는 저장/실행을 강제로 생략한다.
    ~ModSessionRunner(); // 종료 사건과 runtime을 실제 호스트 장치보다 먼저 반납한다.
    ModSessionRunner(const ModSessionRunner&) = delete; // 현재 미션 실행의 단독 소유권을 복제하지 않는다.
    ModSessionRunner& operator=(const ModSessionRunner&) = delete; // 활성 JS/구독 수명을 대입하지 않는다.
    void SetNextPackages(std::vector<platform::modding::ModPackageResult> packages, platform::modding::ModRuntimeSources sources); // 현재 미션은 유지하고 다음 미션 설정만 바꾼다.
    void SetSessionPackages(std::string sessionId,std::vector<platform::modding::ModPackageResult> packages,platform::modding::ModRuntimeSources sources); // 지정한 새 전투에만 고정 원문을 적용하고 다음 미션 설정은 보존한다.
    void AfterFrame(); // 실제 프레임 종료 경계에서 같은 사본으로 시작→결과→tick을 발행한다.
    void BeforeInput(); // 사람 입력 뒤·원래 Input 직전에만 예약을 확정한다.
    void End(std::string reason = "leave"); // 마지막 값 사본으로 종료하고 남은 요청/결과/VM을 반납한다.
    void Dispose(); // Reset All/앱 종료에서 늦은 오류 저장도 끊는다.
    std::size_t ActiveCount() const; // 현재 살아 있는 모드 수다.
    std::string SessionId() const; // 원문 SID와 무관한 현재 공개 세션 문자열이다.
    platform::Json SnapshotCopy() const; // 마지막 실행 경계의 값만 복사하며 게임/세션을 관측하지 않는다.
private:
    struct State; // 모드/미션/예약의 상세 소유 상태다.
    std::unique_ptr<State> state_; // JS 참조가 다른 호스트보다 먼저 반납되게 한다.
};
} // namespace netstorm::client::modding
