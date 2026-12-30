// moddev 튜토리얼의 세 예제를 압축 해제한 elecpj 배포본의 두 번째 훈련에서 실행해 로그를 확인한다.
// 사용: node elecpj/tools/smoke-moddev-examples.mjs <배포폴더> <새 결과폴더>. 실제 창을 하나씩 띄우므로 AGENTS의 실행 확인 규칙을 따른다.
// 2026-12-26 E3031(EL-MODDEV-1): 문서의 예제가 이 판본에서도 그대로 도는지 보려고 추가했다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

const PRIEST_TYPE = 158; // 원본 사제의 TYPE 번호다. 예제 3의 실제 선택을 확인할 때 쓴다.
const [directory, output] = process.argv.slice(2).map((value) => path.resolve(value));
fs.mkdirSync(output); // 앞 결과를 덮지 않게 새 폴더만 받는다.
// 예제별 실행 결과를 차례로 담는 배열이다.
const results = [];

// 예제가 약속한 사건이 모두 나왔는지 본다. 첫 두 예제는 tick 네 번까지 기다린다.
function complete(events, index) {
    const names = events.map((event) => event.event);
    return index === 2 ? ['start', 'request', 'result', 'selection'].every((name) => names.includes(name)) : names.includes('start') && names.filter((name) => name === 'tick').length >= 4;
}

// 배포본에 들어 있는 예제 파일을 이름순으로 하나씩 새 프로필에서 돌린다.
for (const [index, name] of fs.readdirSync(path.join(directory, 'moddev', 'examples')).sort().entries()) {
    // 예제 MOD의 원문과, 그 예제가 남기는 로그의 접두어(tutorial-0N)를 준비한다.
    const text = fs.readFileSync(path.join(directory, 'moddev', 'examples', name), 'utf8'), prefix = `tutorial-0${index + 1} `;
    // 이번 예제의 결과 기록을 만들고 새 사용자 폴더로 배포본을 실행한다.
    const result = { example: name, passed: false, events: [], errors: [] }, session = await launchPackagedTest(directory, path.join(output, `user-${index + 1}`));
    try {
        // 실행한 배포본의 첫 게임 창이다.
        const page = await session.firstWindow();
        page.on('pageerror', (error) => result.errors.push(error.message));
        page.on('console', (message) => { const line = message.text(), at = line.indexOf(prefix); if (at >= 0) result.events.push(JSON.parse(line.slice(at + prefix.length))); });
        await enterMainMenu(page);
        await page.evaluate(async (source) => { const store = window.netstorm._mods.store; await store.install(source); await store.setEnabled(JSON.parse(source).manifest.id, true); }, text);
        await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial2'));
        // 브리핑을 넘기며 예제 사건을 기다리는 제한 시각이며 지금부터 90초 뒤이다.
        const deadline = Date.now() + 90000;
        // 로딩 취소는 누르지 않고 브리핑과 안내 창의 마지막 단추만 실제 마우스로 누르며 사건을 기다린다.
        while (Date.now() < deadline && !complete(result.events, index)) {
            // 지형 검사에서 화면에 보이는 지면 객체의 클릭 점과 좌표를 찾는다.
            const point = await page.evaluate(() => {
                const app = window.netstorm, label = app._mainMenu?.dialog?.buttons?.at(-1)?.label;
                if (!label || /^(Cancel|취소)$/u.test(label)) return null;
                const at = app._mainMenu.controlPoint(label), box = app.canvas.getBoundingClientRect();
                return { x: box.left + at.x * box.width / app._layout.logicalWidth, y: box.top + at.y * box.height / app._layout.logicalHeight };
            });
            if (point) await page.mouse.click(point.x, point.y);
            await page.waitForTimeout(500);
        }
        await page.screenshot({ path: path.join(output, `${index + 1}.png`) });
        assert.ok(complete(result.events, index), '예제 사건: ' + JSON.stringify(result.events));
        assert.deepEqual(result.errors, []);
        assert.ok(await page.evaluate(() => window.netstorm._mods.store.list().every((item) => item.enabled && item.lastError === null)), '모드 오류 없음');
        if (index === 2) { // 큐 수용과 별도로 자기 사제가 실제로 선택됐는지 본다.
            // 첫 사건에 담긴 로컬 플레이어 번호이며, 선택된 사제의 소유자와 비교한다.
            const owner = result.events[0].state.localOwner;
            assert.ok(result.events.filter((event) => event.event === 'selection').every(({ selection }) => selection.typeId === PRIEST_TYPE && selection.owner === owner));
        }
        result.passed = true;
    } catch (error) { result.failure = error.stack ?? String(error); }
    finally { await session.close(); }
    results.push(result); console.log(name, result.passed, result.events.map((event) => event.event).slice(0, 8).join(','), result.failure ?? '');
}
fs.writeFileSync(path.join(output, 'result.json'), JSON.stringify(results, null, 2) + '\n');
if (results.length !== 3 || results.some((result) => !result.passed)) process.exitCode = 1;
