// C++ 제품 코드로 만든 보조 실행 파일과 Electron 파일 저장 경로를 임시 파일로 양방향 대조한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { createFileStorage } from '../src/platform/file-storage.js';
import { createResetExtensions } from '../src/platform/reset-all.js';
import { Settings } from '../../webpj/www/platform/settings.js';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';

const { OptionsFileStore } = createRequire(import.meta.url)('../main/options-file-store.js'); // 실제 메인 프로세스 파일 저장소다.
const executable = process.argv[2]; // 호출자가 빌드한 C++ 보조 실행 파일이다.
if (!executable || !fs.existsSync(executable)) throw new Error('C++ 교차 검사 실행 파일 경로가 필요합니다.');
// 교차 검사에 쓸 임시 폴더를 시스템 임시 경로 아래에 새로 만든다.
const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-long-press-cross-'));
// 교차 검사에서 양쪽이 함께 읽고 쓰는 options.cfg 경로이며 상위 폴더를 만들어 둔다.
const file = path.join(root, 'Saves', 'options.cfg'); fs.mkdirSync(path.dirname(file));
// 실제 C++ 코드의 성공 종료와 출력값을 검사한다.
function cpp(...args) {
    const result = spawnSync(executable, args, { encoding: 'utf8' });
    assert.equal(result.status, 0, result.stderr || String(result.error)); return result.stdout.trim();
}
// 파일에서 새 Electron 설정 수명을 연다.
function open() {
    const store = new OptionsFileStore(root, { codec }), settings = new Settings({ storage: createFileStorage({ storage: store }) });
    return { store, settings };
}
try {
    // 원문 C++ 쓰기 및 읽기와 Electron의 논리값을 유효·무효·치환 사례에서 비교한다.
    for (const [enabled, duration] of [['0', '1000'], ['1', '1500'], ['2', '3000'], [' 0', ' 1000'], ['0bad', '1250'], ['{missing|0}', '{missing|2500}'], ['2147483648', '999999999999']]) {
        cpp('write', file, enabled, duration);
        // Electron 저장소가 읽은 오른쪽 길게 누르기 설정 두 값을 C++ 읽기 결과와 비교할 문자열이다.
        const { settings } = open(), actual = `${settings.get('longPressRightClick')} ${settings.get('longPressRightClickMs')}`;
        assert.equal(actual, cpp('read', file), `${enabled}/${duration}`);
    }
    const { store, settings } = open(), app = new Netstorm(); // 실제 메뉴 선택을 통해 파일에 기록한다.
    Object.assign(app, { _settings: settings, _mainMenu: {}, _gameData: {}, _resources: {} });
    store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneCrossCheck: '1' } }));
    for (const milliseconds of [1000, 1500, 2000, 2500, 3000]) { // 모든 메뉴 시간 선택지를 C++에서 다시 읽는다.
        app._openTell('Patch1101.SetLongPress(0)'); app._openTell(`Patch1101.SetLongPressMs(${milliseconds})`);
        assert.equal(cpp('read', file), `0 ${milliseconds}`);
    }
    // C++이 만든 options.cfg 바이트를 설정 해석기로 다시 읽기 위한 객체다.
    const config = new Config(new ConfigRegistry()); config.loadBytes(fs.readFileSync(file), decodeOriginalText);
    assert.equal(config.getRaw('DoneCrossCheck'), '1'); config.dispose();
    const calls = []; // 초기화 성공 뒤 종료를 요청하는 실제 확장 순서다.
    createResetExtensions({ resetAll: () => { store.resetAll(); calls.push('reset'); }, quit: () => calls.push('quit') })['settings.resetAll']();
    assert.deepEqual(calls, ['reset', 'quit']);
    // 설정 초기화 뒤 저장소를 새로 열어 재시작 상태의 설정값을 확인한다.
    const restarted = open().settings; assert.equal(restarted.get('longPressRightClick'), 1); assert.equal(restarted.get('longPressRightClickMs'), 1500);
    assert.equal(cpp('read', file), '1 1500');
    process.stdout.write('C++ ↔ Electron 설정 및 초기화 교차 검사 통과\n');
} finally {
    assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-long-press-cross-'));
    fs.rmSync(root, { recursive: true, force: true });
}
