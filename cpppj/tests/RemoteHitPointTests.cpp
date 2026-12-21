// 피해 뒤의 부분 HP와 전부 회복의 생략을 기존 송수신·표시 경로에서 구별한다.
#include "TestSupport.h"
#include "client/SpriteHitPointBar.h"
#include "o/RawSquidCompressedReceive.h"
#include "o/RawSquidReceive.h"
#include "o/RawSquidHitPoints.h"
#include <algorithm>
#include <bit>
#include <vector>

namespace { // 실제 원문 부모의 입출력을 독립 숫자와 비교하는 지역 도우미다.
using namespace netstorm;
// 현재 풀/패킷의 비정렬 필드를 little endian으로 읽는다.
std::uint32_t HpRead(std::span<const std::uint8_t> bytes,std::size_t offset,std::size_t width=4) {
    std::uint32_t value{}; // 인접 필드가 섞이지 않는 독립 기대값 조립이다.
    for (std::size_t index=0;index<width;++index) value|=std::uint32_t(bytes[offset+index])<<(8*index); // 낮은 바이트부터 원래 폭만 읽는다.
    return value;
}
// 검사 입력의 주변 필드를 보존하고 지정한 폭만 쓴다.
void HpPut(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value,std::size_t width=4) {
    for (std::size_t index=0;index<width;++index) bytes[offset+index]=static_cast<std::uint8_t>(value>>(8*index)); // 낮은 바이트부터 기록한다.
}
// 실제 공통 writer·압축 decoder·수신 부모·HP 표시 조회를 한 번씩 연결한다.
void RoundTripHp(std::int32_t maximum,std::int32_t health,bool compressed) {
    o::SidPool source(o::OriginalEdition::Patch1078,24000),target(o::OriginalEdition::Patch1078,24000); // 별도 서버/원격 물리 저장소다.
    const auto sid=source.Allocate(),received=target.Allocate(); // 같은 전송 SID를 각각 실제 할당한다.
    CHECK(sid==received);
    auto raw=source.AllocatedBytes(sid),output=target.AllocatedBytes(received); // 기대 HP를 넣는 서버와 실제 수신 결과다.
    HpPut(raw,0,0x509930);raw[10]=72;raw[11]=0;raw[34]=1;HpPut(raw,14,std::bit_cast<std::uint32_t>(120.0F));HpPut(raw,18,std::bit_cast<std::uint32_t>(120.0F));
    o::SetRawSquidHitPoints(source,sid,health);o::SetRawSquidHitPoints(target,received,maximum);output[11]=0; // 기존 원격 HP가 전부여도 새 부분 HP를 적용해야 한다.
    std::vector<o::RiftTypeRecord> types(188);types[72].flags1=16;types[72].maxHitPoints=maximum; // 실제 훨리베이스 TYPE의 HAS_HP 조건이다.
    o::RawSquidTransmissionState sender,receiver;sender.compress=compressed;sender.clientSidAllowed=1; // 독립 검사만 이미 할당한 낮은 SID를 허용한다.
    std::vector<std::uint8_t> packet; // 실제 writer가 보낸 바이트를 복사하며 기대 패킷을 합성하지 않는다.
    o::RawSquidTransmissionHooks write;
    write.defaultType=[] { return 82U; };write.type=[&](auto type)->const o::RiftTypeRecord& { return types.at(type); };write.maxHp=[&](auto type) { return types.at(type).maxHitPoints; };
    write.broadcast=[&](auto bytes) { packet.assign(bytes.begin(),bytes.end()); };
    o::RawSquidTransmission transmission(source,sender,write);transmission.Pop(sid,0);
    std::array<std::uint8_t,35> image{}; // 실제 압축 해제 또는 공통 원문 이미지다.
    if (compressed) {
        const auto mask=HpRead(packet,6,2); // 전부 회복했을 때만 원문의 HP 생략 기본값을 사용한다.
        CHECK((mask&0x600U)==(health==maximum ? 0U : health>=0 && health<=255 ? 0x200U : 0x400U));
        o::SquidCompressedReceiveHooks decode;decode.defaultType=write.defaultType;decode.type=[&](auto type)->const o::RiftTypeRecord& { return types.at(type); };decode.maximumHp=[](const auto& type) { return type.maxHitPoints; };
        image=o::DecodeCompressedSquid(packet,receiver,decode);
    } else {
        CHECK(packet.size()==35);std::copy(packet.begin(),packet.end(),image.begin());
    }
    const auto decoded=std::bit_cast<std::int16_t>(static_cast<std::uint16_t>(HpRead(image,27,2))); // 실패 입력을 구별할 원문 signed WORD다.
    if (decoded!=health) std::fprintf(stderr,"HP round trip: max=%d hp=%d compressed=%d decoded=%d\n",maximum,health,compressed,decoded);
    CHECK(decoded==health);
    o::SquidReceiveHooks read;std::uint32_t pops{}; // 수신은 HP setter 뒤 실제 Pop 경계에 도달해야 한다.
    read.take=[&](auto type,auto selected) { CHECK(type==72 && selected==received);output[10]=static_cast<std::uint8_t>(type);return received; };
    read.word=[&](auto,auto word) { HpPut(output,12,word,2); };read.owner=[&](auto,auto owner) { output[34]=static_cast<std::uint8_t>(owner); };read.flags1=[&](auto type) { return types.at(type).flags1; };
    read.pop=[&](auto selected,auto x,auto y,auto flags) { CHECK(selected==received && x==120.0F && y==120.0F && flags==8);CHECK(std::bit_cast<std::int32_t>(HpRead(output,26))==health);++pops; };
    std::uint32_t verify{},typeWas{};std::array<std::uint32_t,256> warnings{}; // 검증 전용 모드 대신 실제 변경 수신을 선택한다.
    o::ReceiveRawSquid(target,image,{verify,typeWas,warnings},read);
    client::SpriteHitPointBarHooks bar;bar.current=[&] { return std::bit_cast<std::int32_t>(HpRead(output,26)); };bar.maximum=[&] { return maximum; };
    const auto display=client::ReadSpriteHitPointBar(o::OriginalEdition::Patch1078,{11,22,33},bar); // 현재 원격 슬롯으로 표시값을 읽는다.
    CHECK(pops==1 && typeWas==0 && display.current==health && display.maximum==maximum);
    CHECK(display.color==(health<=maximum/4 ? 33U : health<=maximum/2 ? 22U : 11U));
    CHECK(std::bit_cast<std::int32_t>(HpRead(source.Slot(sid),26))==health); // 송신이 서버 HP를 바꾸지 않아야 한다.
}
}

// 실제 훨리베이스 최대200의 피해·회복 경계는 두 형식 모두 부분 값을 보존한다.
TEST_CASE(RemoteHitPoints_WhirlibasePartialAndFullThroughBothFormats) {
    for (const auto compressed:{false,true}) for (const auto hp:{0,1,49,50,99,100,150,199,200}) RoundTripHp(200,hp,compressed); // 각 표본은 독립 풀에서 시작한다.
}
// BYTE/WORD 전환과 부호 확장은 다른 HP 용량에서도 전부 생략 조건과 섞이지 않는다.
TEST_CASE(RemoteHitPoints_ByteWordAndSignedBoundariesThroughBothFormats) {
    for (const auto compressed:{false,true}) for (const auto hp:{-1,0,255,256,4999,5000}) RoundTripHp(5000,hp,compressed); // 원래 signed WORD 전송 범위만 사용한다.
}
