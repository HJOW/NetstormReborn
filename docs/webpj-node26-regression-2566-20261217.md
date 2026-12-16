# E2566 웹 Node 26 정기 전체 회귀

- 고정 소스 `c8ab2f82e`, Node.js 26.13.0, 사용자 자료 `extracted/e2566-web26-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2566-web26-full.log`: 7,406/7,406 통과, 실패·취소·skip·todo 0, 종료 코드 0, 181,872.4186ms. 종료 코드는 `extracted/e2566-web26-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 1/3, 웹 Node26 0/4, Node22 5/8이다. E2565 진행창 차이는 EL-9-46·51에 남는다.
