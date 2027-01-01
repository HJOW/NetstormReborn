// 실제 공개 자산·원본 미션 파서·원본 비트맵 글리프와 언어 설정 호환을 함께 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { DATA_ROOT, REPO_ROOT, readDataMap } from './helpers.mjs';
import { buildEuropeanSupport, EUROPEAN_LANGUAGES } from '../www/assets/european-assets.js';
import { GameData } from '../www/assets/game-data.js';
import { buildMenuResources } from '../www/assets/menu-assets.js';
import { encodeWindows1252 } from '../www/assets/text-encoding.js';
import { MissionScript } from '../www/core/mission-script.js';
import { TUTORIAL_OBJECTIVES, TUTORIAL_WAITING } from '../www/core/tutorial-objective.js';
import { languageChoices, languageOfChoice, originalLanguageNumber, savedLanguage } from '../www/platform/language-choice.js';
import { normalizeLanguage, detectBrowserLanguage } from '../www/netstorm.js';
import { productCreditsText } from '../www/assets/product.js';
import { XlatTable } from '../www/assets/xlat.js';

// 각 언어에서 원본 영어 자료와 같은 실행 입력을 사용한다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const menuFiles = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));
// 21차 캠페인의 언어별 대본 일곱 개는 공용 번역 묶음과 다른 폴더에서 오므로 따로 센다. (2026-12-29 E3055)
const isKeepIsland = (entry) => /^d\/KeepIsland[1-7]?\./u.test(entry.path ?? entry);
// 메뉴 묶음 파일로 만든 영어 GameData 이다.
const english = GameData.build({ files: menuFiles, language: 'english', product: false });

test('6개 언어 선택/자동감지/저장과 원문 번호는 기존 세 언어 설정을 보존한다', () => {
    const names = ['english', 'korean', 'japanese', 'german', 'french', 'spanish'];
    // 웹 저장 선택과 엔진의 원문 번호를 독립적인 기대값으로 대조한다.
    assert.deepEqual(names.map(originalLanguageNumber), [0, 7, 5, 3, 2, 4]);
    // 언어마다 선택 번호, 저장된 설정 해석, 언어 선택 목록의 체크 상태를 확인한다.
    for (const [index, name] of names.entries()) {
        assert.equal(languageOfChoice(index + 1), name);
        assert.equal(savedLanguage({ getItem: () => JSON.stringify({ values: { language: index + 1 } }) }), name);
        assert.equal(languageChoices(name).length, 6);
        assert.deepEqual(languageChoices(name).filter((choice) => choice.checked).map((choice) => choice.language ?? choice.number), [index + 1]);
    }
    assert.deepEqual(['de-DE', 'de-AT', 'fr-CA', 'es-MX', 'pt-BR'].map(normalizeLanguage), ['german', 'german', 'french', 'spanish', 'english']);
    assert.equal(normalizeLanguage(detectBrowserLanguage({ languages: ['fr-CA', 'en-US'] })), 'french');
});

for (const language of EUROPEAN_LANGUAGES) {
    // 언어마다 다운로드 묶음/실제 파서/영어 대체/폰트를 독립 확인한다.
    const entries = manifest.files.filter((entry) => entry.bundle === language);
    const files = readDataMap(entries.map((entry) => entry.path));
    const support = buildEuropeanSupport(files, language);
    const resources = buildMenuResources(menuFiles, support);
    const localized = GameData.build({ files: new Map([...menuFiles, ...support.languageFiles]), language, product: false });

    test(`${language}:43본문과 번역표는 공통 원천과 바이트가 같고 UTF-8이다`, () => {
        assert.equal(entries.filter((entry) => !isKeepIsland(entry)).length, 44); assert.equal(entries.filter(isKeepIsland).length, 8);
        // 언어 항목마다 배포 자료가 저장소 원천과 바이트가 같고 올바른 UTF-8인지 확인한다.
        for (const entry of entries) {
            assert.deepEqual(Buffer.from(files.get(entry.path)), fs.readFileSync(path.join(REPO_ROOT, entry.source)), entry.path);
            assert.doesNotThrow(() => new TextDecoder('utf-8', { fatal: true }).decode(files.get(entry.path)));
        }
    });

    test(`${language}:32미션의 실행 헤더를 보존하고 누락 본문은 영어로 읽는다`, () => {
        const missions = entries.filter(({ path: name }) => !isKeepIsland(name) && !/^d\/(?:offical|tell\.|config\.|help\.|xlat\.)/u.test(name));
        assert.equal(missions.length, 32);
        // 번역 미션 파일마다 게임 규칙 값이 영어 원본과 같은지 확인한다.
        for (const { path: file } of missions) {
            const name = path.basename(file, `.${language}`), actual = new MissionScript(localized, name), original = new MissionScript(english, name);
            try {
                // 미션 종류, 시작 자금, 기술 목록 등 규칙 키가 번역본과 영어본에서 같은지 비교한다.
                for (const key of ['missionType', 'loadFort', 'tutorialNumber', 'myStartMoney', 'techAllowed', 'myTech', 'aiOff']) assert.equal(actual.get(key), original.get(key), `${name}.${key}`);
            } finally { actual.dispose(); original.dispose(); }
        }
        // 원본 TAFF에 있는 프랑스/스페인 시험 자료 대신 느슨한 번들이 우선해야 한다.
        assert.notEqual(localized.get('priest'), english.get('priest'));
        const partial = new Map([...menuFiles, ...support.languageFiles]); partial.delete(`d/bc1menu76.${language}`);
        const fallback = GameData.build({ files: partial, language, product: false });
        assert.equal(fallback.readText(`d/bc1menu76.${language}`), english.readText('d/bc1menu76.english'));
    });

    test(`${language}:39조건안내·패치Credits·초기화와 라틴 글리프를 실제 자원으로 소비한다`, () => {
        // 튜토리얼 목표 문구와 대기 문구가 모두 번역표에 있고 실제로 번역되는지 확인한다.
        for (const key of new Set([...TUTORIAL_OBJECTIVES.map((row) => row.english), TUTORIAL_WAITING])) {
            assert.ok(support.translations.has(key), key); assert.notEqual(resources.translate(key), key);
        }
        const product = productCreditsText(language);
        assert.ok(product.includes('Copyright 2026 HJOW') && product.includes('Anthropic Claude Code') && product.includes('Patch1101.ResetAllConfirmed'));
        assert.ok(!product.includes('Reset all settings and campaign progress?'));
        // 글꼴 슬롯마다 유럽어 특수 글자의 글리프 그림이 있는지 확인한다.
        for (const slot of [0, 1, 3, 4, 5, 6]) {
            const font = resources.fonts.get(slot, 0);
            // Windows-1252로 바꾼 악센트 글자마다 해당 글꼴의 글리프 그림이 있는지 검사한다.
            for (const code of encodeWindows1252('äöüßéèêëàâçœñáíóúü¿¡')) assert.ok(font.glyph(code)?.image, `${slot}:${code}`);
        }
        assert.equal(resources.translate('A missing custom key'), 'A missing custom key');
    });
}

// 사제·신전 우클릭의 단축키 없는 지식 보기 항목은 다섯 번역표 모두에 있어야 한다.
test('지식 보기 우클릭 항목이 다섯 언어의 공개 자산에 있다', () => {
    const expected = { korean: 'NetStorm 지식 보기', japanese: 'ネットストームの知識を見る', german: 'NetStorm-Wissen anzeigen', french: 'Voir les connaissances NetStorm', spanish: 'Ver conocimientos de NetStorm' };
    // 웹에 실제 배포되는 번역표를 읽어 값과 원문 누락을 함께 확인한다.
    for (const [language, text] of Object.entries(expected)) {
        const source = fs.readFileSync(path.join(DATA_ROOT, 'd', `xlat.${language}`), 'utf8').replace(/^\uFEFF/u, '');
        const table = new XlatTable(source);
        assert.ok(table.has('View Netstorm Knowledge'), language);
        assert.equal(table.translate('View Netstorm Knowledge'), text, language);
    }
});

// 유닛 정보 창은 "종류 이름 + 번역(Type)"으로 도움말 주제를 찾으므로 이 말이 번역되면 창이 빈다(2026-12-27 E3037).
test('다섯 번역은 도움말 주제를 만드는 Type을 바꾸지 않는다', () => {
    // 공개 번역표마다 항목 하나와 실제 사제 주제를 함께 본다.
    for (const name of ['korean', 'japanese', 'german', 'french', 'spanish']) {
        const table = fs.readFileSync(path.join(DATA_ROOT, 'd', `xlat.${name}`), 'utf8').replaceAll('\r\n', '\n');
        const word = /\nType\n---\n([^]*?)\n===/.exec(table)?.[1] ?? 'Type'; // 항목이 없으면 원문을 그대로 쓴다.
        assert.equal(word, 'Type', name);
        assert.ok(fs.readFileSync(path.join(DATA_ROOT, 'd', `help.${name}`), 'utf8').includes(`<a name="priest${word}">`), name);
    }
});

// 건설 메뉴와 전투 안내의 형식 문구는 정확히 같은 원문으로만 찾으므로 색·그림 서식이 붙은 키가 따로 있어야 한다. 없으면 그 줄만 영어로 나온다(2026-12-29 E3062).
test('다섯 번역은 건설 메뉴·전투 안내·채팅 도우미의 형식 문구를 서식 순서대로 갖는다', () => {
    const allied = 'brwgmylo', inactive = 'brwumylo'; // MessageGump가 1..8번 사람에게 쓰는 두 색 순서다.
    const keys = ['~[Imana.%d] Build %s%s', '~E~wGame Paused!', '~E~wGame started!', '~E~wGame completed!', '~E~rYour island is under attack!', '~E~rYour units are under attack!',
        '~E~rA Spell was collected ', '~E~wResource Injection of %d sp was received', '~E~yGame Time~r:~w %d:%02d:%02d', '~E~w%s is present', 'ADVANCE TO RANK %d!!', 'Altar at Max %sLevel',
        'Version: ~i%d.%d~.\n', 'Chat Helper:', 'Edit Back Format', 'Chat Effects ', 'Channel Controls', '~.Reset Style', '~kBlack', '~nReset Color', 'Prefabricated Colors', 'Commands', 'Paste',
        // 사람 색마다 원문이 따로 만들어지는 안내다.
        ...[...allied].flatMap((color) => ['has disconnected', 'is present', 'sent you %d Storm Power', 'wishes to declare a Draw'].map((text) => `~E~${color}%s~w ${text}`)),
        ...[...inactive].flatMap((color) => ['not responding', 'Cheated'].map((text) => `~E~${color}%s~w ${text}`)),
        // 동맹 안내는 두 사람 색의 짝마다 만들어진다.
        ...[...allied].flatMap((first) => [...allied].filter((second) => second !== first).flatMap((second) => ['are now Allies', 'have broken their Alliance'].map((text) => `~E~${first}%s~w and ~${second}%s~w ${text}`)))];
    const tokens = (text) => text.match(/%[\d.]*[ds]|~\[[^\]]*\]|~[^[]/gu) ?? [];
    // 배포본 셋(cpppj·dotnetpj·웹)이 읽는 두 표를 모두 본다. 한국어만 웹 사본이 따로 있다.
    for (const name of ['korean', 'japanese', 'german', 'french', 'spanish']) for (const file of [path.join(REPO_ROOT, 'assets/lang', name, `xlat.${name}`), path.join(DATA_ROOT, 'd', `xlat.${name}`)]) {
        const table = new XlatTable(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/u, ''));
        // 번역 키마다 번역표에 항목이 있고 치환 토큰이 원문과 같은지 확인한다.
        for (const key of keys) {
            assert.ok(table.has(key), `${name}: ${key}`);
            assert.deepEqual(tokens(table.translate(key)), tokens(key), `${name}: ${key}`);
        }
    }
});
