# E2742 웹 Node26 정기 전체 회귀

기준 커밋 `bb67fe621`, Node 26.13.0과 격리된 `NETSTORM_USER_DATA=extracted/e2742-web26-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. **7,409/7,409 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 180,592.0862ms다. 전체 로그는 `extracted/e2742-web26-full.log`에 있다. Windows PowerShell 출력 인코딩 때문에 한글 검사명은 로그에서 일부 깨졌으나 수치와 종료 코드는 확인했다.

회귀 중 추적 소스와 번들은 변경하지 않았다. 자동 회귀는 실제 메타 장면이나 사용자 수동 플레이 확인을 대신하지 않는다.
