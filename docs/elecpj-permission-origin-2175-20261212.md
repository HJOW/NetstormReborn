# Electron 권한 요청 출처 확인 (E2175)

기존 `setPermissionRequestHandler`는 권한 이름만 확인해 다른 WebContents나 하위 프레임의 같은 이름 요청을 구분하지 않았고, 사전 조회 handler도 없었다. 두 handler를 같은 정책으로 연결해 현재 살아 있는 게임 창의 `netstorm-app://game/index.html` 최상위 문서에서 온 `fullscreen`, `pointerLock`, `clipboard-read`, `clipboard-sanitized-write`만 허용한다. 다른 창·프레임·문서·출처, 사용자 정보나 포트가 추가된 URL, 그 밖의 권한은 거부한다. 사전 조회에서 문서 URL이 제공되지 않을 때도 실제 창 문서와 주어진 origin을 확인한다.

Node26·22 집중 검사 각 2/2와 Electron lint·대응표·웹 경계 검사가 통과했다. 격리 사용자 자료를 쓴 실제 Electron 창에서 제품과 같은 정책 함수를 Electron 콜백에 관찰 래퍼로 연결해 최상위 전체화면·포인터 잠금의 실제 허용, 클립보드 읽기 권한 조회 허용, 위치 권한 조회 거부, `about:srcdoc` 하위 프레임 포인터 잠금 거부를 확인했다. 외부 HTTP 요청과 페이지 오류는 없었다(`extracted/e2175-permission-final/report.json`). 클립보드 내용은 읽지 않았다.

첫 시도는 관찰 코드에서 사용할 수 없는 `require`를 호출했고 두 번째는 시험 버튼이 iframe 클릭을 가렸다. 세 번째는 하위 프레임의 예상된 권한 거부 Promise를 잡지 않아 페이지 오류가 기록됐다. 관찰 호출·배치와 예상 거부 처리를 고친 마지막 시도만 통과로 센다. 재현은 `node elecpj/tools/smoke-permission-policy.mjs <새 결과 폴더>`다. 실제 창 실행은 AGENTS.md의 확인 규칙과 호스트 예외를 따른다.

이는 권한 경계의 부분 완료다. 실제 게임·모드의 CSP 호환성, 새 창과 탐색 차단 및 모든 허용 권한의 실제 기능은 EL-12에 남는다.
