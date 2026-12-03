// 서버 뉴스/blacklist의 실제 mtime·binary 전체 읽기 장치다. renderer에는 Node API를 노출하지 않는다.
'use strict';
const fs=require('node:fs'); // 실제 메인 파일 장치만 사용한다.

// 생성은 파일/시계를 조회하지 않으며 선택된 현재 파일만 읽는다.
class RootSharedFileWatch {
    // 실제 fs 또는 같은 동기 계약의 명시 장치다.
    #fs;
    // 사용: new RootSharedFileWatch().devices()를 같은 SharedFiles owner에 공급한다.
    constructor(injectedFs=fs) { this.#fs=injectedFs; }
    // _wstat64의 초 단위 mtime을 signed DWORD로 보존한다. 부재/조회 실패는 NULL이다.
    modificationTime(file) { let status;try{status=this.#fs.statSync(file,{bigint:true});}catch{return null;}if(typeof status.mtimeNs!=='bigint')throw new TypeError('R 실제 파일 mtime 나노초 입력 필요');let seconds=status.mtimeNs/1000000000n;if(status.mtimeNs<0n&&status.mtimeNs%1000000000n)seconds--;return Number(BigInt.asIntN(32,seconds)); }
    // 실제 binary/끝 길이를 확인한 뒤 정확한 길이만 읽는다. 열기/읽기 실패는 NULL이며 범위/할당 실패는 전파한다.
    readWhole(file) {
        let descriptor;try{descriptor=this.#fs.openSync(file,'r');}catch{return null;}
        try{let status;try{status=this.#fs.fstatSync(descriptor,{bigint:true});}catch{return null;}if(typeof status.isFile==='function'&&!status.isFile())return null;const length=status.size;if(typeof length!=='bigint'||length<0n||length>2147483647n)throw new RangeError('R 전체 파일 길이의 signed DWORD 범위');const bytes=Buffer.alloc(Number(length));let offset=0;
            // 실제 파일이 줄어들면 완료되지 않은 prefix를 새 뉴스로 공개하지 않는다.
            while(offset<bytes.length){let read;try{read=this.#fs.readSync(descriptor,bytes,offset,bytes.length-offset,null);}catch{return null;}if(!read)return null;if(read<0||read>bytes.length-offset)throw new RangeError('R 실제 전체 파일 read 반환 범위');offset+=read;}return bytes;
        }finally{try{this.#fs.closeSync(descriptor);}catch{/* 원문 기본 ifstream의 종료 실패를 새 caller 예외로 만들지 않는다. */}}
    }
    // 같은 실제 owner의 현재 파일 장치만 hook에 빌린다.
    devices() { return{modificationTime:(file)=>this.modificationTime(file),readWhole:(file)=>this.readWhole(file)}; }
}

module.exports={RootSharedFileWatch}; // 메인 전용 현재 파일 감시 장치다.
