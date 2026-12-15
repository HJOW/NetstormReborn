// 현재 LocalState 관측의 논리 토큰 관계와 다른 원시 필드를 분리해 비교한다.
import {parseCppLocalState} from './cpp-local-state.mjs';

// 두 실제 원문을 비교하며 아직 연결 Registry와 판정하지 못한 token은 미해결로 남긴다.
export function compareCppLocalState(expectedText,actualText) {
    const expected=parseCppLocalState(expectedText),actual=parseCppLocalState(actualText),differences=[],tokens=[];
    const note=(field,wanted,got)=>differences.push({field,expected:wanted,actual:got}); // 원소 차이를 이름과 함께 보존한다.
    for(let row=1;row<expected.length;row+=1) { // 정확히 검증한26행의 모든 직접 값을 대조한다.
        for(let column=0;column<expected[row].length;column+=1) { // 행별 고정 폭은 strict parser가 먼저 확인했다.
            if((row>=1&&row<=5&&column===34)||(row>=6&&row<=10&&column===2)||(row===11&&column===31)) continue; // 두 토큰 종류는 아래 실제 관계로 따로 판정한다.
            if(expected[row][column]!==actual[row][column]) note(`${row}:${column}`,expected[row][column],actual[row][column]);
        }
    }
    for(let index=0;index<5;index+=1) { // Zone token 원문과 NULL 관계를 별도로 보존한다.
        const wanted=expected[6+index][2],got=actual[6+index][2];tokens.push({index,expected:wanted,actual:got});
        if((wanted==='0')!==(got==='0')) note(`zone:${index}:null`,wanted,got);
        for(let previous=0;previous<index;previous+=1) { // 서로 다른 블록 사이의 실제 동일 소유 관계를 비교한다.
            if((wanted===expected[6+previous][2])!==(got===actual[6+previous][2])) note(`zone:${previous}:${index}:same`,wanted,got);
        }
    }
    const expectedConnection=expected[11][31],actualConnection=actual[11][31]; // 연결 token은 Registry 관측과 결합해야 한다.
    if((expectedConnection==='0')!==(actualConnection==='0')) note('synchronizationConnection:null',expectedConnection,actualConnection);
    const unresolved=(expectedConnection!=='0'||actualConnection!=='0')?[{field:'synchronizationConnection',expected:expectedConnection,actual:actualConnection}]:[];
    return {differences,tokens,unresolved};
}
