// 원문 저장/수신/붕괴 처리의 부가 효과 없이 선택 SID의 고정 폭 사본만 기록한다.
#include "o/RawBridgeObservation.h"
#include "o/SidPool.h"
#include <bit>

namespace netstorm::o { // 실제 Native 장치 대신 호출자가 제공한 메모리만 읽는다.
namespace { // 초기화도 상수이며 스레드가 끝날 때 별도 반납 장치를 요구하지 않는다.
// 같은 스레드의 선택/시각/링만 소유하며 다른 Client 스레드의 상태를 공유하지 않는다.
struct BridgeObservationState {
    std::uint16_t watchedSid=0; // 기본 꺼짐이며 Watch만 변경한다.
    std::uint64_t written=0; // 전체 정상 기록 수와 다음 sequence의 기준이다.
    std::uint64_t overwritten=0; // 가장 오래된 슬롯을 덮은 전체 횟수다.
    std::uint64_t invalid=0; // 수집 대상의 잘못된 입력만 누적한다.
    std::size_t count=0; // 링의 실제 사건 수이며 용량 이상 증가하지 않는다.
    std::size_t next=0; // 다음 정상 사건이 쓸0..255 슬롯이다.
    double gameSeconds=0; // 마지막 Frame의 제공 값이며 외부 시계를 빌리지 않는다.
    bool boss=false; // 마지막 Frame의 제공 boss 비트다.
    bool server=false; // 마지막 Frame의 제공 server 비트다.
    std::array<BridgeObservationEvent,kBridgeObservationCapacity> events{}; // 유일한 사건 저장 공간이며 동적 할당하지 않는다.
};
constinit thread_local BridgeObservationState current{}; // 상수 TLS 초기화로 신규 스레드는 항상 꺼진 별도 owner를 갖는다.
// 유효한6개 원문 관측 위치 외 값은 사건을 만들지 않는다.
bool ValidStage(BridgeObservationStage stage) noexcept { return static_cast<std::uint8_t>(stage)<=static_cast<std::uint8_t>(BridgeObservationStage::Destroyed); }
// 길이 검사를 통과한 두 BYTE를 비정렬 포인터 변환 없이 읽는다.
std::uint16_t Word(std::span<const std::uint8_t> bytes,std::size_t offset) noexcept {
    return static_cast<std::uint16_t>(std::uint16_t(bytes[offset])|(std::uint16_t(bytes[offset+1])<<8U));
}
// 길이 검사를 통과한 네 BYTE를 정수로 조립하고 signed 비트 표현을 유지한다.
std::int32_t FrameWord(std::span<const std::uint8_t> bytes,std::size_t offset) noexcept {
    std::uint32_t value=0; // 원문 DWORD 전체를 조립할 고정 폭 지역 값이다.
    for(unsigned index=0;index<4;++index)value|=std::uint32_t(bytes[offset+index])<<(index*8U); // 입력4BYTE 외의 메모리는 읽지 않는다.
    return std::bit_cast<std::int32_t>(value);
}
} // namespace

// 같은 SID의 재선택도 앞선 기록/역할/시각을 재사용하지 않는다.
void RawBridgeObservation::Watch(std::uint16_t sid) noexcept { current=BridgeObservationState{};current.watchedSid=sid; }
//0을 관측 SID로 취급하지 않으며 꺼짐에서 모든 SID가 false다.
bool RawBridgeObservation::Watching(std::uint16_t sid) noexcept { return current.watchedSid!=0&&current.watchedSid==sid; }
// NaN/부호 비트도 계산 없이 제공한 double과 bool 그대로 보존한다.
void RawBridgeObservation::Frame(double game,bool boss,bool server) noexcept { current.gameSeconds=game;current.boss=boss;current.server=server; }
// 정상 사건만 계수/링을 갱신하며 unsigned 계수는 정해진64비트 산술을 사용한다.
void RawBridgeObservation::Record(BridgeObservationStage stage,std::uint16_t sid,std::uint16_t word,std::int32_t frame,std::int32_t target,std::uint32_t flags) noexcept {
    if(!Watching(sid))return;if(!ValidStage(stage)){++current.invalid;return;}
    current.events[current.next]=Event{++current.written,stage,sid,word,frame,target,flags,current.gameSeconds,current.boss,current.server};
    current.next=(current.next+1)%kBridgeObservationCapacity;
    if(current.count<kBridgeObservationCapacity)++current.count;else ++current.overwritten;
}
// 선택 대상이 아니면 span을 읽지 않고 짧은 선택 입력은 오류 계수만 증가시킨다.
void RawBridgeObservation::RecordRaw(BridgeObservationStage stage,std::uint16_t sid,std::span<const std::uint8_t> raw,std::int32_t target,std::uint32_t flags) noexcept {
    if(!Watching(sid))return;if(raw.size()<40){++current.invalid;return;}
    Record(stage,sid,Word(raw,12),FrameWord(raw,36),target,flags);
}
// 콜백이 Reset한 뒤에는 이전 span 대신 현재 풀의 저장소와 전체 슬롯 경계를 다시 확인한다.
void RawBridgeObservation::RecordPool(BridgeObservationStage stage,std::uint16_t sid,const SidPool& pool,std::uintptr_t expectedStorage,std::int32_t target,std::uint32_t flags) noexcept {
    if(!Watching(sid))return;if(!expectedStorage){++current.invalid;return;}
    const auto bytes=pool.Bytes(); // 순수 getter로 현재 저장소만 빌리며 Slot의 예외 경로는 호출하지 않는다.
    const auto stride=static_cast<std::size_t>(pool.Layout().stride); // 같은 풀의 현재 물리 슬롯 크기다.
    if(!bytes.data() || reinterpret_cast<std::uintptr_t>(bytes.data())!=expectedStorage || stride<40 || static_cast<std::size_t>(sid)>=bytes.size()/stride){++current.invalid;return;}
    const auto offset=static_cast<std::size_t>(sid)*stride; // 완전한 슬롯 수로 먼저 나눠 검사했으므로 곱셈/끝 범위가 저장소 안이다.
    RecordRaw(stage,sid,bytes.subspan(offset,stride),target,flags);
}
// 선언 길이27/물리35 같은 원문 차이는 그대로 허용하고 지정된 실제 필드만 읽는다.
void RawBridgeObservation::RecordPacket(BridgeObservationStage stage,std::span<const std::uint8_t> packet,std::int32_t target,std::uint32_t flags) noexcept {
    if(!current.watchedSid)return;if(packet.size()<6){++current.invalid;return;}
    const auto sid=Word(packet,4);if(!Watching(sid))return;if(packet.size()!=35){++current.invalid;return;}
    Record(stage,sid,Word(packet,14),FrameWord(packet,30),target,flags);
}
// 사건을 오래된 순서로 복사하되 현재 링의 next/계수/시각을 소비하지 않는다.
RawBridgeObservation::Snapshot RawBridgeObservation::Read() noexcept {
    Snapshot snapshot{};snapshot.watchedSid=current.watchedSid;snapshot.written=current.written;snapshot.overwritten=current.overwritten;snapshot.invalid=current.invalid;snapshot.count=current.count;
    const auto first=(current.next+kBridgeObservationCapacity-current.count)%kBridgeObservationCapacity; // 포화/미포화 모두 같은 가장 오래된 슬롯이다.
    for(std::size_t index=0;index<current.count;++index)snapshot.events[index]=current.events[(first+index)%kBridgeObservationCapacity]; // count 뒤 기본 영역은 건드리지 않는다.
    return snapshot;
}
} // namespace netstorm::o
