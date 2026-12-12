# Electron 탐색·권한 출처 검사 (E2178)

격리 사용자 자료의 실제 Electron 게임 창에서 `window.open`과 최상위 `location` 이동을 실행했다. HTTPS 새 창과 이동은 게임 창을 교체하거나 새 창을 만들지 않고 외부 열기 경로에 전달됐다. HTTP·mailto 새 창도 같은 경로에 전달됐고 `file:`은 전달되지 않았다. 시험 중 Electron `shell.openExternal`만 관찰 함수로 바꾸어 실제 브라우저나 메일 프로그램을 열지는 않았다. 결과는 `extracted/e2178-navigation-final/report.json`이다.

별도 실제 창의 권한 검사에서 최상위 문서 전체화면·포인터 잠금이 동작했고 클립보드 읽기와 정제된 쓰기 권한의 실제 사전 조회가 허용됐다. 위치 조회는 거부되고 sandbox 하위 프레임의 포인터 잠금 요청도 거부됐다(`extracted/e2178-permission/report.json`). 클립보드의 기존 내용을 읽거나 바꾸지는 않았으므로 실제 복사·붙여넣기 동작을 이 검사로 주장하지 않는다. 네 허용 권한과 다른 창·문서·서브프레임의 요청/조회 조합은 [E2175 집중 검사](elecpj-permission-origin-2175-20261212.md)에서 확인했다.

두 실제 창에서 페이지 오류는 없었고 Electron lint도 통과했다. 재현 도구는 `node elecpj/tools/smoke-navigation-policy.mjs <새 결과 폴더>`와 `node elecpj/tools/smoke-permission-policy.mjs <새 결과 폴더>`다. 실제 창 실행은 AGENTS.md의 확인 규칙과 호스트 예외를 따른다. 이것은 해당 주소와 권한 사례의 관측이며 모든 외부 프로그램의 동작이나 OS 클립보드 기능 검사는 아니다.
