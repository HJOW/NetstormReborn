// 실제 LAN 복구 캡슐의 고정 원문/합의 seed/입장 정책/로컬 오류 수명을 검사한다... (오타 수정됨: 복구 캡슐 고정 바이트/검증을 검사한다. 소켓/VM/RNG를 실행하지 않는다. (2026-12-09 WB04-E1860)
import test from 'node:test';
import assert from 'node:assert/strict';
import { encodeLanRecoveryCapsule, decodeLanRecoveryCapsule, LAN_RECOVERY_CAPSULE_MAX_BYTES } from '../src/network/mod-lan-recovery-capsule.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { encodeModLanConfig, modLanSha256 } from '../src/network/mod-lan-config.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';

// 검증된 단일 패키지의 고정 스냅샷을 만든다. (E1848 방식과 같은 manifest/정규화 쌍)
function frozen(names = ['a']) {
    const packages = names.map((id, index) => {
        const manifest = { id, version: `1.0.${index}`, apiVersion: MOD_API_VERSION };
        const normalized = JSON.stringify({ manifest });
        return { succeeded: true, package: JSON.parse(normalized), normalized };
    });
    return freezeModLanSnapshot(packages, { api: 'trusted-api', math: 'trusted-math' });
}
// 고정 스냅샷의 검증기를 그대로 쓰는 동기 재검증기다.
function validator(fixed) {
    const table = new Map(fixed.packages.map((entry) => [entry.package.manifest.id, entry.normalized]));
    return (normalized) => {
        const value = JSON.parse(normalized);
        const id = value?.manifest?.id;
        if (!table.has(id) || table.get(id) !== normalized) return { succeeded: false };
        return { succeeded: true, package: value, normalized };
    };
}
// 패키지 검증에 넘기는 신뢰된 API와 수학 구현의 시험용 식별 값이다.
const TRUSTED = { api: 'trusted-api', math: 'trusted-math' };

test('생성 계약: 식별·경로·고정 구성·seed·오류를 검증하고 위조 구성을 거부한다', () => {
    const fixed = frozen();
    assert.throws(() => encodeLanRecoveryCapsule(null), /복구/);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([]), frozen: fixed, battleId: 1 }), /복구/);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: null, battleId: 1 }), /복구/);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 0 }), /복구/);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 1, seed: 0x100000000 }), /범위/);
    const empty = freezeModLanSnapshot([], {});
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: empty, battleId: 1, seed: 7 }), /빈 복구/);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 1, faultedIds: ['ghost'] }), /알 수 없는/);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 1, faultedIds: ['a', 'a'] }), /과다/);
    const tampered = structuredClone(fixed); tampered.config.sha256 = 'f'.repeat(64);
    assert.throws(() => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: tampered, battleId: 1 }), /digest|고정 구성/);
});

test('고정 바이트: magic·버전·전투 ID·seed·경로·구성·패키지·오류 순서와 digest를 확인한다', () => {
    const fixed = frozen(['b', 'a']);
    const capsule = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[9, 80], [3, 81]]), frozen: fixed, battleId: 42, seed: 999, faultedIds: ['b'] });
    assert.deepEqual([...capsule.subarray(0, 8)], [78, 83, 76, 67, 65, 80, 48, 49]);
    const view = new DataView(capsule.buffer, capsule.byteOffset, capsule.byteLength);
    assert.equal(view.getUint32(8, true), 1);
    assert.equal(view.getUint32(12, true), 42);
    assert.equal(view.getUint32(16, true), 1);
    assert.equal(view.getUint32(20, true), 999);
    assert.equal(view.getUint32(24, true), 2);
    assert.equal(view.getUint32(28, true), 3); assert.equal(view.getUint32(32, true), 81);
    assert.equal(view.getUint32(36, true), 9); assert.equal(view.getUint32(40, true), 80);
    const wire = encodeModLanConfig(fixed.config);
    assert.equal(view.getUint32(44, true), wire.length);
    assert.deepEqual([...capsule.subarray(48, 48 + wire.length)], [...wire]);
    // digest는 본문의 SHA256이다.
    const body = capsule.subarray(0, capsule.length - 32), hex = modLanSha256(body);
    // 캡슐 끝 32바이트가 본문의 SHA256과 같은지 바이트 단위로 확인한다.
    for (let index = 0; index < 32; index += 1) assert.equal(capsule[capsule.length - 32 + index], parseInt(hex.slice(index * 2, index * 2 + 2), 16));
    // 같은 입력을 두 번 고정하면 같은 바이트다.
    assert.deepEqual(encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[9, 80], [3, 81]]), frozen: fixed, battleId: 42, seed: 999, faultedIds: ['b'] }), capsule);
});

test('왕복: 빈 구성·단일·다중·오류 포함 캡슐이 같은 값으로 돌아온다', () => {
    const empty = freezeModLanSnapshot([], {});
    const emptyBack = decodeLanRecoveryCapsule(encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: empty, battleId: 7 }));
    assert.equal(emptyBack.battleId, 7); assert.equal(emptyBack.seed, 0); assert.deepEqual(emptyBack.faultedIds, []);
    assert.deepEqual([...emptyBack.routes.entries()].map((entry) => [entry.subscriber, entry.port]), [[1, 2]]);
    assert.equal(emptyBack.frozen.config.sha256, empty.config.sha256);
    const fixed = frozen(['b', 'a', 'c']);
    const capsule = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[5, 50]]), frozen: fixed, battleId: 43, seed: 1, faultedIds: ['c', 'a'] });
    const back = decodeLanRecoveryCapsule(capsule, { validatePackage: validator(fixed), trusted: TRUSTED });
    assert.equal(back.battleId, 43); assert.equal(back.seed, 1); assert.deepEqual(back.faultedIds, ['a', 'c']);
    assert.deepEqual(back.frozen.packages.map((entry) => entry.package.manifest.id), ['a', 'b', 'c']);
    assert.equal(back.frozen.config.sha256, fixed.config.sha256);
    assert.deepEqual([...back.routes.entries()].map((entry) => [entry.subscriber, entry.port]), [[5, 50]]);
});

test('해독 검증: 크기·magic·버전·digest·전투 ID·선언을 거부한다', () => {
    const fixed = frozen(['a']);
    const good = () => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 42, seed: 5 });
    // 정상 캡슐의 지정 위치 DWORD를 바꾸고 다이제스트를 다시 붙인 변형본을 만든다.
    const mutate = (at, value) => {
        const copy = good();
        new DataView(copy.buffer, copy.byteOffset, copy.byteLength).setUint32(at, value, true);
        const body = copy.subarray(0, copy.length - 32), hex = modLanSha256(body);
        // 변형한 본문의 SHA256을 캡슐 끝 32바이트에 써 다이제스트 검사를 통과시킨다.
        for (let index = 0; index < 32; index += 1) copy[copy.length - 32 + index] = parseInt(hex.slice(index * 2, index * 2 + 2), 16);
        return copy;
    };
    const context = () => ({ validatePackage: validator(fixed), trusted: TRUSTED });
    assert.throws(() => decodeLanRecoveryCapsule(new Uint8Array(31), context()), /크기/);
    assert.throws(() => decodeLanRecoveryCapsule(new Uint8Array(LAN_RECOVERY_CAPSULE_MAX_BYTES + 1), context()), /크기/);
    const magic = good(); magic[0] ^= 0xff;
    assert.throws(() => decodeLanRecoveryCapsule(magic, context()), /지원하지 않|digest/);
    const version = good(); version[8] ^= 0xff;
    assert.throws(() => decodeLanRecoveryCapsule(version, context()), /지원하지 않|digest/);
    const broken = good(); broken[20] ^= 0x01;
    assert.throws(() => decodeLanRecoveryCapsule(broken, context()), /digest/);
    const truncated = good().subarray(0, 40);
    assert.throws(() => decodeLanRecoveryCapsule(truncated, context()), /digest|잘린/);
    assert.throws(() => decodeLanRecoveryCapsule(mutate(12, 0), context()), /전투/);
    assert.throws(() => decodeLanRecoveryCapsule(mutate(16, 2), context()), /상한/);
    assert.throws(() => decodeLanRecoveryCapsule(mutate(16, 0), context()), /선언/);
    const emptySeed = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: freezeModLanSnapshot([], {}), battleId: 7 });
    new DataView(emptySeed.buffer, emptySeed.byteOffset, emptySeed.byteLength).setUint32(20, 5, true);
    assert.throws(() => decodeLanRecoveryCapsule(refix(emptySeed), context()), /선언/);
});

// 본문을 바꾼 뒤 digest를 다시 계산해 정규 검사가 digest 뒤를 보는지 확인한다.
function refix(capsule) {
    const body = capsule.subarray(0, capsule.length - 32), hex = modLanSha256(body);
    // 본문 SHA256을 다시 계산해 캡슐 끝 32바이트를 채운다.
    for (let index = 0; index < 32; index += 1) capsule[capsule.length - 32 + index] = parseInt(hex.slice(index * 2, index * 2 + 2), 16);
    return capsule;
}

test('해독 검증: 경로·구성·패키지·오류·뒤따름을 거부한다', () => {
    const fixed = frozen(['a', 'b']);
    const context = () => ({ validatePackage: validator(fixed), trusted: TRUSTED });
    const encode = (faultedIds = ['a']) => encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2], [3, 4]]), frozen: fixed, battleId: 42, seed: 5, faultedIds });
    // 두 경로와 오류 목록이 든 캡슐의 지정 위치 DWORD를 바꾸고 다이제스트를 고쳐 돌려준다.
    const mutate = (at, value) => {
        const copy = encode();
        new DataView(copy.buffer, copy.byteOffset, copy.byteLength).setUint32(at, value, true);
        return refix(copy);
    };
    // 경로 수 0과 비오름차순 subscriber는 digest를 고쳐도 거부된다.
    assert.throws(() => decodeLanRecoveryCapsule(mutate(24, 0), context()), /경로/);
    assert.throws(() => decodeLanRecoveryCapsule(mutate(28, 3), context()), /경로/);
    // 패키지 검증 실패·ID 불일치·원문 불일치는 거부된다.
    assert.throws(() => decodeLanRecoveryCapsule(encode(), { validatePackage: () => ({ succeeded: false }), trusted: TRUSTED }), /패키지/);
    const wrongId = validator(fixed);
    assert.throws(() => decodeLanRecoveryCapsule(encode(), { validatePackage: (text) => { const result = wrongId(text); return { ...result, package: { manifest: { ...result.package.manifest, id: 'zz' } } }; }, trusted: TRUSTED }), /패키지/);
    assert.throws(() => decodeLanRecoveryCapsule(encode(), { validatePackage: (text) => ({ succeeded: true, package: JSON.parse(text), normalized: text + ' ' }), trusted: TRUSTED }), /패키지|원문/);
    // 비동기 검증기는 거부된다.
    assert.throws(() => decodeLanRecoveryCapsule(encode(), { validatePackage: async (text) => validator(fixed)(text), trusted: TRUSTED }), /동기/);
    // 신뢰 자료 없이는 MOD 구성을 열지 못한다.
    assert.throws(() => decodeLanRecoveryCapsule(encode(), { validatePackage: validator(fixed) }), /신뢰/);
    assert.throws(() => decodeLanRecoveryCapsule(encode(), {}), /신뢰|검증/);
    // 오류 ID 빈 값·비오름차순·미선언과 뒤따름 바이트는 거부된다.
    assert.throws(() => decodeLanRecoveryCapsule(encode(['ghost']), context()), /알 수 없는/);
    const extra = new Uint8Array(encode().length + 1); extra.set(encode());
    assert.throws(() => decodeLanRecoveryCapsule(refix(extra), context()), /뒤따름|digest|크기/);
});

test('해독 검증: 오류 ID 정규 순서·알 수 없는 ID·뒤따름을 거부한다', () => {
    const fixed = frozen(['a', 'b']);
    const context = () => ({ validatePackage: validator(fixed), trusted: TRUSTED });
    const encodedA = new TextEncoder().encode(JSON.stringify({ manifest: { id: 'a', version: '1.0.0', apiVersion: MOD_API_VERSION } }));
    const encodedB = new TextEncoder().encode(JSON.stringify({ manifest: { id: 'b', version: '1.0.1', apiVersion: MOD_API_VERSION } }));
    const wire = encodeModLanConfig(fixed.config);
    const faultsAt = 28 + 8 * 1 + 4 + wire.length + 4 + (4 + encodedA.length) + (4 + encodedB.length) + 4;
    const probeCount = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: ['a', 'b'] });
    assert.equal(new DataView(probeCount.buffer, probeCount.byteOffset, probeCount.byteLength).getUint32(faultsAt - 4, true), 2);
    // 뒤바뀐 오류 순서(['b','a'])는 digest를 고쳐도 거부된다.
    const swapped = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: ['a', 'b'] });
    const first = swapped.subarray(faultsAt, faultsAt + 5), second = swapped.subarray(faultsAt + 5, faultsAt + 10);
    assert.deepEqual([...first], [1, 0, 0, 0, 97]); assert.deepEqual([...second], [1, 0, 0, 0, 98]);
    swapped.set(second, faultsAt); swapped.set(first, faultsAt + 5);
    assert.throws(() => decodeLanRecoveryCapsule(refix(swapped), context()), /비정규/);
    // 빈 오류 ID는 거부된다.
    const emptied = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: ['a'] });
    new DataView(emptied.buffer, emptied.byteOffset, emptied.byteLength).setUint32(faultsAt, 0, true);
    assert.throws(() => decodeLanRecoveryCapsule(refix(emptied), context()), /비정규/);
    // 선언에 없는 오류 ID는 정규 순서를 통과해도 거부된다.
    const ghost = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: ['a'] });
    ghost[faultsAt + 4] = 122; // 'a' → 'z'
    assert.throws(() => decodeLanRecoveryCapsule(refix(ghost), context()), /알 수 없는/);
    // 뒤따름 바이트는 거부된다.
    const trailed = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 2]]), frozen: fixed, battleId: 42, seed: 5 });
    const extra = new Uint8Array(trailed.length - 32 + 1 + 32); extra.set(trailed.subarray(0, trailed.length - 32));
    assert.throws(() => decodeLanRecoveryCapsule(refix(extra), context()), /뒤따름|digest|크기/);
});
