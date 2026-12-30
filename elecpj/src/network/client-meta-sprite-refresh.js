// 메타 그림 갱신을 현재 Client의 카메라·표면·Gump 등록표에 연결한다.
import {refreshNativeMetaSprite,refreshNativeSprite} from './native-meta-sprite-refresh.js';
import {projectCameraCoordinates} from '../../../webpj/www/render/camera-view.js';
import {clampOriginalScreenRect} from '../../../webpj/www/render/gump-redraw.js';
import {readRiftShapeFrame} from '../../../webpj/www/core/raw-rift-shape-access.js';

// 원문 객체의 비정렬 DWORD와 float를 현재 물리에서 읽는다.
function word(raw,at){if(!(raw instanceof Uint8Array)||at<0||at>raw.length||raw.length-at<4)throw new RangeError('메타 표시의 실제 DWORD 범위');return new DataView(raw.buffer,raw.byteOffset+at,4).getUint32(0,true);}
// 단정도 좌표를 실제 비트에서 해석한다.
function float(raw,at){if(!(raw instanceof Uint8Array)||at<0||at>raw.length||raw.length-at<4)throw new RangeError('메타 표시의 실제 float 범위');return new DataView(raw.buffer,raw.byteOffset+at,4).getFloat32(0,true);}
// 현재 카메라·SHP의 원문 00498ff0 영역과 선택된 진단 순서를 사용한다.
function objectBounds(app,raw){
 const storage=app._surfaceStorage,type=raw[10],frame=word(raw,0x24)|0,camera=app._clientGameplay.camera().snapshot(),pixels=camera.pixels,[x,y]=projectCameraCoordinates(pixels.x,pixels.y,float(raw,0xe),float(raw,0x12));
 if(type>=storage.types.length||type>=storage.shapes.length)throw new RangeError('메타 표시의 실제 TYPE 범위');const selected=storage.types[type],shape=storage.shapes[type];if(!shape.loaded)return{left:0,top:0,right:0,bottom:0};let header;
 readRiftShapeFrame({token:type,get flags1(){return selected.flags1;},get frameCount(){return shape.frameCount;},get loaded(){return shape.loaded;},get header(){return selected.maxHitPoints;}},frame,0,{typeNumber:value=>value.token,frameError:(...args)=>storage.recordDisplayFrameError(...args),assertion:(...args)=>storage.assertDisplay(...args),shape:(_type,index)=>{const current=storage.shapes[type];if(!current.loaded||index<0||index>=current.frames.length)throw new RangeError('메타 표시 진단 뒤 실제 SHP 범위');header=current.frames[index];return[header.width,header.height];}});
 const zoom=app._clientGameplay.camera().snapshot().zoom,scale=value=>Math.imul(value,zoom)>>16,left=(x-scale(header.hotspotX))|0,top=(y-scale(header.hotspotY))|0;
 return{left,top,right:(left+scale(header.width)+1)|0,bottom:(top+scale(header.height)+1)|0};
}
// 동일 Client의 장기 표시 장치와 현재 World 대여 이후의 메타 갱신 경로를 설치한다.
export function bindClientMetaSpriteRefresh(app,live){
 if(!app?._surfaceStorage||typeof live!=='function')throw new TypeError('메타 표시의 실제 Client 수명 필요');const storage=app._surfaceStorage;
 // Client 교체 뒤 과거 저장소에서 새 장치를 가져오지 않는다.
 const current=()=>{live();if(app._surfaceStorage!==storage||!app._clientGameplay||!app._clientGump||!app._clientRenderer)throw new Error('메타 표시의 현재 Client 교체');return storage;};
 const view=()=>{current();const camera=app._clientGameplay.camera().snapshot(),pixels=camera.pixels;return{cameraX:pixels.x,cameraY:pixels.y,zoom:camera.zoom,viewport:app._clientGump.mapView()};};
 // 객체 그림 갱신에 필요한 전역과 훅을 모아 현재 화면에 반영하는 함수이다.
 const refresh=raw=>{current();const game=app._clientGameplay,root=app._clientGump,aux=game.gameAux(),challenge=app._clientChallenge,globals={challenge,get excludedType(){return aux.dependFormType;},get processTypeEnd(){return aux.processTypeEnd;},get checking(){return storage.checking();},get metamap(){return storage.ownerMode.challenge;},get boss(){return game.authority().boss;}};
  const hooks={bounds:value=>objectBounds(app,value),dirty:rect=>{const clipped=clampOriginalScreenRect(rect,root.mapView());if(clipped.right!==clipped.left&&((clipped.right-clipped.left)|0)>=0&&clipped.bottom!==clipped.top&&((clipped.bottom-clipped.top)|0)>=0)app._clientRenderer.invalidate(clipped,0);},raw:id=>{id>>>=0;if(id>65535||id>=storage.pool.capacity)throw new RangeError('메타 표시 Form SID 범위');return storage.pool.physical(id);},redrawGump:id=>{const entries=root.createState().entries;if(id>=entries.length)throw new RangeError('메타 표시 Gump 등록ID 범위');const token=entries[id];if(!token)return;if(!root.node(token))throw new Error('메타 표시의 실제 Gump 노드 누락');root.redraw(token,false);},assertion:(...args)=>storage.assertDisplay(...args)};
  if(word(raw,0)===0x50cc08){const first=storage.pool.physical(0),offset=raw.byteOffset-first.byteOffset;if(raw.length!==50||raw.buffer!==first.buffer||offset<0||offset%50||offset/50>=storage.pool.capacity)throw new TypeError('Sprite 표시의 실제 Pool 슬롯 필요');refreshNativeSprite(raw,globals,hooks);}else refreshNativeMetaSprite(raw,globals,hooks);
 };
 storage.bindDisplayDevices({view,suppressed:()=>{current();if(!app._clientSurfaceDisplay)throw new Error('메타 표시의 실제 Renderer 없음');return app._clientSurfaceDisplay.suppressed();},invalidate:(...args)=>{current();return app._clientRenderer.invalidate(...args);},metaRefresh:refresh});
}
