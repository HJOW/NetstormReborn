// 제품 CS 이미지에 CPP와 같은 독립 외곽 입력만 공급한다.
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
// 비정렬 헤더의 지정 DWORD만 작성한다.
function put(bytes,at,value) { new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true); }
// 실제 배열을 입력 색으로 채우며 기대 이미지 바이트는 계산하지 않는다.
function seed(owner,size,first) { const token=owner.allocateArray(size),bytes=owner.arrayBytes(token);for(let at=0;at<size;at++)bytes[at]=(first+at)&255;return token; } // 입력만 단조 색으로 구별한다.
// 같은35입력의 현재 헤더·실제 할당 상태·진단만 반환한다.
export function clientChallengeImageCase(name) {
    let allocation=0,failAt=0,targetStorage=new Uint8Array(30).fill(0xcc),sourceStorage=new Uint8Array(30).fill(0xdd),target=targetStorage.subarray(3,27),source=sourceStorage.subarray(3,27),trace='',failed=false;
    const owner=new ClientChallengeGlobals({allocate:(size)=>++allocation===failAt?null:new Uint8Array(size).fill(0xa5)});
    for(const header of [target,source]){put(header,0,0);put(header,4,0);put(header,8,2);put(header,12,3);put(header,16,77);} // 현재 크기와 옛 shapeSize를 독립 입력한다.
    const bitmap={width:4,height:3,pixels:Uint8Array.of(0,0,0,0,0,7,7,0,0,0,0,0)}; // crop과 왼쪽/위 여백을 구별한다.
    // 원문 진단에서 외곽 원본 bitmap을 바꿔도 이미 값으로 전달한 입력은 달라지지 않아야 한다.
    let assertion=(expression,line)=>{trace+=expression+':'+line+';';if(name==='convert-assert-failure')throw new Error('선택된 진단 실패');if(name==='convert-assert-mutate'){put(target,4,0);bitmap.width=99;bitmap.pixels=Uint8Array.of(255);owner.cameraAnimatorType=9;}};
    if(name==='convert-no-assert')assertion=undefined;
    if(name.startsWith('copy-')) {
        if(name!=='copy-empty'&&name!=='copy-shape-only')put(source,0,seed(owner,name==='copy-short-bits'?5:6,10));
        if(name!=='copy-empty'&&name!=='copy-bits-only'){put(source,4,seed(owner,name==='copy-short-shape'?4:7,30));put(source,16,name==='copy-shape-zero'?0:name==='copy-shape-negative'?0xffffffff:7);}
        if(name==='copy-target-owned'){put(target,0,seed(owner,3,60));put(target,4,seed(owner,4,70));}
        if(name==='copy-source-bad-bits')put(source,0,99);
        if(name==='copy-source-bad-shape')put(source,4,99);
        if(name==='copy-zero-bits')put(source,8,0);
        if(name==='copy-wrapped-size'){put(source,8,0x80000001);put(source,12,2);}
        if(name==='copy-self')target=source;
        if(name==='copy-overlap')target=source.subarray(4,24);
        if(name==='copy-target-short')target=target.subarray(0,15);
        if(name==='copy-source-short')source=source.subarray(0,11);
        if(name==='copy-fail-bits')failAt=allocation+1;
        if(name==='copy-fail-shape')failAt=allocation+2;
    } else {
        if(['convert-owned','convert-no-assert','convert-assert-failure','convert-assert-mutate'].includes(name)){put(target,0,seed(owner,3,60));put(target,4,seed(owner,4,70));}
        if(name==='convert-empty')bitmap.pixels.fill(0);
        if(name==='convert-bad-size')bitmap.pixels=bitmap.pixels.subarray(0,11);
        if(name==='convert-zero-size'){bitmap.width=bitmap.height=0;bitmap.pixels=new Uint8Array();}
        if(name==='convert-negative')bitmap.width=-4;
        if(name==='convert-short-4')target=target.subarray(0,4);
        if(name==='convert-short-12')target=target.subarray(0,12);
        if(name==='convert-short-16')target=target.subarray(0,16);
        if(name==='convert-fail-bits')failAt=allocation+1;
        if(name==='convert-fail-shape')failAt=allocation+2;
        if(name==='convert-types'){owner.islandAnimatorType=-1;owner.cameraAnimatorType=65537;owner.prepare();owner.prepare();}
    }
    try{if(name.startsWith('copy-'))owner.copyImage(target,source,assertion);else owner.convertImage(target,bitmap,name!=='convert-uncropped',assertion);}catch{failed=true;}
    return{owner,target,source,targetStorage,sourceStorage,trace,failed,allocation};
}
