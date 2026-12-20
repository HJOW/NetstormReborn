// 메인 메뉴 → Multiplayer 뒤의 화면 문구가 한국어 번역표·Tell 에 빠지지 않고, 돌 버튼·대기실 오류가 내부 값 그대로 보이지 않는지 확인한다.
// 사용: npm --prefix elecpj test (창을 띄우지 않는다). (2026-12-20: 멀티플레이 화면이 영어·깨진 글자로 보이던 제보 수정)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {XlatTable} from '../../webpj/www/assets/xlat.js';
import {lanErrorText} from '../src/network/netstorm-lan-lobby-ui.js';

// 저장소 루트이다.
const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
// 줄 끝 형식과 무관하게 저장소 파일을 읽는다.
const read = (relative) => fs.readFileSync(path.join(ROOT, relative), 'utf8').replaceAll('\r', '');
// 웹과 Electron 이 함께 읽는 한국어 번역표이다.
const korean = new XlatTable(read('webpj/translations/xlat.korean'));
// 한글이 하나 이상 있는지 판정한다.
const HANGUL = /[가-힣]/u;

// 선택 창·입력 창·LAN 선택·대기실이 번역 장치에 넘기는 원문이 모두 한국어로 바뀌어야 한다.
test('멀티플레이 화면 원문이 한국어 번역표에 있다', () => {
    const keys = ['Player Name?', 'Local TCP/IP Server Address?', 'Enter Text', 'Server', '~ySave Game: ~w%s', '~yPlayer Name: ~w%s', '~yServer: ~w%s', '~yProtocol: ~w%s'];
    // 화면 모듈의 번역 호출 리터럴을 직접 읽어 새 문구의 번역 누락도 잡는다.
    for (const file of ['editor/netstorm-lan-choice.js', 'network/netstorm-lan-lobby-ui.js', 'network/client-multiplayer-options.js', 'editor/netstorm-multiplayer-fort-ui.js']) {
        // 한 파일의 `tr('…')`·`translate('…')` 호출을 모은다.
        for (const match of read('elecpj/src/' + file).matchAll(/(?:\btr|\btranslate)\('([^'\\]+)'\)/gu)) keys.push(match[1]);
    }
    // 모은 원문마다 번역문에 한글이 있는지 본다.
    for (const key of keys) assert.match(korean.translate(key), HANGUL, key);
});

// 대기실 고정 문장과 MOD 원인 코드는 번역한 문장으로, 모르는 문장은 그대로 보인다.
test('대기실 오류는 내부 코드 대신 번역 문장으로 보인다', () => {
    const translate = (text) => korean.translate(text);
    const source = read('elecpj/src/network/netstorm-lan-lobby-ui.js');
    const table = source.slice(source.indexOf('const LAN_ERROR_TEXTS'), source.indexOf('export function lanErrorText'));
    // 대응표의 모든 원인을 실제 번역 결과로 확인한다.
    for (const match of table.matchAll(/(?:'([^']+)'|\b(mod[A-Za-z]+)):'/gu)) assert.match(lanErrorText(match[1] ?? match[2], translate), HANGUL, match[1] ?? match[2]);
    // 대기실과 입장 확인이 실제로 내는 원인이 대응표에서 빠지지 않아야 한다.
    for (const file of ['lan-battle-lobby.js', 'local-tcp-transport.js', 'mod-lan-admission.js']) {
        // 고정 한국어 오류 대입과 `mod…` 원인 리터럴을 모은다.
        for (const match of read('elecpj/src/network/' + file).matchAll(/#error='([^']*[가-힣][^']*)'|'(mod(?:List|Version|Content|Runtime|Battle|Seed|Protocol|Invalid|Admission)[A-Za-z]+)'/gu)) {
            assert.notEqual(lanErrorText(match[1] ?? match[2], translate), match[1] !== undefined ? undefined : match[2], match[1] ?? match[2]);
        }
    }
    assert.equal(lanErrorText('modListMismatch:test.mod', translate), 'MOD 목록이 서로 다릅니다. (test.mod)');
    assert.equal(lanErrorText('modAdmissionIoError', (text) => text), 'The network connection failed.');
    assert.equal(lanErrorText('connect ECONNREFUSED', translate), 'connect ECONNREFUSED');
});

// 요새 목록과 전투 종료·이탈 안내는 한국어 Tell 섹션이 있어야 영어로 대체되지 않는다.
test('멀티플레이 Tell 섹션이 한국어 파일에 있다', () => {
    const tell = read('webpj/translations/tell.korean').toLowerCase();
    // 요새 선택·전투 결과·이탈 섹션 이름을 확인한다.
    // 명령만 있는 `LOADLOADFORT1`은 영어 섹션과 같으므로 넣지 않는다.
    for (const name of ['LoadMultiplayer', 'NameRequired', 'ConfirmRetreat', 'BattleOver1', 'BattleOver2', 'LeaveNormal']) assert.ok(tell.includes('[' + name.toLowerCase() + ']\n'), name);
});

// 다른 네 언어 표에도 LAN 선택·대기실·입력 창·오류 원문이 모두 있어야 영어로 대체되지 않는다. (2026-12-20: 일본어·독일어·프랑스어·스페인어 LAN 문구 추가)
test('LAN 전용 원문이 일본어·독일어·프랑스어·스페인어 번역표에 있다', () => {
    const source = read('elecpj/src/network/netstorm-lan-lobby-ui.js');
    const table = source.slice(source.indexOf('const LAN_ERROR_TEXTS'), source.indexOf('export function lanErrorText'));
    const keys = ['Player Name?', 'Local TCP/IP Server Address?', 'Enter Text', 'Server'];
    // 대응표의 영어 원문(값)을 모은다.
    for (const match of table.matchAll(/:'([^']+[.])'/gu)) keys.push(match[1]);
    // LAN 선택과 대기실의 번역 호출 리터럴을 모은다.
    for (const file of ['editor/netstorm-lan-choice.js', 'network/netstorm-lan-lobby-ui.js']) {
        // 한 파일의 `tr('…')`·`translate('…')` 호출을 모은다.
        for (const match of read('elecpj/src/' + file).matchAll(/(?:\btr|\btranslate)\('([^'\\]+)'\)/gu)) keys.push(match[1]);
    }
    // 언어마다 원문 키의 존재를 확인한다. `Server`처럼 번역이 영어와 같은 낱말도 있어 값 비교는 하지 않는다.
    for (const language of ['japanese', 'german', 'french', 'spanish']) {
        const xlat = new XlatTable(read(`assets/lang/${language}/xlat.${language}`).replace(/^\uFEFF/u, ''));
        // 모은 원문 전부를 확인한다.
        for (const key of keys) assert.ok(xlat.has(key), `${language}: ${key}`);
    }
});

// cpppj·dotnetpj 공통표와 웹·Electron 번역이 같은 LAN 문장으로 읽혀야 한다.
test('LAN 27개 한국어 문구가 공통표와 웹 표에서 같다', () => {
    const common = new XlatTable(read('assets/lang/korean/xlat.korean').replace(/^\uFEFF/u, ''));
    const german = JSON.parse(read('assets/lang/european-overrides.json')).german;
    const keys = Object.keys(german); // 다른 일반 메뉴 문구와 LAN 전용 구간을 구별한다.
    const first = keys.indexOf('Local TCP/IP Battle');
    const last = keys.indexOf('A local error occurred during MOD verification.');
    assert.ok(first >= 0 && last >= first);
    const lanKeys = keys.slice(first, last + 1);
    assert.equal(lanKeys.length, 27);
    // 각 원문과 번역값을 모두 비교해 어느 쪽의 누락도 통과시키지 않는다.
    for (const key of lanKeys) {
        assert.ok(common.has(key) && korean.has(key), key);
        assert.equal(common.translate(key), korean.translate(key), key);
    }
});
