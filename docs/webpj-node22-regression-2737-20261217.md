# E2737 웹 Node22 정기 전체 회귀

기준 커밋 `0b9972a23`, Node 22.23.5와 격리된 `NETSTORM_USER_DATA=extracted/e2737-web22-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 7,409/7,409 통과, 실패·취소·skip·todo 0, 종료 코드 0, 245,507.5079ms다. 로그와 종료 코드는 `extracted/e2737-web22-full.log`·`extracted/e2737-web22-exit.txt`에 있다. 회귀 중 추적 소스와 번들은 변경하지 않았다.

이 자동 회귀는 실제 메타 장면이나 사용자의 수동 플레이 확인을 대체하지 않는다.
