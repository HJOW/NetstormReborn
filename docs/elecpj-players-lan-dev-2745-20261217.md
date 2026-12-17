# E2745 개발판 두 창 Players 관측

기준 제품 커밋 `3f6291a78`의 개발판을 서로 다른 사용자 자료·Chromium 프로필로 실행해 로컬 서버와 두 참가자의 실제 전투에 진입했다. 각 창에서 메뉴막대 Players와 F9를 실제 입력으로 열었다. `extracted/e2745-players-lan-dev/report.json` 및 각 창의 `players-menu.png`·`players-f9.png`에 메뉴·화면을 보존했다.

양쪽 모두 Host·Peer 및 레벨을 표시하고 Host에 SERVER를 표시했다. F9의 두 항목은 실제 styled 문자열과 자식 메뉴를 보유했다. 두 프로세스 종료0, 각 약 169·194ms, 오류·외부 HTTP 0, 세 TCP 포트 재바인드 성공이다. 공격·포획·승리는 실행하지 않았다.

관측한 레벨은 호스트에서 Host 1·Peer 0, 피어에서 Host 0·Peer 1로 달랐다. 이는 각 Client의 현재 데이터에서 계산된 표시이며 전송·초기화·원본 동작 중 원인은 아직 판정하지 않았다. 실제 Core 바이트와 cpppj 같은 조건 대조가 남는다.

첫 실행 `extracted/e2744-players-lan-dev/`은 메뉴막대 표시 뒤 F9의 styled 문자열을 일반 라벨에서 읽으려 한 검사 도구가 시간 초과됐다. `Host/failure.png`에는 실제 F9 목록이 보인다. 실패 실행은 정상 종료 검증에 포함하지 않고 새 격리 폴더에서 styled 토큰·자식 및 화면으로 재검사했다. Electron lint·대응표·경계 통과.

개발판 두 창은 같은 PC이며, 별도의 배포판 두 창 확인과 위 레벨 차이 판정은 EL-9-42에 남는다.
