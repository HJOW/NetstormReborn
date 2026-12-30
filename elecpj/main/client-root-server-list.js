// Client의 단일 !rootservers.dat를 사용자 Saves에만 쓴다. renderer는 파일명/경로를 지정하지 않는다.
'use strict';
// 패킷 기록 파일에 쓰는 파일 시스템과 경로 모듈이다.
const fs=require('node:fs'),path=require('node:path');
const MAX_ROOT_SERVER_BYTES=16*1024*1024; // IPC/파일 읽기의 고정 상한이며 원문 행 개수 제한은 추가하지 않는다.
// 실제 BYTE 문자열/행 수신만 허용하고 Node의 latin1 자동 절삭으로 잘못된 Unicode 입력을 숨기지 않는다.
function validateRows(rows) { if(!Array.isArray(rows))throw new TypeError('Root 서버 목록의 실제 행 배열 필요');let size=0;for(const row of rows){if(typeof row!=='string')throw new TypeError('Root 서버 목록의 실제 BYTE 행 필요');for(let at=0;at<row.length;at++)if(row.charCodeAt(at)>255)throw new TypeError('Root 서버 목록의 좁은 BYTE 문자열 필요');size+=row.length+1;if(size>MAX_ROOT_SERVER_BYTES)throw new RangeError('Root 서버 목록의 IPC 바이트 상한');}return rows; } // 각 행은 NUL/개행도 원문 입력으로 유지한다.
// 설치 자료 두 경로는 읽기만 하고 사용자 고정 파일만 명시적으로 생성한다.
class ClientRootServerListFile {
    #root;#directory;#file;#installed;#io; // main이 확정한 고정 사용자/자료 경로와 실제 파일 장치다.
    // 생성 단계에 디렉터리/파일을 만들거나 읽지 않는다.
    constructor(root,dataDirectory,{io=fs}={}) { this.#root=path.resolve(root);this.#directory=path.join(this.#root,'Saves');this.#file=path.join(this.#directory,'!rootservers.dat');this.#installed=['!rootservers.dat','rootservers.dat'].map((name)=>path.resolve(dataDirectory,name));this.#io=io; }
    // 사용자 루트/Saves의 링크를 거부하고 부재 부모는 조용히 지나간다.
    #directories() { for(const directory of [this.#root,this.#directory]){let status;try{status=this.#io.lstatSync(directory);}catch(error){if(error.code==='ENOENT')continue;throw error;}if(!status.isDirectory()||status.isSymbolicLink())throw new Error('Root 서버 저장 디렉터리 종류 오류');} } // 두 고정 경로만 확인한다.
    // 실제 부재만 다음 후보를 선택한다. 오류/링크/특수 파일을 빈 목록으로 바꾸지 않는다.
    #read(file) { let status;try{status=this.#io.lstatSync(file);}catch(error){if(error.code==='ENOENT')return null;throw error;}if(!status.isFile()||status.isSymbolicLink()||status.size>MAX_ROOT_SERVER_BYTES)throw new Error('Root 서버 파일 종류/크기 오류');return Uint8Array.from(this.#io.readFileSync(file)); }
    // 사용자→DataDir/!rootservers.dat→DataDir/rootservers.dat 순서이며 빈 파일도 존재로 처리한다.
    load() { this.#directories();for(const file of [this.#file,...this.#installed]){const bytes=this.#read(file);if(bytes!==null)return bytes;}return null; } // 첫 실제 존재한 파일만 읽는다.
    // 원문 w+b 열기 실패는 false로 복귀하고 행별 첫NUL/LF 규칙과 짧은 쓰기의 부분 효과를 보존한다.
    save(rows) {
        validateRows(rows);this.#directories();this.#io.mkdirSync(this.#directory,{recursive:true});this.#directories();let status;try{status=this.#io.lstatSync(this.#file);}catch(error){if(error.code!=='ENOENT')throw error;}if(status&&(!status.isFile()||status.isSymbolicLink()))throw new Error('Root 서버 쓰기 파일 종류 오류');if(status&&(status.mode&0o222)===0)return false;let descriptor;try{descriptor=this.#io.openSync(this.#file,'w+');}catch{return false;}
        let complete=true;const write=(bytes)=>{try{if(this.#io.writeSync(descriptor,bytes)!==bytes.length)complete=false;}catch{complete=false;}}; // fwrite 실패/짧은 쓰기도 다음 원문 행을 막지 않으며 진단 결과만 보존한다.
        try{for(const row of rows){const text=row.split('\0')[0];write(Buffer.from(text,'latin1'));if(!text.includes('\n'))write(Buffer.of(10));}}finally{try{this.#io.closeSync(descriptor);}catch{complete=false;}}return complete; // 앞선 부분 쓰기를 롤백하거나 임의 재시도하지 않는다.
    }
}
// 최상위 문서·정확한 두 연산/인수를 장치 생성/파일 접근보다 먼저 검사한다.
function makeClientRootServerListHandler({getFile,isTrustedSender,onError=null}) { return(event,...args)=>{try{if(!isTrustedSender(event)||args.length!==1)throw new Error('Root 서버 파일 호출자/인수 거부');const input=args[0];if(!input||![Object.prototype,null].includes(Object.getPrototypeOf(input))||!['load','save'].includes(input.op))throw new TypeError('Root 서버 파일 연산 거부');const fields=input.op==='save'?['op','rows']:['op'];if(Object.keys(input).length!==fields.length||fields.some((key)=>!Object.hasOwn(input,key)))throw new TypeError('Root 서버 파일 필드 거부');if(input.op==='save')validateRows(input.rows);const file=getFile();event.returnValue={ok:true,value:input.op==='load'?file.load():file.save(input.rows)};}catch(error){try{onError?.(error);}catch{/* 기록 오류가 원래 파일 오류를 가리지 않는다. */}event.returnValue={ok:false,error:String(error?.message??error).slice(0,2048)};}}; }
module.exports={ClientRootServerListFile,makeClientRootServerListHandler,MAX_ROOT_SERVER_BYTES};
