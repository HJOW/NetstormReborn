# E2593 웹 Node 26 정기 전체 회귀

- 고정 소스 `012459efa`, Node.js 26.13.0, 사용자 자료 `extracted/e2593-web26-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2593-web26-full.log`: 7,406/7,406 통과, 실패·취소·skip·todo 0, 종료 코드 0, 166,931.5658ms. 종료 코드는 `extracted/e2593-web26-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 2/3, 웹 Node26 0/4, Node22 5/8이다. 실제 카메라 Client 공장과 메타 장면 호출은 EL-9-20에 남는다.
