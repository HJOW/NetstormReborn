# E2527 Electron 정기 전체 회귀

- 고정 소스 `d8b1b574fe7db18307ec8b28677c6b736f75925e`, Node.js 26.13.0, 사용자 자료 `extracted/e2527-electron-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2527-electron-full.log`: 3,720/3,720 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,427,274.038ms. 종료 코드는 `extracted/e2527-electron-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 3/4, Node22 0/8이다. EL-9-46 제품 HUD 결선은 미완료다.
