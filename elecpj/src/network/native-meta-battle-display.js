// 메타 전투섬의 현재 CS와 화면 객체를 원문 순서로 갱신한다.
import {projectMetaObject} from './native-meta-projection.js';

// 실제로 도달한 하위 장치만 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 전투 표시의 실제 장치 미연결:'+name);return h[name];}
// 선택한 필드의 실제 폭만 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 전투 표시의 실제 읽기 물리 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(i*8);return value>>>0;}
// 선택한 필드만 낮은 바이트부터 저장한다.
function put(bytes,at,value,width){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 전투 표시의 실제 쓰기 물리 부족');for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 같은 DWORD를 IEEE 단정도 값으로 해석한다.
function float(value){const view=new DataView(new ArrayBuffer(4));view.setUint32(0,value,true);return view.getFloat32(0,true);}

// 유효한 현재 전투만 선택해 객체 종류·투영·배치를 갱신한다.
export function updateNativeMetaBattle(battle,g,h){
 const record=g.challenge.battle(battle);if(!(read(record,0,1)&1))return;
 const sid=read(record,0x20),raw=need(h,'raw')(sid);if(read(raw,0x28,1)&8)return;
 const placed=!(read(raw,0xb,1)&4);if(placed)need(h,'unpop')(sid,0);need(h,'setKind')(sid,battle);
 put(raw,8,0,2);put(raw,0x1a,0,4);put(raw,0x23,10,1);
 const point=projectMetaObject(raw,g.challenge.projection(),g.view,g.screenFlags,float(read(record,0x10)),float(read(record,0x14)),0,false);
 if(placed)need(h,'move')(sid,point.position[0],point.position[1],0);
}
