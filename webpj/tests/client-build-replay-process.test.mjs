// 재생 프로세스의 실제 Kernel/Form 수명과 파일 판독·송신 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { SidPool } from '../www/core/sid-pool.js';
import { SquidHash } from '../www/core/squid-hash.js';
import { SquidUnpop } from '../www/core/squid-unpop.js';
import { RawSquidDestroy } from '../www/core/squid-destroy.js';
import { SquidFactory } from '../www/core/squid-factory.js';
import { typeConstructorAddress } from '../www/core/squid-constructors.js';
import { Kernel } from '../www/core/kernel.js';
import { SquidProcessHost, SquidProcessState } from '../www/core/squid-process.js';
import { ClientBuildReplayGlobals, ClientBuildReplayProcess, currentBuildReplayIsLabel } from '../www/core/client-build-replay.js';

// 실제 풀·공장·Kernel·ProcessForm 호스트를 같은 물리로 만든다.
function world() {
    const types = Array.from({ length: 188 }, (_, number) => ({ cost: 0, flags1: 0, flags2: 0, footX: 0, footY: 0, ...([1, 2, 3, 6].includes(number) ? { constructorAddress: typeConstructorAddress(number) } : {}) }));
    const pool = new SidPool(32768, { server: false }), factory = new SquidFactory(pool, types);
    const unpop = new SquidUnpop(pool, new SquidHash(), new Uint8Array(65536));
    const kernel = new Kernel(), destroy = new RawSquidDestroy(pool, unpop, types), state = new SquidProcessState();
    const host = new SquidProcessHost(pool, types, kernel, destroy, state);
    return { kernel, host, parent: factory.create(74, 2) };
}

// 한 기록을 생성·부착하고 실제 Kernel 프레임의 패킷과 자연 종료를 관찰한다.
test('건설 재생 프로세스는 실제 Kernel/Form에서 한 행을 실행하고 종료한다', () => {
    const { kernel, host, parent } = world(), globals = new ClientBuildReplayGlobals(), sent = [];
    const bytes = new TextEncoder().encode('gun (1.25, 2.5) canon=4660 rotation=3 delta=0.5\n'); let time = 10;
    const hooks = {
        now: () => { assert.equal(globals.playing, 1); assert.ok(globals.current.deref()); return time; },
        validPoint: () => true, findType: name => { assert.equal(name, 'gun'); return 44; },
        constructPacket: packet => { packet[0] = 1; packet[1] = 0x3e; packet[2] = 25; },
        send: (target, packet) => { sent.push([target, [...packet]]); },
    };
    const process = new ClientBuildReplayProcess(globals, bytes, hooks), context = globals.current.deref();
    assert.equal(context.state.count, 1); assert.equal(context.state.previousTime, 10);
    assert.equal(host.attach(process, 49, parent, 0x50), process); assert.ok(kernel.find(process));
    time = 11; kernel.runFrame(); assert.equal(sent.length, 1); assert.equal(sent[0][0], 9);
    assert.deepEqual(sent[0][1].slice(0, 5), [1, 0x3e, 25, 0, 44]);
    assert.deepEqual(sent[0][1].slice(13, 17), [0x34, 0x12, 3, 0]); assert.equal(globals.playing, 1);
    const originalKill = host.kill.bind(host); host.kill = (victim, flags) => { originalKill(victim, flags); assert.equal(currentBuildReplayIsLabel(globals), false); };
    kernel.runFrame(); assert.equal(globals.playing, 0); assert.equal(kernel.find(process), 0); assert.equal(context.disposed, true);
    assert.throws(() => currentBuildReplayIsLabel(globals), /호스트 수명 종료/);
});

// 실패는 publish와 playing 쓰기 이후이며, 생성 실패한 context는 즉시 반납한다.
test('건설 재생 프로세스 판독 실패는 playing을 남기고 현재 context를 반납한다', () => {
    const globals = new ClientBuildReplayGlobals(); const bytes = new TextEncoder().encode('abcdefghijklmnopqrst');
    assert.throws(() => new ClientBuildReplayProcess(globals, bytes, { now: () => assert.fail('판독 실패 뒤 시계') }), /20BYTE 범위 초과/);
    assert.equal(globals.playing, 1); assert.equal(globals.current.deref().disposed, true);
    assert.throws(() => currentBuildReplayIsLabel(globals), /호스트 수명 종료/);
});
