// CPP와 같은 독립 외곽 입력만 만들며 기대 결과/해제 상태는 계산하지 않는다.
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
// 비정렬 입력 DWORD의 실제 네 BYTE만 작성한다.
function put(bytes,at,value) { new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true); }
// 제품 공개 API에 같은25입력과 실제 allocator의 미작성 A5/NULL만 공급한다.
export function clientChallengeArrayCase(name) {
    let failAllocation=false,storage=new Uint8Array(30).fill(0xcc),header=storage.subarray(3,27),result='',failed=false,cs=null;
    const owner=new ClientChallengeGlobals({allocate:(size)=>failAllocation?null:new Uint8Array(size).fill(0xa5)});
    // 토큰을 결과에 기록할 뿐 이후의 독립 포인터 입력은 바꾸지 않는다.
    const allocate=(size)=>{const token=owner.allocateArray(size);if(result)result+=',';result+=String(token);return token;};
    try {
        if(name==='zero')allocate(0);
        else if(name==='sequence'){allocate(1);allocate(16);allocate(0);}
        else if(name==='failure'||name==='retry'){failAllocation=true;allocate(8);failAllocation=false;if(name==='retry')allocate(8);}
        else if(name==='huge')allocate(0xffffffffffffffffn);
        else {
            allocate(8);allocate(12);
            if(name==='independent'||name==='reset'||name==='cs-header'){owner.prepare();cs=owner.bytes();if(name==='cs-header'){storage=new Uint8Array();header=cs.subarray(17,41);header.fill(0xcc);}if(name==='reset'){owner.prepare();owner.current=0;owner.prepare();}}
            if(name==='current-invalid')owner.current=99;
            if(name==='alias'){allocate(30);header=owner.arrayBytes(3).subarray(3,27);header.fill(0xcc);}
            put(header,0,name==='clear-none'||name==='clear-second'?0:name==='bad-first'?99:1);
            put(header,4,name==='clear-none'||name==='clear-first'?0:name==='duplicate'?1:name==='bad-second'?99:2);
            if(name==='failure-existing'){failAllocation=true;allocate(7);failAllocation=false;allocate(1);}
            else if(['independent','reset','current-invalid','unwritten'].includes(name))owner.arrayBytes(1)[3]=77;
            else if(name==='missing-zero')owner.arrayBytes(0);
            else if(name==='missing-large')owner.arrayBytes(99);
            else if(name==='short')owner.clearArray(header.subarray(0,15));
            else {owner.clearArray(header);if(name==='twice')owner.clearArray(header);if(name==='freed-retry'){put(header,0,1);owner.clearArray(header);}if(name==='after-free')allocate(3);}
        }
    }catch{failed=true;}
    return{owner,header,storage,result:result||'-',failed,cs};
}
