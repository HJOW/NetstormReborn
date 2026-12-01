# Electron 편집 UI 준비와 State 확정 — WB04-E1561

`makeSessionEditorInstallUi`는 E1560의 실제 checkpoint 뒤 동일 Session의 Devastation·CarrierDrop·PriestPrayer·Builder·GameplayPlacement·Cursor를 준비한다. CPP `RawCampaignSession.cpp`의 `PrepareExistingEditorWorldUi`·`WithExistingEditorInstallUi`·`CommitExistingEditorInstall` 중 독립 편집 State1/2 경로를 연결했다. 준비된 World 대여와 ordinary State6·EditorLocalTransport 등록은 후속이다.

UI callback과 checkpoint 후처리는 동기 범위에서 한 번 실행한다. checkpoint/World 정상 종료, 같은 Client State와 외곽 Session 수명을 확인한다. UI 실패 시 이미 생긴 모듈과 외부 효과를 보존하고 범위만 닫으며 재준비와 공개를 거부한다.

최종 공개는 실제 `RawLocalMissionState.run`의 공통 확정 뒤에만 가능하다. 진입 요청과 이전 phase의 36DWORD, old/phase/current의 이웃 stale DWORD, immediate=0·current=0·next=4를 확인하고 그 뒤 한 번만 loaded를 설정한다. UI callback 안에서 임시 loaded를 켜지 않는다. 실제 DOM 생산 창과 편집 입력/IPC를 붙이는 작업은 남았으며 창 진입 완료로 세지 않는다.

## 검증

E1560 실제 Session/보호 파일 장면을 공통 지원 파일로 옮기고 기존6건을 유지했다. 추가4건은 실제 checkpoint·커서/배치·Native State Run 정상 확정, 인접 DWORD 변조, UI 예외의 부분 효과와 재시도 금지, checkpoint 전/다른 State/비편집6/반납된 Session 거부를 확인한다. HUD 명령·ser22 음악 요청·팔레트·실제 AddIsland 입력 예약도 검사한다. 게임 프레임과 실제 DOM/음향 재생은 실행하지 않았다.

Node26 집중10/10(19.857초, `elecpj/out/e1561-focused.log`), Electron 전체182/182(58.434초, 실패/취소/미실행0, `e1561-electron-tests.log`), Node22 추가 집중4/4(15.458초, `e1561-node22-focused.log`), lint 통과(`e1561-lint.log`). 공유 웹 제품 소스·번들·보호 원본/CD는 변경하지 않았다.
