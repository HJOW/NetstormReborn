// 장기 기본 Regular의 다리 1VT·방어 4VT를 실제 CPP 공개 Host와 대조한다. (2026-12-08 WB04-E1832)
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
import { RawDaisDeletion } from '../../webpj/www/core/raw-dais-deletion.js';

// CPP가 관측한 다리·방어 Regular 기대값 파일 위치이다.
const file = new URL('./fixtures/bridge-defense-regular-cpp-20261208.tsv', import.meta.url);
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
        records: new Uint8Array(9 * 0xb4), alliances: new Uint32Array(81), random: randomGlobals.game, randomGlobals, spGlobals, allowed: { value: 0 } };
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
        s.attack = {
            beam: (source, target) => { s.trace += `beam:${source}:${target};`; },
            damage: (target, amount, owner, source) => { s.trace += `dmg:${target}:${amount}:${owner}:${source};`; },
            dissolve: (target, first, second, orientation) => { s.trace += `dissolve:${target}:${first}:${second}:${orientation};`; },
            mayTarget: (source, target) => { s.trace += `may:${source}:${target};`; return true; },
            pin: () => s,
        };
        s.attackPins = observeRuntimePins(s.attack); // 아크/애시드 후단의 실제 발급 핸들도 같은 C++ 입력으로 검사한다.
        s.attackUse = storage.bindAttackRuntime(s.attack);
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
    return `${parts.join('')}${Buffer.from(owner.pool.slot(parent)).toString('hex')}:${owner.baseDestroy.preDepth},${owner.baseDestroy.postDepth}:${owner.pool.freeCount}:${owner.processes.kernel.size}:${s.random.next(65536)}`;
}

// 입력 문자열의 값들을 객체 슬롯 등에 적용하는 함수이다.
function applyPokes(s, parent, text) {
    if (text === '-') return;
    // 입력 항목의 종류 글자에 따라 지정 위치의 값을 바꾼다.
    for (const entry of text.split(';')) {
        const match = /^([bwdaf])([0-9]*)=([0-9]+)$/u.exec(entry);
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
        throw new Error('입력 문법: ' + entry);
    }
}

// Acid 시험에 필요한 플레이어 소유자 상태를 연결하는 함수이다.
function ensureAcid(s) {
    s.storage.bindPlayerRegularState({ battleOwner: 1, templateOwner: 1 });
}

// 공통 후처리 미복원 오류의 공백 표기만 같은 문구로 본다(CPP는 공백 없음). 다른 오류는 글자 그대로 비교한다. (2026-12-08 WB04-E1830)
const normalizeError = text => text.replace(/^현재 ?가상 ?후처리 ?몸체 ?미복원$/u, '현재가상후처리몸체미복원');

test('CPP 다리·방어 Regular fixture는 실제 SHA-256과 5개 VT를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.deepEqual([...new Set(rows.map(row => Number(row[1])))].sort((a, b) => a - b), [0x5034c8, 0x509470, 0x50e668, 0x50e738, 0x50e888].sort((a, b) => a - b));
});

// 산성 처리에 해당하는 가상 표 주소 집합이다.
const ACID_TABLES = new Set([0x50e738]);

// 관측 행마다 다리·방어 Regular 비교 시험을 하나씩 만든다.
for (const row of rows) {
    test(`CPP 장기 다리·방어 Regular ${row[0]}/${row[1]}/${row[3]}/${row[4]}/${row[2]}/${row[5]}`, () => {
        const mode = row[0], table = Number(row[1]), event = Number(row[3]);
        const s = scene('full'), owner = s.storage;
        try {
            if (ACID_TABLES.has(table)) ensureAcid(s);
            const parent = owner.pool.allocate(2), raw = owner.pool.allocated(parent);
            raw.fill(0); put(raw, 0, table); raw[10] = typeFor(owner, table); put(raw, 14, bits(100)); put(raw, 18, bits(100));
            owner.types[raw[10]].flags2 |= 0x404200;
            owner.popAsset(parent, 100, 100, 0);
            const process = owner.processes.host.addRegular(parent, event, valueOf(Number(row[2])));
            assert.ok(process);
            process.setInitialCount(Number(row[4]));
            applyPokes(s, parent, row[5]);
            s.trace = '';
            const error = capture(() => process.runFrame());
            s.attackPins.assertReleased();
            assert.deepEqual([Boolean(error), s.trace, stateAll(s, parent, event)], [row[7] !== '-', decode(row[8]), row[9]], `${mode}: ${error}`);
            if (error) assert.equal(normalizeError(error), normalizeError(decode(row[7])));
        } finally { s.attackUse?.release(); s.use?.release(); owner.dispose(); }
    });
}

// 장기 기본 Regular의 애시드 바리케이드가 좌표 검색을 (x, y, TYPE) 점 조회로 하는지 검사한다. 검색 결과는 바꿔 끼워 원문 4b1fa0 호출 인자만 확인한다.
// SID 기준 findTypeAt에 연결돼 y 좌표를 TYPE으로 읽던 결함(LAN 애시드 RangeError, y>=188에서 게임 중단)의 회귀 시험이다. (2026-12-22 E2931)
for (const y of [100, 215]) {
    test(`장기 애시드 바리케이드 이웃 점 조회 y=${y}`, () => {
        const s = scene('full'), owner = s.storage, original = RawDaisDeletion.findTypeAtPoint;
        try {
            ensureAcid(s);
            s.alliances[1 * 9 + 1] = 1;
            const table = 0x50e738, type = typeFor(owner, table), sids = [], queries = [];
            owner.types[type].flags2 |= 0x404200;
            for (const x of [100, 103]) { // 첫 시설의 +X 축 세 칸 옆에 같은 소유자의 둘째 시설을 둔다.
                const sid = owner.pool.allocate(2), raw = owner.pool.allocated(sid);
                raw.fill(0); put(raw, 0, table); raw[10] = type; raw[34] = 1; put(raw, 14, bits(x)); put(raw, 18, bits(y));
                sids.push(sid);
            }
            // 원문 48c830은 표면 비트 1이 있는 칸에서만 이웃을 찾는다.
            for (let x = 101; x <= 103; x += 1) owner.spots[y * 256 + x] |= 1;
            RawDaisDeletion.findTypeAtPoint = (pool, hash, types, px, py, wanted) => { queries.push([px, py, wanted]); return px === 103 && py === y && wanted === type ? sids[1] : 0; };
            const process = owner.processes.host.addRegular(sids[0], 0, 0.2);
            process.setInitialCount(1);
            process.runFrame();
            assert.ok(queries.every(([, , wanted]) => wanted === type), '항상 애시드 TYPE으로 점 조회: ' + JSON.stringify(queries));
            assert.ok(owner.processes.host.findEvent(sids[0], 1), '이웃을 찾으면 연결 애니메이션(event1)을 예약한다');
        } finally { RawDaisDeletion.findTypeAtPoint = original; s.attackUse?.release(); s.use?.release(); owner.dispose(); }
    });
}
