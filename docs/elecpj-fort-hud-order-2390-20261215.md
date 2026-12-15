# Fort HUD 초기 도킹 순서 — WB E2390

E2374 C++ LAN 입력에서 host 로비의 Start Battle 버튼 중심은 x=466이지만 JavaScript는 508이었다. E2385에서 C++ 실제 세 창의 Fort 직전과 로비 지도 영역이 left=0임을 확인했다. JavaScript에서는 World 도킹이 Fort 후처리보다 늦어 구분선이 85로 되돌아갔다.

C++ `WithExistingEditorInstallUi`는 World HUD의 최초 도킹 뒤 `ApplyExistingEditorAfterCheckpoint`의 현재 HUD 명령을 실행한다. Electron은 최초 도킹을 State 확정 뒤의 생산 UI 연결에서 수행해 순서가 반대였다. 실제 HUD의 최초 도킹만 설치 UI callback으로 옮겨 Fort 후처리보다 먼저 실행한다. Player/생산 UI 연결과 State 확정은 기존 수명을 유지하고, 이어지는 World bind는 이미 도킹한 같은 HUD를 재사용한다. 현재 HUD가 없으면 오류를 반환한다.

대화창 없는 fullDeck0 조건의 검사에서 기존 코드는 완료 뒤 지도 left85로 실패했고 수정 후 left0을 유지했다. 임시 E2374 입력 진단 재생에서도 버튼 중심은 C++과 같은 466/557이 됐다. 이 재생은 미구현 기록기 식별자를 1로 가정했으며 이후 State의 창 식별자·시간 알림 차이에서 실패했다. 따라서 전체 실제 재생 일치가 아니다. 해당 진단 로그는 `extracted/e2389-chunk-integration-draft/fort-hud-isolated-diagnostic.log`다.

Electron lint/build·대응표·경계와 실제 UI·State·설치 수명 검사는 Node26·22 각 38/38 통과했다. 기존 LAN 검사기의 격리 사본에 읽기 전용 지도 영역 조회만 추가해 실제 Electron 두 창을 실행한 결과, 두 참가자의 로비 영역은 `(0,0,1024,768)`이었고 두 참가자 모두 전투 준비에 도달한 뒤 종료0이었다. 호스트 버튼 중심 x=466이며 세 TCP 포트도 종료 후 재사용에 성공했다. 포획·희생이나 적 공격은 하지 않았다. 결과와 각 사용자 자료는 `extracted/e2390-fort-smoke-output/`, 실행 로그는 `extracted/e2390-fort-smoke.log`다.
