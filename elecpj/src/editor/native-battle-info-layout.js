// 일반 부착과 메타 관문 뒤 실제 BattleInfo의 옵션·제외 목록을 배치한다.
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {prepareMetaBattleSettings} from './native-battle-settings.js';

// 선택한 실제 장치만 요구한다.
function call(h,name,...args){if(typeof h?.[name]!=='function')throw new Error('BattleInfo 배치의 실제 장치 미연결');return h[name](...args);}
// 현재 전투 옵션의 선택된 BYTE만 읽는다.
function byte(bytes,at){if(!(bytes instanceof Uint8Array)||at>=bytes.length)throw new RangeError('BattleInfo 배치의 실제 옵션 BYTE 범위');return bytes[at];}
// 원문 256BYTE 서식 결과의 경계를 유지한다.
function format(text){if(typeof text!=='string'||displayTextCodec.encode(text).length>=256)throw new RangeError('BattleInfo 배치의 실제 256BYTE 서식 범위');return text;}
// 원문 옵션 범주의 실제 아이콘 문자열이다.
function category(option){if(option>0&&option<5)return '~[I93.110]';if(option>4&&option<11)return '~[I93.117]';if(option>10&&option<14)return '~[I93.116]';if(option>=14&&option<=21)return '~[I93.115]';return '~[I93.112]';}
// 원래 계산값의 기본 폭과 배율 결과를 따로 float로 저장한다.
function width(h,token,value){const node=call(h,'node',token);node.baseWidth=Math.fround(value);node.width=Math.fround(value*node.scale);}
// 원래 계산값의 기본 높이와 배율 결과를 따로 float로 저장한다.
function height(h,token,value){const node=call(h,'node',token);node.baseHeight=Math.fround(value);node.height=Math.fround(value*node.scale);}
// 같은 스크롤 제목·요약·본문과 현재 옵션 물리를 사용한다.
export function layoutNativeMetaBattleInfo(token,h){
 const panel=call(h,'battle',token);call(h,'push',panel.title);call(h,'push',panel.body);call(h,'push',panel.summary);
 call(h,'replace',panel.title,'');const titleFlags=call(h,'textFlags',panel.title);titleFlags.value=(titleFlags.value&~8)>>>0;titleFlags.value=(titleFlags.value&~0x10)>>>0;call(h,'scrollable',panel.title,1);call(h,'slider',panel.title,1);
 call(h,'replace',panel.body,'');const bodyFlags=call(h,'textFlags',panel.body);bodyFlags.value=(bodyFlags.value&~8)>>>0;bodyFlags.value=(bodyFlags.value&~0x10)>>>0;
 if(panel.battle){const record=call(h,'battleRecord',panel.battle);if(byte(record,0)&1){
  if(record.length<0x59)throw new RangeError('BattleInfo 실제 전투 옵션 범위');const options=record.subarray(0x59);titleFlags.value=(titleFlags.value|8)>>>0;prepareMetaBattleSettings(panel,byte(options,0));
  call(h,'parse',panel.title,'~y~E~[T1]Game Type~[T0]\n');const type=call(h,'optionValue',options,0);call(h,'parse',panel.title,format(`~a~[T1]~w~E${type}~[T0]\n`));
  call(h,'parse',panel.title,'~y~E~[T23]Game Options~[T0]~w~[T24]  (~sSort By~w)~[T0]\n');
  for(let option=1;option<22;option+=1){ // 현재 활성 설정만 원문 순서로 출력한다.
   const setting=panel.settings[option];if(!setting)throw new RangeError('BattleInfo 실제 설정 범위');
   if(panel.mode===2){if(!setting[1])continue;const value=call(h,'optionValue',options,option),name=call(h,'optionName',option);call(h,'parse',panel.title,format(`${category(option)}~[T${option+1}]~w~E${name}: ~[T0]~[T${option+27}]~i${value}~[T0]\n`));}
   else {if(byte(options,option)===setting[0]||!setting[1])continue;const value=call(h,'optionValue',options,option),name=call(h,'optionName',option);call(h,'parse',panel.title,format(`${category(option)}~[T${option+1}]~w~E${name}: ~[T0]~i${value}~[T0]\n`));}
  }
  if(panel.mode===1)call(h,'parse',panel.title,'~w~E~[T23]Click To Add~[T0]\n');call(h,'parse',panel.title,'~y~E~[T1000]Excluded:~[T0]\n');let excluded=0;
  while(excluded<byte(options,0x16)){ // 원문처럼 매 반복마다 현재 개수를 다시 읽는다.
   const typeNumber=byte(options,0x17+excluded),name=call(h,'description',typeNumber),tag=byte(options,0x17+excluded)+122;call(h,'parse',panel.title,format(`~j~E${excluded+1}) ~[T${tag}]~N~w${name}~[T0]\n`));excluded+=1;
  }
  if(excluded+122<162){const add=call(h,'translate','Click To Add');call(h,'parse',panel.title,format(`~j~E${excluded+1}) ~[T1000]~N~w${add}~[T0]\n`));}
 }}
 width(h,panel.summary,panel.baseWidth);width(h,panel.title,panel.baseWidth);height(h,panel.title,panel.baseHeight);
 if(!panel.bytes[0]){call(h,'requestTop',panel.title);call(h,'requestTop',panel.body);panel.bytes[0]=1;}
 call(h,'attach',panel.title,0,0,token,0);call(h,'attach',panel.summary,Math.fround((panel.baseWidth-call(h,'node',panel.summary).baseWidth)*0.5),Math.fround(call(h,'node',panel.title).baseHeight+2),token,0);
 call(h,'attach',panel.body,0,Math.fround(call(h,'node',panel.summary).y+call(h,'node',panel.summary).baseHeight+2),token,0);
}
