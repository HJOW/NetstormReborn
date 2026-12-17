// 메타 객체의 실제 현재 Client와 공통 메뉴를 원문 입력 본문에 연결한다.
import {inputNativeMetaObject,metaObjectInputCommandValue} from './native-meta-object-input.js';
import {inputNativeMetaZoneObject} from './native-meta-zone-input.js';
import {encodeClientMetaDescriptionAddress} from './client-meta-description-address.js';
import {objectMenuSlots} from '../../../webpj/www/render/object-menu-slots.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {readRiftShapeFrame} from '../../../webpj/www/core/raw-rift-shape-access.js';
import {createClientMetaPlayerMenu} from '../editor/client-meta-player-menu.js';
import {ClientMetaParticipantMenu} from '../editor/client-meta-participant-menu.js';
import {readClientNsInfo} from '../editor/client-ns-info-read.js';
// 표시 문자열을 원본 바이트 문자열로 바꾼다.
function encoded(text){return Array.from(displayTextCodec.encode(text),byte=>String.fromCharCode(byte)).join('');}
// 원본 바이트 문자열을 공통 Gump가 쓰는 문자열로 바꾼다.
function decoded(text){return displayTextCodec.decode(Uint8Array.from(text,char=>char.charCodeAt(0)));}
// 실제 SID의 현재 가상 메뉴 슬롯과 선택된 장치만 사용한다.
export function inputClientMetaObject(app,client,sid,event){
 const held=app._surfaceStorage,world=app._campaignWorld,game=client.gameplayGlobals(),local=client.localStateGlobals(),cs=client.challengeGlobals(),root=app._clientGump,ui=app._campaignProduction?.ui;
 if(!held||!world||!root||!ui)throw new Error('메타 객체 입력의 현재 World/UI 부재');
 // 각 효과 시 같은 표면과 World의 수명을 확인한다.
 const storage=()=>{client.gameplayGlobals();if(app._surfaceStorage!==held||app._campaignWorld!==world||app._clientGump!==root||app._campaignProduction?.ui!==ui)throw new Error('메타 객체 입력의 현재 World 교체');return held;};
 const pool=storage().pool;sid>>>=0;if(sid>65535||sid>=pool.capacity)throw new RangeError('메타 객체 입력의 현재 SID 범위');const raw=pool.physical(sid),view=new DataView(raw.buffer,raw.byteOffset,raw.byteLength),open=objectMenuSlots(view.getUint32(0,true)).open,parts=ui.borrowNsInfoParts(),menu=parts.menu,player=createClientMetaPlayerMenu(app,root,parts),participant=new ClientMetaParticipantMenu(parts,{participant:index=>cs.participant(index),subscriber:()=>app._clientSubscriber.mySubscriber().value,translate:value=>app._menuLabel(value),command:address=>address===0x542960?player.viewInfo():readClientNsInfo(app,parts.buttonState,parts.titleState,address),playerMenu:index=>player.open(index)});
 const hooks={playerMenu:(index,point)=>{storage();return participant.open(index,point);},begin:()=>{storage();return menu.beginFancy();},title:value=>{storage();return menu.title(decoded(value));},item:(text,command,parameter)=>{storage();return menu.entry(decoded(text),command,parameter,true,true,false);},reference:(object,point)=>{storage();return menu.attachObject(object,point.x,point.y);},
  typeName:()=>encoded(game.requireSession().objectBaseName(sid)),helpWord:()=>{const text=local.helpWord().get();return text===null?null:encoded(text);},command:address=>{const value=metaObjectInputCommandValue(address);if(value===undefined)throw new Error('메타 명령 주소 미등록');return value;},descriptionParameter:id=>encodeClientMetaDescriptionAddress(cs,id*0x124+0x101),translate:value=>encoded(app._menuLabel(value)),project:(x,y)=>game.camera().snapshot().project(x,y),
  frameZero:type=>{const surface=storage(),record=surface.types[type],shape=surface.shapes[type];if(!record||!shape)throw new RangeError('메타 입력 TYPE 범위');readRiftShapeFrame({token:type,flags1:record.flags1,frameCount:shape.frameCount,loaded:shape.loaded,header:record.maxHitPoints},0,0,{typeNumber:value=>value.token,frameError:(...args)=>surface.recordDisplayFrameError(...args),assertion:(expression,_file,_line)=>surface.assertDisplay(expression,'c:\\ns\\o\\rifttype.h',0xe1),shape:(index,frame)=>{const current=surface.shapes[index];if(!current.loaded||frame<0||frame>=current.frames.length)throw new RangeError('메타 입력 실제 SHP 프레임 범위');return [current.frames[frame].width,current.frames[frame].height];}});const f=shape.frames[0];return[f.width,f.height,f.hotspotX,f.hotspotY];},query:value=>app._openTell(value),queue:(command,first,second)=>app._clientInputQueue.pushCommand(command,first|0,second|0),assertion:(...args)=>storage().assertDisplay(...args)};
 if(open===0x479390)return inputNativeMetaZoneObject(sid,raw,event,local.metaZones().records,hooks);if(open!==0x4789b0)throw new Error('메타 객체 실제 가상 입력 미등록');return inputNativeMetaObject(sid,raw,event,{challenge:cs,get localOwner(){return game.player.battleOwner;}},hooks);
}
