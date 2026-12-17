# E2650 웹 Node22 정기 전체 회귀

기준 커밋 `c7f100f2f`, Node 22.23.5와 격리된 `NETSTORM_USER_DATA=extracted/e2650-web22-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 7,406/7,406 통과, 실패·취소·skip·todo 0, 종료 코드 0, 220,267.6925ms다. 로그와 종료 코드는 `extracted/e2650-web22-full.log`·`extracted/e2650-web22-exit.txt`에 있다. 회귀 중 추적 소스와 번들은 변경하지 않았다.

이 검사는 웹 자동 회귀이며 실제 메타 장면이나 사용자의 수동 플레이 확인을 대체하지 않는다.
