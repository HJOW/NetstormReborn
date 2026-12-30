// 실제 세 Client의 지형 생성 사이 완전한 난수 호출 구간을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

// 보존한 실제 TCP 관측에서 지형·구간만 읽는다.
function fixture(version) { return JSON.parse(gunzipSync(fs.readFileSync(new URL(`./fixtures/three-terrain-complete-interval-e2075-node${version}.json.gz`, import.meta.url))).toString('utf8')); }
// 원본 호출과 상태는 수정하지 않고 기록된 덱 열기만 고른다.
function deckCalls(interval) { return interval.events.filter(event => event.type === 'next' && event.limit === 10000 && event.callers.some(name => name.includes('RawDeckDraw.open'))); }

// 두 Node의 각 실제 Client에서 구간별 누락이 없고 같은 덱 호출 위치가 관측됐는지 확인한다.
test('실제 TCP 세 Client의 지형 사이 난수 구간을 빠짐없이 보존한다', () => {
    for (const version of [26, 22]) { // 독립 실행 결과는 서로 같은 맵으로 가정하지 않는다.
        const data = fixture(version); assert.equal(data.format, 1); assert.equal(data.version, version); assert.equal(data.clients.length, 3);
        // 각 관측 구간의 실제 전체 개수와 기록 개수를 비교한다.
        for (const client of data.clients) {
            assert.equal(client.generations.length, 5); assert.equal(client.generations[0].interval, null);
            // 첫 생성을 뺀 지형 생성의 난수 구간이 누락 없이 개수가 맞는지 확인한다.
            for (const generation of client.generations.slice(1)) { assert.ok(generation.interval); assert.equal(generation.interval.dropped, 0); assert.equal(generation.interval.events.length, generation.interval.count); }
        }
        const second = data.clients[1].generations, third = data.clients[2].generations;
        assert.deepEqual(second.slice(1).map(value => value.owner), [0, 1, 2, 3]); assert.deepEqual(third.slice(1).map(value => value.owner), [0, 1, 2, 3]);
        assert.equal(second[3].interval.count, 1); assert.equal(deckCalls(second[3].interval).length, 1); assert.equal(third[3].interval.count, 0);
        assert.equal(second[4].interval.count, 0); assert.equal(third[4].interval.count, 1); assert.equal(deckCalls(third[4].interval).length, 1);
    }
});

// 같은 캐시를 가진 실제 두 Client만 골라 전 구간·좌표·프레임과 덱 호출 경계를 비교한다.
test('같은 캐시의 긴 구간 전체는 같고 자기 덱 호출 위치에서만 지형 난수가 달라진다', () => {
    const data = fixture(26), second = data.clients[1], third = data.clients[2]; assert.deepEqual(second.cache, third.cache);
    const a = second.generations, b = third.generations; assert.equal(a[1].interval.count, 3941); assert.equal(a[2].interval.count, 1280);
    assert.deepEqual(a[1].interval.events, b[1].interval.events); assert.deepEqual(a[2].interval.events, b[2].interval.events);
    const totals = new Map();
    // 긴 첫 구간의 실제 호출 종류별 개수를 세어 누락된 Deck 호출도 확인한다.
    for (const event of a[1].interval.events) { const key = `${event.type}:${event.limit}:${event.callers[1]}`; totals.set(key, (totals.get(key) ?? 0) + 1); }
    assert.deepEqual(Object.fromEntries(totals), { 'next:6:at #randomFrame': 1, 'next:32:at ScrambledSpStore.set': 1600, 'next:10000:at RawDeckDraw.open': 1, 'next:32:at nextRandom': 1536, 'next:1010:at saveFortMoney': 2, 'next:510:at next': 400, 'next:512:at next': 400, 'next:256:at next': 1 });
    const early = deckCalls(a[3].interval)[0], late = deckCalls(b[4].interval)[0];
    assert.equal(early.before, b[3].initial); assert.equal(early.after, a[3].initial); assert.equal(late.after, b[4].initial); assert.equal(a[4].initial, b[4].initial);
    // 같은 좌표 순서에서 달라진 실제 프레임 수를 영역별로 센다.
    const differences = [];
    // 영역 1~4를 돌며 두 Client의 프레임이 다른 칸 수를 센다.
    for (let index = 1; index < 5; index++) {
        assert.equal(a[index].frames.length, b[index].frames.length); let changed = 0;
        // 같은 좌표 순서를 확인하며 프레임 번호가 다른 칸을 센다.
        for (const [position, frame] of a[index].frames.entries()) { const other = b[index].frames[position]; assert.equal(frame.x, other.x); assert.equal(frame.y, other.y); if (frame.frame !== other.frame) changed++; }
        differences.push(changed);
    }
    assert.deepEqual(differences, [0, 0, 52, 0]);
});
