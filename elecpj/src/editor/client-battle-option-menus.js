// BattleInfo 메뉴를 같은 Client의 현재 옵션·TYPE·번역과 공유 메뉴에 연결한다.
import {ClientBattleInfoMenus} from './client-battle-info-menus.js';
import {battleOptionChoiceText} from './native-battle-option-text.js';
import {battleTypeExcluded} from './native-battle-option-mutation.js';
import {readClientNsInfo} from './client-ns-info-read.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {bindAiTypeRequiredEnergy} from '../../../webpj/www/core/raw-type-required-energy.js';

// 제외 목록이 현재 Session에서 조회하는 원문 TYPE 주소다.
const TYPE_ADDRESSES=new Set([0x5412d0,0x54126c,0x5411e8,0x5411ec,0x5411f0,0x5411a8,0x541240,0x54123c,0x541280,0x541298,0x5412b0,0x54117c,0x5412f8]);
// 정렬기는 원문 표시 BYTE 문자열을 소비한다.
function binary(text){return Array.from(displayTextCodec.encode(text),value=>String.fromCharCode(value)).join('');}

// 현재 선택값·전역 제외·Session 생산 상태를 조회하며 복사본으로 고정하지 않는다.
export function createClientBattleOptionMenus(app,parts){
 if(!app||!parts?.menu||!parts.buttonState||!parts.titleState)throw new TypeError('BattleInfo 메뉴의 실제 Client 장치 필요');
 const storage=app._surfaceStorage;
 // 같은 행의 선택지는 원문 표에서도 별도 주소이므로 행과 선택 번호로 비교한다.
 const choice=(index,selected)=>({text:battleOptionChoiceText(index,selected,text=>app._menuLabel(text)),identity:(index>>>0)*256+(selected>>>0)});
 // 실제 효과에 도달할 때만 현재 Session과 TYPE을 조회한다.
 const session=()=>app._clientGameplay.requireSession();
 const type=index=>{const value=storage.types[index];if(!value)throw new RangeError('BattleInfo 현재 TYPE 범위');return value;};
 const description=index=>{const source=app._menuLabel(type(index).description);if(displayTextCodec.encode(source).length>=80)throw new RangeError('BattleInfo 현재 설명 BYTE 범위');const text=app._gameData.substitute(source);if(displayTextCodec.encode(text).length>=80)throw new RangeError('BattleInfo 현재 설명 치환 BYTE 범위');return text;};
 return new ClientBattleInfoMenus(parts,{
  // 좌표·명령·번역은 호출 시점의 같은 Client 상태를 읽는다.
  mouse:()=>({x:app._clientGameplay.selection.mouse.x|0,y:app._clientGameplay.selection.mouse.y|0}),
  read:address=>TYPE_ADDRESSES.has(address>>>0)?session().metaMenuType(address):readClientNsInfo(app,parts.buttonState,parts.titleState,address),translate:text=>app._menuLabel(text),choice,
  // 현재 선택 BYTE를 검사하고 같은 표의 선택지로 다시 읽는다.
  value:(options,index)=>{if(!(options instanceof Uint8Array)||index<0||index>=options.length)throw new RangeError('BattleInfo 현재 옵션 BYTE 범위');return choice(index,options[index]);},
  // 제외 여부는 편집 중인 CS가 아닌 현재 전역 전투 옵션에서 읽는다.
  typeCount:()=>storage.types.length,type,types:()=>storage.types,globallyExcluded:index=>battleTypeExcluded(app._clientGameplay.battleOptionsOwner(),index),description,
  // 지식 정렬 레코드는 현재 TYPE·요구 에너지·생산 상태와 표시 BYTE를 사용한다.
  knowledge:index=>{const mana=bindAiTypeRequiredEnergy(app._gameAssets.typeTable.definitions,storage.types)(index),label=binary(description(index));if(mana.length>9||label.length>81)throw new RangeError('BattleInfo 현재 지식 행 BYTE 범위');return {type:index,available:true,mana,description:label,inProduction:session().production().contains(index)};},
 });
}
