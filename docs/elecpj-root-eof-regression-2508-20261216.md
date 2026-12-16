# E2508 Root TCP 종료 검사의 경쟁 조건 수정

- E2507은 State28 도달 직후 Root TCP10이 이미 닫혀 있다고 단정해 실패했다. 실제 `RootDirectory.reply`는 응답 송신 후 pending을 닫지만, Client의 Root 응답 수신과 EOF 처리·메시지 포트 응답·후속 Poll은 별도 단계다. Challenge 로그인 완료는 EOF 처리 완료의 근거가 아니다.
- 실제 main 소켓이 반환한 `count=-1, error=0` EOF 응답을 시험 장치에서 보유했다. State28까지 진행한 뒤에도 TCP10이 열린 것을 확인해 기존 단정이 성립하지 않는 순서를 재현했다. EOF를 그대로 전달한 뒤 기존 Root 수신 Poll을 기한 내 반복해 연결표에서 TCP10이 제거되는지 확인한다. TCP11 객체·열림과 현재 상태는 유지된다. 패킷·EOF 생성, 강제 close, 고정 대기 시간으로 성공을 만들지 않는다.
- State28 실제 부모는 기존 시험 범위 밖이므로 종료 확인은 TCP10의 기존 Poll만 사용한다. 전체 메타 Pump를 다시 실행하면 중단된 Challenge 응답도 재생돼 범위 밖 부모 오류가 다시 발생하므로 사용하지 않는다.
- Node26.13.0·Node22.23.3의 `netstorm-network-client.test.mjs` 각36/36 통과. 로그 `extracted/e2508-client26.log`, `extracted/e2508-client22.log`. Electron lint·port-map·boundaries 통과. 제품·공유 웹 소스 변경이 없어 번들 재빌드는 하지 않았다.
- E2507 실패 로그는 보존하며 전체 성공으로 대체하지 않는다. 다음 단계는 고정된 수정 소스에서 Electron 전체 회귀다. 별도 E2444 포트 충돌 원인 미확정은 이번 수정 범위가 아니다.
