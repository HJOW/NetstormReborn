// 새 Electron 배포 실행 파일에서 적 AI 생산6경계와 실제 업그레이드2경로를 검증한다.
// 사용: node elecpj/tools/smoke-ai-funds-packaged.mjs <압축 해제 폴더> <새 결과 폴더>
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { runAiProductionUi, runAiUpgradeUi } from '../../tools/testing/ai-production-ui.mjs';

// 명시한 배포판과 아직 없는 결과 폴더만 사용해 기존 증거를 보존한다.
const [directoryArgument, outputArgument] = process.argv.slice(2);
if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
// 배포판 폴더와 새 결과 폴더의 절대 경로다.
const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument);
fs.mkdirSync(output);
// 게임의 실제 파일 저장 형식으로 각 프로세스의 초기 설정을 격리한다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js');
const cases = []; // 각 사례는 독립 게임 프로세스와 사용자 루트를 가진다.
for (const [type, cost] of [[71, 200], [78, 300]]) { // 공개 TYPE 두 개의 한 SP 경계를 만든다.
    // 비용 바로 아래, 같음, 바로 위의 SP 사례를 만든다.
    for (const amount of [cost - 1, cost, cost + 1]) cases.push({ name: `type-${type}-sp-${amount}`, type, cost, amount });
}
for (const pendingTypes of [[], [71, 78]]) cases.push({ name: `upgrade-pending-${pendingTypes.length}`, pendingTypes }); // 실제58h 정상과 대기 지출/재시도를 구별한다.
// 사례 결과, 오류, 외부 접속, 정상 종료 수를 모으는 보고서다.
const report = { directory, cases: [], errors: [], externalHttp: [], normalExits: 0 };
let application, page; // 이번 도구가 소유한 한 프로세스/화면만 정리한다.
try {
    for (const entry of cases) { // 이전 프로세스의 정상 종료 뒤 다음 독립 사례를 시작한다.
        // 사례별 폴더와 격리된 사용자 데이터 경로를 만든다.
        const caseDirectory = path.join(output, entry.name), user = path.join(caseDirectory, 'UserData'); fs.mkdirSync(caseDirectory);
        new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } }));
        application = await launchPackagedTest(directory, user); page = await application.firstWindow(); page.setDefaultTimeout(120000);
        page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
        page.on('request', request => { if (/^https?:/iu.test(request.url())) report.externalHttp.push(request.url()); });
        // 검사 도우미에 넘길 게임 주소와 사례 폴더에 화면을 저장하는 함수다.
        const options = { url: 'netstorm-app://game/index.html?fixed=25&aspect=4:3&lang=english', screenshot: name => page.screenshot({ path: path.join(caseDirectory, name + '.png') }) };
        // 업그레이드 사례와 생산 사례에 맞는 UI 검사를 실행한다.
        const result = entry.pendingTypes ? await runAiUpgradeUi(page, { ...options, pendingTypes: entry.pendingTypes }) : await runAiProductionUi(page, { ...options, type: entry.type, amount: entry.amount });
        if (entry.type) assert.equal(result.cost, entry.cost);
        assert.deepEqual(report.errors, []); assert.deepEqual(report.externalHttp, []);
        report.cases.push({ name: entry.name, ...result });
        await application.close(); application = null; page = null; report.normalExits += 1;
        fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
        console.log(`${entry.name}: 실제 자금/완공 확인, exit=0`);
    }
    assert.equal(report.normalExits, 8);
} catch (error) {
    report.failure = error.stack ?? error.message;
    if (page) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
    throw error;
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
}
