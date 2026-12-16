// BattleInfo의 정렬·옵션·제외 해제 메뉴를 같은 현재 메뉴 스택에 작성한다.
import {maximumBattleOptionChoice,battleOptionNameText} from './native-battle-option-text.js';
import {formatPlayerMenuText} from '../../../webpj/www/core/raw-player-menu.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 도달한 원문 효과에서만 현재 장치를 요구한다.
function call(h,name,...args){if(typeof h?.[name]!=='function')throw new Error('BattleInfo 메뉴의 실제 장치 미연결: '+name);return h[name](...args);}
// 원문의 고정 256바이트 서식 범위를 유지한다.
function format(pattern,value){const text=formatPlayerMenuText(pattern,[value]);if(displayTextCodec.encode(text).length>=256)throw new RangeError('BattleInfo 메뉴의 실제 256BYTE 서식 범위');return text;}
// 각 항목의 선택 포인터 정체성과 현재 포인터를 비교하고 출력 직전에 선택을 다시 읽는다.
function choices(options,index,maximum,h){for(let selected=0;selected<=maximum;selected+=1){ // 포함 최댓값까지 현재 선택 항목을 작성한다.
 const first=call(h,'choice',index,selected),current=call(h,'value',options,index),enabled=first.identity!==current.identity,parameter=((index<<16)|selected)>>>0,command=call(h,'read',0x542b7c),text=call(h,'choice',index,selected);call(h,'item',text.text,command,parameter,enabled);
}}
// 현재 표시 방식에 따라 같은 정렬 명령의 두 행을 작성한다.
export function buildBattleSortMenu(node,h){call(h,'beginFancy');call(h,'title',call(h,'translate','Sort Game Options By\n'));const first=call(h,'read',0x542b80);call(h,'item','Show Only Changed Options',first,1,node.mode!==1);const second=call(h,'read',0x542b80);call(h,'item','Show All Options',second,2,node.mode!==2);call(h,'attach');}
// 활성 설정마다 실제 현재 선택값을 다시 조회하는 세로 하위 메뉴를 작성한다.
export function buildBattleOptionsMenu(node,options,h){call(h,'beginFancy');call(h,'title',call(h,'translate','Battle Options\n'));for(let index=1;index<22;index+=1){ // 게임 종류를 뺀 활성 설정만 현재 순서로 만든다.
 if(!node.settings[index][1])continue;call(h,'beginVertical');choices(options,index,maximumBattleOptionChoice(index),h);const child=call(h,'take'),name=battleOptionNameText(index,value=>call(h,'translate',value));call(h,'submenu',name,child);
}call(h,'attach');}
// 단일 설정의 최대 선택 인덱스는 제목 작성 전에 고정한다.
export function buildBattleOptionMenu(options,index,h){call(h,'beginFancy');const maximum=maximumBattleOptionChoice(index),name=battleOptionNameText(index,value=>call(h,'translate',value));call(h,'title',format('%s\n',name));choices(options,index,maximum,h);call(h,'attach');}
// 지정 TYPE의 현재 설명을 확인 메뉴 작성 위치에서 읽는다.
export function buildBattleRemoveMenu(type,h){call(h,'type',type);call(h,'beginFancy');const pattern=call(h,'translate','Remove exclusion of %s?\n'),description=call(h,'description',type);call(h,'title',format(pattern,description));const yes=call(h,'translate','Yes'),command=call(h,'read',0x5429e4);call(h,'item',yes,command,type,true);const no=call(h,'translate','No'),second=call(h,'read',0x5429e4);call(h,'item',no,second,0,true);call(h,'attach');}
