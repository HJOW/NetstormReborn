# LAN 전투 중 해상도와 NB31 판정 (E2173)

NB31은 원래 공식 존에 로그인한 Fort가 해상도 변경에 따른 재시작 뒤에도 존에 남는 문제다. 공식 존 기능은 폐기되었고 Electron은 LAN만 지원한다. Electron의 `display.applySize`는 실행 중 호스트 창과 설정을 바꾸며 프로세스를 재시작하지 않으므로 원래 공식 존의 재시작 경로는 해당하지 않는다. C++의 공식 존 비활성 판정은 [별도 기록](exe/cpp-known-bugs-status-20261111.md)을 참조한다.

대신 격리 사용자 자료를 쓰는 실제 개발 Electron 두 창에서 LAN 전투를 시작하고, 피어의 Options → Resolution을 800×600, 호스트를 1280×720으로 마우스로 변경했다. 두 창 모두 기존 World와 전송 객체가 동일했고 5초 뒤에도 State14·Ready를 유지했다. 피어 사제 SID15002를 실제 선택·이동했을 때 양쪽 좌표가 (124,44)에서 (127,45)로 바뀌고 호스트가 이동 패킷 40h를 수신했다. 두 앱은 종료 코드 0으로 종료했으며 세 대기실·게임 TCP 포트에 다시 바인드했다. 페이지·콘솔 오류와 외부 HTTP 요청은 없었다. Electron lint도 통과했다.

원시 결과와 화면은 `extracted/e2173-lan-resolution/`이다. 재현은 `NETSTORM_LAN_TEST_RESOLUTION=1`을 설정하고 `node elecpj/tools/smoke-lan-battle-start.mjs <새 결과 폴더>`를 실행한다. 실제 창 실행 시 AGENTS.md의 확인 규칙과 호스트 예외를 따른다. 이 결과는 로컬 전투 중 즉시 해상도 변경과 해당 프로세스 종료·포트 반환의 검사이며, 공식 존 서버나 별도 PC의 참가자 명단 정리를 검증한 것은 아니다.
