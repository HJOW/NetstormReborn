# E2509 E2507 수정 후 Electron 전체 회귀

- 수정 기준 소스 `d600404ba`(E2508), Node.js 26.13.0. 사용자 자료 `extracted/e2509-electron-user-data` 격리. 실행 중 Electron·웹 소스와 번들 변경 없음. 다른 프로젝트의 병행 커밋은 이 검사의 소스 변경에 포함하지 않는다.
- `node --test tests/*.test.mjs`: 3,711/3,711 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,702,910.6351ms. 로그 `extracted/e2509-electron-full.log`, 종료 코드 `extracted/e2509-electron-exit.txt`.
- 이전 실패 항목 Root21→22→23/0Fh→24→25→26/1Ch→27도 1,174.0729ms에 통과했다. 실제 main EOF 응답 지연 상태에서 로그인 완료와 Root 열림이 공존함을 확인하고, 응답 해제 뒤 기존 Root 수신 Poll로 노드 삭제까지 검증했다. 상세 원인·수정·Node26/22 각36/36 근거는 [E2508](elecpj-root-eof-regression-2508-20261216.md)에 있다.
- E2507 실패는 검사 시점의 경쟁 조건으로 해결했다. 기존 실패 로그는 보존한다. 별도 E2444 포트 충돌 원인 미확정 항목은 유지한다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. 현행 Electron 0/3, 웹 Node26 1/4, Node22 6/8. 이번 요청인 마지막 Electron 전체 회귀 실패 해결을 마치며 NSInfo 실제 HUD 등 다른 잔여 작업은 착수하지 않는다.
