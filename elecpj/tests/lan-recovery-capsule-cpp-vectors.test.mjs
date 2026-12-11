// CPP가 독립 Python 바이트와 대조한 동일한 복구 캡슐 네 벡터를 Electron 코덱으로 다시 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { createHash } from 'node:crypto';
import { encodeLanRecoveryCapsule, decodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';

// 제품의 신뢰 정적 분석기와 CPP가 같은 벡터에서 사용한 API·수학 원문이다.
const { parse } = createRequire(import.meta.url)('../../webpj/node_modules/acorn');
const trusted = { api: readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js', import.meta.url), 'utf8'), math: readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js', import.meta.url), 'utf8') };
const vectors = JSON.parse(readFileSync(new URL('../../cpppj/tests/fixtures/lan-recovery-capsule-v1.json', import.meta.url), 'utf8'));
const configs = JSON.parse(readFileSync(new URL('../../shared/modding/lan-v1/conformance/config-vectors.json', import.meta.url), 'utf8'));

// guest를 실행하지 않고 제품과 같은 정적 분석과 정규화를 수행한다.
function validatePackage(text) { const value = readModPackage(text, { parse }); return { succeeded: true, package: value, normalized: JSON.stringify(value) }; }

// 실제 CPP 검사와 같은 의미 입력·독립 wire의 인코드, 해독과 재인코드를 모두 확인한다.
test('복구 캡슐: CPP와 같은 독립 네 벡터의 실제 바이트를 양방향 대조한다', () => {
    assert.equal(vectors.cases.length, 4);
    for (const sample of vectors.cases) { // 빈 구성·유니코드·역순 입력·최대 여덟 구성이다.
        const packages = configs.cases[sample.configCase].normalizedPackages.map(validatePackage);
        const frozen = freezeModLanSnapshot(packages, trusted);
        const routes = new LanBattleRoutes(sample.routes.map(route => [route.subscriber, route.port]));
        const expected = Uint8Array.from(Buffer.from(sample.wireHex, 'hex'));
        const encoded = encodeLanRecoveryCapsule({ routes, frozen, battleId: sample.battleId, seed: sample.seed, faultedIds: sample.faultedIds });
        assert.deepEqual(encoded, expected, `${sample.name}: 인코드`);
        const decoded = decodeLanRecoveryCapsule(expected, { validatePackage, trusted });
        assert.equal(decoded.battleId, sample.battleId); assert.equal(decoded.seed, sample.seed);
        assert.deepEqual(decoded.faultedIds, sample.faultedIds.slice().sort());
        assert.deepEqual(encodeLanRecoveryCapsule(decoded), expected, `${sample.name}: 복원/재인코드`);
    }
});

// CPP의 동일한 변조 벡터처럼 본문 digest를 다시 계산해 내부 필드 검증까지 도달한다.
function rehash(bytes) {
    const body = bytes.subarray(0, bytes.length - 32), digest = createHash('sha256').update(body).digest();
    bytes.set(digest, body.length); return bytes;
}

// CPP가 거절하는 비정상 필드·잘린 입력을 같은 독립 바이트로 거절한다.
test('복구 캡슐: CPP와 같은 변조·잘림 입력을 거절한다', () => {
    const empty = Uint8Array.from(Buffer.from(vectors.cases[0].wireHex, 'hex'));
    const view = new DataView(empty.buffer, empty.byteOffset, empty.byteLength), packageCountAt = 48 + view.getUint32(44, true);
    const changes = [[8, 2], [12, 0], [16, 2], [16, 1], [20, 1], [24, 0], [24, 9], [24, 0xffffffff], [28, 0], [36, 0x610001], [36, 1], [32, 0], [32, 65536], [44, 0], [44, 4097], [44, 0xffffffff], [packageCountAt, 1]];
    for (const [at, value] of changes) { // CPP의 17개 동일 DWORD 변조와 유효한 새 digest를 사용한다.
        const altered = empty.slice(); new DataView(altered.buffer).setUint32(at, value, true);
        assert.throws(() => decodeLanRecoveryCapsule(rehash(altered)), `offset ${at} value ${value}`);
    }
    const mod = Uint8Array.from(Buffer.from(vectors.cases[1].wireHex, 'hex'));
    for (let length = 0; length < mod.length; length++) assert.throws(() => decodeLanRecoveryCapsule(mod.subarray(0, length), { validatePackage, trusted }), `길이 ${length}`); // CPP와 같은 모든 불완전 접두다.
});
