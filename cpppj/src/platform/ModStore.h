// 사용자 모드의 비실행 설치/활성/교체/삭제를 직렬화하고 실패 시 정상 원문을 보존한다.
#pragma once
#include "platform/ModFiles.h"
#include <memory>
#include <optional>
#include <string>
#include <vector>

namespace netstorm::platform::modding { // 저장 장치이며 guest에는 공개하지 않는다.
// 설치한 원문과 다음 미션 활성/마지막 오류의 값 사본이다.
struct ModStoreEntry {
    ModPackageResult package; // 같은 공통 AST 검증/정규화를 통과한 원문이다.
    bool enabled = false; // 신규/명시 교체의 기본값은 꺼짐이다.
    std::optional<std::string> lastError; // 마지막 실행 오류이며 로그 원문과 별개로2048 UTF-16 단위까지 보존한다.
};
// ReadModDirectory와 같은 실제 설치 루트다.
std::filesystem::path ModRootPath(const UserDataRoot& user);
// 설정/오류 목록은 Saves의 명시 파일 하나에 원자 저장한다.
std::filesystem::path ModStatePath(const UserDataRoot& user);
// 명시 Reset All에서 손상 목록도 지운다. 링크/권한 오류면 원본을 보존하고 실패한다.
void ResetAllModData(const UserDataRoot& user);
// 같은 프로세스의 작업과 다른 실행 창의 파일 쓰기를 함께 직렬화한다.
class ModStore {
public:
    ModStore(UserDataRoot user, ModValidationSources sources); // 생성만으로 파일/JS를 읽거나 실행하지 않는다.
    ~ModStore(); // 늦은 오류 쓰기를 닫고 메모리 사본을 반납한다.
    ModStore(const ModStore&) = delete; // 같은 원문 비교/잠금 수명을 복제하지 않는다.
    ModStore& operator=(const ModStore&) = delete; // 별도 창은 독립 Store를 만들고 Load해야 한다.
    void Load(); // 전체 파일/선언 검증이 성공한 뒤에만 현재 목록을 교체한다.
    bool Loaded() const; // 읽기 성공 전/반납 뒤에는 쓰기를 금지한다.
    std::vector<ModStoreEntry> List() const; // 현재 검증 사본을 id 순서로 돌려준다.
    std::vector<ModPackageResult> EnabledPackages() const; // 다음 미션에 넘길 독립 사본이다.
    void Install(std::string_view text, std::optional<std::string> expectedReplacement = {}); // 교체는 미리 확인한 같은 이전 정규화 원문이 필요하다.
    void SetEnabled(std::string_view id, bool enabled); // 저장 성공 뒤에만 활성 사본을 바꾼다.
    void Remove(std::string_view id); // 현재 설치만 제거하며 다른 사용자 파일을 자동 수집하지 않는다.
    bool DisableIfPackage(std::string_view id, std::string_view expectedPackage, std::string_view error); // 옛 오류가 교체/삭제된 항목을 덮거나 되살리지 않는다.
    void Dispose(); // Reset All/종료 이후 callback은 어떤 파일도 쓰지 않는다.
private:
    struct State; // 파일 잠금/캐시/검증기/거래의 비공개 상태다.
    std::unique_ptr<State> state_; // 다른 장치에 사본을 빌리지 않는 단독 소유자다.
};
} // namespace netstorm::platform::modding
