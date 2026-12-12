# Electron 45 WebMCP 지원 판정 (E2021, 2026-12-12)

EL-7a는 현재 앱의 `netstorm-app://game/` 문서에서 실제 Document WebMCP 등록이 가능한지를 판정한다. 대상은 Windows x64 개발 앱 Electron 45.5.0 / Chromium 156.0.8078.109이다. 시험용 사용자 폴더를 분리하고 각 앱 창을 순서대로 열었다. 도구는 `node elecpj/tools/smoke-webmcp-capability.mjs 새결과폴더`로 재실행할 수 있다.

- 기본 실행: 보안 컨텍스트이지만 `document.modelContext`는 없다. 단순한 기본값 관찰만으로 미지원이라고 판정하지 않았다.
- `WebMCPTesting`, `WebMCP`, 둘의 조합, `OriginAgentClusterDefaultEnabled` 조합, `--enable-experimental-web-platform-features`: `document.modelContext.registerTool`은 나타나지만 `originAgentCluster`는 false이고 게임 도구 등록에서 `SecurityError: document.modelContext cannot be used when document.domain is enabled.`가 발생했다. CDP WebMCP 도메인은 켜지지만 등록된 게임 도구는 없다. 각 주 메뉴는 열렸고 렌더러 Node API와 외부 HTTP 요청은 관찰되지 않았다.
- 헤더 적용 실험은 제품을 바꾸지 않고 개발 앱 복사본의 프로토콜 응답에 `Origin-Agent-Cluster: ?1`을 추가해 최초 탐색부터 시험했다. 헤더 없는 같은 복사본은 주 메뉴에 진입했으나 헤더가 있는 복사본은 자동화 연결이 종료되거나 30초 내 정상 시작되지 않았다. 스트림과 버퍼 응답을 모두 시도했다. 타임아웃 뒤 자동화가 프로세스를 종료하므로 종료 코드만으로 충돌 원인을 단정하지 않는다.
- [Electron 결함 보고 #56075](https://github.com/electron/electron/issues/56075)는 같은 Electron/Chromium 버전에서 특권 사용자 정의 프로토콜의 해당 헤더가 앱을 중단시키는 별도의 재현 사례를 보고한다. 보고 사례는 macOS의 iframe이므로 이 Windows 실험의 실패 원인을 증명하지는 않는다. [Chromium 보안 변경](https://issues.chromium.org/issues/519500882)은 출처별 격리 없이 도구를 등록할 수 없는 조건의 근거다.

현재 앱의 안전한 기존 주소와 Electron 45 조합에서는 웹 도구를 등록할 수 없다고 판정한다. 다른 주소 체계나 추후 Electron 버전의 일반적인 지원 여부를 부정하는 결론은 아니다. EL-7b는 사용자 지시대로 고정 버전의 `electron-mcp-server` 대체 경로를 구현하고, EL-7c에서 실제 조작·캡처·소리 녹화를 확인한다. 실험 결과는 `extracted/e2021-webmcp-capability-attempt4/report.json`, 헤더 실험은 attempt5~7에 있다(생성 산출물은 Git에 넣지 않는다).
