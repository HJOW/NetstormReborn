// 실제 세 Client의 Fort Deck 입력과 덱 열기 난수 경계를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

test('실제 전투에서 각 자기 Fort의 빈 덱 입력을 현재 소유자 슬롯으로 읽는다', () => {
    // 서로 다른 두 실제 TCP 연결의 세 독립 Client를 검사한다.
    for (const version of [26, 22]) {
        const source = JSON.parse(gunzipSync(fs.readFileSync(new URL(`./fixtures/three-deck-input-e2044-node${version}.json.gz`, import.meta.url))).toString('utf8'));
        assert.deepEqual(source.unassignedGenerations, []); assert.equal(source.clients.length, 3);
        // 메뉴의 빈 stream과 전투에서 실제 저장된 한 바이트를 구분한다.
        for (const [index, client] of source.clients.entries()) {
            assert.equal(client.deckSelections.length, 2);
            const [menu, battle] = client.deckSelections;
            assert.deepEqual([menu.slot, menu.phase, menu.position, menu.end, menu.bytes], [1, 3, 0, 0, null]);
            assert.deepEqual([battle.slot, battle.phase, battle.position, battle.end, battle.capacity, battle.bytes], [index + 1, 14, 0, 1, 1, '00']);
            if (index === 0) continue; // 호스트의 긴 경계는 128건 제한으로 마지막 호출을 포함하지 않는다.
            const calls = client.terrainGenerations.flatMap(generation => generation.interval?.events.filter(event => event.callers.includes('at RawDeckDraw.open')) ?? []);
            assert.equal(calls.length, 1); assert.equal(calls[0].before, battle.gameRandom); assert.equal(calls[0].limit, 10000);
        }
    }
});
