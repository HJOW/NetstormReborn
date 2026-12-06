// CPP 장기 GameAux 머리와 실제 같은 Storage 대여/반납의 전체 BYTE·DWORD를 창 없이 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { GameAuxState } from '../../webpj/www/core/game-aux-state.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
// 두BYTE 뷰 열 개의 실제 공개 getter 순서이며 내용은 CPP 관측에서 읽는다.
const PAIRS = Object.freeze(['gunProcessHeader', 'flyerProcessHeader', 'sunAviaryHeader', 'windAviaryHeader', 'rainAviaryHeader', 'bombTimerHeader', 'daisProcessHeader', 'constructionHeader', 'fireAnimationHeader', 'rotateAnimationHeader']);
// Git 고정 CPP 출력은 전체 BYTE/행 수/SHA와 함께 읽는다.
const file = new URL('./fixtures/native-process-headers-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), selected = kind => rows.filter(row => row[0] === kind);
// 현재 공개 뷰를 모아 같은 참조/서로 다른 주소에 해당하는 값과 전체 현재 물리를 대조한다.
function snapshot(owner, original) { const views = PAIRS.map(name => owner[name]), path = owner.pathPacketHeader; return [Buffer.from(views.flatMap(view => [...view])).toString('hex'), owner.bombTimerInitialLength, path.packetId, path.packetFlags, path.packetLength, Number(views.every((view, index) => view === original[index])), Number(new Set(views).size === views.length)]; }
// 모든 관측은 실제 GameAux 객체의 현재 속성과 같은 original 뷰를 사용한다.
function compare(name, owner, original) { const row = selected('snapshot').find(row => row[1] === name); assert.ok(row, name); assert.deepEqual(snapshot(owner, original), [row[2], ...row.slice(3).map(Number)], name); }

test('CPP Native ProcessForm 머리 초기값/현재DWORD와 같은 owner의 reset·Storage 대여 수명이 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows); const owner = new GameAuxState(), original = PAIRS.map(name => owner[name]), path = owner.pathPacketHeader; compare('initial', owner, original);
    // CPP와 같은 독립 BYTE와 DWORD를 실제 공개 속성에 쓴다.
    for (let index = 0; index < original.length; index += 1) original[index].set([0x80 + index, 0xf0 + index]);
    owner.bombTimerInitialLength = 0x87654321; Object.assign(path, { packetId: 0xee, packetFlags: 0xff, packetLength: 0xfedcba98 }); owner.resetForGeneralWorld(); compare('reset', owner, original);
    const types = Array.from({ length: 188 }, () => ({})), frames = types.map(() => new FrameCodeTable([])), shapes = types.map(() => ({ frameCount: 0 })), storage = new RawSurfaceStorage(types, frames, shapes, { gameAux: owner }); assert.equal(Number(storage.gameAux === owner), Number(selected('owner')[0][1]));
    try { const prepared = storage.acquirePrepared(); try { compare('prepared', storage.gameAux, original); } finally { prepared.release(); } compare('preparedReleased', owner, original); const general = storage.acquire(); try { compare('general', storage.gameAux, original); } finally { general.release(); } compare('generalReleased', owner, original); assert.equal(owner.pathPacketHeader, path); compare('independent', new GameAuxState(), original); } finally { storage.dispose(); }
});

test('CPP 타이머 선언 길이는 최소4/WORD 비교 전 현재 DWORD 전체를 유지한다', () => {
    const owner = new GameAuxState();
    // 유효한 unsigned32 경계 여섯 개를 CPP의 같은 public 참조 입력과 비교한다.
    for (const [, input, expected] of selected('length')) { owner.bombTimerInitialLength = Number(input); assert.equal(owner.bombTimerInitialLength, Number(expected)); owner.resetForGeneralWorld(); assert.equal(owner.bombTimerInitialLength, Number(expected)); }
    // JS 공개 경계의 표현 불가능한 DWORD는 앞선 유효 입력을 보존하며 거부한다.
    for (const input of [-1, 0x100000000, 1.25, NaN, Infinity]) { const before = owner.bombTimerInitialLength; assert.throws(() => { owner.bombTimerInitialLength = input; }, RangeError); assert.equal(owner.bombTimerInitialLength, before); }
});
