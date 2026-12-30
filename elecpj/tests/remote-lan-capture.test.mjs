// renderer 캡처/refresh의 제한 IPC를 실제 메인 거래·정적 패키지 검증으로 검사한다. guest 코드는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { LanRecoveryHostService, makeLanRecoveryHandler } from '../src/host/lan-recovery-service.js';
import { RemoteLanRecovery } from '../src/network/remote-lan-recovery.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { decodeLanRecoveryCapsule, encodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
import { observeSavedStateWrite } from '../../webpj/www/core/raw-saved-state-write.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModRuntime } from '../../webpj/www/modding/mod-api.js';
import { installGeneralBattleRecoveryContext, generalBattleRecoveryContext, freezePreparedGeneralBattleSeed } from '../src/network/general-battle-recovery-context.js';
// Node 의존성은 시험/메인에만 있으며 renderer에는 ProvidePlugin의 정적 분석기만 들어간다.
const require = createRequire(import.meta.url), { SavedStateFile } = require('../main/saved-state-file.js'), { parse } = createRequire(new URL('../../webpj/package.json', import.meta.url))('acorn');
// 정적 검증도 실제 웹 패키지 계약을 사용하고 normalized 바이트를 다시 확인한다.
const trusted = { api: 'trusted-api', math: 'trusted-math' }, validation = { trusted, validatePackage: text => { const value = readModPackage(text, { parse }); return { succeeded: true, package: value, normalized: JSON.stringify(value) }; } };

// 실제 FILE/메인/값 복사 IPC와 renderer reader 관찰을 연결한다. 시험 전용 절대 루트만 반납한다.
function scene(t, options = validation, Service = LanRecoveryHostService) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-remote-capture-')), file = new SavedStateFile(root), service = new Service(file, options), images = [];
    const handler = makeLanRecoveryHandler({ service, isTrustedSender: () => true }); let fixed = false;
    const api = { request: value => { const event = {}; handler(event, structuredClone(value)); if (!event.returnValue.ok) throw new Error(event.returnValue.error); return structuredClone(event.returnValue.value); } };
    const recovery = new RemoteLanRecovery(api, { read: () => assert.fail('캡슐을 Legacy로 읽음'), readImage: bytes => { images.push(bytes); return bytes.length; } }, { validation: options, fixedTimeEnabled: () => fixed });
    t.after(() => { recovery.dispose(); service.dispose(); file.dispose(); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, file, service, recovery, images, api, native: file.path(), fixed: value => { fixed = value; } };
}
// top-level throw도 구문만 분석하며 실행하지 않는 실제 공통 패키지를 만든다.
function frozen(options = validation) {
    const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.capture', name: 'Capture', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': 'throw new Error("guest must not run"); export default function() {}' } };
    return freezeModLanSnapshot([options.validatePackage(JSON.stringify(pkg))], options.trusted);
}
// 같은 전투가 보관하는 경로/seed·오류 사본이다. 설치 관리 목록을 읽지 않는다.
function capsule(fixed = freezeModLanSnapshot([], {}), faultedIds = []) { return { routes: new LanBattleRoutes([[7, 29007], [8, 29008]]), frozen: fixed, battleId: 42, seed: fixed.packages.length ? 19 : 0, faultedIds }; }
// 실제 Native 헤더와 고정 Player8행이다.
function image() {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer); view.setUint32(0, 0xa004e, true); view.setUint32(260, 1, true);
    for (let owner = 1; owner <= 8; owner++) view.setUint32(272 + (owner - 1) * 86, owner, true); // 원문 Player 행 순서와 같다.
    return bytes;
}
// 같은 writer를 재사용해 정상 저장/거절 뒤 재시도를 실제 관찰 부모로 실행한다.
function hooks(s, lease) { return lease.hooks({ fileNames: new RawFileName(), device: s.file, currentFort: () => Uint8Array.of(0) }).hooks; }
// lease가 만든 저장 관찰 hooks를 돌려준다.
function save(writer) {
    observeSavedStateWrite(writer, () => { writer.open(2, 1); const bytes = image(); for (let offset = 0; offset < bytes.length; offset += 256) writer.write(bytes.subarray(offset, offset + 256), -1); writer.close(); }); // 기존 FILE의 작은 순차 요청 상한을 지킨다.
}

test('빈 LAN 캡처는 실제 파일에 LanEmpty를 게시하고 현재 전투/경로만 읽는다', t => {
    const s = scene(t), cap = capsule(); let reads = 0;
    const lease = s.recovery.newSession(() => { reads++; return cap; }), writer = hooks(s, lease);
    assert.equal(lease.refresh(), false); assert.equal(reads, 0);
    save(writer); const back = readLanRecoveryCheckpoint(s.native);
    assert.equal(back.kind, 'LanEmpty'); assert.deepEqual(back.capsule, encodeLanRecoveryCapsule(cap)); assert.equal(reads, 1);
    assert.equal(s.recovery.readSaved(null, 42, cap.routes), 976); assert.equal(s.recovery.prepared.seed, 0); assert.deepEqual(s.recovery.prepared.routes.entries(), cap.routes.entries());
    assert.equal(s.recovery.readSaved(null, 43, cap.routes), 0); assert.equal(s.recovery.rejected(), true); assert.equal(s.images.length, 1);
    assert.throws(() => lease.setCapture(() => cap), /context 변경/);
    lease.retire(); assert.equal(lease.refresh(), false); save(writer); assert.equal(reads, 1); assert.deepEqual(readLanRecoveryCheckpoint(s.native).capsule, back.capsule);
});

test('MOD 캡처/오류 refresh는 원문·seed·경로를 고정하고 Native 재작성 없이 오류만 단조 추가한다', t => {
    const s = scene(t), fixed = frozen(); let faults = [];
    const cap = () => capsule(fixed, faults), lease = s.recovery.newSession(cap), writer = hooks(s, lease); save(writer);
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'LanMods');
    const native = fs.readFileSync(s.native), stamp = fs.statSync(s.native).mtimeMs, before = fs.readFileSync(s.native + '.lan');
    faults = ['test.capture']; assert.equal(lease.refresh(), true);
    assert.deepEqual(fs.readFileSync(s.native), native); assert.equal(fs.statSync(s.native).mtimeMs, stamp); assert.notDeepEqual(fs.readFileSync(s.native + '.lan'), before);
    const decoded = decodeLanRecoveryCapsule(readLanRecoveryCheckpoint(s.native).capsule, validation);
    assert.equal(decoded.seed, 19); assert.equal(decoded.battleId, 42); assert.deepEqual(decoded.faultedIds, faults); assert.equal(decoded.frozen.config.sha256, fixed.config.sha256);
    const expected = { battleId: 42, configSha256: fixed.config.sha256, seed: 19, faultedIds: [] };
    assert.equal(s.recovery.readSaved(expected, 42, decoded.routes), 976); assert.deepEqual(s.recovery.prepared.faultedIds, faults);
    const stable = fs.readFileSync(s.native + '.lan'); faults = []; assert.equal(lease.refresh(), false); assert.deepEqual(fs.readFileSync(s.native + '.lan'), stable);
    s.fixed(true); assert.equal(s.recovery.readSaved(), 0); assert.equal(s.recovery.rejected(), true); assert.equal(s.recovery.takeFailure(), 'modRecoveryForcedOff'); assert.equal(s.images.length, 1);
});

test('공급자 예외·빈 오류 메시지·신뢰 구성 충돌은 이전 캡슐로 저장하거나 파일을 만들지 않는다', t => {
    const s = scene(t); let mode = 'empty-error';
    const lease = s.recovery.newSession(() => { if (mode === 'empty-error') throw new Error(''); return capsule(freezeModLanSnapshot(frozen().packages, { api: 'other-api', math: 'other-math' })); }), writer = hooks(s, lease);
    save(writer); assert.equal(fs.existsSync(s.native), false); assert.ok(s.recovery.diagnostics().saveFailure.includes('복구 공급자 오류'));
    mode = 'wrong-trust'; save(writer); assert.equal(fs.existsSync(s.native), false); assert.equal(fs.existsSync(s.native + '.lan'), false); assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
    assert.ok(s.recovery.diagnostics().saveFailure.includes('구성 불일치'));
});

test('세대 교체·공급자 반납·캡처 재진입은 이전 공급자의 추가 실행과 파일 게시를 막는다', t => {
    const s = scene(t); let reads = 0;
    const old = s.recovery.newSession(() => { reads++; return capsule(); }), writer = hooks(s, old);
    s.recovery.newSession(); save(writer); assert.equal(reads, 0); assert.equal(fs.existsSync(s.native), false);
    let lease;
    lease = s.recovery.newSession(() => { lease.retire(); return capsule(); }); save(hooks(s, lease)); assert.equal(fs.existsSync(s.native), false);
    let reentrant;
    const active = s.recovery.newSession(() => { assert.equal(active.refresh(), false); assert.throws(() => active.setCapture(null), /캡처 중/); save(reentrant); return capsule(); });
    reentrant = hooks(s, active); save(reentrant); assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Blocked'); assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
});

test('빌드된 메인 신뢰 자료/분석기는 CPP 원문과 같고 guest를 실행하지 않은 MOD 기록을 만든다', t => {
    const built = require('../app/dist/recovery-host.cjs'), options = built.builtLanRecoveryValidation();
    assert.equal(options.trusted.api, fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js', import.meta.url), 'utf8'));
    assert.equal(options.trusted.math, fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js', import.meta.url), 'utf8'));
    const s = scene(t, options, built.LanRecoveryHostService), cap = capsule(frozen(options)), lease = s.recovery.newSession(() => cap); save(hooks(s, lease));
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'LanMods'); assert.equal(s.recovery.readSaved(), 976); assert.equal(s.recovery.prepared.frozen.config.sha256, cap.frozen.config.sha256);
});

test('실제 전투 문맥은 준비 뒤 seed와 고정 원문을 저장하고 MOD 오류를 같은 Native metadata에 반영한다', t => {
    const s = scene(t), cap = capsule(frozen()), lease = s.recovery.newSession(), world = {};
    const request = { mods: cap.frozen, routes: cap.routes, battleId: 42, host: true };
    const context = installGeneralBattleRecoveryContext(world, request, lease), writer = hooks(s, lease);
    assert.equal(generalBattleRecoveryContext(world), context); assert.equal(context.modBattle, request.modBattle);
    assert.throws(() => installGeneralBattleRecoveryContext(world, request, lease), /중복/);
    save(writer); assert.equal(fs.existsSync(s.native), false); // 준비 전 seed로 Native 성공을 만들지 않는다.
    let reads = 0; freezePreparedGeneralBattleSeed(context, true, () => { reads++; return 9876; });
    freezePreparedGeneralBattleSeed(context, true, () => assert.fail('최초 seed 재조회'));
    assert.equal(reads, 1); save(writer);
    const native = fs.readFileSync(s.native), stamp = fs.statSync(s.native).mtimeMs;
    request.mods = freezeModLanSnapshot([], {}); request.routes = null; // 다음 설정이 이전 공급자 사본을 바꾸지 않는다.
    context.modBattle.markFault('test.capture', cap.frozen.packages[0].normalized);
    const back = decodeLanRecoveryCapsule(readLanRecoveryCheckpoint(s.native).capsule, validation);
    assert.equal(back.seed, 9876); assert.equal(back.battleId, 42); assert.equal(back.frozen.config.sha256, cap.frozen.config.sha256);
    assert.deepEqual(back.routes.entries(), cap.routes.entries()); assert.deepEqual(back.faultedIds, ['test.capture']);
    assert.deepEqual(fs.readFileSync(s.native), native); assert.equal(fs.statSync(s.native).mtimeMs, stamp);
    const metadata = fs.readFileSync(s.native + '.lan'); lease.retire(); context.modBattle.markFault('unknown');
    save(writer); assert.deepEqual(fs.readFileSync(s.native + '.lan'), metadata); assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
});

test('복구 전투는 sessionEnd 오류를 합치고 합의 전 저장을 막으며 LanEmpty와 Ordinary를 구분한다', t => {
    const s = scene(t), cap = capsule(frozen()), sourceRequest = { mods: cap.frozen, battleId: 42, host: true };
    const source = installGeneralBattleRecoveryContext({}, sourceRequest, null).modBattle;
    source.markFault('test.capture', cap.frozen.packages[0].normalized);
    const request = { mods: cap.frozen, modBattleId: 42, routes: cap.routes, starting: { zonePending: 0 }, recovery: { seed: 19, faultedIds: [] }, recoverySource: source };
    const lease = s.recovery.newSession(), context = installGeneralBattleRecoveryContext({}, request, lease), writer = hooks(s, lease);
    freezePreparedGeneralBattleSeed(context, true, () => assert.fail('복구 seed 재고정'));
    assert.deepEqual(request.recovery.faultedIds, ['test.capture']); assert.equal(context.modBattle.seed(), 19);
    save(writer); assert.equal(fs.existsSync(s.native), false);
    context.modBattle.accept({ config: cap.frozen.config, battleId: 42, seed: 19 }); save(writer);
    assert.equal(s.recovery.readSaved(context.modBattle, 42, cap.routes), 976);
    assert.deepEqual(s.recovery.prepared.faultedIds, ['test.capture']);
    const empty = s.recovery.newSession(); installGeneralBattleRecoveryContext({}, { routes: cap.routes, battleId: 43 }, empty); save(hooks(s, empty));
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'LanEmpty');
    const ordinary = s.recovery.newSession(); installGeneralBattleRecoveryContext({}, {}, ordinary); save(hooks(s, ordinary));
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Ordinary');
});

test('LAN 고정 실행은 관리 적재/저장 실패와 독립이며 실제 Runtime 오류가 Native 재작성 없이 복구 기록을 갱신한다', async t => {
    const s = scene(t), cap = capsule(frozen()), lease = s.recovery.newSession();
    const context = installGeneralBattleRecoveryContext({}, { routes: cap.routes, battleId: 42, mods: cap.frozen, host: true }, lease);
    freezePreparedGeneralBattleSeed(context, true, () => 19); save(hooks(s, lease));
    const native = fs.readFileSync(s.native), stamp = fs.statSync(s.native).mtimeMs, reports = [], attempts = [];
    const snapshot = JSON.parse(fs.readFileSync(new URL('../../shared/modding/v0/conformance/core-trace.json', import.meta.url))).cases[0].snapshot;
    snapshot.state.mission = 'LAN'; let held = 0;
    const manager = new ModManager({
        host: { snapshot: () => structuredClone(snapshot), sessionSeed: () => context.modBattle.seed(), sessionSettings: () => ({ packages: context.modBattle.sessionPackages(), fault: (id, text) => context.modBattle.markFault(id, text) }), dispose() {} },
        source: { enter: () => { held++; }, leave: () => { held--; } },
        store: { load: async () => { throw new Error('다음 관리 목록 적재 거절'); }, list: () => assert.fail('현재 설치 목록 재조회'), getPackage: () => assert.fail('현재 설치 원문 재조회'), setEnabled: async () => { attempts.push(context.modBattle.faulted()); throw new Error('설정 저장 거절'); }, dispose() {} },
        createWorker: async () => {
            let runtime; // 실제 공개 Runtime의 사건 오류 처리를 사용하며 OS/guest VM은 이 집중 검사 밖이다.
            return { register(pkg, seed) { runtime = new ModRuntime({ modId: pkg.manifest.id, sessionSeed: seed }); return runtime.register(api => api.on('tick', () => { throw new Error('실제 tick 오류'); })); }, dispatch: (event, value) => runtime.dispatch(event, value), dispose: () => runtime?.dispose() };
        }, report: (kind, value) => reports.push({ kind, value }),
    });
    try {
        await manager.load(); manager.afterFrame(); await manager.whenIdle();
        assert.deepEqual(context.modBattle.faulted(), []); snapshot.state.gameSeconds += 1;
        manager.afterFrame(); await manager.whenIdle();
        assert.deepEqual(attempts, [['test.capture']]); assert.equal(held, 0); assert.equal(manager.pending, false);
        assert.ok(reports.some(value => value.kind === 'runtimeError')); assert.ok(reports.some(value => value.kind === 'storageError'));
        assert.deepEqual(fs.readFileSync(s.native), native); assert.equal(fs.statSync(s.native).mtimeMs, stamp);
        const back = decodeLanRecoveryCapsule(readLanRecoveryCheckpoint(s.native).capsule, validation);
        assert.deepEqual(back.faultedIds, ['test.capture']); assert.equal(back.seed, 19); assert.equal(back.frozen.config.sha256, cap.frozen.config.sha256);
    } finally { await manager.dispose(); }
});
