// 현재 길드/요청의 실제 필드·공백/endl을 사용자 Saves에 저장한다. 근거: SharedGuildStorage.cpp.
'use strict';
const fs=require('node:fs'); // 메인 전용 실제 파일 장치다.
const {RootSharedFileStorage}=require('./root-shared-file-storage.js'); // 같은 경로/읽기·일반 writer를 상속한다.

// modern CPP UTF-8 또는 raw BYTE의 첫NUL 전을 선택한다. 이름을 인용/이스케이프하지 않는다.
function cstring(input) { const bytes=typeof input==='string'?Buffer.from(input,'utf8'):input;if(!(bytes instanceof Uint8Array))throw new TypeError('R 길드 저장의 실제 문자열 BYTE 필요');const end=bytes.indexOf(0);return bytes.subarray(0,end<0?bytes.length:end); }
// 실제 vector size의 unsigned DWORD 범위를 검증한다.
function count(value) { if(!Number.isSafeInteger(value)||value<0||value>0xffffffff)throw new RangeError('R 길드 저장의 DWORD 개수 범위');return value; }
// CRT text 출력은 각 LF 앞에 CR을 삽입하며 기존 CR을 제거하지 않는다.
function textBytes(bytes,platform) { if(platform!=='win32')return bytes;const output=[];for(const byte of bytes){if(byte===10)output.push(13);output.push(byte);}return Buffer.from(output); }

// 같은 경로/일반 파일 API에 길드 writer를 더한 최종 메인 저장소다. 생성은 IO를 하지 않는다.
class RootSharedGuildStorage extends RootSharedFileStorage {
    // 부모와 같은 실제 fs/OS 텍스트 모드를 사용한다.
    #fs;#platform;
    // 최종 서버 owner는 일반 저장소 대신 이 전체 저장소를 같은 인자로 생성한다.
    constructor(workingDirectory,dataDirectory,userRoot,options={}) { super(workingDirectory,dataDirectory,userRoot,options);this.#fs=options.fs??fs;this.#platform=options.platform??process.platform; }
    // 원문 ofstream처럼 endl마다 배출하고 예외 종료에도 이미 쓴 접두를 최선 flush한다.
    #output(name,write) {
        const target=this.writableFile(name);let file=null,failed=false,chunks=[];try{file=this.#fs.openSync(target,'w');}catch{failed=true;}
        // caller의 현재 필드 조회는 실패 뒤에도 수행되며 실제 stream 쓰기만 억제한다.
        const append=(value)=>{if(failed)return;chunks.push(typeof value==='string'?Buffer.from(value,'utf8'):Buffer.from(value));};
        // 같은 현재 row의 실제 복사 BYTE만 쓰고 실패/부분 반환은 다음 쓰기에서도 유지한다.
        const flush=()=>{if(failed||!chunks.length)return;const bytes=textBytes(Buffer.concat(chunks),this.#platform);chunks=[];try{if(this.#fs.writeSync(file,bytes,0,bytes.length)!==bytes.length)failed=true;}catch{failed=true;}};
        try{write({write:append,endl:()=>{append('\n');flush();}});}finally{flush();if(file!==null)try{this.#fs.closeSync(file);}catch{/* 기본 ofstream의 close 실패는 새 caller 예외를 만들지 않는다. */}}
    }
    // 현재 모집상태/이름/암호/회원 수와 각 signed DWORD 회원을 원문 행/마지막 공백 그대로 쓴다.
    saveGuilds(guilds) {
        this.#output('guild.txt',(output)=>{const total=count(guilds.length);output.write(String(total));output.endl();
            // 현재 목록 순서만 따르고 이름/암호의 공백이나 중복 회원을 바꾸지 않는다.
            for(let index=0;index<total;index++){const guild=guilds[index];output.write((guild.recruiting|0)+' ');output.write(cstring(guild.name));output.write(' ');output.write(cstring(guild.password));output.write(' ');const members=count(guild.members.length);output.write(members+' ');
                // 각 회원은 현재 DWORD를 signed로 출력하며 마지막 공백도 남긴다.
                for(let member=0;member<members;member++)output.write((guild.members[member]|0)+' ');output.endl();}
        });
    }
    // 요청마다 subscriber 뒤 endl과 선두공백 승인DWORD/endl의 실제 두 줄을 저장한다.
    saveGuildRequests(requests) {
        this.#output('guildreq.txt',(output)=>{const total=count(requests.length);output.write(String(total));output.endl();
            // 승인값을 bool로 축소하지 않고 첫 줄이 flush된 뒤 현재 승인값을 읽는다.
            for(let index=0;index<total;index++){const request=requests[index];output.write(cstring(request.guild));output.write(' ');output.write(cstring(request.playerName));output.write(' ');output.write(String(request.subscriber|0));output.endl();output.write(' ');output.write(String(request.approved|0));output.endl();}
        });
    }
}

module.exports={RootSharedGuildStorage}; // 같은 실제 사용자 파일 장치만 메인에서 내보낸다.
