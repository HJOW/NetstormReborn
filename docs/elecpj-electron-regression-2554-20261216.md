# E2554 Electron 정기 전체 회귀

- 고정 소스 `f25adda91f04a33bc92244582aa492fb794f7ae5`, Node.js 26.13.0, 사용자 자료 `extracted/e2554-electron-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2554-electron-full.log`: 3,732/3,732 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,430,243.2556ms. 종료 코드는 `extracted/e2554-electron-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 1/4, Node22 6/8이다. 제품 NSInfo 공장 전체 자식 수와 메타 종단 대조는 남는다.
