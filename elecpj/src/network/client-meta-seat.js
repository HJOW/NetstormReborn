// 같은 Client의 실제 Renderer·TYPE·SHP 포구로 메타 좌석을 계산한다.
import {nativeMetaSeatPosition} from './native-meta-seat.js';
import {readRiftShapeFrame} from '../../../webpj/www/core/raw-rift-shape-access.js';

// 현재 Client의 포구 진단과 좌석 기록을 같은 수명으로 빌린다.
export function clientMetaSeatPosition(app,client,participant,battle,seat){
 const held=app._surfaceStorage;
 // 각 하위 호출에서 Client 교체·반납을 명시 거부한다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 좌석의 현재 표면 저장소 교체');return held;};
 const camera=client.gameplayGlobals().camera().rendererView(),challenge=client.challengeGlobals();
 const hooks={firstFrame:type=>{const surface=storage();if(type>=surface.frames.length)throw new RangeError('메타 좌석의 TYPE 프레임 범위');return surface.frames[type].run('C').first;},muzzle:(type,frame)=>{
  const surface=storage();if(type>=surface.types.length||type>=surface.shapes.length)throw new RangeError('메타 좌석의 현재 TYPE 범위');const selected=surface.types[type],shape=surface.shapes[type];
  return readRiftShapeFrame({token:type,get flags1(){return selected.flags1;},get frameCount(){return shape.frameCount;},get loaded(){return shape.loaded;},get header(){return selected.maxHitPoints;}},frame,0,{typeNumber:value=>value.token,frameError:(...args)=>storage().recordDisplayFrameError(...args),assertion:(...args)=>storage().assertDisplay(...args),shape:(_type,index)=>{const current=storage().shapes[type];if(!current.loaded||index<0||index>=current.frames.length)throw new RangeError('메타 좌석 진단 뒤 실제 SHP 범위');const value=current.frames[index];return[value.muzzleX,value.muzzleY];}});
 }};
 return nativeMetaSeatPosition(challenge,participant,battle,seat,camera,hooks);
}
