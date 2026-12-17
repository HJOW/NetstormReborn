// 24h 전투 제거를 현재 Client의 CS·Rig에 연결한다.
import {receiveNativeMetaBattleRemove} from './native-meta-battle-remove.js';
import {leaveNativeIslandRig} from './native-island-rig.js';

// 메타 관문과 CS 진단 뒤 같은 Rig 이탈과 현재 진단 장치만 선택한다.
export function receiveClientMetaBattleRemove(client,packet){
 const surface=client.surfaceStorage();if(!surface.ownerMode.challenge)return;const challenge=client.challengeGlobals();if(!challenge.current)surface.assertDisplay('CS','.\\State.cpp',0xcdd);
 receiveNativeMetaBattleRemove(challenge,packet,{log:text=>client.writeDiagnosticLog(9,text),assertion:(...args)=>client.surfaceStorage().assertDisplay(...args),leave:object=>leaveNativeIslandRig(client.acquireMetaIslandRig(object,0,1),false)});
}

// 같은 장기 전송표의 고정 24h 수신 본문과 원문 길이를 등록한다.
export function installClientMetaBattleRemoveReceiver(client,dispatch){
 dispatch.observe(0x24,()=>{});dispatch.version(0x24,1,0);dispatch.requireLength(0x24,5);dispatch.registerCanonicalDirect(0x24,0x004b4600,(_sender,_connection,packet)=>{if(!client.surfaceStorage().ownerMode.challenge)return;if(typeof client.receiveMetaBattleRemove!=='function')throw new Error('메타 전투 제거의 현재 Client 장치 미연결');return client.receiveMetaBattleRemove(packet);});
}
