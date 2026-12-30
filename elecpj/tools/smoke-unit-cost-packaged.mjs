// 새 배포 실행 파일의 여섯 독립 사용자 루트에서 실제 생산 가격·완공·차감을 확인한다.
// 사용: node elecpj/tools/smoke-unit-cost-packaged.mjs <압축 해제 폴더> <새 결과 폴더>
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { runUnitCostUi } from '../../tools/testing/unit-cost-ui.mjs';

// 호출자가 명시한 배포판과 아직 없는 결과 폴더만 사용한다.
const [directoryArgument, outputArgument] = process.argv.slice(2);
if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
// 배포판 폴더와 새 결과 폴더의 절대 경로다.
const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument);
fs.mkdirSync(output);
// 제품 파일 저장소로 기본 안내/소리를 비활성화하며 게임 저장 경로는 사례마다 격리한다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js');
const report = { directory, cases: [], errors: [], externalHttp: [], normalExits: 0 };
// 검사에서 띄우는 Electron 앱 핸들이다.
let application;
try {
    // 원본 Tutorial5의 생산 등록 가능한 두 TYPE를 가격 경계마다 독립 게임 프로세스로 실행한다.
    for (const [type, cost] of [[71, 200], [78, 300]]) for (const amount of [cost - 1, cost, cost + 1]) {
        // 이번 타입과 보유 스톰파워 조합의 결과 폴더와 사용자 폴더이다.
        const caseDirectory = path.join(output, `type-${type}-sp-${amount}`), user = path.join(caseDirectory, 'UserData');
        fs.mkdirSync(caseDirectory);
        new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0, language: 1 } }));
        application = await launchPackagedTest(directory, user);
        // 배포 게임의 첫 게임 창이다.
        const page = await application.firstWindow();
        page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
        page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
        page.on('request', request => { if (/^https?:/iu.test(request.url())) report.externalHttp.push(request.url()); });
        // 지정한 타입과 금액으로 생산 가격 UI 검사를 실행해 결과를 받는다.
        const result = await runUnitCostUi(page, { url: 'netstorm-app://game/index.html?fixed=25&aspect=4:3&lang=english', type, amount,
            screenshot: name => page.screenshot({ path: path.join(caseDirectory, `${name}.png`) }) });
        assert.equal(result.cost, cost); report.cases.push(result);
        await application.close(); application = null; report.normalExits += 1;
        fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
        console.log(`TYPE${type} ${amount}SP: ${result.balance}SP, units=${result.count}, exit=0`);
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.externalHttp, []); assert.equal(report.normalExits, 6);
} catch (error) {
    report.failure = error.stack ?? error.message; throw error;
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
}
