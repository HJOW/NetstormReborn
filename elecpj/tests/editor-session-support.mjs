// 실제 외곽 Session과 보호 작업 파일에서 기존/신규 checkpoint를 실행한다. 창/게임 프레임은 실행하지 않는다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { makeSessionEditorCheckpoint } from '../../webpj/www/editor/session-editor-checkpoint.js';
import { EditorFortFileDevices } from '../../webpj/www/editor/editor-fort-file-devices.js';
import { decodeEditorManagerName } from '../../webpj/www/editor/new-fort-manager-devices.js';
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
// constructSession은 같은 생성자 인자를 실제 GameWorld가 소유하는 Session에 연결할 때만 교체한다.
export function editorCheckpointScene(t, kind = 'existing', additionalServices = {}, constructSession = (...args) => new RawCampaignSession(...args)) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-editor-checkpoint-')), sourceRoot = path.join(root, 'protected'), workRoot = path.join(root, '작업본'); fs.mkdirSync(sourceRoot); fs.mkdirSync(workRoot);
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-editor-checkpoint-')); fs.rmSync(root, { recursive: true }); });
    const original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url)); fs.writeFileSync(path.join(sourceRoot, 'original.fort'), original);
    const files = new EditorFiles(workRoot, { protectedRoots: [sourceRoot] }), source = new EditorFiles(sourceRoot, { readOnly: true }), config = GameData.build({ files: configFiles, language: 'english' }), names = { current: '한글지도', pending: '한글지도' }, events = [];
    config.set('fortSpec', 'd/{local.1}.fort'); config.set('startupStateCheck', 0); config.set('registeredSubId', 12345);
    const devices = new EditorFortFileDevices(files, source, config, { currentName: () => names.current, selectFileSpec: () => {}, fileSpecKey: () => 'fortSpec', assertion: (line) => { throw new Error('경로 진단:' + line); } });
    const file = devices.currentPath(); if (kind === 'existing') files.prepare(file, original); else if (kind === 'invalid') files.prepare(file, Uint8Array.of(1, 2, 3, 4));
    const inputQueue = new InputQueue(), extension = makeExistingEditorWorldInstall(), randomGlobals = new ClientRandomGlobals(), subscriberGlobals = new ClientSubscriberGlobals(), playerRecords = new ClientPlayerRecords(), coreDataGlobals = new ClientCoreDataGlobals(); playerRecords.bindCoreData(coreDataGlobals); let owner;
    const setConfig = (key, value) => { events.push(['config', key]); config.set(key, decode(value)); };
    // 함수형 추가 입력은 실제 Client를 먼저 준비해 같은 owner들을 외곽 생성자에 전달하는 시험에 사용한다.
    const selectedServices = typeof additionalServices === 'function' ? additionalServices({ game, randomGlobals, subscriberGlobals, playerRecords, coreDataGlobals }) : additionalServices;
    const selectedExtension = selectedServices.worldInstall ?? extension, selectedConfigure = selectedExtension.configureOwner;
    selectedExtension.configureOwner = (current) => { selectedConfigure(current); owner = current; };
    const session = constructSession(game, { read: () => { throw new Error('checkpoint 밖 VFS 읽기'); } }, { sections: [] }, 'thewarbegins', {
        worldInstall: extension, unixSeconds: () => 1700000000, soundNames: new SoundList(), randomGlobals, subscriberGlobals, playerRecords, coreDataGlobals, fortTypeConversion: new FortTypeConversionStorage(), fortBadges: new RawFortBadgesGlobals(),
        templateStateBytes: (bytes) => { bytes.fill(0); }, fortMission: { current: () => 0 }, fortTechnologyUi: () => { events.push('rank'); }, refreshSp: () => { events.push('sp'); },
        editorPlayerUi: { translate: encode, format: (capacity, text, number) => { assert.equal(capacity, 30); return encode(decode(text).replace('%d', String(number))); } },
        subscriber: { readRegistered: (key, current) => { current.subscriber = configParseLong(config.get(key)); return true; } },
        install: { setConfig, refreshWindowTitle: () => { events.push('title'); }, resetCamera: () => { events.push('camera'); } }, ownership: { refreshProduction: () => { events.push('production'); }, themeMode: () => 0 },
        production: { allocationBytes: (bytes) => { bytes.fill(0); }, effects: { configInt: (key) => configParseLong(config.get(key) ?? '0') } }, construction: { refresh: () => { events.push('construction'); } }, deletion: { selected: () => 0 }, player: { log: (...args) => { events.push(args); } },
        assets: { postPop: { playImpactSound: (...args) => { events.push(['impact', ...args]); } }, queueCommand: (command, first, second) => inputQueue.pushCommand(command, first, second) },
        sound: { wallSeconds: () => 0, play: (sound) => sound, playOnceAt: (x, y, sound) => sound, playLoopAt: (x, y, current, sound) => current || sound, stop: () => {}, isPlaying: () => 0 },
        ...selectedServices,
    });
    const effects = {
        fort: { currentName: () => names.current, pendingName: () => names.pending, compare: (a, b) => a !== b, missionName: () => false, closeGuide: () => { owner.core.bridgeState.mission = false; }, setName: (name) => { names.current = name; }, defaultName: () => { names.current = names.pending = 'Default'; }, setConfig },
        file: { path: () => devices.currentPath(), exists: (name) => devices.exists(name), title: owner.services.install.refreshWindowTitle, assertion: (line) => { throw new Error('파일 진단:' + line); } },
        load: devices.bindLoad({ wrongName: () => { throw new Error('현재 이름 불일치'); }, tooManyTypes: () => { throw new Error('현재 TYPE 수 범위'); }, rejectFile: (name) => { events.push('reject'); files.remove(decodeEditorManagerName(name)); } }),
        invalid: { log: (...args) => { events.push(args); }, isDefaultName: () => names.current === 'Default', erase: (name) => files.remove(name) }, startup: { configInt: (key) => configParseLong(config.get(key)) },
    };
    const checkpoint = makeSessionEditorCheckpoint(owner, selectedExtension.state); return { owner, session, checkpoint, effects, files, file, sourceRoot, original, config, names, events, playerRecords: owner.playerRecords, inputQueue };
}

