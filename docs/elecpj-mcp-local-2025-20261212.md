# Electron 로컬 MCP 연결 (E2025, 2026-12-12)

EL-7b는 `@ohah/electron-mcp-server` 0.1.0-rc.6을 `elecpj/package-lock.json`에 고정 설치하고 `elecpj/tools/netstorm-mcp-server.cjs`로 시작한다. 시작 시 자동 다운로드하지 않는다. 서버는 표준 입출력 MCP이고, E2022의 조회 경계가 명시된 단일 루프백 포트의 게임 페이지와 같은 포트의 페이지 WebSocket만 전달한다. 다른 앱과 Node 메인 프로세스 대상은 발견할 수 없다. 게임 및 모드 렌더러에는 Node를 직접 노출하지 않는다.

개발 저장소에서 의존성을 미리 설치한 뒤 `elecpj` 디렉터리에서 다음과 같이 게임을 명시적 분석 모드로 시작한다(일반 실행에는 디버깅 포트를 추가하지 않는다).

```powershell
.\node_modules\electron\dist\electron.exe --remote-debugging-port=9222 --remote-debugging-address=127.0.0.1 . --netstorm-mcp
```

MCP 클라이언트는 로컬 Node 22.13 이상으로 저장소의 `elecpj/tools/netstorm-mcp-server.cjs`를 실행하고 환경 변수 `NETSTORM_MCP_PORT=9222`를 전달한다. 포트는 9222~9225, 9229, 9230 중 하나를 게임과 일치하게 명시한다. 서버 프로세스를 종료하면 MCP가 끝나며 게임은 별도로 종료한다. 배포 게임에도 같은 디버깅 옵션을 명시할 수 있으나 MCP 실행기와 고정 패키지는 현재 개발 저장소의 로컬 설치에 있다. 이 문서는 배포판 동봉을 주장하지 않는다.

Windows x64 실제 개발 게임 창에서 127.0.0.1:9222 연결, MCP `initialize`/`list_pages`/`evaluate_script`/`take_screenshot`, 메인 메뉴·PNG 972,862바이트, 렌더러 `process`/`require` 부재, 페이지 오류·외부 HTTP 요청 0, 게임·서버 종료 코드 0을 확인했다. `extracted/e2025-mcp-local-final/report.json`과 `main-menu.png`는 재생성 가능한 Git 제외 자료다. `node elecpj/tools/smoke-mcp-local.mjs 새결과폴더`가 실제 창을 열어 재검증한다. Node 26과 22 집중 각 4/4는 가짜 다른 앱·Node 대상, 다른 포트 선택, 게임 소멸 뒤 자동 전환 거부도 실제 stdio MCP로 검증한다.

원본 패키지가 요구하는 Zod 3 범위는 [GHSA-mrhx-c7xc-m3w5](https://github.com/advisories/GHSA-mrhx-c7xc-m3w5)의 npm 감사 경고에 해당해 프로젝트에서 Zod 4.6.7을 고정 override했다. 이는 원 패키지의 선언 범위 밖이므로 위 실제 호출과 집중 검사의 범위만 호환 확인했다. `npm audit`은 해당 설치에서 취약점 0을 보고했으며, 감사 결과를 모든 기능의 안전성이나 호환성 증명으로 취급하지 않는다.

E2027에서 `--netstorm-mcp`를 명시한 창에 웹 게임 도구를 연결하고 상태·입력·PNG 및 수명 단위를 확인했다([호출법과 검증](elecpj-mcp-agent-2027-20261212.md)). 소리 포함 녹화와 실제 파일은 [E2028](elecpj-mcp-recording-2028-20261212.md)에서 확인했다.
