# E2460 Electron 정기 전체 회귀

- 고정 소스: `a1a7923e3` (E2459). Node.js 26.13.0. 사용자 자료는 `extracted/e2460-electron-user-data`로 격리했다.
- 실행: `node --test tests/*.test.mjs`. 로그: `extracted/e2460-electron-full.log`.
- 결과: 3,678/3,678 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,464,479.3661ms. E2444의 포트 충돌 원인 미확정 항목은 유지한다.
- 회귀만 수행해 다른 주기에는 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 1/4, Node22 2/8이다.
