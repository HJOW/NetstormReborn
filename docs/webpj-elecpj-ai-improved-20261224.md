# webpj·elecpj 20차 개선 AI 이식 — E3011

2026-12-24, HJOW-Athlon. AGENTS.md 20차 목표(개선된 컴퓨터 인공지능)의 cpppj 구현(CP-AI20)을 webpj(브라우저)와 elecpj(webpj 소스 공유)에 옮긴 단위 기록이다. 단위 번호는 **E3011**이다.

근거 원천은 cpppj 커밋 `97c6c61ef`(20261224-103 CP 1571)다. 이식은 그 커밋 전의 작업 트리를 보며 진행했고 최종 내용은 그 커밋과 같다(옮긴 파일: `cpppj/src/o/AiImprovedStrategy.h/.cpp`·`AiImprovedDirector.h/.cpp`, `RawAiDropTargets`·`RawAiDropSelection`·`RawAiBridgeStrategies`의 hook, `client/RawCampaignSession.cpp`의 결선, `SessionStateDump`, `CampaignTestPlay`, `cpppj/tests/AiImprovedStrategyTests.cpp` 17건과 hook 시험 2건). 작업 중 cpppj가 세 번 바뀌어 모두 반영했다: ① 실제 피해율 관측(`ObserveAiDamage`·`AiReservedDps`·`damageWindowSeconds`·과잉 표적 점수 1, `ComputeAiFirepower` 삭제), ② 손실 창과 전력 열세 관문(`lossWindowSeconds`·`retreatSeconds`·`forceRatio`·`forceFloor`·`lossTimes`·`retreatUntil`·결론 `Outgunned`), ③ 스냅샷 좌표를 발자국 중심(`neighbors.Center`, 004adea0)으로 변경. 디컴파일 산출물은 읽지 않았고 게임·브라우저·Electron 창은 실행하지 않았다.

## 1. 옮긴 것

| cpppj | 웹 | 내용 |
| --- | --- | --- |
| `o/AiImprovedStrategy.h/.cpp` | `webpj/www/core/ai-improved-strategy.js` (신규) | 순수 전략 계산. 함수 이름(첫 글자만 소문자)·정의 순서·산술·동점 규칙·가중치가 같다 |
| `o/AiImprovedDirector.h/.cpp` | `webpj/www/core/ai-improved-director.js` (신규) | token별 계획 수명·평가 주기·다리 경로 전환 |
| `RawAiDropTargets::Score` 끝의 `hooks.adjust` | `raw-ai-drop-targets.js` | 비어 있으면 원본 점수 |
| `RawAiDropSelection::Select`의 `hooks.allowRepeat` | `raw-ai-drop-selection.js` | 반복 결정 직후, 난수 소비 불변 |
| `RawAiBridgeStrategies::Foothold` | `raw-ai-bridge-strategies.js`의 `foothold` | 공통 관문·재고 갱신·+5b0 기한 뒤 거점 좌표로 기존 진행 |
| `RawCampaignSession.cpp`의 `AiPolicyFor`·`AiImprovedSnapshot`·`AiImprovedAfterDrops`·연결 계층 hook·`AiImprovedObservation` | `webpj/www/core/raw-campaign-session-ai-improved.js` (신규) | 판본 판정·읽기 전용 스냅샷·예정 화력 예약·경로 초기화/다리 끝/로그·관측 |
| `createHooks.construct`(생성 직후 등록)·`hooks.destructBrain`(삭제) | `raw-campaign-session-ai.js` | 같은 지점·순서 |
| `frameHooks.prepare/drops/bridges/destruct`·`scores.adjust`·`selection.allowRepeat` | `raw-campaign-session-motion-runtime.js` | 같은 지점·순서 |
| `RawCampaignSession::AiImprovedObservation` | `raw-campaign-session.js`의 `aiImprovedObservation(owner)` | 관측 한 줄 |
| `SessionStateDump`의 `aiplan` 행 | `session-state-dump.js`(`includeAiPlans`)·`tools/session-dump-compare.mjs` | 선택 관측 |
| `CampaignTestPlay`의 `--test-ally-policy`·`--test-enemy-policy` | `webpj/e2e/ally-ai-test-control.js`의 `allyPolicy`·`enemyPolicy` | 테스트 자동 플레이 전용 |

적용 규칙은 cpppj와 같다. 일반 미션·스커미시에서 적 AI의 유효 난이도가 어려움(3) 또는 아주 어려움(5)일 때만 개선 전략이고(아주 쉬움 4는 기존, `>= 3` 비교를 쓰지 않는다), 테스트 자동 플레이의 로컬/동맹 AI는 난이도와 무관하게 개선, 데모·편집·LAN/메타는 항상 기존이다. 기존 전략 AI에는 연결 계층의 모든 호출이 아무 일도 하지 않는다(추가 난수 소비·본체 쓰기 없음).

## 2. cpppj와 다른 점(가장 가까운 대응)

- **설치 모드 구분:** cpppj의 `CampaignInstallMode` 열거 대신 웹/Electron의 실제 구분값을 쓴다. 편집은 `globals.editor`, LAN/메타는 `globals.missionPost`가 꺼져 있거나 `ownerMode.challenge`(메타맵)가 켜져 있거나 설치 모드가 `campaign`이 아닌 경우다(난이도별 간헐천 용량의 미션 판정과 같은 기준). 이 경우 데모·난이도 서비스를 읽지 않고 기존 전략으로 둔다. elecpj의 편집(`existing-editor-world-install.js`가 `editor = 1`)과 LAN(`general-battle-login-begin.js`가 `missionPost` 꺼짐을 요구)이 여기에 해당한다.
- **테스트 자동 플레이 설정:** cpppj의 프로세스 전역(`ConfiguredCampaignTestPlay`) 대신 선택 서비스 `services.ai.testPlay()`로 받는다. `{ allyAi, allyPolicy, enemyPolicy }` 또는 null이며 e2e 제어기만 공급한다(제품의 일반 실행에는 없다). 판본 이름은 `parseAiPolicyName`이 legacy/improved만 받는다.
- **출력 인자·optional·float:** C++ 출력 인자는 `{ value }`/`{ x, y }` 상자, `std::optional`은 null, float 필드(위치·dps·range·reach·`foothold.x/y`·예약 dps)는 `Math.fround`로 저장한 수다. `std::min/max/clamp`는 같은 비교 순서의 도우미로 옮겼다.
- **게임 시각:** 연결 계층은 `const double&` 참조 대신 조회 함수 `now()`를 받는다.
- **풀 순회:** 스냅샷은 슬롯 사본을 만드는 `pool.slot` 대신 물리 대여 `pool.physical`을 읽기 전용으로 쓴다(평가마다 32,766슬롯 사본을 만들지 않기 위해서다).
- **서비스 조회 횟수:** cpppj `AiPolicyFor`는 데모·난이도 서비스를 다시 조회하지만, 웹은 같은 AI 생성 호출의 난이도 조회(`create.difficulty`)가 이미 읽은 값을 넘겨받아 다시 부르지 않는다(`tests/raw-campaign-session-ai.test.mjs`가 난이도 서비스 호출 목록을 고정한다). 난이도·테스트 서비스가 둘 다 없으면 개선이 될 수 없으므로 데모 서비스도 읽지 않는다(웹의 누락 서비스는 호출 시 실패하는 대역이다). 범위 밖 owner 검사는 데모 조회보다 앞에 둔다. 결과는 cpppj와 같다.
- **상태 덤프:** cpppj는 테스트 설정이 켜져 있으면 `aiplan` 행을 항상 덧붙이지만, 웹은 `includeAi`와 별도인 `includeAiPlans` 선택으로 둔다(기본 꺼짐). 20차 이전 cpppj 오라클(CPP1370 등)과 견주는 기존 L3 검사의 덤프 바이트를 보존하기 위해서다. 새 cpppj 덤프와 견줄 때는 `{ includeAi: true, includeAiPlans: true }`를 준다.
- **알림:** cpppj `std::clog`의 "개선 AI(20차): owner N 전략 improved 적용"은 `console.info`로 남긴다(7차의 웹 로그 규칙).
- **e2e 제어기:** `installAllyAi`의 기본은 cpppj 테스트 자동 플레이와 같이 로컬/동맹 AI가 개선 전략이다. 20차 이전 오라클과 견주는 `e2e/l3-campaign1-1-ai.spec.js`와 `tools/l3-ai-history.mjs`는 `allyPolicy: 'legacy'`로 고정했다.

옮기지 않은 것: cpppj `tools/cpp_ai_policy_compare.py`·`cpp_campaign_autoplay.py`·`cpp_campaign_batch.py`(CPP 실행 도구)와 `CampaignTestPlay`의 명령줄 해석·설명 문자열(호스트 전용, 대응표 `exclude-host`).

## 3. 검사

- `webpj/tests/ai-improved-strategy.test.mjs` 18건: cpppj `AiImprovedStrategyTests.cpp` 17건과 같은 입력·기대값 + cpppj 헤더 `AiImprovedWeights`의 이름·순서·값 교차 확인(cpppj 값이 바뀌면 실패한다. 작업 중 두 번 실제로 변경을 먼저 알렸다).
- `webpj/tests/ai-improved-session.test.mjs` 3건: 실제 공유 Session(2인 스커미시 월드)의 AI 생성 경로에서 판본 분배(난이도 0·1·2·4 → 기존, 3·5 → 적만 개선, 테스트 자동 플레이·명시 지정·데모·본체 삭제), 편집·LAN/메타·범위 밖 owner의 기존 전략과 미션 서비스 미조회, 800프레임 동안 기존 전략 AI의 계획 무변화와 개선 전략 AI의 10회 평가. cpppj `CampaignTestPlay_ActualAiPolicyDistribution`은 미션 2-4를 쓰지만 웹 Node 검사에는 가벼운 미션 시작 틀이 없어 스커미시 장면으로 대신했다.
- `webpj/tests/ai-drop-targets.test.mjs`·`ai-drop-selection.test.mjs`에 cpppj hook 시험 2건(hook 없음/항등/허용이면 원본과 같은 점수·호출 순서·난수 상태·본체 바이트).
- `webpj/tests/session-state-dump.test.mjs`에 `aiplan` 행 1건.
- 일회 확인(커밋하지 않음, cpppj ②·③ 반영 전에 수행): HEAD의 `webpj/www` 사본과 작업 트리에서 같은 실제 스커미시 장면(AI 한 개 8,000프레임, 두 개 12,000프레임)을 돌려 500프레임마다 풀·Player·AI 본체의 SHA-256이 모두 같았다. 이 장면의 AI는 건설까지 진행하지 않아 배치 점수·반복 선택의 실제 분기까지 덮지는 않는다(그 부분은 위 hook 시험이 맡는다).

실행 명령과 수치는 인계 보고에 적는다. 실제 브라우저·Electron 창, 전체 회귀, 아군 AI 자동 플레이(자연 승리)는 실행하지 않았다.

## 4. 대응표·추적 목록·번들

- `webpj/PORT_MAP.tsv`: `RawCampaignSession.cpp` 행의 web 칸에 `raw-campaign-session-ai-improved.js`를 더하고, `RawAiDropTargets`·`RawAiDropSelection`·`RawAiBridgeStrategies`·`SessionStateDump`·`RawCampaignSession` 행에 메모를 덧붙였다. cpppj 원천이 미커밋이라 base는 그대로다.
- `webpj/tools/port-map.mjs`의 `WEB_ONLY`: `ai-improved-strategy.js`·`ai-improved-director.js`(cpppj 원천이 기준선 `859f2b2f2` 뒤의 새 단위라 행이 없다. 재기준선 때 새 행의 web 칸으로 옮긴다).
- `webpj/tests/fixtures/manifest.json`: `source` 항목 `src-ai-improved-weights`(`cpppj/src/o/AiImprovedStrategy.h`). cpppj 커밋 `97c6c61ef` 뒤 `node webpj/tools/fixture-manifest.mjs --write --only src-ai-improved-weights`로 해시·`fixtureCommit`을 기록했다. `webCommit`은 웹 커밋 뒤 같은 명령으로 실제 해시가 된다.
- `webpj/www/dist/netstorm.bundle.js`: `npm --prefix webpj run build`로 다시 만들었다. elecpj 번들은 Git 제외다.

## 5. 남은 것

- cpppj가 CP-AI20을 커밋하면 대응표 base·`WEB_ONLY` 이동·manifest 계산 칸을 갱신한다. cpppj 전략이 다시 바뀌면 `ai-improved-strategy.js`에 같은 diff를 반영한다(가중치는 교차 확인 시험이 먼저 알린다).
- 실제 브라우저/Electron에서의 개선 AI 전투(어려움 이상)와 아군 AI 자동 플레이 비교는 실행하지 않았다.
- `www/core/raw-dais-multiplayer.js`(E3010 `e3c849a47`)가 대응표에도 웹 전용 표시에도 없어 `node webpj/tools/port-map.mjs`와 `tests/port-map.test.mjs` 2건이 실패하고 있었다. 이 단위에서 `tools/port-map.mjs`의 웹 전용 표시(`WEB_ONLY`)에 넣어 통과시켰다(재기준선 때 대응표 행으로 옮긴다).
- `webpj/www/ui/message-gump.js`(E3008 `203fa10bd`)가 바뀐 뒤 `elecpj/HOST_BOUNDARIES.json`이 갱신되지 않아 `npm --prefix elecpj run boundaries`와 `elecpj/tests/feature-boundaries.test.mjs`가 실패하고 있었다. 달라진 것은 그 파일 해시 한 줄뿐이어서 이 단위에서 `node elecpj/tools/feature-boundaries.mjs --write`로 갱신했다.


## 6. 마감 확인(E3011, 2026-12-24)

cpppj 커밋 뒤 표식을 E3011로 바꾸고 번들을 다시 만든 다음 확인했다: `npm --prefix webpj run lint` 통과, `npm --prefix webpj run build` 6,214,610바이트, webpj 집중 63파일 531/531(Node 기본, `--test-force-exit`), `node webpj/tools/port-map.mjs` 종료 0, `npm --prefix elecpj run build`·`lint`·`boundaries`·`port-map` 통과, elecpj 집중 5파일 21/21. 전체 회귀·실제 브라우저/Electron 창·Playwright e2e는 실행하지 않았다.

## 7. 후속 — 우회 다리 계획(E3012, 2026-12-24)

cpppj 작업 트리(미커밋 CP-AI20-T1)의 우회 다리 계획을 같은 모듈에 옮겼다. 근거는 `git diff -- cpppj`의 `o/AiImprovedStrategy.h/.cpp`·`o/AiImprovedDirector.cpp`·`tests/AiImprovedStrategyTests.cpp`다.

- `ai-improved-strategy.js`: 거점에 `wayX`/`wayY`/`detour` 추가, 가중치 `detourLimitSteps`(60), 공개 `AiRouteField`(`kCell` 4·`kSize` 64)와 `buildAiRouteField(world)`, 내부 `createRouteCache`/`routeGet`(cpppj `RouteCache`)·`routeBlock`·`routeWaypoint`·`scorePoint`. `scoreAiFootholdPoint`는 `scorePoint`를 감싸고, `chooseAiFoothold`는 격자 하나를 나눠 쓰며 우회 거점이면 경유점을 한 번 계산한다. `evaluateAiImprovedPlan`의 유지 경로는 평가마다 경유점을 다시 계산하고 바뀌면 `lastProgress`·`searchFailures`를 갱신한다.
- `ai-improved-director.js`: `bridges`가 `advance(token, foothold.wayX, foothold.wayY)`로 진행한다.
- cpppj와의 표현 차이: 격자는 `{ steps: Int16Array(4096), parent: Int16Array(4096) }`, 경유점 출력 인자는 `{ x, y }` 상자, 우회 여부 출력 인자는 `{ value }` 상자다. 블록 번호의 정수 나눗셈은 `Math.trunc`로 옮겼다. 그 밖의 순서(출발 블록 번호 오름차순 정렬, 동·남·서·북 이웃, 필요한 블록만 점유 조회)는 같다.
- 시험: `ai-improved-strategy.test.mjs`에서 `FootholdNeedsOpenSky` 끝의 "틈" 부분을 빼고 `AiImproved_DetoursAroundBlockedLine`을 cpppj 기대값 그대로 더했다(cpppj 18건 + 가중치 교차 확인 = 19건).
- Session 결선·hook·대응표 행은 바뀌지 않았다. cpppj가 미커밋이라 대응표 base와 manifest 계산 칸은 그대로다.

**연결 거점(같은 단위 E3012).** cpppj의 마무리 단계도 옮겼다. 월드 스냅샷에 `linkTarget`·`linkX`·`linkY`·`linked`, 거점 끝에 `link`, 가중치 `linkForceRatio`(1.0)·`linkScore`(1000.0)를 더했고, `evaluateAiImprovedPlan`은 우세할 때(자기 사격 시설이 있고 자기 화력 합 ≥ 적 화력 합) 구출 후보가 없으면 적 신전(없으면 사제) 중심으로 연결 거점을 열어 유지·도달(지면이 이어지면 Reached)·해제한다. `raw-campaign-session-ai-improved.js`의 스냅샷은 본체 +2a8(주 적 신전), 신전이 없고 능력 0x100이 있으면 +2a0(주 적 사제)을 연결 표적으로 읽어 지도 위에 있을 때만 발자국 중심을 내림해 넣고, `linked`는 신전이면 +2ac와 +298의 비교, 사제면 발밑 지면(hash 0)의 `anchor.graphFor`와 +298의 비교로 채운다. 시험은 `AiImproved_LinksToEnemyIslandWhenSuperior`를 cpppj 기대값 그대로 더했고(cpppj 19건 + 가중치 교차 확인 = 20건), Session 시험의 개선 AI에 능력 0x100을 주어 연결 표적 조회가 실제 풀에서 실행되게 했다. `webpj/eslint.config.cjs`의 브라우저 전역 허용 목록에 `tools/observe-ai-plan.cjs`를 더했다(그 도구의 `window` 참조 10곳이 lint 오류였다).

## 8. E3012 마감 확인(2026-12-24)

cpppj 커밋 `7b1b9bed1`(CP1572) 뒤 확인했다. 실제 Chromium(headless, `debug.html?fixed=25`)에서 `node tools/observe-ai-plan.cjs thewarbegins 8000`(우회 반영 시점)과 `… 6000`(연결 거점 반영 뒤)을 돌려 로컬 AI가 `improved`로 거점 선택 7회·도달 7회, 이후 연결 거점(점수 1000, 적 신전 방향)까지 진행했고 페이지 오류가 없었다. `… 3000 "" improved`로 적 AI도 개선 전략으로 도는 것을 봤다. Electron `npm --prefix elecpj run test:shell`은 종료 0이다. `webpj/tools/observe-ai-plan.cjs`는 이 확인을 위해 추가한 읽기 전용 관측 도구이고 `eslint.config.cjs`의 브라우저 전역 허용 목록에 넣었다. 3-1의 희생 의식 금지는 원본 사제 행동 관문이 읽으므로 개선 AI에서도 유지된다([CPP 1572 4절](exe/cpp-ai-improved-followup-1572-20261224.md)).
