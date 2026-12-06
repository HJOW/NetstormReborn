// 실제 CPP 장기 자산 삭제의 반환값·통지 순서·부분 상태를 같은 공개 Storage API로 대조한다. (2026-12-07 WB04-E1819)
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
import { SQUID_DESTROY_EFFECT } from '../../webpj/www/core/squid-destroy.js';
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';
import { RawSunAviaryProcess, SunAviaryProcess, SunAviaryProcessFields } from '../../webpj/www/core/raw-sun-aviary-process.js';
import { RawRainAviaryProcess, RainAviaryProcess, RainAviaryProcessFields } from '../../webpj/www/core/raw-rain-aviary-process.js';
import { RawWindAviaryProcess, WindAviaryProcess } from '../../webpj/www/core/raw-wind-aviary-process.js';
import { RawWindAviaryState, WindAviaryProcessFields } from '../../webpj/www/core/raw-wind-aviary-state.js';

// 새 CPP 관측 파일만 읽고 기존 fixture는 덮어쓰지 않는다.
const file = new URL('./fixtures/asset-deletion-cpp-20261207.tsv', import.meta.url);
const bytes = fs.readFileSync(file);
const metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json'), 'utf8'));
const rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
const decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
const real = realCaptureAssets();
const assets = new GameAssets(real.table, real.database);

// 비정렬 WORD/DWORD와 float 비트를 원문 폭으로 읽고 쓴다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
const put16 = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 2).setUint16(0, value, true);
const read = (raw, at) => new DataView(raw.buffer, raw.byteOffset + at, 4).getUint32(0, true);
const word = (raw, at) => raw[at] | (raw[at + 1] << 8);
const bits = value => {
    const view = new DataView(new ArrayBuffer(4));
    view.setFloat32(0, value, true);
    return view.getUint32(0, true);
};
// 선택된 첫 예외와 그 앞의 효과만 관찰한다.
const capture = work => { try { work(); return ''; } catch (error) { return error.message; } };
// signed 목록의 실제 개수와 활성 항목만 요약하고 꼬리를 변경하지 않는다.
const list = value => [value.count, ...value.entries.slice(0, Math.min(value.count, value.entries.length))].join(',');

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
// Player 기록의 지정 소유자 DWORD를 읽고 쓰는 원문 위치다.
const playerPut = (s, at, value) => put(s.records, 0xb4 + at, value);
const playerRead = (s, at) => read(s.records, 0xb4 + at);
// 예외 문구의 플랫폼 차이는 따로 두고 반환·예외 유무·효과 전체·부분 상태를 대조한다.
function compare(row, result, error, trace, state, extra = '') {
    assert.deepEqual([String(result), Boolean(error), trace, String(state), extra],
        [row[2], row[3] !== '-', decode(row[4]), row[5], row[6] === '-' ? '' : row[6]], `${row[0]}/${row[1]}: ${error}`);
}

test('CPP 장기 자산 삭제 fixture의 바이트와 118관측을 검증한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.equal(rows.length, 118);
    assert.equal(rows.filter(row => row[0] === 'vt').length, 83);
});

// 현재 장치 조회·선택 해제의 첫 예외와 생성 뒤 타입 변경을 실제 가상 삭제로 소비한다.
for (const row of rows.filter(row => row[0] === 'current')) {
    test(`CPP 장기 자산의 현재 상태 ${row[1]}`, () => {
        const s = scene(), owner = s.storage;
        try {
            const geyser = row[1] === 'geyser_current', sid = asset(owner, geyser ? 0x50da88 : 0x50eb98);
            if (geyser) {
                assert.equal(owner.geyserLifetime, owner.geyserLifetime);
                owner.types[owner.pool.slot(sid)[10]].defaultFrame = 1; owner.sidLists.geysers.count = 0xffffffff;
            } else { s.selected = sid; s.failClear = row[1] === 'clear_fail'; }
            s.trace = ''; let result = false;
            const error = capture(() => { result = owner.destroyAsset(sid, 0x10); });
            compare(row, Number(result), error, s.trace, [owner.pool.slot(sid)[11], owner.baseDestroy.preDepth, owner.baseDestroy.postDepth, s.selected, read(owner.pool.slot(sid), 36), owner.sidLists.geysers.count].join(','));
            if (row[1] === 'clear_fail') assert.equal(error, decode(row[3]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 83개 실제 VT가 모든 고유 Pre/Post 본문을 실제 공개 가상 삭제로 소비한다.
for (const row of rows.filter(row => row[0] === 'vt')) {
    test(`CPP 자산 VT ${row[1]}의 삭제 순서와 목록/깊이`, () => {
        const s = scene(), owner = s.storage, table = Number.parseInt(row[1], 16);
        try {
            const sid = asset(owner, table), raw = owner.pool.allocated(sid);
            if (table === 0x50ee08) playerPut(s, 0x9c, sid);
            if (table === 0x507950) { playerPut(s, 0x94, sid); playerPut(s, 0x8c, sid); }
            // 각 파생이 소유하는 같은 실제 목록을 준비한다.
            for (const [vt, name] of [[0x508cc8, 'dudes'], [0x50f540, 'residences'], [0x50da88, 'geysers'], [0x50f210, 'priests']]) {
                if (table === vt) owner.sidLists[name].append(sid);
            }
            if (table === 0x509210) { owner.sidLists.outposts.append(sid); owner.sidLists.residences.append(sid); }
            if (table === 0x50f210) owner.hash.setBucket(1, 100, 100, asset(owner, 0x507770));
            if (table === 0x50e888 || table === 0x50e940) {
                const rubble = owner.pool.allocate(2), child = owner.pool.allocated(rubble);
                child[10] = 70; child[11] = 4; owner.types[70].flags2 = 0x1000000;
                put(child, 14, bits(100)); put(child, 18, bits(100));
                owner.hash.setCell(0, 100, 100, rubble);
                owner.types[raw[10]].flags1 |= 0x400;
            }
            s.trace = '';
            let result = false;
            const error = capture(() => { result = owner.destroyAsset(sid, 0x10); });
            let extra = '';
            if (table === 0x50ee08) extra = [playerRead(s, 0x9c), playerRead(s, 0x50)].join(',');
            if (table === 0x507950) extra = [0x94, 0x98, 0x8c, 0x90].map(at => playerRead(s, at)).join(',');
            if (table === 0x508cc8) extra = list(owner.sidLists.dudes);
            if (table === 0x50f540) extra = list(owner.sidLists.residences);
            if (table === 0x50da88) extra = list(owner.sidLists.geysers);
            if (table === 0x509210) extra = list(owner.sidLists.outposts) + '|' + list(owner.sidLists.residences);
            if (table === 0x50f210) extra = list(owner.sidLists.priests) + '|' + owner.pool.freeCount;
            compare(row, Number(result), error, s.trace, [owner.pool.slot(sid)[11], owner.baseDestroy.preDepth, owner.baseDestroy.postDepth, owner.pool.freeCount].join(','), extra);
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 종속 해방·드롭/피해·그림자·펜스·다이스·보호막의 실제 재진입과 부분 실패를 대조한다.
for (const row of rows.filter(row => row[0] === 'rich')) {
    test(`CPP 장기 자산 복합 삭제 ${row[1]}`, () => {
        const s = scene(row[1] === 'carrier_rep_fail' ? 'noReplenish' : row[1] === 'dais_no_finish' ? 'noDaisFinish' : 'full');
        const owner = s.storage;
        try {
            let result = 1, error = '', state = '';
            if (row[1] === 'dmg_release' || row[1] === 'damageable') {
                const parent = asset(owner, 0x501ea0, 2), raw = owner.pool.allocated(parent), type = owner.gameAux.bulfType;
                raw[10] = type;
                Object.assign(owner.types[type], { flags1: owner.types[type].flags1 | 0x410, flags2: 0x4200, footX: 1, footY: 1 });
                owner.spots[100 * 256 + 100] = 2; owner.authority.boss = true;
                if (row[1] === 'dmg_release') {
                    s.allowed.value = 0x40480002;
                    const battery = typeFor(owner, 0x501ea0);
                    owner.types[battery].flags2 |= 2;
                    const children = [158, battery, 82].map((kind, index) => {
                        const sid = owner.pool.allocate(2), child = owner.pool.allocated(sid);
                        child[10] = 6; child[11] = 4; child[12] = 77 + index * 11; child[18] = kind; child[20] = 0x20;
                        return sid;
                    });
                    put16(owner.pool.allocated(children[0]), 4, children[1]); put16(owner.pool.allocated(children[1]), 4, children[2]); put16(raw, 6, children[0]);
                    s.trace = '';
                    owner.damageableRelease.release(parent); s.trace += '|battle|'; owner.ownerMode.battle = true;
                    owner.damageableRelease.releaseNative(parent, () => owner.ownerMode.battle, () => owner.links.bridgeType);
                    state = owner.pool.freeCount;
                } else {
                    Object.assign(owner.types[type], { group: 1, maxHitPoints: 100 }); owner.ownerMode.battle = true;
                    const victim = asset(owner, 0x501ea0), victimType = owner.types[owner.pool.slot(victim)[10]];
                    Object.assign(victimType, { flags1: victimType.flags1 | 0x10, maxHitPoints: 50, footX: 1, footY: 1 });
                    const rubble = asset(owner, 0x50eb98, 0), rubbleType = owner.types[owner.pool.slot(rubble)[10]];
                    Object.assign(rubbleType, { flags2: rubbleType.flags2 | 0x1000000, footX: 1, footY: 1 });
                    put16(owner.pool.allocated(rubble), 4, victim); owner.hash.setBucket(1, 100, 100, rubble);
                    const bridge = owner.createAsset(82, 2), bridgeRaw = owner.pool.allocated(bridge);
                    bridgeRaw[34] = 2; put(bridgeRaw, 14, bits(101)); put(bridgeRaw, 18, bits(100));
                    const uncracked = owner.frames[82].codes.findIndex(code => !(code.flags & 0x60));
                    put(bridgeRaw, 36, uncracked); owner.hash.setCell(0, 101, 100, bridge);
                    s.trace = '';
                    result = Number(owner.destroyAsset(parent, 0x00110010));
                    state = [owner.pool.slot(parent)[11], read(owner.pool.slot(bridge), 36), read(owner.pool.slot(bridge), 12), Number(Boolean(owner.processes.host.findEvent(victim, owner.gameAux.damageRegularEvent))), owner.baseDestroy.preDepth, owner.baseDestroy.postDepth, owner.pool.freeCount].join(',');
                }
            } else if (row[1] === 'carrier_rep_fail') {
                owner.bindCarrierReplenishment(() => { s.trace += `repFail:${owner.baseDestroy.preDepth};`; throw new Error('rep boom'); });
                const sid = asset(owner, 0x503d80, 1, 50, 50); owner.authority.boss = true; s.trace = '';
                const child = owner.pool.allocate(2), contained = owner.pool.allocated(child);
                contained[10] = 6; contained[11] = 4; contained[20] = 1; put16(owner.pool.allocated(sid), 6, child);
                error = capture(() => owner.destroyAsset(sid, 0x200010)); result = 0;
                state = [owner.pool.slot(sid)[11], owner.baseDestroy.preDepth, owner.baseDestroy.postDepth].join(',');
            } else if (row[1] === 'balloon_cloud') {
                const type = typeFor(owner, 0x504198), balloon = asset(owner, 0x504198, 1, 60, 60);
                owner.types[type].flags1 |= 0x400000; owner.spots[60 * 256 + 60] = 0x10; s.trace = '';
                owner.postPop.activationDepth.value = 1;
                error = capture(() => owner.postPop.postPopVirtual(balloon, 1));
                const shadow = word(owner.pool.slot(balloon), 8), next = asset(owner, 0x504198, 1, 65, 65), child = asset(owner, 0x504198, 1, 65, 65);
                put16(owner.pool.allocated(next), 8, child); result = Number(owner.destroyAsset(next, 0x10));
                state = [shadow, owner.pool.slot(next)[11], owner.pool.slot(child)[11]].join(',');
            } else if (row[1] === 'fence') {
                const f1 = asset(owner, 0x509470, 1, 40, 40), f2 = asset(owner, 0x509470, 2, 43, 40);
                Object.assign(owner.types[owner.pool.slot(f1)[10]], { footX: 1, footY: 1, range: 8 });
                put(owner.pool.allocated(f1), 36, 0); put(owner.pool.allocated(f2), 36, 0);
                owner.hash.setBucket(1, 43, 40, f2); s.alliances[2 * 9 + 1] = 1; s.trace = '';
                owner.postPop.activationDepth.value = 1; owner.postPop.postPopVirtual(f1, 1);
                const connections = owner.fenceNeighbors().connections(f1);
                const f3 = asset(owner, 0x509470, 1, 80, 80), f4 = asset(owner, 0x509470, 2, 82, 80);
                const marker = owner.createAsset(owner.gameAux.fenceMarkerType, 0), raw = owner.pool.allocated(marker);
                raw[11] = 0; put(raw, 14, bits(81)); put(raw, 18, bits(80));
                owner.hash.setCell(0, 81, 80, marker); owner.hash.setBucket(1, 82, 80, f4);
                result = Number(owner.destroyAsset(f3, 0x10));
                state = [connections, owner.pool.slot(f3)[11], owner.pool.slot(marker)[11], Number(Boolean(owner.processes.host.findEvent(f2, 2)))].join(',');
            } else if (row[1] === 'dais_no_finish') {
                const dais = asset(owner, 0x507950), altar = asset(owner, 0x5076b8);
                owner.hash.setBucket(1, 100, 100, altar); owner.processes.host.addRegular(altar, 24, 0.1); s.trace = '';
                error = capture(() => owner.destroyAsset(dais, 0x400010)); result = 0;
                state = [owner.pool.slot(dais)[11], owner.baseDestroy.preDepth, owner.baseDestroy.postDepth].join(',');
            } else if (row[1] === 'lifecycle_ext') {
                const outpost = asset(owner, 0x509210, 1, 30, 30); owner.sidLists.outposts.append(outpost);
                const flyer = asset(owner, 0x50a388, 1, 35, 35), child = asset(owner, 0x50eb98, 1, 35, 35);
                put16(owner.pool.allocated(flyer), 8, child);
                const priest = asset(owner, 0x50f210, 1, 40, 40), shield = owner.createAsset(owner.gameAux.priestForcefieldType, 0), raw = owner.pool.allocated(shield);
                raw[11] = 0; raw[34] = 1; put(raw, 14, bits(40)); put(raw, 18, bits(40));
                owner.hash.setCell(0, 40, 40, shield); owner.sidLists.priests.append(priest); s.trace = '';
                result = [outpost, flyer, priest].map(sid => Number(owner.destroyAsset(sid, 0x10))).join(',');
                state = [list(owner.sidLists.outposts), owner.pool.slot(child)[11], owner.pool.slot(shield)[11], list(owner.sidLists.priests)].join('|');
            } else { assert.fail('미등록 관측: ' + row[1]); }
            compare(row, result, error, s.trace, state);
        } finally { s.use?.release(); owner.dispose(); }
    });
}

test('CPP 여섯 부모 통지의 실제 Host 갱신과 NULL 부분 효과를 대조한다', () => {
    const s = scene(), owner = s.storage;
    // 같은 장면을 순서대로 사용해야 CPP와 SID/Host 상태가 같다.
    const check = (name, error, state) => compare(rows.find(row => row[0] === 'notice' && row[1] === name), 0, error, s.trace, state);
    const notice = sid => owner.surfaceLifetime.hooks().emit({ effect: SQUID_DESTROY_EFFECT.releaseDependent, sid, parent: 0, flags: 0 });
    try {
        const dummy = asset(owner, 0x50eb98, 1, 10, 10); s.trace = ''; notice(dummy);
        check('48f0a0', '', [owner.pool.slot(dummy)[11], owner.pool.freeCount].join(','));
        const sunHome = asset(owner, 0x509930, 1, 20, 20); s.trace = '';
        const error = capture(() => notice(sunHome)); check('sun_null', error, read(owner.pool.slot(sunHome), 36));
        const globals = { server: () => owner.authority.server, boss: () => owner.authority.boss, editor: () => 0, checking: () => 0,
            processType: () => owner.gameAux.rainAviaryProcessType, flyerType: () => owner.gameAux.rainFlyerType,
            aviaryType: () => owner.gameAux.stateNotifyType,
            fort: () => owner.ownerMode.fort, friendlyFire: () => 0, now: () => owner.processes.state.now };
        const sunFields = new SunAviaryProcessFields(), sunLogic = new RawSunAviaryProcess(owner.pool, globals, {});
        sunLogic.initialize(sunFields); owner.processes.host.attach(new SunAviaryProcess(sunLogic, sunFields), owner.gameAux.sunAviaryProcessType, sunHome, 8);
        s.trace = ''; const sunError = capture(() => notice(sunHome)); check('sun_live', sunError, [sunFields.stage, sunFields.dirty].join(','));
        const rainHome = asset(owner, 0x5099e8, 1, 22, 22), rainFields = new RainAviaryProcessFields(), rainLogic = new RawRainAviaryProcess(owner.pool, globals, {});
        rainLogic.initialize(rainFields); owner.processes.host.attach(new RainAviaryProcess(rainLogic, rainFields), owner.gameAux.rainAviaryProcessType, rainHome, 8);
        owner.processes.state.now = 50; s.trace = ''; notice(rainHome);
        const rainBits = new DataView(rainFields.bytes.buffer).getBigUint64(16, true);
        check('rain_live', '', [rainFields.stage, rainBits].join(','));
        const windHome = asset(owner, 0x509aa0, 1, 24, 24), windFields = new WindAviaryProcessFields(), windLogic = new RawWindAviaryProcess(owner.pool, globals, {});
        RawWindAviaryState.initialize(windFields, owner.authority.server, owner.processes.state.now);
        owner.processes.host.attach(new WindAviaryProcess(windLogic, windFields), owner.gameAux.windAviaryProcessType, windHome, 8);
        s.trace = ''; notice(windHome); check('wind_live', '', [read(windFields.bytes, 24), windFields.bytes[8]].join(','));
    } finally { s.use?.release(); owner.dispose(); }
});

test('CPP 미연결 장치와 중복 등록은 실제 선택 경계에서 거부된다', () => {
    const s = scene('bare'), owner = s.storage;
    try {
        const f1 = asset(owner, 0x509470, 1, 10, 10), f2 = asset(owner, 0x509470, 2, 12, 10);
        Object.assign(owner.types[owner.pool.slot(f1)[10]], { footX: 1, footY: 1, range: 8 }); owner.hash.setBucket(1, 12, 10, f2);
        const checks = {
            unb_dmgPre: () => owner.damageablePre, unb_dmgRel: () => owner.damageableRelease,
            unb_dmgPost: () => owner.damageablePost, unb_carPre: () => owner.carrierPre, unb_bombPre: () => owner.bombPre,
            unb_flyPre: () => owner.flyerPre, unb_geyser: () => owner.geyserLifetime, unb_balloon: () => owner.balloonBody,
            unb_fenceGet: () => owner.fenceNeighbors(), unb_fenceAlly: () => owner.fenceNeighbors().neighbor(f1, 2, true),
            unb_priestPre: () => owner.priestPre,
            unb_vortex: () => { const sid = asset(owner, 0x5196f0); s.trace = ''; owner.destroyAsset(sid, 0x10); },
            unb_player: () => { const sid = asset(owner, 0x50ee08); s.trace = ''; owner.destroyAsset(sid, 0x10); },
            unb_surfLife: () => { const sid = asset(owner, 0x5034c8, 1, 15, 15); s.trace = ''; owner.destroyAsset(sid, 0x10); },
        };
        // CPP probe는 모든 호출 뒤 오류를 출력하므로 같은 실제 호출 순서를 보존한다.
        const errors = Object.fromEntries(Object.entries(checks).map(([name, work]) => [name, capture(work)]));
        for (const row of rows.filter(row => row[0] === 'err' && row[1].startsWith('unb_'))) {
            assert.equal(Boolean(errors[row[1]]), row[3] === 'ERR', row[1]);
            assert.equal(s.trace, decode(row[4]), row[1] + ' partial');
        }
    } finally { owner.dispose(); }
    const full = scene(), current = full.storage;
    try {
        const checks = {
            dup_region: () => current.bindRegionLifecycle(() => {}, () => {}, () => {}),
            dup_rep: () => current.bindCarrierReplenishment(() => {}),
            dup_fenceAlly: () => current.bindFenceAlliances(() => 0), dup_dais: () => current.bindDaisFinish(() => {}),
            dup_player: () => current.bindPlayerRecords(full.records), dup_surfLife: () => current.bindSurfaceLifetimeRuntime(full.runtime),
        };
        // 등록 오류가 현재 장치와 수명을 교체하지 않는지도 각 실제 호출로 확인한다.
        for (const row of rows.filter(row => row[0] === 'err' && row[1].startsWith('dup_'))) assert.equal(Boolean(capture(checks[row[1]])), row[3] === 'ERR', row[1]);
    } finally { full.use?.release(); current.dispose(); }
});
