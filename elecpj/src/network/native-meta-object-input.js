// 메타 참가자·전투섬의 배율 관문과 메뉴·3×3 좌석 입력이다.
// 원문 단일 좌석 표이며 중앙에는 자리가 없다.
const SEATS=Object.freeze([4,1,7,2,0xffffffff,3,6,0,5]);
// PE의 네 원문 명령 주소를 현재 명령 DWORD로 바꾼다.
export function metaObjectInputCommandValue(address){switch(address>>>0){case 0x542754:return 0x02000017;case 0x542ac0:return 0x020000f3;case 0x5428a4:return 0x0200006b;case 0x542a94:return 0x020000e8;default:return undefined;}}
// 선택된 실제 장치만 도달한 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 객체 입력의 선택된 실제 장치 미연결');return h[name];}
// 지정한 현재 BYTE 폭만 낮은 자리부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 객체 입력의 현재 필드 물리 범위');let result=0;/* 지정된 바이트만 원래 순서로 조립한다. */for(let i=0;i<width;i++)result|=bytes[at+i]<<(8*i);return result>>>0;}
// 같은 DWORD 비트를 원문 단정도 좌표로 해석한다.
function floating(bits){const data=new DataView(new ArrayBuffer(4));data.setUint32(0,bits,true);return data.getFloat32(0,true);}
// x86 하위 DWORD 산술과 signed IDIV 뒤에만 0~2를 선택한다.
function cell(hotspot,mouse,origin,extent){const value=Math.imul(((hotspot+mouse-origin)|0),3)|0;extent|=0;if(!extent||(value===-2147483648&&extent===-1))throw new RangeError('메타 좌석의 Native IDIV 오류 경계');const index=Math.trunc(value/extent);return index<0?0:index>1?2:index;}
// 실제 현재 객체만 보고 참가자 메뉴·전투 메뉴·빈 좌석 요청을 선택한다.
export function inputNativeMetaObject(sid,object,event,globals,h){const fixed=((((read(object,0x1a)&0x3fff)<<16)>>>0)+read(object,8,2))>>>0;if(fixed&&fixed!==0x10000)return false;
 if(read(object,10,1)!==globals.challenge.battleType){need(h,'playerMenu')(read(object,0xc,2),{x:event.x,y:event.y});return true;}
 if(((event.code>>>0)&0x03ffffff)===0x20000){need(h,'begin')();const name=need(h,'typeName')();if(typeof name!=='string'||[...name].some(char=>char.charCodeAt(0)>255))throw new TypeError('메타 제목의 실제 바이트 문자열 필요');const title=name+'\n';if(title.length>=256)throw new RangeError('원문 메타 제목의256BYTE 물리 범위');need(h,'title')(title);if(need(h,'helpWord')()==null)need(h,'assertion')('helpWord','.\\Metadisplay.cpp',0x1fe);const type=read(object,10,1),helpCommand=need(h,'command')(0x542754),help=need(h,'helpWord')();if(help==null)throw new Error('메타 제목 진단복귀 뒤 Native NULL helpWord 접근');need(h,'item')(help,helpCommand,type);const own=globals.challenge.participant(globals.localOwner>>>0),battle=read(own,0xa4);if(battle&&battle===read(object,0xc,2)&&(read(own,0x64,1)&4)){const parameter=need(h,'descriptionParameter')(battle),text=need(h,'translate')('Change Description...');need(h,'item')(text,need(h,'command')(0x542ac0),parameter);}need(h,'reference')(sid,{x:event.x,y:event.y});return true;}
 const point=need(h,'project')(floating(read(object,0xe)),floating(read(object,0x12))),frame=need(h,'frameZero')(read(object,10,1)),column=cell(frame[2],event.x,point.x,frame[0]),row=cell(frame[3],event.y,point.y,frame[1]),seat=SEATS[column+row*3];if(seat!==0xffffffff){const battle=read(object,0xc,2),record=globals.challenge.battle(battle);if((read(record,0x18)|0)<79&&(read(record,0x1c)|0)>77&&!read(record,0x38+seat*4)){const ownBattle=read(globals.challenge.participant(globals.localOwner>>>0),0xa4),parameter=((battle<<8)|seat)>>>0;if(ownBattle&&ownBattle!==battle){need(h,'query')(`QueryLeaveJoinChalBattle(${parameter})`);return true;}need(h,'queue')(need(h,'command')(0x5428a4),0,parameter);}}return true;
}
