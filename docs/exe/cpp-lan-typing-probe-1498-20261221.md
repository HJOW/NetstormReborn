# LAN 시작 중 입력 재현 탐색 1498

원본 10.78 디컴파일 `FUN_004b4df0`(1ah)은 다음 상태 7·서버 주소/포트·Zone 복제 후 연결 10/11을 정리하고, `FUN_004b8b20`(1bh)은 서버/대기 조건을 확인한 뒤 현재 상태 7과 주소/포트를 정해 직접 실행한다. 제품은 `ClientCampaignTransport.cpp`의 해당 수신기와 `UberLan.inc`의 공통 `LoadGeneralBattleWorldBody`를 연결한다. 로컬 TCP 대기실의 NRL1 경로는 `RequestLanBattle`에서 별도로 상태 7을 예약하므로 이를 실제 1ah/1bh 수신 시험으로 세면 안 된다. 공통 State7은 `CleanupNativeStateWorld` 뒤 명령창에 숨김 명령을 보낸다.

최신 제품과 상대 봇 두 프로세스, 격리된 사용자 데이터 및 로컬 TCP로 두 번 탐색했다. 대기실에서 Enter/문자 입력을 시도한 경우와 Fort 옵션 화면에서 먼저 입력을 시도한 경우 모두 `raw_chat_input`은 빈 값이었다. 화면상 대기실은 모달이며 Fort 화면도 Multiplayer Options 창이 활성화돼 있었다. 의도한 입력 상태가 성립하지 않아 두 시도 모두 전투 시작을 누르지 않았고 각 두 프로세스는 정상 종료 0, 보호 자료는 불변이었다. 보고·화면은 `extracted/cpp-lan-typing-probe-1498/`, `extracted/cpp-lan-typing-fort-1498/`에 있다.

이는 **NB12 재현 또는 미재현 판정이 아니다**. 실제 활성 입력과 메타 1ah/1bh 또는 같은 State7 전환을 연결하는 재현 방법을 마련한 다음 입력 내용·입력 활성 여부·양쪽 전투 로그인과 이탈 여부를 확인해야 한다. TCP 대기실이 모달이라 채팅 입력이 불가능한 점과 원래 메타 경로의 결과는 구분한다. 사용자 데이터·원본·게임 코드는 변경하지 않았다.
