// 일반 부착과 메타 관문 뒤 실제 PlayerInfo의 버튼·글자·기하를 작성한다.
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {battleSlotRank} from '../../../webpj/www/core/raw-battle-option-slots.js';

// 선택한 효과의 실제 장치만 요구한다.
function call(h,name,...args){if(typeof h?.[name]!=='function')throw new Error('PlayerInfo 배치의 실제 장치 미연결');return h[name](...args);}
// 선택된 CS 필드의 BYTE 또는 DWORD를 원문 순서로 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('PlayerInfo 배치의 실제 CS 범위');let value=0;for(let i=0;i<width;i+=1)value=(value|(bytes[at+i]<<(8*i)))>>>0;return value;} // 낮은 BYTE부터 합친다.
// 현재 참가자 이름의 첫 NUL 앞 바이트를 보존한다.
function name(bytes){if(!(bytes instanceof Uint8Array)||bytes.length<0x26)throw new RangeError('PlayerInfo 이름의 실제 CS 범위');const end=bytes.indexOf(0,0x26);if(end<0)throw new RangeError('PlayerInfo 이름의 실제 NUL 없음');let result='';for(let i=0x26;i<end;i+=1)result+=String.fromCharCode(bytes[i]);return result;} // 바이트를 순서대로 복사한다.
// 원문 고정 256BYTE 서식 범위다.
function format(text){if(typeof text!=='string'||displayTextCodec.encode(text).length>=256)throw new RangeError('PlayerInfo 실제 256BYTE 서식 범위');return text;}
// 현재 자식의 표시 비트만 갱신한다.
function visible(h,token,value){const node=call(h,'node',token);node.flags=value?(node.flags|1)>>>0:(node.flags&0xfffffffe)>>>0;}
// 계산값과 배율 결과를 각각 float로 저장한다.
function width(h,token,value){const node=call(h,'node',token);node.baseWidth=Math.fround(value);node.width=Math.fround(value*node.scale);}
// 같은 글자 노드의 현재 문맥을 정상 파싱 뒤에만 복원한다.
function icon(h,token,context,text){const node=call(h,'node',token),saved=node.textContext;node.textContext=context;call(h,'parse',token,text);node.textContext=saved;}
// 같은 현재 CS·표면·버튼을 읽고 원문 순서로 파생 패널을 배치한다.
export function layoutNativeMetaPlayerInfo(token,globals,h){
 const panel=call(h,'player',token);call(h,'push',panel.text);call(h,'push',panel.button);call(h,'push',panel.start);call(h,'push',panel.master);
 const textFlags=call(h,'textFlags',panel.text);if(read(call(h,'participant',globals.owner),0x64,1)&4)textFlags.value=(textFlags.value|8)>>>0;else textFlags.value=(textFlags.value&~8)>>>0;
 call(h,'read',0x5bec2c);const yellow=call(h,'read',0x59afd8),emptyContext=[0,0,yellow,0,0,0,1,1];let extraHeight=0;
 if(!panel.player){call(h,'replace',panel.text,'');call(h,'append',panel.text,'Slot empty\n',emptyContext,0);call(h,'enabled',panel.button,false);call(h,'value',panel.button,0);call(h,'enabled',panel.start,false);call(h,'value',panel.start,0);}
 else {
  const participant=call(h,'participant',panel.player),record=call(h,'battleRecord',read(participant,0xa4));if(!(record instanceof Uint8Array)||record.length<0x59)throw new RangeError('PlayerInfo 실제 전투 옵션 범위');const options=record.subarray(0x59),ownMaster=Boolean(read(call(h,'participant',globals.owner),0x64)&4);
  textFlags.value=(textFlags.value&~0x10)>>>0;call(h,'enabled',panel.start,false);visible(h,panel.start,false);visible(h,panel.master,false);let metadata=0;call(h,'enabled',panel.button,true);visible(h,panel.button,true);const targetMaster=read(participant,0x64)&4;
  if(targetMaster&&!ownMaster){visible(h,panel.master,true);extraHeight=call(h,'node',panel.master).baseHeight;}
  else if(ownMaster){
   if(targetMaster){visible(h,panel.start,true);call(h,'enabled',panel.start,true);const battle=call(h,'battleRecord',read(participant,0xa4));
    for(let slot=0;slot<8;slot+=1){ // 첫 미준비 참가자에서만 시작 버튼을 끈다.
     const other=read(battle,0x38+slot*4);if(!other)continue;const flags=read(call(h,'participant',other),0x64);if(!(flags&2)||!(flags&0x2000)){call(h,'enabled',panel.start,false);visible(h,panel.start,false);break;}
    }
    metadata=panel.player;extraHeight=call(h,'node',panel.start).baseHeight;
   }else metadata=panel.player;textFlags.value=(textFlags.value|0x10)>>>0;
  }
  if(!(read(participant,0x64,1)&2)){call(h,'readyButton',panel.button).entry=0;call(h,'value',panel.button,0);}
  else{call(h,'value',panel.button,1);call(h,'readyButton',panel.button).entry=(read(participant,0x64)&0x2000)?1:0;}
  if(panel.player!==globals.owner)call(h,'enabled',panel.button,false);
  call(h,'replace',panel.text,'');const slot=read(participant,0xa8),nameColor=call(h,'read',(0x5c78b0+slot*4)>>>0),iconContext=[2,0,call(h,'read',0x5b5e58),1,0,call(h,'read',0x5bec2c),1,1];
  call(h,'readyButton',panel.button).untouchedC0=(read(participant,0x64)&0x2000)?call(h,'read',(0x5accfc+slot*4)>>>0):call(h,'read',0x5bec3c);
  const special=Boolean(read(options,0x3f+read(participant,0xa8),1)),textNode=call(h,'node',panel.text),saved=textNode.textContext;textNode.textContext=iconContext;
  call(h,'parse',panel.text,format(`~[T${(panel.player+100)|0}]`));call(h,'parse',panel.text,special?'~[IfortGump.L10]':'~[IfortGump.L9]');call(h,'parse',panel.text,'~[T0]');
  if(!special){call(h,'parse',panel.text,format(`~[T${(panel.player+200)|0}]`));call(h,'parse',panel.text,format(`~[IfortGump.L${read(options,0x47+read(participant,0xa8),1)+11}]`));call(h,'parse',panel.text,'~[T0]');}textNode.textContext=saved;
  for(const flag of [0x800,0x200]){ // 각 상태 아이콘은 현재 문맥을 별도로 보관하고 복원한다.
   if(read(participant,0x64)&flag)icon(h,panel.text,iconContext,flag===0x800?'~[IfortGump.L1]':'~[IfortGump.L0]');
  }
  if(!special){call(h,'parse',panel.text,format(`~[T${(panel.player+300)|0}]`));const rank=battleSlotRank(options,read(participant,0xa8)|0),pictures=call(h,'rankPicture',rank);call(h,'parse',panel.text,format(pictures));call(h,'parse',panel.text,'~[T0]');}
  const nameContext=[2,0,(read(participant,0x64)&0x2000)?nameColor:call(h,'read',0x5bec3c),0,0,0,1,1];
  if(read(participant,0x64,1)&4)call(h,'append',panel.text,name(participant),nameContext,metadata);
  else call(h,'parse',panel.text,format(`~[T${(panel.player+400)|0}]~B~E~[C.${nameContext[2]|0}]${name(participant)}~[T0]`));call(h,'appendDefault',panel.text,'\n');
 }
 call(h,'attach',panel.button,0,0,0,0);call(h,'requestTop',panel.text);call(h,'fitContent',panel.text);const textWidth=panel.baseWidth-call(h,'node',panel.button).baseWidth-2;width(h,panel.text,textWidth);
 call(h,'attach',panel.text,Math.fround(call(h,'node',panel.button).baseWidth+2),0,0,0);call(h,'attach',panel.start,Math.fround((panel.baseWidth-call(h,'node',panel.start).baseWidth)*0.5),Math.fround(call(h,'node',panel.text).baseHeight+2),0,0);
 call(h,'attach',panel.master,0,Math.fround(call(h,'node',panel.text).baseHeight+2),0,0);const panelHeight=extraHeight+call(h,'node',panel.text).baseHeight+2;const base=call(h,'node',token);base.baseHeight=Math.fround(panelHeight);base.height=Math.fround(panelHeight*base.scale);
}
