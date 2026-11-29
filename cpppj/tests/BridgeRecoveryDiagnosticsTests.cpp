// 실제 Native writer/reader의 관측과 잘못된 MCP 설정이 게임 상태를 바꾸지 않는지 검사한다.
#include "TestSupport.h"
#include "client/BridgeRecoveryDiagnostics.h"
#include "o/RawBridgeObservation.h"
#include "o/RawSquidTransmission.h"
#include "o/RawSquidReceive.h"
#include <algorithm>
#include <array>
#include <bit>
#include <cstring>
#include <stdexcept>
#include <vector>

namespace { // 새로 만든 독립 풀과 실제 원문35BYTE 부모만 사용하는 검사다.
using namespace netstorm; // 같은 관측/Native/JSON 경계를 직접 연결한다.
// 검사 종료가 예외로 나가도 다음 검사의 명시 관측을 켜 두지 않는다.
struct BridgeWatchReset {~BridgeWatchReset(){o::RawBridgeObservation::Watch(0);}};
// 독립 기대값의 little endian DWORD/WORD를 물리 범위에 작성한다.
void BridgeDiagnosticPut(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,std::size_t width=4){for(std::size_t index=0;index<width;++index)bytes[at+index]=static_cast<std::uint8_t>(value>>(index*8));} // 이웃 필드는 쓰지 않는다.
// Native read 결과를 같은 폭으로 읽으며 관측 결과를 기대값으로 재사용하지 않는다.
std::uint32_t BridgeDiagnosticGet(std::span<const std::uint8_t> bytes,std::size_t at,std::size_t width=4){std::uint32_t value=0;for(std::size_t index=0;index<width;++index)value|=std::uint32_t(bytes[at+index])<<(index*8);return value;} // 세부 필드를 실제 풀에서 다시 읽는다.
}

// 입력 종류/범위 오류는 기존 이벤트를 초기화하지 않으며 보고 조회도 수집을 진행하지 않는다.
TEST_CASE(BridgeRecoveryDiagnostics_InvalidWatchAndPureReports){
    BridgeWatchReset reset;CHECK(client::SetBridgeRecoveryWatch(platform::Json(15000)));o::RawBridgeObservation::Frame(12.5,true,false);o::RawBridgeObservation::Record(o::BridgeObservationStage::Written,15000,24,37,2,1);
    const auto before=client::BridgeRecoveryDiagnostics().Dump();for(const auto& invalid:std::array<platform::Json,7>{platform::Json{},platform::Json(-1),platform::Json(65536),platform::Json("15000"),platform::Json(true),platform::Json(1.5),platform::Json(15000.0)}){CHECK(!client::SetBridgeRecoveryWatch(invalid)&&client::BridgeRecoveryDiagnostics().Dump()==before);} // 다른 종류의 JSON을 정수SID로 절삭하지 않는다.
    CHECK(client::BridgeRecoveryDiagnostics().Dump()==before&&o::RawBridgeObservation::Read().count==1);CHECK(client::SetBridgeRecoveryWatch(platform::Json(0))&&client::BridgeRecoveryDiagnostics().IsNull());
}

// 원본 선언27/실제35BYTE와 수신의 첫Pop9를 그대로 유지하며 관측 전후 실제 풀은 같다.
TEST_CASE(BridgeRecoveryDiagnostics_ActualCanonicalWriterReceiveAndPopBoundaries){
    BridgeWatchReset reset;o::SidPool source(o::OriginalEdition::Patch1078,24000),target(o::OriginalEdition::Patch1078,24000);const auto sid=source.Allocate(),other=target.Allocate();CHECK(sid==other);auto raw=source.AllocatedBytes(sid),output=target.AllocatedBytes(other);
    BridgeDiagnosticPut(raw,0,0x5034c8U);raw[10]=0;raw[11]=0;BridgeDiagnosticPut(raw,12,24,2);BridgeDiagnosticPut(raw,36,37);raw[34]=1;BridgeDiagnosticPut(raw,14,std::bit_cast<std::uint32_t>(129.0F));BridgeDiagnosticPut(raw,18,std::bit_cast<std::uint32_t>(196.0F));output[11]=1;
    const std::vector<std::uint8_t> sourceBefore(raw.begin(),raw.end());std::vector<std::uint8_t> packet;o::RawSquidTransmissionState state;state.compress=0;o::RawSquidTransmissionHooks writer;writer.connected=[](auto){return true;};writer.send=[&](auto destination,auto bytes){CHECK(destination==2);packet.assign(bytes.begin(),bytes.end());};
    o::RawBridgeObservation::Watch(sid.value);o::RawBridgeObservation::Frame(10.0,true,true);o::RawSquidTransmission transmission(source,state,std::move(writer));transmission.SendTo(sid,2,1);CHECK(packet.size()==35&&BridgeDiagnosticGet(packet,2,2)==27&&BridgeDiagnosticGet(packet,14,2)==24&&BridgeDiagnosticGet(packet,30)==37);CHECK(std::equal(raw.begin(),raw.end(),sourceBefore.begin()));
    o::SquidReceiveHooks reader;reader.take=[&](auto type,auto selected){CHECK(type==0&&selected==other);BridgeDiagnosticPut(output,0,0x5034c8U);output[10]=static_cast<std::uint8_t>(type);return other;};reader.word=[&](auto selected,auto word){CHECK(selected==other);BridgeDiagnosticPut(output,12,word,2);};reader.owner=[&](auto selected,auto owner){CHECK(selected==other);output[34]=static_cast<std::uint8_t>(owner);};reader.flags1=[](auto){return 0U;};reader.firstPop=[](auto){return 1U;};reader.hasTechnology=[](auto,auto){return true;};unsigned pops=0;reader.pop=[&](auto selected,auto x,auto y,auto flags){CHECK(selected==other&&x==129.0F&&y==196.0F&&flags==9&&BridgeDiagnosticGet(output,12,2)==24&&BridgeDiagnosticGet(output,36)==37);++pops;};
    std::uint32_t verify=0,typeWas=99;std::array<std::uint32_t,256> warnings{};o::RawBridgeObservation::Frame(10.25,false,false);o::ReceiveRawSquid(target,packet,{verify,typeWas,warnings},reader);const auto observed=o::RawBridgeObservation::Read();CHECK(pops==1&&typeWas==0&&observed.count==3);
    if(observed.count==3){CHECK(observed.events[0].stage==o::BridgeObservationStage::Written&&observed.events[0].flags==1&&observed.events[0].gameSeconds==10.0);CHECK(observed.events[1].stage==o::BridgeObservationStage::Received&&observed.events[1].flags==1);CHECK(observed.events[2].stage==o::BridgeObservationStage::Popped&&observed.events[2].flags==9);for(std::size_t index=0;index<observed.count;++index){const auto& event=observed.events[index];CHECK(event.sid==sid.value&&event.word==24&&event.frame==37);}} // 각 실제 경계가 같은 원문을 보유했는지 독립 숫자로 대조한다.
    CHECK(BridgeDiagnosticGet(output,12,2)==24&&BridgeDiagnosticGet(output,36)==37);
    reader.pop=[](auto,auto,auto,auto){throw std::runtime_error("Native pop error");};bool failed=false;try{o::ReceiveRawSquid(target,packet,{verify,typeWas,warnings},reader);}catch(const std::runtime_error& error){failed=std::string(error.what())=="Native pop error";}CHECK(failed&&o::RawBridgeObservation::Read().count==4); // 실패한 Pop은 완료 이벤트를 만들거나 Native 예외를 대신하지 않는다.
    reader.pop=[&](auto,auto,auto,auto){target.Reset(23003);};o::ReceiveRawSquid(target,packet,{verify,typeWas,warnings},reader);const auto replaced=o::RawBridgeObservation::Read();CHECK(typeWas==0&&target.Capacity()==23003&&replaced.count==5&&replaced.invalid==1); // 정상 Pop의 풀 교체도 원래 정상 반환하며 무효 완료 행을 만들지 않는다.
}
