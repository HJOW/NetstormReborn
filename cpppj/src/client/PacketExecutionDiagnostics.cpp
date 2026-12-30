// bounded 장부의 값만 복사하며 살아 있는 World/소켓을 다시 조회하지 않는다.
#include "client/PacketExecutionDiagnostics.h"
#include "o/PacketExecutionLedger.h"
#include <utility>

namespace netstorm::client { // JSON 할당은 보고 단계에만 있고 Native 기록 경계에는 없다.
namespace { // 고정 enum/배열을 공개 가능한 작은 값 목록으로 바꾼다.
const char* ChannelName(o::PacketExecutionChannel channel) noexcept { switch(channel){case o::PacketExecutionChannel::Game:return "game";case o::PacketExecutionChannel::Lobby:return "lobby";case o::PacketExecutionChannel::Meta:return "meta";}return "unknown"; } // 알려지지 않은 경로도 정상 게임으로 추정하지 않는다.
// 타입별 실행 횟수 배열에서 0이 아닌 항목만 JSON 목록으로 만든다.
platform::Json Types(const std::array<std::uint64_t,o::kExecutionTypeCount>& counts) {
    auto result=platform::Json::MakeArray();for(std::size_t type=1;type<counts.size();++type)if(counts[type])result.Push(platform::Json::MakeObject().Set("type",std::uint32_t(type)).Set("count",counts[type])); // 실제 양수 항목만 타입 번호순으로 복사한다.
    return result;
} // 전체 계수0과 희소 타입별 계수를 따로 비교할 수 있다.
}
// 패킷 실행 장부의 노드 기록을 진단용 JSON으로 만든다.
platform::Json PacketExecutionDiagnostics(const o::PacketExecutionLedger& ledger) {
    using platform::Json;const auto& state=ledger.Read();auto nodes=Json::MakeArray();
    for(std::size_t index=0;index<state.count;++index){ // 원래 발급 순서이며 닫힌/거부된 노드도 제거하지 않는다.
        const auto& node=state.nodes[index];nodes.Push(Json::MakeObject().Set("generation",node.generation).Set("token",node.token).Set("channel",ChannelName(node.channel)).Set("incoming",node.incoming)
            .Set("admissionRequired",node.admissionRequired).Set("admissionReady",node.admissionReady).Set("rejected",node.rejected).Set("closed",node.closed)
            .Set("rejectionCode",node.rejectionCode.data()).Set("rejectionId",node.rejectionId.data()).Set("nativeConnect",node.nativeConnect).Set("connectPacketStored",node.connectPacketStored)
            .Set("queued",node.queued).Set("dispatched",node.dispatched).Set("queuedByType",Types(node.queuedByType)).Set("dispatchedByType",Types(node.dispatchedByType))
            .Set("lastQueuedEntry",node.lastQueuedEntry).Set("lastDispatchedEntry",node.lastDispatchedEntry));
    }
    return Json::MakeObject().Set("version",1).Set("capacity",std::uint32_t(o::kExecutionNodeCapacity)).Set("typeCount",std::uint32_t(o::kExecutionTypeCount)).Set("count",std::uint64_t(state.count))
        .Set("dropped",state.dropped).Set("invalid",state.invalid).Set("overflow",state.overflow).Set("guestCreateEntered",state.guestCreateEntered).Set("guestRegisterEntered",state.guestRegisterEntered).Set("guestStartEntered",state.guestStartEntered)
        .Set("unboundDispatched",state.unboundDispatched).Set("unboundByType",Types(state.unboundByType)).Set("lastUnboundEntry",state.lastUnboundEntry).Set("nodes",std::move(nodes));
} // 같은 보고를 반복해도 세대/계수/게임 상태는 변하지 않는다.
} // namespace netstorm::client
