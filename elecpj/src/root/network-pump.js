// R의256/32/51x40 통신 순회와64칸 집합을 같은 현재 전역/명시 실제 장치에 연결한다. 근거: cpppj/src/root/NetworkPump.cpp/.h.

// 선택된 callback만 원문 위치에서 요구하며 미연결을 정상 통신으로 만들지 않는다.
function need(device) { if (typeof device !== 'function') throw new Error('R Network 실제 장치 미연결'); return device; }
// DWORD SUB 감김 뒤 signed 시간 차이를 현재 signed 옵션과 비교한다.
function expired(timeout, now, received) { return timeout < ((now - received) | 0); }
// 현재 물리 count64 이상이면 원문 분기별 줄에서 복귀형 진단을 실행한다.
function checkCount(count, line, hooks) { if (count >= 64) need(hooks.assertion)('count < FD_SETSIZE','c:\\ns\\r\\r.cpp',line); }
// 실제 주소 설명을 만든 뒤 원문 level9 로그를 실행한다. 종료 caller는 그 뒤 현재 슬롯을 다시 읽는다.
function timeout(token, prefix, hooks) { const text=need(hooks.describe)(token); need(hooks.log)(9,prefix+text+'\n'); }
// 64비트 포인터/논리 핸들을 DWORD로 절삭하지 않고 원문의 signed 비교만 수행한다.
function signedHandle(value) { if ((typeof value!=='bigint'&&!Number.isSafeInteger(value))||value<0||BigInt(value)>0xffffffffffffffffn) throw new RangeError('R Network 핸들의 실제 unsigned64 범위'); return BigInt.asIntN(64,BigInt(value)); }
// 원문 uintptr+1은64비트로 감기며 Number의 정밀도 범위를 넘으면 BigInt로 유지한다.
function nextHandle(value) { return typeof value==='bigint'||value>=Number.MAX_SAFE_INTEGER?BigInt.asUintN(64,BigInt(value)+1n):value+1; }

// 원문 FD_SET의 중복 제거를 적용하지 않는64칸 현재 집합이다. 가득 찬 경우 추가만 생략한다.
export class RootNetworkSocketSet {
    // 같은 실제64칸과 현재 count이며 사용하지 않는 tail도 보존한다.
    sockets=Array(64).fill(0); count=0;
    // 중복 핸들도 원문 순서대로 넣으며 전체를 Set으로 재작성하지 않는다.
    add(socket) { if(this.count<this.sockets.length)this.sockets[this.count++]=socket; }
}

// 쓰기 준비가 안 된 수신 연결 진단은 Node 비동기 펌프가 원문보다 훨씬 자주 돌아 로그가 분당 100MB로 불어나므로 같은 슬롯은 10초에 한 번만 남긴다. 판정과 대기 집합 추가는 그대로다(2026-12-18 E2782).
const UNCONNECTED_LOG_MS=10000,unconnectedLogged=new WeakMap();
// 슬롯별 마지막 진단 시각을 (매 순회 새로 만드는 hooks 대신) 같은 소유자의 log 함수마다 보관해 같은 슬롯의 반복 진단만 건너뛴다.
function logUnconnected(hooks,index){const key=hooks.log,now=Date.now(),last=unconnectedLogged.get(key)??new Map();unconnectedLogged.set(key,last);if(now-(last.get(index)??-Infinity)<UNCONNECTED_LOG_MS)return;last.set(index,now);need(hooks.log)(0x27,'Root: unconnected incoming transceiver on '+index+'\n');}
// 한 번 캡처한 now를 select/수신이 오래 걸려도 유지한다. Node 비동기 Select 뒤 나머지 원문 순회를 계속한다.
export async function pumpRootNetwork(connections, state, waitSeconds, hooks) {
    const now=need(hooks.clock)()>>>0,sets={read:new RootNetworkSocketSet(),write:new RootNetworkSocketSet(),error:new RootNetworkSocketSet()},result={selected:0,sockets:0,challengeParticipants:0}; let maximum=0;
    // 일반0..255의 슬롯 참조는 각 callback 뒤 현재 값으로 다시 조회한다.
    for(let index=0;index<connections.transceivers.length;index++){
        const current=()=>connections.transceivers[index];if(!current())continue;
        if(state.mainTimeout){const received=need(hooks.lastReceived)(current());if(expired(state.mainTimeout,now,received)&&!need(hooks.noMainTimeout)(current())&&!(need(hooks.socketFlags)(current())&0x80)){timeout(current(),'Main transceiver timeout ',hooks);await need(hooks.terminate)(current());continue;}}
        if(sets.read.count<64)sets.read.add(need(hooks.socket)(current()));if(sets.error.count<64)sets.error.add(need(hooks.socket)(current()));
        const compared=need(hooks.socket)(current());if(signedHandle(compared)>=signedHandle(maximum))maximum=need(hooks.socket)(current());result.sockets++;
        if(!(need(hooks.socketFlags)(current())&0x80)&&!need(hooks.socketStatus)(current())){logUnconnected(hooks,index);if(sets.write.count<64)sets.write.add(need(hooks.socket)(current()));}
        checkCount(result.sockets,1499+0x2e,hooks);
    }
    // 대기 집합 작성은0칸도 포함하지만 이후 수신 순회는1부터다.
    for(let index=0;index<connections.pending.length;index++){
        const current=()=>connections.pending[index];if(!current())continue;
        if(state.pendingTimeout){const received=need(hooks.lastReceived)(current());if(expired(state.pendingTimeout,now,received)){timeout(current(),'Pending transceiver timeout ',hooks);await need(hooks.closePending)((-index)|0);continue;}} // 원문 signed int의0을 JS의-0으로 바꾸지 않는다.
        if(sets.read.count<64)sets.read.add(need(hooks.socket)(current()));if(sets.error.count<64)sets.error.add(need(hooks.socket)(current()));
        const compared=need(hooks.socket)(current());if(signedHandle(compared)>=signedHandle(maximum))maximum=need(hooks.socket)(current());result.sockets++;checkCount(result.sockets,1499+0x40,hooks);
    }
    // Challenge는 각 슬롯의 현재 token으로40칸을 조회하며 참가자 수는 타임아웃 전에 센다.
    for(let index=0;index<connections.challenges.length;index++){
        if(!connections.challenges[index])continue;
        // 한 참가자의 transceiver는 snapshot이지만 다음 참가자는 현재 Challenge를 다시 읽는다.
        for(let participant=0;participant<40;participant++){
            const current=need(hooks.challengeConnection)(connections.challenges[index],participant);if(!current)continue;result.challengeParticipants++;
            if(state.challengeTimeout){const received=need(hooks.lastReceived)(current);if(expired(state.challengeTimeout,now,received)){timeout(current,'Chal transciever timeout ',hooks);await need(hooks.terminate)(current);continue;}}
            const socket=need(hooks.socket)(current);sets.read.add(socket);if(signedHandle(socket)>=signedHandle(maximum))maximum=socket;result.sockets++;checkCount(result.sockets,1499+0x65,hooks);
        }
    }
    if(need(hooks.auxiliaryActive)()){const compared=need(hooks.auxiliarySets)(sets);if(signedHandle(compared)>=signedHandle(maximum))maximum=need(hooks.auxiliarySets)(sets);}
    result.selected=await need(hooks.select)(nextHandle(maximum),sets,waitSeconds); // select 오류도 원문 수신/flush를 생략하지 않는다.
    // 현재 대기1..31만 실제 가상 수신에 보낸다.
    for(let index=1;index<connections.pending.length;index++)if(connections.pending[index])await need(hooks.receive)(connections.pending[index],1);
    // 수신 callback 뒤 같은 현재 Challenge를 다시 읽어 송신한다.
    for(let index=0;index<connections.challenges.length;index++)if(connections.challenges[index]){await need(hooks.receiveChallenge)(connections.challenges[index]);await need(hooks.sendChallenge)(connections.challenges[index]);}
    // 수신이 현재 일반 슬롯을 지우면 flush를 생략하고 새 token이면 그 현재 값에 flush한다.
    for(let index=0;index<connections.transceivers.length;index++)if(connections.transceivers[index]){await need(hooks.receive)(connections.transceivers[index],1);if(connections.transceivers[index])await need(hooks.flush)(connections.transceivers[index]);}
    if(need(hooks.auxiliaryActive)())await need(hooks.auxiliaryPoll)();
    if(connections.localLaunch&&!result.challengeParticipants){if(state.previousChallengeParticipants)state.emptySince=now;if(state.emptyExitTimeout&&expired(state.emptyExitTimeout,now,state.emptySince)){need(hooks.exit)(1);throw new Error('R LAN 유휴 exit가 복귀함');}}
    state.previousChallengeParticipants=result.challengeParticipants;return result;
}
