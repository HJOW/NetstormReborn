// 실제 Electron 창에서 첫 팁과 메인 메뉴의 「지식」 창을 확인한다.
// 사용: node elecpj/tools/smoke-main-menu-knowledge.mjs <새 결과 폴더> [english|korean|…] [너비x높이]. 배포본은 NETSTORM_KNOWLEDGE_EXECUTABLE 에 Netstorm.exe 를 지정한다. AGENTS 실제 창 실행 규칙을 따른다.
// (2026-12-30 WB04-E3072: EL-TIP-1·EL-KNOW-1 확인용으로 추가)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { checkMainMenuKnowledge } from './main-menu-knowledge-check.mjs';

// 이 도구의 상위 폴더(elecpj)와 그 패키지 기준의 require 함수를 준비한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
// Playwright의 Electron 구동기와 옵션 저장소 클래스를 불러온다.
const { _electron: electron } = createRequire(path.join(root, '..', 'webpj', 'package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
// 원본 설정 파일의 언어 순서다(1 영어부터).
const LANGUAGES = ['english', 'korean', 'japanese', 'german', 'french', 'spanish'];
const output = path.resolve(process.argv[2] || ''), language = process.argv[3] || 'korean', [width, height] = (process.argv[4] || '1024x768').split('x').map(Number), user = path.join(output, 'UserData'), packaged = process.env.NETSTORM_KNOWLEDGE_EXECUTABLE;
assert.ok(process.argv[2] && !fs.existsSync(output) && LANGUAGES.includes(language), '새 결과 폴더와 지원 언어를 지정하십시오.'); fs.mkdirSync(output, { recursive: true });
const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: LANGUAGES.indexOf(language) + 1, welcomeGiven: 1, tellTips: 1, tipNumber: 0, autoDemo: 0, sound: 0, music: 0 } })); store.setDisplay(width, height, width > 1280); // 1280 초과 출력은 업스케일링을 함께 켠다.
// 언어·해상도·배포 여부와 오류를 담는 보고서와 앱·화면 변수다.
const report = { output, language, size: [width, height], packaged: Boolean(packaged), errors: [], ok: false }; let application, page;
try {
    application = await electron.launch({ executablePath: packaged ? path.resolve(packaged) : require('electron'), args: packaged ? [] : [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(30000);
    page.on('pageerror', (error) => report.errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
    await enterMainMenu(page); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog)); await page.waitForTimeout(300); await page.screenshot({ path: path.join(output, 'tip.png') });
    // 화면에 실제로 놓인 첫 팁의 글이다.
    report.tip = await page.evaluate(() => window.netstorm._mainMenu.dialog.content.styleText); assert.match(report.tip, /F2/u); assert.doesNotMatch(report.tip, /HJOW|github/iu);
    await page.keyboard.press('Escape'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
    report.language = await page.evaluate(() => window.netstorm._gameData.language); assert.equal(report.language, language);
    report.knowledge = await checkMainMenuKnowledge(page, path.join(output, 'knowledge.png')); assert.equal(report.knowledge.rows.length, 4, '일반·지식·기술 도움말·버전');
    assert.deepEqual(report.errors, []); report.ok = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2)); console.log(JSON.stringify({ ok: report.ok, language: report.language, rows: report.knowledge?.rows, error: report.error?.split('\n').slice(0, 3), errors: report.errors.slice(0, 3) })); }
