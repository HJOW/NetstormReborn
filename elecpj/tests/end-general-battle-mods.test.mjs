// 실제 MOD Runtime/직렬 저장 장벽과 값형 State 계약으로 정리 전 종료 순서를 검사한다. 게임 World/Ready를 만들지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { ModRuntime } from '../../webpj/www/modding/mod-api.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModLanBattle } from '../src/network/mod-lan-battle.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { makeModLanBattleForRequest } from '../src/network/mod-lan-battle.js';
import { endGeneralBattleModsForState } from '../src/network/end-general-battle-mods.js';

// 시험이 명시적으로 실제 Worker/설정 저장 완료 시점을 열어 주는 장치다.
function gate() { let resolve; const promise = new Promise(done => { resolve = done; }); return { promise, resolve }; }

// 실제 공개 Runtime의 sessionEnd 오류와 비동기 설정 저장을 독립 두 장벽으로 묶는다.
async function scene(t) {
    const guest = gate(), disk = gate(), entered = gate(), saving = gate(), trace = [];
    const pkg = { manifest: { id: 'test.end', version: '1.0.0', apiVersion: '0.1.0' } }, frozen = freezeModLanSnapshot([{ succeeded: true, package: pkg, normalized: JSON.stringify(pkg) }], { api: 'a', math: 'm' }), battle = new ModLanBattle(frozen, 42, true, { seed: 19 });
    battle.onFaultChanged(() => trace.push('refresh'));
    const snapshot = JSON.parse(fs.readFileSync(new URL('../../shared/modding/v0/conformance/core-trace.json', import.meta.url))).cases[0].snapshot;
    const manager = new ModManager({
        host: { snapshot: () => snapshot, sessionSeed: () => 19, sessionSettings: () => ({ packages: frozen.packages, fault: (id, normalized) => battle.markFault(id, normalized) }), dispose() {} },
        source: { enter() {}, leave() {} }, store: { load: async () => {}, list: () => assert.fail('다음 설정 재조회'), setEnabled: async () => { trace.push('save'); saving.resolve(); await disk.promise; trace.push('saved'); }, dispose() {} },
        createWorker: async () => { let runtime; return { register(value, seed) { runtime = new ModRuntime({ modId: value.manifest.id, sessionSeed: seed }); return runtime.register(api => api.on('sessionEnd', () => { trace.push('end'); throw new Error('마지막 사건 오류'); })); }, async dispatch(event, value) { if (event.name === 'sessionEnd') { entered.resolve(); await guest.promise; } return runtime.dispatch(event, value); }, dispose() { runtime?.dispose(); trace.push('workerDisposed'); } }; }, report() {},
    });
    await manager.load(); manager.afterFrame(); await manager.whenIdle(); trace.length = 0;
    const state = Object.fromEntries(['old', 'phase', 'immediate', 'current', 'next'].map(name => [name, new Uint32Array(36)])); state.current[0] = 7;
    const session = { loaded: true, connectionCallbackActive: () => false }, app = { _mods: manager, _clientLocal: { state: () => state }, _campaignWorld: { session: () => session } };
    t.after(async () => { guest.resolve(); disk.resolve(); await manager.dispose(); });
    return { app, state, manager, battle, frozen, guest, disk, entered, saving, trace, session };
}

test('State7은 마지막 Runtime 오류 refresh와 설정 저장 완료 뒤에만 반납/다음 복구 사본을 진행한다', async t => {
    const s = await scene(t), pending = endGeneralBattleModsForState(s.app); let done = false;
    pending.then(() => { done = true; s.trace.push('retire'); }); await s.entered.promise;
    assert.equal(done, false); assert.deepEqual(s.battle.faulted(), []); s.guest.resolve(); await s.saving.promise;
    assert.equal(done, false); assert.deepEqual(s.trace, ['end', 'workerDisposed', 'refresh', 'save']);
    s.disk.resolve(); await pending; assert.equal(done, true); assert.ok(s.trace.indexOf('saved') < s.trace.indexOf('retire'));
    const request = { mods: s.frozen, modBattleId: 42, host: false, recovery: { seed: 19, faultedIds: [] }, recoverySource: s.battle };
    assert.deepEqual(makeModLanBattleForRequest(request).faulted(), ['test.end']);
    assert.equal(endGeneralBattleModsForState(s.app), null);
});

test('종료 대기 중 Client·World·MOD·Native 물리/명령 교체와 반납은 새 정리로 이어가지 않는다', async t => {
    for (const change of ['client', 'world', 'mods', 'blocks', 'command', 'disposed']) { // 각 독립 장면의 실제 종료 작업을 끝내고 owner 검사를 대조한다.
        await t.test(change, async child => {
            const s = await scene(child), pending = endGeneralBattleModsForState(s.app); await s.entered.promise;
            if (change === 'client') s.app._clientLocal = { state: () => s.state };
            if (change === 'world') s.app._campaignWorld = null;
            if (change === 'mods') s.app._mods = null;
            if (change === 'blocks') s.state.next = new Uint32Array(36);
            if (change === 'command') s.state.current[0] = 6;
            if (change === 'disposed') void s.manager.dispose();
            s.guest.resolve(); s.disk.resolve(); await assert.rejects(pending, /소유자 교체/);
        });
    }
});

test('수신 callback 또는 현재7 부재는 MOD End를 시작하기 전에 거부한다', async t => {
    const s = await scene(t); s.session.connectionCallbackActive = () => true;
    assert.throws(() => endGeneralBattleModsForState(s.app), /비수신/); assert.equal(s.manager.pending, false);
    s.session.connectionCallbackActive = () => false; s.state.current[0] = 6;
    assert.throws(() => endGeneralBattleModsForState(s.app), /State7/); assert.deepEqual(s.trace, []);
});
