// MCP 서버가 지정된 로컬 Netstorm 문서만 발견하도록 CDP 목록 조회를 제한한다.
// 사용: globalThis.fetch = restrictedDiscovery(원래 fetch, 허용 포트) 후 고정된 서버를 시작한다.
'use strict';

// 고정 서버가 실제로 탐색하는 포트만 선택할 수 있다.
const SERVER_PORTS = Object.freeze([9229, 9230, 9222, 9223, 9224, 9225]);

// 불분명한 포트와 서버가 탐색하지 않는 포트를 시작 전에 거부한다.
function parsePort(value) {
    if (typeof value !== 'string' || !/^[1-9]\d{3,4}$/u.test(value)) throw new TypeError('Netstorm MCP 포트를 지정하십시오.');
    const port = Number(value);
    if (!SERVER_PORTS.includes(port)) throw new RangeError('지원하지 않는 Netstorm MCP 포트입니다.');
    return port;
}

// CDP의 실제 페이지와 WebSocket 주소가 지정된 게임 출처·같은 로컬 포트인지 확인한다.
function isGameTarget(target, port) {
    if (!target || target.type !== 'page' || typeof target.id !== 'string' || !/^[a-z\d-]+$/iu.test(target.id)) return false;
    try {
        const page = new URL(target.url), socket = new URL(target.webSocketDebuggerUrl);
        return page.protocol === 'netstorm-app:' && page.hostname === 'game' && page.pathname === '/index.html' && !page.username && !page.password && !page.port
            && socket.protocol === 'ws:' && socket.hostname === '127.0.0.1' && Number(socket.port) === port
            && !socket.username && !socket.password && !socket.search && !socket.hash && socket.pathname === `/devtools/page/${target.id}`;
    } catch { return false; }
}

// 다른 포트는 실제 요청 없이 빈 목록을 주고, 허용 포트도 게임 페이지 외의 대상은 감춘다.
function restrictedDiscovery(originalFetch, port) {
    if (typeof originalFetch !== 'function' || !SERVER_PORTS.includes(port)) throw new TypeError('로컬 CDP 조회 설정이 올바르지 않습니다.');
    return async (input, options) => {
        if (typeof input !== 'string') throw new TypeError('허용하지 않은 CDP 조회입니다.');
        const url = new URL(input);
        if (url.protocol !== 'http:' || url.hostname !== '127.0.0.1' || url.pathname !== '/json' || url.username || url.password || url.search || url.hash || !SERVER_PORTS.includes(Number(url.port))) throw new Error('허용하지 않은 CDP 조회입니다.');
        if (Number(url.port) !== port) return Response.json([]);
        if (options?.method && options.method !== 'GET') throw new Error('허용하지 않은 CDP 조회 방식입니다.');
        const response = await originalFetch(input, { ...options, redirect: 'error' });
        if (!response.ok) return response;
        const targets = await response.json();
        if (!Array.isArray(targets)) throw new TypeError('CDP 대상 목록이 올바르지 않습니다.');
        return Response.json(targets.filter(target => isGameTarget(target, port)));
    };
}

module.exports = { SERVER_PORTS, parsePort, isGameTarget, restrictedDiscovery };
