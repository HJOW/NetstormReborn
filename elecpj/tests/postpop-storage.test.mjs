// 실제 CPP RawSurfaceStorage 장기 PostPop·BindSavedGame·Surface·Connections·Building·Frame·Owner·Pop·자원 분배를 대조한다. (2026-12-07 WB04-E1818)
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
import { GameRandom } from '../../webpj/www/core/random.js';

// PostPop 저장소 CPP 관측 파일 경로이며 환경 변수로 바꿀 수 있다.
const file = process.env.NETSTORM_POSTPOP_STORAGE_ORACLE || new URL('./fixtures/postpop-storage-cpp-20261207.tsv', import.meta.url);
// 기대값 파일의 원본 바이트이다.
const bytes = fs.readFileSync(file);
// 관측 파일의 검증 정보(행 수 등)를 담은 JSON 내용이다.
const metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_POSTPOP_STORAGE_METADATA || new URL(file.href + '.json'), 'utf8'));
// 관측 파일을 줄과 탭으로 나눈 행 목록이다.
const rows = bytes.toString('utf8').trimEnd().split('\n').map((line) => line.split('\t'));
// 관측 열의 16진 문자열을 UTF-8 글자로 되돌리며 '-'는 빈 문자열이다.
const decode = (value) => (value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8'));
// 시험에 쓰는 실제 게임 자산 표와 데이터베이스이다.
const real = realCaptureAssets();
// 자산 삭제를 시험할 GameAssets 객체이다.
const assets = new GameAssets(real.table, real.database);

// 타입 표와 프레임 코드, 주어진 원본 자산으로 RawSurfaceStorage를 만든다.
function makeStorage(source = assets) {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 실제 자산의 타입마다 프레임 코드 표를 해당 블록 칸에 채운다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    return new RawSurfaceStorage(types, frames, real.shapes, { source });
}

// 작업을 실행해 성공이면 빈 문자열, 실패면 그 오류 내용을 돌려준다.
const capture = (work) => {
    try {
        work();
        return '';
    } catch (error) {
        return error.message;
    }
};

// 객체 바이트의 지정 위치에 little endian DWORD를 쓴다.
const put32 = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
// 객체 바이트의 지정 위치에서 little endian WORD를 읽는다.
const read16 = (raw, at) => raw[at] | (raw[at + 1] << 8);
// 객체 바이트의 지정 위치에서 little endian DWORD를 부호 없이 읽는다.
const read32 = (raw, at) => (raw[at] | (raw[at + 1] << 8) | (raw[at + 2] << 16) | (raw[at + 3] << 24)) >>> 0;
// float32 값의 비트를 부호 없는 32비트 정수로 돌려준다.
const bits = (value) => {
    const view = new DataView(new ArrayBuffer(4));
    view.setFloat32(0, value, true);
    return view.getUint32(0, true);
};

// 풀에서 SID를 할당하고 vtable, 타입, 상태, 소유자, 좌표를 채운 객체를 만든다.
function allocObj(storage, vt, type, state, owner, x, y, extra = 0) {
    const sid = storage.pool.allocate();
    const raw = storage.pool.allocated(sid);
    put32(raw, 0, vt);
    raw[10] = type;
    raw[11] = state;
    raw[34] = owner;
    raw[40] = extra;
    put32(raw, 14, bits(x));
    put32(raw, 18, bits(y));
    return sid;
}

// kind에 따라 원본 자산 유무를 정하고 전역과 난수를 갖춘 시험 저장소 장면을 만든다.
function makeScene(kind) {
    const storage = makeStorage(kind === 'noSource' ? null : assets);
    const globals = new FortSerializationGlobals();
    const random = new GameRandom(0x13572468);
    const buriedRandom = new GameRandom(0x24681357);
    const s = {
        storage,
        globals,
        random,
        buriedRandom,
        trace: '',
        savedGame: { value: false },
        checking: 0,
        local: 1,
    };
    storage.bindChecking(() => s.checking);
    if (kind !== 'noNative') {
        storage.bindTransmissionDevices({
            broadcast: (packet) => { s.trace += `tx:${packet.length},${packet[0]};`; },
            connected: (target) => { s.trace += `conn:${target};`; return target === 1; },
            send: (target, packet) => { s.trace += `send:${target}:${packet.length};`; },
        });
    }
    storage.bindDisplayDevices({
        view: () => { s.trace += 'view;'; return { cameraX: 32, cameraY: 64, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }; },
        suppressed: () => false,
        invalidate: (rect, flags) => { s.trace += `inv:${rect.left},${rect.top},${rect.right},${rect.bottom}:${flags};`; },
        metaRefresh: (raw) => { s.trace += `meta:${raw[10]};`; },
    });
    storage.bindDisplayDiagnostics({ value: null }, (expression, fileName, line) => {
        s.trace += `assert:${expression}:${fileName}:${line};`;
    });
    storage.bindGraphTrace((level, text) => { s.trace += `log:${level}:${text};`; });
    if (kind !== 'noGlobals') storage.bindSerializationGlobals(globals);
    if (kind !== 'noPost') {
        storage.bindPostPopDevices({
            aiNotice: (player, sid, added) => { s.trace += `ai:${player}:${sid}:${Number(added)};`; },
            localOwner: () => { s.trace += `local:${s.local};`; return s.local; },
            recheckSelection: () => { s.trace += 'recheck;'; },
        });
    }
    storage.bindSavedGame(s.savedGame);
    if (kind !== 'noNative' && kind !== 'noResource') {
        storage.bindResourceDevices({
            random: () => { s.trace += 'rng;'; return random; },
            carrierCheck: (sid) => { s.trace += `cc:${sid};`; },
            geyserRegistration: (sid, op) => { s.trace += `gr:${sid}:${op};`; },
            damageableRegular: (sid, ev, cnt, payload) => { s.trace += `dr:${sid}:${ev}:${cnt};`; return payload; },
            startConstruction: (sid) => { s.trace += `sc:${sid};`; },
            destroy: (sid, flags) => { s.trace += `destroy:${sid}:${flags};`; return true; },
        });
        storage.bindBuriedResource(buriedRandom, (tier) => { s.trace += `choose:${tier};`; return 75; });
    }
    return s;
}

// 목록의 개수와 항목들을 쉼표로 이은 비교용 문자열을 만든다.
function listSummary(list) {
    const count = list.readCount();
    const items = list.items();
    const out = [count];
    // 읽을 수 있는 범위에서 목록 항목을 출력 배열에 옮긴다.
    for (let i = 0; i < count && i < items.length; i += 1) out.push(items[i]);
    return out.join(',');
}

// 부모 객체에 등록된 정기 처리의 사건, 횟수, 값을 문자열로 요약한다.
function regularSummary(storage, parent) {
    let out = '';
    const host = storage.processes.host;
    // 사건 번호마다 등록을 찾아 횟수와 payload 비트를 이어 붙인다.
    for (const ev of [0, 1, 2, 3, 5, 0x3a6]) {
        const reg = host.findEvent(parent, ev);
        if (reg) out += `${ev}:${reg.count}:${bits(reg.payload)};`;
    }
    return out;
}

test('CPP 장기 PostPop·BindSavedGame·Surface·Connections·Pop·Frame·Building·DefaultResourcePostPop 이식이 원문과 일치한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);

    // postpop 관측 행마다 해당 모드의 장면을 만들어 PostPop 결과를 대조한다.
    for (const [, mode, firstHex, eagerHex, sameStr, actionHex, traceHex, bookCol, countsCol, extraCol] of rows.filter((r) => r[0] === 'postpop')) {
        const s = makeScene(mode === 'pp_noSource' ? 'noSource' : mode === 'pp_postBeforeBind' ? 'noPost' : 'normal');
        const owner = s.storage;
        try {
            Object.assign(owner.types[100], { flags1: 0x10000010, flags2: 0x4200, cost: -555, footX: 1, footY: 1 });
            owner.postPopState.pendingPlacement = true;
            const sid = allocObj(owner, 0x501dd0, 100, 4, 1, 20, 21);
            s.trace = '';
            let pp = null;
            const firstErr = capture(() => { pp = owner.postPop; });
            const eager = s.trace;
            s.trace = '';
            let actionErr = '';
            let extra = '';
            if (mode === 'pp_postBeforeBind') {
                actionErr = capture(() => {
                    owner.bindPostPopDevices({
                        aiNotice: (p, id, added) => { s.trace += `late_ai:${p},${id},${Number(added)};`; },
                        localOwner: () => 1,
                        recheckSelection: () => { s.trace += 'late_recheck;'; },
                    });
                });
            } else if (mode === 'pp_borrowedBeforeBind') {
                const s2 = makeScene('noPost');
                let lease2 = null;
                try {
                    lease2 = s2.storage.acquirePrepared();
                    actionErr = capture(() => {
                        s2.storage.bindPostPopDevices({ aiNotice: () => {}, localOwner: () => 1, recheckSelection: () => {} });
                    });
                } finally {
                    lease2?.release();
                    s2.storage.dispose();
                }
            } else if (mode === 'pp_rebind') {
                owner.bindPostPopDevices({
                    aiNotice: (p, id, added) => { s.trace += `ai2:${p}:${id}:${Number(added)};`; },
                    localOwner: () => { s.trace += 'local2;'; return 2; },
                    recheckSelection: () => { s.trace += 'recheck2;'; },
                });
                actionErr = capture(() => {
                    owner.postPop.activationDepth.value = 1;
                    owner.postPop.postPopVirtual(sid, 1);
                });
            } else if (mode === 'pp_freshVsPrepared') {
                owner.postPop.activationDepth.value = 1;
                owner.postPop.postPopVirtual(sid, 1);
                s.savedGame.value = true;
                owner.acquirePrepared().release();
                const savedAfterPrep = Number(owner.surface.surfaceLetter(0, 0) === 0 && owner.islandPostPopState.savedGame());
                const sameAfterPrep = Number(owner.postPop === pp);
                owner.acquire().release();
                const savedAfterFresh = Number(owner.islandPostPopState.savedGame());
                const graphsAfterFresh = Number(owner.postPopState.graphsEnabled);
                const suppAfterFresh = Number(owner.postPopState.readSuppressed());
                owner.ownerMode.challenge = true;
                const suppChallengeAfterFresh = Number(owner.postPopState.readSuppressed());
                extra = [savedAfterPrep, sameAfterPrep, savedAfterFresh, graphsAfterFresh, suppAfterFresh, suppChallengeAfterFresh].join(',');
            } else {
                actionErr = capture(() => {
                    owner.postPop.activationDepth.value = 1;
                    owner.postPop.postPopVirtual(sid, 1);
                });
            }
            const same = Number(Boolean(pp && pp === owner.postPop));
            assert.deepEqual(
                [
                    firstErr,
                    eager,
                    same,
                    actionErr,
                    s.trace,
                    `${owner.postPopState.totalCost},${owner.postPopState.depth},${listSummary(owner.sidLists.providers)}|${listSummary(owner.sidLists.factories)}`,
                    `${owner.postPopState.localCounts()[100]},${owner.postPopState.globalCounts()[100]},${owner.postPopState.productionDirty}`,
                    extra,
                ],
                [decode(firstHex), decode(eagerHex), Number(sameStr), decode(actionHex), decode(traceHex), bookCol, countsCol, extraCol],
                mode,
            );
        } finally {
            owner.dispose();
        }
    }

    // surface 관측 행마다 새 장면을 만들어 표면 처리 결과를 대조한다.
    for (const [, mode, errHex, traceHex, extraCol] of rows.filter((r) => r[0] === 'surface')) {
        const s = makeScene('normal');
        const owner = s.storage;
        try {
            owner.ownerMode.battle = true;
            let extra = '';
            let err = '';
            s.trace = '';
            if (mode === 'surf_H_false' || mode === 'surf_H_true') {
                s.globals.loadingDepth = 0;
                owner.islandPostPopState.sharedLoadingDepth = { get value() { return owner.loadingDepth; } };
                s.savedGame.value = mode === 'surf_H_true';
                const hFrame = owner.codes[157].findIndex((c) => c.side === 0x48);
                let centerSurf = 0;
                // x 좌표 18~20을 돌며 3×3 칸에 지형 객체를 놓는다.
                for (let cx = 18; cx <= 20; cx += 1) {
                    // y 좌표 18~20의 칸마다 지형 객체를 만들어 해시에 등록한다.
                    for (let cy = 18; cy <= 20; cy += 1) {
                        const cellSid = allocObj(owner, 0x506f08, 157, 4, (cx === 18 && cy === 18) ? 3 : 0, cx, cy);
                        put32(owner.pool.allocated(cellSid), 36, hFrame >= 0 ? hFrame : 0);
                        owner.hash.view(0)[cy * 256 + cx] = cellSid;
                        if (cx === 20 && cy === 20) centerSurf = cellSid;
                    }
                }
                const isl = allocObj(owner, 0x506d98, 94, 4, 0, 20, 20);
                const stg = allocObj(owner, 0x501dd0, 95, 4, 0, 20, 20);
                owner.popAsset(isl, 20, 20, 0);
                owner.popAsset(stg, 20, 20, 0);
                s.trace = '';
                err = capture(() => {
                    owner.postPop.activationDepth.value = 1;
                    owner.postPop.postPopVirtual(centerSurf, 1);
                });
                extra = `${owner.pool.slot(centerSurf)[34]},${owner.pool.slot(isl)[34]},${owner.pool.slot(stg)[34]},${owner.pool.freeCount}`;
            } else if (mode === 'surf_bridge_connect') {
                const isl = allocObj(owner, 0x506d98, 94, 4, 0, 20, 20);
                const stg = allocObj(owner, 0x501dd0, 95, 4, 0, 20, 20);
                const brg = allocObj(owner, 0x5034c8, 82, 4, 2, 21, 20);
                owner.popAsset(isl, 20, 20, 0);
                owner.popAsset(stg, 20, 20, 0);
                owner.popAsset(brg, 21, 20, 0);
                s.trace = '';
                err = capture(() => {
                    owner.postPop.activationDepth.value = 1;
                    owner.postPop.postPopVirtual(brg, 1);
                });
                extra = `${owner.pool.slot(isl)[34]},${read32(owner.pool.slot(isl), 36)},${read32(owner.pool.slot(stg), 36)},${owner.pool.slot(brg)[40]},${owner.pool.freeCount}`;
            } else if (mode === 'frame_currentTypes') {
                const sid = allocObj(owner, 0x501dd0, 100, 4, 1, 20, 21);
                owner.popAsset(sid, 20, 21, 0);
                owner.frame.storeLevel(sid);
                const beforeLevel = owner.pool.slot(sid)[0x21];
                owner.types[100].flags2 |= 2;
                const afterLevel = owner.frame.storeLevel(sid);
                owner.frame.set(sid, 1, 0);
                extra = `${beforeLevel},${afterLevel},${read32(owner.pool.slot(sid), 36)}`;
            } else if (mode === 'building_islandType') {
                const surf = allocObj(owner, 0x506f08, 97, 4, 1, 10, 10);
                owner.hash.view(0)[10 * 256 + 10] = surf;
                const firstHas = Number(owner.building.hasIsland(10, 10));
                owner.gameAux.terrainType = 98;
                const afterChange = Number(owner.building.hasIsland(10, 10));
                const surf2 = allocObj(owner, 0x506f08, 98, 4, 1, 12, 12);
                owner.hash.view(0)[12 * 256 + 12] = surf2;
                const matchNew = Number(owner.building.hasIsland(12, 12));
                extra = `${firstHas},${afterChange},${matchNew}`;
            } else if (mode === 'pop_transmit') {
                const sid = allocObj(owner, 0x501dd0, 100, 4, 1, 22, 22);
                owner.authority.server = true;
                const res = owner.popAsset(sid, 22, 22, 0);
                extra = `${res},${Number(owner.hash.cell(0, 22, 22) === sid)}`;
            }
            assert.deepEqual([err, s.trace, extra], [decode(errHex), decode(traceHex), extraCol], mode);
        } finally {
            owner.dispose();
        }
    }

    const specs = {
        res_carrier: [0x503d80, 100, 0, 1, false, 'normal'],
        res_carrier_noGlobals: [0x503d80, 100, 1, 0, true, 'noGlobals'],
        res_damageable: [0x50a820, 100, 1, 0, true, 'normal'],
        res_bomb_gravity: [0x502c38, 174, 1, 0, true, 'normal'],
        res_bomb_heal: [0x502cf0, 175, 1, 0, true, 'normal'],
        res_forcefield: [0x507770, 167, 1, 0, true, 'normal'],
        res_nugget: [0x50dc30, 154, 1, 0, true, 'normal'],
        res_dude: [0x508cc8, 70, 1, 0, true, 'normal'],
        res_buried: [0x50a748, 161, 1, 0, true, 'normal'],
        res_buried_noGlobals: [0x50a748, 161, 1, 0, true, 'noGlobals'],
        res_ice_growing: [0x50e888, 150, 1, 0, true, 'normal'],
        res_factory: [0x509148, 85, 1, 0, true, 'normal'],
        res_geyser: [0x50da88, 122, 1, 0, true, 'normal'],
        res_generator: [0x501ea0, 100, 1, 0, true, 'normal'],
        res_decoration: [0x50b570, 101, 1, 0, true, 'normal'],
        res_residence_repop: [0x50f540, 89, 0, 0, true, 'normal'],
        res_residence_first_unwired: [0x50f540, 89, 1, 0, true, 'normal'],
    };

    // resource 관측 행마다 사례 설정으로 장면을 만들어 자원 분배 결과를 대조한다.
    for (const [, name, errHex, traceHex, summaryCol] of rows.filter((r) => r[0] === 'resource')) {
        const [vt, type, flags, loading, boss, sceneKind] = specs[name];
        const s = makeScene(sceneKind);
        const owner = s.storage;
        try {
            s.globals.loadingDepth = loading;
            owner.authority.boss = boss;
            if (name === 'res_carrier') {
                const surf = allocObj(owner, 0x506f08, 157, 4, 0, 20, 20);
                owner.hash.view(0)[20 * 256 + 20] = surf;
            }
            if (name === 'res_geyser') owner.types[122].cost = 42.75;
            const sid = allocObj(owner, vt, type, 4, 1, 20, 20);
            s.trace = '';
            const err = capture(() => {
                owner.postPop.activationDepth.value = 1;
                owner.postPop.postPopVirtual(sid, flags);
            });
            const actual = `${owner.postPopState.totalCost},${owner.postPopState.depth},${read16(owner.pool.slot(sid), 12)},${read32(owner.pool.slot(sid), 36)},${regularSummary(owner, sid)}|${listSummary(owner.sidLists.dudes)}|${listSummary(owner.sidLists.geysers)}`;
            assert.deepEqual([err, s.trace, actual], [decode(errHex), decode(traceHex), summaryCol], name);
        } finally {
            owner.dispose();
        }
    }
});

test('장기 PostPop 최초 비용 지연 검증과 실제 자원 Client 장치 계약을 보존한다', () => {
    const partial = new GameAssets({ definitions: new Array(116).fill(null) }, real.database);
    const owner = makeStorage(partial);
    try {
        owner.bindPostPopDevices({ aiNotice: () => {}, localOwner: () => 1, recheckSelection: () => {} });
        const pp = owner.postPop;
        assert.throws(() => pp.totalCost(100), /실제 최초 TYPE 정의 미연결/);
        assert.throws(() => pp.totalCost(100), /실제 최초 TYPE 정의 미연결/);
    } finally {
        owner.dispose();
    }

    const s = makeScene('noNative');
    const o2 = s.storage;
    try {
        assert.throws(() => o2.bindResourceDevices({}), /장기자원PostPop의실제최초Client장치계약/);
        assert.throws(() => o2.bindBuriedResource(s.buriedRandom, () => 75), /실제 최초 난수\/보상 owner 필요/);
        assert.throws(() => o2.bindSavedGame(null), /\{ value \} owner/);
        assert.throws(() => o2.destroyAsset(5, 0), /현재 가상 삭제 장치 미연결/);

        o2.bindTransmissionDevices({ broadcast: () => {}, connected: () => true, send: () => {} });
        assert.throws(() => o2.bindResourceDevices({ random: () => s.random }), /장기자원PostPop의실제최초Client장치계약/);
        const okDevices = {
            random: () => s.random,
            carrierCheck: () => {},
            geyserRegistration: () => {},
            damageableRegular: () => 0,
            startConstruction: () => {},
            destroy: () => true,
        };
        o2.bindResourceDevices(okDevices);
        assert.throws(() => o2.bindResourceDevices(okDevices), /장기자원PostPop의실제최초Client장치계약/);

        const balloonSid = allocObj(o2, 0x5040c0, 100, 4, 1, 20, 20);
        const fenceSid = allocObj(o2, 0x509470, 136, 4, 1, 20, 20);
        const vortexSid = allocObj(o2, 0x5196f0, 100, 4, 1, 20, 20);
        o2.postPop.activationDepth.value = 1;
        // 벌룬 본문은 E1819에서 연결됐으며 실제 Damageable 장치 누락만 선택 위치에서 거부한다.
        assert.throws(() => o2.postPop.postPopVirtual(balloonSid, 1), /장기 벌룬 수명의 실제 Client 장치 미연결/);
        o2.postPop.activationDepth.value = 1;
        // 펜스 본문도 연결됐으며 이 장면은 추가 Client 효과를 선택하지 않고 정상 완료한다.
        assert.doesNotThrow(() => o2.postPop.postPopVirtual(fenceSid, 1));
        assert.throws(() => o2.setAssetOwner(vortexSid, 2), /장기 신전의 실제 가상 소유자 미결합/);
    } finally {
        o2.dispose();
    }
});
