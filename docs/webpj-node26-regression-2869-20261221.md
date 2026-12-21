# Native 삭제 어댑터 뒤 웹 Node26 정기 전체(E2869)

소스 `6083d3c4d`에서 Node v26.13.0 전체7,505/7,505이 통과했다. `node --test --test-force-exit tests/*.test.mjs` 종료0·실패/취소/skip/todo0,206.822초다. E2866의 새 경계4검사가 종전7,501에 추가됐다. Electron 전용 E2867 reader는 웹 번들 대상이 아니다.

깨끗한 같은 HEAD/상태로 시작/종료했고 NETSTORM_USER_DATA는 검사 소유 경로로 격리했다. 추적 소스 변경·번들 빌드·다른 전체·실제 창을 겹치지 않았다. 원시 명령/로그·시작 HEAD/상태는 `extracted/reg-20261221-e2869/`, 실행기는 `extracted/reg-2869-runner.py`, [집계](webpj-node26-regression-2869-20261221.json)에 보존했다.

회귀만 한 단위이므로 Node26만0/4로 초기화하고 Electron0/3·Node22 7/8은 유지한다. 다음 비회귀1단위 뒤 Node22 정기 전체가 필요하다. 다음 작업은 E2867의 독립 조회를 실제 복구 broker와 startup 호출자에 연결하는 것이다. 실제 두 참가자 Drop/시작·복구 전체와 사용자 확인은 이 통과로 대신하지 않는다.
