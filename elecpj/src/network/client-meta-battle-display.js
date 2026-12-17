// 메타 전투 표시를 같은 Client의 실제 CS·Pool·화면 장치에 연결한다.
import {updateNativeMetaBattle} from './native-meta-battle-display.js';

// 현재 Client의 같은 전투 기록과 실제 객체를 갱신한다.
export function updateClientMetaBattle(app,client,battle){
 const held=app._surfaceStorage;
 // 각 하위 호출 시 교체되거나 반납된 저장소를 다시 빌리지 않는다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 전투 표시의 현재 표면 저장소 교체');return held;};
 // 원문 SID가 지정하는 같은 Pool 슬롯만 빌린다.
 const raw=id=>{const pool=storage().pool;id>>>=0;if(id>65535||id>=pool.capacity)throw new RangeError('메타 전투 표시의 실제 SID 범위');return pool.physical(id);};
 const game=client.gameplayGlobals(),root=app._clientGump,screen=app._clientPaletteScreen;
 if(!root||!screen)throw new Error('메타 전투 표시의 현재 화면 장치 미연결');
 const globals={challenge:client.challengeGlobals(),view:{renderer:game.camera().rendererView(),viewport:root.mapView(),get width(){return screen.width;},get height(){return screen.height;}},get screenFlags(){return screen.flags;}};
 const hooks={raw,unpop:(id,flags)=>storage().unpopAsset(id,flags),setKind:(id,kind)=>{const bytes=raw(id),surface=storage();bytes[12]=kind&255;bytes[13]=(kind>>>8)&255;if(bytes[10]===surface.links.bridgeType)surface.building.notifySurface(id);},move:(id,x,y,flags)=>storage().popAsset(id,x,y,flags)};
 updateNativeMetaBattle(battle,globals,hooks);
}
