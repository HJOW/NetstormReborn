// 같은 LAN 요청의 TYPE 표를 현재 JS 표와 비교하며 모든 차이를 보존한다.
import {dumpCppSurfaceTypes,parseCppSurfaceTypes} from './cpp-surface-types.mjs';

// begin/settled의 원문만 비교하고 관측하지 않은 이전 입력은 건너뛴다.
export function compareCppSurfaceTypeObservations(types, client, label) {
    if (label !== 'begin' && label !== 'settled' && label !== 'reconnected') throw new RangeError('TYPE 관측 시점 오류');
    if (client.surfaceTypes == null) return []; // 구 자료에 없던 현재 값을 소급하지 않는다.
    const expectedText = client.surfaceTypes[label]?.text;
    if (typeof expectedText !== 'string') throw new TypeError('TYPE 관측 원문 누락');
    const expected = parseCppSurfaceTypes(expectedText), actualText = dumpCppSurfaceTypes(types); // 실제 같은 소유자의 전체 표를 읽는다.
    if (dumpCppSurfaceTypes(types) !== actualText) throw new Error('TYPE 반복 관측 변경');
    const actual = parseCppSurfaceTypes(actualText), differences = [];
    // 테이블 길이와 각 행의 전 열을 대조해 상한이나 원문 차이를 누락하지 않는다.
    for (let row=0;row<Math.max(expected.length,actual.length);row+=1) {
        if (!expected[row] || !actual[row]) { differences.push({row,expected:expected[row]??null,actual:actual[row]??null}); continue; }
        for (let column=0;column<Math.max(expected[row].length,actual[row].length);column+=1) { // 타입 번호와 각 원시 필드까지 비교한다.
            if (expected[row][column] !== actual[row][column]) differences.push({row,column,expected:expected[row][column],actual:actual[row][column]});
        }
    }
    return differences;
}
