// 원본 장치를 실행하지 않고 관측 코어의 고정 메모리/비트/순서/스레드/TLS 계약을 검사한다.
#include "TestSupport.h"
#include "o/RawBridgeObservation.h"
#include "o/SidPool.h"
#include <array>
#include <bit>
#include <cerrno>
#include <cstdint>
#include <cstdlib>
#include <limits>
#include <thread>
#include <type_traits>
#include <utility>
#ifdef _WIN32
#ifndef NOMINMAX
#define NOMINMAX // 표준 정수 한도 함수와 Win32 매크로의 충돌을 막는다.
#endif
#include <windows.h>
#endif

namespace { // 각 검사는 현재 스레드의 선택만 초기화하며 게임/OS 시계를 공급하지 않는다.
using Observation=netstorm::o::RawBridgeObservation; // 실제 생산 관측 코어를 검사한다.
using Stage=netstorm::o::BridgeObservationStage; // 호출 위치를 나타내는 고정 6개 값이다.
using Event=netstorm::o::BridgeObservationEvent; // 값 사본의 비트/순서 대조에 쓴다.
using Snapshot=netstorm::o::BridgeObservationSnapshot; // 최대 256개 고정 사본이다.
static_assert(std::is_trivially_copyable_v<Event> && std::is_trivially_copyable_v<Snapshot>); // 사본에 heap/콜백/별도 수명이 들어오지 못하게 한다.
static_assert(noexcept(Observation::Watch(0)) && noexcept(Observation::Watching(0)) && noexcept(Observation::Frame(0,false,false))); // 선택/Frame도 관찰 실패 예외를 만들지 않는다.
static_assert(noexcept(Observation::Record(Stage::Written,1,0,0)) && noexcept(Observation::RecordRaw(Stage::Written,1,{})) && noexcept(Observation::RecordPacket(Stage::Written,{})) && noexcept(Observation::Read())); // 모든 기록/읽기가 noexcept 경계를 유지한다.
static_assert(noexcept(Observation::RecordPool(Stage::Popped,1,std::declval<const netstorm::o::SidPool&>(),0))); // 재설정된 풀의 현재 범위 검사도 예외를 만들지 않는다.
// padding 비교 대신 공개 값 전체와 double의 원래 비트를 대조한다.
bool SameEvent(const Event& left,const Event& right) noexcept {
    return left.sequence==right.sequence && left.stage==right.stage && left.sid==right.sid && left.word==right.word
        && left.frame==right.frame && left.target==right.target && left.flags==right.flags
        && std::bit_cast<std::uint64_t>(left.gameSeconds)==std::bit_cast<std::uint64_t>(right.gameSeconds)
        && left.boss==right.boss && left.server==right.server;
}
// 읽기 반복이 미사용 기본 영역까지 변경하지 않았는지 값으로 확인한다.
bool SameSnapshot(const Snapshot& left,const Snapshot& right) noexcept {
    if(left.watchedSid!=right.watchedSid || left.written!=right.written || left.overwritten!=right.overwritten || left.invalid!=right.invalid || left.count!=right.count)return false;
    for(std::size_t index=0;index<left.events.size();++index)if(!SameEvent(left.events[index],right.events[index]))return false; // 고정 256칸만 비교한다.
    return true;
}
// 각 풀 관측 직전의 CRT/DOS/Win32 오류가 현재 저장소 성공/실패와 무관하게 보존되는지 확인한다.
void RecordPoolPreservingErrors(std::uint16_t sid,const netstorm::o::SidPool& pool,std::uintptr_t expectedStorage) {
    errno=EDOM;
#ifdef _WIN32
    static_cast<void>(::_set_doserrno(0x12345678UL));::SetLastError(0x87654321UL);
#endif
    Observation::RecordPool(Stage::Popped,sid,pool,expectedStorage,-123,0x87654321U);
    const int error=errno; // 검사 도구를 호출하기 전에 원래 CRT 오류를 복사한다.
#ifdef _WIN32
    const auto last=::GetLastError();unsigned long dos=0;static_cast<void>(::_get_doserrno(&dos));CHECK(last==0x87654321UL && dos==0x12345678UL);
#endif
    CHECK(error==EDOM);
}
} // namespace

// 꺼짐에서는 SID0/일반 SID/잘린 입력 모두 사건이나 오류 계수를 만들지 않는다.
TEST_CASE(RawBridgeObservation_DisabledDoesNotCollectAndFiltersSelectedSid) {
    Observation::Watch(0);Observation::Frame(99.25,true,true);
    Observation::Record(Stage::Written,0,0xffff,-1);Observation::Record(Stage::Destroyed,65535,0xffff,-1);
    Observation::RecordRaw(Stage::Popped,23,{});Observation::RecordPacket(Stage::Received,{});
    auto snapshot=Observation::Read();CHECK(!snapshot.watchedSid && !snapshot.count && !snapshot.written && !snapshot.overwritten && !snapshot.invalid);
    CHECK(!Observation::Watching(0) && !Observation::Watching(23));
    Observation::Watch(23);Observation::Record(Stage::Written,22,1,2);Observation::RecordRaw(Stage::Popped,24,{});
    std::array<std::uint8_t,6> other{};other[4]=24;Observation::RecordPacket(Stage::Received,other);
    snapshot=Observation::Read();CHECK(snapshot.watchedSid==23 && snapshot.count==0 && snapshot.invalid==0 && Observation::Watching(23) && !Observation::Watching(0));
}

// 각 stage와 전체 unsigned/signed 비트를 축소/절댓값/마스크 없이 보존한다.
TEST_CASE(RawBridgeObservation_StagesAndAllValueBitsArePreserved) {
    Observation::Watch(65535);Observation::Frame(-0.0,true,false);
    const std::array<std::uint16_t,6> words{0,1,0x8000,0xffff,0xabcd,0x7fff}; // 높은 비트와 WORD 전범위 경계다.
    const std::array<std::int32_t,6> frames{std::numeric_limits<std::int32_t>::min(),std::numeric_limits<std::int32_t>::max(),-1,0,0x12345678,-123456789}; // DWORD 부호/극값을 직접 기대한다.
    for(std::size_t index=0;index<words.size();++index)Observation::Record(static_cast<Stage>(index),65535,words[index],frames[index],std::numeric_limits<std::int32_t>::min(),0xffffffffU); // 6단계를 각각 한 번 기록한다.
    const auto snapshot=Observation::Read();CHECK(snapshot.count==6 && snapshot.written==6 && snapshot.overwritten==0 && snapshot.invalid==0);
    for(std::size_t index=0;index<words.size();++index) { // 순서/단계와 전달된 현재 Frame 문맥을 함께 확인한다.
        const auto& event=snapshot.events[index];CHECK(event.sequence==index+1 && event.stage==static_cast<Stage>(index) && event.sid==65535 && event.word==words[index] && event.frame==frames[index]);
        CHECK(event.target==std::numeric_limits<std::int32_t>::min() && event.flags==0xffffffffU && event.boss && !event.server && std::bit_cast<std::uint64_t>(event.gameSeconds)==0x8000000000000000ULL);
    }
    Observation::Record(static_cast<Stage>(255),65535,3,4);Observation::Record(static_cast<Stage>(255),1,3,4);
    const auto rejected=Observation::Read();CHECK(rejected.written==6 && rejected.count==6 && rejected.invalid==1);
    Observation::Record(Stage::Destroyed,65535,0,0);CHECK(Observation::Read().events[6].sequence==7);
}

// 독립 지정 바이트로 raw12/36과 packet14/30을 구별하고 Native 헤더 길이27/물리35를 허용한다.
TEST_CASE(RawBridgeObservation_RawAndCanonicalPacketOffsetsAreIndependent) {
    Observation::Watch(0x1234);Observation::Frame(12.5,false,true);
    std::array<std::uint8_t,40> raw{};raw.fill(0x55);raw[12]=0x34;raw[13]=0xf2;raw[36]=0xef;raw[37]=0xcd;raw[38]=0xab;raw[39]=0x89;
    Observation::RecordRaw(Stage::DecayBegin,0x1234,raw,-3,0x80000001U);
    std::array<std::uint8_t,35> packet{};packet.fill(0x66);packet[0]=0x2c;packet[1]=1;packet[2]=27;packet[3]=0;packet[4]=0x34;packet[5]=0x12;packet[14]=0x78;packet[15]=0xa6;packet[30]=0;packet[31]=0;packet[32]=0;packet[33]=0x80;
    Observation::RecordPacket(Stage::Received,packet,-4,0x87654321U);
    const auto snapshot=Observation::Read();CHECK(snapshot.count==2 && snapshot.invalid==0);
    CHECK(snapshot.events[0].word==0xf234 && snapshot.events[0].frame==-1985229329 && snapshot.events[0].sid==0x1234 && snapshot.events[0].target==-3 && snapshot.events[0].flags==0x80000001U);
    CHECK(snapshot.events[1].word==0xa678 && snapshot.events[1].frame==std::numeric_limits<std::int32_t>::min() && snapshot.events[1].sid==0x1234 && snapshot.events[1].target==-4 && snapshot.events[1].flags==0x87654321U);
    CHECK(snapshot.events[1].gameSeconds==12.5 && !snapshot.events[1].boss && snapshot.events[1].server);
    packet[0]=0xff;packet[1]=0xee;packet[2]=0;packet[3]=0xff;Observation::RecordPacket(Stage::Written,packet);CHECK(Observation::Read().count==3); // 관측은 선언 헤더를 검증하지 않고 실제 필드 위치만 읽는다.
}

// 선택 raw의 모든 짧은 접두부와 SID 불명 packet을 거부하며 다른 SID는 내용을 조사하지 않는다.
TEST_CASE(RawBridgeObservation_ShortInputsOnlyIncreaseInvalid) {
    Observation::Watch(0x1234);Observation::Frame(77.75,true,true);std::array<std::uint8_t,40> raw{};
    for(std::size_t size=0;size<40;++size)Observation::RecordRaw(Stage::Popped,0x1234,std::span(raw).first(size)); // raw에 필요한 40B보다 짧은 길이를 모두 검사한다.
    std::array<std::uint8_t,36> packet{};packet[4]=0x34;packet[5]=0x12;
    for(std::size_t size=0;size<35;++size)Observation::RecordPacket(Stage::Received,std::span(packet).first(size)); // SID가 없는 접두부를 포함해 35B보다 짧은 길이를 모두 검사한다.
    Observation::RecordPacket(Stage::Received,packet); // 같은 SID라도 정규 패킷의 실제 35B를 초과하는 입력은 사용하지 않는다.
    auto snapshot=Observation::Read();CHECK(snapshot.count==0 && snapshot.written==0 && snapshot.overwritten==0 && snapshot.invalid==76);
    Observation::RecordRaw(Stage::DecayEnd,0x4321,{});packet[4]=0x21;packet[5]=0x43;
    for(std::size_t size=6;size<=packet.size();++size)Observation::RecordPacket(Stage::Received,std::span(packet).first(size)); // SID를 읽을 수 있는 다른 대상은 길이의 정상/오류를 집계하지 않는다.
    snapshot=Observation::Read();CHECK(snapshot.count==0 && snapshot.invalid==76);
    Observation::Record(Stage::Popped,0x1234,9,-9);const auto event=Observation::Read().events[0];CHECK(event.sequence==1 && event.gameSeconds==77.75 && event.boss && event.server); // 잘못된 입력은 Frame 문맥을 소비하거나 변경하지 않는다.
}

// 링은 가장 최근 256개를 오래된 순서로 반환하고 유실된 344개를 별도 계수에 남긴다.
TEST_CASE(RawBridgeObservation_OverflowKeepsNewestInChronologicalOrder) {
    Observation::Watch(901);Observation::Frame(3.5,true,false);
    for(std::int32_t index=1;index<=600;++index)Observation::Record(Stage::Written,901,static_cast<std::uint16_t>(index),-index,index,static_cast<std::uint32_t>(index)); // 고정 링을 두 바퀴 이상 순환시킨다.
    const auto snapshot=Observation::Read();CHECK(snapshot.count==256 && snapshot.written==600 && snapshot.overwritten==344 && snapshot.invalid==0);
    for(std::size_t index=0;index<snapshot.count;++index) { // 가장 오래된 345부터 최신 600까지 누락 없이 정렬되는지 확인한다.
        const auto expected=static_cast<std::int32_t>(345+index);const auto& event=snapshot.events[index];CHECK(event.sequence==static_cast<std::uint64_t>(expected) && event.word==expected && event.frame==-expected && event.target==expected && event.flags==static_cast<std::uint32_t>(expected));
    }
}

// 같은 SID/다른 SID/끄기 모두 이전 사건과 Frame 문맥을 완전히 초기화한다.
TEST_CASE(RawBridgeObservation_WatchAlwaysResetsRingAndFrame) {
    Observation::Watch(7);Observation::Frame(123.0,true,true);
    for(unsigned index=0;index<257;++index)Observation::Record(Stage::Written,7,9,-9); // 덮어쓰기 계수까지 생긴 상태에서 같은 SID를 다시 선택한다.
    Observation::RecordRaw(Stage::Popped,7,{});CHECK(Observation::Read().overwritten==1 && Observation::Read().invalid==1);
    Observation::Watch(7);auto snapshot=Observation::Read();Snapshot empty{};empty.watchedSid=7;CHECK(SameSnapshot(snapshot,empty));
    Observation::Record(Stage::Written,7,0,0);const auto event=Observation::Read().events[0];CHECK(event.sequence==1 && event.gameSeconds==0 && !event.boss && !event.server);
    Observation::Watch(8);CHECK(!Observation::Watching(7) && Observation::Watching(8) && !Observation::Read().count);
    Observation::Watch(0);snapshot=Observation::Read();CHECK(!snapshot.watchedSid && !snapshot.count && !snapshot.written && !snapshot.invalid);
}

// 외부 시계 없이 전달받은 NaN의 비트도 보존하며 반복 읽기는 기록을 소비하지 않는다.
TEST_CASE(RawBridgeObservation_ReadIsPureAndUsesOnlyProvidedFrameBits) {
    Observation::Watch(55);const auto game=std::bit_cast<double>(std::uint64_t{0xfff8000000001357ULL});Observation::Frame(game,false,true);Observation::Record(Stage::Received,55,1,2);
    const auto before=Observation::Read();CHECK(std::bit_cast<std::uint64_t>(before.events[0].gameSeconds)==0xfff8000000001357ULL);
    for(unsigned index=0;index<100;++index)CHECK(SameSnapshot(before,Observation::Read())); // 100번의 읽기도 Frame/계수/링을 변경하지 않는다.
    Observation::Record(Stage::Popped,55,3,4);const auto after=Observation::Read();CHECK(after.count==2 && SameEvent(after.events[0],before.events[0]) && std::bit_cast<std::uint64_t>(after.events[1].gameSeconds)==0xfff8000000001357ULL);
}

// 새 스레드는 기본 꺼짐이며 다른 스레드의 선택/역할/링을 이어받거나 변경하지 않는다.
TEST_CASE(RawBridgeObservation_ThreadLocalOwnersAreIndependentAndStartOff) {
    Observation::Watch(1101);Observation::Frame(11.0,true,false);Observation::Record(Stage::Written,1101,1,-11);const auto mainBefore=Observation::Read();Snapshot childBefore{},childAfter{};
    std::thread worker([&] { childBefore=Observation::Read();Observation::Watch(1102);Observation::Frame(22.0,false,true);Observation::Record(Stage::Destroyed,1102,2,-22,-2,0xff);childAfter=Observation::Read(); }); // 자신의 thread_local만 기록하고 join 이후 값을 공개한다.
    worker.join();CHECK(!childBefore.watchedSid && !childBefore.count && !childBefore.written && !childBefore.invalid);
    CHECK(childAfter.watchedSid==1102 && childAfter.count==1 && childAfter.events[0].sid==1102 && childAfter.events[0].gameSeconds==22.0 && !childAfter.events[0].boss && childAfter.events[0].server);
    CHECK(SameSnapshot(mainBefore,Observation::Read()) && Observation::Watching(1101));
}

// 순수 메모리 작업만 수행하므로 모든 API와 잘못된 입력이 CRT/DOS/Win32 오류를 변경하지 않는다.
TEST_CASE(RawBridgeObservation_AllApisPreserveNativeErrorState) {
    std::array<std::uint8_t,40> raw{};std::array<std::uint8_t,35> packet{};packet[4]=61;
    errno=EDOM;
#ifdef _WIN32
    static_cast<void>(::_set_doserrno(0x12345678UL));::SetLastError(0x87654321UL);
#endif
    Observation::Watch(61);Observation::Frame(4.0,true,true);const bool watching=Observation::Watching(61);
    Observation::Record(Stage::Written,61,0xffff,-1,-2,0xffffffffU);Observation::RecordRaw(Stage::Popped,61,raw);Observation::RecordPacket(Stage::Received,packet);
    Observation::RecordRaw(Stage::DecayEnd,61,{});Observation::RecordPacket(Stage::Received,{});const auto snapshot=Observation::Read();
    const int error=errno; // CHECK/CRT 보조 호출에 앞서 관측 직후의 값을 보관한다.
#ifdef _WIN32
    const auto last=::GetLastError();unsigned long dos=0;static_cast<void>(::_get_doserrno(&dos));CHECK(last==0x87654321UL && dos==0x12345678UL);
#endif
    CHECK(error==EDOM && watching && snapshot.count==3 && snapshot.invalid==2);
    Observation::Watch(0); // 이후 원문 검사에 명시적으로 선택한 SID를 남기지 않는다.
}

// 실제 풀의 독립 바이트를 읽고 양수 Reset이 교체한 더 큰/더 작은 저장소의 옛 주소를 거부한다.
TEST_CASE(RawBridgeObservation_PoolReadsCurrentBytesAndRejectsResetStorage) {
    netstorm::o::SidPool pool(netstorm::o::OriginalEdition::Patch1078,24000); // 실제 PATCH 슬롯50B 풀만 구성한다.
    const auto sid=pool.Allocate(2);auto raw=pool.AllocatedBytes(sid); // 원문 client 목록의 실제 할당 슬롯을 쓴다.
    raw[12]=0xcd;raw[13]=0xab;raw[36]=0x78;raw[37]=0x56;raw[38]=0x34;raw[39]=0x92;
    const auto firstStorage=reinterpret_cast<std::uintptr_t>(pool.Bytes().data()); // 첫 관측과 첫 Reset 직전의 실제 주소다.
    Observation::Watch(sid.value);Observation::Frame(-11.125,true,false);RecordPoolPreservingErrors(sid.value,pool,firstStorage);
    const auto initial=Observation::Read();CHECK(initial.count==1 && initial.written==1 && initial.invalid==0);
    CHECK(initial.events[0].stage==Stage::Popped && initial.events[0].sid==sid.value && initial.events[0].word==0xabcd && initial.events[0].frame==-1842063752);
    CHECK(initial.events[0].target==-123 && initial.events[0].flags==0x87654321U && initial.events[0].gameSeconds==-11.125 && initial.events[0].boss && !initial.events[0].server);
    pool.Reset(32000);const auto largerStorage=reinterpret_cast<std::uintptr_t>(pool.Bytes().data());CHECK(largerStorage!=firstStorage); // replacement가 옛 벡터보다 먼저 확보되므로 두 살아 있는 영역은 겹치지 않는다.
    RecordPoolPreservingErrors(sid.value,pool,firstStorage);auto rejected=Observation::Read();CHECK(rejected.count==1 && rejected.written==1 && rejected.invalid==1 && SameEvent(rejected.events[0],initial.events[0]));
    pool.Reset(24000);CHECK(reinterpret_cast<std::uintptr_t>(pool.Bytes().data())!=largerStorage); // 두 번째 Reset 직전 주소만 대조해 이미 해제된 첫 주소의 재사용은 허용한다.
    RecordPoolPreservingErrors(sid.value,pool,largerStorage);rejected=Observation::Read();CHECK(rejected.count==1 && rejected.written==1 && rejected.invalid==2 && SameEvent(rejected.events[0],initial.events[0]));
    Observation::Watch(0); // 실제 풀을 반납하기 전에 검사 선택을 끈다.
}

// 미선택/0주소/실제 범위 밖 SID/40B보다 작은 판본/비어 있는 이동 원본을 안전하게 처리한다.
TEST_CASE(RawBridgeObservation_PoolFiltersSidAndRejectsMissingOrShortStorage) {
    netstorm::o::SidPool pool(netstorm::o::OriginalEdition::Patch1078,25000);const auto storage=reinterpret_cast<std::uintptr_t>(pool.Bytes().data()); // 범위 검사는 free 여부와 별개인 실제 저장소 기준이다.
    Observation::Watch(5);RecordPoolPreservingErrors(65535,pool,0);CHECK(Observation::Read().count==0 && Observation::Read().invalid==0); // 미선택 SID는 0주소 검사보다 먼저 무시한다.
    RecordPoolPreservingErrors(5,pool,0);CHECK(Observation::Read().count==0 && Observation::Read().invalid==1);
    Observation::Watch(65535);RecordPoolPreservingErrors(65535,pool,storage);CHECK(Observation::Read().count==0 && Observation::Read().invalid==1); // 현재 저장소 주소여도 완전한 슬롯 범위 밖 번호는 거부한다.
    Observation::Watch(24010);RecordPoolPreservingErrors(24010,pool,storage);CHECK(Observation::Read().count==1 && Observation::Read().invalid==0); // 관측은 free 여부를 바꾸지 않고 축소 전 실제 물리 슬롯을 읽는다.
    pool.Reset(23003);const auto shrunkStorage=reinterpret_cast<std::uintptr_t>(pool.Bytes().data()); // 원문 predictable 영역 조건을 만족하는 최소 합법 크기로 줄인다.
    RecordPoolPreservingErrors(24010,pool,storage);RecordPoolPreservingErrors(24010,pool,shrunkStorage);CHECK(Observation::Read().count==1 && Observation::Read().invalid==2); // 옛 주소와 현재 주소 모두 축소로 사라진 슬롯을 읽지 않는다.
    netstorm::o::SidPool cd(netstorm::o::OriginalEdition::Cd1072,15000);Observation::Watch(5);RecordPoolPreservingErrors(5,cd,reinterpret_cast<std::uintptr_t>(cd.Bytes().data()));CHECK(Observation::Read().count==0 && Observation::Read().invalid==1); // CD 슬롯36B는 frame+36의4B를 포함하지 않는다.
    netstorm::o::SidPool retained(std::move(pool));CHECK(retained.Bytes().data()==reinterpret_cast<const std::uint8_t*>(shrunkStorage) && pool.Bytes().empty()); // 저장소는 다른 살아 있는 풀로 옮기고 원본은 유효한 빈 벡터 상태로 둔다.
    Observation::Watch(5);RecordPoolPreservingErrors(65535,pool,shrunkStorage);CHECK(Observation::Read().invalid==0); // 빈 원본에서도 미선택 번호는 풀 범위를 검사하지 않는다.
    RecordPoolPreservingErrors(5,pool,shrunkStorage);CHECK(Observation::Read().count==0 && Observation::Read().invalid==1); // 현재 데이터가 null이거나 길이가0이면 이전 주소를 역참조하지 않는다.
    Observation::Watch(0); // 이동된 실제 저장소보다 관측 선택이 먼저 끝나도록 한다.
}
