// 실제 Client의 단일 플레이 미션을 공통 모드 값/입력/시계 경계에 연결한다.
#pragma once
#include "client/ModInputBoundary.h"
#include "client/ModSessionRunner.h"
#include "client/ModGameClock.h"
#include <functional>
#include <memory>
#include <map>
#include <string>

namespace netstorm::client { // 실제 게임 장치를 공개 API 밖에서만 빌린다.
class Client; // 시계/화면/원래 입력 큐의 현재 소유자다.
class GameWorld; // 조회할 미션의 실제 월드이며 컨트롤러는 약하게만 보유한다.
namespace modding { // 신뢰된 호스트가 모드 VM과 게임 장치 사이를 중개한다.
class ModLanBattle; // 현재 LAN의 고정 원문/합의 seed만 공유하며 World를 소유하지 않는다.
// 같은 UberGump의 현재 월드와 UI 관문을 한 번에 복사한다.
struct ClientModView {
    std::weak_ptr<GameWorld> world; // 실제 Session보다 오래 살지 않는 약한 참조다.
    std::string mission; // 현재 Guide의 이름 사본이다.
    bool active = false; // 편집/메타/미션 없는 화면은 닫는다.
    bool inputBlocked = true; // 실제 팝업/캡처/메뉴/채팅/IME 관문이다.
    std::shared_ptr<ModLanBattle> lan; // LAN이면 다음 설치 설정 대신 이 전투의 고정 사본을 사용한다.
};
// 한 Client의 실제 프레임 경계와 미션별 모드 실행기를 소유한다.
class ClientMods {
public:
    ClientMods(Client& client, std::function<ClientModView()> view); // 같은 소유자의 실제 조회 장치를 받는다.
    ~ClientMods(); // World/UI/시계보다 먼저 명시 종료한다.
    void SetNextPackages(std::vector<platform::modding::ModPackageResult> packages, platform::modding::ModRuntimeSources sources); // 검증한 다음 미션 설정만 전달한다.
    platform::Json Snapshot(); // 현재 공개 값 사본이며 게임 상태/난수를 바꾸지 않는다.
    void BeforeInput(); // 사람 입력 뒤 원래 Input 직전에 예약을 확정한다.
    void AfterFrame(); // 같은 실제 프레임 사본에서 사건을 발행한다.
    void End(std::string reason = "leave"); // 마지막 사본으로 종료하고 같은 옛 World의 재시작을 막는다.
    void Dispose(); // Reset All/앱 종료는 늦은 오류 저장까지 끊는다.
    ModSessionRunner& Runner(); // 신뢰된 관리 계층의 수명/진단 장치다.
    bool ForcedOff() const; // 오라클/고정 입력 검사에서 저장/실행을 생략할 기준이다.
    platform::Json Diagnostics() const; // 마지막 사본/실행 개수만 읽고 Snapshot의 새 관측을 시작하지 않는다.
    std::function<void(const std::string&, const std::string&, const std::string&)> fault; // 관리자가 같은 실행 패키지의 오류만 저장한다.
private:
    Client& client_; // 모든 콜백보다 오래 사는 실제 장치 소유자다.
    std::function<ClientModView()> view_; // UberGump의 현재 월드/UI를 조회한다.
    std::weak_ptr<GameWorld> observedWorld_; // 주소 재사용과 무관한 실제 공유 소유권 식별자다.
    std::weak_ptr<GameWorld> retiredWorld_; // 종료한 옛 월드는 반납될 때까지 다시 시작하지 않는다.
    std::uint64_t serial_ = 0; // 원문 SID를 노출하지 않는 세션 번호다.
    std::string sessionId_; // 현재 관측 월드의 공개 식별자다.
    std::map<std::string,std::weak_ptr<ModLanBattle>> sessionBattles_; // 이전 sessionEnd 오류를 새 전투의 오류로 잘못 기록하지 않는다.
    std::uint32_t seed_ = 0; // 접속 완료 때의 FortCoreSeed 사본이며 RNG 호출이 아니다.
    ModGameClock clock_; // Native 시간 보정의 역행을 MOD 사건/입력 사본에 전파하지 않는다.
    ModPointer pointer_; // 같은 입력 단계의 마지막 성공 좌표다.
    bool forcedOff_ = false; // 고정/오라클 모드의 강제 비활성 값이다.
    bool disposed_ = false; // 종료 뒤 실제 장치를 다시 조회하지 않는다.
    std::unique_ptr<ModSessionRunner> runner_; // 실제 장치를 빌리는 실행기를 마지막에 생성한다.
};
} // namespace modding
} // namespace netstorm::client
