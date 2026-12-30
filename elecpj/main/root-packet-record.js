// R의 실제 방향/시계/주소/sender/패킷 기록을 사용자 Diagnostics에 보관한다. 근거: cpppj/src/root/PacketRecord.cpp.
'use strict';
// Root 패킷 기록을 파일에 쓰는 파일 시스템 모듈이다.
const fs=require('node:fs');
// 기록 파일 경로를 조립하는 경로 모듈이다.
const path=require('node:path');

// 현재 선택된 BYTE 범위만 복사한다. 선언 길이 오류보다 앞선 접두 기록을 되돌리지 않는다.
function field(bytes,offset,width) { if(!(bytes instanceof Uint8Array)||offset>bytes.length||width>bytes.length-offset)throw new RangeError('R 기록의 현재 필드 물리 범위');return Buffer.from(bytes.subarray(offset,offset+width)); }
// 원문 현재 DWORD를 little endian4BYTE로 직렬화한다.
function dword(value) { const bytes=Buffer.allocUnsafe(4);bytes.writeUInt32LE(value>>>0);return bytes; }
// 원문 현재 double을 little endian8BYTE로 직렬화한다.
function double(value) { const bytes=Buffer.allocUnsafe(8);bytes.writeDoubleLE(value);return bytes; }

// 기록 하나의 파일/열기 실패 뒤 enabled1과 같은 장기 ClockState 참조를 소유한다.
class RootPacketRecord {
    // 생성 시 OS/파일을 열지 않으며 메인이 정한 사용자 루트만 보관한다.
    #clock;#directory;#io;#file=null;#enabled=0;
    // 사용: new RootPacketRecord({clock,root}). io는 선택된 실제 파일 실패 검사를 위한 장치다.
    constructor({clock,root,io=fs}) { this.#clock=clock;this.#directory=path.resolve(root,'Diagnostics');this.#io=io; }
    // 원문 fclose의 실패 반환을 사용하지 않으며 현재 enabled부터 내린다. 두 번 닫아도 무해하다.
    close() { this.#enabled=0;if(this.#file!==null){try{this.#io.closeSync(this.#file);}catch{/* 원문 반환 무시를 보존한다. */}this.#file=null;} }
    // 먼저 이전 파일을 닫고 현재 이름의 leaf만 사용자 Diagnostics 아래에 w+b로 연다.
    open(name) {
        this.close();const text=String(name).split('\0',1)[0],leaf=path.win32.basename(text);
        if(!leaf||leaf==='.'||leaf==='..'||/[\\/]$/u.test(text))throw new TypeError('R 기록 파일의 실제 파일 이름 필요');
        this.#io.mkdirSync(this.#directory,{recursive:true});this.#enabled=1;
        try{this.#file=this.#io.openSync(path.join(this.#directory,leaf),'w+');}catch{/* 원문 fopen 실패는 enabled1/NULL로 남겨 다음 선택 쓰기에서 거부한다. */}
    }
    // 개별 fwrite 반환을 검사하지 않는 원문과 같이 짧은 쓰기/오류 뒤에도 다음 필드 쓰기를 계속한다.
    #write(bytes) { try{this.#io.writeSync(this.#file,bytes);}catch{/* 이미 기록된 바이트/현재 표를 되돌리지 않는다. */} }
    // length 인자는 원문처럼 사용하지 않고 다섯 접두 쓰기 뒤 현재 헤더 WORD의 본문을 쓴다.
    write(outgoing,connection,packet,length) {
        if(!this.#enabled)return;if(this.#file===null)throw new Error('R 기록 enabled1의 원문 NULL FILE 쓰기 거부');
        const address=field(connection.address,4,4);this.#write(Buffer.from([outgoing?1:0]));this.#write(double(this.#clock.wall));this.#write(dword(this.#clock.frameNumber));this.#write(address);this.#write(dword(connection.sender));
        const count=field(packet,2,2).readUInt16LE();if(count>packet.length)throw new RangeError('R 기록의 현재 패킷 선언/물리 길이 범위');this.#write(Buffer.from(packet.subarray(0,count)));
        // 동기 write는 OS까지 전달되어 원문의 fflush 뒤와 같은 버퍼 경계다. 디스크 fsync는 추가하지 않는다.
    }
    // 같은 owner의 파일/현재 시계를 설정 openRecord와 전송 방향 기록에 연결한다. 등록 자체는 IO가 없다.
    bind(config,transport) { config.openRecord=(name)=>this.open(name);transport.record=(...args)=>this.write(...args); }
}

// 메인 전용 owner만 공개하고 OS 파일 번호나 파일 장치는 렌더러에 전달하지 않는다.
module.exports={RootPacketRecord};
