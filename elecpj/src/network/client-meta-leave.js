// 메타 이탈을 같은 Client의 실제 Session·CS·존과 연결한다.
import {leaveNativeMetaDisplay} from './native-meta-leave.js';
import {releaseRuntimePin} from '../../../webpj/www/core/runtime-pin.js';

// 각 실제 객체 삭제 동안 현재 전체 Runtime을 빌리고 반드시 반납한다.
export function leaveClientMetaDisplay(app,client){
 const held=app._surfaceStorage;
 // 삭제 지점마다 Client와 저장소의 현재 수명을 검사한다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 이탈의 현재 표면 저장소 교체');return held;};
 const challenge=client.challengeGlobals(),zones=client.localStateGlobals().metaZones().records;
 leaveNativeMetaDisplay(challenge,zones,{destroy:(sid,flags)=>{const current=storage();sid>>>=0;if(sid>65535||sid>=current.pool.capacity)throw new RangeError('메타 이탈의 실제 DWORD SID 범위');const game=client.gameplayGlobals(),session=game.requireSession(),pin=game.pinCurrentRuntime(session);try{const world=session.world();if(world.storage!==current)throw new Error('메타 이탈의 현재 Session/Pool 불일치');return world.destroy(sid,flags);}finally{releaseRuntimePin(pin);}}});
}
