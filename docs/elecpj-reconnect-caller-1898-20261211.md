# E1898 — 일반 재접속의 실제 Client 장치·입력 caller

2026-12-11 HJOW-Athlon. 선행 `146a0e2f0` E1897. EL-9e3c1g2를 a 실제 장치/입력과 b 실패 안내 이탈 후처리로 나눴다. g2a의 구현·집중 및 Electron 전체 회귀를 마쳤으며 웹 전체 회귀도 통과했다. g는 g2b 뒤 판정한다. h 입력 뒤 연결 감시·i 전체 상태 복원·독립 두 창 Yes는 별도다.

## 구현과 경계

일반 StateReconnect/ForceServerDeath는 Guide/Gump 뒤에서 g1의 true/false를 실제 요청에 넘긴다. World 없는 메뉴에서도 같은 입력 큐를 소비하며 시작 질문의 실제 Yes HTML 명령도 이 큐에 들어간다. 뗌은 연결/파일/재접속 장치를 선택하지 않는다.

장치는 실제 장기 연결표 CloseAll, 현재 설정의 표시 부호화 이름, playerKnown 조건의 분산 SP DWORD→float, checking/assertDisplay·진단 로그, 현재 Gump serial을 사용한다. 요청 세대의 local/연결표가 바뀌면 효과를 거부한다. 서버 인수/원격 게시/삭제/거절 안내는 기존 실제 부모를 사용한다.

NotRestart는 지역 param·현재 Tell 이름/미션/설정 조회와 Native HTML 공장으로 생성한다. 진행 창 Cancel을 덧붙이지 않고 원문 단추·serial을 사용하며 transient 진행 serial은 보존한다. 안내 중 입력/Idle도 실제 같은 Gump/큐를 사용하며 일반 Leave/Tell 종료 뒤 해제한다. 초기 집중에서는 테스트가 NotRestart의 원문 LeaveBattle,1을 Tell로 잘못 예상하고 아직 입력 공개 전인 World에서 공통 활성 입력기를 호출해 실패했다. 원문 단추를 대조하고 실제 대기 입력 caller로 교정했다. 최초 편집의 private 필드 치환 구문 오류도 집중 실행에서 검출·수정했으며 이 실행들은 성공 수에 합산하지 않는다.

## 검증

최종 집중37/37·36,924.0076ms, Electron lint·대응표226행/원천 일치·경계56파일/28곳·14파일 통과. 실제 두 Client의 StateReconnect가 저장 서버 첫 후보를 선택해 공통 큐/next7/복구 표식/경로를 게시하고, ForceServerDeath가 실제 CloseAll·reader 뒤 같은 World의 State15→16 서버 인수를 실행했다. 현재 SP321.75·한국어 이름·실제 serial의 생성/삭제 예약·세대 교체 거부도 확인했다. 실제 시작 질문 HTML의 첫 Yes 명령은 저장 없음 거절을 다음 공통 Tick 안내로 보낸다.

Node22 집중37/37·42,747.0184ms, 최종 Electron 빌드(렌더러50,738ms·호스트14,496ms, 번들7,523,478바이트)와 정기 Electron 전체3,170/3,170·550,015.1269ms(실패/취소/skip/todo0)를 통과했다. 웹 Node26 정기 전체7,219/7,219·540,443.3385ms(실패/취소/skip/todo0) 통과. 다음 정기 차례는 Electron E1901·웹 Node26 E1902·웹 Node22 E1899다. 창·공격·포획·희생·승리는 실행하지 않았다.

## 후속 g2b에서 닫을 경계

CPP `UberReconnect.inc`의 서버 인수 자격에는 `!mission_`가 있다. 일반 입력이 미션에서도 선택 가능해졌으므로 이 조건을 실제 Guide와 대조하고 음성 검사를 추가한다. 또한 NotRestart의 원문 단추는 `LeaveBattle,1`이며 기존 `netstorm-general-battle-abort.js`는 알려진 Player의 일반 원격 이탈에서 미구현 `session.finalizeBattleLeave`를 명시 거절한다. 창 생성/serial·누름/뗌·원격 요청/인수의 성공을 그 단추의 완전한 실행으로 합산하지 않는다. g2b에서 CPP `RawCampaignSession.cpp:4218`의 CanLeave·Core 패널티/변경 통지·현재 지도 저장을 실제 Native 부모에 연결하고 해당 단추까지 검증한다.
