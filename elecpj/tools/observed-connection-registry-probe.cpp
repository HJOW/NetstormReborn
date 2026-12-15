// 창 없는 실제 C++ Registry에서 초기 및 명시된 연결 관계를 관측한다.
#include "observed-connection-registry.h"
#include "o/RawConnectionRegistry.h"
#include <fcntl.h>
#include <io.h>
#include <iostream>

// 두 실제 노드와 동일/미등록/NULL 토큰을 구분해 기록한다.
int main() {
    _setmode(_fileno(stdout),_O_BINARY); // Windows 출력의 개행 변환을 막는다.
    netstorm::o::RawConnectionRegistry registry;netstorm::o::PacketConnection a,b;
    std::cout << netstorm::observation::DumpObservedConnectionRegistry(registry);
    const auto first=registry.Track(a,[]{},[]{}),second=registry.Track(b,[]{},[]{}); // 외부 장치를 호출하지 않는 독립 노드다.
    registry.Register(9,first);auto state=registry.Cleanup();state.pending[1]=first;state.pending[2]=second;state.pending[3]=0xdeadbeefU;state.pendingCount=3;state.synchronization=first;state.buffers[3]=0xabcdef01U;
    a.flags=0x80000001U;a.sender=9;a.received=0x80000002U;a.heartbeat=0x80000003U;a.depth=4;a.delayed=true;
    b.flags=0x90000001U;b.sender=0xfffffff7U;b.received=0x90000002U;b.heartbeat=0x90000003U;b.depth=5;
    for(std::size_t i=0;i<a.address.size();++i) {a.address[i]=static_cast<std::uint8_t>(i*7);b.address[i]=static_cast<std::uint8_t>(255-i*5);} // 각각 다른 주소 물리20BYTE다.
    std::cout << netstorm::observation::DumpObservedConnectionRegistry(registry);
}
