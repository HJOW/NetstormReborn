// 실제 Electron 창(제품 모드)에서 도움말·팁의 NetstormHQ 안내가 지워지고 새 지원 주소가 들어갔는지 언어별로 본다(EL-HQ-1, 2026-12-23 E2989).
// 언어마다 격리 사용자 폴더로 창을 띄워 메인 메뉴까지 들어간 뒤, 게임 자료(GameData.files.read)의 도움말·팁 NetstormHQ 수와 새 주소 수를 세고,
// F1 도움말 창을 열어 화면을 남긴다. 사용: node elecpj/tools/smoke-retired-site-text.mjs <새 결과 폴더> [언어번호…(1영어 2한국어 3일본어 4독일어 5프랑스어 6스페인어)]
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// elecpj 루트와 Playwright Electron, 옵션 파일 저장소다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'retired-site-' + Date.now()));
const languages = (process.argv.length > 3 ? process.argv.slice(3) : ['1', '2', '3', '4', '5', '6']).map(Number);
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 언어별 확인 결과를 담는 보고서 객체이다.
const report = { languages: [] };

// 언어 하나를 실제 창으로 확인한다.
for (const language of languages) {
    // 이번 언어의 사용자 폴더 경로와 오류 기록을 준비한다.
    const name = 'lang-' + language, user = path.join(output, name, 'UserData'), row = { language, errors: [] };
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language } }));
    // 격리 사용자 폴더와 루트 점유 폴더를 지정하고 NODE_OPTIONS를 뺀 환경이다.
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, name, 'RootPresence') }; delete env.NODE_OPTIONS;
    // 별도 Chromium 프로필 폴더를 써서 앱을 띄운다.
    const app = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    try {
        // 앱의 첫 게임 창이며 대기 시간을 120초로 늘린다.
        const page = await app.firstWindow(); page.setDefaultTimeout(120000);
        page.on('pageerror', (error) => row.errors.push(error.message));
        await enterMainMenu(page);
        Object.assign(row, await page.evaluate(() => {
            const data = window.netstorm._gameData, ext = data.language, count = (bytes, pattern) => (new TextDecoder('latin1').decode(bytes ?? new Uint8Array()).match(pattern) ?? []).length;
            const help = data.files.read(`d/help.${ext}`), tell = data.files.read(`d/tell.${ext}`);
            return { ext, helpHq: count(help, /netstormhq/gi), tellHq: count(tell, /netstormhq/gi), helpUrl: count(help, /github\.com/gi), tellUrl: count(tell, /github\.com/gi) };
        }));
        await page.keyboard.press('F1'); await page.waitForTimeout(2500);
        await page.screenshot({ path: path.join(output, name + '-help.png') });
    } finally { await app.close().catch(() => {}); }
    report.languages.push(row);
    console.log(JSON.stringify(row));
}
fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
// 모든 언어에서 NetstormHQ 0·새 주소 있음·페이지 오류 0이어야 한다.
for (const row of report.languages) { assert.equal(row.helpHq + row.tellHq, 0, JSON.stringify(row)); assert.ok(row.helpUrl > 0 && row.tellUrl > 0, JSON.stringify(row)); assert.deepEqual(row.errors, []); }
console.log('통과');
