// 지정된 로컬 Netstorm 페이지에만 연결하는 고정 Electron MCP 서버 실행기다.
// 사용: NETSTORM_MCP_PORT에 명시한 디버깅 포트를 설정하고 이 파일을 Node로 실행한다.
'use strict';

// 원본 서버를 읽기 전부터 포트 발견을 제한한다.
const { parsePort, restrictedDiscovery } = require('./netstorm-mcp-discovery.cjs');
// 검사와 lockfile이 대상으로 삼는 원본 서버 버전이다.
const SERVER_VERSION = '0.1.0-rc.6';

try {
    // 환경 변수에서 MCP 서버가 연결할 포트 번호를 읽어 검증한다.
    const port = parsePort(process.env.NETSTORM_MCP_PORT);
    // 설치된 electron-mcp-server의 버전 확인에 쓰는 패키지 정보다.
    const packageInfo = require('@ohah/electron-mcp-server/package.json');
    if (packageInfo.version !== SERVER_VERSION) throw new Error('고정된 Electron MCP 서버 버전이 아닙니다.');
    globalThis.fetch = restrictedDiscovery(globalThis.fetch, port);
    require('@ohah/electron-mcp-server');
} catch (error) {
    console.error('Netstorm MCP 서버를 시작하지 못했습니다:', error.message);
    process.exitCode = 1;
}
