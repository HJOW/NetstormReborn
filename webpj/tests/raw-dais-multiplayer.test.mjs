// LAN 희생 사망 안내 Tell과 noIsland 랭크 상승(0044fa00) 순서 시험이다. cpppj DaisMultiplayerTests(CP1564)와 같은 값이다. (2026-12-24 WB E3010 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import { daisSacrificeTell, advanceLocalRank } from '../www/core/raw-dais-multiplayer.js';

// 9 Player 표(180BYTE씩)의 +12에 이름을 쓴다.
function players(names) { const bytes = new Uint8Array(9 * 180); for (const [owner, name] of Object.entries(names)) bytes.set(Buffer.from(name + '\0', 'latin1'), Number(owner) * 180 + 12); return bytes; }

// 고정 두 섹션과 로컬·제삼자 사망 안내의 색·이름·상태를 원문 서식대로 만든다.
test('daisSacrificeTell은 원문 Tell 이름과 색을 쓴다', () => {
    const table = players({ 2: 'Host', 8: 'Peer' });
    assert.equal(daisSacrificeTell({ kind: 'Stormpower' }, table), 'SacrificeForStormpower');
    assert.equal(daisSacrificeTell({ kind: 'Upgrade' }, table), 'AltarUpgrade');
    assert.equal(daisSacrificeTell({ kind: 'LocalPriestDead', originalOwner: 8, currentOwner: 2, status: 1 }, table), 'MultiplayerPriestDead(~r,Host,1)');
    assert.equal(daisSacrificeTell({ kind: 'OtherPriestDead', originalOwner: 8, currentOwner: 2, status: 0 }, table), 'MultiplayerOtherPriestDead(~a,Peer,~r,Host)');
    assert.throws(() => daisSacrificeTell({ kind: 'Other', currentOwner: 2 }, table));
    assert.throws(() => daisSacrificeTell({ kind: 'LocalPriestDead', currentOwner: 3, status: 0 }, new Uint8Array(9 * 180).fill(65)), RangeError);
});

// 인수 0은 rank·접두·기술 재구성·NewRank·snapshot·복구 저장 순서, 비영 인수는 rank·접두만, 최대 rank에서는 올리지 않는다.
test('advanceLocalRank는 원문 순서와 최대값 제한을 따른다', () => {
    // 주어진 인수·랭크·최대 랭크로 advanceLocalRank 를 실행하고 호출 순서와 결과 랭크를 모은다.
    const run = (argument, rank, maximum) => {
        const core = new Uint8Array(10); core[4] = rank; const calls = [];
        advanceLocalRank(argument, { core: () => core, maximumRank: () => maximum, refreshRank: () => calls.push('rank'), clearTechnology: () => calls.push('clear'),
            ensureBaseTechnology: (index) => calls.push('base' + index), subscriber: () => 7, ensureThemeTechnology: (theme) => calls.push('theme' + theme),
            tell: (name) => calls.push(name), snapshot: () => calls.push('snapshot'), saveReconnect: () => calls.push('save') });
        return [core[4], calls];
    };
    assert.deepEqual(run(0, 2, 8), [3, ['rank', 'clear', 'base0', 'base1', 'base2', 'theme1', 'NewRank(4)', 'snapshot', 'save']]);
    assert.deepEqual(run(5, 2, 8), [3, ['rank']]);
    assert.deepEqual(run(0, 8, 8)[0], 8);
    assert.throws(() => advanceLocalRank(0, { core: () => new Uint8Array(10), maximumRank: () => 8 }), /미연결/);
});
