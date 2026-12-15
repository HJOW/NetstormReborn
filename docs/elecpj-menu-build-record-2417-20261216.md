# Electron 메뉴 건설 기록 입력 — E2417

기준은 Electron 정기 회귀 E2416 `2bb070aac`다. World가 없는 메인 메뉴에서 Electron의 Ctrl+F6만 같은 Client 입력 큐에 넣고, 기존 Editor 모달·대기·명령을 먼저 처리한 뒤 큐 머리의 해당 키를 Guide→Gump→기록기 순서로 전달한다. 다른 사건을 추월하지 않으며 일반 F6·키 뗌·다음 World의 입력은 소비하지 않는다. 메인 메뉴 대화창, 모드 패널, IME 조합에서는 새 키를 예약하지 않는다. 웹은 호스트 확장이 없어 기존 동작을 유지한다.

Node26/22 각각 Electron 집중·연관 9/9, 웹 관련 9/9, 양쪽 lint/build·웹 대응표/분리/번들 신선도 12/12·Electron 대응표/경계를 통과했다. 웹 번들은 6,152,256바이트다. 실제 Electron 새 프로세스의 World 없는 메뉴에서 특수 권한을 시험용으로 1로 설정한 뒤 Ctrl+F6 두 번으로 기록 시작·종료와 격리된 `0.rec` 생성(0바이트), 오류0·종료0을 확인했다. 결과 `extracted/e2417-menu-recorder-electron-output/report.json`. Chromium 최초 실행·설정 재실행도 1/1 통과했다(`extracted/e2417-web-first-run.log`).

임시 사본의 첫 테스트 준비는 작업 디렉터리를 잘못 지정해 실패했고, 통합 테스트는 테스트 호스트의 색표 파일 장치가 없어 실패해 메모리 색표를 지정한 뒤 다시 통과했다. 입력·파일 확인에서 특수 권한은 합성이며, 실제 배치·NSInfo 화면·LAN 전체 일치의 증거는 아니다.
