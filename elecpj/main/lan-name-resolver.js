// 같은 링크의 LLMNR/mDNS IPv4 응답만 받아 지정 이름을 해석한다.
'use strict';
const dgram=require('node:dgram'); // 링크 로컬 UDP 소켓만 생성한다.
const crypto=require('node:crypto'); // 요청마다 실제 무작위 질문 ID를 만든다.
const os=require('node:os'); // 현재 로컬 인터페이스와 자신의 이름만 읽는다.
const net=require('node:net'); // 숫자 IPv4 형식을 확인하며 이름 조회는 하지 않는다.
// 표시할 수 있는 사설·루프백·링크 로컬 주소만 게임에 반환한다.
function lan(address){const[a,b]=address;return a===127||a===10||(a===172&&b>=16&&b<=31)||(a===192&&b===168)||(a===169&&b===254);}
// IPv4 문자열을 네 바이트로 변환하며 유효하지 않으면 null이다.
function address(value){return net.isIPv4(value)?Uint8Array.from(value.split('.'),Number):null;}
// 주소와 네트워크 마스크를 같은 인터페이스의 네 바이트로 검사한다.
function sameSubnet(first,second,mask){return first.every((value,index)=>(value&mask[index])===(second[index]&mask[index]));}
// DNS 레이블은 UTF-8 호스트·선택적 local만 허용하고 외부 도메인은 보내지 않는다.
function normalized(value){const name=value.normalize('NFC').toLowerCase().replace(/\.$/u,''),labels=name.split('.');if(labels.length>2||labels.length===2&&labels[1]!=='local'||labels.some(label=>!label||Buffer.byteLength(label,'utf8')>63||!/^[\p{L}\p{N}_](?:[\p{L}\p{N}_-]*[\p{L}\p{N}_])?$/u.test(label)))return null;return labels.join('.');}
// 이름을 DNS 질문으로 인코딩하며 mDNS 레거시 unicast도 같은 실제 질문을 사용한다.
function question(name,id){const labels=name.split('.'),parts=[Buffer.alloc(12)];parts[0].writeUInt16BE(id,0);parts[0].writeUInt16BE(1,4);/* 각 레이블을 원래 순서의 길이와 바이트로 쓴다. */for(const label of labels){const bytes=Buffer.from(label,'utf8');parts.push(Buffer.from([bytes.length]),bytes);}parts.push(Buffer.from([0,0,1,0,1]));return Buffer.concat(parts);}
// 압축 포인터와 악성 순환·잘린 레이블을 제한해 DNS 이름과 다음 물리 위치를 읽는다.
function readName(bytes,start){let pos=start,end=-1;const labels=[],seen=new Set();/* 포인터 순환과 길이를 제한하며 이름을 읽는다. */for(let steps=0;steps<128;steps++){if(pos>=bytes.length||seen.has(pos))throw new Error('잘못된 DNS 이름');seen.add(pos);const size=bytes[pos];if((size&0xc0)===0xc0){if(pos+1>=bytes.length)throw new Error('짧은 DNS 포인터');if(end<0)end=pos+2;pos=((size&0x3f)<<8)|bytes[pos+1];continue;}if(size&0xc0)throw new Error('잘못된 DNS 레이블');pos++;if(!size)return{name:labels.join('.').toLowerCase(),next:end<0?pos:end};if(pos+size>bytes.length)throw new Error('짧은 DNS 레이블');labels.push(new TextDecoder('utf-8',{fatal:true}).decode(bytes.subarray(pos,pos+size)).normalize('NFC'));pos+=size;}throw new Error('긴 DNS 이름');}
// 응답 이름·ID·레코드·송신 링크를 확인하고 같은 링크의 IPv4 A만 반환한다.
function answer(bytes,remote,sourcePort,id,name,iface){
 try{if(!Buffer.isBuffer(bytes)||bytes.length<12||remote.port!==sourcePort||!address(remote.address)||!sameSubnet(address(remote.address),iface.ip,iface.mask)||bytes.readUInt16BE(0)!==id)return null;const flags=bytes.readUInt16BE(2),questions=bytes.readUInt16BE(4),answers=bytes.readUInt16BE(6);if((flags&0x8000)===0||(flags&0x7a0f)!==0||(sourcePort===5355&&(flags&0x0500)!==0)||questions!==1||answers>256)return null;let pos=12;
  /* 응답이 반복한 질문이 요청과 같은지 확인한다. */for(let i=0;i<questions;i++){const q=readName(bytes,pos);pos=q.next;if(pos+4>bytes.length||q.name!==name||bytes.readUInt16BE(pos)!==1||(bytes.readUInt16BE(pos+2)&0x7fff)!==1)return null;pos+=4;}
  /* 각 응답 레코드에서 같은 이름의 유효한 A를 찾는다. */for(let i=0;i<answers;i++){const rr=readName(bytes,pos);pos=rr.next;if(pos+10>bytes.length)return null;const type=bytes.readUInt16BE(pos),klass=bytes.readUInt16BE(pos+2)&0x7fff,ttl=bytes.readUInt32BE(pos+4),length=bytes.readUInt16BE(pos+8);pos+=10;if(pos+length>bytes.length)return null;if(rr.name===name&&type===1&&klass===1&&ttl>0&&length===4){const result=Uint8Array.from(bytes.subarray(pos,pos+4));if(lan(result)&&sameSubnet(result,iface.ip,iface.mask))return result;}pos+=length;}
 }catch{return null;}return null;
}
// 각 실제 IPv4 인터페이스의 주소·마스크만 보관하며 중복과 외부 IP를 제외한다.
function localInterfaces(inventory){const result=[],seen=new Set();/* 각 인터페이스와 그 주소를 검사한다. */for(const entries of Object.values(inventory))/* 각 주소의 로컬 서브넷을 검사한다. */for(const entry of entries??[]){const ip=address(entry.address),mask=address(entry.netmask);if(entry.family!=='IPv4'||entry.internal||!ip||!mask||!lan(ip)||seen.has(entry.address))continue;const bits=Buffer.from(mask).readUInt32BE(0),inverse=(~bits)>>>0;if(!bits||((inverse&(inverse+1))>>>0)!==0)continue;seen.add(entry.address);result.push({text:entry.address,ip,mask});}return result;}
// 한 링크에만 TTL 1 멀티캐스트 질문을 보내고 정상 응답이나 제한 시간에서 소켓을 반납한다.
function query(iface,name,protocol,{makeSocket=()=>dgram.createSocket('udp4'),timeout=800,random=()=>crypto.randomInt(1,65536),signal}={}){
 const port=protocol==='llmnr'?5355:5353,target=protocol==='llmnr'?'224.0.0.252':'224.0.0.251',id=random(),packet=question(name,id);
 return new Promise(resolve=>{let socket,timer,done=false;const abort=()=>finish(null),finish=value=>{if(done)return;done=true;clearTimeout(timer);signal?.removeEventListener('abort',abort);if(!socket){resolve(value);return;}try{socket.close(()=>resolve(value));}catch{/* 아직 bind하지 않았거나 이미 닫힌 소켓은 추가 반납할 필요가 없다. */resolve(value);}};try{if(signal?.aborted){finish(null);return;}socket=makeSocket();signal?.addEventListener('abort',abort,{once:true});if(signal?.aborted){finish(null);return;}socket.once('error',()=>finish(null));socket.on('message',(data,remote)=>{const result=answer(data,remote,port,id,name,iface);if(result)finish(result);});timer=setTimeout(()=>finish(null),timeout);socket.bind(0,iface.text,()=>{if(done)return;try{socket.setMulticastTTL(1);socket.setMulticastInterface(iface.text);socket.send(packet,port,target,error=>{if(error)finish(null);});}catch{finish(null);}});}catch{finish(null);}});
}
// 외부 DNS 조회를 하지 않고 숫자·자기 이름·링크 내 두 이름 프로토콜만 선택한다.
async function resolveLanIpv4Name(value,devices={}){
 if(typeof value!=='string'||!value.length||value.length>79||Buffer.byteLength(value,'utf8')>79||value.includes('\0'))return{address:null,error:10022};
 const numeric=address(value);if(numeric)return lan(numeric)?{address:numeric,error:0}:{address:null,error:10013};
 const name=normalized(value);if(!name)return{address:null,error:11001};
 const local=localInterfaces((devices.interfaces??os.networkInterfaces)()),own=(devices.hostname??os.hostname)().normalize('NFC').toLowerCase();
 if(name==='localhost')return{address:Uint8Array.of(127,0,0,1),error:0};
 if(name===own||name===own+'.local')return local.length?{address:local[0].ip,error:0}:{address:null,error:11004};
 if(!local.length)return{address:null,error:11001};
 const llmnr=name.endsWith('.local')?name.slice(0,-6):name,mdns=llmnr+'.local',run=devices.query??query;
 const requests=local.flatMap(iface=>[run(iface,llmnr,'llmnr',{signal:devices.signal}),run(iface,mdns,'mdns',{signal:devices.signal})]),results=await Promise.all(requests);/* 인터페이스 우선 순서대로 처음의 유효한 응답을 반환한다. */for(const result of results)if(result)return{address:result,error:0};return{address:null,error:11001};
}
module.exports={resolveLanIpv4Name,lan,normalized,question,readName,answer,localInterfaces,query,sameSubnet};
