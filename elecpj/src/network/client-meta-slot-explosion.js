// 전투 좌석 폭발을 현재 Client의 실제 SHP·Session·음향에 연결한다.
import {explodeNativeMetaBattleSlot} from './native-meta-slot-explosion.js';
import {clientMetaSeatShapeDevices} from './client-meta-seat.js';
// 원문처럼 하나의 현재 카메라 물리와 동일 Session 지면 효과를 사용한다.
export function explodeClientMetaBattleSlot(app,client,battle,slot){
 const held=app._surfaceStorage,shape=clientMetaSeatShapeDevices(app,client),challenge=client.challengeGlobals(),game=client.gameplayGlobals(),camera=game.camera().snapshot(),snapshot={get baseCellFloatBits(){return[camera.data.getUint32(44,true),camera.data.getUint32(48,true)];}};
 // 각 장치의 사용 시점에 기존 Client 수명을 확인한다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 슬롯의 현재 표면 저장소 교체');return held;};
 const hooks={assertion:(...args)=>storage().assertDisplay(...args),shape,raw:object=>{const pool=storage().pool;if(object>65535||object>=pool.capacity)throw new RangeError('메타 슬롯 효과의 실제 DWORD SID 범위');return pool.physical(object);},ground:(x,y)=>{const session=game.requireSession(),pin=game.pinCurrentRuntime(session);try{return session.groundImpact(x,y);}finally{pin.release();}},sound:(x,y)=>{const player=app._clientSoundPlayer;if(!player)throw new Error('메타 슬롯의 실제 음향 재생기 미연결');return player.playNameAt(x,y,'explodeSlot.wav',0);}};
 return explodeNativeMetaBattleSlot(challenge,battle,slot,snapshot,hooks);
}
