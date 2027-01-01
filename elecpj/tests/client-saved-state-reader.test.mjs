// 실제 Client State/Player/Core/이름과 고정 사용자 파일·검증 이미지의 동일 Native 복원 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { ClientCoreDataGlobals } from '../../webpj/www/core/client-core-data-globals.js';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientFortGlobals } from '../../webpj/www/core/client-fort-globals.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { initializeClientPlayerRecords } from '../../webpj/www/core/client-player-runtime.js';
import { makeClientSavedStateReader } from '../../webpj/www/editor/client-saved-state-reader.js';
import { savedStateImage, putSavedDword } from './saved-state-read-support.mjs';
import { editorCheckpointScene } from './editor-session-support.mjs';

// Electron 없이 실제 메인 파일 장치를 빌린다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 현재 Client/World 밖에서도 읽는 DWORD 관측 도우미다.
const dword = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.length).getUint32(at, true);
// 시험 소유 루트만 반납하며 조회 자체로 Saves를 생성하지 않는다.
function files(t, io = fs) { const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-client-state-')), device = new SavedStateFile(root, { io }), file = path.join(root, 'Saves', '!state.dat'); t.after(() => { device.dispose(); assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-client-state-')); fs.rmSync(root, { recursive: true }); }); return { root, device, file, write: (bytes) => { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, bytes); } }; }
// World 없는 실제 Client 공통 Player 초기화도 기존 Native 동맹 자식을 사용한다.
function client(t, io = fs) {
    const disk = files(t, io), local = new ClientLocalStateGlobals(), coreData = new ClientCoreDataGlobals(), players = new ClientPlayerRecords(), gameplay = new ClientGameplayGlobals(), fort = new ClientFortGlobals(), fileNames = new RawFileName(); players.bindCoreData(coreData); initializeClientPlayerRecords({ gameplayGlobals: () => gameplay, playerRecords: () => players });
    const input = { local, coreData, players, gameplay, fort, fileNames, device: disk.device }; return { ...disk, ...input, input, reader: makeClientSavedStateReader(input) };
}

test('실제 Client의 Player/Core144/이전 handle·restore DWORD와 세 꼬리 전역을 같은 사용자 파일에서 복원한다', (t) => {
    const s = client(t), records = s.players.records(), beforeCorePadding = s.coreData.records().slice(30, 32); records.set(new TextEncoder().encode('Previous\0'), 180 + 12); s.local.sourceType().value = 0xabababab; s.write(savedStateImage(0, 2, 0, 0x80000000));
    assert.equal(s.reader.read(), -2147483648); assert.equal(s.local.restoreOwner().value, 1); assert.equal(s.local.restoreSubscriber().value, 100); assert.equal(s.fort.pending(), 'SavedBattle'); assert.equal(new TextDecoder().decode(s.local.previousHandle().subarray(0, 8)), 'Previous'); assert.equal(dword(records, 180 + 44), 100); assert.equal(dword(records, 180 + 80), 1); assert.equal(dword(s.coreData.records(), 16), 100); assert.deepEqual(s.coreData.records().subarray(30, 32), beforeCorePadding); assert.equal(s.gameplay.gameAux().savedGeyserCount, 0x11223344); assert.equal(s.local.sourceType().value, 0x55667788); assert.equal(s.local.clockSynchronization().gameTicks, 0x99aabbcc); assert.equal(s.fileNames.index, 2); assert.equal(s.coreData.players, records);
});
test('부재는 실제 Client 전역/Player를 바꾸지 않고 이름 고리 한 칸만 소비한다', (t) => {
    const s = client(t), records = s.players.records().slice(), core = s.coreData.records().slice(); let allocations = 0; const reader = makeClientSavedStateReader({ ...s.input, allocationBytes: () => { allocations++; } }); assert.equal(reader.read(), 0); assert.equal(s.local.restoreOwner().value, 0xffffffff); assert.deepEqual(s.players.records(), records); assert.deepEqual(s.coreData.records(), core); assert.equal(s.fileNames.index, 1); assert.equal(allocations, 0); assert.equal(fs.existsSync(path.join(s.root, 'Saves')), false);
});
test('실제 read 중단은 앞선 Player/메타데이터와 restore owner를 남기고 fd를 반납한다', (t) => {
    let reads = 0, closes = 0; const io = { ...fs, readSync: (...args) => { if (++reads === 13) throw new Error('두 번째 레코드 실제 read 중단'); return fs.readSync(...args); }, closeSync: (file) => { closes++; fs.closeSync(file); } }, s = client(t, io); s.write(savedStateImage());
    assert.throws(() => s.reader.read(), /두 번째 레코드 실제 read 중단/u); assert.equal(s.local.restoreOwner().value, 1); assert.equal(dword(s.players.records(), 180 + 44), 100); assert.equal(dword(s.coreData.records(), 16), 100); assert.equal(dword(s.players.records(), 360 + 44), 0); assert.equal(closes, 1); s.device.dispose(); assert.equal(closes, 1);
});
test('이미지 구조 거부는 경로/전역 효과보다 먼저 일어나며 legacy 짧은 종료 파일과 구별한다', (t) => {
    const s = client(t), original = savedStateImage(), before = s.players.records().slice(), badOwner = original.slice(), badRow = original.slice(), badName = original.slice(); putSavedDword(badOwner, 260, 9); putSavedDword(badRow, 272, 2); badName.fill(65, 4, 260);
    for (const image of [new Uint8Array(972), badOwner, badRow, badName]) assert.throws(() => s.reader.readImage(image), /이미지/u); // 검증 전에는 파일명 고리도 쓰지 않는다.
    assert.equal(s.fileNames.index, 0); assert.deepEqual(s.players.records(), before); assert.equal(s.local.restoreOwner().value, 0xffffffff); s.write(original.subarray(0, 972)); assert.equal(s.reader.read(), 123456789); assert.equal(s.local.gameTicks().value, 0x99aabbcc);
});
test('검증 이미지가 실제 Player 출력과 겹쳐도 고정 사본의8개 레코드를 끝까지 읽고 OS 파일을 열지 않는다', (t) => {
    const s = client(t), image = savedStateImage(), records = s.players.records(); records.set(image); const aliased = Buffer.from(records.buffer, records.byteOffset, 976); let paths = 0; const reader = makeClientSavedStateReader({ ...s.input, device: { path: () => { paths++; return s.file; }, exists: () => assert.fail('이미지의 OS 존재 조회'), open: () => assert.fail('이미지의 OS open') }, allocationBytes: () => assert.fail('검증 이미지의 미정 stack 요구') });
    assert.equal(reader.readImage(aliased), 123456789); assert.equal(dword(records, 8 * 180 + 44), 107); assert.equal(dword(s.coreData.records(), 8 * 16), 107); assert.equal(paths, 1); assert.equal(s.fileNames.index, 2); assert.equal(fs.existsSync(path.join(s.root, 'Saves')), false);
});
test('실제 편집 checkpoint의 startup 옵션1은 같은 Client reader의 파일 부재 뒤 벽시각을 읽고 정상 설치한다', (t) => {
    const s = editorCheckpointScene(t, 'new'), disk = files(t), local = s.owner.localStateGlobals, reader = makeClientSavedStateReader({ local, coreData: s.owner.coreDataGlobals, players: s.playerRecords, fort: new ClientFortGlobals(), gameplay: s.owner.gameplayGlobals, fileNames: new RawFileName(), device: disk.device }); let walls = 0; s.config.set('startupStateCheck', 1); s.effects.startup.readSavedState = () => reader.read(); s.effects.startup.wallSeconds = () => { walls++; return 1700000000; };
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.ready, true); assert.equal(walls, 1); assert.equal(local.restoreOwner().value, 0xffffffff); assert.equal(fs.existsSync(path.join(disk.root, 'Saves')), false); }
    finally { s.session.dispose(); }
});
