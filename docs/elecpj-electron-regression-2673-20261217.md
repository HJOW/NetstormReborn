# E2673 Electron 정기 전체 회귀

기준 커밋 `d0f9c9839`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2673-electron-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 3,798/3,798 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,480,047.8284ms다. 전체 로그와 종료 코드는 `extracted/e2673-electron-full.log`·`extracted/e2673-electron-exit.txt`에 있다.

E2636에서 실패한 MCP 검사는 통과했으나 당시 원인은 확정하지 않는다. 회귀 중 추적 소스와 번들은 변경하지 않았다. 실제 메타 TCP 장면과 사용자 확인은 이 회귀로 대체하지 않는다.
