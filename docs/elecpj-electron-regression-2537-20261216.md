# E2537 Electron 정기 전체 회귀

- 고정 소스 `a3721908ab1f65ad4e0bf34d05ee73f29c3ea2ce`, Node.js 26.13.0, 사용자 자료 `extracted/e2537-electron-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2537-electron-full.log`: 3,726/3,726 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,448,281.4463ms. 종료 코드는 `extracted/e2537-electron-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 1/4, Node22 6/8이다. BattleInfo 제외 메뉴의 실제 TYPE·생산 장치 연결과 제품 HUD 공장 등록은 EL-9-46에 남는다.
