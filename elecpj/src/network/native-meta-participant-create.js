// 20h 참가자 생성은 원래 기록에 쓰고 현재 장치를 원문 순서로 부른다.
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
import {sanitizeMissionPlayerName} from '../../../webpj/www/core/raw-mission-client-packets.js';
import {writeNativeMetaParticipantLabel} from './native-meta-participant-name.js';
// 선택된 장치만 도달 시점에 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('참가자 생성의 실제 장치 미연결:'+name);return h[name];}
// 지정 폭을 현재 물리에서 순서대로 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 생성의 실제 읽기 물리 부족');let value=0;for(let i=0;i<width;i+=1)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 지정 필드만 바꾸고 다른 기록은 보존한다.
function put(bytes,at,value,width=4){if(at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 생성의 실제 쓰기 물리 부족');for(let i=0;i<width;i+=1)bytes[at+i]=value>>>(8*i);}
// 첫 NUL 앞 원문 바이트를 한 글자씩 읽는다.
function text(bytes,at=0){const end=bytes.indexOf(0,at);if(end<0)throw new RangeError('참가자 생성의 실제 NUL 물리 부족');return Array.from(bytes.subarray(at,end),c=>String.fromCharCode(c)).join('');}
// 원문 참가자 필드, 이름, 장부, 표시 장치, 입장 및 자기 카메라를 순서대로 사용한다.
export function constructNativeMetaParticipant(r,p,marker,subscriber,h){
 put(r,0,read(p,4,1));put(r,4,read(p,5));put(r,0x4e,read(p,0x13));put(r,0x52,read(p,0x17,2),2);put(r,0x54,read(p,0x19));put(r,0x58,read(p,0x1d));put(r,0x5c,read(p,0x21,2),2);put(r,0x64,read(p,0x23)&0xffffffbf);put(r,0x9c,read(p,0x27));put(r,0xa0,read(p,0x2b));put(r,0xa4,read(p,0x2f,1));put(r,0xa8,read(p,0x30,1));put(r,0x60,read(p,0x31));
 const guild=new Uint8Array(60);currentAllocationBytes(guild);guild[0]=0;
 for(let i=0;;i+=1){const value=read(p,0x35+i,1);put(r,0x26+i,value,1);if(!value)break;} // NUL까지 원문 strcpy 부분 쓰기를 보존한다.
 if(need(h,'guildChanged')(read(r,4))){need(h,'guild')(read(r,4),guild);if(read(guild,0,1)){const end=text(guild).length;put(guild,end,0x003a797e);}}
 sanitizeMissionPlayerName(read(p,5),r.subarray(0x26));put(r,0xb4,read(p,9,2),2);put(r,0xb2,read(p,0xb,2),2);put(r,0xb0,10,2);put(r,0xac,read(p,0xd,1));need(h,'refreshCore')();let local=false;
 if(marker.value||read(r,4)===subscriber.value){need(h,'status')(5,read(r,0),false);need(h,'status')(3,read(r,0),true);local=true;marker.value=1;}
 const identity=new Uint8Array(6);put(identity,0,read(r,0x4e));put(identity,4,read(r,0x52,2),2);need(h,'image')(r.subarray(0xbc,0xd0),identity);const display=h.display;
 if(!read(r,0xc0))need(display,'assertion')('image.shape != NULL','\\Ns\\O\\Ch.cpp',0x2ee);
 const type=need(h,'participantType')(),object=need(h,'create')(type,2);put(r,0xb8,object);need(display,'setKind')(object,read(r,0));const raw=need(display,'raw')(object);if(!(read(raw,0xb,1)&4))need(display,'assertion')('isVoid()','c:\\ns\\o\\squid.h',0x282);put(raw,40,read(raw,40,1)&0xfe,1);need(display,'paintOwner')(object,read(r,0));put(raw,8,0,2);put(raw,0x1a,0);const y=read(r,0xa0),x=read(r,0x9c),bits=new DataView(new ArrayBuffer(8));bits.setUint32(0,x,true);bits.setUint32(4,y,true);need(display,'move')(object,bits.getFloat32(0,true),bits.getFloat32(4,true),0);
 writeNativeMetaParticipantLabel(r,text(guild),h.name);const label=need(h,'createName')();need(h,'selectable')(label,1);need(display,'replaceText')(label,'',0);need(h,'scrollable')(label,0);need(h,'reference')(label,object);put(r,0xd0,need(display,'gump')(label).serial);put(r,0xd4,label);need(display,'attach')(label,0,0,need(h,'root')(),1);
 if(!(read(p,0x23,1)&0x40))need(h,'enter')(read(r,0xb8),read(r,4)===subscriber.value);
 if(read(r,4)===subscriber.value){need(h,'intro')();if(!need(h,'noIntro')())need(h,'tell')('ChalIntro(1)');}
 if(local)need(h,'monitor')(r.subarray(0x26));
}
