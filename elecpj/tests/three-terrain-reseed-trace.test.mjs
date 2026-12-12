// 실제 Fort 재시드·두 게임 난수 호출과 최초 지형 캐시의 연결을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { CrtRandom, GameRandom } from '../../webpj/www/core/random.js';
import { threeTerrainReseedInput } from '../tools/three-terrain-reseed-input.mjs';

test('여섯 실제 Client의 Fort 재시드와 두 난수 호출이 첫 지형 캐시에 이어진다', () => {
    // 두 실제 실행은 서로 다른 맵과 시간으로 따로 확인한다.
    for (const version of [26, 22]) {
        const file = new URL(`./fixtures/three-terrain-reseed-e2035-node${version}.json.gz`, import.meta.url);
        const capture = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8')); assert.equal(capture.clients.length, 3);
        // 각 Client의 원래 풀 해시와 실제 호출 결과를 확인한다.
        for (const client of capture.clients) {
            const hash = createHash('sha256'), key = Buffer.alloc(4); let previous = 0;
            // 관측된 모든 SID와 슬롯을 원래 순서로 확인한다.
            for (const [sid, hex] of client.rows) { assert.ok(sid > previous); assert.match(hex, /^[0-9a-f]{100}$/u); key.writeUInt32LE(sid); hash.update(key); hash.update(Buffer.from(hex, 'hex')); previous = sid; }
            assert.equal(hash.digest('hex'), client.digest);
            const { before, after, randomTrace } = client.terrainInit, { crt, game } = randomTrace;
            assert.ok(crt.initialize && crt.reseed && game.initialize); assert.ok(crt.callers.some(name => name.includes('createNewFortData')));
            assert.ok(crt.value >= Math.floor(crt.beforeWall / 1000) - 1 && crt.value <= Math.floor(crt.afterWall / 1000));
            const random = new CrtRandom(crt.value);
            // 재시드의 원래 100회 소모와 세 값 곱을 확인한다.
            for (let index = 0; index < 100; index++) random.next();
            const seed = Math.imul(Math.imul(random.next(), random.next()), random.next()) >>> 0;
            assert.equal(random.state, before.crtRandom); assert.equal(seed, game.value); assert.equal(game.count, 2);
            assert.deepEqual(game.calls.map(call => call.limit), [65536, 1010]);
            assert.ok(game.calls[0].callers.some(name => name.includes('createNewFortData')));
            assert.ok(game.calls[1].callers.some(name => name.includes('saveFortMoney')));
            const gameRandom = new GameRandom(seed);
            // 실제 두 호출의 입력·반환·상태를 빠짐없이 재생한다.
            for (const call of game.calls) { assert.equal(gameRandom.state, call.before); assert.equal(gameRandom.next(call.limit), call.result); assert.equal(gameRandom.state, call.after); }
            assert.equal(gameRandom.state, before.gameRandom);
            const variants = [];
            // 이어진 실제 99회 CRT 소비와 캐시 결과를 대조한다.
            for (let index = 0; index < 99; index++) { let value = random.next(); if (index && variants[index - 1] % 4 === value % 4) value++; variants.push(value); }
            assert.equal(random.state, after.crtRandom); assert.deepEqual(variants, after.variants); assert.deepEqual(variants, client.finalTerrain.variants);
        }
    }
});

test('실제 C++ 재시드·두 난수 호출·99캐시는 여섯 실제 관측과 같다', () => {
    const expected = threeTerrainReseedInput().map(row => [row.sample, row.owner, row.seed, row.gameSeed, row.before.crtRandom, row.calls[0].result, row.calls[0].after, row.calls[1].result, row.calls[1].after, row.after.crtRandom, ...row.after.variants].join('\t'));
    const cpp = fs.readFileSync(new URL('./fixtures/three-terrain-reseed-cpp-e2036.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u);
    assert.equal(expected.length, 6); assert.deepEqual(cpp, expected);
});
