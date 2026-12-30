// 실제 분배/지연 큐/Client 장부의 경계를 실행하여 게시와 receiver 진입을 구별한다.
#include "TestSupport.h"
#include "o/RawPacketDelay.h"
#include "client/ClientConnectionGlobals.h"
#include "client/PacketExecutionDiagnostics.h"
#include <array>
#include <memory>
#include <stdexcept>

namespace { // 단위 입력의 시계/난수는 이 fixture만 제공하며 게임 상태를 주입하지 않는다.
using namespace netstorm::o; // 제품의 실제 분배기와 FIFO를 그대로 호출한다.
struct ExecutionBoundary { // 새 장부와 고정 입력을 소유하는 실제 분배 경계다.
    std::shared_ptr<PacketExecutionLedger> ledger=std::make_shared<PacketExecutionLedger>(); // 큐/연결보다 오래 보관한다.
    double wall=1; // 이 fixture가 명시 제공하는 지연 시각이다.
    unsigned draws=0,calls=0; // 기존 난수 소비와 실제 F 진입 횟수다.
    PacketConnection connection; // 실제 큐와 진단 세대를 함께 가진 한 끝점이다.
    RawPacketDispatch dispatch; // 실제 판본 길이/등록/지연 선택을 수행한다.
    ExecutionBoundary():dispatch(OriginalEdition::Patch1078,Hooks()) { connection.sender=2;connection.execution={ledger,ledger->Open(7,PacketExecutionChannel::Game,true,true)}; } // 새 진단만 연결하고 게임 참가자를 만들지 않는다.
    // 실제 길이·등록·지연 처리를 하는 분배기에 필요한 명시 훅을 돌려준다.
    PacketDispatchHooks Hooks() {
        PacketDispatchHooks hooks;hooks.now=[] { return 1U; };hooks.record=[](auto&,auto,auto){};hooks.terminate=[](auto& node){node.flags|=0x40;};hooks.close=[](auto&){};hooks.release=[](auto&){};hooks.execution=ledger;return hooks;
    } // 단위 경계의 명시 시각/기록/종료 효과만 제공한다.
    // 연결에 패킷 지연을 설정해 시각과 난수를 검사 값으로 공급한다.
    void Delay() {
        auto globals=std::make_shared<PacketDelayGlobals>();globals->wall=[this]{return wall;};globals->random=[this]{++draws;return 0U;};PreparePacketDelay(connection,globals);
    } // 실제 큐의 기본 분포/두 난수 소비는 그대로 사용한다.
};
}

// observer1의 payload 변경이나 현재 G 재등록에도 저장F/선택타입/원래 세대가 유지된다.
TEST_CASE(PacketExecution_QueuedFAndGenerationSurvivePayloadMutationAndRegistrationChange) {
    ExecutionBoundary test;test.Delay();std::array<std::uint8_t,4> packet{1,0x27,4,0};
    test.dispatch.RegisterCanonicalDirect(0x27,0x0049cb50,[&](auto,auto*,auto bytes){++test.calls;CHECK(bytes[1]==0x63);});
    test.dispatch.ObservePacket(0x27,[&](auto bytes,auto sending){CHECK(sending==1);bytes[1]=0x63;test.connection.execution.generation=test.ledger->Open(8,PacketExecutionChannel::Game,false,false);});
    CHECK(test.dispatch.DeliverReceiver(0x27,test.connection,packet)==0);const auto& first=test.ledger->Read().nodes[0];CHECK(first.queued==1&&first.dispatched==0&&first.queuedByType[0x27]==1&&first.queuedByType[0x63]==0&&first.lastQueuedEntry==0x0049cb50);
    test.dispatch.RegisterCanonicalDirect(0x27,0x0049d000,[](auto,auto*,auto){throw std::runtime_error("wrong current G");});
    test.wall=2;CHECK(test.connection.delayQueue->Pump(test.connection)==1);CHECK(test.calls==1&&test.draws==2&&first.dispatched==1&&first.dispatchedByType[0x27]==1&&first.lastDispatchedEntry==0x0049cb50);CHECK(test.ledger->Read().nodes[1].queued==0&&test.ledger->Read().nodes[1].dispatched==0);
}

// receiver 예외도 실제 진입이며 같은 선두의 재시도는 queued를 다시 증가시키지 않는다.
TEST_CASE(PacketExecution_QueuedExceptionRetainsAttemptAndNativeAddressDepth) {
    ExecutionBoundary test;test.Delay();std::array<std::uint8_t,4> packet{1,0x27,4,0};test.connection.address[0]=42;
    test.dispatch.RegisterCanonicalDirect(0x27,0x0049cb50,[&](auto,auto* connection,auto){++test.calls;CHECK(connection->depth==1&&connection->address[0]==42);if(test.calls==1)throw std::runtime_error("receiver fault");});
    test.dispatch.DeliverReceiver(0x27,test.connection,packet);test.connection.address[0]=99;test.wall=2;bool threw=false;try{test.connection.delayQueue->Pump(test.connection);}catch(const std::runtime_error&){threw=true;}
    const auto& node=test.ledger->Read().nodes[0];CHECK(threw&&node.queued==1&&node.dispatched==1&&test.connection.depth==0&&test.connection.address[0]==99);
    CHECK(test.connection.delayQueue->Pump(test.connection)==1);CHECK(node.queued==1&&node.dispatched==2&&test.calls==2&&test.draws==2&&test.connection.address[0]==99&&test.connection.depth==0);
}

// 게시 전 observer 오류는 queued/dispatch로 기록되지 않고 기존 난수 소비는 남는다.
TEST_CASE(PacketExecution_FailedEnqueueAndNullReceiverDoNotClaimPublication) {
    ExecutionBoundary test;test.Delay();std::array<std::uint8_t,4> packet{1,0x27,4,0};CHECK(test.dispatch.DeliverReceiver(0x27,test.connection,packet)==0);CHECK(test.draws==0);
    test.dispatch.RegisterCanonicalDirect(0x27,0x0049cb50,[](auto,auto*,auto){});test.dispatch.ObservePacket(0x27,[](auto,auto){throw std::runtime_error("observer fault");});
    bool threw=false;try{test.dispatch.DeliverReceiver(0x27,test.connection,packet);}catch(const std::runtime_error&){threw=true;}
    const auto& node=test.ledger->Read().nodes[0];CHECK(threw&&test.draws==2&&node.queued==0&&node.dispatched==0&&test.connection.depth==0);
}

// canonical 즉시/직접/NULL 호출은 각각 한 번만 기록하고 NULL 포인터를 역참조하지 않는다.
TEST_CASE(PacketExecution_ImmediateDirectAndNullableCanonicalCallsCountOnce) {
    ExecutionBoundary test;std::array<std::uint8_t,4> packet{1,0x27,4,0};test.dispatch.RegisterCanonicalDirect(0x27,0x0049cb50,[&](auto,auto*,auto){++test.calls;});
    test.dispatch.DeliverReceiver(0x27,test.connection,packet);test.dispatch.InvokeDirect(0x27,2,&test.connection,packet);test.dispatch.InvokeDirect(0x27,2,nullptr,packet);
    const auto& state=test.ledger->Read();CHECK(test.calls==3&&state.nodes[0].queued==0&&state.nodes[0].dispatched==2&&state.nodes[0].dispatchedByType[0x27]==2);CHECK(state.unboundDispatched==1&&state.unboundByType[0x27]==1&&state.lastUnboundEntry==0x0049cb50);
}

// 비canonical 처리기도 실제 진입을 세며 receiver가 없는 직접 호출은 늘리지 않는다.
TEST_CASE(PacketExecution_NoncanonicalExceptionCountsAndNullFDoesNot) {
    ExecutionBoundary test;std::array<std::uint8_t,4> packet{1,0x27,4,0};test.dispatch.InvokeDirect(0x27,2,nullptr,packet);
    test.dispatch.Register(0x27,[&](auto,auto&,auto){++test.calls;throw std::runtime_error("immediate fault");});bool threw=false;try{test.dispatch.DeliverReceiver(0x27,test.connection,packet);}catch(const std::runtime_error&){threw=true;}
    const auto& state=test.ledger->Read();CHECK(threw&&test.calls==1&&test.connection.depth==0&&state.nodes[0].dispatched==1&&state.nodes[0].lastDispatchedEntry==0&&state.unboundDispatched==0);
}

// 보고/장치 정리가 Client 장부를 초기화하거나 새 세대를 만들지 않는다.
TEST_CASE(PacketExecution_ClientLedgerAndPureReportSurviveDeviceCleanup) {
    netstorm::client::ClientConnectionGlobals client;const auto ledger=client.ExecutionLedger();const auto generation=ledger->Open(0x6d000000,PacketExecutionChannel::Lobby,true,true);ledger->Reject(generation,"modContentMismatch","test.mod");ledger->GuestCreate();ledger->GuestRegister();ledger->GuestStart();
    const auto before=netstorm::client::PacketExecutionDiagnostics(*ledger).Dump();client.ShutdownDevices();CHECK(client.ExecutionLedger()==ledger&&netstorm::client::PacketExecutionDiagnostics(*ledger).Dump()==before);
    const auto json=netstorm::client::PacketExecutionDiagnostics(*ledger);CHECK(json["count"].AsInt()==1&&json["guestCreateEntered"].AsInt()==1&&json["guestRegisterEntered"].AsInt()==1&&json["guestStartEntered"].AsInt()==1);CHECK(json["nodes"].Items().front()["rejectionCode"].AsString()=="modContentMismatch");
}
