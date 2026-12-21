// Client별 저장소/검증 사본을 실제 Native reader와 일반 전투 요청 사이에서 소유한다.
#pragma once
#include "client/LanRecoveryStore.h"
#include "client/ClientModManager.h"
#include "client/ModLanBattle.h"
#include "client/SavedStateFileRead.h" // 복구 안내와 실제 Native 반영의 목적을 같은 reader 경계에 전달한다.

namespace netstorm::client { // 현재 설치 목록을 복구 구성으로 대체하지 않는 호스트 경계다.
class Client; // 실제 Native 물리/사용자 경로/강제 비활성 정책의 소유자다.
// 생성은 파일/JS를 읽지 않고 활성 복구를 선택한 순간에만 신뢰 자료를 로드한다.
class ClientLanRecovery {
public:
    using Loader=std::function<modding::ClientModSources()>; // EXE 옆 신뢰 자료만 공급하며 검사에서는 호출 여부를 관측한다.
    explicit ClientLanRecovery(Client& client,Loader loader=modding::LoadClientModSources); // 사용자 경로 없는/CD 실행은 원래 reader를 유지한다.
    std::shared_ptr<LanRecoverySession> NewSession(); // 일반 writer lease를 만들며 실제 전투가 준비 전에 고정 공급자를 추가한다.
    std::int32_t ReadSaved(const std::shared_ptr<modding::ModLanBattle>& expected={},std::uint32_t expectedBattleId=0,std::shared_ptr<const LanBattleRoutes> expectedRoutes={},SavedStateReadPurpose purpose=SavedStateReadPurpose::Apply); // 빈 MOD도 현재 전투 ID/광고 경로를 대조한 뒤 같은 reader에 반영/조회 목적을 전달한다.
    std::int32_t InspectSaved(); // 안내용 검증/저장시각 조회이며 Player/Core/이름/복구 번호는 실제 Client에 반영하지 않는다.
    const std::optional<LanRecoveryCapsule>& Prepared()const; // 같은 ReadSaved의 검증 값이며 caller가 요청에 복사한 뒤 ClearPrepared한다.
    bool Rejected()const; // 원본의 단순 reader0과 별개인 명시 차단 상태다.
    bool Absent()const; // 기존 ID 복구가 없는 Native 입력을 재사용하지 않게 한다.
    void Reject(std::string reason); // 소켓/Native 인수 전 거절하며 로그와 순수 진단을 남긴다.
    void ClearPrepared(); // 다음 미션/읽기에 옛 전투를 재사용하지 않는다.
    std::optional<std::string> TakeFailure(); // callback 밖 UI에서 한 번만 오류를 소비한다.
    platform::Json Diagnostics()const; // I/O/VM/시계 없는 마지막 검증/저장 진단 사본이다.
    void Dispose(); // Reset All/종료 이후 callback/검증 사본을 반납한다.
private:
    Client& client_; // 모든 Native 읽기보다 오래 살아야 한다.
    Loader loader_; // 사용자 capsule의 JS로 대신하지 않는 신뢰 로더다.
    std::shared_ptr<LanRecoveryStore> store_; // 같은 Client의 짧은 World들이 Native 게시 세대를 공유한다.
    std::optional<LanRecoveryCapsule> prepared_; // 현재 설치/활성/삭제와 독립인 검증 복구 값이다.
    LanRecoveryReadKind kind_=LanRecoveryReadKind::Absent; // 마지막 읽기의 실제 분류다.
    bool rejected_=false,reported_=false,disposed_=false; // 차단/오류 UI 소비/최종 반납 상태다.
    std::string failure_; // 로그/개발용 보고의 정확한 실패 원인이다.
};
std::string LanRecoveryFailureBody(std::uint32_t language); // 제품 UI에는 기술 상세 대신 여섯 언어 복구 실패 안내를 표시한다.
} // namespace netstorm::client
