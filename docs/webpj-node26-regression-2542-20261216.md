# E2542 웹 Node 26 정기 전체 회귀

- 고정 소스 `3180d224616c9f9d0fc48c8e27c2979fcbd6c906`, Node.js 26.13.0, 사용자 자료 `extracted/e2542-web26-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2542-web26-full.log`: 7,401/7,401 통과, 실패·취소·skip·todo 0, 종료 코드 0, 168,545.2315ms. 종료 코드는 `extracted/e2542-web26-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. Electron 3/3 전체 회귀가 다음 차례이며 웹 Node26 0/4·Node22 1/8이다. 실제 NSInfo 메타 장면 및 C++ 수명 대조는 EL-9-46에 남는다.
