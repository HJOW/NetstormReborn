// CPP MetaConnectionRuntime::Run의36/38을 같은144BYTE와 실제 주소/접속 장치에 실행한다.
import {LocalMissionParentResult} from '../../../webpj/www/core/raw-local-mission-state.js';
// 자기 서버(State38) 접속 주소다. cpppj CP1547 `MetaConnectionRuntime.cpp` 38분기와 같은 루프백이다. (2026-12-23 E2986, EL-CP1547-1)
export const SELF_SERVER_ADDRESS='127.0.0.1';
// 선택한 시점의 현재 물리만 요구한다. 다른 State의 부가 인자는 읽지 않는다.
function current(state) { if(!(state?.current instanceof Uint32Array)||state.current.length!==36)throw new RangeError('로컬 접속의 실제 현재144BYTE 부족');return state.current; }
// 선택된 장치만 요구해 앞선 안내/닫힘 효과를 보존한다.
// direct는 선택 장치다. 없으면 원문 경로(직접 접속 아님)로 본다(2026-12-24 EL-MPIP-1).
function invoke(hooks,step) { if(step.name==='direct'&&typeof hooks?.direct!=='function')return false;if(typeof hooks?.[step.name]!=='function')throw new Error('로컬 접속의 실제 장치 미연결:'+step.name);return hooks[step.name](...step.args); }
// 실제 장치의 반환 위치에서만 재개하는 원문 한 몸체다. 공통 phase 확정은 바깥 Run에 남긴다.
function* steps(state,selected) {
    if(current(state)[0]!==selected)throw new Error('로컬 접속의 실제 current 계약');
    if(selected===36){
        // 직접 서버 접속은 검색 결과가 아니라 입력 주소라 문구를 바꾼다(direct 장치가 참일 때, 2026-12-24 EL-MPIP-1).
        const direct=yield{name:'direct',args:[]};
        yield direct?{name:'progress',args:['Contacting multiplayer server.',false]}:{name:'progress',args:['Local %s server found.',true]};yield{name:'closeDiscovery',args:[]};
        const block=current(state),bytes=new Uint8Array(block.buffer,block.byteOffset,block.byteLength),end=bytes.indexOf(0,8); // 닫기 뒤 실제 현재 주소와 포트를 다시 읽는다.
        if(end<0)throw new RangeError('메타36 현재 주소 NUL 물리 없음');const endpoint=Array.from(bytes.subarray(8,end),(byte)=>String.fromCharCode(byte)).join('');yield{name:'connect',args:[endpoint,block[0x30/4],1]};state.next[0]=26;state.next[0x34/4]=1;
    }else if(selected===38){
        const address=yield{name:'localAddress',args:[]};if(!(address instanceof Uint8Array)||address.length!==20)throw new RangeError('메타38 실제 로컬 주소20BYTE 부족');
        if(!address[0]&&!address[1]){yield{name:'progress',args:['Root Server login failure.',false]};yield{name:'request',args:[20]};}
        // 자기 서버는 루프백으로 접속한다. 다중 어댑터에서 hostname 첫 주소와 R의 LAN 주소가 달라 로그인 요청이 무응답이 되던 것을 cpppj CP1547과 같게 막는다.
        // 로컬 주소 조회와 family0 실패 분기는 원문 순서대로 유지한다. (2026-12-23 E2986, EL-CP1547-1)
        else{yield{name:'connect',args:[SELF_SERVER_ADDRESS,0,1]};state.immediate[0]=26;state.immediate[0x34/4]=1;}
    }else throw new Error('로컬 접속36/38 밖의 상태 미연결');
    return LocalMissionParentResult.Commit;
}
// 동기 원문 대조용이다. 실제 Promise 장치는 비동기 실행기를 사용해야 한다.
export function runLocalServerConnectionState(state,selected,hooks) { const body=steps(state,selected);let item=body.next();while(!item.done){const result=invoke(hooks,item.value);if(result&&typeof result.then==='function')throw new TypeError('동기 로컬 접속에 비동기 장치');item=body.next(result);}return item.value; } // 선택한 장치에서만 순차 재개한다.
// Promise 경계만 기다리고 동기 장치는 같은 호출에서 이어간다. 늦은 State 쓰기는 실제 owner 검사가 먼저 거부한다.
export async function runLocalServerConnectionStateAsync(state,selected,hooks,assertCurrent) { const body=steps(state,selected);let item=body.next();while(!item.done){let result=invoke(hooks,item.value);if(result&&typeof result.then==='function'){result=await result;if(typeof assertCurrent!=='function')throw new Error('비동기 로컬 접속의 현재 수명 검사 미연결');assertCurrent();}item=body.next(result);}return item.value; } // 각 실제 대기 뒤에만 수명/현재 계약을 재확인한다.
