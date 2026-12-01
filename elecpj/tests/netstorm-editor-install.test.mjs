// 실제 앱/World/이름/Guide와 실제 main-preload-renderer 보호 파일 경계로 편집 checkpoint를 설치한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { prepareNativeFortState } from '../src/editor/native-fort-state.js';
import { makeNetstormEditorServices, makeNetstormEditorCheckpoint } from '../src/editor/netstorm-editor-install.js';
import { CampaignGameWorld } from '../../webpj/www/core/campaign-game-world.js';
import { setPendingFortName } from '../src/editor/fort-selection.js';

// 고정 사용자 저장 파일의 실제 main 장치를 창 없이 빌린다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// 먼저 준비한 실제 앱을 같은 GameWorld/Client 서비스와 전체 workspace checkpoint에 연결한다.
function scene(t, name = 'TEST01', startup = 0, change = () => {}) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t), { app, context, devices, editor } = native;
    app._gameData.set('startupStateCheck', startup); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default');
    setPendingFortName(app._clientFort.pendingBytes(), new TextEncoder().encode(name + '\0'), () => assert.fail('예상 밖 이름 진단'));
    context.local.state().current[0] = 1; context.local.state().phase[0] = 3; prepareNativeFortState(true, context, devices);
    const services = makeNetstormEditorServices(app, context), configure = services.worldInstall.configureOwner; let owner;
    services.worldInstall.configureOwner = (current) => { configure(current); owner = current; }; // 실제 World가 조립하는 같은 내부 owner만 후속 파일 장치에 빌린다.
    const world = new CampaignGameWorld(app._gameAssets, app._gameData.files, { sections: [] }, name, services, { x: 1280, y: 720 }); app._campaignWorld = world; context.gameplay.bindRuntimeOwner(world.session(), world);
    const savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose()); const controls = { editor, savedState }; change({ io, native, app, owner, controls });
    const install = makeNetstormEditorCheckpoint(app, owner, services.worldInstall.state, io.files, controls); t.after(() => install.dispose());
    return { ...io, ...native, owner, world, install, savedState };
}

test('실제 앱의 기존 TEST01은 보호 원본을 유지하고 같은 이름/Guide/World/파일에 설치한다', (t) => {
    const s = scene(t);
    try {
        assert.equal(s.install.install(), true); assert.equal(s.app._clientFort.current(), 'TEST01'); assert.equal(s.app._clientFort.pending(), 'TEST01'); assert.equal(s.app._clientGuide.current(), null);
        assert.equal(s.install.checkpoint.state.ready, true); assert.equal(s.owner.runtime.ready, true); assert.equal(s.owner.loaded, false); assert.equal(s.world.preparingInstallation, true); assert.ok(s.world.session().world().objects().length > 0);
        assert.equal(s.app._gameData.get('lastEditFort'), 'TEST01'); assert.ok(s.files.work.existsReadable('d/TEST01.fort')); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original); assert.ok(s.app._root.ownerDocument.title.includes('TEST01'));
    } finally { s.world.dispose(); s.app._campaignWorld = null; }
});

test('실제 앱의 신규 지도는 같은 등록/CRT·변환표·보호 namespace에 전체 자료를 쓴다', (t) => {
    const s = scene(t, 'FreshEditor');
    try {
        assert.equal(s.install.install(), true); assert.equal(s.install.checkpoint.state.alternate, 1); assert.equal(s.app._clientFort.current(), 'FreshEditor'); assert.equal(s.owner.fortTypeConversion, s.editor.fortTypeConversion); assert.equal(s.owner.playerRecords, s.app._clientPlayers);
        assert.equal(s.app._clientSubscriber.mySubscriber().value, 12345); assert.ok(s.files.work.read('d/FreshEditor.fort').length > 100); assert.equal(s.owner.loaded, false); assert.equal(s.install.checkpoint.world.state.ready, true); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original);
    } finally { s.world.dispose(); s.app._campaignWorld = null; }
});

test('비영 startup도 실제 고정 사용자 파일의 부재를 읽고 정상 checkpoint를 완료한다', (t) => {
    const s = scene(t, 'FreshStartup', 1);
    try {
        assert.equal(s.savedState.exists(), 0); assert.equal(s.install.install(), true); assert.equal(s.install.checkpoint.state.ready, true); assert.equal(s.owner.loaded, false); assert.equal(fs.existsSync(path.join(s.metadataRoot, 'Saves')), false);
    } finally { s.world.dispose(); s.app._campaignWorld = null; }
});

test('원문 미등록 sentinel의 실제 신규 앱은 같은 Client CRT와 Config 등록 부모를 사용한다', (t) => {
    const s = scene(t, 'GuestEditor', 0, ({ app }) => { app._gameData.set('registeredSubId', -1); });
    try {
        assert.equal(s.install.install(), true); const subscriber = s.app._clientSubscriber.mySubscriber().value;
        assert.ok(subscriber > 0); assert.notEqual(subscriber, 0xffffffff); assert.equal(s.app._clientRandom.subscriberIdInitialized, 1); assert.equal(Number(s.app._gameData.get('registerdSubId')) >>> 0, subscriber); assert.equal(s.owner.randomGlobals, s.app._clientRandom);
    } finally { s.world.dispose(); s.app._campaignWorld = null; }
});

test('손상 작업 파일의 실제 이름/종류 조회와 거부는 기본 신규 맵으로 이어지고 원본을 보존한다', (t) => {
    const s = scene(t, 'BrokenEditor', 0, ({ io }) => { io.files.work.prepare('d/BrokenEditor.fort', Uint8Array.of(1, 2, 3, 4)); });
    try {
        assert.equal(s.install.install(), true); assert.equal(s.app._clientFort.current(), 'Default'); assert.equal(s.install.checkpoint.state.alternate, 1); assert.equal(s.files.work.existsReadable('d/BrokenEditor.fort'), 0); assert.ok(s.files.work.existsReadable('d/Default.fort')); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original);
    } finally { s.world.dispose(); s.app._campaignWorld = null; }
});

test('늦은 실제 저장 reader 경계 실패는 이미 설치한 World/파일과 같은 Client를 보존한다', (t) => {
    const s = scene(t, 'LateReader', 1, ({ controls }) => { controls.savedState.path = () => { throw new Error('고정 사용자 경로 중단'); }; });
    try {
        assert.throws(() => s.install.install(), /고정 사용자 경로 중단/); assert.equal(s.install.checkpoint.state.ready, false); assert.equal(s.install.checkpoint.state.running, false); assert.equal(s.install.checkpoint.world.state.ready, true); assert.equal(s.owner.runtime.ready, true); assert.equal(s.owner.loaded, false); assert.ok(s.files.work.existsReadable('d/LateReader.fort'));
    } finally { s.world.dispose(); s.app._campaignWorld = null; }
});
