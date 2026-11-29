// 원본 다리의 전송/수신/Pop/Decay를 바꾸지 않고 선택한 SID 한 개의 제공 값만 고정 링에 보존한다.
#pragma once
#include <array>
#include <cstddef>
#include <cstdint>
#include <span>

namespace netstorm::o { // 게임 객체/콜백/시계 장치와 분리한 스레드별 순수 메모리 관측이다.
class SidPool; // 관측 호출까지 살아 있는 실제 풀을 빌리며 헤더에서 풀 구현을 포함하지 않는다.
inline constexpr std::size_t kBridgeObservationCapacity=256; // 선택 SID의 가장 최근 256개 사건만 보관한다.
// 호출자가 실제 원문 경계에서 지정하는 사건이며 관측기가 실행 순서를 합성하지 않는다.
enum class BridgeObservationStage:std::uint8_t {
    Written, // 원문 정규 패킷에 기록한 직후다.
    Received, // 수신 정규 패킷을 원문 처리에 넘기는 경계다.
    Popped, // 수신 대기열에서 원문 패킷을 꺼낸 경계다.
    DecayBegin, // 원문 다리 붕괴 처리에 진입한 경계다.
    DecayEnd, // 원문 다리 붕괴 처리를 마친 경계다.
    Destroyed // 원문 다리 객체가 제거되는 경계다.
};
// 외부 참조나 가변 크기 자료 없이 같은 순간의 값만 복사한다.
struct BridgeObservationEvent {
    std::uint64_t sequence=0; // Watch 뒤 성공적으로 기록한 사건 번호다. unsigned64 범위를 그대로 쓴다.
    BridgeObservationStage stage=BridgeObservationStage::Written; // 호출자가 제공한 실제 관측 위치다.
    std::uint16_t sid=0; // 명시적으로 선택한 원문 WORD SID다.
    std::uint16_t word=0; // raw+12 또는 canonical packet+14의 전체 WORD 비트다.
    std::int32_t frame=0; // raw+36 또는 canonical packet+30의 전체 signed DWORD 비트다.
    std::int32_t target=0; // 송신 대상 등 호출자가 제공한 signed 원문 문맥이다.
    std::uint32_t flags=0; // 호출자가 제공한 전체32비트 문맥이며 임의 마스킹하지 않는다.
    double gameSeconds=0; // 마지막 Frame이 받은 시각 사본이며 새 시계를 조회하지 않는다.
    bool boss=false; // 마지막 Frame이 받은 현재 boss 값이다.
    bool server=false; // 마지막 Frame이 받은 현재 server 값이다.
};
// Read는 현재 링을 오래된 사건부터 복사하고 링/계수/시각을 변경하지 않는다.
struct BridgeObservationSnapshot {
    std::uint16_t watchedSid=0; //0이면 기본 꺼짐이며 어떤 사건도 수집하지 않는다.
    std::uint64_t written=0; // Watch 이후 기록한 전체 사건 수다.
    std::uint64_t overwritten=0; // 용량 초과로 가장 오래된 사건을 덮은 횟수다.
    std::uint64_t invalid=0; // 선택 SID의 잘린/잘못된 입력과 SID도 읽을 수 없는 packet 수다.
    std::size_t count=0; // events에서 실제로 채운0..256개 구간이다.
    std::array<BridgeObservationEvent,kBridgeObservationCapacity> events{}; // count 이전만 오래된→새 사건이며 나머지는 기본값이다.
};
// 인스턴스/heap/OS/콜백 없이 각 호출 스레드가 자기 관측 상태만 소유한다.
class RawBridgeObservation final {
public:
    using Event=BridgeObservationEvent; // 호출자가 고정 사건 타입을 class 이름 아래에서도 사용할 수 있다.
    using Snapshot=BridgeObservationSnapshot; // 호출자가 고정 사본 타입을 class 이름 아래에서도 사용할 수 있다.
    static void Watch(std::uint16_t sid) noexcept; //0은 끄기이며 같은 SID를 다시 선택해도 계수/링/Frame을 모두 지운다.
    static bool Watching(std::uint16_t sid) noexcept; // 현재 스레드에서 켜진 같은 비0 SID인지 확인한다.
    static void Frame(double game,bool boss,bool server) noexcept; // 호출자가 이미 조회한 현재 값만 복사한다.
    static void Record(BridgeObservationStage stage,std::uint16_t sid,std::uint16_t word,std::int32_t frame,std::int32_t target=0,std::uint32_t flags=0) noexcept; // 선택 SID의 정상 사건만 기록한다.
    static void RecordRaw(BridgeObservationStage stage,std::uint16_t sid,std::span<const std::uint8_t> raw,std::int32_t target=0,std::uint32_t flags=0) noexcept; // 선택 SID만 최소40B/지정 offset을 검사한다.
    static void RecordPool(BridgeObservationStage stage,std::uint16_t sid,const SidPool& pool,std::uintptr_t expectedStorage,std::int32_t target=0,std::uint32_t flags=0) noexcept; // 살아 있는 풀의 현재 주소/완전한 슬롯/최소40B를 확인하고 Reset 전 저장소를 거부한다.
    static void RecordPacket(BridgeObservationStage stage,std::span<const std::uint8_t> packet,std::int32_t target=0,std::uint32_t flags=0) noexcept; // 정확35B 물리의 SID4/word14/frame30만 읽고 Native 헤더 선언은 해석하지 않는다.
    static Snapshot Read() noexcept; // 최대256사건의 값 사본이며 새 입력/시각/오류 상태를 만들지 않는다.
private:
    RawBridgeObservation()=delete; // 인스턴스를 만들지 않고 static API로 현재 스레드 owner만 사용한다.
};
} // namespace netstorm::o
