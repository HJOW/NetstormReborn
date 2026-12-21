// 독립 native 바이트 예제·중간 JSON 이행·그룹 보존과 원자 교체 실패를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
import { Settings } from '../../webpj/www/platform/settings.js';
import { availableDifficulty, difficultyChoices, readDifficultyUnlocks } from '../../webpj/www/core/difficulty-option.js';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { createFileStorage } from '../src/platform/file-storage.js';

// 순수 변환기를 주입하므로 검사 때 배포 번들을 만들거나 Electron을 실행하지 않는다.
const require = createRequire(import.meta.url);
const { OptionsFileStore } = require('../main/options-file-store.js');
const { FileKeyValueStore } = require('../main/key-value-store.js');

// 실제 파일 검사는 고유 임시 폴더에만 쓴다. 삭제 직전 절대 부모/접두를 확인한다.
function fixture(t) {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-elec-options-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-elec-options-')); fs.rmSync(root, { recursive: true, force: true }); });
    return root;
}

// 고정 XOR 키를 독립적으로 적용한다. codec의 인코더로 입력 기대값을 만들지 않는다.
function nativeBytes(text) { const key = Buffer.from('mydoghasfleas'); return Buffer.from(text, 'utf8').map((byte, index) => byte ^ key[index % key.length]); }

test('native currentLanguage와 Done*를 읽고 미지 키/주석을 보존한다', (t) => {
    const root = fixture(t), file = path.join(root, 'Saves', 'options.cfg'); fs.mkdirSync(path.dirname(file));
    fs.writeFileSync(file, nativeBytes('mQdsT\r\n// preserve\r\ncurrentLanguage = "korean"\r\nsoundVolume = "3"\r\nDoneTutorial1 = "1"\r\nUnknownNative = "keep"\r\n'));
    const store = new OptionsFileStore(root, { codec });
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.language, 2);
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.soundVolume, 3);
    assert.equal(JSON.parse(store.getItem('netstorm.progress')).values.DoneTutorial1, '1');
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 6, musicVolume: 2 } }));
    const config = new Config(new ConfigRegistry()); config.loadBytes(fs.readFileSync(file), decodeOriginalText);
    assert.equal(config.getRaw('currentLanguage'), 'spanish'); assert.equal(config.getRaw('DoneTutorial1'), '1'); assert.equal(config.getRaw('UnknownNative'), 'keep');
    assert.ok(config.text.includes('// preserve')); config.dispose();
    store.removeItem('netstorm.progress');
    assert.deepEqual(JSON.parse(store.getItem('netstorm.progress')).values, {});
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.musicVolume, 2);
});

test('중간 JSON의 두 그룹을 함께 이행하고 native 존재 후 옛 값을 다시 읽지 않는다', (t) => {
    const root = fixture(t), legacy = new FileKeyValueStore(root);
    legacy.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { soundVolume: 4 } }));
    legacy.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneMigrationProbe: '1' } }));
    legacy.setItem('netstorm.mods.v0', 'mode-data');
    const store = new OptionsFileStore(root, { codec });
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.soundVolume, 4);
    assert.equal(JSON.parse(store.getItem('netstorm.progress')).values.DoneMigrationProbe, '1');
    store.removeItem('netstorm.settings'); store.removeItem('netstorm.progress');
    const restarted = new OptionsFileStore(root, { codec });
    assert.deepEqual(JSON.parse(restarted.getItem('netstorm.settings')).values, {});
    assert.deepEqual(JSON.parse(restarted.getItem('netstorm.progress')).values, {});
    assert.equal(restarted.getItem('netstorm.mods.v0'), 'mode-data');
});

test('UTF-8 BOM 폴백과 CP1252를 구분하고 잘못된 JSON/쓰기 실패는 원본을 보존한다', (t) => {
    // 원문과 같은 CP1252 café/유로 바이트다. UTF-8 바이트로 바꾸면 이 기대값을 통과할 수 없다.
    const plain = Buffer.from('mQdsT\r\nName="caf\xe9 \x80"\r\n', 'latin1'), key = Buffer.from('mydoghasfleas');
    const expected = plain.map((byte, index) => byte ^ key[index % key.length]);
    assert.deepEqual(Buffer.from(codec.encodeOptionsText('mQdsT\r\nName="café €"\r\n')), expected);
    const utf8 = codec.encodeOptionsText('mQdsT\r\nInstallDir="한글😀"\r\n');
    const decoded = Buffer.from(utf8).map((byte, index) => byte ^ key[index % key.length]);
    assert.deepEqual([...decoded.subarray(5, 8)], [239, 187, 191]);
    const root = fixture(t), store = new OptionsFileStore(root, { codec });
    store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneSafe: '1' } }));
    const file = path.join(root, 'Saves', 'options.cfg'), before = fs.readFileSync(file);
    assert.throws(() => store.setItem('netstorm.settings', '{')); assert.deepEqual(fs.readFileSync(file), before);
    const failing = new OptionsFileStore(root, { codec, io: { ...fs, renameSync: () => { throw new Error('replace-denied'); } } });
    assert.throws(() => failing.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { sound: 0 } })), /replace-denied/);
    assert.deepEqual(fs.readFileSync(file), before); assert.deepEqual(fs.readdirSync(path.dirname(file)), ['options.cfg']);
});

test('길게 누르기 설정은 C++ 치환과 전체 문자열 문법을 따르고 선택 전 원문을 보존한다', (t) => {
    const root = fixture(t), file = path.join(root, 'Saves', 'options.cfg'); fs.mkdirSync(path.dirname(file));
    fs.writeFileSync(file, nativeBytes('mQdsT\r\nlongPressRightClick=" 0"\r\nlongPressRightClickMs="{duration}"\r\nduration="1000"\r\nUnknownNative="keep"\r\n'));
    const store = new OptionsFileStore(root, { codec }), storage = createFileStorage({ storage: store }), settings = new Settings({ storage });
    assert.equal(settings.get('longPressRightClick'), 1); assert.equal(settings.get('longPressRightClickMs'), 1000);
    settings.set('sound', 0);
    const config = new Config(new ConfigRegistry()); config.loadBytes(fs.readFileSync(file), decodeOriginalText);
    assert.equal(config.getRaw('longPressRightClick'), ' 0'); assert.equal(config.getRaw('longPressRightClickMs'), '{duration}');
    assert.equal(config.getRaw('UnknownNative'), 'keep'); config.dispose();
});

test('길게 누르기 기본값 선택은 직접 저장하며 다른 설정은 없는 키를 만들지 않는다', (t) => {
    const root = fixture(t), store = new OptionsFileStore(root, { codec }), storage = createFileStorage({ storage: store });
    const settings = new Settings({ storage }), app = new Netstorm(); // 실제 메뉴 Tell 분배와 파일 저장소를 연결한다.
    Object.assign(app, { _settings: settings, _mainMenu: {}, _gameData: {}, _resources: {} });
    settings.set('sound', 0);
    assert.equal(Object.hasOwn(JSON.parse(store.getItem('netstorm.settings')).values, 'longPressRightClick'), false);
    assert.equal(Object.hasOwn(JSON.parse(store.getItem('netstorm.settings')).values, 'longPressRightClickMs'), false);
    assert.equal(app._openTell('Patch1101.SetLongPress(1)'), true);
    assert.equal(app._openTell('Patch1101.SetLongPressMs(1500)'), true);
    const reopened = new Settings({ storage: createFileStorage({ storage: new OptionsFileStore(root, { codec }) }) });
    assert.equal(reopened.get('longPressRightClick'), 1); assert.equal(reopened.get('longPressRightClickMs'), 1500);
    const saved = JSON.parse(store.getItem('netstorm.settings')).values;
    assert.equal(saved.longPressRightClick, 1); assert.equal(saved.longPressRightClickMs, 1500);
});

test('파일 저장이 실패한 선택은 다음 저장 성공 때에도 잃지 않는다', (t) => {
    const root = fixture(t), store = new OptionsFileStore(root, { codec });
    let fail = true; // 첫 게시만 실패시켜 같은 설정 소유자의 재시도를 확인한다.
    const storage = createFileStorage({ storage: { getItem: key => store.getItem(key), removeItem: key => store.removeItem(key), setItem: (key, value) => { if (fail) { fail = false; throw new Error('쓰기 실패'); } store.setItem(key, value); } } });
    const settings = new Settings({ storage }); settings.setExplicit('longPressRightClickMs', 1500);
    assert.equal(settings.persisted, false); settings.set('sound', 0); assert.equal(settings.persisted, true);
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.longPressRightClickMs, 1500);
});

// 기존 Config 구현으로 파일을 다시 읽어 다섯 단계 번호와 공통 해금 키의 호환을 확인한다.
test('난이도 파일 호환: 기존 번호·두 해금·실제 Config 재읽기·Reset All', t => {
    const root = fixture(t), store = new OptionsFileStore(root, { codec }), file = path.join(root, 'Saves', 'options.cfg'); // 검사 전용 실제 파일이다.
    // 각 단계는 같은 원문 파일에 기록하고 별도 Config와 Settings 객체로 읽는다.
    for (const level of [4, 1, 2, 3, 5]) {
        store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { difficulty: level, difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1, skirmishAi2Diff: level } }));
        const native = new Config(new ConfigRegistry()); native.loadBytes(fs.readFileSync(file), decodeOriginalText); // CPP와 같은 Config 문법/저장 해석이다.
        try { assert.equal(Number(native.getRaw('difficulty')), level); assert.equal(Number(native.getRaw('difficultyVeryEasyUnlocked')), 1); assert.equal(Number(native.getRaw('difficultyVeryHardUnlocked')), 1); assert.equal(Number(native.getRaw('skirmishAi2Diff')), level); } finally { native.dispose(); }
        const reloaded = new Settings({ storage: new OptionsFileStore(root, { codec }) }), unlocks = readDifficultyUnlocks(key => reloaded.get(key)); // 같은 파일의 새 수명이다.
        assert.equal(reloaded.get('difficulty'), level); assert.equal(reloaded.get('skirmishAi2Diff'), level);
        assert.deepEqual(difficultyChoices(level, unlocks).filter(choice => choice.checked).map(choice => choice.number), [level]);
    }
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { difficulty: 5, difficultyVeryEasyUnlocked: 0, difficultyVeryHardUnlocked: 0 } }));
    const locked = new Settings({ storage: new OptionsFileStore(root, { codec }) }); // 잠긴 저장값은 표시/실행에서 보통으로 해석한다.
    assert.equal(availableDifficulty(locked.get('difficulty'), readDifficultyUnlocks(key => locked.get(key))), 2);
    store.resetAll();
    const reset = new Settings({ storage: new OptionsFileStore(root, { codec }) }); // 늦은 쓰기는 원래 저장소의 가드가 차단한다.
    assert.deepEqual(readDifficultyUnlocks(key => reset.get(key)), { veryEasy: false, veryHard: false });
    assert.equal(availableDifficulty(reset.get('difficulty')), 2);
});
