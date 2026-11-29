// 실제 LAN 전투의 불변 원문과 합의 seed/로컬 오류 중지를 한 수명으로 묶는다.
#pragma once
#include "client/ModLanAdmission.h"
#include "client/ModLanSnapshot.h"
#include <set>

namespace netstorm::client::modding { // Native RNG/Player/소켓을 소유하지 않는 확장 전투 상태다.
// 생성 후 shared owner가 있는 상태에서 Policy를 만들고 실제 World보다 먼저 반납한다.
class ModLanBattle final:public std::enable_shared_from_this<ModLanBattle> {
public:
    ModLanBattle(std::shared_ptr<const ModLanSnapshot> frozen,std::uint32_t battleId,bool host,std::optional<std::uint32_t> seed={},bool recovery=false); // 복구는 같은 최초 seed를 필수로 받는다.
    std::shared_ptr<const ModLanAdmissionPolicy> Policy(); // 빈 활성 구성은 기존 no-policy 게임 경로를 반환한다.
    void FreezeHostSeed(std::uint32_t seed); // 초기화가 끝난 Native RNG 상태를 복사하며 두 번째 변경은 거부한다.
    std::optional<std::uint32_t> Seed() const; // MOD 전용 합의값이며 게임 RNG에 다시 쓰지 않는다.
    bool Ready() const; // seed가 있고 outgoing 거부/종료가 없는 상태다.
    std::uint32_t BattleId() const; // 같은 원본 Zone과 입장이 확인할 식별자다.
    const std::shared_ptr<const ModLanSnapshot>& Frozen() const; // 다음 설치 설정과 별개인 고정 원문이다.
    void MarkFault(std::string_view id,std::string_view normalized); // 고정 원문과 일치한 로컬 VM 오류만 누적한다.
    void OnFaultChanged(std::function<void()> callback); // 같은 전투의 오류 추가를 같은 Session 저장 lease에 알린다.
    const std::set<std::string>& Faulted() const; // 복구 때 다시 실행하지 않을 로컬 ID 목록이다.
    std::vector<platform::modding::ModPackageResult> SessionPackages() const; // 선언은 유지하며 오류 중지한 VM만 실행에서 제외한다.
    std::optional<std::string> TakeFailure(); // 원격 접속 실패를 실제 callback 밖의 UI에 한 번만 넘긴다.
    platform::Json Diagnostics() const; // 합의/오류 값만 복사하고 파일/VM/Native RNG를 실행하지 않는다.
    void Dispose(); // 종료 뒤 입장/오류 콜백이 상태를 갱신하지 못하게 한다.
private:
    std::optional<ModLanOffer> Offer(bool incoming) const; // host/수신 client는 seed를 기다리고 최초 송신 client는 호스트에 먼저 접속한다.
    ModLanAdmissionRules Rules(bool incoming) const; // 알려진 송신 seed와 복구 seed는 정확 비교한다.
    void Accept(const ModLanOffer& offer); // 합의값이 이미 알려진 최초 seed를 바꾸지 못하게 한다.
    void Reject(bool incoming,std::string_view code,std::string_view id); // 개별 수신 거부는 기록하고 송신 실패만 현재 입장을 중단한다.
    std::shared_ptr<const ModLanSnapshot> frozen_; // 고정된 로컬 원문/신뢰 자료/구성이다.
    std::uint32_t battleId_; // 원본 Zone ID의 값 사본이다.
    bool host_,recovery_,disposed_=false,reported_=false; // 원래 역할·복구·반납·진단 전달 여부다.
    std::optional<std::uint32_t> seed_; //0도 유효한 최초32비트 상태다.
    std::set<std::string> faulted_; // 다음 설치/활성 목록과 독립인 로컬 오류 중지다.
    std::function<void()> faultChanged_; // 약한 lease를 사용하는 호스트 callback이며 guest에는 노출하지 않는다.
    bool accepted_=false; // 복구 VM은 저장 seed만으로 시작하지 않고 live peer 합의를 기다린다.
    std::string failure_; // 실제 송신 입장 실패의 고정 코드/id다.
};
} // namespace netstorm::client::modding
