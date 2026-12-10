// 실제 SID 풀과 CPP 정리 계약의 선택/효과 순서·현재 필드 재조회·부분 실패를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { cleanupGeneralBattleReconnectClients } from '../src/network/general-battle-reconnect-cleanup.js';

// 같은50BYTE 풀에 독립 입력을 놓고 HP/가상 삭제의 외부 효과만 기록한다.
function scene() {
    const pool = new SidPool(), calls = [], counts = new Map(), types = Array.from({ length: 128 }, () => ({ flags2: 0 }));
    types[71].flags2 = 0x4000;
    const owner = { core: { pool, types }, playerState: { battleOwner: 2 }, hp: { typeCostUnits: type => { calls.push(['cost', type]); return type + 0.5; }, addSp: (player, value) => calls.push(['refund', player, value]) }, rewardCount: sid => { calls.push(['count', sid]); return counts.get(sid) ?? 0; }, world: { destroy: (sid, flags) => { calls.push(['destroy', sid, flags]); pool.physical(sid)[11] = 1; } } };
    // 입력 객체 표식만 설정하며 정상화/정리 결과는 실행 함수에 맡긴다.
    const put = (sid, type = 70, flags = 1, state = 0) => { const raw = pool.physical(sid); raw[10] = type; raw[40] = flags; raw[11] = state; return raw; };
    return { owner, pool, calls, counts, put };
}

test('재접속 정리는 client5..14999의 유료 살아 있는 객체만 환불하고 현재 가상 count 뒤 삭제한다', () => {
    const s = scene(); s.put(5); s.put(6, 71, 9); s.counts.set(6, 1); s.put(7, 71, 9); s.put(8, 71); s.put(9, 70, 1, 2); s.put(10, 69); s.put(11, 70, 0); s.put(14999); s.put(15000);
    cleanupGeneralBattleReconnectClients(s.owner);
    assert.deepEqual(s.calls, [['cost',70],['refund',2,70.5],['destroy',5,0],['cost',71],['refund',2,71.5],['count',6],['cost',71],['refund',2,71.5],['count',7],['destroy',7,0],['cost',71],['refund',2,71.5],['destroy',8,0],['cost',70],['refund',2,70.5],['destroy',14999,0]]);
    assert.equal(s.pool.physical(6)[11], 0); assert.equal(s.pool.physical(15000)[11], 0);
});

test('환불 효과 뒤 TYPE/표식을 다시 읽고 다음 객체에서는 현재 로컬 owner를 조회한다', () => {
    const s = scene(), first = s.put(5, 71, 9); s.put(6); s.counts.set(5, 7);
    s.owner.hp.addSp = (player, value) => { s.calls.push(['refund', player, value]); first[10] = 70; first[40] = 1; s.owner.playerState.battleOwner = 4; };
    cleanupGeneralBattleReconnectClients(s.owner);
    assert.deepEqual(s.calls, [['cost',71],['refund',2,71.5],['destroy',5,0],['cost',70],['refund',4,70.5],['destroy',6,0]]);
});

test('실제 삭제 실패와 환불 뒤 TYPE 범위 실패는 앞선 환불/삭제를 복구하지 않는다', () => {
    for (const mode of ['destroy', 'type']) { // 서로 다른 후반 실패에서 앞서 완료한 원문 효과를 비교한다.
        const s = scene(), failure = new Error('실제 삭제 실패'); s.put(5); const second = s.put(6);
        if (mode === 'type') s.owner.hp.addSp = (player, value) => { s.calls.push(['refund', player, value]); if (s.calls.filter(row => row[0] === 'refund').length === 2) second[10] = 255; };
        else s.owner.world.destroy = (sid, flags) => { s.calls.push(['destroy', sid, flags]); if (sid === 6) throw failure; s.pool.physical(sid)[11] = 1; };
        assert.throws(() => cleanupGeneralBattleReconnectClients(s.owner), mode === 'type' ? /TYPE 물리 범위/ : value => value === failure);
        assert.equal(s.pool.physical(5)[11], 1); assert.equal(s.calls.filter(row => row[0] === 'refund').length, 2); assert.equal(second[11], 0);
    }
});

test('짧은 풀은 원문 client 영역을 조회하거나 환불하기 전에 거부한다', () => {
    assert.throws(() => cleanupGeneralBattleReconnectClients({ core: { pool: { capacity: 14999, physical: () => assert.fail('범위 전 조회') } } }), /SID 물리 누락/);
});
