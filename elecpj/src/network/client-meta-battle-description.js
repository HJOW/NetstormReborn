// 전투 설명 복사 뒤 실제 현재 Client의 가상 표시와 전투 하나를 갱신한다.
import {receiveNativeMetaBattleDescription} from './native-meta-battle-description.js';
import {registerStateMetaBattleDescription} from '../../../webpj/www/core/raw-state-meta-battle-description.js';
// 도달한 현재 Client·같은 Pool 및 설명된 전투만 사용한다.
export function receiveClientMetaBattleDescription(app,client,packet){const held=app._surfaceStorage,challenge=client.challengeGlobals();
 const hooks={log:text=>client.writeDiagnosticLog(9,text),refreshObject:id=>{client.surfaceStorage();const current=app._surfaceStorage;id>>>=0;if(!current||current!==held)throw new Error('전투 설명의 현재 Pool 교체');if(id>65535||id>=current.pool.capacity)throw new RangeError('전투 설명의 실제 객체 SID 물리 범위');return current.display.update(current.pool.physical(id),0);},updateBattle:id=>client.updateMetaBattle(id)};
 return receiveNativeMetaBattleDescription(challenge,packet,hooks);
}

// 원문의71h 송신 관찰기와 CS 관문을 현재 수신표에 설치한다.
export function installClientMetaBattleDescriptionReceiver(client,dispatch){registerStateMetaBattleDescription(dispatch,()=>client.challengeGlobals().current,(_sender,packet)=>{if(typeof client.receiveMetaBattleDescription!=='function')throw new Error('현재 전투 설명 수신 장치 미연결');return client.receiveMetaBattleDescription(packet);},expression=>client.surfaceStorage().assertDisplay(expression,'\\Ns\\O\\_p_packets.cpp',0xae3));dispatch.registerCanonicalDirect(0x71,0x004b49c0,(_sender,_connection,packet)=>{if(!client.challengeGlobals().current)return;if(typeof client.receiveMetaBattleDescription!=='function')throw new Error('현재 전투 설명 수신 장치 미연결');return client.receiveMetaBattleDescription(packet);});}
