// cpppj·dotnetpj가 쓰던 사용자 폴더의 사본을 처음 열어 Edit 목록을 띄우고, 거기서 지운 맵이 되살아나지 않는지 본다. (2026-12-25 E3022)
// 사용: node elecpj/tools/smoke-editor-shared-ledger.mjs <Editor/catalog-v1.dat가 있는 사용자 폴더> <지운 맵 이름> <새 결과 폴더>. 원래 폴더는 고치지 않는다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 입력 폴더의 사본만 앱에 넘긴다. 앱은 저장소의 개발 실행본이다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const [, , source, name, output] = process.argv; if (!source || !name || !output || fs.existsSync(output)) throw new Error('사용자 폴더·지운 맵 이름·새 결과 폴더가 필요합니다.');
const user = path.join(path.resolve(output), 'UserData'); fs.cpSync(source, user, { recursive: true });
// 맵 폴더에서 이름을 대소문자 구분 없이 찾는다.
const present = () => fs.readdirSync(path.join(user, 'CustomMaps', 'D')).some((file) => file.toLowerCase() === `${name}.fort`.toLowerCase());
// 네이티브 카탈로그 원본 바이트를 남기고, 검사 대상 맵이 이미 삭제된 상태인지 확인한다.
const native = path.join(user, 'Editor', 'catalog-v1.dat'), before = fs.readFileSync(native), errors = []; assert.equal(present(), false, '입력 폴더에서 이미 지운 맵이어야 합니다.');
// 검사에서 띄우는 Electron 앱 핸들이다.
let application;
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 앱의 첫 창 페이지를 얻어 조작 제한 시간을 60초로 둔다.
    const page = await application.firstWindow(); page.setDefaultTimeout(60000);
    page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
    await enterMainMenu(page);
    // 실제 Edit 단추를 눌러 가져오기와 목록까지 진행한다.
    const point = await page.evaluate(() => { const app = window.netstorm, p = app._mainMenu.controlPoint('Edit'), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; });
    await page.mouse.click(point.x, point.y, { delay: 60 });
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'readfort'));
    // Edit 목록에 ReadFort 항목으로 나온 맵 이름들을 읽는다.
    const listed = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.filter((item) => item.command?.name?.toLowerCase() === 'readfort').map((item) => item.command.argument));
    await page.screenshot({ path: path.join(path.resolve(output), 'edit-list.png') });
    assert.equal(present(), false, '지운 맵이 다시 나타났습니다.'); assert.ok(!listed.some((item) => item.toLowerCase() === name.toLowerCase()), 'Edit 목록에 지운 맵이 있습니다.');
    assert.deepEqual(fs.readFileSync(native), before, 'cpppj 장부를 바꿨습니다.'); assert.deepEqual(errors, []);
    console.log(JSON.stringify({ listed: listed.length, deletedKept: true })); // 새로 이관할 맵이 없으면 elecpj 자기 장부는 아직 만들지 않는다.
} finally { await application?.close(); }
