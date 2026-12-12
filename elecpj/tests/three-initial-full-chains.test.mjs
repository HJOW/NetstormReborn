// 보존된 여섯 실제 풀의 모든 종속 연결과 C++ 관측 입력을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { threeInitialFullChains, threeInitialChainTsv } from '../tools/three-initial-full-chains.mjs';

test('각 실제 풀의 전체 종속 체인과 ProcessForm·Kernel이 빠짐없이 연결된다', () => {
    const groups = threeInitialFullChains(); assert.equal(groups.length, 6);
    // 각 독립 Client에서 모든 머리·종속 객체와 지역을 따로 확인한다.
    for (const group of groups) {
        assert.equal(group.chains.length, 49);
        const local = group.chains.filter(chain => chain.root < group.serverFirst), server = group.chains.filter(chain => chain.root >= group.serverFirst && chain.root < group.predictableFirst);
        assert.equal(local.length, 1); assert.equal(server.length, 48);
        assert.deepEqual(local[0].children.map(child => child.type), [3, 3, 46, 6, 6, 6, 6]);
        const children = group.chains.flatMap(chain => chain.children);
        assert.equal(children.length, 61); assert.equal(children.filter(child => child.process).length, 55);
        assert.equal(new Set(children.map(child => child.sid)).size, 61);
        assert.ok(server.every(chain => chain.children.every(child => child.type === 46 && child.process?.kind === 'RegularProcess')));
    }
    // 서버 부모별 이벤트와 payload는 같은 장면 안의 세 Client만 비교한다.
    for (const offset of [0, 3]) {
        const signatures = groups.slice(offset, offset + 3).map(group => group.chains.filter(chain => chain.root >= group.serverFirst && chain.root < group.predictableFirst).map(chain => [chain.root, chain.type, chain.children.map(({ type, process }) => [type, process.kind, process.event, process.payloadBits, process.count, process.shared])]));
        assert.deepEqual(signatures[1], signatures[0]); assert.deepEqual(signatures[2], signatures[0]);
    }
    const tsv = threeInitialChainTsv(groups);
    assert.equal(tsv.split('\n').filter(line => line.startsWith('BEGIN\t')).length, 6);
    assert.equal(tsv.split('\n').filter(line => line.startsWith('ROOT\t')).length, 294);
    assert.match(tsv, /ROW\t\d+\t[0-9a-f]{100}/u);
});

test('실제 C++ 공통 삭제의 종속 순회는 보존된 294개 원래 목록과 같다', () => {
    const cpp = fs.readFileSync(new URL('./fixtures/three-initial-chains-cpp-e2031.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u);
    const expected = threeInitialFullChains().flatMap(group => group.chains.map(chain => [group.sample, group.owner, chain.root, chain.type, ...chain.children.map(child => `${child.sid}:${child.type}`)].join('\t')));
    assert.equal(cpp.length, 294); assert.deepEqual(cpp, expected);
});
