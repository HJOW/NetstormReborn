// 원문47BYTE 관찰기와 Client의 strict compact 지연 복제 경계를 함께 검사한다.
#include "o/RawRootLoginReply.h"
#include "o/RawPacketDelay.h"
#include "TestSupport.h"
#include <algorithm>
#include <array>
#include <vector>

namespace { // 기존 fixture를 바꾸지 않고 실제10.71 compact의 최소 필드를 구성한다.
std::array<std::uint8_t,25> CompactReply() { // 서버목록 길이2·존1개의 정확한25BYTE 응답이다.
    std::array<std::uint8_t,25> packet{};packet[0]=1;packet[1]=15;packet[2]=25;packet[4]=10;packet[6]=71;packet[10]=1;packet[12]=2;packet[23]=1;return packet;
}
}

TEST_CASE(RootLoginReplyDelay_CompletedCompactPreservesAllBytes) { // 원문 관찰기의69BYTE 계산과 Client의 완성 compact25BYTE 보존을 구별한다.
    auto packet=CompactReply();const auto before=packet;auto raw=packet;netstorm::o::ObserveRootLoginReply(raw,1,{});CHECK(raw[2]==69);
    netstorm::o::ObserveCompatibleRootLoginReply(packet,1,{});CHECK(packet==before);
}

TEST_CASE(RootLoginReplyDelay_WideScratchUsesOriginalObserver) { // 선언 전의 넓은 송신 scratch를 compact 수신으로 오인하지 않아야 한다.
    const auto compact=CompactReply();std::array<std::uint8_t,78> packet{};std::copy(compact.begin(),compact.end(),packet.begin());
    netstorm::o::ObserveCompatibleRootLoginReply(packet,1,{});CHECK(packet[2]==69);CHECK(packet[3]==0);
}

TEST_CASE(RootLoginReplyDelay_MalformedCompactIsNotBypassed) { // 버전만10.71인 잘못된 길이에 호환 예외를 적용하지 않는다.
    auto packet=CompactReply();packet[2]=24;netstorm::o::ObserveCompatibleRootLoginReply(packet,1,{});CHECK(packet[2]==69);
    auto incoming=CompactReply();incoming[2]=24;const auto before=incoming;netstorm::o::ObserveCompatibleRootLoginReply(incoming,0,{});CHECK(incoming==before);
}

TEST_CASE(RootLoginReplyDelay_ActualQueueDeliversCompletedCompact) { // 실제 지연 FIFO의 observer1·복사·고정 수신기 배송까지 확인한다.
    using namespace netstorm::o;double wall{};std::vector<std::uint8_t> received;auto packet=CompactReply();const auto before=packet;
    PacketDispatchHooks hooks;hooks.now=[] { return 1U; };hooks.record=[](auto&,auto,auto) {};hooks.terminate=[](auto&) {};hooks.close=[](auto&) {};hooks.release=[](auto&) {}; // 이 시험의 기록·소켓 경계는 효과가 없으며 실제 대상인 큐와 관찰기는 제품 본체를 사용한다.
    RawPacketDispatch dispatch(OriginalEdition::Patch1078,std::move(hooks));dispatch.ObservePacket(15,[](auto bytes,auto sending) { ObserveCompatibleRootLoginReply(bytes,sending,{}); });
    dispatch.RegisterCanonicalDirect(15,0x004b4250U,[&received](auto,auto*,auto bytes) { received.assign(bytes.begin(),bytes.end()); }); // 성공 상태 대신 실제 배송 버퍼만 관측한다.
    auto globals=std::make_shared<PacketDelayGlobals>();globals->wall=[&wall] { return wall; };globals->random=[] { return 0U; };PacketConnection connection;PreparePacketDelay(connection,globals);
    CHECK(dispatch.DeliverReceiver(15,connection,packet,0)==0);CHECK(received.empty());CHECK(packet==before);wall=1;
    CHECK(connection.delayQueue->Pump(connection)==1);CHECK(received.size()==before.size());CHECK(std::equal(received.begin(),received.end(),before.begin(),before.end()));CHECK(connection.depth==0);
}
