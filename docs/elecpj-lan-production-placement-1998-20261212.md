# 실제 두 창의 생산물 배치와 삭제기 공유 — E1998

개발 Electron 두 창에서 호스트가 신전과 작업장을 완공하고 실제 생산 패널에서 `thunderBattery`(TYPE77)를 집어 지형에 배치했다. 두 World의 배치 결과는 SID15236, 좌표 `(132, 210)`, 건설 중 상태가 같았고 호스트 SP는 각각 700→300이었다. 피어 화면의 실제 객체 적중과 스크린샷도 확인했다. 이 실행은 배치 직후까지 확인한 것이며 완공이나 피어 자신의 생산은 검사하지 않았다. 결과와 화면은 `extracted/e1998-lan-production-placement-attempt2/`에 있다.

첫 실행은 같은 배치와 SP 복제에 성공했지만 호스트에 `baseDestroy == curDestroy` 및 `curPostDestroy == basePostDestroy` 진단 105건이 발생해 실패했다(`attempt1/`). Native 저장소의 삭제기와 World의 공통 삭제 콜백이 서로 다른 깊이 카운터를 보유한 것이 원인이었다. Native World가 장기 저장소의 실제 삭제기를 빌리도록 수정했고 독립 웹 World는 기존 지역 삭제기를 유지한다. 실제 제품 Session에서 두 삭제기가 동일한지 검사하는 회귀는 수정 전에 실패하고 수정 후 통과했다.

수정 후 실물 재검사에서는 양쪽 JavaScript 오류·콘솔 오류·외부 HTTP 요청이 없고, 종료 코드 0 및 대기실·게임 TCP 세 포트 재바인드를 확인했다. Electron 전체 3,236/3,236, 제품 관련 Node26·22 각 21/21, 웹 World 관련 Node26·22 각 40/40, 양쪽 lint/build와 Electron 경계·대응표가 통과했다. 수정 전 전체 회귀도 통과했지만 최종 정기 회귀에는 수정 후 결과만 사용한다.
