// 희생 보상 창의 목록 행과 선택 요청을 확인한다. 사용: node --test elecpj/tests/sacrifice-menu.test.mjs (2026-12-25 E3018)
import test from 'node:test';
import assert from 'node:assert/strict';
import { SACRIFICE_CHOICES, sacrificeMenuItems } from '../src/platform/sacrifice-menu.js';
import { appendSacrificeTechnology, dispatchSacrificeChoice } from '../../webpj/www/core/raw-campaign-session-sacrifice.js';

// 제단(SID 20)·지면(SID 21)·기술 부모(SID 5)만 가진 작은 Session owner다. TYPE 0~3은 원소마다 하나씩의 1단계 유닛, 4는 사제, 5는 랭크 아이콘이다.
function makeOwner({ owned = [], level = 1, home = 9 } = {}) {
    const slots = Array.from({ length: 32 }, () => new Uint8Array(40)), players = new Uint8Array(9 * 0xb4), sent = [], asserted = [];
    new DataView(slots[20].buffer).setFloat32(14, 3, true); new DataView(slots[20].buffer).setFloat32(18, 4, true);
    slots[21][10] = 6; slots[21][8] = 9; new DataView(players.buffer).setUint32(0xb4 + 0x78, home, true);
    const types = [0, 1, 2, 3].map(theme => ({ theme, level: 0, group: 1, description: 'Unit' + theme, flags2: 0 }));
    types.push({ theme: 0, level: 0, group: 1, description: 'Priest', flags2: 0 }, { theme: 5, level: 0, group: 10, description: 'Rank', flags2: 0 }, { theme: 5, level: 0, group: 10, description: 'Isle', flags2: 2 });
    owned.forEach((type, index) => { new DataView(slots[10 + index].buffer).setUint16(18, 1, true); });
    const owner = { loaded: true, players, playerState: { battleOwner: 1 }, templeProduct: 3, daisState: { noIslandType: 5 }, rewardCount: () => level, player: { currentTechnology: () => 5 },
        core: { types, frames: [], ownerMode: { challenge: false }, pool: { capacity: 32, slot: sid => slots[sid] }, hash: { cell: (_z, x, y) => (x === 3 && y === 4 ? 21 : 0) } },
        priests: { carrier: { findContained: (_parent, _mask, kind) => { const at = owned.indexOf(kind); return at < 0 ? 0 : 10 + at; } } },
        world: { storage: { gameAux: { priestType: 4, nuggetType: 77, daisType: 88 }, assertDisplay: (...args) => asserted.push(args) } } };
    return { owner, sent, asserted };
}

test('전체 목록은 네 원소·업그레이드·스톰 파워를 만들고 가진 기술은 고를 수 없다', () => {
    const { owner } = makeOwner({ owned: [1] }), session = { appendSacrificeTechnology: (...args) => appendSacrificeTechnology(() => owner, ...args) };
    const app = { _campaignWorld: { session: () => session }, _resources: { translate: text => text } };
    const items = sacrificeMenuItems(app, '*TECHLIST*', '20'), choices = items.filter(item => item.command && item.command.name !== 'DoNothing');
    assert.deepEqual(choices.map(item => [item.label, item.command.name, item.command.argument, item.enabled]), [
        ['Unit0 (Level 1)', 'GetNewTech', '0', true], ['Unit1 (Level 1)', 'GetNewTech', '1', false], ['Unit2 (Level 1)', 'GetNewTech', '2', true],
        ['Upgrade Altar to Level 2', 'UpgradeAltar', '20', true], ['Get 5,000 ~[IfortGump.3]', 'GetNewTech', '77', true],
    ]); // TYPE 3은 신전 생산물이라 빠진다.
    assert.equal(items.filter(item => item.kind === 'separator').length, 4); assert.ok(items.filter(item => item.command?.name === 'DoNothing').every(item => !item.enabled));
    assert.deepEqual(sacrificeMenuItems(app, '*ThemeTechList*', String((2 << 16) | 20)).map(item => item.label), ['Unit2 (Level 1)']);
    assert.equal(sacrificeMenuItems(app, '*SOLOLIST*', '20'), null);
});

test('본섬이 아니거나 최고 단계면 업그레이드를 고를 수 없다', () => {
    // 각 경우의 마지막에서 둘째 행이 업그레이드 자리다.
    for (const [options, label] of [[{ home: 8 }, 'Upgrade Altar to Level 2'], [{ level: 3 }, 'Altar at Max Level']]) {
        const items = [], { owner } = makeOwner(options); appendSacrificeTechnology(() => owner, 20, null, { translate: text => text, separator: () => {}, reference: () => {}, item: (...row) => items.push(row) });
        assert.deepEqual([items.at(-2)[0], items.at(-2)[3]], [label, false]);
    }
});

test('세 선택은 방금 바친 제단으로 6b 요청을 보낸다', () => {
    const { owner, asserted } = makeOwner(), sent = [], send = (target, packet) => sent.push([target, Array.from(packet)]);
    // 명령, y 인자, 보내는 제단과 종류다.
    for (const [code, y, dais, kind] of [[0x020000d5, 2, 20, 2], [0x020000f9, 0, 20, 77], [0x020000d4, 21, 21, 88]]) {
        assert.equal(dispatchSacrificeChoice(() => owner, { code, x: 0, y }, () => 20, send), true);
        assert.deepEqual(sent.pop(), [9, [1, 0x6b, 10, 0, dais, 0, kind, 0, 0, 0]]);
    }
    assert.equal(dispatchSacrificeChoice(() => owner, { code: 0x020000d5, x: 0, y: 2 }, () => 0, send), true); assert.equal(asserted.length, 1);
    assert.equal(dispatchSacrificeChoice(() => owner, { code: 0x02000001, x: 0, y: 2 }, () => 20, send), false);
    assert.deepEqual([...SACRIFICE_CHOICES], ['getnewtech', 'requeststormpower', 'upgradealtar']);
});
