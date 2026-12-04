// Client 수명의66h canonical F를 실제 현재 local/연결 주소/UI Run에 연결한다. Meta/World 상태를 수신 조건으로 추가하지 않는다.
import {localServerDiscoveryGlobals,receiveLocalServerDiscovery} from './local-server-discovery.js';

// 원문 CampaignPeerAddressText의 실제 IPv4/wildcard와 포트다. DNS/SPX 성공을 만들지 않는다.
export function localServerPeerAddress(address) { if(!(address instanceof Uint8Array)||address.length!==20)throw new RangeError('현재 검색 주소의 실제20BYTE 부족');if((address[0]|address[1]<<8)===6)throw new Error('로컬 검색의 SPX 주소는 범위 밖입니다.');const ip=address[4]===0&&address[5]===0&&address[6]===0&&address[7]===0?'*':Array.from(address.subarray(4,8)).join('.');return ip+':'+((address[2]<<8)|address[3]); }
// 같은 Client만 캡처하고 canonical 호출마다 현재 local/연결표/선택한 UI를 다시 읽는다.
export function installClientLocalServerDiscovery(client,dispatch) {
    dispatch.observe(0x66,()=>{});dispatch.version(0x66,1,0);dispatch.requireLength(0x66,12);
    dispatch.registerCanonicalDirect(0x66,0x004b8a10,(sender,_connection,packet)=>{const local=client.localStateGlobals();receiveLocalServerDiscovery(local.state(),localServerDiscoveryGlobals(local),sender,packet,{wall:()=>client.wallSeconds(),peerAddress:(id)=>localServerPeerAddress(client.connectionGlobals().address(id|0)),processState:()=>{const menu=client.menu();if(typeof menu?.runNativePacketState!=='function')throw new Error('66h 현재 State Run의 실제 UI 없음');menu.runNativePacketState();}});});
}
