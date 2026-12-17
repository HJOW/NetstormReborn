// 메타 주기 갱신을 같은 실제 Client 화면·객체 및 존 이름표에 연결한다.
import {pollNativeMetaDisplay} from './native-meta-poll.js';
import {clientMetaDisplayDevices} from './client-meta-participant-display.js';
// 현재 장면의 World와 장치를 보유한 한 동기 Poll만 수행한다.
export function pollClientMetaDisplay(app,client){
 const held=app._surfaceStorage,world=app._campaignWorld,game=client.gameplayGlobals(),local=client.localStateGlobals(),ns=client.nsInfoGlobals(),root=app._clientGump,screen=app._clientPaletteScreen,{globals:display,hooks}=clientMetaDisplayDevices(app,client);
 // 현재 Client와 같은 World가 살아 있을 때만 후속 장치를 빌린다.
 const current=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held||app._campaignWorld!==world||app._clientGump!==root||app._clientPaletteScreen!==screen)throw new Error('메타 Poll의 현재 Client/World 교체');return held;};
 const g={display,zones:local.metaZones().records,get zone(){return ns.zone>>>0;},get excludedType(){return game.gameAux().dependFormType;},get processTypeEnd(){return game.gameAux().processTypeEnd;},get checking(){return current().checking();},get metamap(){return current().ownerMode.challenge;},get boss(){return game.authority().boss;}};
 const h={...hooks,denominator:value=>game.camera().selectDenominator(value,app._clientKencloud.worldRedraw()),dirty:(rect,flags)=>{current();const surface=app._clientSurfaceDisplay;if(!surface)throw new Error('메타 Poll의 현재 렌더러 장치 없음');surface.invalidate(rect,flags);},findGump:id=>{current();const entries=root.createState().entries;if(id>=entries.length)throw new RangeError('메타 Poll Gump 등록ID 범위');const token=entries[id];return token?root.node(token):null;}};
 if(display.playerKnown){current();const session=game.requireSession();if(world?.session()!==session)throw new Error('메타 Poll의 같은 Session 미연결');const snapshot=game.camera().snapshot(),pixels=snapshot.pixels,viewport=root.mapView(),surface=app._clientSurfaceDisplay;if(!surface)throw new Error('메타 Poll의 실제 Renderer 표면 장치 없음');session.world().setDisplay({cameraX:pixels.x,cameraY:pixels.y,zoom:snapshot.data.getInt32(24,true),viewport},{suppressed:()=>surface.suppressed(),invalidate:(rect,flags)=>surface.invalidate(rect,flags)});}
 return pollNativeMetaDisplay(g,h);
}
