// 원본 TCP 프레임/type1 앞에서만 동작하는 유계 MOD 입장 합의다.
#pragma once
#include "platform/ModLanConfig.h"
#include <functional>
#include <optional>

namespace netstorm::client::modding { // 게스트에게 공개하지 않는 전송 제어 장치다.
inline constexpr std::uint64_t kModAdmissionTimeout = 15000; // 게임 정지 시계와 별개인 실제 네트워크 대기 상한(ms)이다.
// 전투별로 고정한 선언과 호스트의 실제 초기 seed다.
struct ModLanOffer {
    platform::modding::ModLanConfig config; // 검증한 활성 모드 구성이다.
    std::uint32_t battleId = 0; // 같은 전투/복구의 식별자다.
    std::uint32_t seed = 0; // 모드 RNG에 전달할 최초 전투 seed의 사본이다.
};
// 로컬 새 접속과 기존 ID 복구의 비교 조건이다.
struct ModLanAdmissionRules {
    bool verifyBattle = true; // 로비/복구가 알고 있는 전투를 정확히 비교한다.
    bool verifySeed = false; // 복구는 보존한 seed까지 일치해야 한다.
    bool sendEmptyProfile = false; // 확장 상대를 아는 경우 빈 구성도 명시 합의한다.
};
// 소켓이 생성될 때 고정하여 World hook 교체 후에도 입장 수명을 유지한다.
struct ModLanAdmissionPolicy {
    std::function<std::optional<ModLanOffer>(bool)> offer; // incoming 여부에 따라 초기화/호스트 seed 합의를 기다린다.
    ModLanAdmissionRules rules; // 새 소켓에 적용할 복구/호환 조건이다.
    std::function<ModLanAdmissionRules(bool)> rulesFor; // 선택 장치는 offer가 준비된 같은 경계의 역할/seed 조건을 고정한다.
    std::function<void(bool, const ModLanOffer&)> accepted; // incoming 여부와 합의한 seed/구성의 값 사본이다.
    std::function<void(bool,std::string_view, std::string_view)> rejected; // incoming 여부와 고정 원인 코드/검증한 id만 보고한다.
    std::function<std::uint64_t()> milliseconds; // 기본은 GetTickCount64이며 검사는 별도 단조 시계를 공급한다.
};
// 부분 송수신을 소유하지만 실제 socket이나 원본 분배기는 호출하지 않는다.
class ModLanAdmission {
public:
    ModLanAdmission(bool incoming, ModLanOffer local, ModLanAdmissionRules rules, std::uint64_t started); // 유효 로컬 구성만 받아 첫 제어 프레임을 준비한다.
    std::span<const std::uint8_t> Outgoing() const; // OS가 아직 받지 않은 제어 접두어다.
    void Sent(std::size_t count); // 실제 양수 send 결과만 소비하고 다음 phase로 간다.
    std::size_t Wanted() const; // 다음 제어 필드까지 필요한 바이트 수이며 할당 상한을 유지한다.
    void Received(std::span<const std::uint8_t> bytes); // Wanted 이하의 실제 recv 바이트를 처리한다.
    void Tick(std::uint64_t now); // 실제 대기 상한을 넘으면 합의를 실패로 닫는다.
    bool Ready() const; // 수락/확인을 끝냈거나 빈 구성의 원래 연결을 확인했다.
    bool Failed() const; // 거부 프레임 송신까지 끝난 실패다.
    const platform::modding::ModLanMismatch& Failure() const; // 사용자 문자열을 그대로 전달하지 않는 고정 진단이다.
    const ModLanOffer& Accepted() const; // 합의한 최초 seed/구성이다. Ready 뒤에만 읽는다.
    std::vector<std::uint8_t> TakeNativePrefix(); // 빈 구성의 기존 연결에서 이미 읽은 원본2B를 한 번 돌려준다.
private:
    enum class Phase { Probe, Hello, SendHello, Welcome, SendWelcome, Confirm, SendConfirm, Rejecting, Ready, Failed }; // 전송/수신/확인 상태를 분리한다.
    void Frame(std::uint32_t kind, std::span<const std::uint8_t> payload, Phase sending); // 16B 제어 헤더와 제한 payload를 만든다.
    void Process(); // 완성한 제어 프레임 하나만 검증/분배한다.
    void Reject(std::string code, std::string id = {}); // incoming은 제한 거부 응답을 보낸 뒤 실패한다.
    bool incoming_; // accepted 소켓은 요청을 받고 outgoing은 먼저 요청한다.
    ModLanOffer local_, accepted_; // 현재 전투의 값 사본이며 외부 Player span을 빌리지 않는다.
    ModLanAdmissionRules rules_; // 새/복구 조건을 현재 합의 내내 유지한다.
    std::uint64_t started_; // 실제 단조 ms 시작점이다.
    Phase phase_; // 원본 패킷 처리 전에 완료해야 할 상태다.
    std::vector<std::uint8_t> input_, output_, native_; // 제한된 제어 수신/미송신/기존 프레임 접두어다.
    std::size_t sent_ = 0; // output에서 실제 OS가 받은 접두 길이다.
    platform::modding::ModLanMismatch failure_; // 한 번 확정한 실패 원인이다.
};
} // namespace netstorm::client::modding
