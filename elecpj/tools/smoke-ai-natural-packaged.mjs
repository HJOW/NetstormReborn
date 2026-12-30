// 새 배포 실행 파일의1-3에서 아군 AI를 활성화하고 자연 적 AI 생산·현재 예산을 확인한다.
// 사용: node elecpj/tools/smoke-ai-natural-packaged.mjs <압축 해제 폴더> <새 결과 폴더> [미션=SaveTheIsland] [프레임=12000]. 미션은 허용된 1-1/1-3/1-5다.
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { runAiNaturalBudgetUi } from '../../tools/testing/ai-natural-budget-ui.mjs';

// 기존 배포/실행 결과를 덮지 않고 한 독립 사용자 루트만 준비한다.
const [directoryArgument, outputArgument, mission = 'SaveTheIsland', limit = '12000'] = process.argv.slice(2);
if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
// 배포판 폴더, 결과 폴더, 사용자 데이터 폴더의 절대 경로다.
const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument), user = path.join(output, 'UserData'); fs.mkdirSync(output);
// CommonJS 모듈인 옵션 파일 저장소를 불러온다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js');
const report = { directory, errors: [], externalHttp: [], normalExits: 0 }; let application, page; // 이번 도구의 실제 게임 한 개만 소유한다.
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } }));
    application = await launchPackagedTest(directory, user); page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.externalHttp.push(request.url()); });
    report.result = await runAiNaturalBudgetUi(page, { mission, limit: Number(limit), url: 'netstorm-app://game/index.html?fixed=25&aspect=4:3&lang=english', screenshot: name => page.screenshot({ path: path.join(output, name + '.png') }), progress: sample => { fs.writeFileSync(path.join(output, 'progress.json'), JSON.stringify(sample, null, 2) + '\n', 'utf8'); console.log(JSON.stringify(sample)); } });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.externalHttp, []);
    await application.close(); application = null; page = null; report.normalExits += 1;
} catch (error) {
    report.failure = error.stack ?? error.message; if (page) { report.observation = await page.evaluate(() => { const result = { ...window.netstormNaturalBudget }; delete result.seen; return result; }).catch(() => null); await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); } throw error;
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
}
