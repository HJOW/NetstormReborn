# E2743 Electron 정기 전체 회귀

기준 커밋 `f78012e4e`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2743-electron-user-data`에서 `node --test "tests/*.test.mjs"`를 실행했다. **3,860/3,860 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 1,495,517.0059ms다. 전체 로그와 종료 코드는 `extracted/e2743-electron-full.log`·`extracted/e2743-electron-exit.txt`에 있다. Windows 명령행 코드 페이지 때문에 일부 한글 검사명은 로그에서 깨졌으나 수치와 종료 코드는 확인했다.

회귀 중 추적 소스와 번들은 변경하지 않았다. E2636 MCP 첫 실패와 E2444 포트 충돌의 원인은 미확정이며 이 자동 회귀는 실제 메타 장면과 사용자 확인을 대신하지 않는다.
