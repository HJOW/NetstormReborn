// 장기 기본 Regular의 Dude·Wind 2VT를 실제 CPP 공개 Host와 대조한다. (2026-12-08 WB04-E1829)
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
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';

const file = new URL('./fixtures/dude-wind-regular-cpp-20261208.tsv', import.meta.url);
const bytes = fs.readFileSync(file);
const metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json', import.meta.url), 'utf8'));
const rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
const decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
const real = realCaptureAssets();
const assets = new GameAssets(real.table, real.database);

const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
const put16 = (raw, at, value) => { raw[at] = value & 255; raw[at + 1] = (value >>> 8) & 255; };
const bits = value => {
    const view = new DataView(new ArrayBuffer(4));
    view.setFloat32(0, value, true);
    return view.getUint32(0, true);
};
const capture = work => { try { work(); return ''; } catch (error) { return error.message; } };

function scene(setup = 'full') {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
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

function typeFor(storage, table) {
    for (let number = 70; number < storage.types.length; number += 1) {
        let current;
        try { current = storage.factory.constructorVtable(storage.types[number]); } catch { continue; }
        if (current === table) return number;
    }
    throw new Error('관측 자산 VT 누락: ' + table);
}

function valueOf(value) {
    const view = new DataView(new ArrayBuffer(4));
    view.setUint32(0, value, true); return view.getFloat32(0, true);
}

function doubleBits(value) {
    const view = new DataView(new ArrayBuffer(8));
    view.setFloat64(0, value, true); return view.getBigUint64(0, true).toString();
}

function stateAll(s, parent, event) {
    const owner = s.storage, events = [event, ...[0, 1, 2, 3].filter(number => number !== event)];
    const parts = events.map(number => {
        let current = null, failure = '';
        try { current = owner.processes.host.findEvent(parent, number); } catch (error) { failure = error.message; }
        if (failure) return `${number}=-1,${Buffer.from(failure).toString('hex')}|`;
        return `${number}=${current ? `1,${bits(current.payload)},${current.count},${doubleBits(current.time)}` : '0'}|`;
    });
    return `${parts.join('')}${Buffer.from(owner.pool.slot(parent)).toString('hex')}:${owner.baseDestroy.preDepth},${owner.baseDestroy.postDepth}:${owner.pool.freeCount}:${owner.processes.kernel.size}:${s.random.next(65536)}:${owner.gameAux.dudeProviderIndex}:${owner.sidLists.providers.readCount()}:${owner.sidLists.residences.readCount()}`;
}

function applyPokes(s, parent, text, providers, residence) {
    if (text === '-') return;
    for (const entry of text.split(';')) {
        const match = /^([bwdasfpre])(\d*)=(\d+)$/u.exec(entry);
        assert.ok(match, '입력 문법: ' + entry);
        const kind = match[1], at = Number(match[2]), value = Number(match[3]);
        if (kind === 'b' || kind === 'w' || kind === 'd' || kind === 'a') {
            const raw = s.storage.pool.allocated(parent);
            if (kind === 'b') raw[at] = value & 255;
            else if (kind === 'w') put16(raw, at, value);
            else if (kind === 'd') put(raw, at, value);
            else s.storage.authority.boss = value !== 0;
            continue;
        }
        if (kind === 's') {
            s.storage.spots[at % 65536] = value & 255;
            continue;
        }
        if (kind === 'f') {
            const form = s.storage.pool.allocate(2), bytes = s.storage.pool.allocated(form);
            bytes.fill(0); bytes[10] = 6; bytes[11] = 4;
            put16(bytes, 18, at); put16(bytes, 4, s.storage.pool.slot(parent)[6] | (s.storage.pool.slot(parent)[7] << 8));
            const raw = s.storage.pool.allocated(parent);
            put16(raw, 6, form);
            continue;
        }
        if (kind === 'p') {
            const list = s.storage.sidLists.providers;
            for (let i = 0; i < 3; i += 1) list.entries[i] = providers[i] >>> 0;
            list.count = value > 3 ? 3 : value;
            s.storage.gameAux.dudeProviderIndex = at | 0;
            continue;
        }
        if (kind === 'r') {
            const list = s.storage.sidLists.residences;
            list.count = 0;
            if (value === 1 || value === 2) {
                const parentRaw = s.storage.pool.slot(parent);
                const owner = value === 1 ? parentRaw[34] : (parentRaw[34] === 1 ? 2 : 1);
                const rawRes = s.storage.pool.allocated(residence);
                rawRes.fill(0); rawRes[10] = 70;
                rawRes[34] = owner;
                put(rawRes, 14, bits(100)); put(rawRes, 18, bits(100));
                list.entries[0] = residence;
                list.count = 1;
            }
            continue;
        }
        if (kind === 'e') {
            for (let i = 0; i < value && i < 2; i += 1) {
                const victim = s.storage.pool.allocate(2), vraw = s.storage.pool.allocated(victim);
                vraw.fill(0);
                const vtype = typeFor(s.storage, 0x501ea0);
                vraw[10] = vtype;
                put(vraw, 0, 0x501ea0); put(vraw, 14, bits(100)); put(vraw, 18, bits(100));
                s.storage.types[vtype].flags2 &= ~0x120000;
                s.storage.popAsset(victim, 100, 100, 0);
            }
            continue;
        }
        throw new Error('입력 문법: ' + entry);
    }
}

function dudeRuntime(s, mode) {
    const runtime = {};
    if (mode !== 4) {
        runtime.movementType = type => { s.trace += `mt:${type};`; return (type + 1000) >>> 0; };
        runtime.entrance = target => { s.trace += `ent:${target};`; return { x: 51.25, y: 52.75 }; };
        runtime.move = (parent, point, quickly) => { s.trace += `mov:${parent}:${bits(point.x)}:${bits(point.y)}:${quickly ? 1 : 0};`; return true; };
    } else {
        runtime.movementType = type => { s.trace += `mt:${type};`; return (type + 1000) >>> 0; };
        runtime.entrance = target => { s.trace += `ent:${target};`; return { x: 51.25, y: 52.75 }; };
    }
    if (mode === 1 || mode === 4) runtime.pin = () => ({});
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

function attackRuntime(s, mode) {
    const runtime = {};
    if (mode !== 4) {
        runtime.mayTarget = (a, b) => { s.trace += `may:${a}:${b};`; return true; };
        runtime.damage = (target, amount, owner, source) => { s.trace += `dmg:${target}:${amount}:${owner}:${source};`; };
    } else {
        runtime.damage = (target, amount, owner, source) => { s.trace += `dmg:${target}:${amount}:${owner}:${source};`; };
    }
    runtime.beam = () => { s.trace += 'beam;'; };
    runtime.dissolve = () => { s.trace += 'dissolve;'; };
    if (mode === 1 || mode === 4) runtime.pin = () => ({});
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

test('CPP Dude·Wind Regular fixture는 실제 SHA-256과 2개 VT를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.deepEqual([...new Set(rows.map(row => Number(row[1])))].sort((a, b) => a - b), [0x508cc8, 0x50a050].sort((a, b) => a - b));
});

for (const row of rows) {
    test(`CPP 장기 Dude·Wind Regular ${row[0]}/${row[1]}/${row[3]}/${row[4]}/${row[2]}/${row[5]}/${row[6]}`, () => {
        const mode = row[0], table = Number(row[1]), event = Number(row[3]);
        const [dudeMode, attackMode, soundMode] = row[6].split('').map(Number);
        const s = scene('full'), owner = s.storage;
        try {
            const isDude = table === 0x508cc8;
            const dude = dudeRuntime(s, dudeMode);
            if (dudeMode !== 0) owner.bindDudeRuntime(dude);
            const attack = attackRuntime(s, attackMode);
            if (attackMode !== 0) owner.bindAttackRuntime(attack);
            if (soundMode !== 0) {
                const names = { lookup: name => 7 };
                owner.bindAttackSound(names, (x, y, token) => { s.trace += `snd:${Math.trunc(x)}:${Math.trunc(y)}:${token};`; });
            }
            let providers = [], residence = 0;
            if (isDude) {
                for (let i = 0; i < 3; i += 1) providers.push(owner.pool.allocate(2));
                residence = owner.pool.allocate(2);
                {
                    const rawRes = owner.pool.allocated(residence);
                    rawRes.fill(0); rawRes[10] = 70;
                }
                owner.spots[100 * 256 + 100] = 6;
            }
            const parent = owner.pool.allocate(2), raw = owner.pool.allocated(parent);
            raw.fill(0); put(raw, 0, table); raw[10] = typeFor(owner, table); put(raw, 14, bits(100)); put(raw, 18, bits(100));
            owner.types[raw[10]].flags2 |= 0x404200;
            const process = owner.processes.host.addRegular(parent, event, valueOf(Number(row[2])));
            assert.ok(process);
            process.setInitialCount(Number(row[4]));
            // Wind 관측은 CPP probe처럼 Regular 부착 뒤에 미사용 1SID를 확보해 free 개수와 Form SID를 맞춘다. (2026-12-08 WB04-E1829)
            let windDummy = 0;
            if (!isDude) windDummy = owner.pool.allocate(2);
            applyPokes(s, parent, row[5], providers, residence);
            s.trace = '';
            const error = capture(() => process.runFrame());
            void dude; void attack; void windDummy;
            assert.deepEqual([Boolean(error), s.trace, stateAll(s, parent, event)], [row[7] !== '-', decode(row[8]), row[9]], `${mode}: ${error}`);
            if (error) assert.equal(error, decode(row[7]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}
