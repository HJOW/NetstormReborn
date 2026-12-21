# Native 저장·방송 연결 뒤 Electron 전체 실패(E2874)

소스 `36b8645be2930004bec2d840916cdefa9c32659f`, HJOW-Athlon, Node v26.13.0에서 기존 여섯 격리 그룹을 끝까지 실행했다. 실제4,053개 중4,032통과·21실패, 취소/skip/todo0,420.407초이며 여섯 그룹 모두 종료1이다. 일반4,039에는 전부 제외한 CRT 파일 표지1건이 포함되므로 원시4,054와 실제4,053을 구별한다.

일반6실패는 `lan-battle-reconnect.test.mjs`의 서버 상실·일반 입력·ForceServerDeath·NotRestart·제품 프레임5건과 `netstorm-general-battle-start.test.mjs`의 Native 두 Client 전체 저장1건이다. 복구 실패 추가, State13/15 차이, 저장 부재 등이 관측됐다. LAN15사례는 모두 `CppCrtClockTapeSource.clock`의 실제 프레임/시각 위치 불일치로 중단됐다. 공통 스택은 실제 Session의 고정 로그인 수신까지 이어진다. 아직 예상 행/실제 위치와 전체 호출 스택을 관측하지 않았으므로 구체 원인은 확정하지 않는다.

원시 명령·로그·종료·시작 HEAD/상태는 `extracted/reg-20261221-e2874/`, 실행기는 `extracted/reg-2874-runner.py`, [집계](elecpj-regression-failure-2874-20261221.json)에 보존했다. 시작/완료 HEAD와 깨끗한 추적 상태가 일치하며 실행 중 소스 변경·빌드·다른 전체·실제 창을 겹치지 않았다.

이 회차는 성공이나 차수 초기화로 세지 않는다. 마지막 성공 Electron E2868·웹 Node26 E2869·Node22 E2871, 차수 Electron3/3·Node26 3/4·Node22 2/8을 유지한다. 다음은 기존 입력/단언을 유지한 위치 관측과 저장·재접속 실패 원인 조사·수정, 관련 검사와 전체 재회귀다. 새 실행폴더 실제 양끝 시작/활동/저장·부분 상실은 그 뒤 진행한다.
