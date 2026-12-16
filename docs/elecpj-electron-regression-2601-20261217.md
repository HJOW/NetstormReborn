# E2601 Electron 정기 전체 회귀

- 고정 소스 `b81c17ee1`, Node.js 26.13.0, 사용자 자료 `extracted/e2601-electron-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2601-electron-full.log`: 3,755/3,755 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,445,037.391ms. 종료 코드는 `extracted/e2601-electron-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 0/4, Node22 1/8이다. 메타 장면과 참가자 생성 수신 종단은 EL-9-20·22에 남는다.
