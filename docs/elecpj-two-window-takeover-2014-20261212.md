# 실제 두 창의 호스트 장애와 인수 — E2014

독립 사용자 폴더를 사용하는 개발 Electron 창 두 개에서 실제 LAN 대기실과 전투를 열었다. 양쪽 State14·Ready와 HUD, 각 976바이트 저장 파일을 확인한 뒤 시험이 소유한 호스트 프로세스만 의도적으로 종료해 실제 TCP 단절을 일으켰다. 두 차례 모두 남은 참가자는 같은 World를 유지하면서 `LanClient`에서 listener가 열린 `LanHost`로 전환하고 자신의 9번 연결과 State14·Ready를 회복했다.

두 실행에서 남은 참가자 번호 2와 SP 6,500을 보존했다. 두 번째 실행에서는 사제 SID15003, TYPE158, 소유자 2, 좌표 (121, 42)도 인수 전후 일치했다. 두 시도 모두 남은 창은 종료 코드 0, 약 175~176ms로 종료했고 대기실·양 게임 포트 세 개에 재바인드했다. 호스트의 SIGTERM은 시험이 의도한 장애이며 정상 종료로 세지 않는다. 관측한 두 창의 페이지 오류·콘솔 오류·외부 HTTP 요청은 없었다. 첫 관측은 사제 필드를 기록하지 않았다.

원시는 `extracted/e2014-lan-takeover-attempt1/`과 `extracted/e2014-lan-takeover-attempt2/`의 `report.json` 및 화면이다. 재현에는 `NETSTORM_LAN_TEST_TAKEOVER=1`을 지정해 `node elecpj/tools/smoke-lan-battle-start.mjs 새결과폴더`를 실행한다. 창 실행은 AGENTS.md의 확인 또는 호스트 예외 조건을 따른다. Electron lint·호스트 경계·대응표 검사도 통과했다.

이 결과는 한 생존자의 서버 인수만 확인한다. 종료된 참가자의 저장 상태로 Yes를 선택한 원격 재입장, 전체 객체와 전투 진행 보존, 새 배포 압축 해제본의 같은 시험은 남는다.
