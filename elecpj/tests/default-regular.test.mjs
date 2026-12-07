// 장기 기본 Regular를 실제 CPP 공개 Host의 현재 VT/사건/부분 상태와 대조한다. (2026-12-07 WB04-E1824)
import '../../webpj/tests/nan-exact.mjs';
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
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';

// 새 CPP 관측 파일만 읽고 기존 fixture는 덮어쓰지 않는다. 장면 구성은 asset-deletion.test.mjs와 같은 규약이며 E1820에서 복제했다.
const file = new URL('./fixtures/default-regular-cpp-20261207.tsv', import.meta.url);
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
    if (setup !== 'resourceFailure') storage.bindResourceDevices({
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

// 관측용 client SID의 현재 VT/TYPE만 명시한다. Content는 실제 공통 부모에 부착해 재부착 효과도 관찰한다.
function parentFor(s, table) {
    const storage = s.storage, sid = storage.pool.allocate(2), raw = storage.pool.allocated(sid);
    raw.fill(0); put(raw, 0, table); raw[10] = 70;
    if (table === 0x50cc08) raw[10] = typeFor(storage, table);
    storage.types[raw[10]].flags2 |= 0x404200;
    if (table === 0x512208) {
        const home = asset(storage, 0x50eb98);
        raw[10] = 6; raw[18] = 71;
        storage.contentForms.attach(sid, home, 0x10);
    }
    return sid;
}

// NaN과 부호 있는 0을 포함한 관측 입력을 비트 그대로 float32로 읽는다.
function valueOf(value) {
    const view = new DataView(new ArrayBuffer(4));
    view.setUint32(0, value, true); return view.getFloat32(0, true);
}

// 다음 double 시각은 문자열 변환을 거치지 않고 실제 IEEE 비트로 비교한다.
function doubleBits(value) {
    const view = new DataView(new ArrayBuffer(8));
    view.setFloat64(0, value, true); return view.getBigUint64(0, true).toString();
}

// 현재 Host의 생존 Regular만 조회하며 Kill된 객체의 프로퍼티를 읽지 않는다.
function stateOf(s, parent, event) {
    const owner = s.storage, current = owner.processes.host.findEvent(parent, event);
    const process = current ? `1,${bits(current.payload)},${current.count},${doubleBits(current.time)}` : '0';
    return `${process}:${Buffer.from(owner.pool.slot(parent)).toString('hex')}:${owner.baseDestroy.preDepth},${owner.baseDestroy.postDepth}`;
}

test('CPP 기본 Regular fixture는 94행과 실제 SHA-256을 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.equal(rows.length, 94);
    assert.equal(new Set(rows.filter(row => row[0] === 'vt').map(row => row[1])).size, 32);
});

// CPP 공개 Regular.RunFrame과 같은 입력으로 현재 VT·전역·contained 체인·Host 관문을 검증한다.
for (const row of rows) {
    test(`CPP 장기 기본 Regular ${row[0]}/${row[1]}/${row[2]}/${row[4]}`, () => {
        const mode = row[0], failure = mode.endsWith('missing') || mode.endsWith('throw');
        const s = scene(failure ? 'resourceFailure' : 'full'), owner = s.storage, table = Number(row[1]), event = Number(row[3]);
        try {
            if (mode.endsWith('throw')) owner.bindResourceDevices({
                random: () => s.random, carrierCheck: () => {}, geyserRegistration: () => {},
                damageableRegular: () => { s.trace += 'damageFail;'; throw new Error('damage boom'); },
                startConstruction: () => { s.trace += 'constructionFail;'; throw new Error('construction boom'); },
                destroy: () => false,
            });
            const parent = parentFor(s, table), raw = owner.pool.allocated(parent), aux = owner.gameAux;
            if (mode === 'damage_current' || mode === 'old_damage') aux.damageRegularEvent = 123456;
            if (mode === 'construction_current' || mode === 'old_construction') aux.constructionRegularEvent = 123457;
            if (mode === 'precedence') aux.damageRegularEvent = aux.constructionRegularEvent;
            if ((mode.startsWith('construction') && mode !== 'construction_concrete') || mode === 'old_construction') raw[40] = 1;
            if (['construction_existing', 'construction_dead', 'construction_type_wide', 'construction_cycle'].includes(mode)) {
                const child = owner.pool.allocate(2), form = owner.pool.allocated(child);
                form.fill(0); put(form, 0, 0x512098); form[10] = 30; form[11] = mode === 'construction_dead' ? 2 : 0;
                raw[6] = child & 255; raw[7] = child >>> 8;
                if (mode === 'construction_type_wide') aux.constructionProcessType = 0x1001e;
                if (mode === 'construction_cycle') { form[10] = 29; form[4] = child & 255; form[5] = child >>> 8; }
            }
            const host = owner.processes.host, process = host.addRegular(parent, event, valueOf(Number(row[2])));
            assert.ok(process);
            process.setInitialCount(Number(row[4]));
            if (mode === 'future') process.setNextTime(10);
            if (mode === 'void') raw[11] |= 4;
            if (mode === 'dead') raw[11] |= 2;
            if (mode === 'vt_changed') put(raw, 0, 0x50cc08);
            assert.equal(read(raw, 0), mode === 'vt_changed' ? 0x50cc08 : table);
            s.trace = '';
            const error = capture(() => process.runFrame());
            assert.deepEqual([Boolean(error), s.trace, stateOf(s, parent, event)], [row[5] !== '-', decode(row[6]), row[7]], error);
            // 선택된 장기 효과/미지 VT의 오류는 원문 문자열까지 같다. 체인 손상은 플랫폼별 메시지 차이가 있다.
            if (error && mode !== 'construction_cycle') assert.equal(error, decode(row[5]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}
