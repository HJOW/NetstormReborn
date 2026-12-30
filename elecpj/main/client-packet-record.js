// Client 기록은 사용자 Diagnostics 아래에만 열고 Node/경로/descriptor를 renderer에 노출하지 않는다.
'use strict';
// 패킷 기록 파일에 쓰는 파일 시스템과 경로 모듈이다.
const fs=require('node:fs'),path=require('node:path');
const MAX_PACKET_BYTES=100000,MAX_OWNERS=32,OWNER_ID=/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/iu; // 같은 LAN 송신 scratch 상한과 한 문서의 실제 FILE owner 상한이다.
// 원문 첫NUL과 filename을 보존하되 양 OS 구분자·Windows ADS/장치명 탈출을 막는다.
function recordLeaf(name) { if(typeof name!=='string'||name.length>4096)throw new TypeError('Client 기록 파일명 길이/종류 오류');const leaf=name.split('\0')[0].split(/[\\/]/u).at(-1);if(!leaf||leaf==='.'||leaf==='..'||/[<>:"|?*]/u.test(leaf)||Array.from(leaf).some((character)=>character.charCodeAt(0)<32)||/[. ]$/u.test(leaf)||/^(con|prn|aux|nul|com[1-9]|lpt[1-9])(?:\.|$)/iu.test(leaf))throw new TypeError('Client 기록의 실제 파일 이름 거부');return leaf; }
// 고정 요청 필드는 장치 선택/파일 IO 전에 검사하되 현재 packet WORD 길이 검사는 Native 접두 작성 뒤에 남긴다.
function validateWrite(input) { if(!input||![Object.prototype,null].includes(Object.getPrototypeOf(input))||Object.keys(input).length!==6||['outgoing','wall','number','address','sender','packet'].some((name)=>!Object.hasOwn(input,name)))throw new TypeError('Client 기록 쓰기 필드 오류');if(typeof input.outgoing!=='boolean'||typeof input.wall!=='number'||!Number.isInteger(input.number)||input.number<0||input.number>0xffffffff||!Number.isInteger(input.address)||input.address<0||input.address>0xffffffff||!Number.isInteger(input.sender)||input.sender< -0x80000000||input.sender>0x7fffffff||!(input.packet instanceof Uint8Array)||input.packet.length>MAX_PACKET_BYTES)throw new TypeError('Client 기록 쓰기 물리/폭 오류');return input; }
// 실제 파일 하나의 w+b/여섯 fwrite/fflush·close 효과를 보유한다. 생성은 IO를 실행하지 않는다.
class ClientPacketRecordFile {
    #root;#directory;#io;#file=null; // 고정 사용자 경로와 현재 실제 descriptor만 보관한다.
    // 사용자 루트와 Diagnostics 폴더 경로를 확정하고 파일 장치를 보관한다.
    constructor(root,{io=fs}={}) { this.#root=path.resolve(root);this.#directory=path.join(this.#root,'Diagnostics');this.#io=io; }
    // 사용자 루트/Diagnostics의 실제 종류를 확인해 junction을 따라 설치/다른 폴더에 쓰지 않는다.
    #directories() { for(const directory of [this.#root,this.#directory]){let status;try{status=this.#io.lstatSync(directory);}catch(error){if(error.code==='ENOENT')continue;throw error;}if(!status.isDirectory()||status.isSymbolicLink())throw new Error('Client 기록 디렉터리 종류 오류');} } // 두 고정 부모만 검사한다.
    // 먼저 이전 FILE을 닫고 선택된 파일명만 사용자 Diagnostics에 연다. fopen 실패는 false다.
    open(name) { this.close();const leaf=recordLeaf(name);this.#directories();this.#io.mkdirSync(this.#directory,{recursive:true});this.#directories();const file=path.join(this.#directory,leaf);let status;try{status=this.#io.lstatSync(file);}catch(error){if(error.code!=='ENOENT')throw error;}if(status&&(!status.isFile()||status.isSymbolicLink()))return false;if(status&&(status.mode&0o222)===0)return false;try{this.#file=this.#io.openSync(file,'w+');}catch{return false;}return true; }
    // 각 실제 쓰기 오류/짧은 쓰기도 뒤 Native 쓰기를 막거나 앞선 파일을 롤백하지 않는다.
    #write(bytes) { try{return this.#io.writeSync(this.#file,bytes)===bytes.length;}catch{return false;} }
    // 21BYTE 접두를 다섯 번 쓴 뒤 현재 선언 길이를 읽고 한 번 본문을 쓴다. length 인수는 쓰지 않는다.
    write(input) {
        validateWrite(input);if(this.#file===null)throw new Error('Client 기록의 실제 NULL FILE');let complete=true;const put=(bytes)=>{if(!this.#write(bytes))complete=false;},wall=Buffer.alloc(8),number=Buffer.alloc(4),address=Buffer.alloc(4),sender=Buffer.alloc(4);wall.writeDoubleLE(input.wall);number.writeUInt32LE(input.number);address.writeUInt32LE(input.address);sender.writeInt32LE(input.sender);put(Buffer.of(input.outgoing?1:0));put(wall);put(number);put(address);put(sender);
        const packet=input.packet;if(packet.length<4)throw new RangeError('Client 기록의 현재 packet WORD 물리 부족');const count=packet[2]|packet[3]<<8;if(count>packet.length)throw new RangeError('Client 기록의 현재 선언 길이/물리 범위');put(packet.subarray(0,count));try{this.#io.fsyncSync(this.#file);}catch{complete=false;}return complete; // Node writeSync에는 FILE 버퍼가 없어 최종 fsync로 실제 쓰기 완료 경계를 제공한다.
    }
    // 닫기 실패도 현재 FILE을 반납하고 진단용 false만 반환한다.
    close() { if(this.#file===null)return true;const file=this.#file;this.#file=null;try{this.#io.closeSync(file);return true;}catch{return false;} }
}
// 한 문서의 세대별 FILE만 보유해 늦은 이전 Client close가 새 Client 기록을 닫지 않는다.
class ClientPacketRecordFiles {
    #root;#options;#files=new Map(); // 생성은 실제 FILE/폴더를 만들지 않는다.
    // 사용자 루트와 파일 장치 옵션을 저장하며 파일은 아직 만들지 않는다.
    constructor(root,options={}) { this.#root=root;this.#options=options; }
    // 원문 open만 새 파일 owner를 만들며 같은 ID 재개방은 기존 FILE을 먼저 닫는다.
    open(id,name) { let file=this.#files.get(id);if(!file){if(this.#files.size>=MAX_OWNERS)throw new RangeError('Client 기록 owner 상한');file=new ClientPacketRecordFile(this.#root,this.#options);this.#files.set(id,file);}return file.open(name); }
    // 기존 실제 ID만 쓸 수 있고 누락한 FILE을 성공으로 바꾸지 않는다.
    write(id,input) { const file=this.#files.get(id);if(!file)throw new Error('Client 기록 FILE owner 누락');return file.write(input); }
    // 닫기는 없는 ID도 원문 빈 FILE처럼 무효과이며 해당 세대만 제거한다.
    close(id) { const file=this.#files.get(id);this.#files.delete(id);return file?file.close():true; }
    // main의 문서/앱 최종 반납에서 남은 자기 FILE만 닫는다.
    dispose() { for(const id of this.#files.keys())this.close(id); } // 같은 순서로 실제 owner들을 반납한다.
}
// 최상위 현재 문서/정확한 schema/폭/파일명을 선택 장치보다 먼저 검사하는 고정 동기 IPC다.
function makeClientPacketRecordHandler({getFiles,isTrustedSender,onError=null}) { return(event,...args)=>{try{if(!isTrustedSender(event)||args.length!==1)throw new Error('Client 기록 호출자/인수 거부');const input=args[0];if(!input||![Object.prototype,null].includes(Object.getPrototypeOf(input))||typeof input.id!=='string'||!OWNER_ID.test(input.id)||!['open','write','close'].includes(input.op))throw new TypeError('Client 기록 owner/연산 거부');const keys=input.op==='open'?['op','id','name']:input.op==='write'?['op','id','record']:['op','id'];if(Object.keys(input).length!==keys.length||keys.some((name)=>!Object.hasOwn(input,name)))throw new TypeError('Client 기록 요청 필드 거부');if(input.op==='open')recordLeaf(input.name);if(input.op==='write')validateWrite(input.record);const files=getFiles();event.returnValue={ok:true,value:input.op==='open'?files.open(input.id,input.name):input.op==='write'?files.write(input.id,input.record):files.close(input.id)};}catch(error){try{onError?.(error);}catch{/* 실제 기록 요청 오류를 공통 로그 오류로 덮지 않는다. */}event.returnValue={ok:false,error:String(error?.message??error).slice(0,2048)};}}; }
module.exports={ClientPacketRecordFile,ClientPacketRecordFiles,makeClientPacketRecordHandler,MAX_PACKET_BYTES};
