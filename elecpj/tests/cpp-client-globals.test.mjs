// 실제 장기 소유자의 관측이 초기화/난수/시각을 쓰지 않고 전체 물리를 보존하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { dumpCppComparableClientGlobals, parseCppClientGlobals } from '../tools/cpp-client-globals.mjs';

test('미초기화 장기 지형/SP 조회는 초기화·시각·난수·할당을 실행하지 않는다', () => {
    const gameplay = new ClientGameplayGlobals(), random = new ClientRandomGlobals(); // 실제 Client 장기 소유자다.
    const sp = new ClientSpGlobals(random, () => assert.fail('관측 중 시각 조회'), () => assert.fail('관측 중 할당')).store(); // 관측이 초기화를 시도하면 실패한다.
    const before = random.game.state, text = dumpCppComparableClientGlobals(gameplay, sp), parsed = parseCppClientGlobals(text); // 원문과 별도 파싱 결과다.
    assert.equal(dumpCppComparableClientGlobals(gameplay, sp), text);
    assert.equal(random.game.state, before); assert.equal(sp.initialized, false); assert.equal(gameplay.terrainStamp().variants, null);
    assert.deepEqual(parsed.terrainVariants, [0]); assert.deepEqual(parsed.spPhysical, [0, 0, 0, 0]);
    assert.deepEqual(parsed.spPools, Array(288).fill(0)); assert.equal(parsed.terrainClassified.length, 255);
});

test('생성된99캐시·255분류·288물리DWORD와 순열은 독립 배열로 전부 보존한다', () => {
    const gameplay = new ClientGameplayGlobals(), random = new ClientRandomGlobals(); // 실제 owner와 난수다.
    const sp = new ClientSpGlobals(random, () => 1234567890, bytes => bytes.fill(0xa5)).store(); // 비영 실제 할당 입력을 명시한다.
    sp.initialize(); sp.set(1, 12345); sp.rotate();
    gameplay.terrainStamp().variants = Int32Array.from({ length: 99 }, (_, index) => index - 49);
    gameplay.terrainBitmaps().classified.set(Uint8Array.from({ length: 255 }, (_, index) => index));
    gameplay.terrainBitmaps().initialized = 1;
    const before = random.game.state, text = dumpCppComparableClientGlobals(gameplay, sp), parsed = parseCppClientGlobals(text); // 초기화 뒤 현재 물리를 관측한다.
    assert.deepEqual(parsed.terrainVariants.slice(1), Array.from(gameplay.terrainStamp().variants));
    assert.deepEqual(parsed.terrainClassified, Array.from(gameplay.terrainBitmaps().classified));
    assert.deepEqual(parsed.spPools, Array.from(sp.pools())); assert.deepEqual(parsed.spPermutation, Array.from(sp.permutation()));
    assert.deepEqual(parsed.spPhysical, [1, sp.offset, sp.trackingOffset, 1]);
    parsed.spPools[0] ^= 1; parsed.terrainVariants[1] = 999; parsed.terrainClassified[0] = 255;
    assert.equal(dumpCppComparableClientGlobals(gameplay, sp), text); assert.equal(random.game.state, before);
    assert.throws(() => parseCppClientGlobals(text.replace('terrainVariants\t1\t', 'terrainVariants\t0\t')), /캐시 길이/u);
    assert.throws(() => parseCppClientGlobals(text.replace('terrainClassified\t0\t', 'terrainClassified\t256\t')), /정수 범위/u);
    assert.throws(() => parseCppClientGlobals(text.replace('spPools\t', 'spPermutation\t')), /행\/폭/u);
    assert.throws(() => parseCppClientGlobals(text.replace('spPhysical\t1\t', 'spPhysical\t2\t')), /필드 범위/u);
    assert.throws(() => parseCppClientGlobals(text.trimEnd()), /줄 형식/u);
});
