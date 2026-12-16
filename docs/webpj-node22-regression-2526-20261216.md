# E2526 웹 Node 22 정기 전체 회귀

- 고정 소스 `bd02b8b760a7d11e7f9f887b661103c62c5b6655`, Node.js 22.23.3, 사용자 자료 `extracted/e2526-web22-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2526-web22-full.log`: 7,400/7,400 통과, 실패·취소·skip·todo 0, 종료 코드 0, 214,441.7941ms. 종료 코드는 `extracted/e2526-web22-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. Electron 3/3 전체 회귀가 다음 차례이며 웹 Node26 3/4·Node22 0/8이다. EL-9-46 제품 HUD 결선은 미완료다.
