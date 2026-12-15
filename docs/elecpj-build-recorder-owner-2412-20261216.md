# Electron Client 건설 기록기 수명 — E2412

기준은 E2411 `b540c8a16`다. Electron Client의 UI 준비 뒤 실제 커서와 장기 진단 상태를 보유하는 기록기를 설치하고, 같은 Client 종료에서 파일과 식별자를 반납한다. World 교체는 같은 기록기를 보존한다. 파일 장치는 실제 기록을 시작할 때만 요구하며 키 관문은 `player.special`, 현재 정지 상태, Ctrl·F6 누름을 읽는다. 배치 서식·게임 시각의 단정도 갱신·현재 Surface 실패 좌표를 쓰는 레이블도 준비했지만 입력과 배치 효과에는 아직 연결하지 않았다.

실제 임시 기록 파일과 로그 실패 뒤 재시작, 권한·World 교체·Client 교체·종료 및 기존 실제 편집 Client 정리 순서까지 Node26/22에서 각각 16/16 통과했다. 추가 생명주기 검사에서 실제 Client 준비 직후 recorder 1, 종료 뒤 0을 확인했다. 추가 시험 첫 준비는 현재 작업 디렉터리를 잘못 지정해 파일을 찾지 못했으며 경로를 고친 뒤 다시 실행했다. Electron lint/build·대응표/경계를 통과했다. 실제 Electron 새 프로세스의 메뉴에서도 recorder 1·recording 0·파일 null과 제한된 세 preload 함수, Node API 비노출·오류0·종료0을 확인했다. 격리 자료는 `extracted/e2412-recorder-electron-output/report.json`이다.

E2396 실제 C++ 세 참가자 입력을 같은 앱의 실제 기록기 설치로 다시 재생했다. 임의 recorder 값은 넣지 않았다. host begin의 Gameplay 및 청크 비교를 통과한 뒤 State 진행창 serial이 C++ 868, JS 312로 달라 실패했다. 로그 `extracted/e2412-lan-serial-diagnostic.log`. 이 진단의 프레임57에서 C++ 보고의 UI count/serial은 201/592이고 JS 관측은 71/166이다. 출력 경계의 차이도 따로 확인해야 하므로 차이의 원인을 아직 단정하지 않는다. 나머지 참가자·안정화 시점과 전체 재생은 미완료다. 현재 UI 차이는 임의 보정하지 않았으며 Ctrl+F6·실제 배치/레이블 연결도 후속 작업이다.
