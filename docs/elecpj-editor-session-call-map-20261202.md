# Electron 편집 Session 호출 순서 대조 — WB04-E1542

EL-8b2d5a를 완료했다. 기존 Fort 설치 부모와 공유 웹 Session의 실제 대응·미연결 지점을 대조했다. 이 단위는 연결 설계와 정적 확인이며 편집 Session의 실제 설치·GUI 공개 완료가 아니다.

## 대조 기준

- 작업 시작 HEAD: `cd27b63fd804e2c6a725dd7be4fdc1b68d434db7`. 원격 HEAD도 같다. `AGENTS.md`·세 인계 문서의 현행 지침을 확인했다.
- C++ `RawCampaignSession.cpp`의 마지막 변경: `c7cc50ab025acaf574988e8ebceebfaff79435ed`. `InstallExistingEditorCheckpoint`·`LoadExistingEditorWorld`·`InstallExistingEditorPlayers`, 내부 Subscriber/CoreData/Deck/Territory/WorldFinish와 `UberEditor.inc`의 호출자를 읽었다.
- 웹 비교 대상은 현행 `RawCampaignSession`, `RawCampaignSessionOwners`, `RawCampaignSessionInstall`, `RawCampaignWorldRuntime`, `ClientPlayerRecords`, `CampaignTemplateStorage`다. 기존 Electron E1531~1540 부모와 파일 장치를 재사용한다. 디컴파일·원본 실행은 필요하지 않았다.

## 진입·현재 저장소·실패 계약

CPP의 기존 편집 설치는 `ExistingEditor`·지연 파일·준비된 World/Player 대여를 전제로 한다. 파일 설치 전 UI prefix → checkpoint → English 준비 → 후반 UI → 후처리 → 최종 설치/State 확정 순서다. checkpoint 성공, World 준비, 최종 `loaded`는 서로 다른 단계다.

웹 외곽은 `RawCampaignSessionOwners`의 서비스 검사에서 `adoptPreparedWorld`·`editorTransport`·`deferExistingEditorFile`·`generalBattleStart`를 거부한다. 생성자의 `connectWorldInstall(fort)`는 캠페인 Template 1번을 즉시 설치하거나 미션 Login 파일 선택을 준비한다. `load()`는 캠페인 Runtime 설치와 게임 장치 연결 뒤 바로 `loaded=true`를 쓴다. 따라서 편집용으로 `load()`를 호출하거나 생성 후 전역만 편집 모드로 바꾸는 방식은 채택하지 않는다.

공유 기반의 기본 캠페인 경로는 유지하고 일반 설치 확장 경계를 마련한다. 편집 전용 조립과 정책은 `elecpj/src/editor`에 둔다. 웹 배포물이 Electron 모듈을 import하지 않도록 한다. 확장에서 빌리는 Template 헤더·State·현재 owner·ClientPlayerRecords·World/Core/Pool·RNG는 같은 실제 저장소여야 한다. 초기 사본을 나중에 덮어쓰거나 별도 Session으로 파일/월드 단계를 분리하지 않는다.

각 하위 효과 뒤 CPP가 현재값을 재조회하는 위치를 유지한다. 파일 읽기에서 고정한 slot과 `owner()` 재조회는 구별한다. 실패하면 이미 일어난 헤더·State·파일·Config·객체·RNG 효과는 남기고 동기 진입 guard만 반납한다. 실패한 World 설치는 재시도하지 않는다. 미션 요청 분기는 false로 반환하며 checkpoint/World/loaded를 완료 처리하지 않는다.

## checkpoint 훅 대응표

| CPP 호출·훅 | 현재 웹/Electron 대응 | 접합할 경계 |
| --- | --- | --- |
| `BindFortFileSave` | E1535 Template 파일 저장·E1536 `makeSubscriberClientServices`/`synchronizeClientRegisteredSubscriber` | 같은 Template와 readOnly/파일 writer 연결. 제품 Session에는 미연결 |
| current/pending/compare/setName/defaultName/closeGuide/missionName | E1531 `fort-selection.js`, 공유 현재 이름 부모·Config | 현재 Client 이름/Guide와 Session의 이름 선택 snapshot 관문 연결. GUI는 b3 |
| `file.path/exists/load/valid/manager` | E1534 `editor-fort-file-devices.js`, `CampaignTemplateStorage.loadFile`, E1537 외곽 | 같은 Template로 지연 load. 초기 campaign Template 1 설치를 먼저 하지 않음 |
| `file.state/notify` | `RawPlayerTemplateState.get/changed`와 Template9 헤더 | 같은 현재 slot을 그때마다 읽음. 최초 State 생성 입력·변경 저장 연결 필요 |
| `file.subscriber` | E1533 `loadFortSubscriber`, E1536 등록 Client 장치 | 같은 handle·mySubscriber·선택 stream에 연결. 설정/제목은 외곽 순서 유지 |
| `file.handle/setConfig/title` | 현재 Session handle·서비스 Config·창 제목 | Subscriber 뒤 현재 handle을 조회. UI 장치는 호출자가 공급 |
| 부재 파일 manager/data | E1531 `installMissingNewFort`, E1534 `createNewEditorFortManager` | 실제 신규 Core/Territory/TypeNames/Deck/Subscriber 생성은 b2d5c |
| 손상 파일 header/clear/log/erase/defaultName | E1537 `installEditorFortFile`, Template clear·E1526 보호 파일 | 고정 손상 owner의 +8 저장 억제 → clear → 현재 owner +8 해제 → 현재 경로 삭제/기본 이름 반복 |
| `fort.inMission/editor/requestMission` | World bridgeState·현재 editor 전역, 호스트 미션 요청 | 현재값 조회. 미션 분기는 World와 후반 UI를 실행하지 않고 false |
| `fort.world` | `RawCampaignWorldRuntime.loadExistingFort`는 이미 존재 | Session 진입 guard·같은 Runtime의 `data.existingFort` 연결이 필요 |
| World 앞 `player.Create(battleOwner)` | `RawPlayerWorld.create` | 현재 battleOwner의 실제 생성. Find/Ensure/기술 조회로 대체하지 않음 |
| World 앞 `ReadExistingFortCoreData(templateOwner)` | CoreData 쓰기는 공유 구현, 읽기 부모 `FortCoreDataLoad`는 웹 제외 | 편집/missionPost의 자연 관문과 같은 현재 CoreData·RNG·depth 연결 필요 |
| World 앞 `RecoverEditorTerritory` | Runtime `readTerritory`, Session `writeFortTerritoryRecords`, Template State | `FortTerritoryRecover` 부모를 연결. bit4/Territory/State 쓰기 순서 유지 |
| 기존 Fort Objects/Money/Badges/Technology | WorldRuntime의 `data.existingFort` 선택 분기·공유 stream 로더 | SessionInstall이 현재 이 장치를 공급하지 않음. 실제 Money/Meta·변환표·현재 stream으로 연결 |
| `fort.deck(slot)` | 공유 `RawProductionDeckStorage`·덱 표시/저장. `RawFortDeckLoad`·`RawDeckRestore`는 Electron 대응표 todo | 읽기/restore 부모 이식 뒤 실제 같은 Deck/변환표/Template/난수에 연결. World 뒤 부모가 고정한 slot 사용 |
| `fort.priests` | Runtime `finishMissionPriests()` | 같은 Runtime의 기존 몸체를 호출 |
| `fort.camera/production` | `services.install.resetCamera`, `services.ownership.refreshProduction` | 같은 실제 UI 장치를 호출. loaded 전 해당 단계만 허용 |
| `fort.coreWrite(slot)` | owner `writeFortCoreDataBody(slot)` | 실제 editor/missionPost 관문과 진단을 사용. 빈 성공으로 대체하지 않음 |
| `fort.snapshot(slot)` | owner `snapshotFortBody`·`snapshotTemplateBody` → `snapshotCampaignTemplate` | 최하위도 loaded를 요구한다. 편집 설치 scope를 명시해 같은 실제 본문을 확장해야 함. loaded를 임시로 켜거나 공개 guard를 제거하지 않음 |
| State bit0 제거·Notify·startup | Template State와 E1537 부모, 공유 startup 부품 | 같은 State의 첫 BYTE만 수정. Config/현재 시각/파일 장치는 호출자가 제공 |
| `lastEditFort`·`fort.editorPlayers` | E1538 `initializeEditorPlayers` | 아래 실제 게임 훅으로 외부의 게임 계산 훅을 교체 |

## Player·WorldFinish·후반 대응표

| CPP 위치 | 대응과 남은 연결 |
| --- | --- |
| `ui.players/handle` | 같은 `ClientPlayerRecords.records()`의 1620BYTE와 현재 handle. 기록을 별도 배열로 복사하지 않음 |
| `ui.technology(owner)` | 같은 `RawPlayerWorld.create(owner)`의 반환 SID |
| `ui.typeCount/typeAt` | 같은 Core의 현재 TYPE 수·기록. E1538은 반복마다 다시 조회 |
| `ui.createContained` | 같은 `ContainedCreate.create(parent,type,argument,flags,attach,quality)` |
| `ui.translate/format` | 현행 언어/서식 장치는 실제 UI가 제공. E1538의 이름·BYTE 쓰기 순서 보존 |
| `ui.finish → FinishEditorMap` | E1539 `finishEditorWorld`를 같은 Pool·`RawSquidFinder`·표면 WORD·spots·World.unpop·Pool.release·Graph에 연결. 별도 월드나 진단 사본 금지 |
| `WithExistingEditorInstallUi` | checkpoint 뒤 커서/선택/HUD·Resize·palette 설치용 scope 필요. loaded 전 허용 범위를 UI 준비로 한정 |
| `applyExistingEditorAfterCheckpoint` | E1540 구현. 같은 ClientLocalStateGlobals·InputQueue와 현재 HUD/음악/palette 연결. 다음 State4·AddIsland는 큐 예약이며 즉시 실행 아님 |
| 최종 장치/수신 등록·loaded/State 확정 | 후반 연결 뒤에만 허용. `EditorLocalTransport`와 수신 등록/반납은 b3·Test Battle의 연결 대상 |

## 다음 구현 단위와 완료 증거

1. **b2d5b 기존 맵 접합:** 기존 맵 준비를 위한 일반 Session 설치 확장과 동일 저장소 대여부터 연결한다. Subscriber → Player/CoreData/Territory → 기존 World 네 child → Deck → 사제/카메라/생산 → Core/snapshot → State/startup/Player의 순서를 실제 Session에서 확인한다. 유효 fort와 손상·부분 실패·반납 후 저장소 재대여를 검사한다. 이 단위가 크면 위 공개 API 경계로 세부를 나누며, 부모의 남은 체크를 유지한다.
2. **b2d5c 신규 맵 접합:** 같은 저장소에서 RawNewFort/manager/data/alternate를 연결하고 신규 준비·실패·반납을 검사한다. 부재 파일을 일반 캠페인 fallback으로 바꾸지 않는다.
3. **b3a 진입·종료:** ReadFort/CreateNewMap의 제품 명령 → UberEditor/State1·4 → 같은 Session의 실제 창 진입/복귀. b3b는 팔레트·입력 큐 연결이다. 파일/월드 준비 집중 검사만으로 이 체크를 닫지 않는다.
4. **c2/d/e:** 전체 저장·cpppj 교차 열기, Test Battle·복귀/English 생성, 시나리오 UI는 기존 후속으로 유지한다.

## 검증

정적 대조, 웹 대응표1,160행 오류0·판정 필요0, Electron 대응표210행 원천 일치、경계59파일/직접throw29곳을 확인했다. Electron 전체138/138·실패/취소/미실행0(32.280초, `elecpj/out/e1542-electron-tests.log`)과 lint가 통과했다.

정기 Node26 웹 전체 회귀를 `extracted/webpj-e1542-node26-tests.log`로 실행 중이다. 이 과정에서 기존 메뉴 오라클 검사2건이 실패했고 집중 재현5건 중3통과/2실패(`webpj-e1542-oracle-focused.log`)로 확인했다. 원본/이전 기준선 메타·PNG/보고서 해시는 통과하며, E1541에서 높이를 확대한 현행 타이틀과 역사적 원래 크기 메뉴의 비교가 실패한다(메인 메뉴749,033픽셀). 다음 검증 보완 단위에서 과거 비교 조건과 현행 확대 검사를 명시적으로 구별한다. 원본 fixture나 비교 기대치를 관측 없이 덮어쓰지 않는다. 전체 회귀 최종 집계는 완료 후 현행 인계에 기록한다.

이 단위에서 공유 소스·번들·보호 원본·대응표의 이식 상태는 변경하지 않았다. 정적 조사에 실제 Session/GUI 구현 완료 판정을 추가하지 않는다.
