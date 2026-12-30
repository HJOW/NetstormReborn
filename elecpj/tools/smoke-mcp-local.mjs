// 실제 Electron 게임 창과 고정 로컬 MCP 서버의 목록·상태 조회·캡처를 확인한다.
// 사용: node elecpj/tools/smoke-mcp-local.mjs 새결과폴더. 실제 창 실행 규칙을 따른다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import net from 'node:net';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { createRequire } from 'node:module';
import { createInterface } from 'node:readline';
import { once } from 'node:events';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 시험마다 사용자 자료와 산출물을 새 폴더에 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'mcp-local-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 MCP 시험 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
// elecpj 패키지 기준으로 모듈을 불러오는 require 함수다.
const require = createRequire(path.join(root, 'package.json'));
// webpj의 Playwright에서 Chromium 구동기를 가져온다.
const { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
// 환경 변수가 기본 모드(1)가 아니면 MCP 게임 도구 모드로 검사한다.
const agentMode = process.env.NETSTORM_MCP_TEST_DEFAULT !== '1';
// 환경 변수가 1이면 녹화까지 검사한다.
const recordMode = process.env.NETSTORM_MCP_TEST_RECORD === '1';
if (recordMode && !agentMode) throw new Error('녹화 검사는 MCP 게임 도구 모드가 필요합니다.');
// 실행 결과, 오류, 외부 요청과 게임·서버 프로세스 핸들을 준비한다.
const report = { output, agentMode, recordMode, errors: [], external: [], ok: false }; let game, gameExit, browser, server, serverExit;

// 지정 서버가 찾는 포트 중 현재 비어 있는 하나를 확인하고 곧바로 반납한다.
async function choosePort() {
    // MCP 서버가 찾는 포트를 차례로 열어 보고 비어 있는 첫 포트를 돌려준다.
    for (const port of [9222, 9223, 9224, 9225, 9229, 9230]) {
        const probe = net.createServer();
        try { await new Promise((resolve, reject) => { probe.once('error', reject); probe.listen(port, '127.0.0.1', resolve); }); await new Promise(resolve => probe.close(resolve)); return port; }
        catch (error) { if (error.code !== 'EADDRINUSE') throw error; }
    }
    throw new Error('MCP 시험용 포트가 없습니다.');
}

// 실제 서버의 줄 단위 JSON-RPC 응답을 요청 ID로 연결한다.
function mcpClient(child) {
    const waiting = new Map(); let id = 0;
    createInterface({ input: child.stdout }).on('line', line => { const message = JSON.parse(line), entry = waiting.get(message.id); if (entry) { waiting.delete(message.id); clearTimeout(entry.timer); entry.resolve(message); } });
    return (method, params = {}) => new Promise((resolve, reject) => {
        const next = ++id, timer = setTimeout(() => { waiting.delete(next); reject(new Error('MCP 응답 기한 초과')); }, 15000);
        waiting.set(next, { resolve, timer }); child.stdin.write(JSON.stringify({ jsonrpc: '2.0', id: next, method, params }) + '\n');
    });
}

try {
    // 게임 디버깅에 쓸 빈 포트를 고른다.
    const port = await choosePort(); report.port = port;
    game = spawn(require('electron'), [`--remote-debugging-port=${port}`, '--remote-debugging-address=127.0.0.1', root, ...(agentMode ? ['--netstorm-mcp'] : [])], { env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }, stdio: ['ignore', 'pipe', 'pipe'], windowsHide: false });
    gameExit = once(game, 'exit'); game.stdout.resume();
    // 게임 프로세스의 표준 오류를 누적한다.
    let stderr = '';
    // DevTools 대기 문구가 나오면 끝나고, 조기 종료나 시간 초과면 실패하는 약속이다.
    const ready = new Promise((resolve, reject) => { const timer = setTimeout(() => reject(new Error('게임 디버깅 준비 기한 초과: ' + stderr)), 60000); game.stderr.on('data', chunk => { stderr += chunk.toString(); if (stderr.includes('DevTools listening on')) { clearTimeout(timer); resolve(); } }); game.once('exit', () => { clearTimeout(timer); reject(new Error('게임이 준비 전에 종료됐습니다: ' + stderr)); }); });
    await ready;
    // 표준 오류에 출력된 DevTools 접속 주소를 해석한다.
    const endpoint = new URL(stderr.match(/DevTools listening on (ws:\/\/\S+)/u)?.[1] ?? '');
    assert.equal(endpoint.hostname, '127.0.0.1'); assert.equal(Number(endpoint.port), port); report.debugAddress = endpoint.hostname;
    // 기존 Electron 다운로드 경로를 Playwright 임시 다운로드 설정으로 덮지 않는다.
    browser = await chromium.connectOverCDP(`http://127.0.0.1:${port}`, { noDefaults: true });
    // 연결한 브라우저의 첫 컨텍스트와 게임 페이지를 얻는다.
    const context = browser.contexts()[0], page = context.pages()[0] ?? await context.waitForEvent('page');
    page.on('pageerror', error => report.errors.push(error.message)); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.screenshot({ path: path.join(output, 'main-menu.png') });
    server = spawn(process.execPath, [path.join(root, 'tools', 'netstorm-mcp-server.cjs')], { env: { ...process.env, NETSTORM_MCP_PORT: String(port) }, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
    // MCP 서버의 종료를 기다릴 약속을 걸고 요청 전송 함수를 만든다.
    serverExit = once(server, 'exit'); server.stderr.resume(); const send = mcpClient(server);
    // MCP initialize 요청을 보낸다.
    const init = await send('initialize', { protocolVersion: '2025-06-18', capabilities: {}, clientInfo: { name: 'netstorm-smoke', version: '1' } });
    assert.equal(init.result.serverInfo.name, 'electron-mcp-server'); server.stdin.write(JSON.stringify({ jsonrpc: '2.0', method: 'notifications/initialized' }) + '\n');
    // MCP 도구를 이름과 인자로 호출하는 함수다.
    const call = (name, args = {}) => send('tools/call', { name, arguments: args });
    // 페이지 목록 도구를 호출해 결과를 해석한다.
    const pages = await call('list_pages'); report.pages = JSON.parse(pages.result.content[0].text).pages;
    assert.equal(report.pages.length, 1); assert.equal(report.pages[0].url, 'netstorm-app://game/index.html');
    // 게임 상태와 렌더러에 Node API가 없는지 MCP로 평가한다.
    const state = await call('evaluate_script', { function: '() => ({state:window.netstorm.state,node:typeof window.process,require:typeof window.require})' });
    report.state = JSON.parse(state.result.content[0].text); assert.equal(report.state.state, 'mainMenu'); assert.deepEqual([report.state.node, report.state.require], ['undefined', 'undefined']);
    // 화면 캡처 도구를 호출해 이미지 항목을 고른다.
    const capture = await call('take_screenshot'); const image = capture.result.content.find(item => item.type === 'image');
    assert.equal(image.mimeType, 'image/png'); report.captureBytes = Buffer.from(image.data, 'base64').length; assert.ok(report.captureBytes > 1000);
    report.mcpEnabled = await page.evaluate(async () => (await window.netstormHost.info()).mcpEnabled); assert.equal(report.mcpEnabled, agentMode);
    if (agentMode) {
        await page.waitForFunction(() => Boolean(window.netstormAgent));
        // 게임 페이지에서 함수를 실행하고 JSON 결과를 해석해 돌려주는 함수다.
        const evaluate = async (fn, args = []) => JSON.parse((await call('evaluate_script', { function: fn, args })).result.content[0].text);
        report.agentBefore = await evaluate('() => window.netstormAgent.netstorm_get_state()'); assert.equal(report.agentBefore.state, 'mainMenu');
        assert.deepEqual(await evaluate('(input) => window.netstormAgent.netstorm_input(input)', [{ type: 'pointer', action: 'move', x: 100, y: 100 }]), { accepted: true, state: 'mainMenu' });
        await page.waitForTimeout(250);
        report.agentAfter = await evaluate('() => window.netstormAgent.netstorm_get_state()'); assert.deepEqual([report.agentAfter.pointer.x, report.agentAfter.pointer.y], [100, 100]);
        // 게임 AI 조작 API의 캡처 결과를 받는다.
        const agentCapture = await evaluate('() => window.netstormAgent.netstorm_capture()');
        assert.equal(agentCapture.content[0].mimeType, 'image/png'); report.agentCaptureBytes = Buffer.from(agentCapture.content[0].data, 'base64').length; assert.ok(report.agentCaptureBytes > 1000);
        if (recordMode) {
            report.recordingStart = await evaluate('(input) => window.netstormAgent.netstorm_recording_start(input)', [{ framesPerSecond: 10, maximumSeconds: 15 }]);
            assert.equal(report.recordingStart.includesGameAudio, true);
            // 상태의 첫 조작 컨트롤을 클릭 대상으로 고른다.
            const control = report.agentAfter.controls[0]; assert.ok(control);
            await evaluate('(input) => window.netstormAgent.netstorm_input(input)', [{ type: 'pointer', action: 'click', x: control.x, y: control.y }]);
            report.keyboardInput = await evaluate('(input) => window.netstormAgent.netstorm_input(input)', [{ type: 'key', action: 'press', key: 'Escape' }]);
            assert.equal(report.keyboardInput.accepted, true);
            await page.waitForTimeout(1800);
            report.recordingStop = await evaluate('(input) => window.netstormAgent.netstorm_recording_stop(input)', [{ download: true }]);
            assert.equal(report.recordingStop.downloadStarted, true); assert.ok(report.recordingStop.bytes > 1000);
            report.pcm = await evaluate('async (url) => { const context = new AudioContext({sampleRate:48000}); try { const bytes = await (await fetch(url)).arrayBuffer(), audio = await context.decodeAudioData(bytes), channel = audio.getChannelData(0); let sum = 0, maximum = 0; /* PCM 표본의 제곱 평균과 최대 진폭을 계산한다. */ for (const value of channel) { sum += value * value; maximum = Math.max(maximum, Math.abs(value)); } return {channels:audio.numberOfChannels,samples:audio.length,rms:Math.sqrt(sum/channel.length),maximum}; } finally { await context.close(); } }', [report.recordingStop.url]);
            assert.equal(report.pcm.channels, 2); assert.ok(report.pcm.samples > 1000); assert.ok(report.pcm.rms > 0.00001); assert.ok(report.pcm.maximum > 0.001);
            // 녹화 파일이 내려받아지는 Captures 폴더와 파일 목록이다.
            const captures = path.join(output, 'UserData', 'Captures'); let files = [];
            // 실제 다운로드 완료를 기다리며 비어 있는 파일을 성공으로 취급하지 않는다.
            for (let attempt = 0; attempt < 50; attempt++) {
                files = fs.existsSync(captures) ? fs.readdirSync(captures).filter(name => name.endsWith('.webm')) : [];
                if (files.length === 1 && fs.statSync(path.join(captures, files[0])).size === report.recordingStop.bytes) break;
                await page.waitForTimeout(100);
            }
            assert.equal(files.length, 1); report.savedCapture = path.join(captures, files[0]); assert.equal(fs.statSync(report.savedCapture).size, report.recordingStop.bytes);
            report.destroyRejectsAgent = await evaluate('() => { window.netstorm.destroy(); try { window.netstormAgent.netstorm_get_state(); return false; } catch (error) { return /수명/u.test(error.message); } }');
            assert.equal(report.destroyRejectsAgent, true);
            report.oldUrlAvailable = await evaluate('async (url) => { try { await fetch(url); return true; } catch { return false; } }', [report.recordingStop.url]);
            assert.equal(report.oldUrlAvailable, false);
            await evaluate('() => { window.netstorm.init(document.getElementById("netstorm_root")); return true; }');
            await enterMainMenu(page);
            report.reinitialized = await evaluate('() => window.netstormAgent.netstorm_get_state()'); assert.equal(report.reinitialized.state, 'mainMenu');
        }
    } else assert.equal(await page.evaluate(() => typeof window.netstormAgent), 'undefined');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
    await page.evaluate(() => { void window.netstorm.quit(); });
    await Promise.race([gameExit, new Promise((resolve, reject) => { const timer = setTimeout(() => reject(new Error('게임 종료 기한 초과')), 20000); timer.unref(); })]);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // MCP 서버 입력을 닫고 종료 코드가 0인지 확인한다.
    if (server) { server.stdin.end(); const [code] = await serverExit; report.serverExit = code; if (code !== 0) process.exitCode = 1; }
    if (browser) await browser.close().catch(() => {});
    // 실패했으면 게임을 강제 종료하고, 성공했는데 비정상 종료면 실패로 처리한다.
    if (game) { if (!report.ok) game.kill(); const [code, signal] = await gameExit; report.gameExit = { code, signal }; if (report.ok && code !== 0) process.exitCode = 1; }
    if (process.exitCode) report.ok = false;
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report));
}
