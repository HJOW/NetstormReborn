// 실제 LAN 생성 fort와 출하 편집 맵의 State 분류 및 신규·미션 허용 조건을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { canOpenEditorFort } from '../../webpj/www/editor/fort-edit-guard.js';

// 고정 입력은 읽기만 하고 각 검사의 장치가 별도 바이트를 반환한다.
const multiplayer = fs.readFileSync(new URL('./fixtures/nb14-generated-multiplayer.fort', import.meta.url));
const editor = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url));
// 같은 출하 맵의 State+17만 1로 바꾼 격리 미션 분류 입력이다.
const mission = Buffer.from(editor), state = 2 + mission.readUInt16LE(2) + 2; mission[state + 17] = 1;

test('새 지도·기존 편집 지도·허용 미션만 열고 일반 멀티 fort를 거부한다', () => {
    const files = new Map([['d/Multi.fort', multiplayer], ['d/Edit.fort', editor], ['d/Mission.fort', mission]]), reads = [];
    const devices = { pathSpec: name => `d/${name}.fort`, readFile: file => { reads.push(file); const bytes = files.get(file); return bytes ? Uint8Array.from(bytes) : null; }, typeCount: 188, mayEditMissions: false };
    assert.equal(canOpenEditorFort('New', devices), true); assert.equal(canOpenEditorFort('Multi', devices), false); assert.equal(canOpenEditorFort('Edit', devices), true); assert.equal(canOpenEditorFort('Mission', devices), false);
    assert.equal(canOpenEditorFort('Mission', { ...devices, mayEditMissions: true }), true); assert.deepEqual(reads, ['d/New.fort', 'd/Multi.fort', 'd/Edit.fort', 'd/Mission.fort', 'd/Mission.fort']);
});

test('손상 데이터와 실제 읽기 실패는 신규 파일로 가장하지 않는다', () => {
    const base = { pathSpec: name => name, typeCount: 188, mayEditMissions: false };
    assert.throws(() => canOpenEditorFort('Broken', { ...base, readFile: () => Uint8Array.of(1, 2) }));
    assert.throws(() => canOpenEditorFort('Denied', { ...base, readFile: () => { throw new Error('읽기 거부'); } }), /읽기 거부/u);
    assert.throws(() => canOpenEditorFort('Invalid', { ...base, readFile: () => 'not bytes' }), /바이트/u);
});
