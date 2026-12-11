# WB04-E1910 — 물리 길게 누르기와 폴링 연결(WB-LPRC-2a2·2b2)

## 구현과 판정

CPP1452 `8b3b49574`의 `ClientMain.cpp/.h` 및 `UberGump.cpp/.h` 변경을 대조하고 E1908 순수 상태기계·E1909 실제 대상 조회를 물리 Pointer Events에 연결했다. `ClientMain` base 뒤는 CP1452 한 커밋, `UberGump` base 뒤는 CP1451/1452 두 커밋뿐이다. 메뉴/Tell은 E1907, 조회는 E1909, 이번에 문맥/물리 입력·폴링 호출까지 소비하여 두 행의 base를 올렸다. 남은 공통 CPP 미판정은 메타 기본 이름 `RawCampaignSession.cpp` 한 행이다. Electron 메타 전용 장면/입력은 EL-LPRC-2b 선행을 유지한다.

- 브라우저 원래 Down에서 `recordMouseDown`을 기록하며 재생 사건에는 추가 기록하지 않는다. 실제 대상이면 최초 좌표·수정 키·기한을 고정한다. 짧은 클릭은 원래 Down/현재 Up, 이동/문맥 취소는 최초 Down 한 번, 만료는 같은 오른쪽 Down/Up이며 실제 왼쪽 Up을 소비한다. 재생 사건은 현재 물리 포인터·버튼·지난 누름 기록을 덮지 않는다.
- 폴링은 실제 키별 pressedSince를 소비한 다음 동일 상태기계의 필터로 왼쪽 Down/지난 누름을 숨긴다. 변환한 Up이나 프레임이 먼저 보정한 놓친 Up의 남은 왼쪽 기록을 제거한다. 다른 버튼/키는 유지한다. 늦은 DOM Up은 한 번만 억제한다.
- `performance.now()` 단조 초와 같은 범위의 DOM `timeStamp`를 사용한다. 구형 epoch·무효 시각은 현재 단조 시각으로 복구한다. 게임/고정 캡처/RAF 시각을 기준으로 삼지 않는다. 이동 메시지는 CPP처럼 Validate→Tick→Move, Up은 Validate→Move→Tick→Up 순서다.
- 정지한 포인터는 상태/패킷/Guide/모드 입력 준비 뒤·실제 호스트/캠페인 입력 폴링 직전에 확인한다. 같은 프레임의 월드/모달 전환을 만료보다 먼저 취소 조건에 반영한다. 비동기 프레임 장벽은 먼저 입력을 실행하지 않으며 재개 뒤 경과한 실제 시간은 유지한다.
- 월드·편집 모드·화면 단계·현재 모달·실제 팝업 토큰/serial·정지·선택 모드·UI 토큰/serial·논리 크기/DPR와 DOM 패널·종료 상태가 바뀌면 취소한다. 설정 변경은 다음 누름부터 적용한다. 실제 레이아웃 적용·포커스 초기화·캡처 상실·pointercancel·키/문자/IME 입력도 보류를 푼다. 취소/변환 뒤 문맥의 월드/UI 참조는 반납한다.
- 두 번째 손가락의 Down/Move/Up/Cancel/Leave/호스트 이동/Click은 주 포인터와 보류 상태를 바꾸지 않는다. 조각 미리보기는 변환하지 않는다. MOD/MCP/Electron의 직접 FIFO와 WebMCP의 `isTrusted=false` DOM 합성 Down/Move/Up은 변환 경계를 통과하지 않는다. WebMCP의 기존 DOM 좌표/폴링 기록과 즉시 사건열은 유지한다.
- 꺼짐은 UI/게임 장치를 조회하지 않고 기존 사건열로 즉시 통과한다. 실제 입력 큐·독립 메뉴·미션 호환 입력·지형 미리보기의 기존 소비 경계를 하나의 사건 분배기로 유지한다.

Win32 메시지·steady clock·GetAsyncKeyState는 DOM 사건·performance 시각·같은 BrowserInputPoll로 적응했다. Windows 창의 Tablet 속성 설정/반납은 브라우저 Canvas의 기존 contextmenu/touch-action 억제에 해당하며 기본 제스처 측정·필요 CSS는2c, 실물 터치/펜은 M5다. D11 조각 회전 대체는 보류다.

## 검증과 남은 확인

- 새 실제 입력 검사21건: 다섯 기한, 고정 캡처 시각, 프레임 사이 Up, 이동 순서/허용치, 현재 기한 고정과 다음 누름 꺼짐, 실제 모달/팝업/노드 수명·정지/선택·DPR/크기·포커스/캡처 취소, 키/문자·IME, 보조 포인터, 실제 레이아웃 적용, 직접 큐 보존, 놓친 Up 중복과 폴링 일치를 검사한다.
- 실제 공통 프레임의 기존 감시 순서 검사에도 새 물리 변환 단계를 반영하여 Guide→모드 준비→길게 누르기→호스트 입력→연결 감시→주변음 순서를 확인했다. 새 입력/순서 집중20/20(4,520.8832ms).
- 중간 집중96/96(10,636.0869ms), 최종 집중105/105(125,878.5944ms)·Node22 실제 입력/폴링/순서23/23(25,191.9968ms)·Electron 설정/대응표7/7(단위 로그) 통과. 양쪽 lint와 웹 대응표/공유 경계도 통과했다. 빌드·정기 전체 최종 결과는 아래 완료 기록에 있다.
- 첫 입력 연결은 RAF 맨 앞에서 만료를 확인했으나 CPP 실제 Input 위치를 다시 대조해 상태/패킷/Guide 뒤로 옮겼다. 프레임 장벽과 같은 프레임 Guide 문맥 변경 사례를 추가해 이 순서를 고정했다. 초기 수정 스크립트의 구문 오류와 CRLF 줄 매칭 누락은 제품 실행 전에 교정했다. 기존 fixture·게임 규칙 기대는 바꾸지 않았다.

WebMCP가 실제로 합성 PointerEvent를 보내는 `game-agent-host.js:53~57`도 다시 확인했다. 브라우저 사건 출처 구분을 보강한 입력/폴링/순서25/25(13,762.1191ms)를 통과했으며 실제 입력21건 중2건은 이 DOM 합성 경계다. 초기 빌드/번들3/3 뒤 이 보강을 했으므로 최종 소스로 양쪽을 다시 빌드한다.

아직 실제 게임/별도 창을 실행하지 않았다. 모바일 기본 동작2c, 기존 L2/L3·Playwright3a/3b, Electron cfg 교차/실제 편집기·메타 검증은 해당 후속 단위다. 이번 Node 단위 통과를 실제 물리 GUI 동등성 완료로 세지 않는다. 원본/CD·AGENTS.md·README 개요는 바꾸지 않았다. 원시 로그는 `webpj/extracted/*e1910*.log`다.

합성 DOM 경계 보강 뒤 최종 연관110/110(86,046.7958ms), Node22 동일 입력/폴링/프레임/WebMCP28/28(20,397.4373ms), 양쪽 전체 lint가 통과했다. 첫 웹 빌드6,092,537바이트(67,213ms), 첫 Electron 빌드/번들 일치3/3(85,753.3032ms)은 보강 전 결과이므로 최종 빌드를 다시 수행한다.

최종 양쪽 빌드 통과: 웹6,092,673바이트/70,684ms, Electron 렌더러7,550,821바이트/62,752ms·호스트35,899ms, 번들 바이트 일치/웹-Electron 분리3/3(107,765.4274ms). 정기 Electron 전체를 `elecpj-e1910-full.log`로 시작했으며 웹 Node26 전체는 그 뒤 순차 실행한다. 이 전체가 끝나기 전 해당 부모 체크와 단위 커밋은 완료하지 않는다.

E1910 정기 Electron 전체는3,201/3,201·실패/취소/skip/todo0·616,400.8865ms·exit0으로 통과했다(`elecpj-e1910-full.log`). 이어 웹 Node26 전체를 `webpj-e1910-node26-full.log`에 순차 실행한다.

## 일시 중지 인수인계(사용자 요청, 2026-12-11)

현재 E1910의 웹 Node26 전체까지 마무리하고 문서/로컬 커밋 뒤 목표를 일시 중지한다. 다음 단위는 시작하지 않는다. 재개는 WB-LPRC-2c(E1911) →3a 기존/L2/L3 허용 범위 →3b 실제 대상별 우클릭 동등성 →EL-LPRC-1 cfg →EL-LPRC-2a 편집기/직접 큐 순서다. 메타2b·D11 보류·실물 M5와 사용자 확인 기준은 그대로다.

- 모바일 준비만 수행했다. 기존 루트의 userSelect/webkitUserSelect는 none, Canvas touchAction은 none, contextmenu preventDefault가 이미 있다. Canvas의 WebKit callout 필요 여부를 측정하고 필요하면 보완한다. `webpj/extracted/lprc-draft/mobile.spec.cjs`는 실행하지 않은 Playwright 초안(Git 제외)이다. 실제 trusted CDP touchStart/End·1.7초 벽시계·고정 프레임 한 번·예산 도움말을 물리 우클릭과 비교하고 기본 메뉴/선택/스크롤/취소를 관측한다. 합성 dispatchEvent로 길게 누르기를 검사하면 우회 경계를 검사하게 되므로 사용하지 않는다. Android/iOS/실물 펜 검증으로 세지 않는다.
- 공개 Fort44개를 기존 parseFort로 정적으로 읽은 `webpj/extracted/lprc-public-targets.json`도 Git 제외다. residence는 여러 미션, buried는 dissolvedalliance/subtledefense, nugget는 스커미시 Imp3에 있다. raw Fort의 edgeFarm/altar 부재를 런타임 부재로 판정하면 안 된다(후속 생성 가능). CPP 실제 검사 도구는 보호 originals/d TEST02를 격리 사본에 준비하며 웹 공개 데이터에는 그 맵이 없다. 실제 메뉴 질의는 다른 스테이지에서도 허용되지만 공격/포획/희생/승리 재현의 사용자 제한은 유지한다.
- EL-LPRC-1에서 확인할 미완료 경계: Settings.save/종료의 전체 기본값 직렬화 때문에 새 두 키가 선택 전 cfg에 추가될 수 있고, options-codec.readOptions가 raw를 trim해 인용된 공백도 허용한다. 두 키의 명시 선택/실제 존재와 정규화된 논리 기본값을 구별하고 CPP 양방향 oracle로 확인한다. 현재 기본값을 직접 선택한 Tell도 실제 저장 의도를 보존해야 한다. 제품 변경은 아직 하지 않았다.
- 별도 읽기 메모(EL-9f2d, 미완료): recovery 세 쌍의 모듈 집중41/41은 `elecpj-recovery-file-audit-focus.log`에 있다. JS ClientLanRecovery.reject/Store.failed는 진단만 저장하고 Blocked 반환은 throw하지 않아 CPP ErrorLog와 같은 실제 로그 소비자가 있는지 추가 추적이 필요하다. 행 판정/제품 수정/실물 복구 완료로 세지 않는다.

## 최종 완료 기록

웹 Node26 v26.13.0 전체7,287/7,287·실패/취소/skip/todo0·717502.1178ms·exit0. Electron 전체3,201/3,201도 통과했으므로 WB-LPRC-2a2/2b2와 부모2a/2b를 완료했다. 부모 WB-LPRC-2는2c, WB-LPRC-3과 EL-LPRC는 실제 검증/호환 후속이 남아 체크하지 않는다. 문서 반영·로컬 커밋 뒤 사용자 요청대로 목표를 일시 중지하며 다음 단위는 시작하지 않는다. 다음 정기 차수는 Electron E1913·웹 Node26 E1914·웹 Node22 E1915다.
