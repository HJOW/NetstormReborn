// 고정 장부의 계수만 바꾸며 Native/guest 실행을 호출하거나 오류를 전파하지 않는다.
#include "o/PacketExecutionLedger.h"
#include <algorithm>
#include <limits>

namespace netstorm::o { // 외부 파일/시계/난수/오류 상태를 조회하지 않는다.
void PacketExecutionLedger::Increment(std::uint64_t& value) noexcept { if(value==std::numeric_limits<std::uint64_t>::max())state_.overflow=true;else ++value; } // 모든 계수에 같은 포화 정책을 쓴다.
PacketExecutionNode* PacketExecutionLedger::Find(std::uint64_t generation) noexcept { if(!generation||generation>state_.count){Increment(state_.invalid);return nullptr;}return &state_.nodes[static_cast<std::size_t>(generation-1)]; } // 삭제/재발급이 없어 인덱스로 검증한다.
bool PacketExecutionLedger::Type(std::uint32_t type) noexcept { if(!type||type>=kExecutionTypeCount){Increment(state_.invalid);return false;}return true; } // 잘못된 타입도 손실로 공개한다.
std::uint64_t PacketExecutionLedger::Open(std::uint32_t token,PacketExecutionChannel channel,bool incoming,bool admissionRequired) noexcept {
    if(!token||(channel!=PacketExecutionChannel::Game&&channel!=PacketExecutionChannel::Lobby&&channel!=PacketExecutionChannel::Meta)){Increment(state_.invalid);return 0;}
    if(state_.count==state_.nodes.size()){Increment(state_.dropped);return 0;}
    auto& node=state_.nodes[state_.count++];node.generation=state_.count;node.token=token;node.channel=channel;node.incoming=incoming;node.admissionRequired=admissionRequired;node.admissionReady=!admissionRequired;return node.generation;
} // 별도 registry의 같은 token에도 새 세대를 준다.
void PacketExecutionLedger::Record(std::uint64_t generation,PacketExecutionStage stage,std::uint32_t type,std::uint32_t nativeEntry) noexcept {
    const auto node=Find(generation);if(!node)return;
    switch(stage){
        case PacketExecutionStage::NativeConnect:Increment(node->nativeConnect);break;
        case PacketExecutionStage::ConnectPacketStored:Increment(node->connectPacketStored);break;
        case PacketExecutionStage::Queued:Increment(node->queued);if(Type(type))Increment(node->queuedByType[type]);node->lastQueuedEntry=nativeEntry;break;
        case PacketExecutionStage::Dispatched:Increment(node->dispatched);if(Type(type))Increment(node->dispatchedByType[type]);node->lastDispatchedEntry=nativeEntry;break;
        case PacketExecutionStage::Closed:node->closed=true;break;
        default:Increment(state_.invalid);break;
    }
} // 타입 불명도 실제 전체 진입 계수는 먼저 증가한다.
void PacketExecutionLedger::Ready(std::uint64_t generation) noexcept { if(const auto node=Find(generation))node->admissionReady=true; } // 기존 거부/닫힘은 지우지 않는다.
void PacketExecutionLedger::Reject(std::uint64_t generation,std::string_view code,std::string_view id) noexcept {
    const auto node=Find(generation);if(!node||node->rejected)return;node->rejected=true;
    if(code.size()>=node->rejectionCode.size()||id.size()>=node->rejectionId.size())Increment(state_.invalid);
    for(std::size_t index=0;index<std::min(code.size(),node->rejectionCode.size()-1);++index)node->rejectionCode[index]=code[index]; // 비어 있는 string_view도 역참조하지 않고 유효 접두만 복사한다.
    for(std::size_t index=0;index<std::min(id.size(),node->rejectionId.size()-1);++index)node->rejectionId[index]=id[index]; // 기존 NUL 끝을 보존하며 최대64BYTE ID만 기록한다.
} // 초기0 배열의 마지막 NUL을 유지하고 최초 이유만 보관한다.
void PacketExecutionLedger::GuestRegister() noexcept { Increment(state_.guestRegisterEntered); } // 예외/즉시 중지도 실제 진입을 취소하지 않는다.
void PacketExecutionLedger::GuestCreate() noexcept { Increment(state_.guestCreateEntered); } // runtime 생성 실패도 VM 부재 증거로 숨기지 않는다.
void PacketExecutionLedger::GuestStart() noexcept { Increment(state_.guestStartEntered); } // 같은 모드의 새 세션도 별도 진입이다.
void PacketExecutionLedger::UnboundDispatch(std::uint32_t type,std::uint32_t nativeEntry) noexcept { Increment(state_.unboundDispatched);if(Type(type))Increment(state_.unboundByType[type]);state_.lastUnboundEntry=nativeEntry; } // 연결 없는 직접 호출도 생략하지 않는다.
const PacketExecutionSnapshot& PacketExecutionLedger::Read() const noexcept { return state_; } // 보고를 읽어도 계수/세대가 변하지 않는다.
void PacketExecutionMark::Record(PacketExecutionStage stage,std::uint32_t type,std::uint32_t nativeEntry) const noexcept { if(ledger)ledger->Record(generation,stage,type,nativeEntry); } // 빈 장치는 기존 실행 그대로다.
void PacketExecutionMark::Ready() const noexcept { if(ledger)ledger->Ready(generation); } // 실제 노드의 같은 장부만 사용한다.
void PacketExecutionMark::Reject(std::string_view code,std::string_view id) const noexcept { if(ledger)ledger->Reject(generation,code,id); } // 외부 callback을 실행하지 않는다.
} // namespace netstorm::o
