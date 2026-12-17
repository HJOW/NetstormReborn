// 메타 존 장면을 같은 현재 Client·Session·Gump·카메라에 연결한다.
import {buildNativeMetaScene} from './native-meta-scene.js';
import {metaSceneGlyphExtent} from './client-meta-glyph-extent.js';
import {clientMetaDisplayDevices} from './client-meta-participant-display.js';
import {createCameraHomeState} from '../../../webpj/www/core/camera-home.js';
// 실제 현재 화면·월드 및 호출자가 보유한 존 이름표 공장만 사용한다.
export function buildClientMetaScene(app,client,gumps){
 const held=app._surfaceStorage,game=client.gameplayGlobals(),local=client.localStateGlobals(),challenge=client.challengeGlobals(),root=app._clientGump,screen=app._clientPaletteScreen,world=app._campaignWorld,{globals:display,hooks}=clientMetaDisplayDevices(app,client),colors=screen.colors(),ns=client.nsInfoGlobals();
 // 각 선택된 효과 전에 같은 Client와 실제 현재 표면·World를 확인한다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held||app._campaignWorld!==world)throw new Error('메타 장면의 현재 Client/World 교체');return held;};
 const session=()=>{storage();const value=game.requireSession();if(world?.session()!==value)throw new Error('메타 장면의 같은 Session 미연결');return value;};
 // 표시 대상이 있을 때 객체 Form 생성과 삭제는 같은 현재 Session 호스트를 사용해야 한다.
 if(display.playerKnown&&root.formHost()!==session().gumpFormHost())throw new Error('메타 장면의 현재 Gump Form 호스트 미연결');
 const destroy=(sid,flags)=>{const current=session(),pin=game.pinCurrentRuntime(current);try{return current.world().destroy(sid,flags);}finally{pin.release();}};
 const d={...hooks,destroy,denominator:value=>game.camera().selectDenominator(value,app._clientKencloud.worldRedraw())};
 const g={display,zones:local.metaZones().records,get zone(){return ns.zone>>>0;},target:game.camera().target(),get geometryMode(){return challenge.geometryMode;},get glyphType(){return challenge.zoneGlyphType;},get black(){return colors.basic[0];},get white(){return colors.basic[7];},get green(){return colors.basic[2];},get pending(){return local.metaPending().value;},set pending(value){local.metaPending().value=value;}};
 const device={display:d,glyphExtent:type=>metaSceneGlyphExtent(storage(),type),create:(type,flags)=>storage().createAsset(type,flags),frameCount:sid=>{const surface=storage(),raw=d.raw(sid),type=raw[10];if(type>=surface.shapes.length)throw new RangeError('메타 존 현재 TYPE 프레임 수 범위');return surface.shapes[type].frameCount>>>0;},selectFrame:count=>app._clientRandom.game.next(count),createText:()=>gumps.createText(),findSerial:serial=>gumps.findSerial(serial),clearText:token=>gumps.clearText(token),appendText:(...args)=>gumps.appendText(...args),fitText:(...args)=>gumps.fitText(...args),reference:(...args)=>gumps.reference(...args),resetCamera:()=>{const current=session(),camera=game.camera(),target=camera.target(),state=createCameraHomeState();Object.assign(state,{width:screen.width,height:screen.height,challengeType:challenge.participantType,worldWidth:target.limits[0],worldHeight:target.limits[1]});return current.resetCamera(state,()=>{const before=camera.rendererView().pixels,zoom=camera.rendererView().data.getInt32(24,true);current.commitRequestedCamera(screen.width,screen.height);const after=camera.rendererView().pixels;if(before.x!==after.x||before.y!==after.y||zoom!==camera.rendererView().data.getInt32(24,true))world.cameraApplied();});}};
 if(display.playerKnown){const current=session(),snapshot=game.camera().snapshot(),pixels=snapshot.pixels,viewport=root.mapView(),surface=app._clientSurfaceDisplay;if(!surface)throw new Error('메타 장면의 실제 Renderer 표면 장치 없음');current.world().setDisplay({cameraX:pixels.x,cameraY:pixels.y,zoom:snapshot.data.getInt32(24,true),viewport},{suppressed:()=>surface.suppressed(),invalidate:(rect,flags)=>surface.invalidate(rect,flags)});}
 return buildNativeMetaScene(g,device);
}
