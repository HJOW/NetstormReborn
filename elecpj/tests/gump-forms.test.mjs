// 실제 CPP 장기 GumpForms(UI Form 생성·소유 ID·부모 삭제 통지)와 World/UI 등록표 알림 선택·pin 수명을 같은 공개 Storage API로 대조한다. (2026-12-07 WB04-E1822)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { FortSerializationGlobals } from '../../webpj/www/core/fort-serialization-globals.js';
import { ContainedFinderState } from '../../webpj/www/core/raw-contained-finder.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { ScrambledSpStore } from '../../webpj/www/core/sp-store.js';
import { SQUID_FORM_VTABLES } from '../../webpj/www/core/squid-vtables.js';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';

// 새 CPP 관측 파일만 읽고 기존 fixture는 덮어쓰지 않는다. 장면 구성은 asset-deletion.test.mjs와 같은 규약이며 E1820에서 복제했다.
const file = new URL('./fixtures/gump-forms-cpp-20261207.tsv', import.meta.url);
const bytes = fs.readFileSync(file);
const metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json'), 'utf8'));
const rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
const decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
const real = realCaptureAssets();
const assets = new GameAssets(real.table, real.database);

// 비정렬 WORD/DWORD와 float 비트를 원문 폭으로 읽고 쓴다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
const read = (raw, at) => new DataView(raw.buffer, raw.byteOffset + at, 4).getUint32(0, true);
const bits = value => {
    const view = new DataView(new ArrayBuffer(4));
    view.setFloat32(0, value, true);
    return view.getUint32(0, true);
};
// 선택된 첫 예외와 그 앞의 효과만 관찰한다.
const capture = work => { try { work(); return ''; } catch (error) { return error.message; } };

// CPP probe와 같은 최초 자산·현재 전역·장치·독립 Player 기록을 구성한다.
function scene(setup = 'full') {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 자산의 원래 TYPE 번호와 프레임 순서를 유지한다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, real.shapes, { source: assets });
    const s = { storage, trace: '', selected: 0, editor: { value: 0 }, saved: { value: false },
        records: new Uint8Array(9 * 0xb4), alliances: new Uint32Array(81), random: new GameRandom(55), allowed: { value: 0 } };
    const finder = new ContainedFinderState();
    finder.bindBoss({ get value() { return storage.authority.boss; } });
    storage.bindChecking(() => 0);
    storage.bindSerializationGlobals(new FortSerializationGlobals());
    storage.bindDisplayDiagnostics({ value: null }, (expr, name, line) => { s.trace += `assert:${expr}:${name}:${line};`; });
    storage.bindGraphTrace((level, text) => { s.trace += `log:${level}:${text};`; });
    storage.enablePatchDestroyDiagnostics();
    storage.bindTransmissionDevices({
        broadcast: bytes => { s.trace += `tx:${bytes.length},${bytes[0]};`; },
        connected: target => target === 1,
        send: (target, bytes) => { s.trace += `send:${target}:${bytes.length};`; },
    });
    storage.bindDisplayDevices({
        view: () => ({ cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }),
        suppressed: () => true,
        invalidate: () => {},
        metaRefresh: raw => { s.trace += `meta:${raw[10]};`; },
    });
    storage.bindRewardDevices({
        sp: new ScrambledSpStore(s.random, () => 321), editor: s.editor,
        refreshSp: () => { s.trace += 'spRef;'; },
        creditWallet: (owner, amount) => { s.trace += `wallet:${owner}:${amount};`; },
    });
    storage.bindPostPopDevices({
        aiNotice: (owner, sid, added) => { s.trace += `ai:${owner}:${sid}:${Number(added)};`; },
        localOwner: () => 1, recheckSelection: () => {},
    });
    storage.bindDeletionDevices({
        rememberPlacement: (x, y, type) => { s.trace += `remember:${Math.trunc(x)},${Math.trunc(y)},${type};`; },
        unitLost: sid => { s.trace += `unitLost:${sid};`; },
    });
    storage.bindProcessDevices({ selected: () => s.selected, clearSelection: () => { s.trace += 'clearSel;'; if (s.failClear) throw new Error('clear boom'); s.selected = 0; } });
    storage.bindSavedGame(s.saved);
    storage.bindResourceDevices({
        random: () => { s.trace += 'rng;'; return s.random; },
        carrierCheck: sid => { s.trace += `cc:${sid};`; },
        geyserRegistration: (sid, op) => { s.trace += `gr:${sid}:${op};`; },
        damageableRegular: (sid, event, count, payload) => { s.trace += `dr:${sid}:${event}:${count};`; return payload; },
        startConstruction: sid => { s.trace += `sc:${sid};`; },
        destroy: (sid, flags) => { s.trace += `legacyDestroy:${sid}:${flags};`; return false; },
    });
    // E1819는 자산만 검증하므로 공개 장기 Host에 기존 실제 파생 writer를 명시 결합한다. 제품 최초 설치는 후속 단위다.
    storage.processes.bindFormTransmissionDefaults({
        writeData: (process, changed) => storage.serializeProcessForm(process, storage.gameAux.squidTransmission.buffer, changed, 0),
        writeFullData: (process, force) => storage.serializeProcessForm(process, storage.gameAux.squidTransmission.buffer, false, force),
        packet: () => storage.gameAux.squidTransmission.buffer,
        transmit: length => storage.broadcastProcessForm(length),
    }, (expr, name, line) => { s.trace += `assert:${expr}:${name}:${line};`; });
    Object.assign(storage.links, { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    s.damage = {
        finder, allowedGenus: s.allowed,
        collapse: sid => { s.trace += `collapse:${sid};`; },
        explosion: sid => { s.trace += `explosion:${sid};`; },
        sound: event => { s.trace += `dmgSound:${event.sound === 'collapse' ? 0 : 1}:${Math.trunc(event.x)},${Math.trunc(event.y)};`; },
        spawnPriest: (x, y, type, flag) => { s.trace += `spawnPriest:${Math.trunc(x)},${Math.trunc(y)},${type},${flag};`; },
        dropDude: (sid, index, random) => { s.trace += `dropDude:${sid}:${index}:${Number(random)};`; },
        dropIsland: (x, y, flags, owner) => { s.trace += `dropIsland:${Math.trunc(x)},${Math.trunc(y)},${flags},${owner};`; },
    };
    if (setup !== 'bare' && setup !== 'noDamageable') storage.bindDamageableDevices(s.damage);
    if (['full', 'noDaisFinish', 'noReplenish'].includes(setup)) {
        storage.bindRegionLifecycle(
            (sid, owner) => { s.trace += `vortexOwner:${sid}:${owner};`; storage.owner.set(sid, owner); },
            (sid, flags) => { s.trace += `vortexPre:${sid}:${flags};`; storage.commonDeletion.preDestroy(sid, flags); },
            (x, y) => { s.trace += `region:${Math.trunc(x)},${Math.trunc(y)};`; });
        if (setup !== 'noReplenish') storage.bindCarrierReplenishment(() => { s.trace += 'replenish;'; });
        storage.bindFenceAlliances((row, column) => { s.trace += `ally:${row},${column};`; return s.alliances[row * 9 + column]; });
        storage.bindPlayerRecords(s.records);
        if (setup !== 'noDaisFinish') storage.bindDaisFinish(sid => { s.trace += `daisFinish:${sid};`; });
        s.runtime = {
            fallWalker: sid => { s.trace += `fallWalker:${sid};`; },
            bridgeEffect: event => { s.trace += `bridgeEff:${Object.values(BRIDGE_LIFECYCLE_EFFECT).indexOf(event.effect)}:${event.sid};`; },
            pin: () => s,
        };
        s.use = storage.bindSurfaceLifetimeRuntime(s.runtime);
    }
    return s;
}

// 실제 Factory의 생성자 VT로 첫 대응 TYPE를 고르고 새 자산만 조정한다.
function typeFor(storage, table) {
    // CPP의 TYPE70부터 오름차순 선택을 보존한다.
    for (let number = 70; number < storage.types.length; number += 1) {
        let current;
        try { current = storage.factory.constructorVtable(storage.types[number]); } catch { continue; }
        if (current === table) return number;
    }
    throw new Error('관측 자산 VT 누락: ' + table);
}
// 원문 CreateAsset(flags2)의 실제 초기화 뒤 현재 좌표/owner/extra를 쓴다.
function asset(storage, table, owner = 1, x = 100, y = 100, extra = 0) {
    const sid = storage.createAsset(typeFor(storage, table), 2);
    const raw = storage.pool.allocated(sid);
    raw[34] = owner; raw[40] = extra;
    put(raw, 14, bits(x)); put(raw, 18, bits(y));
    return sid;
}

test('CPP 장기 UI 본체 fixture의 바이트와 23관측을 검증한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.equal(rows.length, 23);
    assert.deepEqual(['gump', 'bind'].map(kind => rows.filter(row => row[0] === kind).length), [15, 8]);
});

// 예외 문구의 플랫폼 차이는 따로 두고 반환·예외 유무·효과 전체·부분 상태를 대조한다.
function compare(row, result, error, trace, state) {
    assert.deepEqual([String(result), Boolean(error), trace, String(state)], [row[2], row[3] !== '-', decode(row[4]), row[5]], `${row[0]}/${row[1]}: ${error}`);
}

// 실제 소유 ID가 있는 Gump Form을 부모에 붙이고 부모 삭제·Form 루트 삭제·직접 Notify가 고르는 알림과 pin 수명(반납 순서 포함)을 대조한다.
for (const row of rows.filter(row => row[0] === 'gump')) {
    test(`CPP 장기 Gump 알림 ${row[1]}`, () => {
        const s = scene(), owner = s.storage, mode = row[1];
        try {
            const parent = asset(owner, 0x50eb98, 1, 100, 100);
            s.trace = '';
            // 실제 pin은 반납 순서를 효과 문자열에 남기는 발급 핸들이다(C++ shared_ptr 삭제자에 대응).
            const tracedPin = label => createRuntimePin({ label }, () => { s.trace += `unpin:${label};`; });
            const makeNotice = label => (id, sid) => { s.trace += `notice:${label}:${id}:${sid};`; if (mode === 'notice_throw') throw new Error('gump boom'); };
            if (['world_ok', 'world_nopin', 'world_nonotice', 'both', 'world_pin_throw', 'notice_throw', 'world_pin_null', 'notify_direct', 'form_root', 'owner0'].includes(mode)) {
                const world = {};
                if (mode !== 'world_nonotice') world.notice = makeNotice('world');
                if (mode !== 'world_nopin') world.pin = () => { s.trace += 'pin:world;'; if (mode === 'world_pin_throw') throw new Error('world pin boom'); return mode === 'world_pin_null' ? null : tracedPin('world'); };
                s.world = world; owner.bindGumpRuntime(world);
            }
            if (['ui_only', 'both', 'ui_pin_null', 'ui_pin_throw', 'notify_direct'].includes(mode)) {
                const ui = { notice: makeNotice('ui'), pin: () => { s.trace += 'pin:ui;'; if (mode === 'ui_pin_throw') throw new Error('ui pin boom'); return mode === 'ui_pin_null' ? null : tracedPin('ui'); } };
                s.ui = ui; owner.bindGumpUiRuntime(ui);
            }
            let form = 0, result = false;
            const error = capture(() => {
                form = owner.gumpForms.create(2);
                owner.gumpForms.setOwner(form, mode === 'owner0' ? 0 : 0x80010001);
                owner.gumpForms.attach(form, parent, 0);
                s.trace += 'attached;';
                if (mode === 'form_root') result = owner.destroyAsset(form, 0x10);
                else if (mode === 'notify_direct') owner.gumpForms.notify(form);
                else result = owner.destroyAsset(parent, 0x10);
            });
            compare(row, Number(result), error, s.trace, [owner.pool.slot(parent)[11], owner.pool.slot(form)[11], read(owner.pool.slot(form), 0), owner.baseDestroy.preDepth, owner.baseDestroy.postDepth].join(','));
            if (/boom/.test(decode(row[3]))) assert.equal(error, decode(row[3]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 대여 등록의 누락/중복 계약이다. 실패는 현재 등록을 바꾸지 않는다.
test('CPP 장기 Gump 대여 등록의 누락·중복 계약', () => {
    const s = scene(), owner = s.storage;
    try {
        const ui = { notice: () => {}, pin: () => ({}) };
        const checks = {
            world_null: () => owner.bindGumpRuntime(null), world_first: () => owner.bindGumpRuntime({}),
            world_dup: () => owner.bindGumpRuntime({}), ui_nonotice: () => owner.bindGumpUiRuntime({ pin: ui.pin }),
            ui_nopin: () => owner.bindGumpUiRuntime({ notice: ui.notice }), ui_first: () => owner.bindGumpUiRuntime(ui),
            ui_dup: () => owner.bindGumpUiRuntime(ui), forms_getter: () => owner.gumpForms,
        };
        for (const row of rows.filter(row => row[0] === 'bind')) assert.equal(Boolean(capture(checks[row[1]])), row[3] === 'ERR', row[1]);
        assert.equal(owner.gumpForms, owner.gumpForms);
    } finally { s.use?.release(); owner.dispose(); }
});

test('장기 ProcessFormDispatch는 감시/UI 본체를 등록하고 Content만 미등록 오류로 둔다', () => {
    const s = scene(), owner = s.storage;
    try {
        const sid = asset(owner, 0x50eb98); put(owner.pool.allocated(sid), 0, SQUID_FORM_VTABLES.content);
        assert.throws(() => owner.destroyAsset(sid, 0x10), /미등록/);
    } finally { s.use?.release(); owner.dispose(); }
});
