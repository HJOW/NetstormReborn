# 웹 Node22 정기 전체 회귀 (E2441, 2026-12-16)

E2427 이후 비회귀 작업 8단위의 정기 회귀를 고정 소스 `493967699`에서 실행했다. Node 22.23.3의 `node --test 'tests/*.test.mjs'`를 `webpj`에서 사용하고 `NETSTORM_USER_DATA`는 `extracted/e2441-web22-user-data`로 격리했다. 소스 변경·다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았으며 종료 직후 Git 상태는 깨끗했다.

**7,398/7,398 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 소요 214,047.5668ms다. 로그와 종료 코드는 각각 Git 제외 `extracted/e2441-web22-full.log`, `extracted/e2441-web22-exit.txt`다. 이 결과는 자동 회귀이며 실제 NSInfo HUD 일치의 근거는 아니다.

회귀 전용 단위는 다른 주기에 포함하지 않는다. Node22는 0/8로 재시작하고 Electron 2/3·Node26 3/4를 유지한다. 다음은 EL-9-46 실제 장치·HUD 결선이다.
