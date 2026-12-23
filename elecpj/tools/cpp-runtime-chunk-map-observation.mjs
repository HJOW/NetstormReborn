// 같은 요청의 청크 지도 원문을 현재 실제 JS 저장소와 비교한다.
import {dumpCppChunkMap,parseCppChunkMap} from './cpp-chunk-map.mjs';

// 관측하지 않은 이전 기록은 null이며 모든 칸의 차이와 앞 32개 위치를 남긴다.
export function compareCppChunkMapObservations(storage,client,label) {
    if(label!=='begin'&&label!=='settled'&&label!=='reconnected') throw new RangeError('청크 관측 시점 오류');
    if(client.chunkMap==null) return null;
    const expectedText=client.chunkMap[label]?.text; // 같은 실제 요청에서 보존한 원문이다.
    if(typeof expectedText!=='string') throw new TypeError('청크 관측 원문 누락');
    if(!storage?.chunks) throw new TypeError('실제 청크 소유자 누락');
    const observe=()=>dumpCppChunkMap(storage.chunks); // 현재 같은 실제 소유자를 읽기만 한다.
    const actualText=observe();if(observe()!==actualText) throw new Error('청크 반복 관측 변경');
    const expected=parseCppChunkMap(expectedText),actual=parseCppChunkMap(actualText),examples=[];let count=0;
    for(let row=0;row<expected.length;row+=1) { // 현재 크기 밖의 칸도 모두 검사한다.
        for(let column=0;column<expected[row].length;column+=1) { // BYTE와 signed 순번을 텍스트 그대로 비교한다.
            const wanted=expected[row][column],got=actual[row][column];
            if(wanted!==got) { count+=1;if(examples.length<32) examples.push({row,column,expected:wanted,actual:got}); }
        }
    }
    return {count,examples};
}
