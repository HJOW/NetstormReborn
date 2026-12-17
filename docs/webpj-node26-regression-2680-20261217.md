# E2680 웹 Node26 정기 전체 회귀

기준 커밋 `0b1f51cc5`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2680-web26-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 7,407/7,407 통과, 실패·취소·skip·todo 0, 종료 코드 0, 184,388.6035ms다. 전체 로그와 종료 코드는 `extracted/e2680-web26-full.log`·`extracted/e2680-web26-exit.txt`에 있다. 회귀 중 추적 소스와 번들은 변경하지 않았다.

이 검사는 웹 자동 회귀이며 실제 메타 장면이나 사용자의 수동 플레이 확인을 대체하지 않는다.
