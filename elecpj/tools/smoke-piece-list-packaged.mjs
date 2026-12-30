// 새 Windows ZIP의 실제 CreateHelpList 큐/Help/파일·오류/재시도를 영어·한국어로 확인한다.
// 사용: node elecpj/tools/smoke-piece-list-packaged.mjs <압축 해제 폴더> <새 결과 폴더>
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { clickAiUiLabel, waitForAiUi } from '../../tools/testing/ai-production-ui.mjs';

// 기존 증거/사용자 저장을 덮지 않는 배포판과 새 전용 결과 루트다.
const [directoryArgument, outputArgument] = process.argv.slice(2);
if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
// 배포 폴더와 결과 폴더의 절대 경로를 정하고 결과 폴더를 새로 만든다.
const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument); fs.mkdirSync(output);
// 격리 사용자 폴더에 시험 설정을 미리 써 넣을 저장소 클래스를 가져온다.
const { OptionsFileStore } = createRequire(import.meta.url)('../main/options-file-store.js');
// 언어별 결과와 정상 종료 횟수를 담는 보고서, 앱과 페이지 핸들이다.
const report = { directory, cases: [], normalExits: 0 }; let application, page;

// 실제 일반 입력 소비까지 원래 고정 프레임을 진행한다. 성공/파일 결과를 주입하지 않는다.
async function create(script) {
    return page.evaluate(script => {
        const app = window.netstorm, start = performance.now();
        if (script) app._runScriptCommand({ name: 'CreateHelpList', argument: '' });
        else app._clientInputQueue.pushCommand(0x0200009c, 0, 0);
        app.stepFixedFrames(5); return performance.now() - start;
    }, script);
}

try {
    for (const language of ['english', 'korean']) { // 각 실제 EXE는 독립 옵션/Cache/로그를 사용한다.
        // 언어별 결과 폴더와 사용자 폴더, 만들어질 조각 목록 HTML 경로이다.
        const folder = path.join(output, language), user = path.join(folder, 'UserData'), file = path.join(user, 'Cache', 'NetStormPieceList.html'); fs.mkdirSync(folder);
        // 이번 언어의 오류, 경고, 외부 요청을 모으는 기록을 만들어 보고서에 넣는다.
        const current = { language, errors: [], warnings: [], externalHttp: [] }; report.cases.push(current);
        new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
        if (language === 'korean') fs.mkdirSync(file, { recursive: true }); // 실제 고정 파일 자리를 폴더로 막아 OS 경계 실패를 재현한다.
        application = await launchPackagedTest(directory, user); page = await application.firstWindow(); page.setDefaultTimeout(180000);
        page.on('pageerror', error => current.errors.push(error.stack ?? error.message));
        page.on('console', message => { if (message.type() === 'error') current.errors.push(message.text()); else if (message.type() === 'warning') current.warnings.push(message.text()); });
        page.on('request', request => { if (/^https?:/iu.test(request.url())) current.externalHttp.push(request.url()); });
        await page.goto(`netstorm-app://game/index.html?title=1&fixed=25&mute&aspect=4:3&lang=${language}`); await enterMainMenu(page);
        assert.equal(await page.evaluate(() => window.netstorm._gameData.language), language);
        current.source = await page.evaluate(() => {
            const app = window.netstorm, types = app._surfaceStorage.types, shows = []; window.pieceListShows = shows;
            const open = app._openHelp; // 원래 Help/Show를 그대로 실행하고 실제 주제 순서만 관측한다.
            app._openHelp = function (...args) { const result = open.apply(this, args), help = this._mainMenu.dialog;
                if (result && help?.show && !help.pieceListObserved) { help.pieceListObserved = true; const show = help.show; help.show = function (topic, ...values) { shows.push(topic); return show.call(this, topic, ...values); }; } return result; };
            return { typeCount: types.length, topics: types.filter(type => type.flags2).map(type => type.name.split('\0', 1)[0] + 'Type'), info71: app._helpTypeDisplay(71).information(), info78: app._helpTypeDisplay(78).information() };
        });
        if (language === 'korean') {
            current.failureMilliseconds = await create(true);
            // 목록 생성 실패 때 뜬 창의 본문과 단추 이름을 읽어 온다.
            const failure = await page.evaluate(() => ({ text: window.netstorm._mainMenu.dialog?.content?.styleText ?? '', buttons: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [] }));
            assert.ok(failure.text.includes('만들거나 열지 못했습니다')); assert.equal(fs.statSync(file).isDirectory(), true);
            await page.screenshot({ path: path.join(folder, 'failure.png') }); current.failure = failure;
            await clickAiUiLabel(page, failure.buttons[0]); fs.rmdirSync(file); // 자기 시험이 만든 빈 방해 폴더만 반납하고 같은 앱에서 재시도한다.
        }
        current.milliseconds = await create(language === 'english');
        // 만들어진 조각 목록 HTML 파일의 바이트와 UTF-8 본문이다.
        const bytes = fs.readFileSync(file), text = bytes.toString('utf8');
        assert.ok(text.startsWith('<html>')); assert.ok(text.endsWith('</html>')); assert.ok(text.includes(current.source.info71)); assert.ok(text.includes(current.source.info78));
        assert.ok(!text.includes('\ufffd')); if (language === 'korean') assert.match(text, /[가-힣]/u);
        current.shows = await page.evaluate(() => window.pieceListShows.slice()); assert.deepEqual(current.shows.filter(topic => topic !== ''), current.source.topics);
        current.bytes = bytes.length; current.completed = await page.evaluate(() => ({ text: window.netstorm._mainMenu.dialog?.content?.styleText ?? '', buttons: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [] }));
        assert.ok(current.completed.text.includes('Cache/NetStormPieceList.html')); await page.screenshot({ path: path.join(folder, 'completed.png') });
        if (language === 'english') {
            // 파일 끝에 표식을 덧붙인 뒤 다시 생성해 반복 생성 때의 처리를 확인한다.
            const tail = Buffer.from('E2863-existing-tail'); fs.appendFileSync(file, tail); await clickAiUiLabel(page, current.completed.buttons[0]);
            await page.evaluate(() => { window.pieceListShows.length = 0; }); current.repeatMilliseconds = await create(false);
            assert.deepEqual(fs.readFileSync(file), Buffer.concat([bytes, tail])); current.tailPreserved = true;
            assert.deepEqual((await page.evaluate(() => window.pieceListShows.slice())).filter(topic => topic !== ''), current.source.topics);
            await clickAiUiLabel(page, current.completed.buttons[0]);
            await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
            await waitForAiUi(page, () => window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission')); await clickAiUiLabel(page, 'Play Mission');
            // 실행 중인 월드의 71번, 78번 타입 도움말 정보를 읽어 비교 기준으로 삼는다.
            const worldInfo = await page.evaluate(() => { window.pieceListShows.length = 0; return [window.netstorm._helpTypeDisplay(71).information(), window.netstorm._helpTypeDisplay(78).information()]; });
            // 캠페인 중에 목록을 다시 만들고 걸린 시간과 파일 내용을 기록한다.
            current.campaignMilliseconds = await create(false); const campaignText = fs.readFileSync(file, 'utf8');
            for (const html of worldInfo) assert.ok(campaignText.includes(html)); // 실제 월드의 현재 HP/TYPE 정보도 같은 파일/파서로 출력한다.
            current.campaignShows = await page.evaluate(() => window.pieceListShows.slice()); assert.deepEqual(current.campaignShows.filter(topic => topic !== ''), current.source.topics);
            await page.screenshot({ path: path.join(folder, 'campaign-completed.png') });
        }
        await application.close(); application = null; page = null; report.normalExits += 1;
        assert.deepEqual(current.errors, []); assert.deepEqual(current.externalHttp, []);
    }
} catch (error) {
    report.failure = error.stack ?? error.message;
    if (page) { await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); report.state = await page.evaluate(() => ({ state: window.netstorm?.state, dialog: window.netstorm?._mainMenu.dialog?.content?.styleText, queueHead: window.netstorm?._clientInputQueue?.peek(), shows: window.pieceListShows })).catch(() => null); }
    throw error;
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
}
