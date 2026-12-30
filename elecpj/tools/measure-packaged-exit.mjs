// 압축 해제한 elecpj 배포본을 되풀이해 켜고 끄며, 종료 요청부터 프로세스가 끝날 때까지 걸린 시간을 잰다.
// 사용: node elecpj/tools/measure-packaged-exit.mjs <배포폴더> <새 결과폴더> [횟수=20]. 실제 창을 띄우므로 AGENTS의 실행 확인 규칙을 따른다.
// 홀수 번째는 메인 메뉴에서, 짝수 번째는 두 번째 훈련에 들어가 브리핑이 뜬 상태에서 끈다. OS 종료 또는 검사 연결 반납이 5초를 넘으면 자기 창과 프로세스 상태를 기록한다.
// 2026-12-26 E3032(EL-5-01): 배포본 종료 표본이 3회뿐이라 간헐 지연을 찾으려고 추가했다.
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { observePackagedExit } from './packaged-exit-timing.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

const SLOW_MS = 5000; // 이보다 오래 걸리면 지연으로 보고 살아 있는 프로세스를 기록한다.
const directory = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]), count = Number(process.argv[4] ?? 20);
fs.mkdirSync(output); // 앞 결과를 덮지 않게 새 폴더만 받는다.
// 종료에 걸린 시간 표본을 모으는 배열이다.
const samples = [];

// OS 자식 조회 도중에도 Node가 창 닫힘·CDP 분리·exit를 관측할 수 있도록 별도 비동기 프로세스로 실행한다.
const runHelper = promisify(execFile);
// 새로 띄운 배포본 PID와 그 직속 자식 중 같은 실행 경로만 골라 PID·부모·역할·창 핸들·핸들 수·스레드 수·전용 메모리를 남긴다.
async function ownProcesses(pid) {
    const script = String.raw`
$ErrorActionPreference='Stop'
$ownerId=[int]$env:EL_EXIT_OWNER
Get-CimInstance Win32_Process -Filter "Name='Netstorm.exe' AND (ProcessId=$ownerId OR ParentProcessId=$ownerId)" |
    Where-Object { $_.ExecutablePath -eq $env:EL_EXIT_EXE } | ForEach-Object {
        $target=Get-Process -Id $_.ProcessId -ErrorAction SilentlyContinue
        if ($target -and $target.Path -eq $env:EL_EXIT_EXE) {
            "$($_.ProcessId) $($_.ParentProcessId) " + ([regex]::Match($_.CommandLine, '--type=\S+').Value) + " handle=$($target.MainWindowHandle.ToInt64()) handles=$($_.HandleCount) threads=$($_.ThreadCount) privateBytes=$($_.PrivatePageCount)"
        }
    }`;
    const env = { ...process.env, EL_EXIT_OWNER: String(pid), EL_EXIT_EXE: path.join(directory, 'Netstorm.exe') };
    const result = await runHelper('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', script], { env, windowsHide: true, timeout: 10000, encoding: 'utf8' });
    return result.stdout.trim().split(/\r?\n/u).filter(Boolean);
}

// 미션 앞에 뜨는 첫 안내 창을 실제 마우스로 닫고, 미션 세계가 만들어져 브리핑이 뜰 때까지 기다린다.
async function enterWorld(page) {
    const deadline = Date.now() + 60000;
    // 월드에 들어갈 때까지 최대 60초 동안 대화창의 단추를 확인하며 눌러 진행한다.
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
    // 새 프로필로 배포본을 켜고 메뉴와 임무 중 어디서 종료할지 번갈아 정한 표본이다.
    const session = await launchPackagedTest(directory, path.join(output, 'user-' + index)), page = await session.firstWindow(), sample = { index, place: index % 2 ? 'menu' : 'mission' };
    try {
        await enterMainMenu(page);
        if (sample.place === 'mission') {
            await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial2'));
            await enterWorld(page);
        }
    } catch (error) { await session.close().catch(() => {}); throw error; } // 준비에 실패해도 자기 창은 남기지 않는다.
    // 지연 도중 멈춰도 종료 단계와 프로세스 조회 결과를 결과 폴더에서 확인할 수 있다.
    const saveDelay = (state) => fs.writeFileSync(path.join(output, 'delay-' + index + '.json'), JSON.stringify({ ...sample, ...state }, null, 2) + '\n');
    Object.assign(sample, await observePackagedExit(session, page, { slowMs: SLOW_MS, inspect: ownProcesses, saveDelay }));
    // 마지막 조회 자체가 실패하면 이미 관측한 종료 기록을 살리고 판정에 실패를 남긴다.
    try { sample.left = await ownProcesses(session.pid); }
    catch (error) { sample.leftError = error.message; }
    samples.push(sample); console.log(JSON.stringify(sample));
}
// OS 지연과 검사 반납 지연을 각각 세며 둘의 시간차만으로 게임 결함을 단정하지 않는다.
const times = samples.map(sample => sample.ms).sort((left, right) => left - right);
const summary = {
    count, min: times[0], median: times[Math.floor(times.length / 2)], max: times.at(-1),
    slow: samples.filter(sample => sample.ms > SLOW_MS).length,
    slowClose: samples.filter(sample => sample.closeMs > SLOW_MS).length,
    failed: samples.filter(sample => sample.error || sample.recordError || sample.inspectionError || sample.leftError || sample.result?.code !== 0).length,
    leftover: samples.filter(sample => sample.left?.length).length,
};
fs.writeFileSync(path.join(output, 'result.json'), JSON.stringify({ summary, samples }, null, 2) + '\n'); console.log(JSON.stringify(summary));
if (summary.slow || summary.slowClose || summary.failed || summary.leftover) process.exitCode = 1;
