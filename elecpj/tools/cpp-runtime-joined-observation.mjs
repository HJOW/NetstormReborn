// 같은 요청의 State·Registry와 현재 실제 Client 소유자의 관계를 비교한다.
import {dumpCppLocalState} from './cpp-local-state.mjs';
import {dumpCppConnectionRegistry} from './cpp-connection-registry.mjs';
import {compareCppJoinedLocalConnections} from './cpp-joined-local-connections.mjs';

// 실제 관측이 없으면 null이며, 토큰·버퍼·큐의 미해결은 호출자에게 보존한다.
export function compareCppRuntimeJoinedObservations(app,client,label) {
    if(label!=='begin'&&label!=='settled') throw new RangeError('State·Registry 관측 시점 오류');
    if(client.connectionRegistry==null) return null;
    const expectedState=client.localState?.[label]?.text,expectedRegistry=client.connectionRegistry[label]?.text; // 같은 MCP 요청의 두 원문이다.
    if(typeof expectedState!=='string'||typeof expectedRegistry!=='string') throw new TypeError('State·Registry 관측 원문 누락');
    if(!app?._clientLocal||!app?._clientConnectionActivity||!app?._clientRandom||!app?._clientConnections) throw new TypeError('실제 State·Registry 소유자 누락');
    const observe=()=>[dumpCppLocalState(app._clientLocal,app._clientConnectionActivity,app._clientRandom),dumpCppConnectionRegistry(app._clientConnections)]; // 실제 소유자를 조회만 한다.
    const [state,registry]=observe(),[stateAgain,registryAgain]=observe();
    if(state!==stateAgain||registry!==registryAgain) throw new Error('State·Registry 반복 관측 변경');
    return compareCppJoinedLocalConnections(expectedState,expectedRegistry,state,registry);
}
