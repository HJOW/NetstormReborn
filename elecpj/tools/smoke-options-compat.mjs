// cpppj 실제 저장 → Electron 읽기/쓰기 → cpppj 재해독/재저장의 파일 왕복을 검사한다. 게임 창은 띄우지 않는다.
// 사용: 먼저 tools/native-options-oracle을 CMake Release로 빌드한 뒤 node elecpj/tools/smoke-options-compat.mjs [oracle.exe].
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

// 빌드한 순수 변환 번들과 실제 메인 프로세스 저장소를 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const oracle = path.resolve(process.argv[2] || path.join(root, 'out', 'options-oracle', 'Release', 'options-oracle.exe'));
const output = fs.mkdtempSync(path.join(root, 'out', 'options-compat-'));
const { OptionsFileStore } = createRequire(import.meta.url)('../main/options-file-store.js');
const report = { output, oracle, ok: false };

// 현재 cpppj 라이브러리의 실제 API만 호출하는 콘솔 도구다. 주소/네트워크/게임 실행은 없다.
function native(...args) { return execFileSync(oracle, args, { windowsHide: true, encoding: 'utf8', timeout: 60000 }); }
// 콘솔 코드 페이지와 무관한 C++ hex 출력을 UTF-8로 되돌린다.
function nativeValues(file) { return Object.fromEntries(native('read', file).trim().split(/\r?\n/u).map((line) => { const [key, hex = ''] = line.split('\t'); return [key, Buffer.from(hex, 'hex').toString('utf8')]; })); }
// 고유 검사 루트의 cfg만 배치한다. 실제 Saved Games/설치/원본 파일은 읽거나 쓰지 않는다.
function installFixture(name, file) { const data = path.join(output, name), target = path.join(data, 'Saves', 'options.cfg'); fs.mkdirSync(path.dirname(target), { recursive: true }); fs.copyFileSync(file, target); return { data, target }; }

try {
    // cpppj 쪽 도구로 설정 파일을 먼저 저장해 읽기 시험의 입력을 만든다.
    const cppWritten = path.join(output, 'cpp-written.cfg'); native('write', cppWritten);
    report.cppWritten = nativeValues(cppWritten);
    // cpppj가 쓴 파일로 첫 시험 설치를 만들고 Electron 저장소로 연다.
    const first = installFixture('First', cppWritten), store = new OptionsFileStore(first.data);
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.soundVolume, 3);
    assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.language, 2);
    assert.equal(JSON.parse(store.getItem('netstorm.progress')).values.DoneElectronCompatProbe, '1');
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { soundVolume: 4, musicVolume: 2, language: 5 } }));
    store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneElectronWriteProbe: '1' } }));
    // 전체화면 플래그도 실제 C++ Config 재해독/재저장을 통과해야 한다.
    store.setScreenMode(171); report.screenMode = store.getScreenMode();
    report.electronWritten = nativeValues(first.target);
    assert.deepEqual(report.electronWritten, { soundVolume: '4', musicVolume: '2', currentLanguage: 'french', DoneElectronCompatProbe: '1', DoneElectronWriteProbe: '1', UnknownNative: 'preserved', InstallDir: 'H:\\한글\\😀' });
    // Electron이 쓴 파일을 cpppj 도구로 다시 읽어 저장할 대상 경로를 만든다.
    const resaved = path.join(output, 'cpp-resaved.cfg'); native('resave', first.target, resaved);
    report.cppResaved = nativeValues(resaved); assert.deepEqual(report.cppResaved, report.electronWritten);
    // cpppj가 다시 저장한 파일로 두 번째 설치를 만들어 저장소로 다시 읽는다.
    const second = installFixture('Second', resaved), reloaded = new OptionsFileStore(second.data);
    assert.deepEqual(reloaded.getScreenMode(), report.screenMode);
    // 창 모드는 마지막 확인 전체화면 플래그를 지우지 않는다. 다시 C++를 경유해 확인한다.
    reloaded.setScreenMode(10); const windowed = path.join(output, 'cpp-windowed.cfg'); native('resave', second.target, windowed);
    const third = installFixture('Third', windowed), final = new OptionsFileStore(third.data);
    assert.equal(final.getScreenMode().startInFullScreen, false); assert.equal(final.getScreenMode().workingFullScreenFlags, 171);
    report.reloaded = { settings: JSON.parse(reloaded.getItem('netstorm.settings')), progress: JSON.parse(reloaded.getItem('netstorm.progress')) };
    assert.equal(report.reloaded.settings.values.soundVolume, 4); assert.equal(report.reloaded.settings.values.musicVolume, 2); assert.equal(report.reloaded.settings.values.language, 5);
    assert.deepEqual(report.reloaded.progress.values, { DoneElectronCompatProbe: '1', DoneElectronWriteProbe: '1' });
    report.ok = true;
} catch (error) { report.failure = error.stack || String(error); process.exitCode = 1; }
finally { fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n'); console.log(JSON.stringify(report)); }
