# E2493 웹 Node 26 정기 전체 회귀

- 고정 소스 `da1fff1cd`, Node.js 26.13.0, 사용자 자료 `extracted/e2493-web26-user-data` 격리.
- `node --test tests/*.test.mjs`, 로그 `extracted/e2493-web26-full.log`: 7,399/7,399 통과, 실패·취소·skip·todo 0, 종료 코드 0, 186,926.6428ms.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 1/3, 웹 Node26 0/4, Node22 5/8.
