// 독립 C++ Registry 프로브와 같은 공개 입력을 실제 JS 등록소에 쓴다.
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';

// 두 노드와 alias·미등록 token을 구성하며 장치 callback을 실행하지 않는다.
export function applyConnectionRegistryInput(registry) {
    const a=new PacketConnection(),b=new PacketConnection();
    const first=registry.track(a,()=>{},()=>{}),second=registry.track(b,()=>{},()=>{}); // 수명 장치는 테스트 범위에서 호출하지 않는다.
    registry.register(9,first);const state=registry.cleanup();state.pending[1]=first;state.pending[2]=second;state.pending[3]=0xdeadbeef;state.pendingCount.value=3;state.synchronization.value=first;state.buffers[3]=0xabcdef01;
    Object.assign(a,{flags:0x80000001,sender:9,received:0x80000002,heartbeat:0x80000003,depth:4,delayed:true});
    Object.assign(b,{flags:0x90000001,sender:0xfffffff7,received:0x90000002,heartbeat:0x90000003,depth:5});
    for(let i=0;i<a.address.length;i+=1) {a.address[i]=i*7;b.address[i]=255-i*5;} // 20BYTE 주소의 전체 물리다.
}
