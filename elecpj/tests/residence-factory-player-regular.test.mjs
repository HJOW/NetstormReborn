// 장기 기본 Regular의 거주 1VT·Factory 2VT·Player 1VT를 실제 CPP 공개 Host와 대조한다. (2026-12-08 WB04-E1831)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { observeRuntimePins } from './runtime-pin-support.mjs';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { FortSerializationGlobals } from '../../webpj/www/core/fort-serialization-globals.js';
import { ContainedFinderState } from '../../webpj/www/core/raw-contained-finder.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';

// 거주·Factory·Player 정기 처리의 CPP 관측 fixture 경로이다.
const file = new URL('./fixtures/residence-factory-player-regular-cpp-20261208.tsv', import.meta.url);
// 기대값 파일의 원본 바이트이다.
const bytes = fs.readFileSync(file);
// 기대값 파일의 출처를 담은 메타데이터이다.
const metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json', import.meta.url), 'utf8'));
// 기대값 파일을 행과 탭 칸으로 나눈 표이다.
const rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
// '-'는 빈 문자열, 그 밖에는 16진수를 UTF-8로 푸는 함수이다.
const decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 시험에 쓰는 실제 게임 자산 표와 데이터베이스이다.
const real = realCaptureAssets();
// 자산 삭제를 시험할 GameAssets 객체이다.
const assets = new GameAssets(real.table, real.database);

// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 시험 도우미이다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
// 지정 위치에 16비트 값을 낮은 바이트부터 쓰는 함수이다.
const put16 = (raw, at, value) => { raw[at] = value & 255; raw[at + 1] = (value >>> 8) & 255; };
// float 값을 저장 비트 DWORD로 바꾸는 함수이다.
const bits = value => {
    const view = new DataView(new ArrayBuffer(4));
    view.setFloat32(0, value, true);
    return view.getUint32(0, true);
};
// 작업을 실행해 예외 문구를, 성공하면 빈 문자열을 돌려주는 함수이다.
const capture = work => { try { work(); return ''; } catch (error) { return error.message; } };

// 타입·프레임·저장소를 갖춘 새 시험 장면을 만드는 함수이다.
function scene(setup = 'full') {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 실제 자산의 타입마다 프레임 코드 표를 해당 블록 칸에 채운다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, real.shapes, { source: assets });
    const randomGlobals = new ClientRandomGlobals(), spGlobals = new ClientSpGlobals(randomGlobals, () => 321);
    const s = { storage, trace: '', selected: 0, editor: { value: 0 }, saved: { value: false },
        records: new Uint8Array(9 * 0xb4), alliances: new Uint32Array(81), random: randomGlobals.game, randomGlobals, spGlobals, allowed: { value: 0 },
        templateBytes: new Uint8Array(8) };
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
        sp: spGlobals.store(), editor: s.editor,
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
    // 공개 장기 Host 기본 writer는 저장소가 소유한다(WriteDefaultForm). (E1835부터)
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
        storage.bindPlayerRecords(s.records, s.alliances);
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

// 지정한 생성자 가상 표를 쓰는 타입 번호를 찾는 함수이다.
function typeFor(storage, table) {
    // 타입 번호를 차례로 살펴 가상 표가 일치하는 것을 찾는다.
    for (let number = 70; number < storage.types.length; number += 1) {
        let current;
        try { current = storage.factory.constructorVtable(storage.types[number]); } catch { continue; }
        if (current === table) return number;
    }
    throw new Error('관측 자산 VT 누락: ' + table);
}

// DWORD 비트를 float32 값으로 해석하는 함수이다.
function valueOf(value) {
    const view = new DataView(new ArrayBuffer(4));
    view.setUint32(0, value, true); return view.getFloat32(0, true);
}

// double 값의 64비트를 십진 문자열로 돌려주는 함수이다.
function doubleBits(value) {
    const view = new DataView(new ArrayBuffer(8));
    view.setFloat64(0, value, true); return view.getBigUint64(0, true).toString();
}

// 지정 사건과 다른 사건들의 처리 객체 상태를 모아 문자열로 만드는 함수이다.
function stateAll(s, parent, event) {
    const owner = s.storage, events = [event, ...[0, 1, 2, 3].filter(number => number !== event)];
    const parts = events.map(number => {
        let current = null, failure = '';
        try { current = owner.processes.host.findEvent(parent, number); } catch (error) { failure = error.message; }
        if (failure) return `${number}=-1,${Buffer.from(failure).toString('hex')}|`;
        return `${number}=${current ? `1,${bits(current.payload)},${current.count},${doubleBits(current.time)}` : '0'}|`;
    });
    return `${parts.join('')}${Buffer.from(owner.pool.slot(parent)).toString('hex')}:${owner.baseDestroy.preDepth},${owner.baseDestroy.postDepth}:${owner.pool.freeCount}:${owner.processes.kernel.size}:${s.random.next(65536)}:${s.templateBytes[0]}`;
}

// 입력 문자열의 값들을 객체 슬롯 등에 적용하는 함수이다.
function applyPokes(s, parent, text) {
    if (text === '-') return;
    // ';'로 나눈 입력 조작 항목을 문법 확인 뒤 객체와 상태에 하나씩 적용한다.
    for (const entry of text.split(';')) {
        const match = /^([bwdafmnopt])([0-9]*)=([0-9]+)$/u.exec(entry);
        assert.ok(match, '입력 문법: ' + entry);
        const kind = match[1], at = Number(match[2]), value = Number(match[3]);
        if (kind === 'b' || kind === 'w' || kind === 'd') {
            const raw = s.storage.pool.allocated(parent);
            if (kind === 'b') raw[at] = value & 255;
            else if (kind === 'w') put16(raw, at, value);
            else put(raw, at, value);
            continue;
        }
        if (kind === 'a') {
            s.storage.authority.boss = value !== 0;
            continue;
        }
        if (kind === 'f') {
            const form = s.storage.pool.allocate(2), bytes = s.storage.pool.allocated(form);
            bytes.fill(0); bytes[10] = 6; bytes[11] = 4;
            put16(bytes, 12, value); put16(bytes, 18, at);
            put16(bytes, 4, s.storage.pool.slot(parent)[6] | (s.storage.pool.slot(parent)[7] << 8));
            const raw = s.storage.pool.allocated(parent);
            put16(raw, 6, form);
            continue;
        }
        if (kind === 'm') {
            s.storage.ownerMode.fort = value !== 0;
            continue;
        }
        if (kind === 'n') {
            s.storage.links.mission = value !== 0;
            continue;
        }
        if (kind === 'o') {
            s.storage.ownerMode.battle = value !== 0;
            continue;
        }
        if (kind === 'p') {
            s.storage.sidLists.providers.setCount(value);
            continue;
        }
        if (kind === 't') {
            if (value === 0) continue;
            const parentOwner = s.storage.pool.slot(parent)[34];
            const owner = value === 1 ? parentOwner : (parentOwner === 1 ? 2 : 1);
            const temple = s.storage.pool.allocate(2), traw = s.storage.pool.allocated(temple);
            traw.fill(0); put(traw, 0, 0x50f540); traw[10] = s.storage.pool.slot(parent)[10];
            traw[34] = owner;
            s.storage.sidLists.temples.append(temple);
            continue;
        }
        throw new Error('입력 문법: ' + entry);
    }
}

// mode에 따라 거주 건물 정기 처리에 필요한 장치를 골라 호출을 trace에 기록하게 만든다.
function residenceRuntime(s, mode) {
    const runtime = {};
    if (mode !== 0 && mode !== 4) {
        runtime.entrance = source => { s.trace += `entr:${source};`; return [100, 100]; };
        runtime.spawn = (x, y, owner) => { s.trace += `spawn:${bits(x)}:${bits(y)}:${owner};`; return 0; };
        runtime.task = (born, code, delay) => { s.trace += `task:${born}:${code}:${bits(delay)};`; };
    }
    if (mode === 1 || mode === 4) runtime.pin = () => s;
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

// Factory 정기 처리의 begin/finish 장치를 만들며 mode 4에서는 비운다.
function factoryRuntime(s, mode) {
    const runtime = {};
    if (mode !== 4) {
        runtime.begin = (parent, value) => { s.trace += `begin:${parent}:${bits(value)};`; };
        runtime.finish = parent => { s.trace += `finish:${parent};`; return -1; };
        runtime.flare = (parent, number, code) => { s.trace += `flare:${parent}:${number}:${code};`; };
    }
    if (mode === 1 || mode === 4) runtime.pin = () => s;
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

// mode 1~3일 때 Player 정기 처리의 템플릿 읽기와 변경 통지 장치를 만든다.
function playerRuntime(s, mode) {
    const runtime = {};
    if (mode === 1 || mode === 2 || mode === 3) {
        runtime.state = owner => { s.trace += `tplRead:${owner};`; return s.templateBytes; };
        runtime.changed = owner => { s.trace += `tplChanged:${owner};`; };
    } else if (mode === 4) {
        runtime.changed = owner => { s.trace += `tplChanged:${owner};`; };
    } else if (mode === 5) {
        runtime.state = owner => { s.trace += `tplRead:${owner};`; return s.templateBytes; };
    } else if (mode === 6) {
        runtime.state = owner => { s.trace += `tplRead:${owner};`; return new Uint8Array(0); };
        runtime.changed = owner => { s.trace += `tplChanged:${owner};`; };
    }
    if ([1, 4, 5, 6].includes(mode)) runtime.pin = () => s;
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

// 공통 후처리 미복원 오류의 공백 표기만 같은 문구로 본다(CPP는 공백 없음). 다른 오류는 글자 그대로 비교한다. (2026-12-08 WB04-E1830)
const normalizeError = text => text.replace(/^현재 ?가상 ?후처리 ?몸체 ?미복원$/u, '현재가상후처리몸체미복원');

test('CPP 거주·Factory·Player Regular fixture는 실제 SHA-256과 4개 VT를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.deepEqual([...new Set(rows.map(row => Number(row[1])))].sort((a, b) => a - b), [0x509148, 0x509210, 0x50ee08, 0x50f540].sort((a, b) => a - b));
});

// 거주 건물 정기 처리로 판정하는 vtable 주소 집합이다.
const RESIDENCE_TABLES = new Set([0x50f540]);
// Factory 정기 처리로 판정하는 vtable 주소 집합이다.
const FACTORY_TABLES = new Set([0x509148, 0x509210]);

// CPP 관측 행마다 시험 하나를 등록해 정기 처리 결과를 대조한다.
for (const row of rows) {
    test(`CPP 장기 거주·Factory·Player Regular ${row[0]}/${row[1]}/${row[3]}/${row[4]}/${row[2]}/${row[5]}/${row[6]}`, () => {
        const mode = row[0], table = Number(row[1]), event = Number(row[3]);
        const isResidence = RESIDENCE_TABLES.has(table);
        const isFactory = FACTORY_TABLES.has(table);
        const binds = row[6].split('').map(Number);
        const s = scene('full'), owner = s.storage;
        let pins; // 선택된 거주·Factory·Player 후단의 실제 발급 수를 관측한다.
        try {
            if (isResidence) {
                const [r, d] = binds;
                const residence = residenceRuntime(s, r);
                pins = observeRuntimePins(residence);
                if (r !== 0) owner.bindResidenceRuntime(residence);
                if (d !== 0) owner.bindResidenceDevices({ fringeType: 102 }, () => (d === 1 ? 1 : 0));
                void residence;
            } else if (isFactory) {
                const [f] = binds;
                const factory = factoryRuntime(s, f);
                pins = observeRuntimePins(factory);
                if (f !== 0) owner.bindFactoryRegularRuntime(factory);
                void factory;
            } else {
                const [pstate, pruntime] = binds;
                if (pstate !== 0) owner.bindPlayerRegularState({ battleOwner: 1, templateOwner: 1 });
                const player = playerRuntime(s, pruntime);
                pins = observeRuntimePins(player);
                if (pruntime !== 0) owner.bindPlayerRegularRuntime(player);
                void player;
            }
            const parent = owner.pool.allocate(2), raw = owner.pool.allocated(parent);
            raw.fill(0); put(raw, 0, table); raw[10] = typeFor(owner, table); put(raw, 14, bits(100)); put(raw, 18, bits(100));
            owner.types[raw[10]].flags2 |= 0x404200;
            if (table === 0x50f540 || table === 0x509148 || table === 0x509210) owner.popAsset(parent, 100, 100, 0);
            const process = owner.processes.host.addRegular(parent, event, valueOf(Number(row[2])));
            assert.ok(process);
            process.setInitialCount(Number(row[4]));
            applyPokes(s, parent, row[5]);
            s.trace = '';
            const error = capture(() => process.runFrame());
            pins.assertReleased();
            assert.deepEqual([Boolean(error), s.trace, stateAll(s, parent, event)], [row[7] !== '-', decode(row[8]), row[9]], `${mode}: ${error}`);
            if (error) assert.equal(normalizeError(error), normalizeError(decode(row[7])));
        } finally { s.use?.release(); owner.dispose(); }
    });
}
