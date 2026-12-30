// 장기 기본 Regular의 운반 효과(Carrier 직접 6VT·클라우드 플로터·사제)를 실제 CPP 공개 Host와 대조한다. (2026-12-08 WB04-E1827)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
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

// 새 CPP 관측 파일만 읽고 기존 fixture는 덮어쓰지 않는다. 장면 구성은 asset-deletion.test.mjs와 같은 규약이며 E1820에서 복제했고 E1824~E1827이 같은 장면을 재사용한다.
const file = new URL('./fixtures/carrier-regular-cpp-20261208.tsv', import.meta.url);
const bytes = fs.readFileSync(file);
const metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json'), 'utf8'));
const rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
// '-'는 빈 문자열, 그 밖에는 16진수를 UTF-8로 푸는 함수이다.
const decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 시험에 쓰는 실제 게임 자산 표와 데이터베이스이다.
const real = realCaptureAssets();
// 자산 삭제를 시험할 GameAssets 객체이다.
const assets = new GameAssets(real.table, real.database);

// 비정렬 WORD/DWORD와 float 비트를 원문 폭으로 읽고 쓴다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
// float 값을 저장 비트 DWORD로 바꾸는 함수이다.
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
    // C++ 관측과 같은 Client 난수(CRT 1·게임 0x37)와 SP 저장소를 쓴다. SP 첫 초기화의 시각 재시드가 같은 게임 난수를 바꾸므로 소모 위치까지 맞춘다. (2026-12-08 WB04-E1825)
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
// 원문 CreateAsset(flags2)의 실제 초기화 뒤 현재 좌표/owner/extra를 쓴다(사제 보호막용).
function asset(storage, table, owner = 1, x = 100, y = 100, extra = 0) {
    const sid = storage.createAsset(typeFor(storage, table), 2);
    const raw = storage.pool.allocated(sid);
    raw[34] = owner; raw[40] = extra;
    put(raw, 14, bits(x)); put(raw, 18, bits(y));
    return sid;
}
// 지정 위치에 16비트 값을 낮은 바이트부터 쓰는 함수이다.
const put16 = (raw, at, value) => { raw[at] = value & 255; raw[at + 1] = (value >>> 8) & 255; };

// 슬롯 입력 문자열(`b11=2;d36=5`)을 CPP 관측과 같은 순서로 적용한다. b=BYTE, w=WORD, d=DWORD, a=현재 권한(boss),
// f=내용물 Form 추가(번호=종류 WORD, 값 하위16=조건 WORD·상위16=+12 WORD), e=표면(100,100)의 위험 칸 객체(번호=프레임, 값=TYPE), l=부모의 사제 목록 등록, g=사제 보호막 생성이다.
function applyPokes(s, parent, text) {
    if (text === '-') return;
    // ';'로 구분한 입력 항목마다 형식을 확인해 운반 시험 상태를 바꾼다.
    for (const entry of text.split(';')) {
        const match = /^([bwdafelg])(\d*)=(\d+)$/u.exec(entry);
        assert.ok(match, '입력 문법: ' + entry);
        const at = Number(match[2]), value = Number(match[3]);
        const raw = s.storage.pool.allocated(parent);
        if (match[1] === 'b') raw[at] = value & 255;
        else if (match[1] === 'w') put16(raw, at, value);
        else if (match[1] === 'd') put(raw, at, value);
        else if (match[1] === 'f') { // 가장 최근 종속이 머리가 되는 contained 사슬이다.
            const form = s.storage.pool.allocate(2), bytes = s.storage.pool.allocated(form);
            bytes.fill(0); bytes[10] = 6; bytes[11] = 4; put16(bytes, 12, value >>> 16); put16(bytes, 18, at); put16(bytes, 20, value & 0xffff);
            put16(bytes, 4, raw[6] | (raw[7] << 8)); put16(raw, 6, form);
        } else if (match[1] === 'e') { // 현재 표면 머리에 다리 genus의 위험 후보를 둔다.
            const surface = s.storage.pool.allocate(2), bytes = s.storage.pool.allocated(surface);
            bytes.fill(0); bytes[10] = value; put(bytes, 36, at); s.storage.types[value].flags2 |= 4; s.storage.hash.setCell(0, 100, 100, surface);
        } else if (match[1] === 'l') s.storage.sidLists.priests.append(parent);
        else if (match[1] === 'g') s.storage.hash.setBucket(1, 100, 100, asset(s.storage, 0x507770));
        else s.storage.authority.boss = value !== 0;
    }
}

// 실행 사건과 인접 사건(0~3)의 생존 Regular, 현재 슬롯, 뒤따르는 여섯 슬롯, 공통 깊이, 남은 SID, 같은 게임 난수의 다음 값을 CPP와 같은 문자열로 만든다.
function stateAll(s, parent, event) {
    const owner = s.storage, events = [event, ...[0, 1, 2, 3].filter(number => number !== event)];
    const parts = events.map(number => {
        let current = null, failure = '';
        try { current = owner.processes.host.findEvent(parent, number); } catch (error) { failure = error.message; } // 해제된 부모의 조회 실패도 첫 오류로 기록한다.
        if (failure) return `${number}=-1,${Buffer.from(failure).toString('hex')}|`;
        return `${number}=${current ? `1,${bits(current.payload)},${current.count},${doubleBits(current.time)}` : '0'}|`;
    });
    // 내용물/표면/새 표시 객체의 직접 관측이다.
    const next = [1, 2, 3, 4, 5, 6].map(step => `${Buffer.from(owner.pool.slot(parent + step)).toString('hex')}|`);
    return `${parts.join('')}${next.join('')}${owner.hash.cell(0, 100, 100)}|${Buffer.from(owner.pool.slot(parent)).toString('hex')}:${owner.baseDestroy.preDepth},${owner.baseDestroy.postDepth}:${owner.pool.freeCount}:${owner.processes.kernel.size}:${s.random.next(65536)}`;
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

// Carrier 큰 후단의 관측 대여다. mode: 0=미결합, 1=정상, 2=pin 없음, 3=pin이 빈 값, 4=본문 없음(pin만 있음).
function carrierRuntime(s, mode, hasPath) {
    const runtime = {};
    if (mode !== 4) {
        runtime.movementType = type => { s.trace += `mv:${type};`; return (type + 1000) >>> 0; };
        runtime.hasPath = (sid, type) => { s.trace += `hasPath:${sid}:${type};`; return hasPath; };
        runtime.escape = (sid, delay, event) => { s.trace += `esc:${sid}:${bits(delay)}:${event};`; };
        runtime.falling = (sid, count) => { s.trace += `fall:${sid}:${count};`; return 0.0625; };
        runtime.setOwner = (sid, owner) => { s.trace += `own:${sid}:${owner};`; };
    }
    if (mode === 1 || mode === 4) runtime.pin = () => ({});
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

// 사제 고유 후단의 관측 대여다. mode 의미는 carrierRuntime 과 같다.
function priestRuntime(s, mode) {
    const runtime = {};
    if (mode !== 4) runtime.unique = (sid, event, count, payload) => { s.trace += `uniq:${sid}:${event}:${count}:${bits(payload)};`; return Math.fround(payload + 2); };
    if (mode === 1 || mode === 4) runtime.pin = () => ({});
    if (mode === 3) runtime.pin = () => null;
    return runtime;
}

// 너겟의 NaN 좌표 로그는 MSVC `%6.f`(` -nan(ind)`)와 JS 표기가 달라 좌표 괄호만 같은 표식으로 맞춘다. 그 밖의 로그/장치 효과는 글자 그대로 비교한다. (2026-12-08 WB04-E1827)
const normalizeTrace = text => text.replace(/popped to\(.*?\)\. Set/gu, 'popped to(?). Set');
// 공통 후처리 미복원 오류의 공백 표기만 같은 문구로 본다(JS 공유 모듈은 공백 있음, CPP 는 공백 없음). 다른 오류는 글자 그대로 비교한다. (2026-12-08 WB04-E1827)
const normalizeError = text => text.replace(/^현재 ?가상 ?후처리 ?몸체 ?미복원$/u, '현재가상후처리몸체미복원');

test('CPP 운반 Regular fixture는 실제 SHA-256과 8개 VT를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.deepEqual([...new Set(rows.map(row => Number(row[1])))].sort((a, b) => a - b), [0x503d80, 0x503e50, 0x503f20, 0x503ff0, 0x504198, 0x5040c0, 0x50e568, 0x50f210].sort((a, b) => a - b));
});

// CPP1515의 실제 Carrier→Damageable 부모가 일반 payload 비트를 보존하고 선택된 피해 장치 누락만 거부해야 한다.
test('CPP1515 Native 클라우드의 일반 사건은 유한/NaN 비트를 보존하고 피해 사건은 실제 장치를 요구한다', () => {
    for (const value of [0x3e800000, 0x7fc12345]) { // 독립 CPP의 0.25와 NaN 고정 입력을 같은 실제 Host에 각각 전달한다.
        const s = scene('resourceFailure'), owner = s.storage;
        try {
            const parent = owner.pool.allocate(2), raw = owner.pool.allocated(parent);
            raw.fill(0); put(raw, 0, 0x504198); raw[10] = typeFor(owner, 0x504198); put(raw, 36, 17);
            const process = owner.processes.host.addRegular(parent, 2, valueOf(value));
            assert.ok(process); process.setInitialCount(17); s.trace = '';
            assert.equal(owner.borrowed, false); process.runFrame();
            assert.equal(bits(process.payload), value); assert.equal(new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true), 17);
            assert.equal(owner.borrowed, false); assert.equal(s.trace, '');
            const damage = owner.processes.host.addRegular(parent, owner.gameAux.damageRegularEvent, 0.25);
            assert.ok(damage); assert.throws(() => damage.runFrame(), { message: '장기Damageable의실제피해사건미연결' });
            assert.equal(new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true), 17); assert.equal(owner.borrowed, false);
        } finally { owner.dispose(); }
    }
});

// CPP 공개 Regular.RunFrame과 같은 입력으로 현재 VT별 장기 본문·장치·Host 재예약·첫 실패를 검증한다.
for (const row of rows) {
    test(`CPP 장기 운반 Regular ${row[0]}/${row[1]}/${row[3]}/${row[4]}/${row[5]}/${row[6]}`, () => {
        const mode = row[0], table = Number(row[1]), event = Number(row[3]);
        const [carrierMode, priestMode, pathFlag, settleFlag] = row[6].split('').map(Number);
        const s = scene('full'), owner = s.storage;
        try {
            // 행마다 새 장면에서 CPP 관측과 같은 순서로 현재 대여를 결합한다. 미결합/pin/본문 행은 해당 대여만 일부러 바꾼다.
            const carrier = carrierRuntime(s, carrierMode, pathFlag === 1);
            if (carrierMode !== 0) owner.bindCarrierRuntime(carrier);
            const priest = priestRuntime(s, priestMode);
            const carrierPins = observeRuntimePins(carrier), priestPins = observeRuntimePins(priest); // 실제 발급 핸들의 정상/누락 본문 반납도 같은 C++ 입력에서 검사한다.
            if (priestMode !== 0) owner.bindPriestRuntime(priest);
            const parent = owner.pool.allocate(2), raw = owner.pool.allocated(parent);
            raw.fill(0); put(raw, 0, table); raw[10] = typeFor(owner, table); put(raw, 14, bits(100)); put(raw, 18, bits(100)); // 기본 좌표(100,100)이며 입력이 덮어쓸 수 있다.
            owner.types[raw[10]].flags2 |= 0x404200;
            const process = owner.processes.host.addRegular(parent, event, valueOf(Number(row[2])));
            assert.ok(process);
            process.setInitialCount(Number(row[4]));
            applyPokes(s, parent, row[5]);
            s.trace = '';
            let error = capture(() => process.runFrame());
            if (settleFlag === 1) { // 첫 정기 뒤 게임 시각을 100 올리고 Kernel 을 한 번 실행해 내용물 타이머 만료를 관측한다.
                s.trace += 'settle;'; owner.processes.state.now += 100.0;
                error += '/' + capture(() => owner.processes.kernel.runFrame());
            }
            void carrier; void priest; // 약한 대여가 호출 동안 살아 있게 장면 끝까지 유지한다.
            carrierPins.assertReleased(); priestPins.assertReleased();
            assert.deepEqual([Boolean(error), normalizeTrace(s.trace), stateAll(s, parent, event)], [row[7] !== '-', normalizeTrace(decode(row[8])), row[9]], `${mode}: ${error}`);
            // 선택된 효과의 오류는 문구까지 같다(공통 후처리의 옛 공백 표기만 허용한다).
            if (error) assert.equal(normalizeError(error), normalizeError(decode(row[7])));
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 실제 사제602의 초기 회복 사건으로 발급 핸들의 정상·누락·본문/선택 getter 예외를 각각 재현한다.
for (const mode of ['normal', 'missing', 'throw', 'getter']) {
    test('사제602 Runtime pin은 ' + mode + ' 복귀에서 실제 핸들을 반납한다', () => {
        const s = scene('full'), owner = s.storage, failure = new Error('선택된 사제602 실패');
        // 실제 발급 수·반납 수·활성 수와 보유 중 선택 여부를 별도로 관측한다.
        let active = 0, issued = 0, returned = 0;
        const runtime = { pin: () => { active++; issued++; return createRuntimePin(s, () => { active--; returned++; }); } };
        if (mode === 'getter') Object.defineProperty(runtime, 'unique', { get() { assert.equal(active, 1); throw failure; } });
        else if (mode !== 'missing') runtime.unique = (...args) => {
            assert.equal(active, 1); assert.deepEqual(args, [parent, 602, 0, 8]);
            if (mode === 'throw') throw failure;
            return 8;
        };
        const parent = owner.pool.allocate(2), raw = owner.pool.allocated(parent);
        raw.fill(0); put(raw, 0, 0x50f210); raw[10] = typeFor(owner, 0x50f210); // 기존 C++ 정기 fixture와 같은 생존 부모다.
        try {
            owner.bindPriestRuntime(runtime);
            const process = owner.processes.host.addRegular(parent, 602, 8);
            if (mode === 'normal') process.runFrame();
            else if (mode === 'missing') assert.throws(() => process.runFrame(), /사제 고유 정기의 실제 본문 미연결/u);
            else assert.throws(() => process.runFrame(), error => error === failure);
            assert.equal(issued, 1); assert.equal(returned, 1); assert.equal(active, 0);
        } finally { s.use?.release(); owner.dispose(); }
    });
}
