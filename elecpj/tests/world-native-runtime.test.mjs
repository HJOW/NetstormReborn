// Native 현재 World 소비(c2c4a·c2c4b): 장기 대여 15종을 CPP 순서로 걸고 반납/재진입 뒤 수명을 대조한다. (2026-12-09 WB04-E1833)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { RawSurfaceWorld } from '../../webpj/www/core/raw-surface-world.js';
import { BridgeConnectState } from '../../webpj/www/core/raw-bridge-connect.js';

// CPP `RawSurfaceWorld.cpp` BindRuntime 328~342행의 실제 대여 순서다. 실행 순서 변경은 이 상수와 원문을 함께 고친다.
const NATIVE_BIND_ORDER = Object.freeze([
    'bindSurfaceLifetimeRuntime',
    'bindDependRuntime',
    'bindCarrierRuntime',
    'bindDudeRuntime',
    'bindResidenceRuntime',
    'bindFactoryRegularRuntime',
    'bindVortexRuntime',
    'bindAttackRuntime',
    'bindPlayerRegularRuntime',
    'bindPriestRuntime',
    'bindRitualRuntime',
    'bindDamageableRuntime',
    'bindBombRuntime',
    'bindContentRuntime',
    'bindGumpRuntime',
]);

// 시험에 쓰는 실제 게임 자산 표와 데이터베이스이다.
const real = realCaptureAssets();
// 자산 삭제를 시험할 GameAssets 객체이다.
const assets = new GameAssets(real.table, real.database);

// 타입 표와 프레임 코드로 RawSurfaceStorage를 만들며 native로 Native 장치 설치 여부를 고른다.
function makeStorage(native = true) {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 실제 자산의 타입마다 프레임 코드 표를 해당 블록 칸에 채운다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, real.shapes, { source: assets });
    if (native) {
        storage.bindTransmissionDevices({
            broadcast: () => {}, connected: () => false, send: () => {},
        });
    }
    return { storage, types, frames };
}

// 다리 연결의 타입 번호를 지정해 시험용 RawSurfaceWorld를 만든다.
function makeWorldParts(storage) {
    const links = new BridgeConnectState();
    Object.assign(links, { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(storage.types, storage.frames, real.shapes, links, 83, { storage });
    return world;
}

// 호출 이름과 인수 개수를 trace에 남기는 시험용 World hooks를 만든다.
function makeHooks(trace) {
    const fn = name => (...args) => { trace.push(`${name}:${args.length}`); };
    return {
        assets: { emit: () => {}, selected: () => 0 },
        destroy: () => false,
        regular: () => 0,
        transmit: { writeData: () => {}, transmit: () => {} },
        walkerFall: () => true,
        loadingDepth: () => {},
        bridgeEffect: () => {},
        dependencyNotice: fn('depend'),
        carrierRegular: { move: fn('carrierMove') },
        dude: { entrance: fn('dudeEntrance') },
        residence: { entrance: fn('resEntrance') },
        factoryRegular: { begin: fn('facBegin') },
        vortexRegular: { leave: fn('vortexLeave') },
        attacks: { beam: fn('beam') },
        playerRegular: { state: fn('tplState') },
        priestRegular: { progress: fn('priestProgress') },
        ritualRegular: { progress: fn('ritualProgress') },
        damageable: { hit: fn('dmgHit') },
        bombRegular: { notice: fn('bombNotice') },
        contentNotice: fn('contentNotice'),
        capturedContent: fn('captured'),
        gumpNotice: fn('gumpNotice'),
    };
}

// Native bind 메서드를 감싸 호출 순서를 기록하고, 되돌리는 함수를 돌려준다.
function spyBinds(storage, order) {
    const originals = new Map();
    // 결선 순서의 메서드마다 원본을 보관하고 호출을 기록하는 함수로 바꾼다.
    for (const name of NATIVE_BIND_ORDER) {
        const original = storage[name].bind(storage);
        originals.set(name, original);
        storage[name] = (...args) => { order.push(name); return original(...args); };
    }
    // 감쌌던 bind 메서드를 모두 원래 함수로 되돌린다.
    return () => { for (const [name, original] of originals) storage[name] = original; };
}

test('Native 현재 World는 장기 대여 15종을 CPP 순서로 건다', () => {
    const { storage } = makeStorage(true);
    try {
        const world = makeWorldParts(storage);
        try {
            const order = [];
            const restore = spyBinds(storage, order);
            try {
                world.bindRuntime(makeHooks([]));
            } finally { restore(); }
            assert.deepEqual(order, [...NATIVE_BIND_ORDER]);
        } finally { world.dispose(); }
    } finally { storage.dispose(); }
});

test('Native 현재 World의 두 번째 결선과 저장소 직접 중복 대여는 거부된다', () => {
    const { storage } = makeStorage(true);
    try {
        const world = makeWorldParts(storage);
        try {
            world.bindRuntime(makeHooks([]));
            assert.throws(() => world.bindRuntime(makeHooks([])), /초기 객체 생성 전/);
            // 15종 전체가 World 대여로 잡혀 있어 직접 대여가 모두 거부된다. (2026-12-09 WB04-E1834)
            const dummies = {
                bindSurfaceLifetimeRuntime: [{ fallWalker: () => true, bridgeEffect: () => {} }],
            };
            // 이미 대여 중인 bind를 다시 호출하면 거부되는지 메서드마다 확인한다.
            for (const name of NATIVE_BIND_ORDER) {
                assert.throws(() => storage[name](...(dummies[name] ?? [{}])), /대여/, name);
            }
        } finally { world.dispose(); }
    } finally { storage.dispose(); }
});

test('Native 현재 World pin 재진입과 반납 뒤 15종 전체가 풀린다', () => {
    const { storage } = makeStorage(true);
    try {
        const world = makeWorldParts(storage);
        const seen = new Map();
        const originals = new Map();
        // 결선 순서의 메서드마다 원본을 보관하고 호출을 기록하는 함수로 바꾼다.
        for (const name of NATIVE_BIND_ORDER) {
            const original = storage[name].bind(storage);
            originals.set(name, original);
            storage[name] = (...args) => { seen.set(name, args[0]); return original(...args); };
        }
        try {
            world.bindRuntime(makeHooks([]));
            const pinA = () => ({ tag: 'a' }), pinB = () => ({ tag: 'b' });
            world.bindRuntimePin(pinA);
            // 연결한 pin이 모든 런타임에 전달됐는지 확인한다.
            for (const runtime of seen.values()) assert.equal(runtime.pin, pinA);
            world.bindRuntimePin(null);
            // pin을 해제하면 모든 런타임의 pin이 null이 되는지 확인한다.
            for (const runtime of seen.values()) assert.equal(runtime.pin, null);
            world.bindRuntimePin(pinB);
            // 다시 연결한 pin이 모든 런타임에 반영됐는지 확인한다.
            for (const runtime of seen.values()) assert.equal(runtime.pin, pinB);
        } finally {
            // 감쌌던 저장소의 bind 메서드를 원래 함수로 되돌린다.
            for (const [name, original] of originals) storage[name] = original;
            world.dispose();
        }
        // 반납 뒤 15종 전체를 직접 다시 빌릴 수 있다(자기 대여만 풀렸음). (2026-12-09 WB04-E1834)
        const releases = [];
        try {
            releases.push(storage.bindSurfaceLifetimeRuntime({ fallWalker: () => true, bridgeEffect: () => {} }));
            // 첫 항목을 뺀 나머지 장치를 결선 순서대로 대여해 반납 객체를 모은다.
            for (const name of NATIVE_BIND_ORDER.slice(1)) releases.push(storage[name]({}));
        } finally {
            // 대여한 장치를 역순으로 반납한다.
            for (const use of releases.reverse()) use?.release?.();
        }
    } finally { storage.dispose(); }
});

test('Native 현재 World 반납 뒤 같은 저장소에 다시 결선할 수 있다', () => {
    const { storage } = makeStorage(true);
    try {
        const first = makeWorldParts(storage);
        try { first.bindRuntime(makeHooks([])); } finally { first.dispose(); }
        const second = makeWorldParts(storage);
        try {
            const order = [];
            const restore = spyBinds(storage, order);
            try { second.bindRuntime(makeHooks([])); } finally { restore(); }
            assert.deepEqual(order, [...NATIVE_BIND_ORDER]);
        } finally { second.dispose(); }
    } finally { storage.dispose(); }
});

test('Native 현재 World의 pin 전파는 15종 대여에 같은 callable을 건다', () => {
    const { storage } = makeStorage(true);
    try {
        const world = makeWorldParts(storage);
        const seen = new Map();
        const originals = new Map();
        // 결선 순서의 메서드마다 원본을 보관하고 호출을 기록하는 함수로 바꾼다.
        for (const name of NATIVE_BIND_ORDER) {
            const original = storage[name].bind(storage);
            originals.set(name, original);
            storage[name] = (...args) => { seen.set(name, args[0]); return original(...args); };
        }
        try {
            world.bindRuntime(makeHooks([]));
            assert.equal(seen.size, 15);
            // pin을 해제하면 모든 런타임의 pin이 null이 되는지 확인한다.
            for (const runtime of seen.values()) assert.equal(runtime.pin, null);
            const hold = {};
            const pin = () => hold;
            world.bindRuntimePin(pin);
            // 등록한 pin이 모든 런타임에 전달됐는지 확인한다.
            for (const runtime of seen.values()) assert.equal(runtime.pin, pin);
            world.bindRuntimePin(null);
            // pin을 해제하면 모든 런타임의 pin이 null이 되는지 확인한다.
            for (const runtime of seen.values()) assert.equal(runtime.pin, null);
        } finally {
            // 감쌌던 저장소의 bind 메서드를 원래 함수로 되돌린다.
            for (const [name, original] of originals) storage[name] = original;
            world.dispose();
        }
    } finally { storage.dispose(); }
});

test('typed 판본 현재 World는 장기 대여를 걸지 않고 typed 경로가 그대로다', () => {
    const { storage } = makeStorage(false);
    try {
        const world = makeWorldParts(storage);
        try {
            const order = [];
            const restore = spyBinds(storage, order);
            try { world.bindRuntime(makeHooks([])); } finally { restore(); }
            assert.deepEqual(order, []);
            assert.ok(world.core());
        } finally { world.dispose(); }
    } finally { storage.dispose(); }
});
