# Help fixture 등록 뒤 웹 Node26 전체 재회귀(E2862)

소스 `100eb9c02`에서 Node v26.13.0 전체7,501/7,501이 통과했다.188.300초·종료0·실패/취소/skip/todo0이며 E2860의 fixture 전수 등록 실패도 해결됐다. 기존 단언/원본은 그대로다.

깨끗한 같은 HEAD/상태로 시작/종료했고 NETSTORM_USER_DATA를 격리했다. 실행 중 추적 소스 변경·빌드·다른 전체·실제 창을 겹치지 않았다. 원시 명령/시작 상태/전체 로그는 `extracted/reg-20261221-e2862/`, 실행기는 `extracted/reg-2862-runner.py`, [집계](webpj-node26-regression-2862-20261221.json)에 남겼다. 첫 실패는 E2860의 별도 근거로 보존한다.

회귀만 한 단위이므로 Node26만0/4로 초기화하고 Electron2/3·Node22 3/8은 유지한다. 다음 정기 전체는 비회귀1단위 뒤 Electron·4단위 뒤 Node26·5단위 뒤 Node22다. 다음 구현은 EL-9-71의 고정 사용자 Cache 파일/명령·실제 생성이다.
