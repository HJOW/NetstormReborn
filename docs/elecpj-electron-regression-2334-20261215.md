# E2334 — Electron 전체 회귀와 사용자 요청 중지

사용자가 2026-12-15 진행 중 작업까지 마무리하고 문서·커밋 뒤 목표를 일시 중지하도록 지시했다. E2334 전체 회귀를 수거한 뒤 이 기록과 인계를 커밋하고 중지한다. 새 구현이나 실제 C++ 수집·게임 창 시험은 시작하지 않는다.

소스는 E2333 `2d0627427`로 고정했다. `NETSTORM_USER_DATA=extracted/e2334-electron-user-data`에서 `npm --prefix elecpj test`를 실행해 3552/3552·1,475,286.3963ms, 실패/취소/skip/todo0을 확인했다. 전체 로그는 extracted/e2334-electron-full.log다. 회귀 중 추적 소스·번들·대응표를 바꾸지 않았고 다른 빌드/전체 회귀/실제 창을 함께 실행하지 않았다. 이번 결과를 새 실제 LAN 수집·GUI/픽셀/완주 확인으로 확대하지 않는다.

마감된 최근 구현은 CP1470/E2331 이동 현재 권한, CP1471/E2332 사제 이동 현재 모드·두 TYPE, E2333 Gameplay 하위 owner 독립 관측기다. E2333의 C++ 초기/명시 입력과 Node26/22 관련각21건은 준비 도구의 검증이며 실제 같은 LAN 입력 대조가 아니다. 공유 번들은 E2332의6,146,334바이트를 유지한다. [E2331](elecpj-motion-current-authority-2331-20261215.md) · [E2332](elecpj-priest-current-modes-2332-20261215.md) · [E2333](elecpj-gameplay-owners-observer-2333-20261215.md)

회귀 전용 E2334는 어느 주기의 비회귀 작업 횟수에도 넣지 않는다. Electron은0/3으로 다시 시작하며 웹 Node26은3/4(E2331·E2332·E2333), Node22는4/8(E2328·E2331·E2332·E2333)이다. 재개 후 다음 비회귀 한 단위가 끝나면 웹 Node26 전체가 차례다. CPP 일반·DN 중지와 사용자 확인/장치/D11/Linux 복구 보류도 그대로 유지한다.

## 재개할 때

1. Git 상태와 커밋 번호를 확인하고 E2333의 하위 owner를 같은 MCP 응답의 수집·보존·판독에 연결한다. 기존 Gameplay 형식1 뒤 별도 owners 형식1을 붙이고 뒤 조각부터 엄격히 분리한다. 각 압축/원문 해시뿐 아니라 Session+ClientGlobals+Gameplay+owners 네 조각을 원래 응답과 바이트 단위로 대조한다. 이전 fixture에 새 값을 합성하지 않는다.
2. EL-9-03 표면·건설, EL-9-04 State·연결, EL-9-05 Player/Fort/UI의 필요한 관측을 준비한다. 그 뒤 새 C++ 세 창 수집 한 번과 같은 입력 JS 재생으로 묶는다. 재생기는 새 Gameplay 두 sidecar를 같은 begin/settled 시점의 app._clientGameplay에서 대조하도록 연결해야 한다. 현재 테스트는 아직 그 새 분기를 구현하지 않았다.
3. EL-9-02~05 전체는 미완료다. Players 표시 EL-9-42와 이후 순서는 LEFT_JOBS.webpj.md의 자율 진행 순서를 따른다. 사용자 공격/포획/희생/승리 제한과 편집기 유닛·다리 배치 건너뛰기도 유지한다.

## 제외 경로의 미완료 초안

회귀 대기 중 아래 준비 자료만 Git 제외 경로에 작성했다. 추적 소스에 적용하지 않았고, 실제 기능/결합 빌드/새 수집을 검사하거나 완료 단위로 세지 않았다. Python4파일 AST와 JS2파일의 구문만 확인했다. 이 자료는 현재 PC의 scratch이므로 다른 PC에 없으면 E2333 도구와 인계 기준으로 다시 준비한다.

- extracted/e2335-gameplay-owners-integration-plan.md: 다음 수집/보존 연결 설계와 주의점.
- extracted/e2335-draft/: cpp_gameplay_owners_observation.py, capture-cpp-lan-scene.py, pack-cpp-lan-socket-fixture.py, cpp-lan-socket-input.mjs, lan-scene-oracle-CMakeLists.txt, gameplay-owners-observation-python.py, cpp-gameplay-owners-input.test.mjs의7개 초안. 적용 전 원본과 diff를 확인하고 CMake ON/OFF·연쇄 플래그·분리 순서·해시/선언 손상·기존 입력 null을 검사해야 한다. 기존 gameplay-observation-python.py의 ScenePeer.__new__ 시험에는 새 gameplay_owners=False를 명시해야 한다. 제품 getattr 우회로 가리지 않는다. cpp_remote_income.py는 별도 CLI가 아닌 capture의 시나리오 훅이므로 새 옵션은 ScenePeer로 전달하면 된다.
- extracted/surface-observer-draft-20261215/: TYPE30숫자+BOOL/문자열 목록과 표면 관측 준비 메모. assetName의 C++ empty/JS null, JS-only 메타데이터는 소비자를 조사해 명시 분류하고 같게 정규화하지 않는다. lazy 생성 getter를 관측에서 호출하지 않는다.
- extracted/local-state-observer-draft-20261215/: 공개 getter 목록과 State/연결 준비 메모. 5×144BYTE에는 Zone/owner토큰이 있어 무조건 메모리 동일성으로 비교하지 않는다. 실제 논리 관계·70시간 표본·기한·255생산경고·연결22항목/별도 stamp를 원래 폭으로 읽으며 새 시각 조회/flush를 추가하지 않는다.

추적되는 미커밋 구현은 남기지 않는다. 원본/CD·AGENTS.md·README 개요는 변경하지 않았고 원격 push는 하지 않았다. 새 사용자 재개 지시를 기다린다.
