# E2532 Electron 정기 전체 회귀

- 고정 소스 `913f2f23ccec90f98a37f3201a5d782d77324e8e`, Node.js 26.13.0, 사용자 자료 `extracted/e2532-electron-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2532-electron-full.log`: 3,725/3,725 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,432,535.9725ms. 종료 코드는 `extracted/e2532-electron-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 0/3, 웹 Node26 2/4, Node22 3/8이다. 원문 대조에서 준비 장치의 선택 좌표 소유자 및 World 없는 메타 카메라 경계 차이를 확인했으며 다음 단위에서 수정한다. 제품 HUD 공장 등록은 EL-9-46에 남는다.
