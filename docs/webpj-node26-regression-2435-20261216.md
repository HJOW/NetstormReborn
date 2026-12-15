# 웹 Node26 정기 전체 회귀 (E2435, 2026-12-16)

고정 소스 E2434 `c6f2a0244`에서 Node 26.13.0 `node --test 'tests/*.test.mjs'`를 실행해 7,398/7,398 통과, 실패·취소·skip·todo 0, 종료 0, 194,783.5122ms를 확인했다. 새 HUD 공장 수명 검사 한 건이 이전 7,397건에서 늘었다. 사용자 자료는 `extracted/e2435-web26-user-data`, 로그와 종료 코드는 각각 `extracted/e2435-web26-full.log`·`extracted/e2435-web26-exit.txt`로 격리했다. 회귀 중 소스 변경·빌드·다른 전체 회귀·게임 창 실행은 없었다.

이번은 회귀 전용 단위이므로 다른 주기를 늘리지 않는다. Node26은 0/4, Electron은 3/3으로 다음 정기 회귀 차례, Node22는 5/8이다. 실제 NSInfo 장치·LAN 일치 판정은 포함하지 않는다.
