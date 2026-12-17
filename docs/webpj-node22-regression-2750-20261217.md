# E2750 웹 Node22 정기 전체 회귀

기준 커밋 `057bc00ac`, Node 22.23.5와 격리된 `NETSTORM_USER_DATA=extracted/e2750-web22-user-data`에서 `node --test "tests/*.test.mjs"`를 실행했다. **7,412/7,412 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 215,548.7669ms다. 전체 로그와 종료 코드는 `extracted/e2750-web22-full.log`·`extracted/e2750-web22-exit.txt`에 있다.

회귀 중 추적 소스와 번들은 변경하지 않았다. 이 자동 회귀는 실제 메타 장면이나 사용자 수동 플레이 확인을 대신하지 않는다.
