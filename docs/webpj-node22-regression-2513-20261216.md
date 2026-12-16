# E2513 웹 Node 22 정기 전체 회귀

- 고정 소스 `04251f555eafc98e3b3a71052f36ee13f87d8b35`, Node.js 22.23.3, 사용자 자료 `extracted/e2513-web22-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2513-web22-full.log`: 7,399/7,399 통과, 실패·취소·skip·todo 0, 종료 코드 0, 216,419.4067ms. 종료 코드는 `extracted/e2513-web22-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 1/3, 웹 Node26 3/4, Node22 0/8이다. 다음은 EL-9-46 NSInfo 실제 HUD 결선이다.
