// 고정 MCP 서버가 다른 포트·출처·메인 프로세스를 발견하지 못하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

// 제품 CommonJS 경계를 그대로 불러온다.
const require = createRequire(import.meta.url);
const { parsePort, isGameTarget, restrictedDiscovery } = require('../tools/netstorm-mcp-discovery.cjs');
// 실제 Chromium이 내는 게임 페이지의 최소 대상이다.
const game = { id: 'AB12-CD34', type: 'page', url: 'netstorm-app://game/index.html', webSocketDebuggerUrl: 'ws://127.0.0.1:9222/devtools/page/AB12-CD34' };

test('명시한 서버 지원 포트만 수락한다', () => {
    assert.equal(parsePort('9222'), 9222);
    // 빈 값·잘못된 표기·허용하지 않은 포트를 각각 거부한다.
    for (const value of ['', '0', '09222', '9222x', '65535', 9222]) assert.throws(() => parsePort(value));
});

test('게임 출처와 같은 로컬 포트의 정확한 페이지 소켓만 수락한다', () => {
    assert.equal(isGameTarget(game, 9222), true);
    const changes = [
        { type: 'node' }, { url: 'https://example.com/' }, { url: 'netstorm-app://other/index.html' }, { url: 'netstorm-app://game/other.html' },
        { webSocketDebuggerUrl: 'ws://127.0.0.1:9229/devtools/page/AB12-CD34' },
        { webSocketDebuggerUrl: 'ws://example.com:9222/devtools/page/AB12-CD34' },
        { webSocketDebuggerUrl: 'ws://127.0.0.1:9222/devtools/page/OTHER' },
        { webSocketDebuggerUrl: 'ws://127.0.0.1:9222/devtools/page/AB12-CD34?x=1' },
    ];
    // 다른 프로세스·출처·소켓이 한 건이라도 통과하면 실패한다.
    for (const change of changes) assert.equal(isGameTarget({ ...game, ...change }, 9222), false);
});

test('다른 포트에 접속하지 않고 선택한 포트에서도 게임 페이지만 남긴다', async () => {
    const calls = [];
    const fetch = restrictedDiscovery(async (url, options) => { calls.push([url, options.redirect]); return Response.json([game, { ...game, type: 'node' }, { ...game, url: 'https://other/' }]); }, 9222);
    assert.deepEqual(await (await fetch('http://127.0.0.1:9229/json')).json(), []);
    assert.deepEqual(await (await fetch('http://127.0.0.1:9222/json')).json(), [game]);
    assert.deepEqual(calls, [['http://127.0.0.1:9222/json', 'error']]);
    await assert.rejects(fetch('http://example.com:9222/json'));
    await assert.rejects(fetch('http://127.0.0.1:9222/other'));
    await assert.rejects(fetch('http://127.0.0.1:9222/json', { method: 'POST' }));
});
