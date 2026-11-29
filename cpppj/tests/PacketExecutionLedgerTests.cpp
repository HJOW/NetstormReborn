// Client 장부의 공개 API만 사용해 접속/guest 진입 증거의 유계 보존과 손실 표시를 검사한다.
#include "TestSupport.h"
#include "o/PacketExecutionLedger.h"
#include <array>
#include <cstdint>
#include <iterator>
#include <limits>
#include <memory>
#include <string>
#include <string_view>
#include <type_traits>
#include <utility>

namespace { // 소켓/Native/VM을 실행하거나 장부의 비공개 상태를 주입하지 않는 독립 검사다.
using Ledger=netstorm::o::PacketExecutionLedger; // 실제 생산 장부의 공개 입구다.
using Mark=netstorm::o::PacketExecutionMark; // 지연 Entry/연결이 보관하는 같은 세대 handle이다.
using Channel=netstorm::o::PacketExecutionChannel; // 게임/로비/메타의 실제 생성 구분이다.
using Stage=netstorm::o::PacketExecutionStage; // 실제 접속/보관/큐/본문/닫힘 경계다.
using Snapshot=netstorm::o::PacketExecutionSnapshot; // 공개 읽기에서 빌리는 고정 사본 타입이다.
using Node=netstorm::o::PacketExecutionNode; // 원래 token과 별도 세대를 가진 고정 접속 기록이다.
static_assert(netstorm::o::kExecutionNodeCapacity==128 && netstorm::o::kExecutionTypeCount==138); // 유실 없이 주장할 수 있는 고정 용량과 원문 타입 폭이다.
static_assert(std::is_same_v<decltype(std::declval<const Ledger&>().Read()),const Snapshot&>); // 읽기가 새 장부를 생성하거나 소유권을 반환하지 않는다.
static_assert(noexcept(std::declval<Ledger&>().Open(1,Channel::Game,false,true)) && noexcept(std::declval<Ledger&>().Record(1,Stage::Queued,1,0))); // 생성 세대와 실제 진입 계수 경계는 예외를 만들지 않는다.
static_assert(noexcept(std::declval<Ledger&>().Ready(1)) && noexcept(std::declval<Ledger&>().Reject(1,{},{})) && noexcept(std::declval<const Ledger&>().Read())); // 합의/거부/읽기도 같은 비예외 계약이다.
static_assert(noexcept(std::declval<Ledger&>().GuestCreate()) && noexcept(std::declval<Ledger&>().GuestRegister()) && noexcept(std::declval<Ledger&>().GuestStart()) && noexcept(std::declval<Ledger&>().UnboundDispatch(1,0))); // guest 생성/등록/시작과 연결 없는 실제 진입도 원래 실행을 바꾸지 않는다.
static_assert(noexcept(std::declval<const Mark&>().Record(Stage::Queued,1,0)) && noexcept(std::declval<const Mark&>().Ready()) && noexcept(std::declval<const Mark&>().Reject({},{}))); // handle의 모든 기록 입구는 const noexcept다.

// padding 비교 없이 전체 공개 값/고정 배열을 대조한다.
bool SameNode(const Node& left,const Node& right) noexcept {
    return left.generation==right.generation && left.token==right.token && left.channel==right.channel
        && left.incoming==right.incoming && left.admissionRequired==right.admissionRequired && left.admissionReady==right.admissionReady
        && left.rejected==right.rejected && left.closed==right.closed && left.nativeConnect==right.nativeConnect
        && left.connectPacketStored==right.connectPacketStored && left.queued==right.queued && left.dispatched==right.dispatched
        && left.queuedByType==right.queuedByType && left.dispatchedByType==right.dispatchedByType
        && left.lastQueuedEntry==right.lastQueuedEntry && left.lastDispatchedEntry==right.lastDispatchedEntry
        && left.rejectionCode==right.rejectionCode && left.rejectionId==right.rejectionId;
}
// 미사용 슬롯도 함께 대조해 Read가 장부나 보존된 문자열을 소비하지 않았는지 확인한다.
bool SameSnapshot(const Snapshot& left,const Snapshot& right) noexcept {
    if(left.count!=right.count || left.dropped!=right.dropped || left.invalid!=right.invalid || left.overflow!=right.overflow
        || left.guestCreateEntered!=right.guestCreateEntered || left.guestRegisterEntered!=right.guestRegisterEntered || left.guestStartEntered!=right.guestStartEntered
        || left.unboundDispatched!=right.unboundDispatched || left.unboundByType!=right.unboundByType || left.lastUnboundEntry!=right.lastUnboundEntry)return false;
    for(std::size_t index=0;index<netstorm::o::kExecutionNodeCapacity;++index)if(!SameNode(left.nodes[index],right.nodes[index]))return false; // 고정128슬롯만 읽고 pointer/게임 값을 조회하지 않는다.
    return true;
}
// 잘못된 NUL 종료도 버퍼 밖을 읽지 않고 검사한다.
template<std::size_t Size>
bool TextEquals(const std::array<char,Size>& actual,std::string_view expected) noexcept {
    if(expected.size()>=Size || actual[expected.size()]!='\0')return false;
    for(std::size_t index=0;index<expected.size();++index)if(actual[index]!=expected[index])return false; // 기대 길이 안의 보존된 원문 BYTE만 대조한다.
    return true;
}
} // namespace

// 최초 장부는 어떤 접속/guest/직접 진입이나 손실도 만들지 않는다.
TEST_CASE(PacketExecutionLedger_DefaultIsEmptyAndBounded) {
    const auto ledger=std::make_shared<Ledger>();const auto& snapshot=ledger->Read();const Node empty{};
    CHECK(snapshot.count==0 && snapshot.dropped==0 && snapshot.invalid==0 && !snapshot.overflow);
    CHECK(snapshot.guestCreateEntered==0 && snapshot.guestRegisterEntered==0 && snapshot.guestStartEntered==0 && snapshot.unboundDispatched==0 && snapshot.lastUnboundEntry==0);
    CHECK(std::size(snapshot.nodes)==128 && std::size(snapshot.unboundByType)==138);
    for(const auto& node:snapshot.nodes)CHECK(SameNode(node,empty)); // 사용하지 않은128개 기록도 모두 초기값이다.
    for(const auto count:snapshot.unboundByType)CHECK(count==0); // 연결 없는 타입별 계수에도 이전 Client 이력이 없다.
}

// 같은 token을 경로/접속 방향/닫힘 뒤에 재사용해도 새 세대이며 이전 기록을 덮지 않는다.
TEST_CASE(PacketExecutionLedger_OpenUsesUniqueGenerationAcrossChannelsAndTokenReuse) {
    const auto ledger=std::make_shared<Ledger>();const std::array<Channel,3> channels{Channel::Game,Channel::Lobby,Channel::Meta};
    for(std::size_t index=0;index<channels.size();++index) { // 서로 다른 Registry가 같은 token을 발급하는 실제 조건이다.
        const auto generation=ledger->Open(0x6d000001U,channels[index],index==1,index!=2);const auto& node=ledger->Read().nodes[index];
        CHECK(generation==index+1 && node.generation==generation && node.token==0x6d000001U && node.channel==channels[index]);
        CHECK(node.incoming==(index==1) && node.admissionRequired==(index!=2) && node.admissionReady==(index==2));
        CHECK(!node.rejected && !node.closed && node.nativeConnect==0 && node.connectPacketStored==0 && node.queued==0 && node.dispatched==0);
    }
    ledger->Record(1,Stage::NativeConnect);ledger->Record(1,Stage::Closed);const Node old=ledger->Read().nodes[0];
    CHECK(ledger->Open(0x6d000001U,Channel::Game,false,true)==4 && ledger->Read().count==4);
    CHECK(SameNode(old,ledger->Read().nodes[0]) && ledger->Read().nodes[3].generation==4 && !ledger->Read().nodes[3].closed);
    CHECK(ledger->Read().invalid==0 && ledger->Read().dropped==0 && !ledger->Read().overflow);
}

// 보관은 큐/본문 진입과 다르고 실제 선택 타입1/63h/마지막137을 각각 보존한다.
TEST_CASE(PacketExecutionLedger_StagesAndSelectedReceiverTypesRemainSeparate) {
    const auto ledger=std::make_shared<Ledger>();const auto generation=ledger->Open(7,Channel::Game,false,true);
    ledger->Record(generation,Stage::NativeConnect);ledger->Record(generation,Stage::NativeConnect);
    ledger->Record(generation,Stage::ConnectPacketStored);
    ledger->Record(generation,Stage::Queued,1,0x004e2f00U);ledger->Record(generation,Stage::Queued,0x63,0x004a7510U);ledger->Record(generation,Stage::Queued,137,0);
    ledger->Record(generation,Stage::Dispatched,0x63,0x004a7510U);ledger->Record(generation,Stage::Dispatched,1,0x004e2f00U);
    const auto& node=ledger->Read().nodes[0];CHECK(node.nativeConnect==2 && node.connectPacketStored==1 && node.queued==3 && node.dispatched==2);
    for(std::size_t type=0;type<netstorm::o::kExecutionTypeCount;++type) { // 전체 타입 배열에서 예상하지 않은 칸도 함께 검사한다.
        CHECK(node.queuedByType[type]==(type==1 || type==0x63 || type==137 ? 1U:0U));
        CHECK(node.dispatchedByType[type]==(type==1 || type==0x63 ? 1U:0U));
    }
    CHECK(node.lastQueuedEntry==0 && node.lastDispatchedEntry==0x004e2f00U && ledger->Read().invalid==0);
}

// Ready/거부/닫힘은 계수를 지우지 않으며 반복 닫힘과 거부도 최초 사실을 바꾸지 않는다.
TEST_CASE(PacketExecutionLedger_ReadyRejectAndCloseRetainEvidence) {
    const auto ledger=std::make_shared<Ledger>();const auto admitted=ledger->Open(11,Channel::Game,true,true);const auto rejected=ledger->Open(12,Channel::Lobby,true,true);
    ledger->Ready(admitted);ledger->Ready(admitted);ledger->Record(admitted,Stage::Queued,0x63,0x004a7510U);ledger->Record(admitted,Stage::Dispatched,0x63,0x004a7510U);
    ledger->Reject(rejected,"modContentMismatch","sample.mod");ledger->Record(admitted,Stage::Closed);ledger->Record(rejected,Stage::Closed);
    const Node acceptedBefore=ledger->Read().nodes[0],rejectedBefore=ledger->Read().nodes[1];
    ledger->Record(admitted,Stage::Closed);ledger->Record(rejected,Stage::Closed);ledger->Reject(rejected,"replacement-error","different.mod");
    CHECK(SameNode(acceptedBefore,ledger->Read().nodes[0]) && SameNode(rejectedBefore,ledger->Read().nodes[1]));
    CHECK(acceptedBefore.admissionReady && acceptedBefore.closed && !acceptedBefore.rejected && acceptedBefore.queued==1 && acceptedBefore.dispatched==1);
    CHECK(!rejectedBefore.admissionReady && rejectedBefore.rejected && rejectedBefore.closed && rejectedBefore.nativeConnect==0 && rejectedBefore.queued==0 && rejectedBefore.dispatched==0);
    CHECK(TextEquals(rejectedBefore.rejectionCode,"modContentMismatch") && TextEquals(rejectedBefore.rejectionId,"sample.mod") && ledger->Read().invalid==0);
}

// 모든 슬롯이 닫혀도 과거 증거를 재활용하지 않으며 초과 접속은0과 손실 계수를 남긴다.
TEST_CASE(PacketExecutionLedger_CapacityNeverOverwritesEvenClosedNodes) {
    const auto ledger=std::make_shared<Ledger>();
    for(std::size_t index=0;index<netstorm::o::kExecutionNodeCapacity;++index) { // 실제 비0 token으로 최초128세대를 끝까지 채운다.
        const auto generation=ledger->Open(static_cast<std::uint32_t>(index+1),Channel::Game,false,true);CHECK(generation==index+1);
        ledger->Record(generation,Stage::Queued,0x63,static_cast<std::uint32_t>(0x10000000U+index));ledger->Record(generation,Stage::Closed);
    }
    const auto before=std::make_unique<Snapshot>(ledger->Read()); // 큰 고정 장부 사본은 검사 스택 한도를 소비하지 않게 보유한다.
    CHECK(ledger->Open(129,Channel::Lobby,true,true)==0 && ledger->Open(130,Channel::Meta,false,false)==0);
    CHECK(ledger->Read().count==128 && ledger->Read().dropped==before->dropped+2);
    for(std::size_t index=0;index<netstorm::o::kExecutionNodeCapacity;++index)CHECK(SameNode(before->nodes[index],ledger->Read().nodes[index])); // 초과 입력이 어떤 과거 슬롯도 덮지 않는다.
    ledger->Record(1,Stage::Dispatched,0x63,0x004a7510U);CHECK(ledger->Read().nodes[0].dispatched==1 && ledger->Read().nodes[127].dispatched==0); // 용량 손실 뒤에도 기존 정확한 세대만 계속 기록한다.
}

//0/미발급/너무 큰 세대와 잘못된 enum은 정상 노드 계수를 바꾸지 않고 손실만 남긴다.
TEST_CASE(PacketExecutionLedger_InvalidGenerationAndEnumsCannotAliasValidNode) {
    const auto ledger=std::make_shared<Ledger>();const auto generation=ledger->Open(1,Channel::Game,false,true);const Node before=ledger->Read().nodes[0];
    for(const auto invalid:{std::uint64_t{0},std::uint64_t{2},std::numeric_limits<std::uint64_t>::max()}) { // 한 번도 발급되지 않은 세대만 각 입구에 공급한다.
        ledger->Record(invalid,Stage::NativeConnect);ledger->Record(invalid,Stage::Queued,0x63,0x004a7510U);ledger->Ready(invalid);ledger->Reject(invalid,"invalid-generation","sample.mod");
    }
    CHECK(ledger->Read().invalid==12 && SameNode(before,ledger->Read().nodes[0]));
    ledger->Record(generation,static_cast<Stage>(255),1,0x004e2f00U);CHECK(ledger->Read().invalid==13 && SameNode(before,ledger->Read().nodes[0]));
    CHECK(ledger->Open(0,Channel::Game,false,true)==0);CHECK(ledger->Open(2,static_cast<Channel>(255),false,true)==0);
    CHECK(ledger->Read().invalid==15 && ledger->Read().count==1 && SameNode(before,ledger->Read().nodes[0]));
    CHECK(ledger->Open(2,Channel::Meta,false,false)==2 && ledger->Read().count==2);
}

// 잘못된 타입도 실제 진입 전체 계수에서 숨기지 않고 타입 배열 대신 invalid로 표시한다.
TEST_CASE(PacketExecutionLedger_InvalidTypesRetainTotalEntryAttemptsWithoutIndexingArrays) {
    const auto ledger=std::make_shared<Ledger>();const auto generation=ledger->Open(3,Channel::Game,true,true);
    for(const auto type:{0U,138U,std::numeric_limits<std::uint32_t>::max()}) { //0과 상한 바로 뒤와 최댓값 모두 배열 밖이다.
        ledger->Record(generation,Stage::Queued,type,0x004a7510U);ledger->Record(generation,Stage::Dispatched,type,0x004a7510U);
    }
    const auto& node=ledger->Read().nodes[0];CHECK(node.queued==3 && node.dispatched==3 && ledger->Read().invalid==6 && node.nativeConnect==0 && node.connectPacketStored==0);
    for(std::size_t type=0;type<netstorm::o::kExecutionTypeCount;++type)CHECK(node.queuedByType[type]==0 && node.dispatchedByType[type]==0); // 무효 타입이 인접한 다른 계수로 절삭되지 않는다.
}

// 최대63/64BYTE는 그대로 저장하고 그 이상은 NUL로 안전 절단하며 invalid를 남긴다.
TEST_CASE(PacketExecutionLedger_RejectionStringsPreserveFirstReasonAndFlagTruncation) {
    const auto ledger=std::make_shared<Ledger>();const auto first=ledger->Open(1,Channel::Lobby,true,true);const auto second=ledger->Open(2,Channel::Game,false,true);
    const std::string code(63,'c'),id(64,'i');ledger->Reject(first,code,id);
    CHECK(ledger->Read().invalid==0 && ledger->Read().nodes[0].rejected && TextEquals(ledger->Read().nodes[0].rejectionCode,code) && TextEquals(ledger->Read().nodes[0].rejectionId,id));
    const std::string longCode(64,'x'),longId(65,'y');ledger->Reject(second,longCode,longId);
    const auto& node=ledger->Read().nodes[1];CHECK(node.rejected && ledger->Read().invalid>0 && TextEquals(node.rejectionCode,std::string(63,'x')) && TextEquals(node.rejectionId,std::string(64,'y')));
    const auto invalid=ledger->Read().invalid;ledger->Reject(first,"later","later.mod");CHECK(ledger->Read().invalid==invalid && TextEquals(ledger->Read().nodes[0].rejectionCode,code) && TextEquals(ledger->Read().nodes[0].rejectionId,id));
}

// guest 진입 누계는 접속 세대/닫힘/거부나 handle 반납으로 현재0처럼 사라지지 않는다.
TEST_CASE(PacketExecutionLedger_GuestCountersSurviveConnectionCleanupAndNewGeneration) {
    const auto ledger=std::make_shared<Ledger>();ledger->GuestCreate();ledger->GuestCreate();ledger->GuestCreate();ledger->GuestRegister();ledger->GuestRegister();ledger->GuestStart();
    const auto old=ledger->Open(9,Channel::Game,false,true);ledger->Reject(old,"modRuntimeMismatch","");ledger->Record(old,Stage::Closed);
    { const Mark previous{ledger,old};previous.Record(Stage::Closed); } // VM/전송의 짧은 handle 수명을 끝내도 Client 장부는 보존된다.
    const auto next=ledger->Open(9,Channel::Lobby,false,true);ledger->Ready(next);ledger->Record(next,Stage::Closed);
    CHECK(ledger->Read().guestCreateEntered==3 && ledger->Read().guestRegisterEntered==2 && ledger->Read().guestStartEntered==1 && ledger->Read().count==2);
    ledger->GuestCreate();ledger->GuestRegister();ledger->GuestStart();CHECK(ledger->Read().guestCreateEntered==4 && ledger->Read().guestRegisterEntered==3 && ledger->Read().guestStartEntered==2 && ledger->Read().invalid==0);
}

// 연결 없는 실제 직접 호출도 전체/선택 타입/F를 기록하고 무효 타입 진입은 누락하지 않는다.
TEST_CASE(PacketExecutionLedger_UnboundDispatchRetainsAllEntryAttempts) {
    const auto ledger=std::make_shared<Ledger>();
    ledger->UnboundDispatch(1,0x004e2f00U);ledger->UnboundDispatch(0x63,0x004a7510U);ledger->UnboundDispatch(137,0);
    CHECK(ledger->Read().unboundDispatched==3 && ledger->Read().lastUnboundEntry==0 && ledger->Read().count==0);
    for(std::size_t type=0;type<netstorm::o::kExecutionTypeCount;++type)CHECK(ledger->Read().unboundByType[type]==(type==1 || type==0x63 || type==137 ? 1U:0U)); // 정상 범위의 실제 선택 타입만 자기 칸을 올린다.
    for(const auto type:{0U,138U,std::numeric_limits<std::uint32_t>::max()})ledger->UnboundDispatch(type,0x004a7510U); // 잘못된 타입도 전체 진입 수에는 세 번 모두 남긴다.
    CHECK(ledger->Read().unboundDispatched==6 && ledger->Read().invalid==3 && ledger->Read().count==0);
    CHECK(ledger->Read().unboundByType[0]==0 && ledger->Read().unboundByType[1]==1 && ledger->Read().unboundByType[0x63]==1 && ledger->Read().unboundByType[137]==1);
}

// Read는 같은 const 고정 뷰를 반환하며 반복 조회가 과거 기록/손실/guest/문자열을 바꾸지 않는다.
TEST_CASE(PacketExecutionLedger_ReadIsPureAndPreservesEveryPublicField) {
    const auto ledger=std::make_shared<Ledger>();const auto generation=ledger->Open(22,Channel::Meta,true,true);ledger->Ready(generation);
    ledger->Record(generation,Stage::NativeConnect);ledger->Record(generation,Stage::ConnectPacketStored);ledger->Record(generation,Stage::Queued,0x63,0x004a7510U);ledger->Record(generation,Stage::Dispatched,1,0x004e2f00U);
    ledger->Reject(generation,"retained-reason","retained.mod");ledger->Record(generation,Stage::Closed);ledger->GuestCreate();ledger->GuestRegister();ledger->GuestStart();ledger->UnboundDispatch(0x63,0x004a7510U);ledger->Ready(0);
    const auto before=std::make_unique<Snapshot>(ledger->Read());const auto* address=&ledger->Read();const Ledger& readOnly=*ledger;
    for(unsigned index=0;index<100;++index)CHECK(&readOnly.Read()==address && SameSnapshot(*before,readOnly.Read())); //100회 읽기는 계수/문자열/미사용 슬롯을 소비하거나 재생성하지 않는다.
}

// 빈 handle은 기존 독립 전송의 무효과이며 복사한 정상 handle은 정확한 최초 세대만 갱신한다.
TEST_CASE(PacketExecutionLedger_MarksRouteToOriginalGenerationAndIgnoreMissingLedger) {
    const auto ledger=std::make_shared<Ledger>();const auto generation=ledger->Open(5,Channel::Game,false,true);const Mark first{ledger,generation};const Mark copy=first;const Mark empty{};
    empty.Record(Stage::Queued,0x63,0x004a7510U);empty.Ready();empty.Reject("ignored","ignored.mod");CHECK(ledger->Read().invalid==0 && ledger->Read().nodes[0].queued==0);
    first.Ready();copy.Record(Stage::Queued,0x63,0x004a7510U);first.Record(Stage::Dispatched,0x63,0x004a7510U);copy.Record(Stage::Closed);
    CHECK(ledger->Open(5,Channel::Game,false,true)==2);copy.Record(Stage::Dispatched,1,0x004e2f00U);
    CHECK(ledger->Read().nodes[0].admissionReady && ledger->Read().nodes[0].closed && ledger->Read().nodes[0].queued==1 && ledger->Read().nodes[0].dispatched==2 && ledger->Read().nodes[1].dispatched==0);
    const Mark invalid{ledger,0};invalid.Record(Stage::Queued,0x63,0x004a7510U);invalid.Ready();invalid.Reject("invalid","invalid.mod");CHECK(ledger->Read().invalid==3 && ledger->Read().nodes[0].queued==1);
}

// Client의 원래 참조가 사라져도 대기 handle이 같은 장부를 보유하고 마지막 handle에서만 반납한다.
TEST_CASE(PacketExecutionLedger_MarkKeepsLedgerAliveUntilLastHandleRelease) {
    auto owner=std::make_shared<Ledger>();const auto generation=owner->Open(44,Channel::Game,true,true);const std::weak_ptr<Ledger> weak=owner;
    {
        const Mark mark{owner,generation};const Mark copy=mark;owner.reset();CHECK(!weak.expired());
        mark.Reject("modVersionMismatch","sample.mod");copy.Record(Stage::Closed);copy.Record(Stage::Dispatched,0x63,0x004a7510U);
        const auto retained=weak.lock();CHECK(retained && retained->Read().nodes[0].rejected && retained->Read().nodes[0].closed && retained->Read().nodes[0].dispatched==1);
    }
    CHECK(weak.expired());
}
