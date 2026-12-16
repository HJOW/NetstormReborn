# E2522 Electron 정기 전체 회귀

- 고정 소스 `5690688d7dd5915c66e89c54660c6650d74eb41e`, Node.js 26.13.0, 사용자 자료 `extracted/e2522-electron-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2522-electron-full.log`: 3,718/3,718 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,440,666.1865ms. 종료 코드는 `extracted/e2522-electron-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 0/4, Node22 5/8이다. EL-9-46 제품 HUD 결선과 CP1472 두 웹 대응표 행 판정은 남는다.
