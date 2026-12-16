// BattleInfo 선택 메뉴를 같은 Client의 현재 값·번역·공유 메뉴에 연결한다.
import {ClientBattleInfoMenus} from './client-battle-info-menus.js';
import {battleOptionChoiceText} from './native-battle-option-text.js';
import {readClientNsInfo} from './client-ns-info-read.js';

// 현재 선택값과 번역을 사용하며 제외 TYPE 장치는 별도 결선에 남긴다.
export function createClientBattleOptionMenus(app,parts){
 if(!app||!parts?.menu||!parts.buttonState||!parts.titleState)throw new TypeError('BattleInfo 선택 메뉴의 실제 Client 장치 필요');
 // 같은 행의 선택지는 원문 표에서도 별도 주소이므로 행과 선택 번호로 비교한다.
 const choice=(index,selected)=>({text:battleOptionChoiceText(index,selected,text=>app._menuLabel(text)),identity:(index>>>0)*256+(selected>>>0)});
 return new ClientBattleInfoMenus(parts,{
  // 좌표·명령·번역은 호출 시점의 같은 Client 상태를 읽는다.
  mouse:()=>({x:app._clientGameplay.selection.mouse.x|0,y:app._clientGameplay.selection.mouse.y|0}),
  read:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address),translate:text=>app._menuLabel(text),choice,
  // 현재 선택 BYTE를 검사하고 같은 표의 선택지로 다시 읽는다.
  value:(options,index)=>{if(!(options instanceof Uint8Array)||index<0||index>=options.length)throw new RangeError('BattleInfo 현재 옵션 BYTE 범위');return choice(index,options[index]);},
 });
}
