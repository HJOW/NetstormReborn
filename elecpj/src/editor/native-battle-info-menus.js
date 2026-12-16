// BattleInfo의 정렬·옵션·제외 해제 메뉴를 같은 현재 메뉴 스택에 작성한다.
import {maximumBattleOptionChoice,battleOptionNameText} from './native-battle-option-text.js';
import {formatPlayerMenuText} from '../../../webpj/www/core/raw-player-menu.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {sortKnowledgeRecords} from '../../../webpj/www/ui/knowledge-sort.js';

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
// 원문의 열두 전역 TYPE 별칭은 앞에서 일치하면 뒤를 조회하지 않는다.
const excludedGlobals=[0x5412d0,0x54126c,0x5411e8,0x5411ec,0x5411f0,0x5411a8,0x541240,0x54123c,0x541280,0x541298,0x5412b0,0x54117c];
// 현재 TYPE과 전역 제외를 수집한 뒤 원본 CRT 순서로 정렬하고 실제 다섯 분류만 출력한다.
export function buildBattleExcludeMenu(h){
 call(h,'beginFancy');call(h,'title',call(h,'translate','Exclude which unit:\n'));const groups=Array.from({length:6},()=>[]);
 for(let number=70;number<call(h,'typeCount');number+=1){ // 반복 조건과 각 제외 관문에서 현재 전역을 다시 읽는다.
  const type=number>>>0;if(call(h,'globallyExcluded',type))continue;let excluded=false;
  for(const address of excludedGlobals){if(type===call(h,'read',address)){excluded=true;break;}} // 첫 일치에서 남은 별칭 조회를 생략한다.
  if(excluded)continue;const record=call(h,'type',type);let group;
  if(record.flags2&0x100){if(type===call(h,'read',0x5412f8))continue;group=5;}else group=record.theme>=0&&record.theme<=3?record.theme:4;
  if(groups[group].length>=(group===4?100:50))throw new RangeError('BattleInfo 제외 메뉴의 원문 지역 지식 배열 범위');groups[group].push(call(h,'knowledge',type));
 }
 for(const group of [3,0,2,1,4,5])sortKnowledgeRecords(groups[group],call(h,'types')); // 빈 그룹도 원본처럼 같은 정렬 부모에 전달한다.
 const headings=['Wind','Rain','Thunder','Sun','','Spells'];
 for(const group of [5,3,0,1,2]){ // 기타 그룹은 수집·정렬하지만 메뉴에는 넣지 않는다.
  if(!groups[group].length)continue;call(h,'beginVertical');
  for(const record of groups[group]){const description=call(h,'description',record.type),label=format('~y~E%s',description),command=call(h,'read',0x5429e0);call(h,'item',label,command,record.type,true);} // 설명은 정렬값을 재사용하지 않고 다시 읽는다.
  const heading=call(h,'translate',headings[group]),child=call(h,'take');call(h,'submenu',heading,child);
 }
 call(h,'attach');
}
