# E2231 — 일반 State7의 선택적 Audio 시작

Peer892의 실제 JS 시각 호출 스택을 조사했다. HUD 생산/입력 두 조회, 공통 정리의 장면 Frame 한 조회와 정리 말미 wall 한 조회 뒤, LAN 시작부가 음악 Request/Frame 두 조회를 추가했다. C++ ClientStateWorldCleanup.cpp는 WorldAudio로 공통 장면 정리를 실행하지만 UberLan.inc의 추가 StartScene(true)는 Client::Audio()가 있을 때만 실행한다. --no-audio는 Audio()가 null이며 무출력 WorldAudio는 별도로 살아 있다. 공통 정리를 제거하거나 시각을 생략할 문제가 아니라 두 서로 다른 음향 owner 선택의 차이다.

Electron 일반 시작부의 추가 호출에 실제 열린 오디오/옵션 조건을 연결했다. 공통 정리의 무출력 음악·시계/난수 수명은 그대로 유지한다. 공유 웹 코드는 변경하지 않았다. 호출자 탐색은 시계를 더 읽거나 기록을 건너뛰지 않고 원래 함수의 실제 호출 스택만 출력했다.

같은 E2229 기록의 앱 재생을 Start 뒤 첫 Peer892 State7/8 입력 직전까지 넓혔다. 2,460 전역 작업 중 마지막은0→2만 실행해 총7,993경계다. 첫 게임 포트 socket/ioctl/bind/listen은 원래212806700, 다음 socket/ioctl/connect는212806703, 두 select는212806706에서 소비한다. 입력 직전212806707과 게임/CRT 난수·시각 비트·State도 일치한다. 마지막 프레임의 입력 후 본문/Ready는 실행하지 않고 후속 범위로 남긴다. 실제 OS TCP를 다시 여는 대신 같은 보호 채널의 기록 장치를 사용한다.

관련 Node26/22 각47/47(163,328.9641ms / 218,588.6729ms), 기록 앱 각1/1(48,508.4157ms / 84,459.6752ms)이 통과했다. lint/build·대응표/공유 경계도 성공했고 Electron 제외 번들은7,892,457바이트다. Node26 첫 재생의 작업 수 출력만 이후 고정2,460 assertion으로 바꾸었으며 Node22는 이 assertion 포함 최종 소스를 실행했다.

HJOW-Athlon 예외 호스트에서 새 격리 두 창의 기존 sound/music0 검사와 별도 sound/music1 검사를 순차 실행했다. 새 NETSTORM_LAN_TEST_AUDIO=1 선택은 실제 options.audio=true와 열린 app._audio를 두 창에서 확인하고 기본 검사의 무음 설정을 유지한다. 두 실행 모두7관측·Start/State14/Ready·5초 유지·각976바이트 저장·종료0/포트 반납, errors/consoleErrors/외부 접속0이다. 근거는 extracted/e2231-lan-battle-start 및 e2231-lan-audio-on이다. 공격·사제 포획/희생·승리·편집 배치는 하지 않았다.

다음 입력 후 대기 본문 탐색은 아직 실패다. 제품 본문을 호출하면 Peer892 종료 표지 앞212806712에 밀리초가 남는다. C++가 로그인 대기에도 실행하는 주기 저장 기한 검사를 JS 대기 분기가 생략하는 경로를 확인했으며 별도 단위로 연결/대조한다. 정기 주기는 Electron1/3·웹 Node26 2/4·Node22 4/8이며 다음2단위 뒤 Electron/웹 Node26,4단위 뒤 웹 Node22 전체를 순차 실행한다.
