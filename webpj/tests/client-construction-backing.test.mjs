// CPP 건설 장기 backing의 실제 owner 정체성과 초기화 지연을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { ClientConstructionBacking } from '../www/core/client-construction-backing.js';
import { ClientGameplayGlobals } from '../www/core/client-gameplay-globals.js';
import { ClientPlayerRecords } from '../www/core/client-player-records.js';
import { ClientRandomGlobals } from '../www/core/random.js';
import { ClientSpGlobals } from '../www/core/client-sp-globals.js';

// 실제 장기 owner만 만들고 Player·SP는 초기화하지 않는다.
function scene() {
    const gameplay = new ClientGameplayGlobals(), random = new ClientRandomGlobals(), players = new ClientPlayerRecords();
    const sp = new ClientSpGlobals(random, () => { throw new Error('결합 중 시각을 읽으면 안 됨'); });
    return { gameplay, random, players, sp, options: gameplay.battleOptionsOwner() };
}

test('장기 건설 backing은 같은 실제 owner만 재결합하며 Player·SP·난수를 초기화하지 않는다', () => {
    const s = scene(), backing = new ClientConstructionBacking(s.gameplay), seed = s.random.game.state, crt = s.random.crt.state;
    assert.throws(() => backing.owners(), /미결합/); backing.bind(s.sp, s.players, s.options); backing.bind(s.sp, s.players, s.options);
    const owners = backing.owners(); assert.equal(owners.gameplay, s.gameplay); assert.equal(owners.sp, s.sp); assert.equal(owners.players, s.players); assert.equal(owners.options, s.options);
    assert.equal(s.players.base(), 0); assert.equal(s.players.initialized(), false); assert.equal(s.sp.store().initialized, false);
    assert.equal(s.random.game.state, seed); assert.equal(s.random.crt.state, crt);
});

test('장기 건설 backing은 다른 옵션·Player·SP를 거부하고 앞선 실제 결합을 유지한다', () => {
    const s = scene(), other = scene(), backing = new ClientConstructionBacking(s.gameplay);
    assert.throws(() => new ClientConstructionBacking({}), /게임 owner/);
    assert.throws(() => backing.bind(s.sp, s.players, new Uint8Array(87)), /같은 실제 owner/);
    assert.throws(() => backing.owners(), /미결합/); backing.bind(s.sp, s.players, s.options);
    assert.throws(() => backing.bind(s.sp, other.players, s.options), /다른 owner/);
    assert.throws(() => backing.bind(other.sp, s.players, s.options), /다른 owner/);
    assert.throws(() => backing.bind(s.sp, s.players, other.options), /같은 실제 owner/);
    const owners = backing.owners(); assert.equal(owners.gameplay, s.gameplay); assert.equal(owners.sp, s.sp); assert.equal(owners.players, s.players); assert.equal(owners.options, s.options);
});
