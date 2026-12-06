// 최초 로딩 표는 값으로 보관하면서 기존 이름 조회/Session의 검증 시점을 앞당기지 않는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { realCaptureAssets } from './capture-assets-support.mjs';
import { GameAssets } from '../www/assets/game-assets.js';
import { TypeTable } from '../www/assets/type-table.js';
import { FrameCodeTable } from '../www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../www/core/raw-surface-storage.js';
import { GameRandom } from '../www/core/random.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
// 실제116블록과 보호 정의를 빌리고 각 입력에서 수정할 속성 배열만 복사한다.
const source = realCaptureAssets();

test('최초 TYPE 표는 getter 전 원 정의가 바뀌어도 CPP 최초 비용500을 보존하고 불변 정체성을 유지한다', () => {
    const definitions = source.table.definitions.slice(), original = definitions[30]; definitions[30] = { ...original, properties: original.properties.map(property => ({ ...property })) };
    const assets = new GameAssets(new TypeTable(definitions), source.database);
    const cost = definitions[30].properties.find(property => property.name.toLowerCase() === 'cost'); cost.value = 9999;
    const records = assets.loadedTypeRecords; assert.equal(records.length, 188); assert.equal(records[100].cost, 500); assert.equal(assets.loadedTypeRecords, records); assert.ok(Object.isFrozen(records)); assert.ok(Object.isFrozen(records[100])); assert.throws(() => { records[100].cost = 1; }, TypeError);
});

test('최초 표의 잘못된 숫자는 GameAssets 이름 조회를 막지 않고 실제 표 요청에서 같은 오류로 실패한다', () => {
    const definitions = source.table.definitions.slice(), original = definitions[0]; definitions[0] = { ...original, properties: [...original.properties, { name: 'range', value: 'wrong-number' }] };
    const assets = new GameAssets(new TypeTable(definitions), source.database); assert.equal(assets.find('dude').assetName, 'dude'); assert.throws(() => assets.loadedTypeRecords, /range 는 숫자여야/);
    definitions[0].properties.at(-1).value = 999; assert.throws(() => assets.loadedTypeRecords, /range 는 숫자여야/);
});

test('이름/SHP 전용 불완전 자산은 최초 TYPE 표를 요청할 때만 누락으로 실패한다', () => {
    const assets = new GameAssets({ definitions: new Array(116).fill(null) }, source.database); assert.equal(assets.find('dude').assetName, 'dude'); assert.throws(() => assets.loadedTypeRecords, /실제 최초 TYPE 정의 미연결/);
});

test('장기 Reward는 실제 SP owner를 먼저 요구하고 불완전 자산 실패를 다음 조회의 부분 성공으로 게시하지 않는다', () => {
    const assets = new GameAssets({ definitions: new Array(116).fill(null) }, source.database), owner = new RawSurfaceStorage(source.types, source.types.map(() => new FrameCodeTable([])), source.shapes, { source: assets }), random = new GameRandom(0x12345678), sp = new ScrambledSpStore(random, () => { throw new Error('선택되지 않은 SP 초기화'); });
    // 자산/장치 등록 자체는 외부 효과를 선택하지 않는다.
    const forbidden = () => { throw new Error('선택되지 않은 외부 효과'); };
    try {
        assert.throws(() => owner.reward, /실제 SP owner 미연결/); owner.bindTransmissionDevices({ broadcast: forbidden, connected: forbidden, send: forbidden }); owner.bindRewardDevices({ sp, editor: { value: 0 }, refreshSp: forbidden, creditWallet: forbidden });
        assert.throws(() => owner.reward, /실제 최초 TYPE 정의 미연결/); assert.throws(() => owner.reward, /실제 최초 TYPE 정의 미연결/); assert.equal(sp.initialized, false); assert.equal(random.state, 0x12345678);
    } finally { owner.dispose(); }
});
