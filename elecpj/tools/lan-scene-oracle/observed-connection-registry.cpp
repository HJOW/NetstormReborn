// 연결표의 현재 token과 생존 노드만 읽으며 소켓/시각/송신 장치를 호출하지 않는다.
#include "observed-connection-registry.h"
#include <array>
#include <cstdint>
#include <cstring>
#include <functional>
#include <memory>
#include <span>
#include <sstream>
#include <vector>
// 지연 큐의 비공개 ring 위치만 읽기 위해 표준 헤더를 먼저 포함한 뒤 접근 지정만 연다(관측 전용 TU이며 제품 소스/라이브러리는 바꾸지 않는다).
#define private public
#include "o/RawPacketDelay.h"
#undef private
#include "o/RawConnectionRegistry.h"

namespace netstorm::o { // 원래 RawPacketDelay.cpp의 비공개 Entry와 같은 레이아웃이며 관측 전용 TU가 읽기만 한다.
struct RawPacketDelayQueue::Entry {
    std::uint32_t sender{};std::shared_ptr<const CanonicalPacketReceiver> receiver;std::vector<std::uint8_t> packet;double deadline{};std::array<std::uint8_t,20> address{};
    PacketConnection* connection{};PacketExecutionMark execution;std::uint32_t selectedType{};
};
}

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
// 지연 큐의 현재 대기 수다. ring의 쓰기/읽기 위치 차이이며 큐가 없으면 '-'다(E2895: 존재만 보던 관측에 대기 수를 더한다).
std::size_t DelayPending(const o::RawPacketDelayQueue& queue) {
    const auto capacity=queue.ring_.size();return capacity ? (queue.write_+capacity-queue.read_)%capacity : 0;
}
// 지연 큐의 대기 항목을 읽기 순서로 `sender:selectedType:deadline비트16hex:packet hex`로 쓰고 쉼표로 잇는다. 비어 있으면 '-'다(E2895 판 3의 열14).
void DelayContent(std::ostringstream& out,const o::RawPacketDelayQueue& queue) {
    constexpr char digits[]="0123456789abcdef";
    const auto capacity=queue.ring_.size();bool first=true;
    for(std::size_t index=queue.read_;capacity && index!=queue.write_;index=(index+1)%capacity) {
        const auto& entry=queue.ring_[index];if(!entry) continue;
        if(!first) out << ',';first=false;
        std::uint64_t bits=0;std::memcpy(&bits,&entry->deadline,sizeof bits);
        out << entry->sender << ':' << entry->selectedType << ':';
        for(int shift=60;shift>=0;shift-=4) out << digits[(bits>>shift)&15];
        out << ':';for(const auto byte:entry->packet) out << digits[byte>>4] << digits[byte&15];
    }
    if(first) out << '-';
}
// NULL·미등록·살아 있는 노드의 raw token과 현재 필드를 구별한다.
void Node(std::ostringstream& out,const o::RawConnectionRegistry& registry,const char* kind,std::size_t index,std::uint32_t token) {
    out << "node\t" << kind << '\t' << index << '\t' << token << '\t';
    if(!token) {out << "0\t-\t-\t-\t-\t-\t-\t-\t-\t-\t-\n";return;}
    if(!registry.Owns(token)) {out << "1\t-\t-\t-\t-\t-\t-\t-\t-\t-\t-\n";return;}
    const auto& node=registry.Node(token); // 조회만 하며 수명·장치를 실행하지 않는다.
    out << "2\t" << node.flags << '\t' << node.sender << '\t' << node.received << '\t' << node.heartbeat << '\t' << node.depth << '\t' << static_cast<unsigned>(node.delayed) << '\t' << static_cast<unsigned>(bool(node.delayQueue)) << '\t';
    Address(out,node.address);out << '\t';if(node.delayQueue) {out << DelayPending(*node.delayQueue) << '\t';DelayContent(out,*node.delayQueue);} else out << "-\t-";out << '\n'; // 열13은 지연 큐 대기 수, 열14는 대기 항목 내용이다.
}
}
// 22 연결·22 버퍼·32 pending, 동기화와 각 현재 노드의 관계를 모두 보존한다.
std::string DumpObservedConnectionRegistry(o::RawConnectionRegistry& registry) {
    const auto view=registry.Cleanup(); // 같은 실제 표의 참조만 대여하며 초기화하지 않는다.
    std::ostringstream out;out << "netstorm_connection_registry\t3\n";
    Words(out,"transceivers",view.transceivers);Words(out,"buffers",view.buffers);Words(out,"pending",view.pending);
    out << "registryMeta\t" << view.pendingCount << '\t' << view.synchronization << '\n';
    for(std::size_t i=0;i<view.transceivers.size();++i) Node(out,registry,"transceiver",i,view.transceivers[i]); // 실제 양수표를 차례대로 확인한다.
    for(std::size_t i=0;i<view.pending.size();++i) Node(out,registry,"pending",i,view.pending[i]); // 0번까지 포함한 실제 pending 표다.
    Node(out,registry,"sync",0,view.synchronization); // 표 밖의 생존 동기화 노드도 별도로 보존한다.
    return out.str();
}
}
