// 같은 요청의 표면 SID 목록·섬 원문을 현재 실제 JS 저장소와 비교한다.
import {dumpCppSurfaceLists,parseCppSurfaceLists} from './cpp-surface-lists.mjs';

// 관측하지 않은 기존 기록은 null이며 전체 원소와 섬 BYTE 차이를 세어 남긴다.
export function compareCppSurfaceListsObservations(storage,client,label) {
    if(label!=='begin'&&label!=='settled'&&label!=='reconnected') throw new RangeError('표면 목록 관측 시점 오류');
    if(client.surfaceLists==null) return null;
    const expectedText=client.surfaceLists[label]?.text; // 같은 실제 요청에서 보존한 원문이다.
    if(typeof expectedText!=='string') throw new TypeError('표면 목록 관측 원문 누락');
    if(!storage?.sidLists||!storage?.islands) throw new TypeError('실제 표면 목록 소유자 누락');
    const observe=()=>dumpCppSurfaceLists(storage.sidLists,storage.islands); // 실제 소유자만 읽는다.
    const actualText=observe();if(observe()!==actualText) throw new Error('표면 목록 반복 관측 변경');
    const expected=parseCppSurfaceLists(expectedText),actual=parseCppSurfaceLists(actualText),examples=[];let count=0;
    // 차이 총계와 최초 32개만 보존하며 나머지 원소도 모두 검사한다.
    function note(row,column,wanted,got,byte) { count+=1;if(examples.length<32) examples.push({row,column,...(byte===undefined?{}:{byte}),expected:wanted,actual:got}); }
    for(let row=0;row<expected.length;row+=1) { // 헤더와 모든 목록을 비교한다.
        for(let column=0;column<expected[row].length;column+=1) { // 섬 원문은 바이트 단위로 계산한다.
            const wanted=expected[row][column],got=actual[row][column];
            if(row===10&&column===2) {
                for(let byte=0;byte<wanted.length/2;byte+=1) { // 원래 3204BYTE와 padding 전체다.
                    const left=wanted.slice(byte*2,byte*2+2),right=got.slice(byte*2,byte*2+2);if(left!==right) note(row,column,left,right,byte);
                }
            } else if(wanted!==got) note(row,column,wanted,got);
        }
    }
    return {count,examples};
}
