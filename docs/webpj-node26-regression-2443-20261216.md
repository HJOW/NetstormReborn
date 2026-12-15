# 웹 Node26 정기 전체 회귀 (E2443, 2026-12-16)

E2435 이후 비회귀 작업 4단위의 정기 회귀를 고정 소스 `58e317a5a`에서 실행했다. Node 26.13.0의 `node --test 'tests/*.test.mjs'`를 `webpj`에서 사용하고 `NETSTORM_USER_DATA`는 `extracted/e2443-web26-user-data`로 격리했다. 소스 변경·다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았으며 종료 직후 Git 상태는 깨끗했다.

**7,398/7,398 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 소요 179,815.9922ms다. 로그와 종료 코드는 각각 Git 제외 `extracted/e2443-web26-full.log`, `extracted/e2443-web26-exit.txt`다. 자동 회귀이며 실제 NSInfo HUD 일치의 근거는 아니다.

회귀 전용 단위는 다른 주기에 포함하지 않는다. Node26은 0/4로 재시작하고 Electron 3/3·Node22 1/8을 유지한다. 다음은 Electron 전체 회귀다.
