# E2552 웹 Node 26 정기 전체 회귀

- 고정 소스 `f769c1f48e358b79fe635967654c7238d0dbcc1a`, Node.js 26.13.0, 사용자 자료 `extracted/e2552-web26-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2552-web26-full.log`: 7,405/7,405 통과, 실패·취소·skip·todo 0, 종료 코드 0, 166,664.9818ms. 종료 코드는 `extracted/e2552-web26-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 2/3, 웹 Node26 0/4, Node22 5/8이다. NSInfo 실제 메타 대조와 LAN State7 HUD 재생성 관측은 남는다.
