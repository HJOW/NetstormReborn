// Native976B와 별도 자료의 세대/해시 결합을 사용자 저장 경로에서 관리한다.
#pragma once
#include "client/LanRecoveryCapsule.h"
#include "client/SavedStateFileWrite.h"
#include <optional>

namespace netstorm::client { // 현재 메뉴/설치 목록을 조회하지 않는 동기 파일 거래다.
class LanRecoverySession; // Native writer와 같은 Session의 반납/완료 콜백을 소유한다.
// 별도 자료가 없는 원본 저장과 불완전한 새 저장을 구별한다.
enum class LanRecoveryReadKind { Absent,Legacy,Ordinary,LanEmpty,LanMods,Blocked };
// 검증한 파일 사본만 반환한다. LAN payload의 guest AST 검증은 호출자가 현재 신뢰 자료로 수행해야 한다.
struct LanRecoveryRead {
    LanRecoveryReadKind kind=LanRecoveryReadKind::Blocked; // 손상/권한/진행 중은 기본적으로 복구를 허용하지 않는다.
    std::vector<std::uint8_t> nativeImage; // 완료 기록과 digest가 같은 정확976B이며 Legacy에서는 비운다.
    std::vector<std::uint8_t> capsule; // LanEmpty/LanMods의 NSLCAP01 원문 자료다.
    std::string error; // Blocked의 원인과 실제 파일 실패 정보다.
};
// null은 명시 일반 저장이다. LAN context를 잃거나 seed가 없으면 공급자가 예외로 저장을 거절해야 한다.
using LanRecoveryCapture=std::function<std::optional<LanRecoveryCapsule>()>;
// make_shared로 생성한다. 생성/Session 등록만으로 파일/디렉터리를 만들지 않는다.
class LanRecoveryStore final:public std::enable_shared_from_this<LanRecoveryStore> {
public:
    explicit LanRecoveryStore(std::filesystem::path nativeFile); // 실제 사용자 !state.dat의 절대 위치만 받는다.
    ~LanRecoveryStore(); // 늦은 callback을 무효화하며 사용자 파일은 삭제하지 않는다.
    std::shared_ptr<LanRecoverySession> NewSession(LanRecoveryCapture capture={}); // 이전 Session의 게시 권한을 반납하고 독립 writer 세대를 등록한다.
    LanRecoveryRead Read(); // 잔여 파일/976B/hash를 검증하고 외부 I/O와 분리된 값 사본을 반환한다.
    std::string LastFailure()const; // 마지막 저장 실패의 순수 진단 사본이다.
    void Dispose(); // Reset All/종료 전에 호출하며 이후 파일 생성/게시를 금지한다.
    static std::vector<std::filesystem::path> MetadataPaths(const std::filesystem::path& nativeFile); // 명시 record/next/previous/lock 경로만 반환한다.
    static void RemoveMetadata(const std::filesystem::path& nativeFile); // 반납 뒤 명시 메타데이터만 삭제하며 Native976B에는 손대지 않는다.
    static std::int32_t DeleteCheckpoint(const std::filesystem::path& nativeFile,const std::function<std::int32_t()>& deleteNative); // 같은 잠금 아래 원래 삭제/Reset을 실행하고 Native 부재 때만 metadata를 지운다.
private:
    friend class LanRecoverySession; // 같은 Store 세대만 guard/완료 게시를 수행한다.
    struct State; // Win32 파일 잠금/활성 세대/진단의 비공개 수명이다.
    std::unique_ptr<State> state_; // Native FILE/Client/World를 소유하지 않는다.
};
// Hooks가 owner를 보유하므로 RawSession 반납 시 Retire도 명시 호출한다.
class LanRecoverySession final:public std::enable_shared_from_this<LanRecoverySession> {
public:
    ~LanRecoverySession(); // 잔여 거래 잠금을 닫으며 늦은 완료를 게시하지 않는다.
    o::SavedStateWriteHooks Hooks(Client& client,SavedStateWriteIoHooks io={}); // 같은 실제 Native factory에 observer와 명시 guard를 공급한다.
    void SetCapture(LanRecoveryCapture capture); // Native 준비 전에 같은 Session의 고정 context 공급자를 설치한다.
    bool Refresh(); // 같은 Native checkpoint에서 faultmask의 단조 추가만 새 세대로 게시한다.
    void Retire(); // 이전 World/Reset All의 callback은 이후 어떤 파일도 만들거나 게시하지 않는다.
private:
    friend class LanRecoveryStore; // 임의 serial/부모로 세션을 만들지 않는다.
    LanRecoverySession(std::weak_ptr<LanRecoveryStore> owner,std::uint64_t serial,LanRecoveryCapture capture); // 새 등록의 값만 소유한다.
    struct Binding; // Hooks factory와 그 begin attempt를 실제 잠금 획득 거래에 귀속한다.
    bool BeforeOpen(const std::filesystem::path& path,const std::shared_ptr<Binding>& binding); // 같은 factory의 pending 게시 뒤에만 Native 열기를 허용한다.
    void Observe(const SavedStateWriteObservation& report,const std::shared_ptr<Binding>& binding); // 잠금을 얻은 factory/attempt만 완료하거나 반납한다.
    struct State; // 같은 시도의 잠금/nonce/고정 원문을 반납까지 보유한다.
    std::unique_ptr<State> state_; // 메뉴의 현재 전투를 나중에 다시 조회하지 않는다.
};
} // namespace netstorm::client
