// R의 일반256/대기32/Challenge51 연결 번호와 등록/종료 부모다. 근거: cpppj/src/root/ConnectionState.cpp.
import {continueRootOperation,runRootSequence} from './async-lifetime.js';

// 선택된 실제 닫기/sender/진단/종료 장치만 요구한다.
function need(device) { if (typeof device !== 'function') throw new Error('R 연결 부모의 선택된 실제 장치 미연결'); return device; }
// x86 NEG의 lowDWORD이며 원문 signed 비교와 별도로 사용한다.
function pendingIndex(id) { return (0 - (id >>> 0)) >>> 0; }
// CPP array.at의 물리 범위를 유지하고 undefined를 정상 연결0으로 바꾸지 않는다.
function at(array, index) { if (!Number.isInteger(index) || index < 0 || index >= array.length) throw new RangeError('R 연결표의 실제 물리 범위'); return array[index]; }
// 선택된 원문 고정 파일/줄 번호의 복귀형 진단이다.
function assertion(hooks, expression, line, root = false) { need(hooks.assertion)(expression, root ? 'c:\\ns\\r\\r.cpp' : 'c:\\ns\\zacket\\zacket.cpp', line); }

// 일반0칸은 검색에서 제외하고 현재1..255 첫 빈 번호만 돌려준다. 예약 쓰기는 하지 않는다.
export function findFreeRootTransceiver(state) {
    // 매 슬롯의 현재 상태를 번호 순서로 조회한다.
    for (let id = 1; id < state.transceivers.length; id++) if (!state.transceivers[id]) return id;
    return 0;
}
// 하위 대기 직접 조회는 상위 Read의 특이한 negative 관문과 합치지 않는다.
export function pendingRootTransceiver(state, id) { return at(state.pending, pendingIndex(id)); }
// 원문 NEG/CMP/JGE의 signed 관문 때문에 유효 -1..-31도 여기서는0이다.
export function readRootTransceiver(state, id, hooks = {}) {
    id |= 0;
    if (id < 0) { if ((pendingIndex(id) | 0) < 32) return 0; if (state.assertions && !(state.modeFlags & 0x13)) assertion(hooks, 'smModeFlags & (smROOT|smDIAG)', 195, true); return pendingRootTransceiver(state, id); }
    return at(state.transceivers, id >>> 0);
}
// 최초 listener만 전체 대기표를 지우고 초기화 표식을 쓴다. pendingCount의 data1을 다시 쓰지 않는다.
export function initializeRootPending(state) { if (!state.pendingInitialized) { state.pending.fill(0); state.pendingInitialized = 1; } }
// 첫 빈1..31에 token→현재 sender 음수→현재 개수 증가→상한 진단 순서다.
export function registerRootPending(state, token, hooks = {}) {
    // 가득 찬 경우 표/개수/외부 장치를 건드리지 않고 끝낸다.
    for (let index = 1; index < state.pending.length; index++) {
        if (state.pending[index]) continue;
        state.pending[index] = token; need(hooks.sender)(token, (0 - index) >>> 0); state.pendingCount = (state.pendingCount + 1) >>> 0;
        if ((state.pendingCount | 0) >= 32) assertion(hooks, 'numPending <= zaMAX_PENDING-1', 1204); return;
    }
}
// 연결 승격은 노드를 닫지 않고 진단 복귀 뒤에도 같은 칸0/개수 감소를 계속한다.
export function unregisterRootPending(state, id, hooks = {}) {
    id |= 0; if (id >= 0) assertion(hooks, 'id < 0', 1175);
    const index = pendingIndex(id); if (!at(state.pending, index)) assertion(hooks, 'pending[-id] != NULL', 1176);
    state.pending[index] = 0; state.pendingCount = (state.pendingCount - 1) >>> 0;
    if ((state.pendingCount | 0) < 1) assertion(hooks, 'numPending >= 1', 1181);
}
// 닫기 callback이 현재 칸을 바꿔도 복귀 후 같은 칸0을 쓴다. 하한 진단은 유효 id 여부와 별개다.
export function closeRootPending(state, id, hooks = {}) {
    id |= 0;
    // 하한 진단은 실제 close의 완료 뒤 현재 개수로 판정한다.
    const finish=()=>{if ((state.pendingCount | 0) < 1) assertion(hooks, 'numPending >= 1', 1191);};
    if (id < 0 && id > -32) { const index = pendingIndex(id), token = at(state.pending, index); if (token) return continueRootOperation(need(hooks.close)(token),()=>{state.pending[index] = 0; state.pendingCount = (state.pendingCount - 1) >>> 0;finish();}); }
    finish();
}
// 원문처럼0칸도 닫고 현재 개수는 별도로 수정하지 않는다.
export function closeAllRootPending(state, hooks = {}) {
    // 앞선 close callback이 바꾼 뒤 슬롯도 현재 값으로 다시 조회한다.
    return runRootSequence(0,state.pending.length,(index)=>{const token=state.pending[index];if(token)return continueRootOperation(need(hooks.close)(token),()=>{state.pending[index]=0;});});
}
// 종료 요청→대기→일반→Challenge 복합 번호를 같은 현재 표와 실제 종료 장치에 분배한다.
export function receiveRootConnectionEnded(state, id, hooks = {}) {
    id |= 0;
    if (state.exitRequested) { need(hooks.exit)(0); throw new Error('R 원문 exit 장치가 정상 복귀했습니다'); }
    if (id < 0) return closeRootPending(state, id, hooks);
    if (id < 256) { if (id > 0) { const token = at(state.transceivers, id); if (token) return continueRootOperation(need(hooks.close)(token),()=>{state.transceivers[id]=0;}); } }
    else { const challenge = id >> 8; if (challenge > 0 && challenge < state.challengeStateCount) { const token = at(state.challenges, challenge); if (token) return need(hooks.endParticipant)(token, id & 0xff); } }
}
