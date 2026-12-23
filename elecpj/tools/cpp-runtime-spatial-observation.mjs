// 같은 LAN 요청의 공간 전체를 현재 JS 표면과 비교하고 차이 수·위치를 기록한다.
import {dumpCppSurfaceSpatial,parseCppSurfaceSpatial} from './cpp-surface-spatial.mjs';

// begin/settled의 원문만 대조하며 실제 관측이 없는 이전 기록은 건너뛴다.
export function compareCppSurfaceSpatialObservations(storage,client,label) {
    if (label !== 'begin' && label !== 'settled' && label !== 'reconnected') throw new RangeError('공간 관측 시점 오류');
    if (client.surfaceSpatial == null) return {count:0,examples:[]};
    const expectedText=client.surfaceSpatial[label]?.text; // 원래 같은 요청의 응답에서 분리한 바이트다.
    if (typeof expectedText !== 'string') throw new TypeError('공간 관측 원문 누락');
    if (!storage) throw new TypeError('공간 실제 저장소 누락');
    const actualText=dumpCppSurfaceSpatial(storage.pool,storage.hash,storage.spots);
    if (dumpCppSurfaceSpatial(storage.pool,storage.hash,storage.spots)!==actualText) throw new Error('공간 반복 관측 변경');
    const expected=parseCppSurfaceSpatial(expectedText),actual=parseCppSurfaceSpatial(actualText),examples=[];
    let count=0; // 차이 전체 개수는 제한 없이 세고 상세 출력만 앞32개로 제한한다.
    // 검출한 차이를 모두 집계하고 처음 32개 위치와 값만 예시로 보존한다.
    const record=value=>{count+=1;if(examples.length<32)examples.push(value);};
    for(let row=0;row<Math.max(expected.length,actual.length);row+=1) { // 11개 행의 모든 물리를 검사한다.
        if(!expected[row]||!actual[row]) {record({row,reason:'행 누락'});continue;}
        for(let column=0;column<Math.max(expected[row].length,actual[row].length);column+=1) { // 해시 WORD 전부와 원문 hex를 검사한다.
            const wanted=expected[row][column],got=actual[row][column];
            if(wanted===got)continue;
            if((row===2||row===10)&&column===2&&typeof wanted==='string'&&typeof got==='string') { // 긴 바이트 행은 각 바이트 차이를 세고 인덱스와 실제 값을 기록한다.
                for(let offset=0;offset<Math.max(wanted.length,got.length);offset+=2) { // 두 hex 문자씩 원래 BYTE 위치를 추적한다.
                    const before=wanted.slice(offset,offset+2),after=got.slice(offset,offset+2);
                    if(before!==after)record({row,column,byte:offset/2,expected:before,actual:after});
                }
            } else record({row,column,expected:wanted??null,actual:got??null});
        }
    }
    return {count,examples};
}
