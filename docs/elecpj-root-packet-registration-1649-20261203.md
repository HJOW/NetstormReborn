# E1649 — R 전역 패킷 등록

EL-9a2h의 `PacketRegistration.cpp`(`27e5a762cd22f787e7860f5a05d05918da3dbebc`)를 `elecpj/src/root/packet-registration.js`로 옮겼다. 같은 실제 Transport/등록표에서 callback·버전만 초기화하고 길이/entry 정체성을 보존한다. control→directory→login→routing→challenges의 실제 Install 계약을 순서대로 기다린 뒤 원문 observer/version 표와2번 종료 수신기를 등록한다.

원문104항목 중 폐기7f/80을 제외한102개에 버전1/정책0을 쓴다. NULL9개와 비NULL93개를 구별하며 비NULL 빈 관찰기도 함수 정체성을 유지한다. 동적 관찰기는 E1641 몸체와 호출 시 현재 lifecycle 진단을 쓴다. 83은 수신 전용이며 별도 모듈의 초기값을 유지한다. 초기화 중 실제 socket은 만들지 않는다.

활동 callback·Session 대여 중 초기화를 거부하고 await 동안 같은 Transport guard를 유지한다. 누락/실패한 Install은 앞선 reset/등록 효과만 남기고 다음 단계나 성공을 만들지 않는다. 구체적인 control/directory/login/challenges 구현과 최종 서버 기동은 후속이다. 검사 모듈의 Install 계약을 실제17종 수신기 완성으로 세지 않는다.

집중4/4, E1650과 집중8/8(0.331초), lint, 고정 작업본 Electron 전체527/527(652.827초)이 통과했다. 전체527은 E1648 Pump6·E1649 등록4·E1650 참가자4를 포함하고 후속 라우팅/로그인은 포함하지 않는다. 실패·취소·미실행0이며 단위별 수치를 합산하지 않는다. 근거는 Git 제외 `elecpj/out/e1649-focused.log`, `e1649-1650-focused.log`, `e1648-1650-lint.log`, `e1648-1650-electron-full.log`다. 웹 소스/번들은 변경하지 않았다.
