// CPP1515의 PATCH 룬 생성·공간 등록·건설 완료·304 예약을 실제 부품으로 연결한다.
// TYPE/SHP·초기 Dais/Altar 위치와 외부 음향 확보만 명시 입력이며 결과·전송·Form은 제품이 만든다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { put, get, floatToBits } from './raw-support.mjs';
import { realPlayerAssets } from './player-scene-support.mjs';
import { SidPool } from '../www/core/sid-pool.js';
import { SquidHash } from '../www/core/squid-hash.js';
import { SquidPop, RAW_POP_RESULT } from '../www/core/squid-pop.js';
import { SquidUnpop } from '../www/core/squid-unpop.js';
import { SquidPostPop } from '../www/core/squid-postpop.js';
import { SquidPostPopState } from '../www/core/squid-postpop-state.js';
import { SquidDisplay } from '../www/core/squid-display.js';
import { SquidFactory } from '../www/core/squid-factory.js';
import { SquidOwner, SquidOwnerMode } from '../www/core/squid-owner.js';
import { RawSquidDestroy } from '../www/core/squid-destroy.js';
import { Kernel } from '../www/core/kernel.js';
import { SquidProcessHost, SquidProcessState } from '../www/core/squid-process.js';
import { GameRandom } from '../www/core/random.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
import { SquidReward, SquidRewardState } from '../www/core/squid-reward.js';
import { ContainedFinderState } from '../www/core/raw-contained-finder.js';
import { RawCarrierPreDestroy } from '../www/core/raw-carrier-pre-destroy.js';
import { ConstructionProcess, ConstructionProcessState, RawConstructionProcess, makeConstructionProcessHooks } from '../www/core/raw-construction-process.js';
import { RawRunePostPop, RunePostPopState, RUNE_VTABLE, makeRunePostPopHooks } from '../www/core/raw-rune-post-pop.js';

// 외부 음향·삭제·밀어내기의 선택되지 않는 경계에 도달하면 즉시 실패시킨다.
const forbidden = () => assert.fail('이 룬 입력에서 선택되지 않는 효과');

test('CPP1515 룬 통합: 실제 생성→Pop→건설 Form 완료→Unpop/Repop→304 예약과 PATCH 전송 두 건이 연결된다', () => {
    // 실제 188개 생성자 메타데이터를 유지하고 세 자산의 명시 HP/크기/분류만 바꾼다.
    const types = realPlayerAssets().types.map((record) => ({ ...record }));
    // 룬 타입 164·165·166 의 크기·분류·HP 를 시험 값으로 바꾼다.
    for (const type of [164, 165, 166]) {
        Object.assign(types[type], { footX: 1, footY: 1, flags1: 16, flags2: 0, maxHitPoints: 200 });
    }
    // 하나의 서버 풀·공간·표시·장부를 모든 실제 부품이 공유한다.
    const pool = new SidPool(24000, { server: true });
    const hash = new SquidHash();
    const spots = new Uint8Array(65536);
    const shapes = types.map(() => ({ frameCount: 0, loaded: false, frames: [] }));
    shapes[166] = { loaded: true, frameCount: 6, frames: Array.from({ length: 6 }, () => ({ width: 16, height: 11, hotspotX: 0, hotspotY: 0, cellWidth: 1, cellHeight: 1 })) };
    // 표시 무효화 횟수와 실제 전송의 순서만 관찰하며 성공값을 주입하지 않는다.
    let dirty = 0;
    const display = new SquidDisplay(types, shapes, { suppressed: () => false, invalidate: () => { dirty += 1; } }, { cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 4096, bottom: 4096 } });
    const book = new SquidPostPopState();
    book.localOwner = 1;
    const base = new SquidPostPop(pool, types, book);
    const pop = new SquidPop(pool, hash, spots, { display, postPop: base });
    const unpop = new SquidUnpop(pool, hash, spots, display);
    const destroy = new RawSquidDestroy(pool, unpop, types);
    const kernel = new Kernel(32);
    const clock = new SquidProcessState();
    clock.now = 2;
    const host = new SquidProcessHost(pool, types, kernel, destroy, clock);
    const factory = new SquidFactory(pool, types);
    const owner = new SquidOwner(pool, types, book, new SquidOwnerMode());
    const transmissions = [];
    pop.bindTransmission((sid, flags) => transmissions.push([sid, flags]));
    // 기존 Dais와 Altar만 finder의 공간 입력이며 Rune은 아래에서 실제 Pop을 거친다.
    const dais = factory.create(165, 2);
    const altar = factory.create(164, 2);
    const rune = factory.create(166, 0);
    owner.set(dais, 1);
    owner.set(rune, 1);
    put(pool.allocated(altar), 12, 1, 2);
    put(pool.allocated(rune), 26, 0);
    pool.allocated(rune)[40] |= 1;
    // 다이스와 제단 슬롯을 지정 좌표의 정상 상태로 만들고 해시에 등록한다.
    for (const sid of [dais, altar]) {
        const raw = pool.allocated(sid);
        raw[11] = 0;
        put(raw, 14, floatToBits(40.75));
        put(raw, 18, floatToBits(41.25));
        put(raw, 4, hash.bucket(1, 40.75, 41.25), 2);
        hash.setBucket(1, 40.75, 41.25, sid);
    }
    // 실제 HP 조회와 내용물 finder를 사용하며 저장소는 기존 공개 생성 API로만 준비한다.
    const reward = new SquidReward(pool, types, book, new SquidRewardState(), new ScrambledSpStore(new GameRandom(), () => 1));
    const contained = new RawCarrierPreDestroy(pool, new ContainedFinderState(), { validateDamageable: forbidden, damageablePre: forbidden, dependentFound: forbidden });
    const state = new ConstructionProcessState();
    state.now = 2;
    state.quickBuild = true;
    // 외부 음향 호출과 실제 공간 갱신의 횟수이다.
    let begun = 0, refreshes = 0, completedSounds = 0, spatial = 0;
    const hooks = {
        // 확보·소리는 명시 외부 입력이고 실제 건설 시작/완료의 인자를 검사한다.
        reserve: () => true,
        effect: (sid, instant) => { assert.equal(sid, rune); assert.equal(instant, false); begun += 1; },
        loadSound: (name) => { assert.equal(name, 'jimBuild.wav'); return 77; },
        reserveSound: () => false,
        attachSound: forbidden,
        refresh: () => { refreshes += 1; },
        updateDisplay: (sid) => { assert.equal(sid, rune); display.update(pool.slot(sid), 0); },
        removeContained: (sid, kind) => { assert.equal(sid, rune); assert.equal(kind, 47); assert.equal(contained.findContained(sid, 0, kind, 0), 0); },
        playAt: (x, y, name, flags) => { assert.deepEqual([x, y, name, flags], [40.75, 41.25, 'buildDone.wav', 0]); completedSounds += 1; },
        readySound: (type) => { assert.equal(type, 166); return 0; },
        play: forbidden,
        // 실제 Unpop/Pop 몸체가 슬롯·해시·장부와 전송을 갱신한다.
        unpop: (sid, flags) => { assert.deepEqual([sid, flags], [rune, 0]); unpop.unpop(sid, types[166], flags); spatial += 1; },
        repop: (sid, flags) => { assert.deepEqual([sid, flags], [rune, 9]); assert.equal(pop.pop(sid, types[166], 1, 1, 40.75, 41.25, flags), RAW_POP_RESULT.registered); spatial += 1; },
        push: forbidden,
    };
    const construction = new RawConstructionProcess(pool, types, state, makeConstructionProcessHooks(pool, reward, null, hooks), host);
    const runePost = new RawRunePostPop(pool, hash, types, new RunePostPopState(), base, makeRunePostPopHooks(pool, host, construction, { reserveRegular: () => true }));
    base.setBody('rune', runePost);
    assert.equal(get(pool.slot(rune), 0), RUNE_VTABLE);
    assert.equal(SquidPop.supports(RUNE_VTABLE, 0), false);
    assert.equal(pop.pop(rune, types[166], 1, 1, 40.75, 41.25, 0), RAW_POP_RESULT.registered);
    assert.equal(begun, 1);
    assert.equal(kernel.size, 1);
    assert.equal(host.findEvent(rune, 0x304), null);
    // 현재 Rune의 실제 Form을 통해 Host가 소유한 건설 프로세스를 조회한다.
    const process = host.fromForm(get(pool.slot(rune), 6, 2));
    assert.ok(process instanceof ConstructionProcess);
    assert.deepEqual([process.fields.start, process.fields.end], [2, 9]);
    process.runFrame();
    assert.equal(get(pool.slot(rune), 26), 200);
    assert.equal(pool.slot(rune)[40] & 1, 0);
    assert.deepEqual([spatial, refreshes, completedSounds, book.depth, book.globalCounts()[166]], [2, 2, 1, 0, 1]);
    assert.ok(dirty > 0);
    // 건설 완료가 생성한 실제 Regular의 값과 등록 수를 독립 CPP 기대값으로 확인한다.
    const pending = host.findEvent(rune, 0x304);
    assert.ok(pending);
    assert.deepEqual([pending.payload, pending.time, pending.count, kernel.size], [Math.fround(0.01), 2, 0, 1]);
    assert.deepEqual(transmissions, [[rune, 10], [rune, 9]]);
    kernel.clear();
});
