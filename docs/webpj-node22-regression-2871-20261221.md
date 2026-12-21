# 웹 Node22 정기 전체(E2871)

소스 `9daf285fb`에서 Node v22.23.3 전체7,505/7,505이 통과했다. `node --test --test-force-exit tests/*.test.mjs` 종료0·실패/취소/skip/todo0,230.949초다. 직전 Node22 전체 E2856의7,491에서 준비 Core/HTML 스트림/삭제 경계의 새14검사가 추가됐다. E2870의 Electron 전용 Inspect 호출자는 웹 제품에 포함되지 않는다.

깨끗한 같은 HEAD/상태로 시작/종료했고 NETSTORM_USER_DATA는 검사 소유 경로로 격리했다. 추적 소스 변경·번들 빌드·다른 전체·실제 창을 겹치지 않았다. 원시 명령/로그·시작 HEAD/상태는 `extracted/reg-20261221-e2871/`, 실행기는 `extracted/reg-2871-runner.py`, [집계](webpj-node22-regression-2871-20261221.json)에 보존했다.

회귀만 한 단위이므로 Node22만0/8로 초기화하고 Electron1/3·Node26 1/4은 유지한다. 다음은 CPP1526 시작 타이머 완료 전 저장 차단과1528 현재 연결의 방송 결선이다. 실제 정상 양끝 재접속·남은 사용자/다른 장치 확인을 이 통과로 대체하지 않는다.
