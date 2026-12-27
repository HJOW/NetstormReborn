// 최종 Root owner가 사용하는 실제 OS 시계/주소·파일/진단 장치다. renderer에는 Node API를 노출하지 않는다.
'use strict';
const fs=require('node:fs'); // 동기 raw 파일·출력과 사용자 Diagnostics만 처리한다.
const os=require('node:os'); // 실제 우선순위/uptime/현재 어댑터를 조회한다.
const path=require('node:path'); // 현재 OS 절대 설치/사용자 경로만 소유한다.
const {performance}=require('node:perf_hooks'); // MSVC elapsed clock 대응의 실제 프로세스 경과 밀리초다.
// asctime의 영어 요일/월 순서이며 현재 로컬 날짜를 조회한 뒤에만 사용한다.
const WEEKDAYS=Object.freeze(['Sun','Mon','Tue','Wed','Thu','Fri','Sat']),MONTHS=Object.freeze(['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec']);
// 현재 datetime의 원문19BYTE 접두다. locale·ISO 날짜로 바꾸지 않는다.
function rootTimestamp(date=new Date()) { const pair=(value)=>String(value).padStart(2,'0');return WEEKDAYS[date.getDay()]+' '+MONTHS[date.getMonth()]+' '+String(date.getDate()).padStart(2,' ')+' '+pair(date.getHours())+':'+pair(date.getMinutes())+':'+pair(date.getSeconds()); }
// Windows CRT 텍스트 출력의 LF→CRLF만 적용하고 임의 UTF-8 재해석은 하지 않는다.
function consoleBytes(bytes) { if(process.platform!=='win32')return bytes;const result=[];for(const byte of bytes){if(byte===10)result.push(13);result.push(byte);}return Buffer.from(result); }
// 실제 stdio 실패 반환은 C++ fprintf처럼 후속 원문 로그를 중단시키지 않는다.
function rootWrite(descriptor,input) { const bytes=consoleBytes(input);let offset=0;try{while(offset<bytes.length){const count=fs.writeSync(descriptor,bytes,offset,bytes.length-offset);if(!count)break;offset+=count;}}catch{/* 원문 fprintf 반환을 소비하지 않는다. */} }
// 선택된 실제 프로세스/경고·LAN 사전 알림은 상위 main/worker의 callback이어야 한다.
function need(callback,name) { if(typeof callback!=='function')throw new Error('R OS의 선택된 실제 장치 미연결:'+name);return callback; }
// 현재 실제 파일이 없을 때만 NULL이며 접근 오류/디렉터리 읽기를 빈 파일로 바꾸지 않는다.
function readFile(file) { try{return fs.readFileSync(file);}catch(error){if(error.code==='ENOENT'||error.code==='ENOTDIR')return null;throw error;} }
// 현재 OS 어댑터를 루프백이 맨 뒤인 순서로 돌려준다. 첫 LAN 주소가 서버 자신의 주소가 되어 로그인 범위와 방장 주소에 쓰인다.
// Windows는 원래 루프백이 마지막이지만 Linux·Mac은 맨 앞이라, 그대로 쓰면 다른 컴퓨터의 참가자를 거절하고 방장 주소를 127.0.0.1로 알린다. (2026-12-28 E3042)
function interfaces() { const internal=(entries)=>Number(Boolean(entries?.some((entry)=>entry.internal)));return Object.values(os.networkInterfaces()).sort((left,right)=>internal(left)-internal(right)); }
// 어댑터 순서를 보존하고 IPv4만 네 바이트로 소유한다.
function adapters() { return interfaces().map((entries)=>({up:true,addresses:(entries??[]).filter((entry)=>entry.family==='IPv4').map((entry)=>({family:4,bytes:Uint8Array.from(entry.address.split('.').map(Number))})) })); }
// localhost/자기 이름은 현재 OS 주소만 사용하며 다른 이름의 외부 DNS를 실행하지 않는다.
function localName(name) { const value=String(name).split('\0',1)[0].toLowerCase();if(value!=='localhost'&&value!==os.hostname().toLowerCase())return null;for(const entries of interfaces())for(const entry of entries??[]){if(entry.family!=='IPv4'||(value==='localhost'&&(!entry.internal||!entry.address.startsWith('127.'))))continue;return Uint8Array.from(entry.address.split('.').map(Number));}return null; }

// 생성은 경로 값/실제 callback만 보관하고 파일/시계/우선순위·창/소켓을 실행하지 않는다.
class RootPlatformDevices {
    // 같은 불변 CWD·사용자 루트/모듈 경로와 선택된 실제 process/UI callback이다.
    #working;#user;#module;#callbacks;#stdout;#stderr;#virtual; // worker의 BYTE 논리 경로는 Unicode OS 경로와 분리한다.
    // 사용: new RootPlatformDevices({workingDirectory,userRoot,moduleDirectory,warning,exit,lanLaunch}).
    constructor({workingDirectory,userRoot,moduleDirectory=path.dirname(process.execPath),stdout=process.stdout.fd,stderr=process.stderr.fd,virtualPaths=false,...callbacks}) { this.#working=path.resolve(workingDirectory);this.#user=path.resolve(userRoot);this.#module=path.resolve(moduleDirectory);this.#callbacks=callbacks;this.#stdout=stdout;this.#stderr=stderr;this.#virtual=Boolean(virtualPaths); }
    // 원문 Windows 경로 구분자를 현재 OS 경로로 옮긴다. 상대 입력은 같은 가상CWD다.
    filePath(input) { return path.resolve(this.#working,String(input).split('\0',1)[0].replaceAll('\\',path.sep)); }
    // 실제 설정 파일/환경·FileSpec 값과 사용자 options.cfg 우선 입력이다. registry는 별도 실제 장치를 선택한다.
    configuration() { return{environment:(name)=>process.env[String(name).split('\0',1)[0]]??null,query:(file)=>({text:this.#virtual?String(file).split('\0',1)[0]:this.filePath(file),close(){/* 논리 FileSpec은 실제 OS handle을 보유하지 않는다. Unicode 경로 결합은 read/probe에서만 한다. */}}),probe:(file)=>Number(fs.existsSync(this.filePath(file))),read:(file)=>readFile(this.filePath(file)),userRead:(file)=>path.win32.basename(String(file)).toLowerCase()==='options.cfg'?readFile(path.join(this.#user,'Saves','options.cfg')):null,registryValue:(name,invalidRoot)=>need(this.#callbacks.registryValue,'registryValue')(name,invalidRoot)}; }
    // 실제 UTC/프로세스 uptime/우선순위와 초 경계 이벤트 루프 양보다. denied SetPriority는 Win32 반환 무시와 같다.
    clock() { return{milliseconds:()=>Math.floor(os.uptime()*1000)>>>0,utcSecond:()=>new Date().getUTCSeconds(),unixSeconds:()=>Math.floor(Date.now()/1000),yield:()=>new Promise((resolve)=>setTimeout(resolve,1)),priority:{get:()=>os.getPriority(),set:(value)=>{try{os.setPriority(typeof value==='string'?os.constants.priority.PRIORITY_HIGH:value);}catch(error){if(error.code!=='EACCES'&&error.code!=='EPERM'&&error.code!=='ERR_SYSTEM_ERROR')throw error;}}}}; }
    // 실제 동기 출력/로컬 asctime·사용자 binary HTML/JS stack와 상위 동기 경고다.
    trace() { return{output:(bytes)=>rootWrite(this.#stdout,bytes),stderr:(bytes)=>rootWrite(this.#stderr,bytes),timestamp:()=>rootTimestamp(),flush(){/* 출력이 동기 무버퍼 write이므로 fflush에서 더 보낼 사용자 버퍼가 없다. */},report:(bytes)=>{const directory=path.join(this.#user,'Diagnostics');fs.mkdirSync(directory,{recursive:true});fs.writeFileSync(path.join(directory,'assert.html'),bytes);},stack:()=>new Error('Root 실제 JavaScript 스택').stack,warning:(message)=>need(this.#callbacks.warning,'warning')(message)}; }
    // 현재 실제 OS 어댑터·자기 이름만 빌린다. 임의 loopback fallback을 추가하지 않는다.
    addresses() { return{adapters,resolveLocalName:localName}; }
    // 원문의 미작성 물리 경계에는 매번 별도 실제 allocator 구간을 공급한다. 임의0/관측 fixture로 채우지 않는다.
    allocate(length) { if(!Number.isInteger(length)||length<0||length>0x7fffffff)throw new RangeError('R OS allocator의 실제 signed 길이');return Buffer.allocUnsafeSlow(length); }
    // 원문 DWORD 시간과 실제 PID/프로세스 종료·메인 양보/사전 알림이다.
    process() { return{participantClock:()=>Math.floor(performance.now())>>>0,processId:()=>process.pid,exit:(code)=>need(this.#callbacks.exit,'exit')(code),stdout:(text)=>rootWrite(this.#stdout,Buffer.from(text)),moduleDirectory:()=>this.#module,yield:()=>new Promise((resolve)=>setImmediate(resolve)),lanLaunch:()=>need(this.#callbacks.lanLaunch,'lanLaunch')()}; }
}
module.exports={RootPlatformDevices,rootTimestamp,localName}; // main/worker 전용 장치이며 game renderer에 Node 객체를 전달하지 않는다.
