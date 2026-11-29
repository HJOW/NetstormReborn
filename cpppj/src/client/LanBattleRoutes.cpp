// 광고 경로는 네트워크/파일/게임 RNG 없이 검증하고 subscriber로만 조회한다.
#include "client/LanBattleRoutes.h"
#include <algorithm>
#include <stdexcept>

namespace netstorm::client { // Native owner 번호나 ephemeral 포트로 subscriber를 추정하지 않는다.
namespace { // 생성 전에 완성한 불변 목록만 공개한다.
// 원문 참가자 상한과 실제 ID/광고 포트의 범위를 검증하고 정렬한 값 사본을 돌려준다.
std::vector<LanBattleRoute> ValidateRoutes(std::span<const std::pair<std::uint32_t,std::uint32_t>> input) {
    if(input.size()>8)throw std::invalid_argument("LAN routes exceed eight participants");
    std::vector<LanBattleRoute> result;result.reserve(input.size()); // 호출자의 저장소와 수명을 공유하지 않는 목록이다.
    for(const auto& [subscriber,port]:input) { // 포트를 uint16로 절삭하기 전에 넓은 입력을 검사한다.
        if(!subscriber||!port||port>65535)throw std::invalid_argument("Invalid LAN route subscriber/port");
        result.push_back({subscriber,static_cast<std::uint16_t>(port)});
    }
    std::sort(result.begin(),result.end(),[](const auto& left,const auto& right){return left.subscriber<right.subscriber;}); // 고유 subscriber 순서의 안정된 목록을 제공한다.
    for(std::size_t index=1;index<result.size();++index) { // 같은 포트를 쓰는 다른 PC는 허용하고 같은 ID의 중복만 거부한다.
        if(result[index-1].subscriber==result[index].subscriber)throw std::invalid_argument("Duplicate LAN route subscriber");
    }
    return result;
}
} // namespace
// 검증 실패는 불완전한 목록을 외부에 게시하지 않는다.
LanBattleRoutes::LanBattleRoutes(std::span<const std::pair<std::uint32_t,std::uint32_t>> entries):entries_(ValidateRoutes(entries)) {}
// 기존 후보의 실제 subscriber 하나만 이진 검색한다.
std::optional<std::uint16_t> LanBattleRoutes::Find(std::uint32_t subscriber) const {
    const auto found=std::lower_bound(entries_.begin(),entries_.end(),subscriber,[](const auto& route,std::uint32_t id){return route.subscriber<id;}); // 후보/Player/주소를 변경하지 않는 순수 조회다.
    if(found==entries_.end()||found->subscriber!=subscriber)return std::nullopt;
    return found->port;
}
// 원본 전투나 자료가 없는 기존 ID는 종전 로컬 설정 기반 fallback을 유지한다.
std::uint32_t LanBattleRoutes::Resolve(std::uint32_t subscriber,std::uint32_t nativePort) const { const auto port=Find(subscriber);return port?static_cast<std::uint32_t>(*port):nativePort; }
// 읽기 뷰에서 경로를 교체하거나 새 ID를 추가할 수 없다.
std::span<const LanBattleRoute> LanBattleRoutes::Entries() const { return entries_; }
} // namespace netstorm::client
