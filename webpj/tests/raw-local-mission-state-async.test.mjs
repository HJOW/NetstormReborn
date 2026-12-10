// 원문 공통 확정의 비동기 큰 부모·실패·재진입·수명 경계를 실제 다섯144BYTE에서 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RawLocalMissionState,LocalMissionParentResult} from '../www/core/raw-local-mission-state.js';

// 실제 대기 완료/거절 시점을 검사에서 명시적으로 선택한다.
function deferred() { let resolve,reject;const promise=new Promise((yes,no)=>{resolve=yes;reject=no;});return{promise,resolve,reject}; }
// 원문의 stale 필드와 다른 다섯 물리를 만들고 큰 부모만 외부 장치로 연결한다.
function scene(selected=34) {
    const names=['old','phase','immediate','current','next'],state=Object.fromEntries(names.map((name,block)=>[name,Uint32Array.from({length:36},(_value,index)=>block*1000+index)])),trace=[],globals={player:{},metamap:0,metaRebuild:0,metaRefresh:0}; // 독립 검사의720BYTE와 실제 전역이다.
    state.current[0]=selected;
    const hooks={logState:(value)=>trace.push(value),parentState:()=>LocalMissionParentResult.Commit,assertion:()=>trace.push('duplicate')},body=new RawLocalMissionState(state,globals,hooks); // 같은 hook 객체를 유지해 실패 뒤 재시도도 확인한다.
    return{state,trace,globals,hooks,body};
}
// 블록 전체를 복사해 현재 결과와 별개의 기대 저장소를 보관한다.
function snapshot(state) { return Object.fromEntries(Object.entries(state).map(([name,block])=>[name,block.slice()])); }
// 명령 번호만 바꾸고 나머지 원문144BYTE를 그대로 보존한 독립 기대 블록이다.
function numbered(block,value) { const result=block.slice();result[0]=value;return result; }

test('비동기 부모 완료 전에는 확정/수신을 막고 즉시35도 완료 뒤 같은720BYTE에 확정한다',async()=>{
    const s=scene(),first=deferred(),second=deferred(),before=snapshot(s.state);let entered35,received=false; // 두 실제 대기를 서로 구별한다.
    const entering35=new Promise((resolve)=>{entered35=resolve;}); // 두 번째 부모에 진입한 정확한 경계다.
    s.hooks.parentState=async(selected)=>{
        if(selected===34){assert.equal(s.state.phase[0],1000);await first.promise;s.body.request(35);s.state.immediate[5]=0xabcdef;}
        else{assert.equal(selected,35);assert.equal(s.state.phase[0],34);entered35();await second.promise;s.state.next[0]=35;}
        return LocalMissionParentResult.Commit;
    };
    s.body.enqueueReceive(()=>{assert.equal(s.state.phase[0],35);received=true;});
    const pending=s.body.runAsync(()=>{}); // 실제34의 접두까지만 동기 진행한다.
    assert.deepEqual(s.state.old,before.old);assert.deepEqual(s.state.phase,before.phase);assert.deepEqual(s.state.next,numbered(before.current,0));assert.deepEqual(s.state.immediate,numbered(before.current,0));assert.throws(()=>s.body.dispatchQueued(),/확정전/u);
    first.resolve();await entering35;assert.deepEqual(s.state.old,before.phase);assert.deepEqual(s.state.phase,before.current);assert.throws(()=>s.body.dispatchQueued(),/확정전/u);
    second.resolve();await pending;
    const expected=numbered(before.current,35);expected[5]=0xabcdef; // 원문의 즉시 전체 복사가 가져온 필드까지 비교한다.
    assert.deepEqual(s.state.old,before.current);assert.deepEqual(s.state.phase,expected);assert.deepEqual(s.state.current,numbered(expected,0));assert.deepEqual(s.state.next,expected);assert.deepEqual(s.state.immediate,numbered(expected,0));assert.deepEqual(s.trace,[34,35]);assert.equal(received,false);s.body.dispatchQueued();assert.equal(received,true);
});

test('비동기 early return은 현재 명령 변경과 다음 예약을 남기고 old/phase를 확정하지 않는다',async()=>{
    const s=scene(),before=snapshot(s.state),gate=deferred(); // 원문의 ReturnWithoutCommit은 일반 확정과 구별한다.
    s.hooks.parentState=async()=>{await gate.promise;s.state.current[0]=36;s.state.current[9]=700;s.state.next[0]=3;return LocalMissionParentResult.ReturnWithoutCommit;};
    const pending=s.body.runAsync(()=>{});gate.resolve();await pending;assert.deepEqual(s.state.old,before.old);assert.deepEqual(s.state.phase,before.phase);assert.equal(s.state.current[0],36);assert.equal(s.state.current[9],700);assert.equal(s.state.next[0],3);
});

test('비동기 Poll은 메타 효과 뒤 현재 next 전체를 선택하며 대기 중 모든 Poll/Run 재진입은 쓰기 전에 거부한다',async()=>{
    const s=scene(),gate=deferred();s.state.next[0]=0;s.globals.metamap=1;s.globals.metaRebuild=1;s.hooks.metaFirst=()=>{s.trace.push('meta');s.state.next[0]=34;};s.hooks.parentState=()=>gate.promise;
    const expected=numbered(s.state.next,34),pending=s.body.pollAsync(()=>{}); // 메타 효과가 만든 next를 같은 Poll이 선택한다.
    assert.deepEqual(s.state.current,expected);assert.equal(s.globals.metaRebuild,0);assert.deepEqual(s.trace,['meta',34]);
    s.state.next[0]=35;const before=snapshot(s.state); // 외부의 새 다음 예약도 재진입 시 덮지 않아야 한다.
    for(const invoke of [()=>s.body.run(),()=>s.body.poll(),()=>s.body.runAsync(()=>{}),()=>s.body.pollAsync(()=>{})])assert.throws(invoke,/재진입/u); // 현재 명령을 복사하거나 로그를 쓰기 전에 거부한다.
    assert.deepEqual(snapshot(s.state),before);gate.resolve(LocalMissionParentResult.Commit);await pending;assert.deepEqual(s.state.phase,expected);assert.equal(s.state.next[0],35);
});

test('Client 반납·명령 교체 뒤 늦은 완료는 공통 확정을 하지 않고 같은 실행기를 재시도할 수 있다',async()=>{
    for(const kind of ['disposed','command']){ // 실제 소유자 교체와 같은 물리의 다른 명령을 각각 확인한다.
        const s=scene(),gate=deferred(),before=snapshot(s.state);let alive=true; // 부모 자체의 OS 완료와 owner의 생존은 별개다.
        s.hooks.parentState=()=>gate.promise;
        const pending=s.body.runAsync(()=>{if(!alive)throw new Error('Client 반납');}); // 호출자가 실제 owner 수명을 검사한다.
        if(kind==='disposed')alive=false;else{s.state.current[0]=36;s.state.current[13]=991;s.state.next[0]=26;}
        gate.resolve(LocalMissionParentResult.Commit);await assert.rejects(pending,kind==='disposed'?/Client 반납/u:/현재명령교체/u);assert.deepEqual(s.state.old,before.old);assert.deepEqual(s.state.phase,before.phase);
        if(kind==='command'){assert.equal(s.state.current[0],36);assert.equal(s.state.current[13],991);assert.equal(s.state.next[0],26);}
        alive=true;s.hooks.parentState=()=>LocalMissionParentResult.Commit;const selected=s.state.current[0];await s.body.runAsync(()=>{});assert.equal(s.state.phase[0],selected);
    }
});

test('비동기 대기 중 어느 상태 블록이 교체돼도 다른 물리에 확정하지 않는다',async()=>{
    for(const name of ['old','phase','immediate','current','next']){ // 다섯 블록 각각의 정체성을 검사한다.
        const s=scene(),gate=deferred(),original=s.state[name];s.hooks.parentState=()=>gate.promise;
        const pending=s.body.runAsync(()=>{});s.state[name]=new Uint32Array(36);gate.resolve(LocalMissionParentResult.Commit);await assert.rejects(pending,/물리블록교체/u);assert.deepEqual(s.state[name],new Uint32Array(36));s.state[name]=original;s.hooks.parentState=()=>LocalMissionParentResult.Commit;await s.body.runAsync(()=>{});assert.equal(s.state.phase[0],34);
    }
});

test('큰 부모의 동기 예외·Promise 거절·Poll 메타 실패는 원래 오류와 부분 쓰기를 보존한다',async()=>{
    for(const asynchronous of [false,true]){ // 두 실패 형태에서 같은 공통 확정 억제를 확인한다.
        const s=scene(),error=new Error('실제 큰 부모 실패'),before=snapshot(s.state);s.hooks.parentState=()=>{s.state.next[8]=777;if(asynchronous)return Promise.reject(error);throw error;};
        await assert.rejects(s.body.runAsync(()=>{}),(value)=>value===error);assert.deepEqual(s.state.phase,before.phase);assert.deepEqual(s.state.old,before.old);assert.equal(s.state.current[0],34);assert.equal(s.state.next[8],777);s.state.current[0]=4;await s.body.runAsync(()=>{});assert.equal(s.state.phase[0],4);
    }
    const s=scene(),before=snapshot(s.state);s.globals.metamap=1;s.globals.metaRebuild=1;await assert.rejects(s.body.pollAsync(()=>{}),/메타맵첫효과미연결/u);assert.deepEqual(snapshot(s.state),before);assert.equal(s.globals.metaRebuild,1);s.globals.metamap=0;s.state.next[0]=4;await s.body.pollAsync(()=>{});assert.equal(s.state.phase[0],4);
});

test('미연결 owner 검사는 쓰기 전에 거부하며 동기 부모는 추가 양보 없이 기존 확정을 마친다',async()=>{
    const s=scene(3),before=snapshot(s.state);assert.throws(()=>s.body.runAsync(),/현재소유자검사미연결/u);assert.throws(()=>s.body.pollAsync(null),/현재소유자검사미연결/u);assert.deepEqual(snapshot(s.state),before);
    s.hooks.parentState=()=>{s.state.current[0]=1;return LocalMissionParentResult.Commit;};const pending=s.body.runAsync(()=>{});assert.equal(s.state.phase[0],1);assert.equal(s.state.current[0],0);await pending; // 기존 동기 continuation의 현재 명령 변경도 보존한다.
    s.state.next[0]=0;const empty=snapshot(s.state);await s.body.pollAsync(()=>{});assert.deepEqual(snapshot(s.state),empty);
});

test('진입 때 이미 반납된 owner는 상태 물리를 읽기 전에 거부하고 실패 뒤 guard도 반납한다',async()=>{
    const s=scene(),current=s.state.current,error=new Error('이미 반납한 Client'); // 실제 물리 조회보다 먼저 필요한 owner 진단이다.
    Object.defineProperty(s.state,'current',{configurable:true,get:()=>{throw new Error('반납 뒤 물리 조회');}});
    await assert.rejects(s.body.runAsync(()=>{throw error;}),(value)=>value===error);Object.defineProperty(s.state,'current',{value:current,writable:true});await s.body.runAsync(()=>{});assert.equal(s.state.phase[0],34);
});

test('owner 검사 자체의 Promise도 대기 전후 모두 명시 거부하고 확정하지 않는다',async()=>{
    for(const resumed of [false,true]){ // 최초 검사와 실제 부모 완료 뒤 검사를 구별한다.
        const s=scene(),gate=deferred(),before=snapshot(s.state);let pendingCheck=!resumed; // 해당 경계에서만 잘못된 비동기 검사를 공급한다.
        s.hooks.parentState=()=>gate.promise;
        const pending=s.body.runAsync(()=>pendingCheck?Promise.reject(new Error('잘못된 비동기 owner 검사')):undefined); // 실패를 완료로 바꾸면 안 된다.
        if(resumed){pendingCheck=true;gate.resolve(LocalMissionParentResult.Commit);}
        await assert.rejects(pending,/소유자검사는동기/u);assert.deepEqual(s.state.old,before.old);assert.deepEqual(s.state.phase,before.phase);s.hooks.parentState=()=>LocalMissionParentResult.Commit;await s.body.runAsync(()=>{});assert.equal(s.state.phase[0],34);
    }
});

test('동기 API에 잘못 연결한 Promise는 상태 확정과 미처리 거절을 만들지 않는다',async()=>{
    const s=scene(),before=snapshot(s.state);s.hooks.parentState=()=>Promise.reject(new Error('잘못 연결된 실제 거절'));assert.throws(()=>s.body.run(),/동기상태에비동기부모/u);assert.deepEqual(s.state.phase,before.phase);assert.deepEqual(s.state.old,before.old);await new Promise(setImmediate);
    s.state.current[0]=7;assert.throws(()=>s.body.runStarting(()=>Promise.resolve()),/동기상태에비동기부모/u);s.body.runStarting(()=>LocalMissionParentResult.ReturnWithoutCommit);assert.equal(s.state.phase[0],7);
});

// 외부 State7의 비동기 몸체는 기존 큰 부모와 같은 전체144BYTE 확정/즉시 상태 실행기를 사용한다.
test('State7 비동기 run/poll은 같은 현재/next만 소비하고 완료 전에 phase를 확정하지 않는다',async()=>{
    for(const polling of [false,true]){ // 현재7과 실제 next7의 진입 API를 각각 확인한다.
        const s=scene(7),gate=deferred(),before=snapshot(s.state);s.state.next[0]=7;
        const body=()=>{s.state.current[13]=991;return gate.promise;},task=polling?s.body.pollStartingAsync(body,()=>{}):s.body.runStartingAsync(body,()=>{});
        assert.deepEqual(s.state.phase,before.phase);assert.equal(s.state.current[0],7);assert.equal(s.state.current[13],991);assert.throws(()=>s.body.runStartingAsync(body,()=>{}),/재진입/u);gate.resolve();await task;assert.equal(s.state.phase[0],7);assert.equal(s.state.phase[13],991);assert.equal(s.state.current[0],0);
    }
});

test('State7 비동기 잘못된 선택/몸체는 쓰기 전에 거부하고 실패는 앞선 접두를 보존한다',async()=>{
    const invalid=scene(34),before=snapshot(invalid.state);assert.throws(()=>invalid.body.runStartingAsync(()=>{},()=>{}),/State7/u);assert.throws(()=>invalid.body.pollStartingAsync(()=>{},()=>{}),/next7/u);invalid.state.current[0]=7;assert.throws(()=>invalid.body.runStartingAsync(null,()=>{}),/몸체/u);invalid.state.current[0]=34;assert.deepEqual(snapshot(invalid.state),before);
    const s=scene(7),gate=deferred(),saved=snapshot(s.state),task=s.body.runStartingAsync(()=>{s.state.current[12]=900;return gate.promise;},()=>{});gate.reject(new Error('실제 State7 하위 실패'));await assert.rejects(task,/하위 실패/u);assert.deepEqual(s.state.old,saved.old);assert.deepEqual(s.state.phase,saved.phase);assert.equal(s.state.current[0],7);assert.equal(s.state.current[12],900);
});

// 실제 State8 하위의 Promise도 큰 부모와 같은 owner/물리 검사 뒤 공통 확정에 복귀한다.
function connectionScene(){const s=scene(8);Object.assign(s.globals,{connectEnd:0,missionPost:false,savedGame:false});s.hooks.wallSeconds=()=>45.75;s.hooks.progress=(kind,value)=>s.trace.push([kind,value]);return s;}

test('State8은 실제 접속 Promise 완료 전 next9/phase8·수신 확정을 기다리며 false 응답도 성공 비트로 바꾸지 않는다',async()=>{
    for(const answer of [undefined,false,true]){ // 접속 API의 반환값은 원문처럼 상태9의 현재 조회와 구별한다.
        const s=connectionScene(),gate=deferred(),before=snapshot(s.state);s.hooks.connectServer=(address,port)=>{assert.equal(s.state.current[0],8);assert.equal(address.buffer,s.state.current.buffer);assert.equal(address.byteOffset,s.state.current.byteOffset+0x54);assert.equal(port,before.current[31]);return gate.promise;};
        const pending=s.body.runAsync(()=>{});assert.equal(s.globals.connectEnd,75.75);assert.deepEqual(s.state.phase,before.phase);assert.deepEqual(s.state.old,before.old);assert.deepEqual(s.state.next,numbered(before.current,0));assert.throws(()=>s.body.dispatchQueued(),/확정전/u);assert.throws(()=>s.body.poll(),/비동기/u);
        gate.resolve(answer);await pending;assert.deepEqual(s.state.old,before.phase);assert.deepEqual(s.state.phase,before.current);assert.deepEqual(s.state.current,numbered(before.current,0));assert.deepEqual(s.state.immediate,numbered(before.current,0));assert.deepEqual(s.state.next,numbered(before.current,9));assert.deepEqual(s.globals.player,{});
    }
});

test('State8 접속 거절과 owner/현재 명령·다섯 물리 교체는 기한 접두만 남기며 next9를 쓰지 않는다',async()=>{
    for(const kind of ['reject','disposed','command','old','phase','immediate','current','next']){ // 실제 각 대기 경계가 다른 물리에 완료를 쓰지 않게 한다.
        const s=connectionScene(),gate=deferred(),before=snapshot(s.state);let alive=true;s.hooks.connectServer=()=>gate.promise;const pending=s.body.runAsync(()=>{if(!alive)throw new Error('실제 Client 반납');});
        if(kind==='disposed')alive=false;else if(kind==='command')s.state.current[0]=7;else if(kind!=='reject')s.state[kind]=new Uint32Array(36);
        const stopped=snapshot(s.state);if(kind==='reject')gate.reject(new Error('실제 TCP 접속 실패'));else gate.resolve();
        await assert.rejects(pending,kind==='reject'?/TCP 접속 실패/u:kind==='disposed'?/Client 반납/u:kind==='command'?/현재명령교체/u:/물리블록교체/u);assert.deepEqual(snapshot(s.state),stopped);assert.equal(s.globals.connectEnd,75.75);if(kind==='reject')assert.deepEqual(s.state.phase,before.phase);
    }
});

test('동기 State8에 Promise를 연결하면 next9/phase8을 앞당기지 않고 거절도 유실하지 않는다',async()=>{
    const s=connectionScene(),before=snapshot(s.state);s.hooks.connectServer=()=>Promise.reject(new Error('실제 비동기 접속 실패'));assert.throws(()=>s.body.run(),/동기상태에비동기부모/u);await new Promise(setImmediate);assert.deepEqual(s.state.phase,before.phase);assert.deepEqual(s.state.old,before.old);assert.deepEqual(s.state.next,numbered(before.current,0));
});

test('비동기 State7의 즉시8은 같은 준비 완료 뒤에만 접속하고 접속 완료 뒤 phase8/next9를 확정한다',async()=>{
    const s=connectionScene(),prepare=deferred(),connect=deferred();s.state.current[0]=7;s.hooks.connectServer=()=>connect.promise;const before=snapshot(s.state),task=s.body.runStartingAsync(async()=>{await prepare.promise;s.body.request(8);},()=>{});
    assert.deepEqual(s.state.phase,before.phase);prepare.resolve();await new Promise(setImmediate);assert.equal(s.state.phase[0],7);assert.equal(s.state.current[0],8);assert.equal(s.state.next[0],0);assert.equal(s.globals.connectEnd,75.75);connect.resolve();await task;assert.equal(s.state.old[0],7);assert.equal(s.state.phase[0],8);assert.equal(s.state.current[0],0);assert.equal(s.state.next[0],9);
});

// 실제 재접속 응답은 같은 전체144BYTE 확정기를 사용하며 실패한 진단을 성공으로 바꾸지 않는다.
test('재접속 결과17은 즉시14, 거절18은 출처0/다음3을 보존하고 로그 실패는 확정을 막는다', () => {
    for (const accepted of [true, false]) { // 원문의 수락/거절 번호를 각각 실제 상태 입력으로 준다.
        const selected = accepted ? 17 : 18, s = scene(selected), before = snapshot(s.state), calls = [];
        s.globals.sourceType = 99; s.hooks.reconnectResult = value => calls.push(value); s.body.run();
        assert.deepEqual(calls, [accepted]); assert.deepEqual(s.state.phase, numbered(before.current, accepted ? 14 : 18));
        assert.deepEqual(s.state.old, accepted ? before.current : before.phase); assert.equal(s.state.current[0], 0); assert.equal(s.state.next[0], accepted ? 0 : 3); assert.equal(s.globals.sourceType, accepted ? 99 : 0);
        const failed = scene(selected), old = snapshot(failed.state), error = new Error('실제 결과 로그 거부'); failed.globals.sourceType = 88; failed.hooks.reconnectResult = () => { throw error; };
        assert.throws(() => failed.body.run(), value => value === error); assert.deepEqual(failed.state.phase, old.phase); assert.equal(failed.state.current[0], selected); assert.equal(failed.globals.sourceType, 88);
    }
});
