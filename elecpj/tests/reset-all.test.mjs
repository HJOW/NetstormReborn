// 확인된 native 초기화의 고정 범위·늦은 쓰기 차단·권한 경계와 종료 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { createResetExtensions, presentResetAll } from '../src/platform/reset-all.js';
import { productCreditsText } from '../../webpj/www/assets/product.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { EUROPEAN_UI } from '../../webpj/www/assets/european-ui.js';
import { createElectronPlatform } from '../src/platform/game-platform.js';

// 실제 디스크/IPC 본체를 Electron 없이 불러온다.
const require = createRequire(import.meta.url);
const { OptionsFileStore } = require('../main/options-file-store.js');
const { makeResetRequestHandler } = require('../main/reset-ipc.js');

// 고유 임시 루트만 정리한다. 재귀 삭제 직전에 절대 부모와 이름 접두를 확인한다.
function fixture(t) {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-elec-reset-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-elec-reset-')); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, saves: path.join(root, 'Saves'), store: new OptionsFileStore(root, { codec }) };
}

test('초기화는 빈 cfg를 남기고 고정 상태/모드만 지우며 늦은 저장을 차단한다', (t) => {
    const { root, saves, store } = fixture(t);
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { soundVolume: 2 } }));
    store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneResetProbe: '1' } }));
    store.setItem('netstorm.mods.v0', 'installed-mod');
    // 이전 native 상태/복구 메타데이터와 관련 없는 파일을 함께 둔다.
    for (const name of ['!state.dat', 'fullscreenStateFile.dat', '!rootservers.dat', '!state.dat.lan', '!state.dat.lan.next', '!state.dat.lan.prev', 'keep.bin']) fs.writeFileSync(path.join(saves, name), name);
    fs.mkdirSync(path.join(root, 'CustomMaps')); fs.writeFileSync(path.join(root, 'CustomMaps', 'keep.fort'), 'map');
    store.resetAll(); store.resetAll();
    assert.deepEqual(fs.readdirSync(saves).sort(), ['keep.bin', 'options.cfg']);
    assert.equal(fs.readFileSync(path.join(saves, 'options.cfg')).length, 0);
    assert.equal(fs.readFileSync(path.join(root, 'CustomMaps', 'keep.fort'), 'utf8'), 'map');
    assert.throws(() => store.setItem('netstorm.mods.v0', 'late-write'), /초기화 뒤/);
    assert.throws(() => store.removeItem('netstorm.settings'), /초기화 뒤/);
    const restarted = new OptionsFileStore(root, { codec });
    assert.deepEqual(JSON.parse(restarted.getItem('netstorm.settings')).values, {});
    assert.deepEqual(JSON.parse(restarted.getItem('netstorm.progress')).values, {});
    assert.equal(restarted.getItem('netstorm.mods.v0'), null);
});

test('경로 종류/다른 복구 잠금은 변경 전에 거부하고 쓰기 실패를 숨기지 않는다', (t) => {
    const { root, saves, store } = fixture(t);
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { soundVolume: 2 } }));
    const file = path.join(saves, 'options.cfg'), before = fs.readFileSync(file);
    fs.mkdirSync(path.join(saves, '!state.dat')); assert.throws(() => store.resetAll(), /경로 종류/); assert.deepEqual(fs.readFileSync(file), before);
    fs.rmdirSync(path.join(saves, '!state.dat')); fs.writeFileSync(path.join(saves, '!state.dat.lan.lock'), 'other');
    assert.throws(() => store.resetAll(), /다른 프로세스/); assert.deepEqual(fs.readFileSync(file), before);
    fs.unlinkSync(path.join(saves, '!state.dat.lan.lock'));
    const failed = new OptionsFileStore(root, { codec, io: { ...fs, renameSync: () => { throw new Error('replace-denied'); } } });
    assert.throws(() => failed.resetAll(), /replace-denied/); assert.deepEqual(fs.readFileSync(file), before);
});

test('초기화 IPC는 인수/다른 프레임을 거부하고 성공 뒤에만 종료한다', () => {
    const actions = [], store = { resetAll: () => actions.push('reset') }, event = {};
    const blocked = makeResetRequestHandler({ store, isTrustedSender: () => false }); blocked(event); assert.equal(event.returnValue.ok, false); assert.deepEqual(actions, []);
    const allowed = makeResetRequestHandler({ store, isTrustedSender: () => true }); allowed(event, '../bad'); assert.equal(event.returnValue.ok, false); assert.deepEqual(actions, []);
    const extensions = createResetExtensions({ resetAll: () => { allowed(event); assert.equal(event.returnValue.ok, true); }, quit: () => actions.push('quit') });
    extensions['settings.resetAll'](); assert.deepEqual(actions, ['reset', 'quit']);
    const failed = createResetExtensions({ resetAll: () => { throw new Error('reset-failed'); }, quit: () => assert.fail('종료하면 안 됨') });
    assert.throws(() => failed['settings.resetAll'](), /reset-failed/);
});

// 실제 플랫폼 합성이 같은 앱의 MOD/Session을 먼저 닫고 비동기 종료 뒤에만 파일 초기화·종료를 수행한다.
for (const replace of [false, true]) {
    test(`플랫폼 초기화는 MOD 종료를 기다리며 앱 교체=${replace}의 새 파일을 지우지 않는다`, async () => {
        const calls = []; let release;
        const pending = new Promise(resolve => { release = resolve; }), host = { display: { read: () => ({ width: 1024, height: 768 }), apply: () => {} }, storage: { getItem: () => null, setItem: () => {}, removeItem: () => {} }, resetAll: () => calls.push('reset'), quit: () => calls.push('quit') };
        const platform = createElectronPlatform(host), app = { _clientLocal: {}, _clientConnections: {}, _root: {}, _loadGeneration: 1, _mods: { end: () => { calls.push('end'); return pending; }, dispose: () => { calls.push('mods'); } }, _campaignWorld: { session: () => ({ retireRecovery: () => calls.push('retire') }) } };
        const result = platform.extensions['settings.resetAll'](app);
        assert.deepEqual(calls, ['end']);
        if (replace) app._loadGeneration++;
        release();
        if (replace) { await assert.rejects(result, /앱\/Client\/World 교체/); assert.deepEqual(calls, ['end']); }
        else { await result; assert.deepEqual(calls, ['end', 'retire', 'mods', 'reset', 'quit']); }
    });
}

test('Reset All 마지막 사건 대기 중 World 교체는 새 lease·파일·OS를 반납하지 않는다', async () => {
    let release; const ending = new Promise(resolve => { release = resolve; }), calls = [];
    const platform = createElectronPlatform({ display: { read: () => ({ width: 1024, height: 768 }), apply() {} }, storage: { getItem: () => null, setItem() {}, removeItem() {} }, resetAll: () => calls.push('reset'), quit: () => calls.push('quit') });
    const app = { _root: {}, _loadGeneration: 1, _clientLocal: {}, _clientConnections: {}, _mods: { end: () => ending, dispose: () => calls.push('dispose') }, _campaignWorld: { session: () => ({ retireRecovery: () => calls.push('oldRetire') }) } };
    const pending = platform.extensions['settings.resetAll'](app);
    app._campaignWorld = { session: () => ({ retireRecovery: () => calls.push('newRetire') }) }; release();
    await assert.rejects(pending, /World 교체/); assert.deepEqual(calls, []);
});

test('6개 언어 확인 창은 모드 삭제/단추를 보존하고 종료를 안내한다', () => {
    // 실제 공유 제품 본문을 같은 Config 섹션 파서로 찾는다.
    for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) {
        const config = new Config(new ConfigRegistry()); config.append(productCreditsText(language));
        const before = config.section('ResetAll'), after = presentResetAll(before, language);
        assert.deepEqual(after.match(/^\$Button=.*$/gmu), before.match(/^\$Button=.*$/gmu));
        assert.equal(after.split('\n').length, before.split('\n').length);
        assert.notEqual(after, before);
        if (EUROPEAN_UI[language]) {
            const native = new Config(new ConfigRegistry()); native.append(EUROPEAN_UI[language].productNative);
            const closing = native.section('ResetAll').split('\n').filter((line) => line && !line.startsWith('<') && !line.startsWith('$'))[0];
            assert.ok(after.includes(closing)); native.dispose();
        }
        if (language === 'korean') assert.ok(after.includes('초기화 후 게임을 종료합니다.'));
        config.dispose();
    }
});
