# E2557 웹 Node 22 정기 전체 회귀

- 고정 소스 `0b91d100b8c956b96399b4558948704f9b79a5e6`, Node.js 22.23.3, 사용자 자료 `extracted/e2557-web22-user-data` 격리. 검사 중 웹·Electron 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`, 로그 `extracted/e2557-web22-full.log`: 7,405/7,405 통과, 실패·취소·skip·todo 0, 종료 코드 0, 206,171.2192ms. 종료 코드는 `extracted/e2557-web22-exit.txt`에 있다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 다음 비회귀 작업 전 Electron 2/3, 웹 Node26 3/4, Node22 0/8이다. 메타 Player 메뉴의 현재 CS 조회와 제품 결선은 EL-9-46에 남는다.
