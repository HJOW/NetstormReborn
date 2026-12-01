// 실제 외곽 Session과 보호 작업 파일에서 기존/신규 checkpoint를 실행한다. 창/게임 프레임은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { makeExistingEditorWorldInstall } from '../src/editor/existing-editor-world-install.js';
import { makeSessionEditorCheckpoint } from '../src/editor/session-editor-checkpoint.js';
import { EditorFortFileDevices } from '../src/editor/editor-fort-file-devices.js';
import { decodeEditorManagerName } from '../src/editor/new-fort-manager-devices.js';
import { RawCampaignSession } from '../../webpj/www/core/raw-campaign-session.js';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { GameData } from '../../webpj/www/assets/game-data.js';
import { SoundList } from '../../webpj/www/audio/sound-list.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSubscriberGlobals } from '../../webpj/www/core/client-subscriber-globals.js';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { ClientCoreDataGlobals } from '../../webpj/www/core/client-core-data-globals.js';
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js';
import { RawFortBadgesGlobals } from '../../webpj/www/core/raw-fort-badges-globals.js';
import { configParseLong } from '../../webpj/www/assets/config.js';
import { InputQueue } from '../../webpj/www/core/input-queue.js';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { DATA_ROOT, readData, readDataMap } from '../../webpj/tests/helpers.mjs';

// 보호 자산은 프로세스에서 한 번 읽고 실제 Session마다 자기 Client 저장소를 만든다.
const capture = realCaptureAssets(), game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL'))), manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const configFiles = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));
const { EditorFiles } = createRequire(import.meta.url)('../main/editor-files.js');
// UI의 NUL 문자열만 관측/서식화하며 게임 계산은 실제 모듈에 맡긴다.
const encode = (text) => new TextEncoder().encode(text + '\0'), decode = (value) => typeof value === 'string' ? value : new TextDecoder().decode(value.subarray(0, value.indexOf(0)));
// 실제 Client/Config·파일 namespace·전체 외곽 생성자와 checkpoint 장치를 구성한다.
function scene(t, kind = 'existing') {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-editor-checkpoint-')), sourceRoot = path.join(root, 'protected'), workRoot = path.join(root, '작업본'); fs.mkdirSync(sourceRoot); fs.mkdirSync(workRoot);
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-editor-checkpoint-')); fs.rmSync(root, { recursive: true }); });
    const original = fs.readFileSync(new URL('../../originals/d/TEST01.fort', import.meta.url)); fs.writeFileSync(path.join(sourceRoot, 'original.fort'), original);
    const files = new EditorFiles(workRoot, { protectedRoots: [sourceRoot] }), source = new EditorFiles(sourceRoot, { readOnly: true }), config = GameData.build({ files: configFiles, language: 'english' }), names = { current: '한글지도', pending: '한글지도' }, events = [];
    config.set('fortSpec', 'd/{local.1}.fort'); config.set('startupStateCheck', 0); config.set('registeredSubId', 12345);
    const devices = new EditorFortFileDevices(files, source, config, { currentName: () => names.current, selectFileSpec: () => {}, fileSpecKey: () => 'fortSpec', assertion: (line) => { throw new Error('경로 진단:' + line); } });
    const file = devices.currentPath(); if (kind === 'existing') files.prepare(file, original); else if (kind === 'invalid') files.prepare(file, Uint8Array.of(1, 2, 3, 4));
    const inputQueue = new InputQueue(), extension = makeExistingEditorWorldInstall(), configure = extension.configureOwner, randomGlobals = new ClientRandomGlobals(), subscriberGlobals = new ClientSubscriberGlobals(), playerRecords = new ClientPlayerRecords(), coreDataGlobals = new ClientCoreDataGlobals(); playerRecords.bindCoreData(coreDataGlobals); let owner;
    extension.configureOwner = (current) => { configure(current); owner = current; }; // 신뢰한 설치 훅이 같은 실제 owner를 내부 조립에만 빌린다.
    const setConfig = (key, value) => { events.push(['config', key]); config.set(key, decode(value)); };
    const session = new RawCampaignSession(game, { read: () => { throw new Error('checkpoint 밖 VFS 읽기'); } }, { sections: [] }, 'thewarbegins', {
        worldInstall: extension, unixSeconds: () => 1700000000, soundNames: new SoundList(), randomGlobals, subscriberGlobals, playerRecords, coreDataGlobals, fortTypeConversion: new FortTypeConversionStorage(), fortBadges: new RawFortBadgesGlobals(),
        templateStateBytes: (bytes) => { bytes.fill(0); }, fortMission: { current: () => 0 }, fortTechnologyUi: () => { events.push('rank'); }, refreshSp: () => { events.push('sp'); },
        editorPlayerUi: { translate: encode, format: (capacity, text, number) => { assert.equal(capacity, 30); return encode(decode(text).replace('%d', String(number))); } },
        subscriber: { readRegistered: (key, current) => { current.subscriber = configParseLong(config.get(key)); return true; } },
        install: { setConfig, refreshWindowTitle: () => { events.push('title'); }, resetCamera: () => { events.push('camera'); } }, ownership: { refreshProduction: () => { events.push('production'); }, themeMode: () => 0 },
        production: { allocationBytes: (bytes) => { bytes.fill(0); }, effects: { configInt: (key) => configParseLong(config.get(key) ?? '0') } }, construction: { refresh: () => { events.push('construction'); } }, deletion: { selected: () => 0 }, player: { log: (...args) => { events.push(args); } },
        assets: { postPop: { playImpactSound: (...args) => { events.push(['impact', ...args]); } }, queueCommand: (command, first, second) => inputQueue.pushCommand(command, first, second) },
        sound: { wallSeconds: () => 0, play: (sound) => sound, playOnceAt: (x, y, sound) => sound, playLoopAt: (x, y, current, sound) => current || sound, stop: () => {}, isPlaying: () => 0 },
    });
    const effects = {
        fort: { currentName: () => names.current, pendingName: () => names.pending, compare: (a, b) => a !== b, missionName: () => false, closeGuide: () => { owner.core.bridgeState.mission = false; }, setName: (name) => { names.current = name; }, defaultName: () => { names.current = names.pending = 'Default'; }, setConfig },
        file: { path: () => devices.currentPath(), exists: (name) => devices.exists(name), title: owner.services.install.refreshWindowTitle, assertion: (line) => { throw new Error('파일 진단:' + line); } },
        load: devices.bindLoad({ wrongName: () => { throw new Error('현재 이름 불일치'); }, tooManyTypes: () => { throw new Error('현재 TYPE 수 범위'); }, rejectFile: (name) => { events.push('reject'); files.remove(decodeEditorManagerName(name)); } }),
        invalid: { log: (...args) => { events.push(args); }, isDefaultName: () => names.current === 'Default', erase: (name) => files.remove(name) }, startup: { configInt: (key) => configParseLong(config.get(key)) },
    };
    const checkpoint = makeSessionEditorCheckpoint(owner, extension.state); return { owner, session, checkpoint, effects, files, file, sourceRoot, original, config, names, events, playerRecords, inputQueue };
}

test('실제 기존 fort 전체 checkpoint는 같은 파일/World/Deck/snapshot/State/Player를 설치하고 loaded를 앞당기지 않는다', (t) => {
    const s = scene(t);
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.ready, true); assert.equal(s.checkpoint.state.running, false); assert.equal(s.owner.loaded, false); assert.equal(s.checkpoint.world.state.ready, true); assert.equal(s.owner.objectState.loadingDepth, 0); assert.ok(s.owner.player.technology(8)); assert.equal(s.config.get('lastEditFort'), s.names.current); assert.equal(s.owner.templateState.get(1)[0] & 1, 0); assert.ok(s.files.read(s.file).length); assert.ok(s.inputQueue.size > 0); assert.ok(s.events.some((event) => Array.isArray(event) && event[0] === 'impact')); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'original.fort')), s.original); assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /한 번/u); }
    finally { s.session.dispose(); }
    const lease = s.playerRecords.acquire(); lease.adoptCurrent(); lease.release();
});

test('파일 부재의 신규 checkpoint는 실제 manager/초기자료 뒤 alternate1과 빈 편집 월드를 설치한다', (t) => {
    const s = scene(t, 'new');
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.alternate, 1); assert.equal(s.checkpoint.state.ready, true); assert.equal(s.owner.templateState.get(1)[17], 2); assert.equal(s.owner.globals.mySubscriber, 12345); assert.ok(s.files.existsReadable(s.file)); assert.equal(s.owner.loaded, false); }
    finally { s.session.dispose(); }
});

test('손상 작업 파일은 실제 거부/clear/기본 이름 반복 뒤 신규 checkpoint로 이어지고 보호 사본을 보존한다', (t) => {
    const s = scene(t, 'invalid');
    try {
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.alternate, 1); assert.equal(s.names.current, 'Default'); assert.equal(s.config.get('lastEditFort'), 'Default'); assert.ok(s.events.includes('reject')); assert.equal(s.files.existsReadable(s.file), 0); assert.ok(s.files.existsReadable('d/default.fort')); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'original.fort')), s.original);
    } finally { s.session.dispose(); }
});

test('World 중단은 앞선 실제 파일/Player/State를 남기고 동기 guard만 반납하며 재설치와 잘못된 완료를 거부한다', (t) => {
    const s = scene(t), create = s.owner.player.create.bind(s.owner.player); let player = 0;
    try {
        s.owner.player.create = (owner) => { player = create(owner); throw new Error('실제 Player 생성 뒤 중단'); };
        assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /실제 Player 생성 뒤 중단/u); assert.ok(player); assert.equal(s.owner.player.currentTechnology(), player); assert.equal(s.checkpoint.state.running, false); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.checkpoint.world.state.started, true); assert.equal(s.owner.runtime.ready, false); assert.equal(s.owner.templateState.get(1)[0] & 1, 1); assert.equal(s.owner.objectState.loadingDepth, 1); assert.ok(s.files.read(s.file).length); assert.equal(s.owner.loaded, false); assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /한 번/u);
    } finally { s.session.dispose(); }
    const lease = s.playerRecords.acquire(); lease.adoptCurrent(); lease.release();
});

test('파일 뒤 미션 요청은 실제 파일/Subscriber 효과만 남기고 World/checkpoint 완료로 세지 않는다', (t) => {
    const s = scene(t); let requests = 0;
    try {
        s.owner.core.bridgeState.mission = true; s.effects.fort.requestMission = () => { requests++; };
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), false); assert.equal(requests, 1); assert.equal(s.checkpoint.state.running, false); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.checkpoint.world.state.started, false); assert.equal(s.owner.runtime.ready, false); assert.equal(s.owner.templateState.get(1)[0] & 1, 1); assert.equal(s.owner.loaded, false);
    } finally { s.session.dispose(); }
});

test('비영 startup 옵션의 실제 reader 누락은 뒤늦게 거부하고 이미 끝난 World/저장 및 닫힌 snapshot 범위를 보존한다', (t) => {
    const s = scene(t, 'new');
    try {
        s.config.set('startupStateCheck', 1); assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /readSavedState/u); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.checkpoint.state.running, false); assert.equal(s.checkpoint.world.state.ready, true); assert.equal(s.owner.runtime.ready, true); assert.equal(s.owner.templateState.get(1)[0] & 1, 0); assert.ok(s.files.existsReadable(s.file)); assert.equal(s.owner.loaded, false); assert.throws(() => s.owner.snapshotFortBody(1), /설치\/슬롯 계약/u);
    } finally { s.session.dispose(); }
    const lease = s.playerRecords.acquire(); lease.adoptCurrent(); lease.release();
});
