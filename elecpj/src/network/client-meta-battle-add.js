// 23h 전투 추가를 현재 Client의 실제 CS·Pool·Rig에 연결한다.
import {receiveNativeMetaBattleAdd} from './native-meta-battle-add.js';
import {enterNativeBattleRig} from './native-island-rig.js';

// 메타 관문과 CS 진단 뒤 같은 현재 객체 공장과 표시 장치를 사용한다.
export function receiveClientMetaBattleAdd(app,client,packet){
 const held=app._surfaceStorage,surface=client.surfaceStorage();if(!surface.ownerMode.challenge)return;const challenge=client.challengeGlobals();if(!challenge.current)surface.assertDisplay('CS','.\\State.cpp',0xce6);
 // 각 효과 시 Client와 실제 표면 저장소가 교체되지 않았는지 확인한다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 전투 생성의 현재 표면 저장소 교체');return held;};
 const raw=id=>{const pool=storage().pool;id>>>=0;if(id>65535||id>=pool.capacity)throw new RangeError('메타 전투 생성의 실제 SID 범위');return pool.physical(id);};
 receiveNativeMetaBattleAdd(challenge,packet,{assertion:(...args)=>storage().assertDisplay(...args),log:text=>client.writeDiagnosticLog(9,text),battleType:()=>client.challengeGlobals().battleType,create:(type,flags)=>storage().createAsset(type,flags),setKind:(id,kind)=>{const data=raw(id),surface=storage();data[12]=kind&255;data[13]=kind>>>8&255;if(data[10]===surface.links.bridgeType)surface.building.notifySurface(id);},raw,pop:(...args)=>storage().popAsset(...args),animate:(object,delay)=>enterNativeBattleRig(client.acquireMetaIslandRig(object,12,0),delay)});
}

// 같은 장기 전송표의 고정 23h 수신 본문과 원문 길이를 등록한다.
export function installClientMetaBattleAddReceiver(client,dispatch){
 dispatch.observe(0x23,()=>{});dispatch.version(0x23,1,0);dispatch.requireLength(0x23,20);dispatch.registerCanonicalDirect(0x23,0x004b4640,(_sender,_connection,packet)=>{if(!client.surfaceStorage().ownerMode.challenge)return;if(typeof client.receiveMetaBattleAdd!=='function')throw new Error('메타 전투 추가의 현재 Client 장치 미연결');return client.receiveMetaBattleAdd(packet);});
}
