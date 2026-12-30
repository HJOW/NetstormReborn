// 고정 서버를 실제 stdio MCP로 시작하고 Netstorm 외 대상은 보이지 않는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import http from 'node:http';
import { spawn } from 'node:child_process';
import { createInterface } from 'node:readline';
import { once } from 'node:events';
import { fileURLToPath } from 'node:url';

// 원본 서버의 고정 포트 중 비어 있는 로컬 포트 하나만 시험에 사용한다.
async function listen(server) {
    // 허용된 로컬 포트를 차례로 시도해 비어 있는 포트에 서버를 열고 그 번호를 돌려준다.
    for (const port of [9222, 9223, 9224, 9225, 9229, 9230]) {
        try { await new Promise((resolve, reject) => { server.once('error', reject); server.listen(port, '127.0.0.1', () => { server.removeListener('error', reject); resolve(); }); }); return port; }
        catch (error) { if (error.code !== 'EADDRINUSE') throw error; }
    }
    throw new Error('MCP 시험에 쓸 로컬 포트가 없습니다.');
}

// 순서에 무관한 실제 JSON-RPC 응답을 요청 ID별로 기다린다.
function client(child) {
    const waiting = new Map(); let id = 0;
    createInterface({ input: child.stdout }).on('line', line => {
        const message = JSON.parse(line), pending = waiting.get(message.id);
        if (pending) { waiting.delete(message.id); clearTimeout(pending.timer); pending.resolve(message); }
    });
    return {
        send(method, params = {}) {
            const next = ++id;
            return new Promise((resolve, reject) => {
                const timer = setTimeout(() => { waiting.delete(next); reject(new Error('MCP 응답 기한 초과')); }, 10000);
                waiting.set(next, { resolve, timer }); child.stdin.write(JSON.stringify({ jsonrpc: '2.0', id: next, method, params }) + '\n');
            });
        },
    };
}

test('고정 서버의 실제 MCP 목록은 게임 페이지가 사라져도 다른 앱으로 넘어가지 않는다', async () => {
    let present = true, requests = 0, port;
    const events = []; // 동시 회귀 실패에서 실제 요청과 연결 종료의 순서·시각을 구별한다.
    const server = http.createServer((request, response) => {
        const started = Date.now(); events.push({ event: 'request', path: request.url, at: started });
        response.once('finish', () => events.push({ event: 'finish', elapsed: Date.now() - started }));
        response.once('close', () => events.push({ event: 'close', elapsed: Date.now() - started, finished: response.writableFinished }));
        requests++; response.setHeader('content-type', 'application/json');
        const socket = `ws://127.0.0.1:${port}/devtools/page/ABC123`;
        const other = { id: 'ABC123', title: '다른 앱', type: 'page', url: 'https://example.com/', webSocketDebuggerUrl: socket };
        const game = { ...other, title: 'NetStorm', url: 'netstorm-app://game/index.html' };
        response.end(JSON.stringify(present ? [other, game, { ...game, type: 'node' }] : [other]));
    });
    port = await listen(server);
    const child = spawn(process.execPath, [fileURLToPath(new URL('../tools/netstorm-mcp-server.cjs', import.meta.url))], { env: { ...process.env, NETSTORM_MCP_PORT: String(port) }, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true });
    const exited = once(child, 'exit'); child.stderr.resume(); const mcp = client(child);
    try {
        const initialized = await mcp.send('initialize', { protocolVersion: '2025-06-18', capabilities: {}, clientInfo: { name: 'netstorm-test', version: '1' } });
        assert.equal(initialized.result.serverInfo.name, 'electron-mcp-server');
        child.stdin.write(JSON.stringify({ jsonrpc: '2.0', method: 'notifications/initialized' }) + '\n');
        const tools = await mcp.send('tools/list');
        assert.ok(tools.result.tools.some(tool => tool.name === 'list_pages'));
        const call = () => mcp.send('tools/call', { name: 'list_pages', arguments: {} });
        const first = await call(), pages = JSON.parse(first.result.content[0].text).pages;
        assert.deepEqual(pages.map(page => page.url), ['netstorm-app://game/index.html'], `포트 ${port}, 요청 이력 ${JSON.stringify(events)}`);
        const selected = await mcp.send('tools/call', { name: 'select_port', arguments: { port: port === 9229 ? 9230 : 9229 } });
        assert.equal(Boolean(selected.result.isError), false);
        const afterSelection = await call(); assert.deepEqual(JSON.parse(afterSelection.result.content[0].text).pages.map(page => page.url), ['netstorm-app://game/index.html']);
        present = false;
        const after = await call(); assert.deepEqual(JSON.parse(after.result.content[0].text).pages, []);
        assert.ok(requests >= 2);
    } finally { child.stdin.end(); await exited; await new Promise((resolve, reject) => server.close(error => error ? reject(error) : resolve())); }
});
