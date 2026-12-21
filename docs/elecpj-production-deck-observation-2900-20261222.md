# 생산 Deck 관측 sidecar와 설정 인자(E2900, EL-9-75)

HJOW-Athlon, Node v26.13.0. 전체 Session 덤프에 없던 Player 생산 Deck(블록당 352바이트)을 같은 MCP 응답 끝의 새 sidecar로 C++에서 읽고, 같은 입력의 JS 재생과 비교한다. 연결 Registry 판 3과 같은 방식이며 제품 소스·라이브러리는 바꾸지 않았다.

## 변경

- C++ 관측기 `elecpj/tools/lan-scene-oracle/observed-production-deck.{cpp,h}`: 관측 전용 TU가 `RawProductionDeckStorage`의 비공개 블록 표를 읽는다(표준 헤더를 먼저 포함한 뒤 접근 지정만 연다). 청크 지도 바로 뒤에 붙는다(CMake 옵션 `LAN_SCENE_RECORD_PRODUCTION_DECK`, 청크 지도 선행 필수).
- 수집 `capture-cpp-lan-scene.py --production-deck`(청크 지도 선행)와 `--extra-setting 키=값`(세 Client의 `--set` 문자열 끝에 추가, 반복 가능). 포장 `pack-cpp-lan-socket-fixture.py --production-deck`는 같은 응답 해시·분리를 다시 검증하고 `productionDeck` 선언·출처를 manifest에 남긴다.
- 분리 `elecpj/tools/cpp_production_deck_observation.py`, JS 읽기 `cpp-lan-socket-input.mjs`, 덤프·파서·비교 `elecpj/tools/cpp-production-deck.mjs`, 시험 `cpp-production-deck.test.mjs` 4/4, 재생 시험(`cpp-runtime-crt-start.test.mjs`)의 begin·settled 비교.
- 비교 규칙: 블록 수·토큰·**의미 있는 바이트**(현재 개수만큼의 5바이트 항목과 +0x14c~+0x15f 고정 필드)는 차이 0이어야 한다. 개수 밖 구간은 새 할당 직후의 힙 잔여 바이트다. C++는 `41 50 NN 00` 같은 잔여를 갖고 JS는 0이며 어느 쪽도 쓰기 전에는 읽지 않는 값이라 `residue`로 따로 세어 숨기지 않되 실패로 보지 않는다.

## 수집·재생

현재 CPP로 `--remote-income --production-deck --extra-setting getTeleportTechFree=0`을 수집했다(세 창 정상 종료 0/0/0, 공격·포획·희생 없음, 신전·골렘·다리·수입 SP +200). 새 정규 fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2900`(107파일·4.4MB)와 시험 `실제 세 LAN 앱의 독립 입력 e2900는 …`(종료 프레임 6,890·작업 21,707)이 통과했다(239초): 세 역할 begin·settled의 Session·Gameplay·표면·State·Registry와 **생산 Deck의 의미 바이트 차이 0**(C++ Deck은 항목 1·개수 1, 힙 잔여 242~247바이트만 residue).

## 한계와 다음

- 이 수집의 `getTeleportTechFree=0`은 JS 기본값과 같아 설정 반영 경로가 시험되지 않았다. 재생기는 부팅 설정의 정해진 키만 추출하고(`cpp-startup-config.mjs`) JS 앱 설정에는 적용하지 않는다. 다음은 부팅 설정을 재생 앱에 적용한 뒤 `getTeleportTechFree=1`·금지 목록·작업장 생산 수집을 같은 방식으로 대조하는 일이다(EL-9-76).
- Electron 전체(9그룹): 일반 4,050/4,051, e2895·e2897·e2900 각 1/1, 과거 LAN 15건 기존 실패. 일반 1건 실패 `netstorm-mcp-server.test.mjs`(고정 포트9222의 첫 MCP 목록 빈 응답)는 단독 재실행에서 통과한 기존 간헐 문제(0.1 미해결 원인 ②, E2636)다. 변경과 무관하며 성공 회차로 합산하지 않는다. 원시 `extracted/reg-20261222-e2900/`.

## 부팅 설정 적용과 `getTeleportTechFree=1`의 첫 차이(E2901, EL-9-76 진행)

재생기가 부팅 설정의 `getTeleportTechFree`를 추출해 재생 앱 설정에 적용하도록 했다(`cpp-startup-config.mjs`의 추출 키, `cpp-runtime-lan-support.mjs`의 `prepareClient`). e2900(free=0)은 이 변경 뒤에도 통과한다(269초, 일반 시험 `cpp-startup-config` 5/5, lint 통과).

`--extra-setting getTeleportTechFree=1 --production-deck --steady-seconds 3`으로 현재 CPP를 다시 수집했다(세 창 정상 종료, 신전/골렘 없음). C++ Deck의 첫 항목은 free=0의 `0x85`(133)가 아닌 `0x99`(153, 무료 기술 TYPE)이며 개수는 1로 같다. 즉 설정이 Deck 내용을 실제로 바꾼다. 정규 fixture 후보는 `extracted/lan-free1-fixture`(Git 제외, 종료 프레임 739·작업 4,342)다.

- **설정을 적용하지 않은 재생**: host begin에서 Deck 의미 바이트 차이(JS `0x85` 대 C++ `0x99`)로 실패한다. Deck 관측이 설정 분기를 구분한다는 증거다.
- **설정을 적용한 재생**: Deck 비교 전에 실패한다. 원래 오류는 `C++ 시각 재생 순서 불일치: 호출308064116, 요청1, 관측4`(`HtmlWindowGump.destruct`가 `wallSeconds`를 읽음)이며, 정리 단계의 부차 오류(`Gump 정리 대상 dead 필요`)가 이를 가린다. 호출 경로: `finishLanConnection` → 생산 HUD 도킹 → `ClientProductionPanel.refresh` → `InventoryItemGump.attach` → `GumpLifetime.cleanup`이 남아 있던 로그인 창 Gump를 이 시점에 파괴하며 시계를 읽는다. Deck에 항목이 있어 패널이 항목을 붙일 때 JS가 정리를 CPP보다 이르거나 늦은 시각에 실행하는 순서 차이로 보이며, CPP에서 같은 로그인 창이 파괴되는 지점과 시계 읽기 순서를 대조해야 한다.
- 따라서 e2901은 정식 시험으로 등록하지 않았다(통과하지 않는 시험을 넣지 않는다). 다음 단계는 위 순서 차이의 원인 판정이다.

### 시각 테이프 종류 해석(E2902)

`C++ 시각 재생 순서 불일치: …, 요청1, 관측4`에서 요청 1은 `milliseconds`(`ClientFrameClock`의 OS 시각), 관측 4는 `frameBoundary`(프레임 시작/종료 표지)다(`elecpj/tools/cpp-time-tape.mjs`). 즉 C++ 기록은 로그인 창 파괴의 시각 읽기보다 **프레임 경계가 먼저** 오는데, JS는 `finishNetstormLanBattleWorld`의 생산 HUD 도킹(`finishInstall` → `refresh` → 격자 재부착의 `GumpLifetime.cleanup`) 안에서 같은 프레임에 로그인 창을 파괴한다.

- CPP `UberGump::FinishLanBattleWorld`(`UberLan.inc:122`)와 `InstallHud`는 도킹만 하고 생산 패널의 격자 재부착은 하지 않으며, Deck 내용 갱신은 프레임마다의 `RawCampaignSession::UpdateProductionContents` 경로에 있는 것으로 읽힌다. JS의 `ClientProductionPanel.finishInstall`(원본 `Open` 마지막 단계)이 CPP에서는 어느 프레임에 실행되는지가 이 차이의 핵심 후보다.
- free=0에서는 Deck의 0x85 항목이 패널에 붙지 않아 이 차이가 드러나지 않았고, free=1의 0x99 항목이 격자에 붙는 순간 JS의 정리 시점이 CPP보다 앞서 시각 순서가 갈라진다.
- 다음: CPP `RawProductionControls::Open`/`UpdateProductionContents`가 LAN 시작 직후 어느 프레임에 격자를 재부착하는지(관측 도구로 같은 지점의 시각 호출 순서 수집)를 확인한 뒤, 웹과 Electron 공유 소스(`client-production-panel.js`)를 바꾸는 경우 웹 영향(대응표 `RawProductionControls`·번들)을 함께 판단한다.

### CPP 시각 읽기의 호출 스택 추적(E2903)

`getTeleportTechFree=1` 수집에서 CPP가 로그인 창을 파괴하며 시각을 읽는 위치를 호출 스택으로 확인했다. 관측 전용 복사본(`extracted/time-trace-oracle`, 제품 소스 무변경)의 `observed-time.cpp`가 시각 읽기·프레임 경계마다 `RtlCaptureStackBackTrace` 주소를 남기게 하고 링크 `/MAP`으로 함수 이름을 풀었다(세 프로세스 각 150~190MB, Git 제외 `extracted/time-trace-out/`).

- `HtmlWindowGump::Destruct`→`Client::WallSeconds`의 시각 읽기는 세 Client 모두 **`Client::Run → UberGump::CleanupGumps → RawButtonControls::CleanupGumps → GumpLifetime::Cleanup`** 에서만 나타난다(5~7회, 각 프레임에서 프레임 경계 phase0·phase2 다음, phase1 앞).
- 즉 CPP는 로그인 창 파괴를 프레임 루프의 `CleanupGumps` 단계(원문 004662b0, JS `netstorm.js`의 프레임 본문 `lifetime().cleanup()`)에서 하며, 생산 패널 격자 부착(`InventoryItemGump::Attach`)의 삭제 큐 정리는 그 이전에 파괴를 일으키지 않았다. CPP의 생산 패널 갱신은 `RawButtonControls::RefreshProduction` → `Route(kRefreshProductionEvent)`의 별도 사건 경로다(`NativeFortPreparation.cpp:76` 등).
- JS는 LAN 시작 완료 처리(`finishNetstormLanBattleWorld`)가 생산 HUD 도킹(`finishInstall`→`refresh(3)`)을 즉시 수행해 같은 프레임의 `_prepareFrameWorldAfterNetwork`에서 격자를 붙이고 정리가 로그인 창을 먼저 파괴한다. 판정: **CPP의 LAN 시작 완료 시 생산 패널 격자 재부착은 프레임 `CleanupGumps` 뒤의 사건 경로에서 일어나며, JS의 즉시 `finishInstall` 재부착이 그보다 앞선다**(둘 중 어느 쪽이 원문 순서인지는 `RawProductionControls::Open`의 호출 지점과 `kRefreshProductionEvent` 발송 지점을 다음 단계에서 확정한다).
- 수정은 공유 `client-production-panel.js`·`netstorm.js` 도킹 순서를 건드릴 수 있어 웹 영향(대응표 `RawProductionControls`·번들·정기 회귀)을 함께 판단해야 한다. 판정 전에는 공유 소스를 바꾸지 않았다.

### 실험: 도킹의 즉시 격자 재부착 제거(E2904, 되돌림)

가설 확인용으로 `ClientProductionPanel.finishInstall`의 `refresh(3)`(도킹 때 즉시 격자 재부착)만 임시로 없애고 free=1 수집(e2901 후보)을 재생했다(실험 뒤 변경과 임시 fixture 등록을 모두 되돌렸으며 추적 소스 변경 없음).

- 시각 재생 순서 불일치는 **사라졌다**(로그인 창 파괴가 CPP처럼 프레임 `CleanupGumps`로 넘어갔다). 가설(JS의 즉시 재부착이 파괴를 앞당긴다)이 맞다.
- 그러나 재생은 다음 차이에서 멈춘다: `host begin 전체 Session`의 `pool` 행(`27548 … 18` 대 CPP `27549 … 17`). begin 시점 풀의 사용 객체가 JS 18개, CPP 17개로 하나 더 많다. 도킹 즉시 재부착을 없애도 JS에서만 한 객체가 더 할당돼 있다(자유 목록 머리도 다름). free=1의 Deck 항목(무료 기술 TYPE 153)이 만드는 생산 내용물(`InventoryItem`·`Form`)의 생성 시점이 JS가 CPP보다 앞선다는 뜻으로 읽히며 CPP 쪽은 다음 Idle(`RawProductionControls::Idle`의 `UpdateContents`)에서 만든다.
- 정리: 도킹의 즉시 재부착(`finishInstall`)은 캠페인(웹) 쪽 L2/L3 오라클과 연결돼 있어 단순 삭제는 웹을 바꿀 수 있다. Electron LAN에서만 CPP처럼 Idle로 미루려면 도킹 호출 경로를 Electron 확장 지점으로 분기하는 설계(웹 불변)가 필요하며, 풀 객체 하나 차이의 원인(생산 내용물 생성 시점)을 같이 맞춰야 한다. 이 두 가지를 EL-9-76의 다음 단위로 남긴다.

### 풀 객체 차이의 내용(E2905)

E2904 실험 로그의 `host begin 전체 Session` 차이를 슬롯 단위로 읽었다. 차이는 `pool`(사용 객체 JS18/CPP17)과 슬롯 0(풀 헤더 카운트 `0x12` 대 `0x11`), 9·10·14·15·16, 그리고 JS에만 있는 **슬롯 17**(`882151…` 같은 내용물 객체, 형제 연결 `…0f/10…`)이다. 슬롯 14~17의 앞부분은 같은 종류의 내용물 객체(가상 표 `0x512188/0x512208`)이며 JS가 한 개를 더 만들어 형제 연결(+0x14 근방)이 한 칸씩 밀려 있다. free=1에서만 생기는 Deck 항목(무료 기술 TYPE 153)과 맞물린 **생산·기술 내용물 생성**이 JS는 begin 시점 전에, CPP는 그 뒤(Idle)에 하는 것으로 보이며, 도킹의 `refresh(3)`를 없애도 남으므로 별개 원인이다(Fort 적재 쪽 `NativeFortSnapshot`의 `getTeleportTechFree` 활성화 또는 `RawPlayerTechnology`의 내용물 생성 시점 후보).

다음 단위는 CPP에서 TYPE 153 내용물이 처음 생성되는 호출 위치(생성 직후 `GumpCreate`와 같은 방식의 `Form` 풀 할당 추적)를 확인해 JS의 생성 시점과 대조하는 일이다.

### 추가된 객체의 정체(E2906)

E2905의 슬롯 바이트를 필드로 풀었다. JS 슬롯 15는 **kind 153(무료 기술 TYPE) 내용물**(`vtable 0x512208`)이고 TYPE 77 객체(슬롯 14, 첫 자식 연결 15)의 자식으로 붙어 있다. CPP에는 이 객체가 begin·settled 모두(host·peer) 없다(free=1 수집의 세션 덤프 전수 확인).

- 원인은 Deck 항목 자체가 아니라 **생산 내용물 동기화**다. 원문 43df80(`RawProductionSync.synchronize`)은 Deck의 각 항목에 대해 기술 부모 아래에 `CFF_TELEPORT` 내용물이 없으면 만든다. JS는 `ClientProductionPanel.handleHudMode(1)`(생산 패널 `open()`)에서 이 동기화를 실행해 LAN 시작 전에 TYPE 153 내용물을 만든다.
- CPP는 같은 동기화를 HUD 모드 명령(`0x0200003d`)의 `first==1`에서만 실행하고(`RawProductionControls.cpp:233`), LAN 시작 도킹은 `first==3`(`UberHud.inc:122`)이라 동기화하지 않는다. begin·settled의 3.6초 동안 CPP에서 이 내용물이 생기지 않은 것과 맞는다.
- 따라서 Electron LAN에서 JS가 만드는 `open()`의 `handleHudMode(1)` 동기화와 도킹의 `refresh(3)`는 CPP 순서와 다르다. 두 호출은 웹 캠페인(편집/미션) 경로에서 쓰이는 공유 코드이므로 Electron LAN에서만 CPP처럼 건너뛰는 확장 지점이 필요하고, 웹은 바뀌지 않아야 한다(EL-9-76의 다음 단위).

### CPP의 free 기술 내용물 수명 추적(E2907)

관측 전용 복사본(`extracted/time-trace-oracle`)에 `RawProductionDeck::Activate(153)`와 `RawProductionSync::Synchronize`(부모·생성·파괴)의 호출 스택 기록을 더해 `getTeleportTechFree=1` 수집을 다시 했다(제품 소스 무변경, 세 창 정상 종료, 호스트 호출 순서):

1. `NotifyHudMode`(`InstallNativeIntroState`·`InstallNativeMainMenuState`·`WithExistingEditorPrefixUi`)의 HUD 동기화 세 번: 기술 부모 0이라 아무것도 만들지 않는다.
2. `SnapshotFortDeck→Refresh`가 `activate(153)`(Fort 설치 checkpoint).
3. `ApplyExistingEditorAfterCheckpoint→NotifyHudMode`의 동기화: 기술 부모 SID 5, **`syncCreate(부모5, kind153)`로 내용물 생성**.
4. 첫 Idle의 `UpdateProductionContents`: `Refresh`(`activate(153)`)와 `Synchronize`(부모 5, 새로 만들지 않음).
5. 그 뒤 begin·settled까지 3.6초 동안 동기화 호출이 더 나타나지 않는다. 호출 순서와 단계는 JS와 같다.

그러나 CPP 세션 덤프의 begin·settled에는 TYPE 153 내용물이 없고(`pool` 사용 17, free=0 수집도 17) JS는 18개다. 즉 **CPP도 Fort 설치 단계에서 같은 내용물을 만들지만 전투 시작의 begin 시점에는 남아 있지 않다.** Fort 설치와 전투 World가 다른 Session/객체 풀이거나(설치용 풀의 내용물은 전투 풀로 옮겨지지 않음), 설치 뒤 정리가 있는 것으로 읽힌다. 파괴 호출은 `RawProductionSync`를 지나지 않았다(`syncDestroy` 기록 없음). 다음 단위는 CPP가 설치 World와 전투 World를 어떻게 분리하는지(`InstallExistingEditorFort` 뒤 World 교체, 객체 풀 재초기화)를 확인하고, JS에서 TYPE 153 내용물이 전투 World까지 이어지는 경로를 찾는 일이다.

### 기술 부모 SID로 본 설치 World 대 전투 World(E2908)

E2907의 CPP 추적에서 동기화의 기술 부모는 **SID 5**였다. 그러나 CPP begin 덤프에서 SID 5는 `player`(kind 1, 자식 0)이고 TYPE 77 기술 객체는 **SID 14**다(슬롯 14, 자식 0). 따라서 checkpoint 뒤 동기화가 돈 시점의 World와 begin 시점의 World는 SID 배치가 다른 **서로 다른 객체 풀**이다(설치용 World의 SID 5가 기술 부모였고 전투 World에서는 SID 14로 다시 만들어진다). 설치용 World의 내용물이 전투 World에 이어지지 않아 CPP begin에는 TYPE 153 내용물이 없다.

JS는 같은 checkpoint 뒤 동기화를 **전투 World 자체**에서 실행한다(JS 슬롯 14=TYPE 77 객체의 자식 15가 TYPE 153). 즉 차이는 `getTeleportTechFree` 자체가 아니라 **Fort 설치(`installNetstormMultiplayerFortState`→`applyExistingEditorAfterCheckpoint`)가 실행되는 World가 JS는 전투 World, CPP는 별도의 설치용 World**라는 구조이며, free 항목 외에도 설치 중 만들어진 다른 내용물이 있다면 같은 방식으로 새어 나갈 수 있다(free=0 수집에서는 설치 뒤 동기화가 만들 내용물이 없어 드러나지 않았다). 다음 단위: JS Fort 설치의 World 소유(`NetstormEditorState.#installPreparedFort`)를 CPP `InstallExistingEditorFort`의 NoWorld/설치 Session 분리와 대조하고, 설치 World의 내용물이 전투 World로 옮겨지지 않게 하는 Electron 구조 변경 범위(웹 불변)를 정한다.

### 정정: 기술 부모 SID는 JS도 5(E2909)

E2908의 "설치 World와 전투 World가 다른 풀"이라는 추정은 **근거가 부족하다.** 같은 free=1 재생에서 JS `RawProductionSync`의 기술 부모를 직접 찍은 결과 checkpoint 뒤 동기화의 부모는 JS도 **SID 5**이고(세 Client 모두, 이후 Idle 동기화도 5) CPP 추적과 같다. 따라서 풀 배치가 설치 중과 begin에서 달라 CPP에서만 내용물이 사라진다고 단정할 수 없다.

확정된 사실만 정리한다: (1) CPP와 JS는 같은 순서로 TYPE 153 내용물을 SID 5 아래에 만든다. (2) begin 덤프에서 CPP에는 없고 JS에는 슬롯 15로 남는다. (3) CPP에서 `RawProductionSync`의 파괴 경로는 쓰이지 않았다. 따라서 CPP에서 이 내용물이 사라지는 지점은 동기화 밖의 다른 파괴 경로(예: 로그인 `Fort` 수신 뒤 `LoadFortDeck`의 정리, 전투 World 구성)이며 아직 못 찾았다. 다음 단위: CPP에서 `Form`/내용물 객체 파괴(`SidPool` 해제·`Destroy` 계열)에 호출 스택 기록을 더해 TYPE 153 내용물이 지워지는 호출을 찾는다.

### 원인 확정과 수정: LAN 시작 완료의 생산 동기화 제거(E2910)

CPP 객체 해제·풀 초기화 호출 스택 추적(`SidPool::Release/Reset`)으로 CPP의 흐름이 확정됐다: Fort 설치 단계의 동기화가 TYPE 153 내용물을 만든 뒤 `RunCampaignMissionStarting → LoadLanBattleWorldBody → CleanupNativeStateWorld → ResetSquidWorldPool`이 객체 풀 전체를 다시 초기화해 내용물이 사라지고(개별 `Release` 없음), 그 뒤 begin까지 생산 동기화는 다시 실행되지 않는다. JS도 같은 `resetSquidWorldPool`을 같은 순서로 실행하지만 풀 초기화 **뒤**에 `finishNetstormLanBattleWorld → bindNetstormWorldProduction`이 `session.synchronizeProductionContents()`를 한 번 더 실행해 새 풀의 기술 부모(SID 5) 아래에 TYPE 153 내용물을 다시 만든다. CPP `FinishLanBattleWorld`에는 이 호출이 없다.

- 수정(Electron 전용): `bindNetstormWorldProduction(app, world, { synchronize = true })`에 선택 인자를 더하고 LAN 일반 전투 완료(`finishNetstormLanBattleWorld`)만 `{ synchronize: false }`로 부른다. 편집/Fort 설치 `complete` 경로는 기본값(동기화)을 그대로 쓴다. 웹 소스는 바꾸지 않았다.
- 효과: free=1 재생에서 host begin 전체 Session(풀 사용 객체 17)·Gameplay·생산 Deck 비교가 통과 지점을 넘는다. 다음 최초 차이는 `host begin State 11:15`의 Gump serial JS892/CPP882(차 10)이며 free=1의 Deck 항목이 생산 패널에 붙을 때 JS가 CPP보다 Gump를 더 만드는 문제다(다음 단위).
- 검사: Electron 전체(9그룹) 일반 4,051/4,051, e2895·e2897·e2900 각 1/1 유지, 과거 LAN 15건은 같은 15건 실패. lint 통과.

### 재고 표시 설정 읽기 시점 정정(E2911, 공유 소스)

free=1 재생의 Gump serial 차이(JS892/CPP882)를 JS와 CPP의 Gump 생성 순서(serial·크기·flags)를 나란히 정렬해 추적했다(CPP는 `GumpCreate::Construct` 호출 기록, JS는 임시 계측; 둘 다 되돌림). 첫 구조 차이는 생산 패널 항목 7개에서 JS만 재고 글자(`~w~E<품질>`) Text Gump를 하나씩 더 만드는 것이었다. 두 구현의 조건은 `stockEnabled && flags&8`로 같은데, **값이 달랐다**: CPP 항목은 `Prepare()`가 `useProductTimers`를 읽은 뒤에만 쓰이고(수집 설정에서 0) JS의 `stockEnabled`는 기본 1로 시작해 첫 프레임의 `_runCampaignProductionFrame`이 설정값을 쓰기 전에 도킹/설치의 항목 부착이 일어났다.

- 수정(공유, 웹 동작 불변): `netstorm.js`의 생산 조립 공장이 `createClientProductionAssembly` 직전에 `globals.stockEnabled`를 `useProductTimers` 현재 값으로 읽는다. 설정이 기본 1인 웹에서는 값이 그대로이고 0으로 바꾼 설정에서는 CPP처럼 첫 부착부터 재고 글자를 만들지 않는다.
- 효과: free=1 재생의 host begin Gump serial 차가 10에서 **2**로 줄었다. 남은 2는 JS가 State 준비 단계(`prepareNativeFortState → syncProductionOptions → syncBridgeSlots`)의 격자 재부착에서 이미 존재하는 TYPE 153 내용물에 항목+그림 Gump 두 개를 만드는 것(CPP는 그 시점에 내용물이 없다)이며, 같은 시점에 JS의 HUD 모드 동기화(`handleHudMode(1)`)가 CPP보다 먼저 기술 부모를 얻어 내용물을 만드는 차이가 다음 후보다.
- 검사: 웹 lint·`build`(번들 6,174,363바이트)·`port-map`(exit0)·`bundle-fresh`/`elecpj-separation`/`port-map` 시험 10/10·Node26 전체 7,511/7,511, Electron lint·`boundaries`(`HOST_BOUNDARIES.json` 해시 갱신)·전체 일반 4,051/4,051·e2895·e2897·e2900 각 1/1, 과거 LAN 15건 동일 실패.

### free=1 수집 e2901 정식화(E2912)

남은 Gump 2개의 호출 경로를 host 한 Client만 계측해 확정했다: `NetstormEditorState.poll → makeNetstormEditorUi().complete → bindNetstormWorldProduction → _prepareCampaignProductionUi → _dockCampaignProductionHud → ClientProductionPanel.finishInstall → refresh(3)`가 Fort 설치 checkpoint가 만든 TYPE 153 내용물에 항목+그림 Gump를 만든다. CPP의 도킹(`InstallHud`)은 격자를 다시 붙이지 않고 프레임 Idle(`RawProductionControls::Idle`의 부모 변경 격자 재부착, 원문 43ef10)에 맡기며, 그 Idle 전에 LAN 전투 World 적재의 풀 초기화가 설치 World의 내용물을 지운다.

- 수정(웹 불변): `ClientProductionPanel.finishInstall({ attachGrids = true })`에 선택 인자를 더하고 `_dockCampaignProductionHud`가 호스트 확장 `production.deferGridAttach`가 있으면 `attachGrids:false`로 부른다. Electron만 이 확장을 등록한다(`game-platform.js`). 웹은 확장이 없어 기존과 같다.
- 효과: free=1 수집 e2901이 같은 입력 재생을 끝까지 통과한다(60초): Session·Gameplay·표면·State·Registry·생산 Deck 의미 바이트·Gump serial·시각 순서 모두 차이 0. 새 정식 시험 `실제 세 LAN 앱의 독립 입력 e2901는 …`(종료 프레임 739·작업 4,342)과 fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2901`(원시 바이트 보존).
- 검사: 웹 lint·`build`(번들 6,174,460바이트)·`port-map` exit0·`bundle-fresh`/`elecpj-separation`/`port-map` 시험 10/10·Node26 전체 7,511/7,511, Electron lint·`boundaries`(해시 갱신)·`port-map` 원천 일치. Electron 일반 4,051/4,051(10그룹 동시 실행은 자체 900초 한도를 넘어 일반 그룹만 완료돼, 현재 CPP 캡처 e2895·e2897·e2900·e2901은 순차로 각각 통과). 과거 LAN 15건은 같은 실패 그대로다.
- 이로써 EL-9-76의 `getTeleportTechFree` 분기(Deck 분기 B)는 설정 적용 + 같은 입력 재생으로 닫혔다. 금지 유닛(D)·작업장 생산(E·F)은 남는다.

### 작업장 생산 수집 e2914(E2914, EL-9-77 조합 E·F)

수집 도구에 `--workshop-production`(`elecpj/tools/cpp_workshop_production.py`)을 더했다. 원격 참가자가 사제 메뉴 `Construct → Workshop → ' Build Sun Workshop for 800'`(메뉴 인자 상위 바이트 85=TYPE)로 작업장(`sunFactory`)을 짓고 체력 3,000(완공)까지 자연 대기한 뒤, 건물 기준점 근처 클릭점을 순서대로 시험해 처음 열리는 실제 작업장 메뉴(`View Current Production`·`Put Knowledge into Production`·`Upgrade costs 800`·`Salvage gains 200`)에서 `Put Knowledge into Production`의 하위 목록으로 같은 메뉴를 두 번 열어 서로 다른 지식 두 개(`Wind Generator`, 이어서 `Sun Cannon`)를 생산 목록에 넣는다(업그레이드·해체는 고르지 않는다). 공격·포획·희생 없음, 세 창 정상 종료.

- 새 정규 fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2914`(107파일·2.8MB)와 시험 `실제 세 LAN 앱의 독립 입력 e2914는 …`(종료 프레임 2,173·작업 8,421, 첫 메뉴 명령 프레임 1,061)이 통과했다(102초): Session·Gameplay·표면·State·Registry·**생산 Deck 의미 바이트(작업장 지식 두 항목 `0x4b`·`0x80` 포함)**·Gump serial·시각 순서가 세 역할 모두 차이 0이다.
- 조합 E(작업장 공장 경로·용량)와 F(내용물/지식 항목 추가)의 현재 CPP 자연 전투 같은 입력 대조가 생겼다. 동일 TYPE 중복 생산(같은 `seen`)은 작업장 메뉴가 이미 선택된 지식을 목록에서 빼므로 UI로는 만들 수 없고(두 번째 목록에서 `Wind Generator`가 사라짐) 조합에서 제외한다. 금지 유닛(D)은 방 설정 입력 확인이 남는다.

### 저장된 Deck의 CPP 적재 경로(E2917, EL-9-07·08)

관측 복사본에 `LoadFortDeck`(`deckPresent`·`deckCount`·`deckEntry`) 호출 스택 기록을 더해 두 번째 실행(`--reuse-user-from extracted/ws-runtime`, 복구 저장 제외)을 추적했다.

- **Fort 설치 단계**(`InstallExistingEditorFort → ReadExistingFortDeck → LoadFortDeck`, slot 1/2/…): Peer(slot 2)의 `deckCount=2`, `deckEntry=75(0x4b)·128(0x80)` — 첫 실행이 종료 때 자연 저장한 비어 있지 않은 Deck을 **CPP가 실제로 적재**한다(Host·Remote는 저장 Deck이 없어 0).
- 이어서 LAN 전투 World 적재(`LoadGeneralBattleWorldBody`)의 풀 초기화 뒤 로그인 `Fort` 패킷(`ReceiveFixedLoginPacket → Fort → LocalFort → ReadExistingFortDeck → LoadFortDeck`)이 다시 Deck을 읽고 이때는 `deckCount=0`이다. 전투 World의 begin Deck이 비어 있었던 이유다. 즉 저장된 Deck의 적재는 설치 단계(전투 begin 이전)에서 일어나고 전투 begin 관측에는 남지 않는다.
- 판정: EL-9-07의 자연 저장 Deck 수집(첫 실행이 저장한 비어 있지 않은 Deck, 같은 실행의 입력·시각·IO·Session·Deck 관측)은 e2914 fixture로 충족된다. EL-9-08의 JS 적재 대조는 두 번째 실행의 **설치 단계 Deck 적재**(JS `installNetstormMultiplayerFortState`의 Fort 파일 읽기)를 같은 시작 파일로 재생해야 하며, 포장기의 시작 파일 보존과 재생 하네스의 파일 미리 넣기가 남아 있다.

## 두 번째 실행 재생의 난수 차이 원인과 정식 등록(E2921, EL-9-08)

두 번째 실행(기존 Fort 시작, 수집 `extracted/run2-fixture`, Git 제외)의 JS 재생에서 `assertBoundary`의 게임 난수가 CPP와 갈라지던 원인은 Deck 적재가 아니었다.

- **CPP 호출 스택 추적(E2921):** `GameRandom::Next`·`PriestSelectionShortcut`·`RawCarrierInput::Commit`의 복사본과 시계 호출 스택 추적을 설치 단계 Deck 적재 추적과 같은 사본 빌드(`extracted/time-trace-build`)에 더해 두 번째 실행을 다시 수집했다. 설치 단계 Deck 적재의 난수 소비는 JS와 같다(`OpenRestoredDeck`의 `Open(seed 0)` → `Next(10000)` 한 번, 항목 2개). 대신 사제 단축키(`SelectPriestByKey`)와 운반체 이동(`Commit`)이 이 실행에서는 **한 번도 불리지 않았다**.
- **원인:** Multiplayer 클릭 직후 CPP는 기존 Fort를 설치하고 Multiplayer Options 모달(`ShowMultiplayerOptions`)을 연다. `UberGump::Event`는 모달(`rawButtons_->CurrentDialog()`)이 열려 있는 동안 하위 Gump가 0을 돌려줘도 세계 입력 꼬리를 막는다(cpppj `UberGump.cpp` 2006행). JS는 같은 입력 글자 `ScenePeer`의 `n`(0x6e)을 다음 유닛 선택으로 받아 입력 모드를 5로 바꿨고, `m`·`o`(0x6d·0x6f)는 미구현 입력으로 큐 머리에 쌓았으며(3초 안에 풀리지 않으면 버리는 대기가 프레임마다 시계를 한 번 더 읽는다), 이어진 `screen:480,420` 클릭이 선택된 사제의 이동 명령이 돼 `RawCarrierInput.acknowledge`가 게임 난수 `0..2000`을 한 번 더 소비했다.
- **수정:** `webpj/www/netstorm.js` 캠페인 입력 루프가 Gump의 현재 모달이 있고 명령 사건·ESC가 아니면 그 사건을 Gump로만 보낸다(`unsupported` 판정 앞). 웹의 기존 모달(Send X 숫자 창 등)은 이미 같은 방식으로 처리돼 동작이 달라지지 않는다.
- **정식 등록:** `elecpj/tests/cpp-runtime-crt-start.test.mjs`에 e2918(정지 프레임 759, 계획 작업 4389)을 더했다. 시작 Fort가 있는 캡처는 이름 입력 창 단언과 새 State 할당 완전 소비 단언을 건너뛴다(기존 Fort를 읽는 흐름이라 이름 창과 새 할당이 없다). 세 Client의 Session·Gump 일련번호·시각·난수·Deck(Peer `deckCount=2`)이 같은 입력 재생에서 모두 같다. fixture는 `elecpj/tests/fixtures/cpp-lan-socket-input-e2918`이다.

## 관측 판 2: Subscriber·Fort 이름·배지 장부(E2922, EL-9-05)

생산 Deck 관측(`--production-deck`)의 같은 MCP 요청 끝에 같은 Client의 세 전역을 더했다(`observed-production-deck.cpp`, 판 `netstorm_production_deck 2`).

- `subscriber\t<my>\t<login>\t<hex 64>`: `ClientSubscriberGlobals`의 my(초기 `0xffffffff`)·login(초기 1) DWORD와 handle 64바이트(첫 NUL 뒤 포함).
- `fortNames\t<현재 hex>\t<pending hex>\t<선택 모드>`: `ClientFortGlobals`의 두 이름 버퍼(NUL 앞까지만; 뒤는 할당 직후 힙 바이트라 의미 없음)와 `selectionMode`.
- `badges\t<hex 6160>`: `RawFortBadgesGlobals`의 28×220바이트 전체.

판 1 원문(기존 e2900 등)은 그대로 읽히고 비교는 판 2에서만 이 세 행을 더 본다. Python 분리기·JS 파서·`cpp-production-deck.mjs` 비교기가 같은 형식을 검증한다(검사 5/5). 새 수집 두 건: **e2923**(새 사용자 폴더의 첫 실행)과 **e2924**(그 UserData를 이어받은 두 번째 실행, `--reuse-user-from`·`intro=0`). 두 실행 모두 세 역할의 begin·settled에서 JS의 Subscriber my/login/handle·Fort 이름·배지 장부 28기록이 CPP와 바이트까지 같고(차이 0), Session·Gump·시각·난수·Deck도 같다. 둘 다 `cpp-runtime-crt-start.test.mjs`의 정식 시험이다(정지 프레임 739·774, 계획 작업 4348·4434).
