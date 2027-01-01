// 실제 Client 이름/Guide·같은 외곽 Session/전체 Fort snapshot·파일 장치의 설치와 변경을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { ClientFortGlobals } from '../../webpj/www/core/client-fort-globals.js';
import { ClientCampaignGuide } from '../../webpj/www/core/client-campaign-guide.js';
import { encodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
import { SessionEditorFortNames } from '../../webpj/www/editor/session-editor-fort-names.js';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { SoloMapCatalog } from '../../webpj/www/editor/solo-map-catalog.js';
import { bindSessionFortFileSave } from '../../webpj/www/editor/session-fort-file-save.js';
import { decodeEditorManagerName } from '../../webpj/www/editor/new-fort-manager-devices.js';
import { editorCheckpointScene } from './editor-session-support.mjs';

// 실제 고정 이름 버퍼를 입력으로 작성하며 부모의 기대 출력은 계산하지 않는다.
function nameInput(target, value) { const bytes = encodeOriginalText(value); target.set(bytes); target[bytes.length] = 0; }
// 기존 장면의 파일 경로 callback도 실제 Client 이름을 매번 읽도록 연결한다.
// 제품의 편집 작업본처럼 대소문자만 다른 실제 파일 이름을 찾는다. Windows에서는 어느 이름이든 같은 파일이다. (2026-12-28 E3041)
function sameName(files, file) { const directory = path.posix.dirname(file); try { return directory + '/' + (fs.readdirSync(files.resolvePath(directory)).find((name) => name.toLowerCase() === path.posix.basename(file).toLowerCase()) ?? path.posix.basename(file)); } catch { return file; } }
// 지정한 현재·대기 요새 이름으로 편집 파일 이름 장치와 목록을 갖춘 장면을 만든다.
function scene(t, current = '', pending = 'Selected', existing = false) {
    const s = editorCheckpointScene(t, 'new'), names = new ClientFortGlobals(), guide = new ClientCampaignGuide(s.config, s.owner.gameplayGlobals, s.playerRecords, s.owner.world.storage); nameInput(names.currentBytes(), current); nameInput(names.pendingBytes(), pending);
    Object.defineProperties(s.names, { current: { get: () => names.current() }, pending: { get: () => names.pending() } }); s.config.set('newFort', 'DefaultChoice');
    const device = new SessionEditorFortNames(s.owner, names, s.config, s.checkpoint, s.files, { refreshTitle: () => s.events.push('name-title'), assertion: (line) => { throw new Error('이름 진단:' + line); } });
    const catalog = new SoloMapCatalog({ pathSpec: (key, name) => s.config.pathSpec(key, name), fileSpecKey: () => names.selectedFileSpec(), readFile: (file) => s.files.read(sameName(s.files, file.replaceAll('\\', '/'))), typeCount: () => s.owner.core.types.length, allocationBytes: (bytes) => bytes.fill(0) });
    s.effects.fort = { ...s.effects.fort, ...device.checkpointEffects(catalog, guide) }; s.effects.invalid.isDefaultName = () => device.isDefaultName(); s.owner.services.fortMission = { current: () => guide.current() ? 1 : 0 };
    if (existing) s.files.prepare('d/' + current.toLowerCase() + '.fort', s.original); return { ...s, names, guide, catalog, device };
}
// Guide/메타 Template을 먼저 반납한 뒤 같은 Session을 닫는다.
function close(s) { s.guide.dispose(); s.catalog.dispose(); s.session.dispose(); }
// 실제 State 공통 확정/다음4 뒤 E1561 공개 장치를 사용한다. DOM과 게임 프레임은 만들지 않는다.
function commit(s) {
    const local = s.owner.localStateGlobals, blocks = local.state(), ui = makeSessionEditorInstallUi(s.owner, s.checkpoint); blocks.current[0] = 1;
    const state = new RawLocalMissionState(blocks, { player: s.owner.playerState }, { logState: (number) => s.events.push(['state', number]), assertion: () => { throw new Error('이름 시험의 예상 밖 State 진단'); }, invalidState: () => { throw new Error('이름 시험의 예상 밖 State'); }, parentState: () => { ui.prepare(local, s.inputQueue, { hud: (command) => s.events.push(['hud', command]), wallSeconds: () => 100, requestMusic: (name) => s.events.push(['music', name]), fortPalette: () => s.events.push('palette'), islandCount: () => s.owner.islands.count }, () => {}); return LocalMissionParentResult.Commit; } }); state.run(); ui.commit(local); assert.equal(s.session.loaded, true);
}

test('실제 현재/예약 이름이 다른 신규 checkpoint는 전체 이름 선택·현재 파일/Config·같은 Client dirty를 사용한다', (t) => {
    const s = scene(t);
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.names.current(), 'Selected'); assert.equal(s.names.pending(), 'Selected'); assert.equal(s.names.catalogDirty().value, 2); assert.equal(s.config.get('lastEditFort'), 'Selected'); assert.ok(s.files.exists('d/selected.fort')); assert.equal(decodeEditorManagerName(s.owner.templateStorage.name(1)), s.files.resolvePath('d/selected.fort')); assert.equal(s.owner.loaded, false); s.session.dispose(); assert.throws(() => s.device.set('Late'), /미연결|수명/u); assert.equal(s.names.current(), 'Selected'); }
    finally { close(s); }
});
test('실제 전체 기존 World의 이름 변경은 같은 manager/State를 저장한 뒤 옛 작업 파일만 삭제한다', (t) => {
    const s = scene(t, 'Old', 'Old', true);
    try {
        s.checkpoint.install(s.effects, { value: 0 }, s.files); commit(s); const manager = new DataView(s.owner.templateStorage.headers().buffer).getUint32(20, true), state = s.owner.templateState.get(1); state[12] ^= 0x53; const mark = state[12];
        s.config.set('fortSpec', s.sourceRoot.replaceAll('\\', '/') + '/d/{local.1}.fort'); const names = new SessionEditorFortNames(s.owner, s.names, s.config, s.checkpoint, s.files, { refreshTitle: () => {}, resolve: (configured) => s.files.resolvePath('d/' + path.basename(configured).toLowerCase()) });
        names.set('New'); assert.equal(s.names.current(), 'New'); assert.equal(s.names.pending(), 'Old'); assert.equal(s.files.exists('d/old.fort'), false); assert.equal(s.files.exists('d/new.fort'), true); assert.equal(new DataView(s.owner.templateStorage.headers().buffer).getUint32(20, true), manager); assert.equal(s.owner.templateState.get(1)[12], mark); assert.equal(s.config.get('lastEditFort'), 'New'); assert.equal(s.owner.loaded, true); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'original.fort')), s.original);
    } finally { close(s); }
});
test('새 이름 Notify 저장 실패는 실제 current/manager 변경을 남기고 옛 파일 삭제·제목/dirty 갱신을 실행하지 않는다', (t) => {
    const s = scene(t, 'Before', 'Before', true);
    try {
        s.checkpoint.install(s.effects, { value: 0 }, s.files); const writer = s.files.writer(), write = writer.write, dirty = s.names.catalogDirty().value; writer.write = (name, bytes) => { if (name.toLowerCase().endsWith('after.fort')) throw new Error('새 이름 실제 저장 실패'); write(name, bytes); }; bindSessionFortFileSave(s.owner, { value: 0 }, writer);
        assert.throws(() => s.device.set('After'), /새 이름 실제 저장 실패/u); assert.equal(s.names.current(), 'After'); assert.equal(decodeEditorManagerName(s.owner.templateStorage.name(1)), s.files.resolvePath('d/after.fort')); assert.ok(s.files.exists('d/before.fort')); assert.equal(s.files.exists('d/after.fort'), false); assert.equal(s.names.catalogDirty().value, dirty); assert.equal(s.config.get('lastEditFort'), 'Before'); assert.equal(s.events.includes('name-title'), false);
    } finally { close(s); }
});
test('활성 실제 Guide에서 kind0 대상으로 바꾸면 Guide/미션 Config를 해제한 뒤 실제 편집 checkpoint를 설치한다', (t) => {
    const s = scene(t, 'Old', 'Ordinary'), ordinary = Buffer.from(s.original), state = 2 + ordinary.readUInt16LE(2) + 2; ordinary[state + 17] = 0; s.files.prepare('d/ordinary.fort', ordinary);
    try {
        s.guide.begin('Tutorial1'); assert.ok(s.guide.current()); assert.equal(s.owner.core.bridgeState.mission, true);
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.guide.current(), null); assert.equal(s.owner.core.bridgeState.mission, false); assert.equal(s.names.current(), 'Ordinary'); assert.equal(s.config.get('global.inMission'), '0'); assert.equal(s.checkpoint.state.ready, true);
    } finally { close(s); }
});
test('읽기 전용 표시의 이전 manager는 원래 파일을 남기고 정상 World 뒤 설치 snapshot으로 새 파일을 저장한다', (t) => {
    const s = scene(t, 'Kept', 'Kept', true);
    try { s.checkpoint.install(s.effects, { value: 0 }, s.files); const before = s.files.read('d/kept.fort'); new DataView(s.owner.templateStorage.headers().buffer).setUint32(28, 1, true); s.device.set('Copy'); assert.deepEqual(s.files.read('d/kept.fort'), before); assert.ok(s.files.read('d/copy.fort').length); assert.equal(new DataView(s.owner.templateStorage.headers().buffer).getUint32(28, true), 0); assert.equal(s.names.current(), 'Copy'); assert.equal(s.owner.loaded, false); }
    finally { close(s); }
});
test('빈/점 시작 이름의 기본 선택도 같은 Config.PathSpec와 실제 전체 이름 부모를 사용한다', (t) => {
    const s = scene(t, '.Hidden', '.Hidden');
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.names.current(), 'DefaultChoice'); assert.equal(s.names.pending(), '.Hidden'); assert.equal(s.device.isDefaultName(), 1); s.config.set('newFort', 'Other'); assert.equal(s.device.isDefaultName(), 0); assert.ok(s.files.exists('d/defaultchoice.fort')); }
    finally { close(s); }
});
