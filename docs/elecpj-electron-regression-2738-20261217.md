# E2738 Electron 정기 전체 회귀

기준 커밋 `ba79dc92d`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2738-electron-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 3,847/3,847 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,570,137.3981ms다. 전체 로그와 종료 코드는 `extracted/e2738-electron-full.log`·`extracted/e2738-electron-exit.txt`에 있다.

회귀 중 추적 소스와 번들은 고정했다. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이며, 자연 메타 장면과 사용자 확인은 이 자동 회귀로 대체하지 않는다.
