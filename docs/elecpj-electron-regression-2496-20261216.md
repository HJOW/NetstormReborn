# E2496 Electron 정기 전체 회귀

- 고정 소스 `7b7430d97`, Node.js 26.13.0. 사용자 자료 `extracted/e2496-electron-user-data`로 격리.
- `node --test tests/*.test.mjs`, 로그 `extracted/e2496-electron-full.log`: 3,703/3,703 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,418,062.7215ms. E2444 포트 충돌 원인 미확정 항목은 유지한다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 2/4, Node22 7/8.
