# E2652 Electron 정기 전체 회귀

기준 커밋 `68763e8a2`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2652-electron-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 3,789/3,789 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,474,015.7237ms다. 전체 로그와 종료 코드는 `extracted/e2652-electron-full.log`·`extracted/e2652-electron-exit.txt`에 있다.

E2636에서 실패한 MCP 검사는 통과했으나 당시 원인은 확정하지 않는다. 회귀 중 추적 소스와 번들은 변경하지 않았고 메타 참가자 이동·제거, 전투 추가·제거 및 항해의 독립 관측과 초안은 Git 제외 `extracted/`에 준비했다. 실제 메타 TCP 장면과 사용자 확인은 이 회귀로 대체하지 않는다.
