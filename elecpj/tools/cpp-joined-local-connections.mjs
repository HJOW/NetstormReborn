// 같은 요청에서 LocalState와 연결 Registry의 실제 동기화 관계를 묶어 비교한다.
import {parseCppLocalState} from './cpp-local-state.mjs';
import {parseCppConnectionRegistry} from './cpp-connection-registry.mjs';
import {compareCppLocalState} from './cpp-local-state-compare.mjs';
import {compareCppConnectionRegistry} from './cpp-connection-registry-compare.mjs';

// 같은 Client의 두 원문에서 연결표가 실제로 같은 동기화 칸을 읽었는지 확인한다.
function synchronizationRelation(stateText,registryText) {
    const state=parseCppLocalState(stateText),registry=parseCppConnectionRegistry(registryText),stateToken=state[11][31],registryToken=registry[4][2],node=registry[59];
    if(stateToken!==registryToken) throw new Error('같은 요청의 State/Registry 동기화 토큰 불일치');
    return {token:stateToken,status:node[4]}; // 생존 여부와 원래 token을 같이 남긴다.
}

// 프로세스별 번호를 보존하고 관측되지 않은 큐·버퍼·해제 노드는 미해결로 남긴다.
export function compareCppJoinedLocalConnections(expectedState,expectedRegistry,actualState,actualRegistry) {
    const expected=synchronizationRelation(expectedState,expectedRegistry),actual=synchronizationRelation(actualState,actualRegistry);
    const state=compareCppLocalState(expectedState,actualState),registry=compareCppConnectionRegistry(expectedRegistry,actualRegistry);
    const unresolved=[...registry.unresolved]; // Registry가 관측하지 않은 모든 실제 물리다.
    return {stateDifferences:state.differences,registryDifferences:registry.differences,registryExamples:registry.examples,unresolved,synchronization:{expected,actual},zoneTokens:state.tokens};
}
