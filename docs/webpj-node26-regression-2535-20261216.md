# E2535 웹 Node 26 정기 전체 회귀

- 고정 소스 `7155e777ce6e8820b8a1b7e3ef7213bd873a1d18`, Node.js 26.13.0, 사용자 자료 `extracted/e2535-web26-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2535-web26-full.log`: 7,401/7,401 통과, 실패·취소·skip·todo 0, 종료 코드 0, 180,626.6609ms. 종료 코드는 `extracted/e2535-web26-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 2/3, 웹 Node26 0/4, Node22 5/8이다. EL-9-46 제외 TYPE·제품 HUD 결선은 미완료다.
