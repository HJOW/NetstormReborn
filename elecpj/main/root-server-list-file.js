// Root 서버 목록의 실제 Node binary 읽기·사용자 Saves 쓰기를 담당한다. 근거: cpppj/src/root/ServerListFile.cpp.
'use strict';
const fs=require('node:fs'); // 현재 프로세스의 실제 파일 장치이며 renderer/모드에는 노출하지 않는다.

// 같은 장기 목록의 이름 고리·storage가 고른 실제 경로만 사용한다. 생성은 IO가 없다.
class RootServerListFiles {
    // 오류/부분 쓰기 검사는 명시 fs 계약으로 분리할 수 있으며 기본값은 실제 OS다.
    #fs;
    // injectedFs는 openSync/readSync/writeSync/closeSync/statSync의 실제 동기 계약이다.
    constructor(injectedFs=fs) { this.#fs=injectedFs; }
    // 이름/경로 선택 뒤 현재 표를 비우고 첫256BYTE만 보관하되 전체LF/EOF까지 소비한다.
    reload(list) {
        const name=String(list._names.format([{kind:-2,text:'..'},{kind:-2,text:'d'},{kind:-3,text:'rootservers.dat'}])),filePath=list._storage.workingFile(name);let present=false;
        try{this.#fs.statSync(filePath);present=true;}catch{ /* 원문의 exists(error)와 같은 부재/조회 실패 분기다. */ }
        list.clear();if(!present)return;const file=this.#fs.openSync(filePath,'r'),input=Buffer.alloc(1);let eof=false;
        try{
            // 마지막 실패 fread가 EOF를 쓰므로 빈 마지막 행도 한 번 처리한다.
            while(!eof){
                const line=new Uint8Array(257);let byte=0,offset=0;
                // 긴 줄도256BYTE 이후를 버리면서 실제LF/EOF까지 모두 읽는다.
                for(;;){
                    let error=null;try{const read=this.#fs.readSync(file,input,0,1,null);if(read)byte=input[0];else eof=true;}catch(caught){error=caught;}
                    if(offset<256)line[offset]=byte;if(offset===2147483647)throw new RangeError('R 서버 목록 줄 길이의 원문 signed 범위');offset++;if(byte===10||eof)break;if(error)throw error;
                }
                if(list.flags&1){
                    // 원문의257BYTE 전체 CR/LF 제거는 첫 내부CR도 문자열 종단으로 바꾼다.
                    for(let at=0;at<line.length;at++)if(line[at]===13||line[at]===10)line[at]=0;
                }
                if(line[0])list.add(line,false);
            }
        }finally{try{this.#fs.closeSync(file);}catch{ /* C++ fclose 반환은 읽기/쓰기 caller가 소비하지 않는다. */ }}
        list.recalculate();
    }
    // 설치 입력 존재와 무관하게 storage의 사용자 Saves에 현재 순서/첫NUL/LF 규칙으로 저장한다.
    save(list) {
        const file=this.#fs.openSync(list._storage.writableFile('rootservers.dat'),'w+');
        try{
            // 현재 비NULL 행만 읽으며 기존LF가 있는 행에는 추가LF를 붙이지 않는다.
            for(let index=0;index<list.count();index++){
                const entry=list.entry(index);if(entry===null)continue;const end=entry.indexOf(0),text=entry.subarray(0,end<0?entry.length:end);
                try{this.#fs.writeSync(file,text,0,text.length);}catch{ /* 원문 fwrite 반환/오류는 뒤 행 쓰기를 중단시키지 않는다. */ }
                if(!text.includes(10))try{this.#fs.writeSync(file,Uint8Array.of(10),0,1);}catch{ /* 같은 원문 LF 쓰기의 실패 반환도 소비하지 않는다. */ }
            }
        }finally{try{this.#fs.closeSync(file);}catch{ /* 원문 fclose 실패를 새 성공/오류 분기로 바꾸지 않는다. */ }}
    }
}

module.exports={RootServerListFiles}; // main 전용 실제 파일 부모만 명시적으로 내보낸다.
