// 같은 실제 Client CS·화면·메뉴 글자 장치로 NSInfo 메타 배치 본문을 조립한다.
import {ClientNsMetaText} from './client-ns-meta-text.js';
import {readClientNsInfo} from './client-ns-info-read.js';
import {refreshNativeNsInfoRoster} from './native-ns-roster.js';
import {layoutNativeMetaNsInfo} from './native-ns-meta-layout.js';
import {layoutNativeMetaPlayerInfo} from './native-player-info-layout.js';
import {layoutNativeMetaBattleInfo} from './native-battle-info-layout.js';
import {battleOptionValueText,battleOptionNameText} from './native-battle-option-text.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {formatPlayerMenuText} from '../../../webpj/www/core/raw-player-menu.js';
import {coreTechnologyWeight} from '../../../webpj/www/core/raw-player-notification.js';
import {chatPrefixIcons} from '../../../webpj/www/core/raw-chat-manager-prefix.js';
import {HudNsInfoChild} from '../../../webpj/www/ui/hud-ns-info-create.js';

// 실제 현재 문자열의 원문 256BYTE 서식 범위를 유지한다.
function limited(text,size){if(displayTextCodec.encode(text).length>=size)throw new RangeError('NSInfo 메타 실제 문자열 범위');return text;}
// Client가 소유한 저장소와 공유 UI만 빌리며 실제 배치는 호출될 때 실행한다.
export class ClientNsMetaLayout {
 // 같은 앱·등록표·메뉴 대여물과 현재 글자 장치다.
 #app;#root;#parts;#text;
 // 생성 시 CS나 노드를 미리 고정하지 않는다.
 constructor(app,root,parts){if(!app||!root||!parts?.stones||!parts?.scrolling||!app._resources?.fonts)throw new TypeError('NSInfo 메타의 실제 Client 장치 필요');this.#app=app;this.#root=root;this.#parts=parts;this.#text=new ClientNsMetaText(root,parts,app._resources.fonts);}
 // 원문과 같은 현재 게임 전역을 매 접근 시 빌린다.
 #globals(){const app=this.#app;return {get metamap(){return app._surfaceStorage.ownerMode.challenge;},get known(){return app._clientGameplay.player.playerKnown;},get owner(){return app._clientGameplay.player.battleOwner;},info:app._clientNsInfo};}
 // 같은 노드·색·CS·글자와 버튼 장치를 선택된 원문 효과에만 제공한다.
 #hooks(globals){
  const app=this.#app,root=this.#root,parts=this.#parts,text=this.#text,storage=app._surfaceStorage,buttons=parts.stones.buttons();
  const node=token=>{const value=root.node(token);if(!value)throw new Error('NSInfo 메타 현재 노드 없음');return value;};
  const translate=value=>app._menuLabel(value),read=address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address);
  const iconCount=letter=>{const type=(app._gameAssets.find('icon').block+70)>>>0;if(type>=storage.frames.length)throw new RangeError('NSInfo 랭크 icon TYPE 범위');return storage.frames[type].run(letter).count|0;};
  // 필요할 때 같은 실제 Client의 각 하위 장치를 다시 조회한다.
  const h={root:node,player:node,battle:node,node,participant:index=>app._clientChallenge.participant(index),battleRecord:index=>app._clientChallenge.battle(index),
   read,weight:core=>coreTechnologyWeight(core,{count:()=>storage.types.length,type:index=>({bit:storage.types[index].techBitIndex,level:storage.types[index].level})}),
   objectOwner:sid=>{sid>>>=0;if(sid>65535||sid>=storage.pool.capacity)throw new RangeError('NSInfo 참가자 SID의 실제 Pool 범위');return storage.pool.slot(sid)[0x22];},
   textFlags:token=>text.textFlags(token),readyButton:node,enabled:(token,value)=>buttons.setEnabled(token,value),value:(token,value)=>buttons.setValue(token,value),
   push:token=>root.tree().push(token),attach:(...args)=>root.attach(...args),replace:(...args)=>text.replace(...args),parse:(...args)=>text.parse(...args),append:(...args)=>text.append(...args),appendDefault:(...args)=>text.appendDefault(...args),
   wrap:(...args)=>text.wrap(...args),scrollable:(...args)=>text.scrollable(...args),slider:(...args)=>text.slider(...args),requestTop:(...args)=>text.requestTop(...args),fitContent:(...args)=>text.fitContent(...args),fitHeight:(...args)=>text.fitHeight(...args),
   optionValue:(options,index)=>battleOptionValueText(options,index,translate),optionName:index=>battleOptionNameText(index,translate),
   description:type=>{const entry=storage.types[type];if(!entry)throw new RangeError('NSInfo 제외 TYPE 범위');return limited(app._gameData.substitute(limited(translate(entry.description),80)),80);},
   rankPicture:rank=>{const output=new Uint8Array(256),temporary=new Uint8Array(256);chatPrefixIcons(output,temporary,rank,{minorCount:()=>iconCount('B'),maximumRank:()=>((iconCount('B')*iconCount('C')-1)|0),assertion:line=>{throw new Error('NSInfo 랭크 원본 진단:'+line);}});const end=output.indexOf(0);if(end<0)throw new RangeError('NSInfo 랭크 실제 NUL 없음');return displayTextCodec.decode(output.subarray(0,end));},
   header:battle=>{const key=app._clientNsInfo.zoneFormat>>>0,original=key===0x50c894?'~w~E%s\nPlayers in Zone %d\n':app._clientChatWindows?.strings.get(key);if(!battle&&typeof original!=='string')throw new Error('NSInfo 메타의 현재 제목 문자열 미연결');const format=translate(battle?'~w~E%s\nPlayers in Battle (Zone %d)\n':original),zone=app._clientNsInfo.zone|0,server=displayTextCodec.decode(app._clientNsInfo.resolveServerName(source=>displayTextCodec.encode(translate(source))));return limited(formatPlayerMenuText(format,[server,zone]),256);},
   translate,helpText:(token,value)=>app._setNodeHelp(token,value,false),helpWord:(token,value)=>app._setNodeHelp(token,value,true)};
  h.refreshRoster=token=>refreshNativeNsInfoRoster(token,globals,h);return h;
 }
 // 일반 부착의 메타 관문 뒤에 해당 실제 파생 배치만 호출한다.
 layout(kind,token){const globals=this.#globals(),h=this.#hooks(globals);if(kind==='root')return layoutNativeMetaNsInfo(token,globals,h);if(kind==='player'||kind===HudNsInfoChild.Player)return layoutNativeMetaPlayerInfo(token,globals,h);if(kind==='battle'||kind===HudNsInfoChild.Battle)return layoutNativeMetaBattleInfo(token,h);throw new RangeError('NSInfo 메타 실제 배치 종류 오류');}
}
