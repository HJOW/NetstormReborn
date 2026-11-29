// 접속이 사라진 뒤에도 Native/guest 진입 시도를 Client 수명에 보존하는 유계 진단이다.
#pragma once
#include <array>
#include <cstddef>
#include <cstdint>
#include <memory>
#include <string_view>

namespace netstorm::o { // 게임/소켓/시계/RNG에 접근하지 않는 메모리 계수만 제공한다.
inline constexpr std::size_t kExecutionNodeCapacity=128; // 최초128접속을 보존하고 초과 시 기존 증거를 덮지 않는다.
inline constexpr std::size_t kExecutionTypeCount=138; // 10.78의 실제1..137타입이며0은 알 수 없는 타입으로 거부한다.
enum class PacketExecutionChannel { Game,Lobby,Meta }; // token이 재사용돼도 실제 생성 경로를 구별한다.
enum class PacketExecutionStage { NativeConnect,ConnectPacketStored,Queued,Dispatched,Closed }; // 보관/큐 게시/실제 호출 진입을 구별한다.
struct PacketExecutionNode { // 한 번 발급한 세대는 닫힘/거부/World 반납 뒤에도 남는다.
    std::uint64_t generation{}; // 이 Client 장부의1기반 불변 번호다.
    std::uint32_t token{}; // 별도 registry마다 재사용할 수 있는 원래 토큰이다.
    PacketExecutionChannel channel{}; // 로비/게임/메타의 생성 경로다.
    bool incoming{},admissionRequired{},admissionReady{},rejected{},closed{}; // 합의와 종료 사실을 서로 지우지 않고 보존한다.
    std::uint64_t nativeConnect{},connectPacketStored{},queued{},dispatched{}; // type1 시도/초기 보관/receiver 게시/호출 진입의 별도 계수다.
    std::array<std::uint64_t,kExecutionTypeCount> queuedByType{},dispatchedByType{}; // observer가 바꾸기 전 선택한 실제 receiver 타입별 계수다.
    std::uint32_t lastQueuedEntry{},lastDispatchedEntry{}; // 마지막으로 선택한 고정F 주소이며 payload로 다시 추론하지 않는다.
    std::array<char,64> rejectionCode{}; // 고정 거부 코드이며 NUL을 보장한다.
    std::array<char,65> rejectionId{}; // 원래 최대64BYTE 모드 ID이며 원문/오류 본문은 담지 않는다.
};
struct PacketExecutionSnapshot { // 읽기는 이 고정 메모리를 빌릴 뿐 다음 프레임/게임을 실행하지 않는다.
    std::array<PacketExecutionNode,kExecutionNodeCapacity> nodes{}; // 발급 순서 그대로 보존하는 고정 슬롯이다.
    std::size_t count{}; // 유효한 최초 슬롯 수다.
    std::uint64_t dropped{},invalid{}; // 용량 초과/유효하지 않은 진단 입력은 성공0으로 숨기지 않는다.
    bool overflow{}; // 포화가 생긴 보고로 실행 부재를 주장할 수 없다.
    std::uint64_t guestCreateEntered{},guestRegisterEntered{},guestStartEntered{}; // 실제 guest runtime 생성/등록/시작의 별도 시도 누계다.
    std::uint64_t unboundDispatched{}; // 실제 연결이 없는 직접 수신기도 누락하지 않는 전체 계수다.
    std::array<std::uint64_t,kExecutionTypeCount> unboundByType{}; // nullable 직접 호출의 선택 타입별 진입이다.
    std::uint32_t lastUnboundEntry{}; // 연결 없는 마지막 고정F의 코드 정체성이다.
};
class PacketExecutionLedger final { // 초기 할당 뒤 기록은 예외/할당/콜백/OS 호출 없이 완료한다.
public:
    std::uint64_t Open(std::uint32_t token,PacketExecutionChannel channel,bool incoming,bool admissionRequired) noexcept; // 기존 슬롯을 덮지 않는 새 세대를 발급한다.
    void Record(std::uint64_t generation,PacketExecutionStage stage,std::uint32_t type=0,std::uint32_t nativeEntry=0) noexcept; // 실제 경계에서 이미 선택한 값만 계수한다.
    void Ready(std::uint64_t generation) noexcept; // 성공 합의 사실을 Native1 직전까지 보존한다.
    void Reject(std::uint64_t generation,std::string_view code,std::string_view id) noexcept; // 최초 거부 이유를 고정 배열에 보존한다.
    void GuestRegister() noexcept; // 실제 guest 모듈 등록 진입 직전에 호출한다.
    void GuestCreate() noexcept; // 검증 패키지의 guest runtime 생성 시도 직전에 호출한다.
    void GuestStart() noexcept; // 실제 sessionStart dispatch 직전에 호출한다.
    void UnboundDispatch(std::uint32_t type,std::uint32_t nativeEntry) noexcept; // NULL/내부 연결 직접 호출의 실제 진입을 별도 보존한다.
    const PacketExecutionSnapshot& Read() const noexcept; // 같은 스레드의 현재 불변 뷰이며 프레임을 넘어 보관하지 않는다.
private:
    void Increment(std::uint64_t& value) noexcept; // wrap 대신 포화와 손실 표지를 남긴다.
    PacketExecutionNode* Find(std::uint64_t generation) noexcept; // 오래된/0/범위 밖 세대는 invalid로 남긴다.
    bool Type(std::uint32_t type) noexcept; // 지원 범위 밖 타입도 전체 진입 계수에서 숨기지 않는다.
    PacketExecutionSnapshot state_{}; // Client가 한 번 소유한 고정 메모리이며 reset 입구는 없다.
};
struct PacketExecutionMark { // 실제 연결과 지연 Entry가 같은 장부/세대를 안전하게 보유한다.
    std::shared_ptr<PacketExecutionLedger> ledger; // Client 종료보다 늦은 큐 반납에도 주소가 유효하다.
    std::uint64_t generation{}; // Node의 최초 생성 때만 고정한 세대다.
    void Record(PacketExecutionStage stage,std::uint32_t type=0,std::uint32_t nativeEntry=0) const noexcept; // 장부 없는 기존 독립 전송은 아무 효과가 없다.
    void Ready() const noexcept; // 같은 생성 세대의 합의 완료만 기록한다.
    void Reject(std::string_view code,std::string_view id) const noexcept; // 같은 생성 세대의 최초 거부만 기록한다.
};
} // namespace netstorm::o
