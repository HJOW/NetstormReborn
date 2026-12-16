// 실제 Client 장치를 사용해 현재 CS 참가자와 화면 객체를 생성한다.
import {constructNativeMetaParticipant} from './native-meta-participant-create.js';
import {enterNativeParticipantRig} from './native-island-rig.js';
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
import {coreTechnologyWeight} from '../../../webpj/www/core/raw-player-notification.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 현재 UI와 Client를 각 하위 호출 시 다시 빌린다.
export function constructClientMetaParticipant(app,client,gumps,record,packet,monitor){
 const game=client.gameplayGlobals(),aux=game.gameAux(),subscriber=game.subscribers().mySubscriber(),held=app._surfaceStorage;
 const marker={get value(){return aux.subscriberMarker;},set value(value){aux.subscriberMarker=value;}};
 const storage=()=>{client.gameplayGlobals();if(!held||app._surfaceStorage!==held)throw new Error('메타 참가자의 현재 표면 저장소 교체');return held;};
 const raw=id=>{const pool=storage().pool;id>>>=0;if(id>65535||id>=pool.capacity)throw new RangeError('메타 참가자 SID 물리 범위');return pool.physical(id);};
 const guildKey=id=>'M'+String(id|0);
 // 설정 scratch는 원문 두 차례 각각 별도 할당으로 읽는다.
 const guildChanged=id=>{const scratch=new Uint8Array(80);currentAllocationBytes(scratch);return client.configuration().readStringBytes(guildKey(id),scratch);};
 const display={raw,assertion:(...args)=>storage().assertDisplay(...args),setKind:(id,kind)=>{const bytes=raw(id),surface=storage();bytes[12]=kind&255;bytes[13]=(kind>>>8)&255;if(bytes[10]===surface.links.bridgeType)surface.building.notifySurface(id);},paintOwner:(...args)=>storage().setAssetOwner(...args),move:(...args)=>storage().popAsset(...args),replaceText:(...args)=>gumps.replaceText(...args),gump:id=>gumps.node(id),attach:(...args)=>gumps.attach(...args)};
 const h={display,guildChanged,guild:(id,dest)=>{if(guildChanged(id))client.configuration().readStringBytes(guildKey(id),dest);},refreshCore:()=>client.refreshMetaParticipantCore(),status:(kind,id,enabled)=>{const warnings=app._campaignProduction?.ui?.warnings();if(!warnings)throw new Error('메타 참가자 현재 안내 장치 없음');return enabled?warnings.battleStatus(kind,id,0):warnings.remove(kind,id,0);},
  image:(header,identity)=>client.challengeGlobals().convertImage(header,client.buildMetaParticipantImage(identity),true,(expression,line)=>storage().assertDisplay(expression,'.\\Image.cpp',line)),participantType:()=>client.challengeGlobals().participantType,create:(type,flags)=>storage().createAsset(type,flags),
  name:{translate:text=>Array.from(displayTextCodec.encode(app._menuLabel(text)),byte=>String.fromCharCode(byte)).join(''),weight:core=>coreTechnologyWeight(core,{count:()=>storage().types.length,type:index=>({bit:storage().types[index].techBitIndex,level:storage().types[index].level})})},
  createName:()=>gumps.createName(),selectable:(...args)=>gumps.selectable(...args),scrollable:(...args)=>gumps.scrollable(...args),reference:(...args)=>gumps.reference(...args),root:()=>app._clientGump.createState().entries[0],
  enter:(object,self)=>enterNativeParticipantRig(client.acquireMetaIslandRig(object,-12,0),self,0),intro:()=>client.startMetaIntroCamera(),noIntro:()=>client.configuration().getInt('noShowChalIntro'),tell:section=>client.menu().showNativePacketTell(section),monitor:name=>{if(typeof monitor!=='function')throw new Error('메타 참가자 입장 감시 장치 미연결');return monitor(name);}};
 constructNativeMetaParticipant(record,packet,marker,subscriber,h);
}
