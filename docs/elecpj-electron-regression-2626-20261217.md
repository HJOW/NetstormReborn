# E2626 Electron 정기 전체 회귀

기준 커밋 `1195c3828`, Node 26.13.0 및 격리된 `NETSTORM_USER_DATA=extracted/e2626-electron-user-data`에서 `node --test 'tests/*.test.mjs'`를 실행했다. 3,769/3,769 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,411,427.8112ms다. 전체 로그와 종료 코드는 `extracted/e2626-electron-full.log`·`extracted/e2626-electron-exit.txt`에 있다. 별도 메타 TCP 장면이나 사용자 확인은 이 전체 회귀로 대체하지 않는다.
