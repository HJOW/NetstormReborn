// Options의 모드 관리와 다음 미션 설정을 연결하며 현재 미션의 VM은 바꾸지 않는다.
#pragma once
#include "platform/ModStore.h"
#include "platform/ModRuntime.h"
#include "client/ModLanSnapshot.h"
#include <functional>

namespace netstorm::client { // 실제 Client와 별도로 검사할 수 있는 관리 화면 경계다.
class Client; // 실제 창/언어/검사 모드를 제공하는 소유자다.
namespace modding { // 사용자 파일과 신뢰 실행 자료를 구별한다.
// 배포 위치에서만 읽은 검증/실행 모듈 사본이다.
struct ClientModSources {
    platform::modding::ModValidationSources validation; // 사용자 entry를 평가하지 않는 선언 검증 자료다.
    platform::modding::ModRuntimeSources runtime; // 미션 시작 때만 사용하는 API/수학 자료다.
};
bool ModManagementAllowed(const Client& client); // 고정 입력/오라클/CD/사용자 루트 없는 실행은 저장소도 열지 않는다.
ClientModSources LoadClientModSources(); // EXE 옆 배포 자료 또는 명시 개발 배치만 읽는다.
std::optional<std::filesystem::path> PickClientModFile(Client& client); // 취소와 오류를 구별하는 실제 Windows 파일 선택기다.
std::string ModManagementLabel(std::uint32_t language); // 여섯 언어 Options에서 같은 관리 항목을 표시한다.
std::string ModManagementUnavailableBody(std::uint32_t language); // 신뢰 배포 자료가 없을 때도 닫을 수 있는 번역 오류 화면이다.
std::string ModResetNotice(std::uint32_t language); // Reset All 확인에 원문/활성/오류 삭제를 명시한다.
bool IsModManagementTarget(std::string_view target); // 고정 접두어만 관리 화면으로 분기한다.
// Store의 성공한 변경만 다음 미션 설정에 전달하는 동기 관리 장치다.
class ClientModManager {
public:
    using Configure = std::function<void(std::vector<platform::modding::ModPackageResult>, platform::modding::ModRuntimeSources)>; // 현재 실행기 대신 다음 미션 설정만 받는다.
    using Picker = std::function<std::optional<std::filesystem::path>()>; // 실제 선택기 또는 검사 장치이며 취소는 빈 값이다.
    ClientModManager(platform::UserDataRoot user, ClientModSources sources, Configure configure, Picker picker); // 생성만으로 파일/JS를 읽지 않는다.
    void Initialize(); // 전체 검증 후 활성 원문을 전달하고 실패하면 실행을 비운다.
    std::shared_ptr<const ModLanSnapshot> FreezeForLan(); // 실제 저장을 다시 검증하며 읽기 실패를 빈 구성으로 숨기지 않는다.
    std::string Handle(std::string_view target, std::uint32_t language); // 가져오기/확인/취소/상세/전환을 한 번 처리하고 안전한 본문을 만든다.
    void Fault(const std::string& id, const std::string& expected, const std::string& error); // 같은 실행 원문에 해당하는 오류만 저장한다.
    void CancelPending(); // 다른 창/닫기로 이동하면 이전 교체 확인을 재사용하지 않는다.
    void Dispose(); // 중첩 파일 선택기와 늦은 오류가 이후 저장하지 못하게 한다.
private:
    void Synchronize(); // Store 성공 사본을 다음 미션으로 보낸다.
    platform::modding::ModStore store_; // 검증/충돌/원자 저장의 단독 소유자다.
    ClientModSources sources_; // 배포 자료의 고정 사본이다.
    Configure configure_; // UberGump보다 먼저 반납하는 동기 콜백이다.
    Picker picker_; // Windows 중첩 메시지 루프에서 소유자 종료가 가능하다.
    std::optional<platform::modding::ModPackageResult> pending_; // 교체 확인 전에 검증한 새 원문이다.
    std::optional<std::string> expected_; // 확인 화면을 만들 당시의 이전 원문이다.
    std::string error_; // 파일/실행 오류는 HTML 명령이 아닌 표시 자료다.
    bool initialized_ = false; // 최초 읽기 실패도 UI에서 복구할 수 있다.
    bool disposed_ = false; // 중첩 창 종료 뒤에는 어떤 저장/화면도 만들지 않는다.
};
} // namespace modding
} // namespace netstorm::client
