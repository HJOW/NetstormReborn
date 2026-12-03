// 동기 원문 경로는 그대로 복귀하고 선택된 비동기 OS/참가자 정리만 완료를 기다린다.

// 현재 작업이 Promise이면 성공 뒤 후속 쓰기를 실행하고 실패 때 후속 효과를 생략한다.
export function continueRootOperation(value,next) { return value&&typeof value.then==='function'?Promise.resolve(value).then(next):next(value); }
// 각 callback 뒤 현재 저장소를 다시 조회하게 하며 첫 비동기 작업부터 순차 완료한다.
export function runRootSequence(first,limit,operation) {
    // 이미 실행한 접두는 다시 부르지 않고 다음 현재 슬롯부터 재개한다.
    for(let index=first;index<limit;index++){const result=operation(index);if(result&&typeof result.then==='function')return Promise.resolve(result).then(()=>runRootSequence(index+1,limit,operation));}
}
