// thread별 관측을 JSON 사본으로 바꾸며 조회로 수집 범위/순서를 바꾸지 않는다.
#include "client/BridgeRecoveryDiagnostics.h"
#include "o/RawBridgeObservation.h"

namespace netstorm::client { // MCP가 게임 스레드에서만 호출하는 관측 인터페이스다.
namespace { // enum 값은 사람이 읽는 이름으로만 변환하고 추론한 게임 상태를 넣지 않는다.
// 다리 관측 단계 enum을 사람이 읽는 이름 문자열로 바꾸며 모르는 값은 unknown이다.
const char* ObservationStageName(o::BridgeObservationStage stage){switch(stage){
    case o::BridgeObservationStage::Written:return "written";case o::BridgeObservationStage::Received:return "received";case o::BridgeObservationStage::Popped:return "popped";
    case o::BridgeObservationStage::DecayBegin:return "decayBegin";case o::BridgeObservationStage::DecayEnd:return "decayEnd";case o::BridgeObservationStage::Destroyed:return "destroyed";
    }return "unknown";
} // 고정 enum 외의 바이트도 관측 실패 이름으로만 표시한다.
}
bool SetBridgeRecoveryWatch(const platform::Json& sid){if(sid.GetKind()!=platform::Json::Kind::Integer||sid.AsInt()<0||sid.AsInt()>65535)return false;o::RawBridgeObservation::Watch(static_cast<std::uint16_t>(sid.AsInt()));return true;} // 관측 설정만 바꾸며 해당 SID의 존재/TYPE를 조회하지 않는다.
// 다리 회복 관측 장부의 사본을 오래된 순서의 사건 목록 JSON으로 만들어 돌려준다.
platform::Json BridgeRecoveryDiagnostics(){
    using platform::Json;const auto copy=o::RawBridgeObservation::Read();if(!copy.watchedSid)return {};
    auto events=Json::MakeArray();for(std::size_t index=0;index<copy.count;++index){ // 고정 사본의 유효 행만 오래된 순서로 변환한다.
        const auto& row=copy.events[index];events.Push(Json::MakeObject().Set("sequence",row.sequence).Set("stage",ObservationStageName(row.stage)).Set("sid",std::uint32_t(row.sid)).Set("word",std::uint32_t(row.word)).Set("frame",row.frame).Set("target",row.target).Set("flags",row.flags).Set("gameSeconds",row.gameSeconds).Set("frameBoss",row.boss).Set("frameServer",row.server));
    }
    return Json::MakeObject().Set("watchedSid",std::uint32_t(copy.watchedSid)).Set("written",copy.written).Set("overwritten",copy.overwritten).Set("invalid",copy.invalid).Set("events",std::move(events));
} // 프레임 문맥은 호출자가 이미 읽은 메모리값이며 이 보고는 시각을 전진시키지 않는다.
} // namespace netstorm::client
