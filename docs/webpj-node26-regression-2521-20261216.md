# E2521 웹 Node 26 정기 전체 회귀

- 고정 소스 `a0252f9abeb465bdc405f99842ce7e07da441e0f`, Node.js 26.13.0, 사용자 자료 `extracted/e2521-web26-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2521-web26-full.log`: 7,400/7,400 통과, 실패·취소·skip·todo 0, 종료 코드 0, 177,353.4667ms. 종료 코드는 `extracted/e2521-web26-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. Electron 3/3 전체 회귀가 다음 차례이며 웹 Node26 0/4·Node22 5/8이다. EL-9-46 제품 HUD 결선과 CP1472 두 웹 대응표 행 판정은 남는다.
