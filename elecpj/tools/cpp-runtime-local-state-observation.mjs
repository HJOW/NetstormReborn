// 같은 요청의 State 원문을 실제 JS Client 소유자와 비교한다.
import {dumpCppLocalState} from './cpp-local-state.mjs';
import {compareCppLocalState} from './cpp-local-state-compare.mjs';

// 입력 기록이 없는 이전 실행은 관측하지 않았음을 null로 반환한다.
export function compareCppRuntimeLocalStateObservations(app,client,label) {
    if(label!=='begin'&&label!=='settled'&&label!=='reconnected') throw new RangeError('State 관측 시점 오류');
    if(client.localState==null) return null;
    const expected=client.localState[label]?.text; // 같은 MCP 응답에서 보존한 원문이다.
    if(typeof expected!=='string') throw new TypeError('State 관측 원문 누락');
    if(!app?._clientLocal||!app?._clientConnectionActivity||!app?._clientRandom) throw new TypeError('실제 State 소유자 누락');
    const observe=()=>dumpCppLocalState(app._clientLocal,app._clientConnectionActivity,app._clientRandom); // 실제 객체만 두 번 읽는다.
    const actual=observe();if(observe()!==actual) throw new Error('State 반복 관측 변경');
    return compareCppLocalState(expected,actual); // 동기화 token 미관측은 그대로 미해결로 반환한다.
}
