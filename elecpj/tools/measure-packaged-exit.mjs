// 압축 해제한 elecpj 배포본을 되풀이해 켜고 끄며, 종료 요청부터 프로세스가 끝날 때까지 걸린 시간을 잰다.
// 사용: node elecpj/tools/measure-packaged-exit.mjs <배포폴더> <새 결과폴더> [횟수=20]. 실제 창을 띄우므로 AGENTS의 실행 확인 규칙을 따른다.
// 홀수 번째는 메인 메뉴에서, 짝수 번째는 두 번째 훈련에 들어가 브리핑이 뜬 상태에서 끈다. 5초를 넘으면 그때 살아 있는 자기 프로세스 목록을 남긴다.
// 2026-12-26 E3032(EL-5-01): 배포본 종료 표본이 3회뿐이라 간헐 지연을 찾으려고 추가했다.
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

const SLOW_MS = 5000; // 이보다 오래 걸리면 지연으로 보고 살아 있는 프로세스를 기록한다.
const directory = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]), count = Number(process.argv[4] ?? 20);
fs.mkdirSync(output); // 앞 결과를 덮지 않게 새 폴더만 받는다.
const samples = [];

// 이 배포본 경로에서 실행 중인 프로세스만 골라 명령줄 종류와 함께 돌려준다. 다른 프로그램은 보지 않는다.
function ownProcesses() {
    const script = `Get-CimInstance Win32_Process -Filter "Name='Netstorm.exe'" | Where-Object { $_.ExecutablePath -eq '${path.join(directory, 'Netstorm.exe').replaceAll("'", "''")}' } | ForEach-Object { "$($_.ProcessId) $($_.ParentProcessId) " + ([regex]::Match($_.CommandLine, '--type=\\S+').Value) }`;
    try { return execFileSync('powershell', ['-NoProfile', '-Command', script], { encoding: 'utf8' }).trim().split(/\r?\n/u).filter(Boolean); } catch (error) { return ['조회 실패: ' + error.message]; }
}

// 미션 앞에 뜨는 첫 안내 창을 실제 마우스로 닫고, 미션 세계가 만들어져 브리핑이 뜰 때까지 기다린다.
async function enterWorld(page) {
    const deadline = Date.now() + 60000;
    while (Date.now() < deadline) {
        const state = await page.evaluate(() => {
            const app = window.netstorm, label = app._mainMenu?.dialog?.buttons?.at(-1)?.label;
            if (!label || /^(Cancel|취소)$/u.test(label)) return {};
            const at = app._mainMenu.controlPoint(label), box = app.canvas.getBoundingClientRect();
            return { ready: Boolean(app._campaignWorld), x: box.left + at.x * box.width / app._layout.logicalWidth, y: box.top + at.y * box.height / app._layout.logicalHeight };
        });
        if (state.ready) return;
        if (state.x !== undefined) await page.mouse.click(state.x, state.y);
        await page.waitForTimeout(500);
    }
    throw new Error('미션 진입 시간 초과');
}

// 표본마다 새 프로필로 켜서 정상 종료를 요청하고 시간을 잰다.
for (let index = 1; index <= count; index += 1) {
    const session = await launchPackagedTest(directory, path.join(output, 'user-' + index)), page = await session.firstWindow(), sample = { index, place: index % 2 ? 'menu' : 'mission' };
    try {
        await enterMainMenu(page);
        if (sample.place === 'mission') {
            await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial2'));
            await enterWorld(page);
        }
    } catch (error) { await session.close().catch(() => {}); throw error; } // 준비에 실패해도 자기 창은 남기지 않는다.
    const started = performance.now(); let ended = false;
    const watch = setTimeout(() => { if (!ended) sample.alive = ownProcesses(); }, SLOW_MS);
    const finished = session.exited.then((result) => { ended = true; clearTimeout(watch); sample.ms = Math.round(performance.now() - started); sample.result = result; });
    try { await session.close(); } catch (error) { sample.error = error.message; }
    await finished; sample.left = ownProcesses(); // 끝난 뒤 남은 하위 프로세스다. 정상이면 비어 있다.
    samples.push(sample); console.log(JSON.stringify(sample));
}
const times = samples.map((sample) => sample.ms).sort((left, right) => left - right);
const summary = { count, min: times[0], median: times[Math.floor(times.length / 2)], max: times.at(-1), slow: samples.filter((sample) => sample.ms > SLOW_MS).length, failed: samples.filter((sample) => sample.error || sample.result?.code !== 0).length, leftover: samples.filter((sample) => sample.left.length).length };
fs.writeFileSync(path.join(output, 'result.json'), JSON.stringify({ summary, samples }, null, 2) + '\n'); console.log(JSON.stringify(summary));
if (summary.slow || summary.failed || summary.leftover) process.exitCode = 1;
