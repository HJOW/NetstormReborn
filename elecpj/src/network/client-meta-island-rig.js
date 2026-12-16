// 현재 Client의 실제 Renderer·Pool·Gump 및 Session에 섬 Rig를 결합한다.
import {findOrCreateNativeIslandRig} from './native-island-rig.js';
import {releaseRuntimePin} from '../../../webpj/www/core/runtime-pin.js';

// 화면과 전역은 호출 때마다 현재 Client에서 다시 빌린다.
function current(app){
 const game=app?._clientGameplay,challenge=app?._clientChallenge,screen=app?._clientPaletteScreen,root=app?._clientGump,storage=app?._surfaceStorage,clock=app?._gameClock;
 if(!game||!challenge||!screen||!root||!storage||!clock)throw new Error('섬 Rig 현재 Client 화면 장치 없음');
 return {game,challenge,screen,root,storage,clock};
}
// 현재 Gump 등록 ID를 같은 실제 노드의 토큰으로 바꾼다.
function token(root,id){const entries=root.createState().entries;if(id>=entries.length)throw new RangeError('섬 Rig Gump 등록ID 물리 범위');return entries[id]||0;}
// 실제 Client 장치의 현재 수명과 객체 Pool을 빌려 기존 Rig를 찾거나 부착한다.
export function acquireClientMetaIslandRig(app,object,height,kill){
 const initial=current(app),kernel=app._clientKernel;if(!kernel)throw new Error('섬 Rig 실제 Kernel 없음');object>>>=0;if(object>65535||object>=initial.storage.pool.capacity)throw new RangeError('섬 Rig 실제 DWORD SID 범위');
 // 이전 화면 객체를 저장하지 않고 각 프레임의 현재 UI와 시각을 다시 읽는다.
 const globals=()=>{const {game,challenge,screen,root,storage,clock}=current(app),aux=game.gameAux(),camera=challenge.projection().camera;return {meta:{display:{challenge,capacity:storage.pool.capacity,view:{renderer:game.camera().rendererView(),viewport:root.mapView(),width:screen.width,height:screen.height}},checking:storage.checking(),metamap:storage.ownerMode.challenge,boss:game.authority().boss,excludedType:aux.dependFormType,processTypeEnd:aux.processTypeEnd},spring:{now:()=>clock.time().game,fast:()=>game.player.special,cameraHeight:()=>camera.height}};};
 // Pool의 읽기 사본이 아닌 동일 물리와 현재 World 하위 장치만 사용한다.
 const raw=id=>{const storage=current(app).storage;id>>>=0;if(id>65535||id>=storage.pool.capacity)throw new RangeError('섬 Rig 실제 SID 범위');return storage.pool.physical(id);};
 const hooks={object:{raw,unpop:(id,flags)=>current(app).storage.unpopAsset(id,flags),setKind:(id,kind)=>{const storage=current(app).storage,bytes=raw(id);bytes[12]=kind&255;bytes[13]=kind>>>8&255;if(bytes[10]===storage.links.bridgeType)storage.building.notifySurface(id);},destroy:(id,flags)=>{const game=current(app).game,session=game.requireSession(),pin=game.pinCurrentRuntime(session);try{session.world().destroy(id,flags);}finally{releaseRuntimePin(pin);}},move:(id,x,y,flags)=>current(app).storage.popAsset(id,x,y,flags),assertion:(...args)=>current(app).storage.assertDisplay(...args),findGump:id=>{const root=current(app).root,t=token(root,id);return t?root.node(t):null;}},killGump:id=>{const root=current(app).root,t=token(root,id);if(!t)throw new Error('섬 Rig Gump 등록 반납됨');root.lifetime().kill(t);}};
 const rig=findOrCreateNativeIslandRig(initial.storage.processes.host,kernel,object,height,kill,globals,hooks);if(!rig)throw new Error('실제 메타 IslandRig 생성/부착 실패');return rig;
}
