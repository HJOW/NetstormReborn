# E2756 웹 Node26 정기 전체 회귀

기준 커밋 `8438e951f`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2756-web26-user-data`에서 `node --test "tests/*.test.mjs"`를 실행했다. **7,412/7,412 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 173,649.3062ms다. 전체 로그와 종료 코드는 `extracted/e2756-web26-full.log`·`extracted/e2756-web26-exit.txt`에 있다. Windows 명령행 코드 페이지 때문에 일부 한글 검사명은 로그에서 깨졌으나 수치와 종료 코드는 확인했다.

회귀 중 추적 소스와 번들은 변경하지 않았다. 이 자동 회귀는 실제 메타 장면이나 사용자 수동 플레이 확인을 대신하지 않는다. 회귀 완료 뒤 사용자 요청으로 목표를 중지하며, Electron 정기 전체 회귀는 재개 시 남는다.
