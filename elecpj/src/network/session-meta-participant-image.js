// 현재 Session의 지형·자산을 빌려 메타 참가자용 독립 14×14 bitmap을 만든다.
import {ChunkMap} from '../../../webpj/www/assets/territory.js';
import {RawIslandBuilder} from '../../../webpj/www/core/raw-island-builder.js';
import {buildEditorIslandBitmap} from '../../../webpj/www/editor/editor-island-bitmap.js';
import {releaseRuntimePin} from '../../../webpj/www/core/runtime-pin.js';

// Session 키는 실제 외곽 수명이 끝나면 별도로 유지하지 않는다.
const owners=new WeakMap();

// 같은 실제 Session에 한 번만 외곽 지형 owner를 연결한다.
export function registerMetaImageSession(session,owner){
 if(!session||!owner||session.world()!==owner.world)throw new TypeError('메타 bitmap의 실제 Session/World 등록 불일치');
 const previous=owners.get(session);if(previous&&previous!==owner)throw new Error('메타 bitmap Session owner 중복');owners.set(session,owner);
}

// 현재 Session 전체 Runtime을 호출 동안 보유하고 같은 owner만 사용한다.
export function buildClientMetaParticipantImage(client,record){
 const game=client.gameplayGlobals(),session=game.requireSession(),pin=game.pinCurrentRuntime(session);
 try{const owner=owners.get(session);if(!owner)throw new Error('메타 bitmap의 현재 Session owner 미등록');return buildSessionMetaParticipantImage(owner,record);}finally{releaseRuntimePin(pin);}
}

// 참가자 6BYTE를 위치 무시·owner 0으로 배치하며 편집 모드를 요구하지 않는다.
export function buildSessionMetaParticipantImage(owner,record){
 const session=owner.gameplayGlobals.requireSession();if(session.world()!==owner.world)throw new Error('메타 참가자 bitmap의 현재 Session/World 수명 불일치');
 if(!(record instanceof Uint8Array)||record.length!==6)throw new RangeError('메타 참가자 bitmap의 실제 6BYTE 기록 필요');
 const target=new ChunkMap(14,14),state={bounds:{left:0,top:0,right:14,bottom:14},owner:0};
 const builder=new RawIslandBuilder(target,owner.chunks,owner.islands,owner.core.frames.map(table=>table.codes),()=>owner.piece,state,reason=>{throw new Error('메타 참가자 섬 builder 진단:'+reason);});
 builder.place(record,0,true);
 return buildEditorIslandBitmap(owner.assets.game,target,0,state.bounds,owner.terrainGlobals,owner.gameplayGlobals.terrainBitmaps(),()=>{if(typeof owner.services.editorIslandGreen!=='function')throw new Error('메타 참가자 bitmap 현재 녹색 조회 미연결');return owner.services.editorIslandGreen();});
}
