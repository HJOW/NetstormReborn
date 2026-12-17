// 일반 LAN의 Players 부모를 같은 Client·Session과 원문 목록 본문에 연결한다.
import {RawGameMenus} from '../../../webpj/www/ui/raw-game-menus.js';
import {battleSlotRank} from '../../../webpj/www/core/raw-battle-option-slots.js';
import {coreTechnologyWeight} from '../../../webpj/www/core/raw-player-notification.js';
import {chatPrefixIcons} from '../../../webpj/www/core/raw-chat-manager-prefix.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {formatPlayerMenuText} from '../../../webpj/www/core/raw-player-menu.js';
import {nativePlayerList} from './native-player-list.js';
// 현재 Client 화면의 일반 전투용 메뉴 부모다. 다른 메뉴 본문은 공유 부모를 사용한다.
export class NativeGeneralGameMenus extends RawGameMenus{
 #app;#hooks; // 생성 때 선택한 같은 앱과 메뉴 작성기다.
 // 선택된 앱과 같은 메뉴 장치를 보관한다.
 constructor(app,hooks){const saved={...hooks};super(saved);this.#app=app;this.#hooks=saved;}
 // 매번 현재 Client·World와 현재 Player/TYPE/옵션을 조회한다.
 players(fancy=false){const app=this.#app,h=this.#hooks,storage=app._surfaceStorage,world=app._campaignWorld,game=app._clientGameplay;
  // 같은 World가 유지되는 동안 현재 데이터만 빌린다.
  const live=()=>{if(!storage||!world||!game||app._surfaceStorage!==storage||app._campaignWorld!==world||app._clientGameplay!==game||game.requireSession()!==world.session())throw new Error('일반 Players의 현재 World 교체');};
  // 현재 icon TYPE의 선택 프레임 수를 읽는다.
  const count=letter=>{live();const type=app._gameAssets.find('icon').block+70;if(type>=storage.frames.length)throw new RangeError('Players 랭크 icon TYPE 범위');return storage.frames[type].run(letter).count|0;};
  // 현재 랭크를 원문의 icon 표시 바이트로 변환한다.
  const rankPicture=rank=>{live();const output=new Uint8Array(256),temporary=new Uint8Array(256);chatPrefixIcons(output,temporary,rank,{minorCount:()=>count('B'),maximumRank:()=>((count('B')*count('C')-1)|0),assertion:line=>{throw new Error('Players 랭크 원문 진단:'+line);}});const end=output.indexOf(0);if(end<0)throw new RangeError('Players 랭크 원문 NUL 누락');return displayTextCodec.decode(output.subarray(0,end));};
  // 현재 Player Core와 TYPE 표에서 원문 기술 합계를 읽는다.
  const level=owner=>{live();const records=app._clientPlayers.records(),begin=owner*180+0x6c;if(owner>=9||begin+10>records.length)throw new RangeError('Players 현재 Core 범위');return coreTechnologyWeight(records.subarray(begin,begin+10),{count:()=>storage.types.length,type:index=>{const t=storage.types[index];return{bit:t.techBitIndex,level:t.level};}});};
  return nativePlayerList({...h,rank:slot=>{live();return battleSlotRank(game.battleOptionsOwner(),slot|0);},rankPicture,level,format:(pattern,value)=>{live();const result=formatPlayerMenuText(pattern,[value]);if(displayTextCodec.encode(result).length>=256)throw new RangeError('Players 숫자 서식 256BYTE 범위');return result;}},fancy);
 }
}
