// 메타 참가자 표시를 현재 Client의 실제 화면·Pool·다중 줄 Gump에 연결한다.
import {updateNativeMetaParticipant} from './native-meta-participant-display.js';
import {ClientNsMetaText} from '../editor/client-ns-meta-text.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 같은 현재 Client의 표시 전역과 가상 효과를 하나의 동기 호출에 빌린다.
export function clientMetaDisplayDevices(app,client){
 const held=app._surfaceStorage;
 // Client 수명과 표면 저장소의 교체를 각 효과 앞에서 확인한다.
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 참가자 표시의 현재 표면 저장소 교체');return held;};
 // 전체 DWORD 범위 검사 뒤 같은 Pool 물리를 빌린다.
 const raw=id=>{const pool=storage().pool;id>>>=0;if(id>65535||id>=pool.capacity)throw new RangeError('메타 참가자 표시의 실제 SID 범위');return pool.physical(id);};
 const game=client.gameplayGlobals(),root=app._clientGump,screen=app._clientPaletteScreen,local=client.localStateGlobals(),ui=app._campaignProduction?.ui;
 if(!root||!screen||!ui||!app._resources?.fonts)throw new Error('메타 참가자 표시의 현재 Gump/화면 장치 미연결');
 const text=new ClientNsMetaText(root,ui.borrowNsInfoParts(),app._resources.fonts),colors=screen.colors();
 const globals={challenge:client.challengeGlobals(),get playerKnown(){return game.player.playerKnown;},get localOwner(){return game.player.battleOwner;},get metadataMode(){return local.metadataMode().value;},get screenFlags(){return screen.flags;},get capacity(){return storage().pool.capacity;},get attachParent(){return root.createState().entries[0];},get ownColor(){return colors.basic[5];},get normalColor(){return colors.basic[7];},get noticeColor(){return colors.basic[1];},get textColor(){return colors.named[36].index;},view:{renderer:game.camera().rendererView(),viewport:root.mapView(),get width(){return screen.width;},get height(){return screen.height;}}};
 const hooks={raw,unpop:(id,flags)=>storage().unpopAsset(id,flags),setKind:(id,kind)=>{const bytes=raw(id),surface=storage();bytes[12]=kind&255;bytes[13]=(kind>>>8)&255;if(bytes[10]===surface.links.bridgeType)surface.building.notifySurface(id);},paintOwner:(id,owner)=>storage().setAssetOwner(id,owner),move:(id,x,y,flags)=>storage().popAsset(id,x,y,flags),assertion:(...args)=>storage().assertDisplay(...args),gump:token=>{storage();const node=root.node(token);if(!node)throw new Error('메타 참가자의 실제 Gump 노드 없음');return node;},push:token=>{storage();return root.tree().push(token);},replaceText:(token,value)=>text.replace(token,value),appendText:(token,value,context,_length,metadata)=>text.append(token,value,context,metadata),parseName:(token,value)=>text.parse(token,value),fit:(token,width,height)=>ui.borrowNsInfoParts().scrolling.fit(token,width,height),scroll:(token,position)=>ui.borrowNsInfoParts().scrolling.requestScroll(token,position),attach:(...args)=>root.attach(...args),translate:value=>Array.from(displayTextCodec.encode(app._menuLabel(value)),byte=>String.fromCharCode(byte)).join('')};
 return {globals,hooks};
}
// 같은 Client의 현재 참가자와 이름표를 선택한 마스크로 갱신한다.
export function updateClientMetaParticipant(app,client,participant,mask){const {globals,hooks}=clientMetaDisplayDevices(app,client);return updateNativeMetaParticipant(participant,mask,globals,hooks);
}
