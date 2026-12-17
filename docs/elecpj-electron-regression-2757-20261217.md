# E2757 Electron 정기 전체 회귀

2026-12-17 중지 인계를 재개하면서 첫 작업으로 실행했다. 기준 커밋은 `43b8c4931`(문서 정리, 제품 소스는 E2756과 같음), Node 26.13.0이고 `NETSTORM_USER_DATA=extracted/e2757-electron-user-data`로 사용자 자료를 격리했다. `npm --prefix elecpj test`(호스트 번들 빌드 뒤 `node --test "tests/*.test.mjs"`) 결과는 **3,870/3,870 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 1,590,045.5679ms다. 전체 로그와 종료 코드는 `extracted/e2757-electron-full.log`·`extracted/e2757-electron-exit.txt`에 있다.

회귀 중 추적 소스와 번들은 바꾸지 않았다. 같은 작업 트리에서 다른 세션의 DN 작업(`dotnetpj/`)이 진행 중이었으며 Electron 시험 대상과 겹치지 않는다. E2636 MCP 첫 실패와 E2444 포트 충돌은 재발하지 않았고 원인은 여전히 미확정이다.
