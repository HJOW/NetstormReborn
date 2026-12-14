// CP1467과 같은 실제 세 모듈의 송신 결선만 검사하며 이동 결과나 프로토콜 성공을 주입하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { campaignOwners } from './campaign-session-support.mjs';

// 실제 설치 순서로 세 요청 장치를 만들고 외부 송신 장치만 명시 입력으로 바꾼다.
function scene(carrierRequest) {
    const o = campaignOwners({ carrierRequest, deletion: { selected: () => 0 } });
    try {
        o.connectWorldInstall({ sections: Array.from({ length: 35 }, () => new Uint8Array(0)) });
        o.connectOutcome(); o.connectAiBrains(); o.connectAiWorld(); o.connectAiProduction(); o.connectBuilding(); o.connectMotion();
        return o;
    } catch (error) { o.dispose(); throw error; }
}

// 이동·줍기·회수마다 독립 Session을 사용해 최초 미설치와 기존 송신 교체를 각각 확인한다.
for (const kind of ['move', 'pickup', 'salvage']) for (const initial of [false, true]) {
    test(`현재 운반체 송신 ${kind}: 최초${Number(initial)}·지연 설치·교체·해제·반납`, () => {
        const received = [], packet = Uint8Array.of(1, 2, 3, 4, 0xa5, 0, 0xff);
        // 임의 span의 대상·원문·참조 보존만 관측하며 실제 수신/ACK는 실행하지 않는다.
        const receiver = name => (target, bytes) => { received.push(name); assert.equal(target, 9); assert.equal(bytes, packet); assert.deepEqual([...bytes], [1, 2, 3, 4, 0xa5, 0, 0xff]); };
        const o = scene(initial ? receiver('initial') : undefined);
        const send = kind === 'move' ? o.motionRuntimeModules.moveHooks.send : kind === 'pickup' ? o.motionModules.pickupHooks.send : o.ritualModules.salvageHooks.send;
        try {
            const bytes = o.core.pool.bytes(), seed = o.random.state, sp = o.sp.get(1);
            if (initial) send(9, packet); else assert.throws(() => send(9, packet), /송신 미연결/);
            o.services.carrierRequest = receiver('late'); send(9, packet);
            o.services.carrierRequest = receiver('replacement'); send(9, packet);
            o.services.carrierRequest = undefined; assert.throws(() => send(9, packet), /송신 미연결/);
            assert.deepEqual(received, initial ? ['initial', 'late', 'replacement'] : ['late', 'replacement']);
            assert.deepEqual(o.core.pool.bytes(), bytes); assert.equal(o.random.state, seed); assert.equal(o.sp.get(1), sp);
        } finally { o.dispose(); }
        assert.throws(() => send(9, packet), /반납/);
    });
}
