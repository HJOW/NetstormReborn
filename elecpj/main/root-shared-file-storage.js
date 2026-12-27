// R 관리 파일의 사용자 Saves 우선 읽기/자동 저장과 실제 텍스트 입력을 담당한다. 근거: SharedFileStorage.cpp.
'use strict';
const fs=require('node:fs'); // 실제 메인 파일 장치이며 renderer/모드에 노출하지 않는다.
const path=require('node:path'); // 현재 OS의 wide/UTF-8 파일 경로를 사용한다.

// std::ifstream의 현재 open/eof/fail과 BYTE peek/get을 보관한다. 생성은 실제 파일 열기 한 번만 한다.
class RootTextFileInput {
    // 같은 실제 파일/OS 텍스트 모드와 최대 한 BYTE의 선행 반환이다.
    #fs;#file=null;#platform;#eof=false;#fail=false;#peeked=null;#raw=null;
    // 열기 실패는 원문 기본 ifstream처럼 fail 상태이며 임의 번들 fallback/빈 파일 생성은 하지 않는다.
    constructor(file,injectedFs=fs,platform=process.platform) { this.#fs=injectedFs;this.#platform=platform;try{this.#file=this.#fs.openSync(file,'r');}catch{this.#fail=true;} }
    // 현재 실제 stream 상태를 각각 조회한다. fail과 eof를 같은 bool로 합치지 않는다.
    isOpen() { return this.#file!==null; }
    // EOF를 실제 read가 관측했을 때만 반환한다.
    eof() { return this.#eof; }
    // open/read/빈 get 실패를 유지한다.
    fail() { return this.#fail; }
    // 선택된 형식 입력의 실패를 같은 현재 stream에 기록한다.
    setFail() { this.#fail=true; }
    // 원시 한 BYTE를 실제 파일에서 읽으며 실패와 EOF를 구별한다.
    #readRaw() { if(this.#raw!==null){const byte=this.#raw;this.#raw=null;return byte;}const bytes=Buffer.alloc(1);try{const count=this.#fs.readSync(this.#file,bytes,0,1,null);return count?bytes[0]:null;}catch{this.#fail=true;return null;} }
    // Windows CRT 텍스트의 CRLF→LF/CTRL-Z EOF를 처리하고 그 외 BYTE를 보존한다.
    #readText() { const byte=this.#readRaw();if(byte===null||this.#platform!=='win32')return byte;if(byte===26)return null;if(byte!==13)return byte;const next=this.#readRaw();if(next===10)return 10;if(next!==null)this.#raw=next;return 13; }
    // 현재 BYTE를 소비하지 않는다. 실패한 stream에서 파일을 다시 읽지 않는다.
    peek() { if(this.#fail)return null;if(this.#peeked!==null)return this.#peeked;if(this.#eof)return null;this.#peeked=this.#readText();if(this.#peeked===null&&!this.#fail)this.#eof=true;return this.#peeked; }
    // 현재 선행 BYTE를 한 번 소비한다.
    get() { const byte=this.peek();if(byte!==null)this.#peeked=null;return byte; }
    // ifstream.get(buffer,capacity,delimiter)의 최대capacity-1/미소비 delimiter·빈 추출 실패다.
    getUntil(capacity,delimiter=0) {
        if(!Number.isInteger(capacity)||capacity<1||capacity>0x7fffffff)throw new RangeError('R 텍스트 입력 실제 buffer capacity');const bytes=[];
        // 실제 delimiter/EOF/용량까지 읽고 뒤 입력과 종단 BYTE는 소비하지 않는다.
        while(!this.#fail&&bytes.length+1<capacity){const byte=this.peek();if(byte===null||byte===delimiter)break;bytes.push(this.get());}
        if(!bytes.length)this.#fail=true;return Uint8Array.from(bytes);
    }
    // 실제 close 한 번 뒤 open 상태를 해제한다. 원문의 close 실패는 stream fail로 보관한다.
    close() { if(this.#file===null)return;const file=this.#file;this.#file=null;try{this.#fs.closeSync(file);}catch{this.#fail=true;} }
}

// string은 현대 CPP UTF-8이며 raw 파일/관리 표 BYTE 입력은 그대로 보존한다.
function bytesOf(value) { if(typeof value==='string')return Buffer.from(value,'utf8');if(value instanceof Uint8Array)return value;throw new TypeError('R 관리 파일의 실제 문자열 BYTE 필요'); }
// CRT text 출력은 각 LF 앞에 CR을 삽입하며 이미 있는 CR도 삭제하지 않는다.
function textOutput(bytes,platform) { if(platform!=='win32')return bytes;const output=[];for(const byte of bytes){if(byte===10)output.push(13);output.push(byte);}return Uint8Array.from(output); }

// 실제 사용자 루트/설치 입력과 메인 fs 수명만 빌린다. 생성/경로 변경은 IO를 하지 않는다.
class RootSharedFileStorage {
    // 같은 현재 CWD/dataPrefix·사용자 Saves와 선택된 OS/파일 장치다.
    #working;#data;#saves;#module;#fs;#paths;#platform;
    // 사용: new RootSharedFileStorage(cwd,data,userRoot,{moduleDirectory,fs,platform}).
    constructor(workingDirectory,dataDirectory,userRoot,options={}) { this.#working=workingDirectory;this.#data=dataDirectory;this.#paths=options.paths??path;this.#saves=this.#paths.join(this.#paths.resolve(userRoot),'Saves');this.#module=options.moduleDirectory??this.#paths.dirname(process.execPath);this.#fs=options.fs??fs;this.#platform=options.platform??process.platform; }
    // 원문이 만든 '\\' 구분 이름을 현재 OS의 구분자로 바꾼다. Windows에서는 같은 문자열이다. (2026-12-28 E3041)
    #local(name) { return String(name).replaceAll('\\',this.#paths.sep??path.sep); }
    // 최종 Configuration의 현재 dataPrefix만 갱신한다. 상대 접두는 프로세스 CWD가 아니라 이 저장소의 CWD가 기준이다.
    dataDirectory(directory) { this.#data=this.#paths.resolve(this.#working,this.#local(directory)); }
    // 단일 실제 이름만 선택하고 writable일 때만 점 이름을 추가 거부한다.
    #leaf(name,writable=false) { if(typeof name!=='string'||!name||name.includes('\0')||this.#paths.basename(name)!==name||this.#paths.parse(name).root||(writable&&(name==='.'||name==='..')))throw new TypeError('R 관리 파일의 단일 파일 이름 필요');return name; }
    // 원문의 exists(error_code)는 부재만 false이며 다른 조회 오류를 파일시스템 오류로 전파한다.
    #exists(file) { try{this.#fs.statSync(file);return true;}catch(error){if(error?.code==='ENOENT'||error?.code==='ENOTDIR')return false;throw error;} }
    // 존재하는 사용자 파일이 읽기 불가여도 설치 파일로 되돌리지 않는다.
    #select(name,fallback) { const leaf=this.#leaf(name),candidate=this.#paths.join(this.#saves,leaf);return this.#exists(candidate)?candidate:this.#paths.join(fallback,leaf); }
    // 사용자 Saves→현재 CWD, 부재인 세.server에만 모듈 옆 불변 server 자산을 적용한다.
    openWorking(name) { let selected=this.#select(name,this.#working);if(['Admin.server','Update.server','Guild.server'].includes(name)){let present=true;try{present=this.#exists(selected);}catch{/* 원문 fallback 조건은 조회 오류가 없는 부재뿐이다. */}if(!present)selected=this.#paths.join(this.#module,'server',name);}return new RootTextFileInput(selected,this.#fs,this.#platform); }
    // 같은 사용자 우선 정책과 현재 dataPrefix를 실제 전체 읽기/시각 경로로 반환한다.
    dataFile(name) { return this.#select(name,this.#data); }
    // 원문 상대 디렉터리는 CWD 기준이며 사용자 Saves에서는 같은 마지막 파일명만 우선한다.
    workingFile(name) { const relative=this.#local(name),parent=this.#paths.dirname(relative),fallback=this.#paths.isAbsolute(relative)?parent:this.#paths.join(this.#working,parent);return this.#select(this.#paths.basename(relative),fallback); }
    // 모든 자동 파일은 사용자 Saves를 만든 뒤 그 아래 단일 이름으로 반환한다.
    writableFile(name) { const leaf=this.#leaf(name,true);this.#fs.mkdirSync(this.#saves,{recursive:true});return this.#paths.join(this.#saves,leaf); }
    // 기본 ofstream의 실패 상태를 유지하고 뒤의 caller 필드 조회/검사는 계속 수행한다.
    #output(name,write) {
        const filePath=this.writableFile(name);let file=null,failed=false;try{file=this.#fs.openSync(filePath,'w');}catch{failed=true;}
        // 각 endl은 직접 동기 OS 쓰기로 배출된다. fsync를 추가한 디스크 동기화로 바꾸지 않는다.
        const append=(value)=>{if(failed)return;const bytes=textOutput(bytesOf(value),this.#platform);try{if(this.#fs.writeSync(file,bytes,0,bytes.length)!==bytes.length)failed=true;}catch{failed=true;}};
        try{write(append);}finally{if(file!==null)try{this.#fs.closeSync(file);}catch{/* 원문 기본 stream의 close 실패는 caller에 새 예외를 만들지 않는다. */}}
    }
    // blacklist는 같은 signed DWORD writer와 파일 이름만 공유한다.
    saveBlacklist(subscribers) { this.saveSubscribers('blacklist.txt',subscribers); }
    // 현재 순서의 signed DWORD와 endl을 사용자 파일에 쓴다. 중복을 임의 제거하지 않는다.
    saveSubscribers(name,subscribers) { this.#output(name,(append)=>{for(const subscriber of subscribers)append((subscriber|0)+'\n');}); }
    // 현재16BYTE의 첫NUL만 쓰고 writer에서 주소를 다시 정규화하지 않는다.
    saveAddresses(addresses) { this.#output('ipbanlist.txt',(append)=>{for(const address of addresses){if(!(address instanceof Uint8Array)||address.length!==16)throw new RangeError('R IP 저장의 실제16BYTE 문자열 범위');const end=address.indexOf(0);if(end<0)throw new RangeError('R IP 저장의 실제16BYTE 문자열 범위');append(Uint8Array.from([...address.subarray(0,end),10]));}}); }
}

module.exports={RootTextFileInput,RootSharedFileStorage}; // 메인 전용 실제 파일 장치만 내보낸다.
