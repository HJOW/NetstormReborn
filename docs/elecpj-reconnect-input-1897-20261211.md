# E1897 — 일반 재접속 입력의 reload 구분

2026-12-11 HJOW-Athlon, 선행 `b85d002e8`(E1896). EL-9e3c1g를 명령/후보 선택 g1과 실제 장치/앱 caller g2로 나눴다. g1 완료이며 g·시작 질문 Yes의 제품 복귀는 아직 미완료다.

CPP `UberGump.cpp:1752`의 StateReconnect(0x020000ab)는 true, ForceServerDeath(0x020000a9)는 false를 같은 요청 부모에 전달한다. 미선택은 통과하고 뗌은 부모를 요구하거나 실행하지 않는다. `requestLanBattleReconnect`에 기본 false인 명시 boolean reloadFile을 추가해 자동 감시의 기존 동작을 유지하고 저장 복귀의 후보 시작/제외/소진 정책을 실제 Raw 모듈로 전달했다. 잘못된 값은 파일/Client를 빌리기 전에 거절한다.

집중20/20·173.909ms, Node22 20/20·470.5542ms, 연관 실제 제품 Client/복구 읽기·시작 검사22/22·29,330.708ms, Electron lint 통과. 저장된 서버를 수동 첫 후보로 선택해 next7/복구 표식/SP를 게시하는 것과 자동에서는 기존 서버를 제외해 안내/삭제로 끝나는 것을 구분한다. 실제 앱 입력 caller·연결표/설정/SP·살아 있는 안내 serial의 장치는 g2에서 연결한다. 독립 두 앱/전체 상태 복원은 i·EL-9e3c2에 남는다.
