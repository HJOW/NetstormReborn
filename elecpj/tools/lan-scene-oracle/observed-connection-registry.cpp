// 연결표의 현재 token과 생존 노드만 읽으며 소켓/시각/송신 장치를 호출하지 않는다.
#include "observed-connection-registry.h"
#include "o/RawConnectionRegistry.h"
#include <cstdint>
#include <sstream>

namespace netstorm::observation { // 실제 Registry의 짧은 비소유 보기를 사용한다.
namespace {
// 현재 DWORD 표를 원래 순서로 쓴다.
template<class Values> void Words(std::ostringstream& out,const char* name,const Values& values) {
    out << name;for(const auto value:values) out << '\t' << value;out << '\n'; // 모든 칸의 raw token이다.
}
// 주소20BYTE를 원문 순서의 소문자 hex로 쓴다.
void Address(std::ostringstream& out,const std::array<std::uint8_t,20>& bytes) {
    constexpr char digits[]="0123456789abcdef";
    for(const auto byte:bytes) out << digits[byte>>4] << digits[byte&15]; // 포트/주소를 새로 조회하지 않는다.
}
// NULL·미등록·살아 있는 노드의 raw token과 현재 필드를 구별한다.
void Node(std::ostringstream& out,const o::RawConnectionRegistry& registry,const char* kind,std::size_t index,std::uint32_t token) {
    out << "node\t" << kind << '\t' << index << '\t' << token << '\t';
    if(!token) {out << "0\t-\t-\t-\t-\t-\t-\t-\t-\n";return;}
    if(!registry.Owns(token)) {out << "1\t-\t-\t-\t-\t-\t-\t-\t-\n";return;}
    const auto& node=registry.Node(token); // 조회만 하며 수명·장치를 실행하지 않는다.
    out << "2\t" << node.flags << '\t' << node.sender << '\t' << node.received << '\t' << node.heartbeat << '\t' << node.depth << '\t' << static_cast<unsigned>(node.delayed) << '\t' << static_cast<unsigned>(bool(node.delayQueue)) << '\t';
    Address(out,node.address);out << '\n';
}
}
// 22 연결·22 버퍼·32 pending, 동기화와 각 현재 노드의 관계를 모두 보존한다.
std::string DumpObservedConnectionRegistry(o::RawConnectionRegistry& registry) {
    const auto view=registry.Cleanup(); // 같은 실제 표의 참조만 대여하며 초기화하지 않는다.
    std::ostringstream out;out << "netstorm_connection_registry\t1\n";
    Words(out,"transceivers",view.transceivers);Words(out,"buffers",view.buffers);Words(out,"pending",view.pending);
    out << "registryMeta\t" << view.pendingCount << '\t' << view.synchronization << '\n';
    for(std::size_t i=0;i<view.transceivers.size();++i) Node(out,registry,"transceiver",i,view.transceivers[i]); // 실제 양수표를 차례대로 확인한다.
    for(std::size_t i=0;i<view.pending.size();++i) Node(out,registry,"pending",i,view.pending[i]); // 0번까지 포함한 실제 pending 표다.
    Node(out,registry,"sync",0,view.synchronization); // 표 밖의 생존 동기화 노드도 별도로 보존한다.
    return out.str();
}
}
