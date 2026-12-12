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
const require = createRequire(path.join(root, 'package.json'));
const { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
const agentMode = process.env.NETSTORM_MCP_TEST_DEFAULT !== '1';
const report = { output, agentMode, errors: [], external: [], ok: false }; let game, gameExit, browser, server, serverExit;

// 지정 서버가 찾는 포트 중 현재 비어 있는 하나를 확인하고 곧바로 반납한다.
async function choosePort() {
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
    const port = await choosePort(); report.port = port;
    game = spawn(require('electron'), [`--remote-debugging-port=${port}`, '--remote-debugging-address=127.0.0.1', root, ...(agentMode ? ['--netstorm-mcp'] : [])], { env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }, stdio: ['ignore', 'pipe', 'pipe'], windowsHide: false });
    gameExit = once(game, 'exit'); game.stdout.resume();
    let stderr = '';
    const ready = new Promise((resolve, reject) => { const timer = setTimeout(() => reject(new Error('게임 디버깅 준비 기한 초과: ' + stderr)), 60000); game.stderr.on('data', chunk => { stderr += chunk.toString(); if (stderr.includes('DevTools listening on')) { clearTimeout(timer); resolve(); } }); game.once('exit', () => { clearTimeout(timer); reject(new Error('게임이 준비 전에 종료됐습니다: ' + stderr)); }); });
    await ready;
    const endpoint = new URL(stderr.match(/DevTools listening on (ws:\/\/\S+)/u)?.[1] ?? '');
    assert.equal(endpoint.hostname, '127.0.0.1'); assert.equal(Number(endpoint.port), port); report.debugAddress = endpoint.hostname;
    browser = await chromium.connectOverCDP(`http://127.0.0.1:${port}`);
    const context = browser.contexts()[0], page = context.pages()[0] ?? await context.waitForEvent('page');
    page.on('pageerror', error => report.errors.push(error.message)); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.screenshot({ path: path.join(output, 'main-menu.png') });
    server = spawn(process.execPath, [path.join(root, 'tools', 'netstorm-mcp-server.cjs')], { env: { ...process.env, NETSTORM_MCP_PORT: String(port) }, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
    serverExit = once(server, 'exit'); server.stderr.resume(); const send = mcpClient(server);
    const init = await send('initialize', { protocolVersion: '2025-06-18', capabilities: {}, clientInfo: { name: 'netstorm-smoke', version: '1' } });
    assert.equal(init.result.serverInfo.name, 'electron-mcp-server'); server.stdin.write(JSON.stringify({ jsonrpc: '2.0', method: 'notifications/initialized' }) + '\n');
    const call = (name, args = {}) => send('tools/call', { name, arguments: args });
    const pages = await call('list_pages'); report.pages = JSON.parse(pages.result.content[0].text).pages;
    assert.equal(report.pages.length, 1); assert.equal(report.pages[0].url, 'netstorm-app://game/index.html');
    const state = await call('evaluate_script', { function: '() => ({state:window.netstorm.state,node:typeof window.process,require:typeof window.require})' });
    report.state = JSON.parse(state.result.content[0].text); assert.equal(report.state.state, 'mainMenu'); assert.deepEqual([report.state.node, report.state.require], ['undefined', 'undefined']);
    const capture = await call('take_screenshot'); const image = capture.result.content.find(item => item.type === 'image');
    assert.equal(image.mimeType, 'image/png'); report.captureBytes = Buffer.from(image.data, 'base64').length; assert.ok(report.captureBytes > 1000);
    report.mcpEnabled = await page.evaluate(async () => (await window.netstormHost.info()).mcpEnabled); assert.equal(report.mcpEnabled, agentMode);
    if (agentMode) {
        await page.waitForFunction(() => Boolean(window.netstormAgent));
        const evaluate = async (fn, args = []) => JSON.parse((await call('evaluate_script', { function: fn, args })).result.content[0].text);
        report.agentBefore = await evaluate('() => window.netstormAgent.netstorm_get_state()'); assert.equal(report.agentBefore.state, 'mainMenu');
        assert.deepEqual(await evaluate('(input) => window.netstormAgent.netstorm_input(input)', [{ type: 'pointer', action: 'move', x: 100, y: 100 }]), { accepted: true, state: 'mainMenu' });
        await page.waitForTimeout(250);
        report.agentAfter = await evaluate('() => window.netstormAgent.netstorm_get_state()'); assert.deepEqual([report.agentAfter.pointer.x, report.agentAfter.pointer.y], [100, 100]);
        const agentCapture = await evaluate('() => window.netstormAgent.netstorm_capture()');
        assert.equal(agentCapture.content[0].mimeType, 'image/png'); report.agentCaptureBytes = Buffer.from(agentCapture.content[0].data, 'base64').length; assert.ok(report.agentCaptureBytes > 1000);
    } else assert.equal(await page.evaluate(() => typeof window.netstormAgent), 'undefined');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
    await page.evaluate(() => { void window.netstorm.quit(); });
    await Promise.race([gameExit, new Promise((resolve, reject) => { const timer = setTimeout(() => reject(new Error('게임 종료 기한 초과')), 20000); timer.unref(); })]);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    if (server) { server.stdin.end(); const [code] = await serverExit; report.serverExit = code; if (code !== 0) process.exitCode = 1; }
    if (browser) await browser.close().catch(() => {});
    if (game) { if (!report.ok) game.kill(); const [code, signal] = await gameExit; report.gameExit = { code, signal }; if (report.ok && code !== 0) process.exitCode = 1; }
    if (process.exitCode) report.ok = false;
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report));
}
