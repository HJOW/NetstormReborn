# E2761 Electron 정기 전체 회귀

E2760 뒤 비회귀 3단위(E2758·E2759·E2760)라 차례였다. 기준 커밋 `703d82c5d`, Node 26.13.0, `NETSTORM_USER_DATA=extracted/e2761-electron-user-data`로 격리해 `npm --prefix elecpj test`를 실행했다. **3,875/3,875 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 1,661,664.5372ms다. 로그와 종료 코드는 `extracted/e2761-electron-full.log`·`extracted/e2761-electron-exit.txt`에 있다. 회귀 중 추적 소스는 바꾸지 않았다(같은 작업 트리의 DN 세션 `dotnetpj/` 변경은 Electron 시험 대상과 겹치지 않는다).
