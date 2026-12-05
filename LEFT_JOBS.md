# LEFT_JOBS — cpppj 현행 상태와 남은 작업

**제품 1448 / 11.01 · 12차 정리 2026-12-03(HJOW-Athlon, 문서 정리1445) · 최신 ZIP1431(제품1428·MOD 제작 안내/예제·2,136항목) · M8 관문1327 · 일본어 최종 관문1362 · 출력 프레임 기본/향상 CP1390·배포1391 · 6개 언어 CP1392~1394 · QuickJS 모딩 CP-MOD-1~5 완료1396~1429·DN 계획1430·제작 안내1431 · 사제 훈련 완료 기록1433 · 메뉴 타이틀 높이1435·RGB 업스케일1442~1443(네 판본 적용 완료) · 최초 Edit 로딩창·4파일마다 진행률 CP-EDLOAD-1~3 완료1438~1440 · 아크 스파이어0×0 빔 예외 제보 수정1444(WB/EL E1611·DN 1.565~1.576 반영, DN 실제 회귀 DN-ARC0-3 남음) · Git 제외 산출물 옛 위치에서 복원(D10) · **CP-UDPREUSE-1~2 완료1446~1447(UDP 첫 bind 공유·실제 발견/내부 실행·compact 지연/메타 삭제 교정·13/13·직접 대기실 회귀)** · 그 밖의 cpppj 필수 구현 없음(보류 D1/D8·사용자 확인) · 새 ID 중도 참가 추가 안 함 · CD 실행 복원 보류 · elecpj 신설(2026-12-01, WB 인계) · 마지막 디컴파일 HJOW-Athlon**

현재 상태·남은 작업·유효한 규칙만 유지한다. 정리 직전 원문 전체는 [1444 보관본](LEFT_JOBS.old.md#archive-20261203-through-1444)에, 그 앞 정리의 원문은 [1436 보관본](LEFT_JOBS.old.md#archive-20261202-through-1436)에 보존했다. 이전 이력은 [7절](#refs), 단위별 구현·검증은 아래 근거 문서를 따른다. [dotnetpj](LEFT_JOBS.dotnetpj.md)·[webpj·elecpj](LEFT_JOBS.webpj.md)는 각 인계 문서가 기준이다.

<a id="now"></a>

## 0. 현재 작업판

### 0.1 현재 위치와 재개 기준

**별도 제보 수정 CP1444(2026-12-02 완료) — 세 판본 반영 상태(2026-12-03 확인).** 캠페인3-3 ‘잔혹’(Vicious)에서 아크 스파이어가 워크샾 파괴 뒤 생긴 Dude(TYPE70)를 빔 대상으로 삼을 때, 이웃 중심 조회(`RawSquidNeighbors::ReadObject`)가 정상0×0 발자국을 거부해 예외가 반복되던 복원 오류를 실제 Kernel에서 재현·수정했다(하한1→0, 음수·지도 초과·비유한 좌표 거부 유지, `7f35da31d`, 검사는 [1절](#done)). **webpj·elecpj는 E1611(`fe3757df8`)에서 반영했고 dotnetpj는 미반영이다:** `dotnetpj/src/Netstorm.Core/Original/RawNeighbor.cs`의 `ReadObject`가 아직 `FootX < 1 || FootY < 1`을 거부하고, `dotnetpj/PORT_MAP.tsv`의 `RawSquidNeighbors.cpp` 행 base(`4c06fd9d`)가 CP 수정 이전이다. DN 인계 [DN-ARC0-1~3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)로 등록했다. 다만 현재 DN의 빔·소환 중심 훅은 발자국 검사가 없는 `AiFootCenter`(같은 중심식, `HostSession.cs`)를 쓰고 아크 스파이어 정기·연쇄 빔 본체(`RawArcSpire`)도 이식 전이라 같은 예외가 지금 DN에서 날 경로는 없다. `RawNeighbor.Center`를 쓰는 다리 연결·섬 수명·피해 후처리·펜스 표식·편집 배치·`UserPick`은 0×0 객체를 읽으면 같은 검사에 걸린다. **갱신(2026-12-04):** DN은 1.565에서 같은 하한(`RawNeighbor.cs`)을, 1.567에서 빔·소환 중심의 실제 이웃 중심 결선을 반영했다(DN-ARC0-1~2 완료, 실제 Vicious 회귀 DN-ARC0-3은 아크 스파이어 본체 이식 뒤). [원인·전후 검사·WB/EL 후속](docs/arc-spire-zero-footprint-20261202.md)

**사용자 요청 완료(2026-12-02) — 메뉴 타이틀 RGB 업스케일1441~1443.** 1441 무료 방법 조사에 이어 CP1442에서 무료 로컬 Real-ESRGAN 자산1278×960을 만들고 CP1443에서 실제 RGB 표시/가림·캡처·녹화·배포 포함을 마쳤다([자산](docs/exe/cpp-title-upscale-1442-20261202.md)·[구현/검증](docs/exe/cpp-title-upscale-1443-20261202.md)). 같은 자산을 DN1.440([DN](docs/dotnet-canon-1440-20261202.md))과 WB/EL E1603([WB/EL](docs/webpj-title-upscale-1603-20261202.md))도 적용해 네 판본 모두 완료다. 시작 관문/스플래시 클릭 누락 제보는 [공통 UI 검사 안내](docs/testing/menu-title-ui-guide.md)의 실제 입력·메뉴 도달 확인으로 교정했다. 단위별 검사 수치는 [1444 보관본](LEFT_JOBS.old.md#archive-20261203-through-1444)과 각 근거에 있다.

**현재 위치(2026-12-06).** 제품1448/11.01은 6개 언어·출력 기본/향상·해상도별 FSR·QuickJS 모딩(단일 플레이 API·모드 관리·로컬 LAN 구성 일치/기존 ID 복구)을 포함하며 최신 배포는 ZIP1431(제품1428·2,136항목)이다. **CP1446~1447은 LAN UDP 첫 bind 공유·실제 Native 발견/내부 서버 실행·직접 TCP 대기실 회귀·compact 응답 지연 복제와 메타 그림 삭제 결선을 마쳤다([1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)). 사용자 지정 cpppj 작업은 모두 끝났다:** 2026-11-29 결정의 CP-MOD-1~5(1396~1429)와 후속1430~1431, 사제 훈련 완료 기록1433, 메뉴 타이틀 높이1435, 최초 Edit 로딩창 CP-EDLOAD-1~3(1438~1440, [0.11](#edit-first-load)), 타이틀 업스케일1441~1443, 아크 스파이어 제보 수정1444([1절](#done)). 남은 것은 보류 결정(D1·D8, [0.2](#decisions))·사용자 직접 확인([0.3](#user-checks))·DN/WB/EL 후속(각 인계)이다. 작업/마지막 디컴파일 PC는 **HJOW-Athlon**, 원문 변경·재디컴파일 없음이다.

**CP1448 완료 — Surrounded 영역 읽기 관문(2026-12-06).** WB E1774 대조에서 전체 Fort child 누락으로 배치 전에 끝나던 일반 Login layout2를 확인해 독립 Territory reader로 연결했다. 기존 전체 child 검사·534개 원본 입력과 CD 깊이 순서는 유지한다. Release 제품/집중 빌드, 원본 회귀 포함3/3·Canon 소비자1/1, 실제 CPP16사례와 WB 전체 월드/수신 집중20/20을 확인했다. [수정/검증](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md). 마지막 디컴파일은 HJOW-Athlon으로 같고 원문/원본/CD·기존 fixture는 변경하지 않았다. WB의 제품 Start·정기 전체는 E1774 후속이다.

**AGENTS 변경.** 마지막 변경은 2026-12-01(사용자 커밋 `5920ad91b`~`309ffd034`: elecpj 신설, DN 맥·16차 DLSS 4.5 검토, 공통 글꼴 줄 정리)이며 모두 반영했고 그 뒤 변경은 없다. elecpj는 webpj 소스를 공유하고 Edit·멀티플레이는 cpppj 분석 기준, Windows에서는 cpppj와 같은 `%USERPROFILE%\Saved Games\Netstorm` 경로·파일 형식이다([WB 인계 7절](LEFT_JOBS.webpj.md#elecpj)). cpppj 1~15차 범위는 바뀌지 않았다. 커밋별 서술은 [1436 보관본](LEFT_JOBS.old.md#archive-20261202-through-1436)에 있다. **cpppj에서 options.cfg·진행·fort/english·LAN 패킷 형식을 바꾸면 webpj([3.6](LEFT_JOBS.webpj.md#cpp-delta))와 함께 elecpj(7절)에도 영향을 기록하고, 공통 복원 결함을 고치면 DN·WB/EL 대응 파일의 반영 여부를 각 인계에 등록한다([6절](#rules-ops) 11번).**

| 구분 | 현재 기준 / 다음 행동 |
| --- | --- |
| 제품·배포 | **제품1448/11.01**: CP1448 Surrounded 영역 읽기 관문 교정·Release/4집중 검사·CPP16사례와 WB 전체 월드 대조 완료([1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md)). 이전  CP1446 UDP 첫 bind 공유·CP1447 compact 지연/메타 그림 삭제 결선, Release·13/13·실제 발견/내부 서버 실행·직접 대기실 회귀 완료([1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)). 최신 배포1431은 제품1428·2,136항목이며1433·1435·1439·1443·1444·1446~1447 수정은 미포함이다. 기존1429/1431 배포 관문은 유지한다. |
| 현재 작업 | **CP1448 Surrounded 읽기 관문 수정 완료.** [근거](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md). 이전 **CP-UDPREUSE-1~2 완료1446~1447([0.12](#lan-udp-reuse)). 현재 cpppj 필수 구현·AI 실행 검증 잔여는 없다.** 마지막 단위는 UDP 선bind 공유·strict compact 지연 복제·메타 그림 삭제 결선과 실제 두 실행 순서/직접 TCP 대기실 회귀다. D1/D8 보류·D4/0.3 사용자 확인은 유지한다. DN 후속 DN-CP1447-1~2·EL 메타 삭제 대조/교차 접속은 각 인계에 등록했다. |
| 사용자 결정(2026-11-29) | ① **출력 프레임 기본/향상:** CP1390·배포1391, WB E1503 완료, DN-FR-1~4 미구현([0.9](#output-frame-quality)). ② **6개 언어:** CP1392~1394, WB E1504 완료, DN-LANG-1~4 미구현([2.2](#language-expansion)). ③ **QuickJS 모딩:** CP-MOD-1~5 완료1396~1429, WB 계약/기준 구현 E1470~E1484 완료, DN은 MOD-1 계약만 완료(WB E1470)·MOD-2~5 미구현(D7). elecpj는 공유 소스로 WB 결과를 쓴다([WB 7절](LEFT_JOBS.webpj.md#elecpj)). |
| LAN | 상대 봇1364~1370·골렘1373·추가 건설1374·기존 ID 복구1375·최신 제품 재확인1380(공유7,305/로컬51·SP 일치·세 종료0)을 마쳤다. **D9: 원본대로 전투 중 새 ID 참가를 추가하지 않는다.** elecpj의 LAN·내장 로컬 서버는 이 cpppj 구현을 분석 기준으로 삼는다(TCP가 어려우면 외부 서버 없는 대체 통신·elecpj끼리 호환만 허용, AGENTS). [봇 안내](docs/testing/cpp-lan-opponent-guide.md)·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md) |
| 기존 관문 | 최신 M8 관문1327(제품1326)·일본어 최종 관문1362는 당시 범위의 완료 기록으로 유지한다. 이후 집중/실행 검증을 전수 관문 재실행으로 세지 않는다. [3절](#final-gate)·[검사 기준선](#baselines) |
| WB 후속 | **완료:** 공통 후속(튜토리얼 안내·정지 커서/가격/난이도·1280 해상도·스커미시 아이콘·생산 격자·출력 프레임·6개 언어·모딩 공통 계약/기준 구현·사제 훈련 기록·한국어 버튼 폭·메뉴 타이틀·타이틀 업스케일, E1386~E1603)과 CP1444 아크 스파이어 공유 수정(E1611, 대응표 `RawSquidNeighbors.cpp` base 일치). 정리1445의 `node webpj/tools/port-map.mjs` 재실행은 판정 필요0행이다(CP1438·1439의 `EditorMapCatalogFiles`·`SoloMapCatalog` 2행은 Edit 제외로 ① 자동 기록). E1604~E1662의 webpj 몫은 elecpj용 공유 소스 확장(웹 기본 동작 불변, 웹 소스·번들 마지막 변경 E1631)이며 최신 정기 웹 전체는 E1656 Node26 7,143/7,143이다(E1652 Node26·E1656 Node22·E1660 Node26 세 차례 중 실제 실행은 이 1회, 재개 첫 정기 E1664 Node26→Node22로 회복). **남음:** 대응표 밖 새 cpppj 파일48개 재기준선 등록(기준선 `225553df`), DN MOD-2~4 뒤 모딩 적합성 대조, M4 사용자 확인·M5 물리 환경, 복원한 `webpj/extracted`·오라클 EXE로 재개 때 검사 실행 확인([D10](#decisions)). webpj 글꼴은 현행(갈무리11 woff2 직접 제공·그 밖 CDN) 유지(2026-12-02 사용자 결정, WB 3.5). [WB 인계](LEFT_JOBS.webpj.md#next)·[3.6](LEFT_JOBS.webpj.md#cpp-delta) |
| EL 후속 | 2026-12-01 신설, 상위 **5/14**(EL-0~4 완료, EL-5·8·9·11 일부). E1540까지 전체화면·가장자리 스크롤·패키징/원본 아이콘·Windows x64/ARM64 ZIP([0.8](#exe-icon))·Edit 목록/편집 부모를, E1542~E1602에서 편집 Session 접합·저장/재열기·다리 조작과 cpppj Fort 양방향 교차 열기(EL-8c)를 마쳤다. E1604~E1631에서 최초 Edit 로딩창 EL-EDLOAD-0~2([0.11](#edit-first-load))·다른 TYPE 메뉴·F8 이동·섬 창/드롭/저장·지형 삭제·Test Battle 진입/복귀·시나리오 편집/저장(CPP 바이트 대조)·Guide/제목42를, E1632~E1662에서 내장 로컬 서버(cpppj `root`57단위 중 port21·adapt9·partial1, 실제 루프백 TCP/UDP)를 이었고 **E1662 뒤 사용자 요청으로 일시 정지**다. 재개는 E1663 ChallengePeriodic → 남은 CCh 본문 → EL-9a5 → 최종 서버 owner → EL-9b~g(앱 안 서버 기동·로비·LAN 전투) 순이다. **cpppj 기준 남은 일:** 편집 확인(새 맵 조작 EL-8b4d·편집 중 건설 EL-8b3b2)과 특별 복귀 Yes 재접속/LAN 복구 정리, EL-9 나머지(root todo26), EL-6 FSR(cpppj `fsr1` 저장), EL-10 Edit/MP 알려진 버그13건. 그 밖에 MCP(EL-7)·리눅스/맥 배포·보안(EL-12)·물리 확인(다중 모니터·ARM64 실기). 사용자 결정: 글꼴 로컬 내장(D-EL-4)·인트로 당분간 제외·`Netstorm.exe` 외 실행 파일 없음, 섬 전체 이동/삭제는 원본에 없어 요구하지 않음(E1618). `elecpj/node_modules`·`elecpj/out`은 옛 위치에서 복원했다([D10](#decisions)). [WB 7절](LEFT_JOBS.webpj.md#elecpj) |
| DN 후속 | **완료:** 가격/난이도·정지 커서1.215, 생산 격자 DN-GRID-1~2 1.230, 메뉴 타이틀 높이1.415·RGB 업스케일1.440, 메인 메뉴 Options·Help 표시 순서1.441. **현재:** 2026-12-02 재개 뒤 1.416~1.439에서 H-1f1·H-1f2를 닫았고 1.442~1.564에서 H-1f3a(메타맵 전투/참가자 장치·채팅 기록·항해 오류 안내·위치 음향·객체 안내 UI 소유 등)를 진행하다 **1.564 뒤 사용자 요청으로 일시 정지**다. R4 2/8·R5 2/5·L2 0/34·아직 플레이 불가. 정기 회귀는 누락 없이 1.564에서9,203통과(다음1.568). **다음(권고):** DN-ARC0-1~2(CP1444 발자국 하한0·PORT_MAP base·빔 중심 훅 대조, [DN 0.7](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)) → H-1f3a1~a5 → H-1f3b~c → H-1f4a~c → H-1g1~3([DN 인계](LEFT_JOBS.dotnetpj.md#now)). DN-ARC0-3 실제 Vicious 회귀는 `RawArcSpire` 본체 이식(R6) 뒤다. **남음:** DN-RES-1~4·DN-TUT-1~4·DN-FR-1~4·DN-LANG-1~4·MOD-1-CP/MOD-2~5([계획1430](docs/dotnet-modding-port-plan-20261130.md))·최초 Edit 로딩창 DN-EDLOAD-1~2([0.11](#edit-first-load), `cf570` 로딩창 이식 선행)·스커미시 아이콘1387·DN-MP-02~08·추가 요구1328~1330·Reset All·사제 훈련1433·최초 실행/글꼴/창 아이콘([0.6](#first-run)~[0.8](#exe-icon))·리눅스/맥·DN-DLSS-1~3. 언어 무관 재반영 후보는 CP1428 Players 메뉴 네 장치·`MenuReportText`, CP1433 `Mission.cpp`, CP1444 `RawSquidNeighbors.cpp`이며, PORT_MAP base 재대조는470행/cpp171파일(CP1441~1443 대응 기존 행 base 미갱신 포함)이다. `extracted/dotnet-*` 로그·오라클 자료는 옛 위치에서 복원했다([D10](#decisions)). 계약: [튜토리얼](docs/tutorial-objectives-porting-20261127.md)·[생산 격자1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[LAN](docs/dotnet-cpp-lan-followup-20261126.md). |
| 보류·사용자 확인 | CD10.72 실행 복원(D1)·한국어 선명도(D8)는 보류다. 자연 완주·실물 LAN·물리 입력/다른 모니터·DPI/Windows11·ARM·탐색기 아이콘·출력 프레임 육안/청취·모국어 문장 교정은 [0.3](#user-checks), 필요한 결정/자료는 [0.2](#decisions)를 따른다. |
| 후속 시 | 구체적 보류/제보 항목의 새 지시가 있으면 다음 번호(1446)부터 새 단위로 연다(1445는 이번 문서 정리). 자동 플레이는 먼저 [AI 검사 안내](docs/testing/cpp-autoplay-test-guide.md)를 읽고 [도구](tools/cpp_campaign_autoplay.py)를 사용한다. MP·MOD LAN 계약은 [DN 후속](docs/dotnet-cpp-lan-followup-20261126.md)·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)과 공유하되 CP 검증을 DN/EL 검증으로 세지 않는다. |

<a id="user-requests-20261123"></a>

**사용자 추가 요구(2026-11-23 goal, 단위1328~1330 — cpppj 완료).** 공통 요구는 cpppj가 규칙을 먼저 정하고 webpj(elecpj는 공유 소스)·dotnetpj가 따른다([WB](LEFT_JOBS.webpj.md#next)·[DN](LEFT_JOBS.dotnetpj.md#now)). 요구 원문과 단위별 세부는 [1339 정리 전 보관본](LEFT_JOBS.old.md#archive-20261124-through-1339)에 있다.

- [x] **방향키 카메라 이동(1328).** 게임 중 ↑↓←→로 카메라를 32논리픽셀/누름·Windows 반복으로 옮긴다(원본에 없는 추가 요구, 가장자리·Alt·가운데 버튼·미니맵·화면 위치 키와 별도). TextEntry·채팅 커서 이동(`TextEntryGump.cpp:194~199`)과 조각을 든 상태의 좌우 회전(`RawCampaignCursor.cpp:179~180`, 0x250000/0x270000)이 우선이다. DN/WB가 따를 계약: [근거](docs/exe/cpp-arrow-camera-1328-20261123.md).
- [x] **ESC 게임 메뉴 한국어 점검(1329).** Game·View·Options·Players·About와 하위를 실제 GUI로 점검해 누락23키·프레임 속도 번역 경계를 고쳤다. webpj에서 제보된 Players 글자 깨짐은 cpppj에서 재현되지 않았다. [근거](docs/exe/cpp-esc-menu-korean-1329-20261123.md).
- [x] **정보(About) ▸ 버전 창 Copyright(1330).** 원본 Tell `[About]`의 원작/10.78 Ticonderoga 표기를 보존하고 `11.01 … HJOW`와 `Copyright 2026 HJOW`를 세 언어 창에 추가했다. [근거](docs/exe/cpp-about-copyright-1330-20261123.md).

<a id="tutorial-next-condition"></a>

**사용자 추가 요구(2026-11-27, 1371~1372 완료).** 원본에 없던 튜토리얼 진행 조건 안내를 우선 구현했다. 공식 초기 미션6개의40단계·영어/한국어/일본어·배경 없는 우측 하단 글자·원본 진행 상태 읽기 전용 결선을 완료했다. Release 성공·집중22/22·실제GUI19경로/모두 종료0·보호2,810파일 불변이다. [조건표](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[구현/검증/화면](docs/exe/cpp-tutorial-objective-display-1372-20261127.md). 포획/희생·특정 적 공격/승리의 튜토리얼 후반 자연 전환은 사용자 확인으로 남긴다.

- **적용 범위.** 초기 미션(튜토리얼)의 미션 진행 중에만 표시한다. 일반 캠페인·스커미시·멀티플레이·편집 모드로 확대하지 않는다.
- **표시 내용.** 현재 단계에서 다음 알림창 또는 미션 종료창이 뜨기 위해 충족해야 하는 조건을 문구로 계속 보여 준다. 단순한 최종 승리 목표가 아니라 현재 기다리는 다음 단계의 실제 조건을 안내하고, 단계가 바뀌면 문구도 갱신한다.
- **표시 형태.** 화면 우측 하단에 글자만 표시한다. 글자 뒤에는 게임 화면이 그대로 보여야 하며, 별도 배경·패널·불투명 또는 반투명 상자를 넣지 않는다. 기존 HUD와 조작을 가리지 않도록 배치한다.

- [x] **TUT-1~5 cpppj 완료.** 조건 조사·39키 문구·우측 하단 표시·진행/수명 연동·허용 범위 검증을1371~1372에서 마쳤다. 세부 완료 기준과 경과는 [1380 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380)과 위 단위 문서에 있다.
- **DN/WB 필수 후속(2026-11-27).** 같은40단계 안내를 두 프로젝트에도 적용한다. WB는 E1386~E1389에서 완료했고(elecpj는 공유 소스로 포함) DN-TUT-1~4는 미구현이다. [공통 계약](docs/tutorial-objectives-porting-20261127.md)·[DN-TUT-1~4](LEFT_JOBS.dotnetpj.md#tutorial-objective-port)·[WB-TUT-1~4](LEFT_JOBS.webpj.md#tutorial-objective-port).

<a id="decisions"></a>

### 0.2 사용자 결정/정보 대기

별도 지시 전에는 아래 권고 범위를 유지한다.

| ID | 항목 | 현행 기준 / 필요한 결정 |
| --- | --- | --- |
| D1 | CD10.72 범위·CD 정책 | **CD판 실행 복원은 보류**. 재개 시 메뉴+튜토리얼 최소 범위부터 권고하며 세부 단위는 [CD-R1~R4](#cd1072-resume)다. 로컬 `CDDir`+표시 파일로 확인하며 CD 삽입 대기·온라인 검증은 복구하지 않는다. 언어 확장의 선행 작업인 CD 번역 자료 조사·재사용 계획은 이 보류와 구별한다([2.2](#language-expansion)). |
| D2 | 출력 프레임 기본/향상 | **2026-11-29 결정 완료.** 60/75/120 상한 선택을 없애고 기본(원본10.78의 대상별 출력·기본값)/향상(모든 동적 출력의 프레임 수2배·보간)으로 바꿨다. 비행체만의 선택 보류를 대체한다. CP1390·배포1391과 WB E1503(기본만 사용·향상 잠금)은 완료, DN은 대기다. [공통 계약](#output-frame-quality) |
| D3 | 일본어·6개 언어 지원 | 일본어1362 AI 범위 완료를 유지한다. 독일어·프랑스어·스페인어는1392 원천 조사·1393 공통 자료/제품 구현·검증·배포1394 완료다(독일어 원본 번역 재사용, 프랑스어/스페인어 원본 시험 자료 거부). 모국어 교정·물리 IME는0.3 사용자 확인이다. [확장 근거](docs/language-expansion-20261129.md). |
| D4 | 알려진 버그12건 | NB28 설계 기준, NB01/06/13/14/19/21/25/26/27/32/33 재현 조건·올바른 동작이 필요하다. [건별 필요한 자료](docs/exe/cpp-known-bugs-status-20261111.md). |
| D5 | NB04·NB29 공식 | 현행 Even 구역 순서 섞기·6명 이후 인당 간헐천6개 증가 공식을 유지한다. 변경 목표가 주어질 때만 조정한다. |
| D6 | 스커미시 시작 섬 | 현행22개 모양 후보·사람 남쪽(소유자1)을 유지한다. 위치/모양 확장은 선택 사항이다. |
| D7 | QuickJS 모딩 | **CP-MOD-1~5 전체 완료1396~1429, DN 단계 계획1430·제작 안내/배포1431 완료.** 단일 플레이/로컬 LAN 관리·구성/입장/실행/기존 ID 고정/오류 복구를 검증했다. 공개 API/기존 입력 의미와 파일/네트워크/OS 비노출을 유지한다. [모딩](#cpp-modding)·[한국어 안내](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md) |
| D8 | 한국어 글자 선명도(2026-11-23 기록, 작업 보류) | ① 전체화면 확대 방식: 현행 픽셀 중심 최근접 비정수 확대(`ScreenPresentation.cpp` `ScaleScreenPresentation`)를 유지할지, 정수 최근접 뒤 부드러운 축소(webpj `sharp`)나 8차 안티앨리어싱·FSR 경로와 묶을지. ② '고해상도 글자 층'(아래 0.7) 채택 여부와 글꼴(갈무리11 정수배 또는 Noto Sans KR 등 외곽선 글꼴; AGENTS.md 지정은 현재 갈무리11). ③ 한국어 큰 슬롯 배율·굵기를 webpj(제목 2배·보통체)와 맞출지. 결정 전에는 현행 유지. |
| D9 | 진행 중 LAN의 새 ID 참가 | **1380 사용자 결정 완료(2026-11-27): 원본대로 유지, 새 ID 중도 참가 기능은 추가하지 않는다.** 기존 ID의 저장 복구는1375 완료이며 현재 작업 범위를 확장하지 않는다. |
| D10 | Git 제외 산출물 복원(2026-12-03 정리1445 확인) | **해결(2026-12-03 정리 직후 사용자 요청):** 옛 위치 `I:\Workspace\git\NetstormReborn`(같은 커밋 `dde9ec0c4`의 옛 H: 트리, 변경 없음)에서 H:에 없는 파일만 복사했다(파일 1,046,602개·221.8GB, 릴리스 EXE와 ZIP1431 SHA-256이 기록과 일치, 기존 파일 덮어쓰기 없음, robocopy `/XC /XN /XO`). 제외: `.git`, Claude Code 권한 설정 `.claude/settings.local.json`, `__pycache__`, H:에서 새로 만든 `webpj/node_modules`·DN `bin/obj`. 옛 위치 원본은 그대로 두었고 `playingVideos/`는 옛 위치에서도 비어 있었다. 복사하지 못한 것은 CP 모드 시험이 정션 탈출 거부를 보려고 만든 임시 자료 `cpppj/build/test-data/mod-files-mods-junction-*`(24파일·1,290바이트)뿐이다. 아래는 발견 당시 기록이다. 정리 시점 작업 트리(HJOW-Athlon의 `H:\Workspace\git` 전체가 2026-12-03 21:37~21:44에 새로 만들어진 것으로 보임)에 Git 제외 산출물이 없다: 디컴파일 결과 `extracted/refined/`, `cpppj/build/bin/Release/Netstorm.exe`(0.5의 SHA-256 파일), `extracted/`의 배포 ZIP1327~1431·관문 로그, `playingVideos/`, WB/EL의 `webpj/extracted`·`extracted/webpj-oracle/225553df`·`elecpj/out`·`elecpj/node_modules`(DN 자료는 DN 인계). 앞으로 새 체크아웃에서 같은 부재가 보이면 옛 위치 복사 또는 재디컴파일(`tools/ghidra/refine_all.ps1`)·재빌드·ZIP/오라클 재생성으로 먼저 확보한다. 원문 분석이 필요한 cpppj 작업은 같은 호스트라도 `extracted/refined/`부터 확인한다. |

<a id="cd1072-resume"></a>

**D1 재개 시 세부 단위(2026-11-30 분할, 사용자 재개 지시 전 착수 금지).** C1 구동 원인·해결 방안과 C2 판본 게이트 목록은 [C1·C2](docs/exe/cpp-cd1072-startup-and-gates-20261111.md)에서 마쳤다. CD 로컬 자료/실행 옵션/기본 화면 크기/메시지 Gump/설정 CDDir/전투 옵션8바이트/Player 초기화 API는1302~1309, 미션 Start·AI 설정의 순수 몸체는1310까지다. 아래는 권고 최소 범위(메뉴+튜토리얼)인 C3·C5의 남은 순서이며 근거는 [보류 인계](docs/exe/cpp-cd1072-deferred-20261114.md)·[튜토리얼 설치 경계](docs/exe/cpp-cd1072-tutorial-integration-audit-20261114.md)다. 보류 인계의 미완성 `prepare.py`는 그대로 실행하지 않는다.

- [ ] **CD-R1 Tell(HTML) 창 CD판.** CD `HtmlWindowGump`(실제 크기0x11e8)·Factory 단일 Parse·Metadata7패턴·Fit 중심 계산을 복원하고 `RawMenuHtml.inc`의 PATCH 전제 게이트를 판본별로 나눈다. 완료 기준: CD 원문(`004c2210`~`004c3430`) 대조 집중 검사 통과, 10.78 Tell 창 상태/화면 대조 불변.
- [ ] **CD-R2 Player·Start/AI 실제 결선.** 1309 Player 초기화 API와1310 Start/AI 순수 몸체를 실제 CD Session에 연결하고 172바이트 Player 기록·Early 1 판정(`00410c60`)·단계 증가(`00410be0`)를 더한다. `00411570`은 지정 단계 이동이라 단계 증가로 쓰지 않는다. 완료 기준: 원문 대조 집중 검사 통과, 기존 PATCH fixture·호출자 불변.
- [ ] **CD-R3 CD 월드 설치.** SessionAssets·World에 CD 판본을 전달하고 CD 공장·Pop·Graph를 같은 공유 저장소에 연결한 뒤 Guide·Start를 켠다. 완료 기준: 도달 생성자를 원문 순서로 복원하고 Tutorial1 월드 조립이 명시 오류 없이 끝나는 집중 검사 통과.
- [ ] **CD-R4 실행 검증(C5).** `originalCD` 사본을 `--run <사본> --cd --window`로 실행해 메인 메뉴→튜토리얼 진입·대기를 확인한다. 완료 기준: 실제 실행 종료0·FATAL0, CD 삽입 대기/외부 접속 없음, originalCD 해시 불변, 10.78 관련 집중 검사 불변.
- 최소 범위 밖(CD 일반 전투·모든 미션·CD LAN 호환 C4)은 D1에서 따로 결정한다.

<a id="user-checks"></a>

### 0.3 사용자 확인 대기 — AI 실행 제외

| 영역 | 확인할 것 |
| --- | --- |
| 플레이·동일성 | 모든 시나리오 자연 완주, 사제 포획/희생·특정 적 공격·승리, 전체 화면/음향 동일성. |
| MP·LAN | 실제 LAN/Join/Test Battle·debugBurst·Outpost·희생 안내 UI/패킷, 메타 맵 커서 깊이0 반례, 로비 섬 사제·거주 구역 표시. TCP/IP 상대 봇으로 AI가 확인한 범위(대기실·두 참가자 시작·시계·재접속·서버 인수·Wind 신전 배치/SP/복구 저장·골렘 생산·추가 건설·기존 참가자 복구, 1364~1375, 최신 제품 재확인1380)는 [봇 안내](docs/testing/cpp-lan-opponent-guide.md)에 있다. 새 ID 추가는 D9에서 하지 않기로 확정했다. 실물 LAN·물리 환경 확인은 사용자 몫이다. |
| 한국어 | 물리 IME·클립보드·본문 문장 교정. 좁은 창의 영문/한글 혼합 H2 제목 잘림은 근본 원인 미확정이다. |
| 일본어 | 물리 IME·클립보드·번역/라이선스 저작권 줄·화면 크기별 굵기. 가변 Noto Sans JP 기본 인스턴스는 Thin이다. |
| 알려진 버그 | NB03/05/09/10/11/18/19/22/23의 실제 조작·장시간·MP·교전 확인. 건별 조건은 [현황표](docs/exe/cpp-known-bugs-status-20261111.md)를 따른다. |
| 난이도·스커미시 | AI 속도 체감·게임 중 변경 반영, 금지 유닛의 AI 적용·동맹/전투/승패·유닛 이름·MP 규칙 섬 배치 체감. |
| 화면·설치 | 1390 기본/향상의 원본 기준 출력·2배 보간 육안 품질/소리 동기·실제 주사율 확인([0.9](#output-frame-quality)), 실물4K/FSR(1384의1920·2560·3840 폭 네 화면비 출력 포함)·활성 전체화면·다른 모니터/DPI·앱 전환·청취, 실제 Program Files/UAC·CD·Windows11/ARM. |
| 초기 미션 진행 안내 | 1372의40단계 안내 구현·초기6미션 진입·실제 F4 단계 변경/F8/미션 전환·이탈은 확인했다. 튜토리얼 후반 포획/희생·특정 적 공격·승리의 자연 진행은 사용자 직접 확인이다. |
| 미션 흐름·관전 | 실제 승리 창의 Next Missions 버튼 클릭(1320), 테스트 자동 플레이 관전 카메라의 희생 의식 중 제단 이동·전체 자연 플레이/원본 전략 동일성(1312·1326). |
| 모딩·MOD LAN | 실물 LAN(두 PC)의 MOD 구성 일치/불일치·기존 ID 복구, 물리 입력의 모드 관리 UI 사용, KO/EN 제작 안내 문장 검수. AI가 확인한 범위(1410 실제 GUI17회·1421~1428 로컬 TCP 봇·1429/1431 압축 해제본 실행)는 [0.10](#cpp-modding)·[1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)에 있다. |
| 아이콘 | cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시([0.8](#exe-icon)). |

<a id="stages"></a>

### 0.4 AGENTS 단계별 상태

10.78의 구현 마감과 전체 플레이·물리 환경 확인을 구별한다. 2026-12-01 AGENTS 변경(elecpj 신설·DN 맥/16차)은 cpppj 단계 범위를 바꾸지 않는다([0.1](#now)).

| 단계 | 상태 | 잔여 |
| --- | --- | --- |
| 1차 10.78 복원 | 비MP 활성 범위 마감, 최초 상태 교정/검증1314 완료, 사용자 제보 복원 오류 수정1444(아크 스파이어0×0 빔) | 자연 완주·전체 동일성은 사용자 확인. 최신 전체34진입은1327 완료, 검사 기준선은4.2절 |
| 2차 Windows10/11 | 호환 구현 마감 | 다른 모니터/DPI·Windows11/ARM 실기 |
| 3차 LAN·Outpost | 구현·정적 대조 마감, TCP 상대 봇 실행 검증1364~1370·1373~1375·1380(기존 참가자 복구까지 완료), MOD 구성 일치/불일치·기존 ID 복구 TCP 관문1411~1428 완료 | D9 원본 범위 확정([0.1](#now)), 실물 LAN은 사용자 확인 |
| 4차 MCP·와이드 | 구현 마감, 1384에서 최대1280×720·800·960·1024로 변경(AGENTS `33aae129b`) | 구체적 누락 제보 시 재개 |
| 5차 사용자 홈·맵 목록 | 구현·읽기 전용 설치 확인, 최초 Edit 이관 로딩창·진행률1438~1440 완료([0.11](#edit-first-load)) | 실제 Program Files/UAC |
| 6차 한국어 | K1~K5·갈무리11 전환/상수 분리1322 완료 | 사람 검수·물리 입력·다른 DPI, 전체화면 글자 선명도는 D8 |
| 7차 오류·상세 로그 | 완료·1377 표시/Regular 문맥 보완18/18 | 던진 위치 스택 없음·ARM64 레지스터 미구현 |
| 8차 AA·FSR1.0 | 구현 마감, AA 기본OFF·FSR은1389에서 해상도별 자동ON/OFF·직접 선택 제거, 1384의 출력1920·2560·3840 폭(입력1280) | 실물4K·성능·물리 출력 |
| 9차 시나리오 편집 | S1~S4 완료 | 없음 |
| 10차 알려진 버그 | 34건 판정 마감, NB18 운반물 방어 교정1339 | D4/D5·사용자 확인 |
| 11차 난이도 | 구현 완료, 1312 동맹 AI 판정 보정·1383 메인 Options에서만 변경 | 실제 전투 체감 |
| 12차 스커미시 | UI·MP 규칙 월드 완료 | D6·사용자 확인 |
| 13차 기타 언어 | 일본어1362·독일어/프랑스어/스페인어1393 구현/제품 검증·배포1394 완료([CP-LANG-1~5](#language-expansion)) | 사람 문장 교정·물리 입력 |
| 14차 QuickJS·모딩 | v0.18.0 정적 탑재·자체 검사·ARM64 교차 빌드 완료. CP-MOD-1~5 완료1396~1429(단일 플레이 API·관리·LAN·배포), 제작 안내1431([0.10](#cpp-modding)) | ARM64 실기, 실물 LAN·문장 검수는 [0.3](#user-checks) |
| 15차 설정 초기화 | **1325 완료** | 없음. 집중6/6·실제GUI8경로, 초기화 후 정상 종료·최초 상태 재실행 및 맵/로그 보존 |
| 후순위 | 출력 프레임 기본/향상·완성 화면2배 보간1390 구현/제품 검증, 배포1391 완료([CP-FR-1~4](#output-frame-quality)) | 물리 육안/청취 확인, CD 실행 복원 보류(D1) |

### 0.5 기준값

| 항목 | 현재 기준 |
| --- | --- |
| 이전 제품1444 | **1444 / 11.01**·아크 스파이어0×0 Dude 빔 예외 수정. Release EXE SHA256 `edc80e754f770ec34f066cb3edc9c4a06593ca008efa20b05acc2f8ed0b0baf1`(창 없는 실제 Session/Kernel7검사·게임 재빌드, 2026-12-03 옛 위치에서 복원한 EXE도 같은 SHA-256, [D10](#decisions)). 최근 실제 GUI 근거는1439~1443 문서를 따른다. 최신 ZIP1431은 제품1428이며1433·1435·1439·1443·1444 수정 미포함. [1444](docs/arc-spire-zero-footprint-20261202.md)·[1440](docs/exe/cpp-edit-loading-1440-20261202.md)·[1443](docs/exe/cpp-title-upscale-1443-20261202.md) |
| 이전 제품1447·서버 정책 검증 | Release `R.exe` SHA256 `4d5f19b706c69f63cd409f9a1a018eb95878f4e904b9673f48be8e9322d91759`, `Netstorm.exe` SHA256 `8c22142dc6347a481b0e77b037ef5a5d61a353c92db65cc5a7e7399a61fecebb`. UDP 첫 bind 공유·compact 지연·메타 그림 삭제 결선·집중13/13·실제 Native 서버 선실행/내부 실행 Client 각 종료0·기존 직접 대기실 두 종료0·보호2,816파일 불변. **다음 ZIP에 위 R.exe를 포함한다. 최신 ZIP1431에는 미포함.** [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)·[기계 요약](cpppj/lan-udp-reuse-1447.json) |
| **현 제품1448·다음 배포** | Release `Netstorm.exe` SHA256 `e273c18f6d7af1277f79d0a8fbdf38b81fbe19b39e6b7bfdb1b4d2cd10774132`, `R.exe` SHA256 `23f1c91b8a5514cb7172e28b1e37ba5d9b963e483ef70fbe1bef9b4cff5c578b`. Surrounded 실제 영역 읽기를 교정했으며 순수 집중4/4·실제 CPP16사례/WB20대조를 통과했다. 이번 GUI/실제 LAN 재검증은 없고 LAN 정책의 실제 근거는1447이다. 최신 ZIP1431에는1448 수정이 없다. [1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md) |
| 실행·플레이 | 10.78 메뉴·미션·스커미시 플레이 가능. CD는 메뉴만 확인했고 튜토리얼/플레이 미완료다. 전체 원본 동일성은 미확정이다. |
| ZIP·전체 검사 | **최신 ZIP1431**은 제품1428·2,136항목 전수 SHA256·한글 경로 사본 제작 예제 실제 로그/종료0·설치/보호 불변([1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)). 기존1429의 MOD/off·고정/오류 복구9프로세스 관문은 별도 유지한다. 전체 관문은 **1327 M8**(제품1326: ZIP1,437항목·배포38고유경로(일반31+데모3+언어Credits3+스커미시1)·QuickJS6/6·배포1,437/보호2,808불변, 최신 선정752는751통과·NB08 검사1실패 뒤 해당1건 교정 통과, [1327](docs/exe/cpp-m8-final-gate-1327-20261122.md))과 일본어 최종 관문1362다. 최신 전체34진입은1327이며 전체 솔루션 전수 통과로 확대하지 않는다. ZIP별 경로·바이트·SHA-256과 확인 범위는 [3절](#final-gate) 표에 있다. |
| 디컴파일 | Client 양판본2026-11-03·R전용2026-11-07, 모두 **HJOW-Athlon(192.168.0.94)**. 이후 원문 변경·재디컴파일 없음. [기록](docs/exe/cpp-decompilation-20261103.md). 결과 폴더 `extracted/refined/`는 2026-12-03 새 체크아웃에 없어 옛 위치에서 복원했다([D10](#decisions)). |
| 보호 | AGENTS.md·originals·originalCD·기존 fixture·README 개요를 보존한다. 최근 CD 사본 실행 전후 originalCD 전체 해시는 불변이었다. 비교용 10.37 자료 `original1037/`은 사용자 커밋 `e1f4d1ba5`(2026-12-03)로 저장소에서 제거됐다. 저장된 fixture를 쓰는 시험은 영향이 없으나 10.37 오라클 재생성·비교 도구(`tools/decomp_*_oracle.py`의 `original1037` 명세, `tools/compare_original1037*.py`)는 자료 없이 다시 돌릴 수 없다. 분석 결과([10.37 비교](docs/exe/original1037-comparison.md))는 유지한다. |

<a id="first-run"></a>

### 0.6 최초 실행 상태 — cpppj1314 완료, DN 적용 대기

사용자 커밋 `4040c1029`로 `originals/d/options.cfg`·`originals/fullscreenStateFile.dat`가 제거됐다. **원래 처음 설치 시 없는 파일이므로 복원하지 않는다.** 기존 스크린샷의 완료 기록·옛 옵션을 기본값으로 삼지 않는다. 기준은 [원본 분석](docs/exe/original-first-run-20261116.md), 완료 근거는 [cpppj1314 구현·제품 화면·검증](docs/exe/cpp-first-run-1314-20261116.md)과 [analyzeManager1317](docs/exe/analyze-manager-first-run-1317-20261117.md)이다.

- **기준 동작.** Welcome(OK) → Welcome2(Play Early Missions / Main Menu) → 메뉴. Welcome2가 열릴 때 `welcomeGiven=1`을 저장하며 최초에는 Tips로 대체하지 않는다. Struggle For Freedom은 1번만 선택 가능하고 모두 체크가 없다. 자기 `Done*`는 체크, 직전 `Done*`는 해금이다(1번은 상수1). Options는 소리·음악·바람·가장자리 스크롤·Auto-Demo·시작 팁 ON, 스피커 교환 OFF, **효과음5·음악5**, 800×600·전체화면 요청이다. 원본 캡처용1024×768을 기본값으로 가져오지 않으며 기존 사용자 설정·진행(예: 음량3·2)은 초기화하지 않는다.
- [x] **cpppj1314·analyzeManager1317.** 빈 사용자 루트/무옵션 사본의 시작 안내·잠금·옵션과 저장/재실행·전체화면 재실행을 집중48건·제품GUI13회로 확인했다. analyzeManager는 없는 `options.cfg`의 관찰 사본에만 네 화면/경로 키를 만든다(단위114통과).
- [x] **WB 적용.** webpj E616에서 반영하고 Chromium 2/2로 확인했다. [webpj 최초 실행](docs/webpj-first-run-20261116.md)
- [ ] **DN 적용.** 빈 사용자 홈에서 같은 시작창·잠금/체크·Options·저장 수명을 반영한다. [DN 인계 0.2](LEFT_JOBS.dotnetpj.md#first-run)

<a id="korean-font-change"></a>

### 0.7 한국어 글꼴 — 갈무리11: cpppj1322·webpj 적용 완료, DN 화면 적용 대기

작은 게임 글씨에서 D2Coding이 깨져 보인다는 제보로 세 프로젝트 모두 갈무리11을 사용한다. 이 사용자 지시가 AGENTS.md의 이전 D2Coding 지정과 기존 유지/업그레이드 계획보다 우선했으며(현재 AGENTS.md도 갈무리11 지정) AGENTS.md는 수정하지 않는다.

| 대상 | 제공 파일과 상태 |
| --- | --- |
| cpppj | `fonts/Galmuri11Bitmap-Regular-2.40.4.ttf`·`fonts/Galmuri11Bitmap-Bold-2.40.4.ttf`(내부 family `Galmuri11Bitmap`)를 실행 파일 옆 `fonts/`에서 읽는다. GDI가 TTF를 등록하지 못해 `EmbeddedBitmapFont`로 외부 EBDT/EBLC를 직접 읽고, 굵은 파일에 없는 글자는 같은 일반 파일로 대체한다. 글꼴명·파일명은 `cpppj/assets/korean-font.json` → CMake 생성 상수(`kKoreanFontFamily` 등)로 파일 탐색·FontStore·배포 스크립트·ZIP 검사가 공유한다. **1322 완료**(관련47/47·실제GUI5회, 파일 바이트 내장0). [근거/화면](docs/exe/cpp-korean-galmuri-1322-20261117.md) |
| dotnetpj | 같은 두 TTF. 0.807에서 배포·ZIP 배치와 D2Coding 배포 의존 제거를 마쳤다. `KoreanFontFamily` 상수·8비트 출력 적용·작은 글씨 확인이 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#korean-font-change) |
| webpj | `fonts/Galmuri11.woff2`·`fonts/Galmuri11-Bold.woff2`를 `webpj/www/data/fonts/`로 복사해 FontFace에 등록한다. 굵기는 사용자 결정으로 보통체를 유지한다. elecpj는 같은 글꼴을 배포판 `fonts/`에서 읽고 일본어도 CDN 대신 로컬 Noto Sans JP를 쓴다(E1508, 2026-12-01 사용자 결정 D-EL-4·AGENTS `309ffd034`: 오프라인 실행을 위해 elecpj는 로컬 내장·CDN 대체는 webpj만). E1288에서 12px 설계 격자·4배 그리기 칸 평균으로 Canvas 번짐을 없애고 cpppj처럼 숫자·영문·공백을 원본 `.chfnt` 글리프로 그린다. [WB 인계](LEFT_JOBS.webpj.md#korean-font-change) · [E1288](docs/webpj-korean-glyph-grid-20261123.md) |
| 라이선스 | `fonts/Galmuri11-LICENSE.txt`를 각 배포판에 글꼴과 함께 포함한다. |

**WB E1288 점검의 cpppj 해당 여부(2026-11-23, 정적 대조·기존 화면 캡처, cpppj 실행 없음).** 사용자 지시로 기록만 한다([D8](#decisions)). webpj에서 고친 세 결함(11px 축소로 획 빠짐·SP 숫자 확대·Tutorial3 D1 그림 줄바꿈)은 cpppj에 없다: strike 비트맵을 정수배 복제하고(`EmbeddedBitmapFont`) Windows-1252 글자는 `EncodeBytes`→`.chfnt`로 그린다. [근거](docs/webpj-korean-glyph-grid-20261123.md)

- [ ] **전체화면 1px 획 불균일(D8 ①).** 1024×768을 1080p 등으로 픽셀 중심 최근접 비정수 확대(1.40625배, `ScreenPresentation.cpp:50` `ScaleScreenPresentation`)해 갈무리11의 1px 획·간격이 1~2px로 들쑥날쑥하다. 창 모드 1:1은 해당 없음. 완료 기준: D8에서 정한 방식으로 1080p 전체화면의 획 굵기가 고르고 기존 화면 대조 시험이 통과한다.
- [ ] **고해상도 글자 층(D8 ②, 제안).** `GumpTextDraw` 글리프 출력 훅에서 위치·코드·슬롯·색·잘림 영역과 그리기 전후 표면 픽셀을 기록하고, 표시 단계(`StretchDIBits`/`ScaleScreenPresentation`)에서 가려지지 않은 글자만 배경을 되돌린 뒤 GDI/DirectWrite로 출력 해상도 글자를 덧그린다. 논리 화면은 바뀌지 않아 대조 시험에 영향이 없고 8차 AA 옵션과 묶는 것이 자연스럽다. 완료 기준: 옵션 ON에서 한국어가 출력 해상도로 그려지고 OFF는 현행 화면과 같다.
- [ ] **webpj와의 차이(D8 ③).** 큰 슬롯 배율(cpppj strike ppem16 → 슬롯3 1배·슬롯4 3배, webpj 2배·4배)·굵기(cpppj 굵기700 슬롯은 굵은 갈무리, webpj 보통체)·한글 기준선(cpppj 칸 기준12줄이라 슬롯0에서 원본 기준선보다 1줄 아래, webpj 잉크 기준11줄). 완료 기준: 결정된 쪽으로 맞추거나 차이 유지 결정을 기록한다.

<a id="exe-icon"></a>

### 0.8 실행 파일 아이콘·favicon — cpppj1323·DN0.807·WB E894/E1446·EL E1523~E1524 적용, cpppj 탐색기·DN 창 확인 남음

사용자 커밋 `d047bf9a3`(cpppj·dotnetpj `Netstorm.exe`)과 `11b16b778`(webpj favicon)의 요구이며, 2026-12-01 AGENTS(`5920ad91b`)가 elecpj의 Windows `Netstorm.exe` 이름·아이콘과 favicon을 더했다. 기준은 원본 `originals/Netstorm.exe`(SHA-256 `a305414cfe0b9449…`)의 RT_GROUP_ICON **102(0x66)** 32×32·4bpp(탐색기 파일 아이콘)와 **144(0x90)** 16×16·4bpp, 언어1033이다. 원본 `R.exe`에는 아이콘이 없다. 두 이미지를 공통 [assets/Netstorm.ico](assets/Netstorm.ico)에 담았다. [추출 도구·SHA-256](docs/exe/cpp-exe-icon-1323-20261119.md)

| 대상 | 상태 |
| --- | --- |
| cpppj | `cpppj/src/app/ProductVersion.rc`에 102·144/1033을 지정하고, 창 아이콘은 `ClientMain.cpp`에서 게임 폴더의 원본 `Netstorm.exe`를 자료로 열어 같은 ID를 읽는다. Release PE 바이트 대조·Windows 추출 API·배포 `-DryRun` 통과(1323). |
| dotnetpj | 0.807에서 `Netstorm.Game`/`Netstorm.exe`의 `ApplicationIcon`으로 공통 ICO를 지정하고 EXE·ZIP의 두 원시 아이콘 바이트 일치를 확인했다. DesktopGL 창·작업 표시줄 확인이 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#exe-icon) |
| webpj | E894에서 `webpj/www/favicon.ico`와 상대 경로 링크를 넣고 바이트 대조·Chromium HTTP 200·해독을 확인했다. **E1446(2026-11-27)에서 실제 Chrome 탭의 favicon 표시를 직접 시각 확인해 완료했다.** [WB favicon](docs/webpj-favicon-20261119.md)·[WB 인계](LEFT_JOBS.webpj.md#favicon) |
| elecpj | 2026-12-01 AGENTS 요구. E1523(EL-11a) 패키지의 Windows `Netstorm.exe`는 공통 [assets/Netstorm.ico](assets/Netstorm.ico)로 만들고 32·16 프레임을 PE `RT_ICON`과 바이트 대조한다. E1524(EL-11e)에서 `elecpj/app/favicon.ico`(공통 ICO·webpj favicon과 같은 SHA-256)와 `BrowserWindow.icon`을 연결해 실제 Windows 패키지 창의 `WM_GETICON` 16·32픽셀이 원본과 차이0임을 확인했다. Windows x64·ARM64 ZIP 스크립트는 E1525다(ARM64 실기 미확인). [아이콘](docs/elecpj-icons-20261201.md)·[패키징](docs/elecpj-packaging-20261201.md)·[WB 7절](LEFT_JOBS.webpj.md#elecpj) |

- [ ] **사용자 확인.** cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시를 확인한다(0.3).

<a id="output-frame-quality"></a>

### 0.9 출력 프레임 — 기본/향상 공통 계약(2026-11-29 사용자 결정)

**CP1390 구현/제품 검증·배포1391, WB E1503 완료. DN-FR-1~4는 미구현이다(DN은 R4 H-1 결선 중(2026-12-03 1.564)이며 R9에서 진행한다).** CP는 관련439검사·실제 메뉴/미션/영상/표시 전환·기준 상태/화면 대조와 ZIP1391 검증을 마쳤다([1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)). WB는 Node26 전체7,048/7,048·Chromium11경로·lint/번들을 확인했다([E1503](docs/webpj-frame-output-basic-20261129.md)). 이 사용자 결정이 AGENTS.md의 이전60/120 목표와 F1~F5를 대체하며 AGENTS.md는 수정하지 않는다.

| 설정 | cpppj·dotnetpj | webpj |
| --- | --- | --- |
| **기본** | **기본값. 원본 게임 10.78의 대상별 출력·애니메이션 동작을 따른다.** 현행 cpppj의 화면을 그대로 유지하는 의미가 아니다. | **유일하게 사용할 수 있는 설정·기본값.** 같은 원본 기준을 브라우저 표시 환경에 적용한다. |
| **향상** | 원본 기준의 **모든 동적 출력 프레임 수를 2배로 늘리고 보간을 적용**한다. 기존 프레임 사이의 중간 시각을 보간하여 전체 재생 시간과 동작 속도는 유지한다. | 메뉴에 선택지를 표시하되 **잠긴 상태로 선택 불가**다. 실제 동작과 저장된 유효값은 기본만 허용한다. |

- **숫자 상한 선택 제거.** 메인 Options·게임 중 Options와 해당 보조 경로의 60/75/120 FPS 및 임의 숫자 상한 조절을 위 두 선택지로 교체한다. 원본의 내부 `maxFPS` 기본75는 원본 동작을 설명하는 값이며 사용자에게 고르는 FPS 항목으로 제공하지 않는다. 내부 표시 일정과 필요한 대기는 모드에 맞춰 관리하며 화면 상한을 무제한으로 푸는 요구로 해석하지 않는다.
- **원본 기준 확보.** 원본은 대상마다 그림 장수·교체 주기·이동 계산 방식이 다르다. 영상의 간헐천 약24회/초·회오리/연기 약12회/초는 관측 예이며 모든 대상을 24/12 또는 하나의 FPS로 고정하는 규칙이 아니다. 기본의 타이머·이동·출력은 원본 코드와 해당 관측을 대조한다. [원본 루프](docs/exe/main-loop.md)·[영상 측정](docs/videos/animation-timing.md)
- **모든 출력 적용.** 이동·스프라이트·건물·투사체·연기/불/폭발 등 효과·지형/팔레트·구름·카메라·메뉴/UI·커서·영상 등 게임의 동적 출력 경로를 목록화하여 기본/향상을 적용한다. 일부 비행체나 좌표만 처리하고 전체 완료로 세지 않는다. 정지 요소는 원래 모양을 유지한다.
- **표시와 게임 진행 분리.** 향상의 중간 프레임에서는 원본 논리 갱신을 추가 실행하지 않는다. 공격/판정·AI·이동 속도·난수 소비·네트워크·저장·음향/영상 재생 시간은 기본과 동일하게 유지한다. 그림을 두 번 반복하는 것으로 보간을 대신하지 않으며, 위치 보간과 스프라이트 그림 변화 보간을 각각 확인한다.
- **설정 이행.** 새 설정이 없거나 유효하지 않으면 기본이다. 옛 `maxFPS`·`Patch1101.SetFrameRate(...)` 및 일반 설정/실행 인자 경로가 숫자 상한 선택을 되살리거나 향상으로 암묵 전환하지 않도록 이행한다. webpj는 설정 불러오기·localStorage·직접 명령으로 향상을 우회 선택할 수도 없어야 한다. 검사 전용 고정 시각·프레임 수 제한은 제품의 FPS 선택과 구별한다.
- **표시 한계와 검증.** 향상의 생성 표본은 원본 각 대상의 2배를 기준으로 하며, 모니터 주사율·브라우저 표시 기회·처리 성능에 따른 실제 표시 횟수는 별도로 기록한다. 이 한계를 이유로 일부 출력 경로를 보간 대상에서 임의 제외하지 않는다. 메뉴/저장·재실행·모드 전환·일시정지/재개·생성/삭제·방향/상태 전환·장면 변경과 화면비·AA/FSR 조합을 확인한다.

**cpppj 작업 단위 CP-FR-1~4는 모두 완료했다(1390 구현/제품 검증, 1391 배포).** 메뉴·설정 교체, 원본 기준·표시 분리, 전체 출력2배 보간, 통합 검증·배포의 단위별 완료 기준은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 0.9절에 있다. 옛60/120 검사 결과를 새 모드 완료 근거로 세지 않으며 물리 환경의 육안/청취는 [0.3](#user-checks) 사용자 확인이다.

<a id="cpp-modding"></a>

### 0.10 14차 모딩 — CP-MOD-1~5 완료(2026-11-29 사용자 결정)

**CP-MOD-1~5 전체 완료(1396~1429), 후속 DN 계획 동기화1430·MOD 제작 안내/배포1431 완료.** 2026-11-29 결정으로 DN의 [MOD-1~5](LEFT_JOBS.dotnetpj.md#dotnet-modding)를 cpppj에도 적용했다. 이 결정은 D7의 추가 연동 보류와 2026-11-23/28 기록의 cpppj 모딩 제외를 대체한다. 엔진 탑재1301과 WB 계약 E1470/기준 구현 E1471~E1484는 재사용 근거다. 세부 단위(2a~5c)별 완료 기준·체크와 진행 문장은 [상세 계획](docs/exe/cpp-modding-plan-20261129.md)과 [1431 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431) 0.10절에 있다.

| 단위 | 구현 범위 | 완료 근거 |
| --- | --- | --- |
| CP-MOD-1 공통 계약 | WB API v0.1.0·패키지/선언·예제·적합성 입력 채택, CPP 공개 값/입력 대응표와 격리·자원 프로필 `quickjs-runtime-per-mod` | 공개 root10·명령7·사건4와 오류/키/한도 공통 JSON 일치. [1396](docs/exe/cpp-modding-1396-20261129.md) |
| CP-MOD-2 실행 수명 | 기존 v0.18.0 정적 엔진(`ScriptEngine`/`NetstormQuickJs`) 재사용, 모드별 runtime/context·미션별 인스턴스/구독/전용 RNG, 16MiB·JS 스택256KiB·1000ms 한도와 오류 격리 | 수명/격리/한도13/13·엔진14/14. [1397](docs/exe/cpp-modding-1397-20261129.md) |
| CP-MOD-3 로더·shim | 사용자 `Mods/<id>/`의 검증된 정적 ES 모듈만 적재(고정 Acorn8.19.0 AST·경로/심볼릭 링크/재분석 지점 탈출 거절), `console`/`print`→7차 로그, 시간·난수·eval·비동기 차단, 공통 RNG·JS 수학285벡터 | [1398](docs/exe/cpp-modding-1398-20261129.md)·[1399](docs/exe/cpp-modding-1399-20261129.md)·[1400](docs/exe/cpp-modding-1400-20261129.md)·[1401](docs/exe/cpp-modding-1401-20261129.md), 상류 고지 확인 문서 단위1402 |
| CP-MOD-4 게임 API | 실제 Client/Session 조회 사본과 `sessionStart`·`tick`·`commandResult`·`sessionEnd`, 공통7명령→원본39유효칸 입력 FIFO, 일시 정지/모달/채팅/큐 포화 거절·종료/재시작 수명 | WB 관리자·처리기 경계 출력 일치, 모드 꺼짐 상태/논리 화면 원본 기준 대조. [1403](docs/exe/cpp-modding-1403-20261129.md)·[1404](docs/exe/cpp-modding-1404-20261129.md)·[1405](docs/exe/cpp-modding-1405-20261129.md)·[1406](docs/exe/cpp-modding-1406-20261129.md)·[1407](docs/exe/cpp-modding-1407-20261129.md) |
| CP-MOD-5a 관리 | 메인/게임 중 Options의 목록·가져오기·켜기/끄기·교체·삭제, 기본 꺼짐·다음 미션 적용·오류 격리·Reset All | 실제 GUI17회·쓰기 거부 설치1,437파일 불변. [1408](docs/exe/cpp-modding-1408-20261130.md)·[1409](docs/exe/cpp-modding-management-1409-20261130.md)·[1410](docs/exe/cpp-modding-management-1410-20261130.md)·[도구](docs/testing/cpp-mod-management-guide.md) |
| CP-MOD-5b LAN | 구성 해시(1411)·입장 장벽/로비(1412~1413)·게임 TCP 정책/원본 simul·포트(1414~1415)·기존 ID 복구 자료/거래/결선(1416~1420)·실제 TCP 봇 관문(1421~1428: 정상 생산/건설/복구/인수, 로비/게임 네 불일치 거부, 고정 원문/로컬 오류) | [공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)·[1411](docs/exe/cpp-mod-lan-config-1411-20261130.md)·[1414](docs/exe/cpp-mod-lan-runtime-1414-20261130.md)·[1420](docs/exe/cpp-lan-recovery-wiring-1420-20261130.md)·[1423](docs/exe/cpp-mod-tcp-proof-1423-20261130.md)·[1424](docs/exe/cpp-packet-execution-1424-20261130.md)·[1425](docs/exe/cpp-mod-mismatch-lobby-1425-20261130.md)·[1426](docs/exe/cpp-mod-mismatch-recovery-1426-20261130.md)·[1427](docs/exe/cpp-mod-frozen-contract-1427-20261130.md)·[1428](docs/exe/cpp-mod-frozen-recovery-1428-20261130.md) |
| CP-MOD-5c 배포 | 신뢰 실행 자산·Acorn·수학 상류 고지·기계 계약·공통 예제/KO/EN 안내 동봉 | ZIP1429 2,133항목 전수·한글 경로 사본9프로세스 종료0. [1429](docs/exe/cpp-mod-distribution-1429-20261130.md)·[감사](cpppj/mod-distribution-1429.json) |

- **유지할 경계.** 공개 API와 기존 입력 의미만 노출하고 파일/네트워크/OS·quickjs-libc·임의 평가는 노출하지 않는다([4.1](#contracts)). 모드 난수와 게임 난수를 분리한다. 새 ID 중도 참가·물리 LAN·자연 플레이로 검증 범위를 넓히지 않는다(D9·[0.3](#user-checks)).
- **보조 도구 사용법.** [패킷 실행 계수](docs/testing/cpp-packet-execution-guide.md)·[로비 불일치](docs/testing/cpp-mod-mismatch-lobby-guide.md)·[복구 불일치](docs/testing/cpp-mod-mismatch-recovery-guide.md). 1416~1420·1422의 원문 경계와 최초 실패는 각 단위 근거에 있다.

<a id="cpp-mod-post"></a>

**CP-MOD-5 직후 후속(2026-11-30 사용자 요청) — 완료.** CP-POST-MOD-1 DN 모딩 계획 동기화1430([DN MOD-1~5](LEFT_JOBS.dotnetpj.md#dotnet-modding)·[CPP→DN 대응표](docs/dotnet-modding-port-plan-20261130.md), DN 코드/실행 없음)과 CP-POST-MOD-2 MOD 제작자용 [한국어](docs/modding/mod-development.ko.md)/[English](docs/modding/mod-development.en.md) 안내·예제 동봉 ZIP1431(한글 경로 사본 hello 예제 실제 VM/세션·tick 로그·종료0, [근거](docs/exe/cpp-mod-author-guides-1431-20261130.md)·[감사](cpppj/mod-author-guides-1431.json))을 마쳤다.

<a id="edit-first-load"></a>

### 0.11 최초 Edit 목록 이관 로딩창 — CP·DN·EL 공통(2026-12-02 사용자 요청, CP-EDLOAD-1~3 완료1438~1440)

**사용자 요청(2026-12-02 정리 중).** 최초 게임 실행 뒤 메인 메뉴에서 Edit(사용자 정의 캠페인)를 누르면 렉이 오래 걸리고 그 뒤 사용자 정의 캠페인 목록이 나타난다. 사용자는 이 동안 사용자 정의 캠페인 파일을 생성해 저장하는 것으로 보았다. **이 작업 동안 캠페인 진입 때 뜨는 로딩창을 띄운다.** 대상은 cpppj·dotnetpj·elecpj이고 Edit가 없는 webpj는 해당하지 않는다. CP-EDLOAD-1~3은1438~1440에서 완료했다.

- **원인(1438 계측).** 첫 목록 갱신(`UberGump.cpp` `mapCatalog_->Refresh` → `EditorCatalogWorkspace::Enumerate`의 `ImportDisk`, `EditorMapCatalogFiles.cpp`)이 설치 폴더의 loose 맵 파일을 사용자 `CustomMaps`로 복사하고 `Editor` 장부에 기록한다. 빈 사용자 홈에서 첫 Refresh7.39초(이관3.30초·분류/메타 등4.01초), 433파일1,808,534바이트, 재진입 복사0이었다. 로딩창 판정은 현재 source 패턴의 실제 항목 중 장부 Completed가 아닌 항목이 있을 때다(완료 삭제 제외). DN `EditorCatalogWorkspace.cs`·EL `elecpj/main/editor-catalog-workspace.js`도 같은 최초 이관 구조다(EL 배포판 첫 진입 약500개, [E1530](docs/elecpj-editor-list-ui-20261201.md)).
- **로딩창 계약(1439~1440, DN/EL이 따름).** 캠페인 진입의 원문 `cf570` HTML 창·배치(`RawMenuControls::ShowMissionLoading`·`MissionLoadingMessage.cpp`)를 쓰고, 기존 **Loading / Please Wait**의 6개 언어 번역을 재사용해 두 번째 줄 뒤에 ` (0%)`를 붙인다. 원문 `~.`로 Cancel/LeaveBattle 버튼을 생략한다. 이관 전에 창을 한 번 출력하고 실제 파일4개 완료마다(마지막1~3개 포함 100%) 갱신하며, 이관 중 메뉴 입력을 막고 오류 때는 창을 닫은 뒤 기존 오류 처리로 넘긴다. 이관이 필요 없는 두 번째 이후 클릭에는 띄우지 않는다. [공통 계약](docs/exe/cpp-edit-loading-1440-20261202.md)
- **범위 밖.** 목록 내용·순서·50행 창/스크롤과 이관 정책(복사 대상·장부 형식)은 바꾸지 않는다. 사용자가 본 '두 줄' 목록은 원본 Edit 목록의 50행 두 열 배치이며 결함이 아니다(2026-12-02 사용자 확인, E1530 관측과 같음).

- [x] **CP-EDLOAD-1 원인 계측(1438 완료).** 위 측정값·판정 조건을 기록했다. [계측/판정 근거](docs/exe/cpp-edit-loading-1438-20261202.md)
- [x] **CP-EDLOAD-2 로딩창 표시(1439 완료).** 실제 첫 클릭110 Present(초기0%+109갱신)·재진입 표시0·원본/이관/장부/목록 불변·49/49·172/172. [구현/진행률 검증](docs/exe/cpp-edit-loading-1439-20261202.md)
- [x] **CP-EDLOAD-3 검증·계약(1440 완료).** 영어 최초/재진입·재시작·한국어·실제 장부 오류 정리, 전수 이관/장부 바이트·목록 순서·보호 불변과 DN/EL 계약을 기록했다. [최종 확인·공통 계약](docs/exe/cpp-edit-loading-1440-20261202.md)
- **DN/EL 후속.** EL은 공유 메뉴 로딩창 진입점(EL-EDLOAD-0, webpj 동작 불변)과 EL-EDLOAD-1~2를 E1604~E1606에서 마쳤다(실제 배포 503개 목록, [EL-EDLOAD](LEFT_JOBS.webpj.md#el-edit-first-load)). DN은 미션 로딩창(`cf570`) 자체가 아직 이식되지 않아 그 이식이 선행이다([DN-EDLOAD-1~2](LEFT_JOBS.dotnetpj.md#edit-first-load), CP1440 계약은 DN 인계 0.6에 옮김).

<a id="lan-udp-reuse"></a>

### 0.12 LAN 서버 UDP 포트 공유 — CP·DN·EL 공통(2026-12-04 사용자 결정, CP-UDPREUSE-1~2 완료1446~1447)

**사용자 결정(2026-12-04).** cpppj 로컬 서버 `R.exe`의 UDP 소켓도 첫 bind부터 포트를 공유(`SO_REUSEADDR`)하도록 고친다. 원본 10.78을 옮긴 `cpppj/src/root/SocketDevice.cpp`의 열기(74행 부근)는 첫 bind가 실패한 뒤에만 공유를 켠다. 같은 PC에서 R.exe를 먼저 띄운 뒤 Client가 서버 찾기를 하면, 처음부터 공유를 켜는 Client 탐색 소켓(`client/LocalUdpTransport.cpp`)이 R.exe와 같은 `rootServerBroadcastPort`(`MetaConnectionRuntime.cpp` 213행)에 bind하다 Windows 10/11에서 실패한다. 2026-12-04 Winsock 직접 관측(Python 소켓, 창 없음): 서버 무공유 선bind 뒤 Client 공유 bind는 10013(재시도 10048)으로 실패하고, 서버가 처음부터 공유하면 성공하며, Client가 먼저 열면 서버의 실패 뒤 재시도가 성공한다. 2차 목표(Windows 10/11에서 오류 없는 실행)에 따른 원본과의 의도적 차이로 기록한다. elecpj는 E1721에서 같은 정책을 먼저 적용했다([D-EL-6](LEFT_JOBS.webpj.md#el-decisions)).

- [x] **CP-UDPREUSE-1 구현(1446 완료).** `SocketDevice`의 UDP 열기에서 bind 전에 `SO_REUSEADDR`를 켠다. TCP listener·broadcast 설정·오류 보고(`Error`·`Close`)는 원문대로 두고, 바꾼 이유와 원본과의 차이를 한국어 주석(날짜·단위 포함)으로 남긴다. 완료 기준: Release 빌드, 기존 root 소켓 시험 통과, 새 시험으로 "R 방식 UDP 선bind 뒤 Client 방식의 같은 포트 bind 성공"과 TCP 포트 충돌 오류 보존 확인.
- [x] **CP-UDPREUSE-2 실제 검증·문서(1447 완료).** 실제 R 선실행 뒤 Native34/35→36·TCP 로그인33·대기·Client 종료0, 서버 없는 상태에서37의 제품 R 실행→38의 자기 주소 접속→33·Client 종료0, 기존 직접 TCP 대기실 두 참가자/두 종료0을 확인했다. 같은 최종 Client와 수정 전 R 조합은34에서 실패해 음성 대조를 남겼다. 새 검사13/13·보호2,816파일 불변. 원문과의 의도적 차이·CLI 전용 진입/검증 범위와 최종 R.exe/Netstorm.exe 해시는 [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)·0.5에 기록했다. 실제 두 PC의 발견은0.3 사용자 확인으로 유지한다.
- **실제 검증 중 함께 수정한 결선(1447).** strict10.71 compact0Fh가 지연 observer1에서28→72로 늘어나던 오류를 EL E1713과 같은 제한으로 고쳤고, 메타108/109/161·VT50c9f0의 공통 삭제/Pre/Post 누락을 원문 가상표와 대조해 연결했다. 최초 실패·검사 장치 교정·실제 종료 오류와 최종 성공을 모두 [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)에 보존했다. 일반 메뉴는 직접 LAN을 쓰므로 Native 검사는 CLI 전용 진입이며 자연 메뉴 검색 동선 검증으로 세지 않는다.
- **DN/EL 후속.** EL은 E1721에서 같은 정책(LAN 서버 UDP만 첫 bind부터 공유)을 적용했고, CP 수정 뒤 cpppj↔elecpj 교차 접속을 EL-9g2에서 확인한다. DN은 Client 탐색 소켓이 이미 처음부터 공유하고(`Netstorm.Net/LocalUdpTransport.cs`) 서버는 cpppj `R.exe`를 버전 정보(11.01)로 식별해 실행하므로 코드 변경이 없다. DN 배포판에 서버를 넣거나 옮길 때(DN-MP-05) CP-UDPREUSE를 반영한 R.exe·정책을 쓴다. webpj는 LAN이 없어 해당하지 않는다.

<a id="done"></a>

## 1. 완료 묶음과 근거

이미 마감한 구현을 다시 만들지 않는다. 단위별 완료 행·주소·상세 수치는 [1380 정리 전 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380)과 각 근거 문서를 따른다.

| 묶음 | 완료 범위·근거 |
| --- | --- |
| 10.78 비MP·호환 | UI·Edit·미션·수명/파일 구현 마감. [미션 범위](docs/exe/cpp-mission-state-scope-20261106.md)·[M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md) |
| 사용자 데이터·한국어·편집 | 최초 실행1314·한국어 정보1315·갈무리11 1322·아이콘1323·Reset All1325, K1~K5·S1~S4 완료. [최초 실행](docs/exe/cpp-first-run-1314-20261116.md)·[갈무리11](docs/exe/cpp-korean-galmuri-1322-20261117.md)·[읽기 전용 설치/시나리오](docs/exe/cpp-scenario-s4-readonly-home-20261111.md) |
| M8·미션 흐름·검사 | 전환1320·검사 계약1304~1324·AI 진단1326·관문1327 완료. 최신 검사 범위는 [4.2](#baselines), 관문은 [3절](#final-gate) |
| 추가 요구1328~1330·주문1339 | 방향키 카메라·한국어 ESC 메뉴·버전 Copyright와 주문/골렘 포획 교정. [추가 요구](#user-requests-20261123)·[1339](docs/exe/cpp-spell-capture-1339-20261124.md) |
| 일본어1333~1362 | UI·공식43본문·help128주제·최종 관문 완료. 번역표는1393 뒤 한국어·일본어·독일어·프랑스어·스페인어 각579키다. [2절](#lang)·[최종 관문](docs/exe/cpp-japanese-final-gate-1362-20261126.md) |
| LAN1363~1375·1380 | 공통 도움말·옵션/로그인·Fort/수신·시계·인수·배치 저장·생산/건설·기존 ID 복구.1380 최신 제품 재확인/원본 범위 확정. [봇/단위별 근거](docs/testing/cpp-lan-opponent-guide.md)·[1380](docs/exe/cpp-original-lan-scope-1380-20261127.md) |
| 튜토리얼1371~1372 | 공식6미션/40단계 안내·집중22/22·GUI19경로 종료0. [조건](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[구현/화면](docs/exe/cpp-tutorial-objective-display-1372-20261127.md) |
| 로그/최신 ZIP1377~1378 | 표시 상세/Regular 문맥18/18·정상 GUI, ZIP1,480항목/GUI2회 종료0·배포/보호 불변. [1377](docs/exe/cpp-error-context-1377-20261127.md)·[1378](docs/exe/cpp-final-package-1378-20261127.md) |
| 사용자 요청1382~1384 | 정지 커서 에너지·공간 재판정, Tutorial6 가격 변수·메인 메뉴 전용 난이도, 1280 폭/화면비별 FSR. [1382](docs/exe/cpp-stationary-placement-1382-20261128.md)·[1383](docs/game-user-followups-20261128.md)·[1384](docs/resolution-policy-1280-20261128.md) |
| 사용자 요청1386~1387 | 생산 격자 부모 소실 뒤 반납된 Form 번호 재삭제 방지(원본과의 의도적 차이), 스커미시 선택을 기존 Options 아이콘으로 통일. [1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[1387](docs/exe/cpp-skirmish-selection-icon-1387-20261129.md) |
| 배포1388·FSR 자동1389 | 제품1387 ZIP 정적 전수와 한/영 안내 갱신(게임 미실행), 해상도별 FSR 자동 켜짐/꺼짐·저장과 FSR 직접 선택 제거. [1388](docs/exe/cpp-final-package-1388-20261129.md)·[1389](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md) |
| 출력 프레임1390·배포1391 | 기본/향상·완성 화면 2배 보간·옛 설정 정규화(관련439검사), 제품1390 ZIP 압축 해제본 실행 확인. [1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md) |
| 6개 언어1392~1394 | CD/10.78 번역 원천 조사, 독일어 재사용·프랑스어/스페인어 번역(공식129본문·언어별579키), 6개 선택/저장/재실행과 배포1394. [원천·구현·검증](docs/language-expansion-20261129.md) |
| 모딩1396~1431 | CP-MOD-1~5(공통 계약·실행 수명·로더/shim·게임 API·관리/LAN/배포)와 DN 계획1430·제작 안내1431. 최신 ZIP1431(2,136항목). [0.10](#cpp-modding) |
| 사용자 요청1441~1443 | 메인 메뉴 titleMenu 업스케일: 무료 방법 조사(원본639×480·181색·CD와 동일, 8비트 표시 경계)1441, 로컬 Real-ESRGAN 2배1278×960 자산1442, 실제 RGB 표시/가림·캡처·녹화·배포 포함1443(실제8실행 종료0·네 화면비/향상/FSR/원본 대체/팝업 복귀·보호 불변). DN1.440·WB/EL E1603도 같은 자산을 적용했다. [조사](docs/exe/cpp-title-upscale-research-1441-20261202.md)·[자산](docs/exe/cpp-title-upscale-1442-20261202.md)·[구현/검증](docs/exe/cpp-title-upscale-1443-20261202.md) |
| 사용자 요청1438~1440 | 최초 Edit 이관 계측·cf570 로딩창·4파일마다 % 갱신·재시작/한국어/오류 정리·DN/EL 계약. 49/49·172/172·제품GUI4회(정상3·의도 오류1)·보호 불변. [1440](docs/exe/cpp-edit-loading-1440-20261202.md) |
| 사용자 요청1433·1435 | 사제 훈련1·2단계 성공 안내의 공식 완료 키 기록 보완(`Mission.cpp`, 집중41/41·실제GUI3회 종료0·새 프로세스 목록 표시, WB E1505도 반영). 메인 메뉴 titleMenu를 비율 유지·화면 높이·가로 중앙으로 확대(`GifImage`·`RawBackgroundGifControls`·`UberGump`, 관련8/8·네 화면비 실제 종료0·원본 해시 불변, 같은 요청 DN1.415·WB/EL E1541). [1433](docs/exe/cpp-priest-training-progress-1433-20261201.md)·[1435](docs/main-menu-full-height-20261201.md) |
| 사용자 제보1444 | 캠페인3-3 아크 스파이어가 워크샾 파괴 뒤 생긴 Dude(TYPE70)의 정상0×0 발자국을 이웃 중심 조회(`RawSquidNeighbors::ReadObject`)에서 거부하던 복원 오류 수정(하한1→0, 음수·초과·비유한 거부 유지). 실제 Vicious 3조합150초 재현/수정2/2·이웃 자료5/5·재빌드(창 없는 실제 Session/Kernel 검사). WB/EL E1611 반영, DN 미반영([DN-ARC0-1~3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)). [근거](docs/arc-spire-zero-footprint-20261202.md) |
| LAN 후속1446~1447 | UDP 첫 bind 공유·strict compact 지연 복제·메타 그림 공통 삭제 결선. Release·집중13/13·실제 Native 발견/내부 서버 실행 두 Client 종료0·기존 직접 대기실 두 종료0·수정 전 R 음성 대조·보호2,816파일 불변. [1446](docs/exe/cpp-lan-udp-reuse-1446-20261205.md)·[1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md) |
| 선택 기능 | 난이도·스커미시·AA/FSR·출력 프레임 기본/향상·QuickJS 엔진과 모딩 구현 완료. CD10.72는 메뉴까지 확인 후 보류([CD-R1~R4](#cd1072-resume)). [단계별 잔여](#stages) |

<a id="bugs"></a>

### 1.1 알려진 버그

판정34건: 수정10·기반영1·미재현4·해당없음1·D4 정보 필요12·MP 미수정6이다. [NB01~34 현황표](docs/exe/cpp-known-bugs-status-20261111.md)가 근거·재현 조건의 기준이다. NB04/NB29 공식은D5, 새로운 제보는 해당 행을 다시 연다. 사용자 지시로1339에서 NB18의 잘못된 주문1 검사를 실제 운반물0x20으로 교정했고 원본과 같은 주문 보유 골렘 포획/Drop을 확인했다. [1339](docs/exe/cpp-spell-capture-1339-20261124.md) 목록 밖 사용자 제보로1444에서 아크 스파이어0×0 Dude 빔 예외(원본 결함이 아닌 복원 검증 조건 오류)를 고쳤다([1절](#done), DN 미반영 [DN-ARC0-1~3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)).

<a id="lang"></a>

## 2. 언어 지원 — 총6개 언어 구현·검증

### 2.1 일본어 본문 번역(D3) 완료 범위

일본어 UI(509키+보완23키)·공식43본문·도움말128고유 주제/138앵커를1333~1361에 번역하고 최종 관문1362(용어 대조·언어52/채팅6검사·ZIP1,480항목·압축 해제본 실제GUI2회)를 통과했다. 새 본문은 `assets/lang/japanese/d/`(UTF-8 BOM)에 두며 없는 파일은 영어 대체를 유지한다. 단위 기준은 [번역판](docs/exe/cpp-japanese-translation-20261123.md), 묶음 요약은 [1절](#done)이다. 1340~1362 세부 단위 체크와 단위 공통 완료 기준은 [1370 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370) 2절에 있다.

- 남은 것: 사람 문장·라이선스 저작권 줄 검수와 물리 IME([0.3](#user-checks)). 독일어·프랑스어·스페인어는 아래1392~1394 완료 근거를 따르며, webpj·dotnetpj의13차 반영은 각 인계 문서를 따른다.

<a id="language-expansion"></a>

### 2.2 6개 언어 공통 자료 — CP1392~1394·WB E1504 완료, DN 적용 대기(2026-11-29 사용자 결정)

cpppj·webpj·dotnetpj의 지원 목표는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. cpppj가 원천 조사(1392)·공통 자료/제품 연결(1393)·배포(1394)를, webpj가 E1504를 마쳤고 dotnetpj는 [DN-LANG-1~4](LEFT_JOBS.dotnetpj.md#dotnet-language-expansion)가 남았다. AGENTS.md는 수정하지 않는다. [원천·구현·검증](docs/language-expansion-20261129.md)·[조사 JSON](docs/language-source-audit-20261129.json)

- **원천 판정.** `originalCD`(10.72)·`originals`(10.78)의 TAFF 전수와 느슨한 파일·PE 리소스를 실행 없이 조사했다. 독일어는 실제 번역이 있어 현행10.78 대응 문구를 우선 재사용했고, 프랑스어·스페인어의 config/xlat는 게임과 무관한 시험 자료라 재사용을 거부한 뒤 번역했다. 한국어·일본어는 원본 자료가 없어 기존 공통 번역을 유지한다. 언어 선택지나 파일 존재만으로 번역 완료를 판정하지 않는다.
- **공통 자료.** `assets/lang/{german,french,spanish}/`에 언어별 공식43본문(합129)·UI579키·문장 캐시(`phrases.json`)·출처(`provenance.json`)가 있고 용어 교정은 `assets/lang/european-overrides.json`이다. 새 번역은 기계 번역 뒤 주요 용어를 교정한 것이며 사람 문장 교정 완료가 아니다. 번역 서비스 접속은 개발 도구의 `--translate`뿐이고 게임 실행에는 새 외부 접속이 없다. 재생성 명령은 근거 문서를 따른다.
- **세 프로젝트가 지킬 계약.** 기존 언어 번호(영어0/1·프랑스어2·독일어3·스페인어4·일본어5·한국어7)와 기존 설정을 보존한다. 공식 번들이 원본 TAFF의 유럽어 시험/구판 본문보다 우선하고, 누락 파일/키는 영어 대체를 유지하되 영어 대체를 번역 완료로 세지 않는다. 대본의 명령·초기값·진행 조건·치환자·그림·링크는 현행10.78 기준을 보존하며 CD판 대본을 통째로 이식하지 않는다. 11.01 추가 문구(Options·Credits/About·난이도·스커미시·Reset All·출력 모드·튜토리얼 조건 안내39키)도 공통 자료를 쓴다.
- **글꼴.** 독일어·프랑스어·스페인어의 악센트·ß·œ·ñ·¿·¡는 원본 비트맵 글꼴의 모든 사용 슬롯에 그림이 있어 그대로 쓴다. 한국어 갈무리11·일본어 글꼴 정책은 유지하며 CP/DN은 실행 파일 옆 외부 `fonts/`, WB는 제공 WOFF2 또는 WOFF2가 없는 글꼴의 Google Fonts CDN 규칙을 따른다(AGENTS `309ffd034` 뒤에도 2026-12-02 사용자 결정으로 유지). EL은 오프라인 실행을 위해 모든 글꼴을 배포판 `fonts/`에 내장하고 CDN을 쓰지 않는다(2026-12-01 사용자 결정 WB D-EL-4, AGENTS 공통 글꼴 줄도 `309ffd034`에서 같은 내용으로 바뀜).
- **남은 것.** 모국어 문장 교정·물리 입력([0.3](#user-checks))과 DN 적용이다.

### 2.3 cpppj 단위 — CP-LANG-1~5(1392~1394 완료)

CP-LANG-1 CD 번역 현황 조사(1392), CP-LANG-2 재사용 자료 확정·CP-LANG-3 누락 번역·CP-LANG-4 제품 연결(1393), CP-LANG-5 검증·배포·인계(제품1393·배포1394)를 모두 마쳤다. 단위별 완료 기준과 착수 전 공통 계획 원문은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 2.2~2.3절에 있다. [WB-LANG-1~4](LEFT_JOBS.webpj.md#web-language-expansion)는 E1504에서 완료했고 DN의 이식·실행 검증은 DN 인계에서 별도로 완료한다.

<a id="final-gate"></a>

## 3. M8 최종 관문 — 1327 완료

제품1326의 [최종 보고](docs/exe/cpp-m8-final-gate-1327-20261122.md)·[기계 판독 결과](cpppj/m8-final-gate-1327-20261122.json)가 현재 기준이다. Release 종료0·ZIP1,437항목 전수·일반31/데모3 전체진입·3언어Credits/스커미시4경로·QuickJS6/6·아이콘 원본4payload 일치·외부 정적 감사·배포1,437/보호2,808파일 불변을 확인했다. 최신 선정752는751통과·NB08의 옛 경로 기대1실패 뒤 해당1건만 교정해 통과했으며 전체를 반복하지 않았다.

ZIP: `extracted/cpp-m8-1327/NetstormReborn-11.01-cpppj.zip`(205,883,413바이트), SHA-256 `b8d7f37d9b649db46760ae02cea4140e36bc1954d6aa5b166433a85abaeb5a05`.

기존1327 관문은 유지한다. 그 뒤의 배포 확인은 아래 표와 같다. 어느 배포에서도 자연 플레이는 수행하지 않았으며 사용자 직접 확인·CD/선택 보류·전체 솔루션/원본 전체 동일성 미판정은 유지한다. ZIP은 모두 Git 제외 `extracted/` 아래에 있다.

| 단위 | 대상 | ZIP 바이트 / SHA-256 | 확인 범위·근거 |
| --- | --- | --- | --- |
| 1332·1378·1388·1391·1394 | 이전 배포(1,437~1,618항목) | 1332~1391은 [1431 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431) 3절, 1394(제품1393·6개 언어 `cpp-languages-1394-final/`)는 [1433 보관본](LEFT_JOBS.old.md#archive-20261201-through-1433) 3절 | 1327 뒤 소규모 확인·로그 보완 ZIP·정적 전수·출력 프레임·6개 언어 배포. OK 교정 전의 `cpp-languages-1394/` ZIP은 쓰지 않는다. [1332](docs/exe/cpp-followups-gate-1332-20261123.md)·[1378](docs/exe/cpp-final-package-1378-20261127.md)·[1388](docs/exe/cpp-final-package-1388-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)·[1394](docs/language-expansion-20261129.md) |
| 1362 | 일본어 최종 관문 | `cpp-japanese-final-1362/` 206,341,786 / `f11339669585ceb515fc0a5742127944224e6e0e76ff46f092efeebcdba65288`(1,480항목) | 용어 대조·언어/채팅 검사·압축 해제본 실제 GUI2회. [1362](docs/exe/cpp-japanese-final-gate-1362-20261126.md) |
| **1429** | 제품1428·MOD/6개 언어 | `cpp-mod-package-1429/NetstormReborn-11.01-cpppj-final.zip` 207,994,265 / `b04007bbcb9d9d1b3bcfda4bedcba69fcbe71350d8aeb3abf4e4a115cce52cbd`(2,133항목) | 전수 크기/SHA256·한글 경로 사본 MOD/off·관찰/고정 삭제/오류 복구9프로세스 종료0·설치/보호 불변. 최종 비실행3항목 변경 뒤 게임 재실행으로 세지 않는다. [1429](docs/exe/cpp-mod-distribution-1429-20261130.md) |
| **1431(최신)** | 제품1428·MOD 제작 안내/예제 | `cpp-mod-guides-1431/NetstormReborn-11.01-cpppj-final.zip` 208,012,387 / `d5e4d7b85c0d65d13f2940667af3ce298f43850f27ec552362c4008c84aa53cc`(2,136항목) | 전수 크기/SHA256·동봉 안내 링크20·한글 경로 사본 hello 실제 VM/세션·tick 로그/종료0·설치/보호 불변. 기존1429 LAN/off 관문 유지. [1431](docs/exe/cpp-mod-author-guides-1431-20261130.md) |

### 3.1 이전 관문1311 — 제품1310 기준

1311(제품1310)의 결과 표와 ZIP 해시(`extracted/cpp-m8-1310/NetstormReborn-11.01-cpppj.zip`)는 [최종 보고](docs/exe/cpp-m8-final-gate-1310-20261114.md)·[기계 판독 결과](cpppj/m8-final-gate-20261114.json)에, 더 이전 결과는 [1294~1297](docs/exe/cpp-m8-final-gate-1294-20261111.md)에 있다.

<a id="contracts"></a>

## 4. 유지할 계약과 검사 기준선

### 4.1 구현 계약

- 장기 Client의 Pool/TYPE/SP/HP/Canon/Chunks·목록·Player/시계/단일 난수를 공유한다. 임시 World/Player·가짜 ACK·빈 성공 callback으로 활성 호출자를 대신하지 않는다.
- weak 대여→실제 Runtime pin→함수 사본→호출을 유지한다. 본체를 backing보다 먼저 반납하며 메뉴/Session/Host 정리 뒤 장치를 끊는다. NoWorld 허용은 메타 TYPE108/109/161뿐이다. 나머지 도달 불가 경계의 명시 오류를 유지한다.
- LAN/R은 현재 TCP/UDP·등록표·Config/주소/시계 소유자를 유지한다. 3BYTE/47BYTE 존은 compact 호환 범위다. 폐기7f/80·온라인 검증·PIRATE quota·원문에 없는 관리 포트를 복구하지 않는다. IPX/SPX는 명시 미지원이다.
- 스커미시는 생성 동안만 MP 시작 규칙을 적용하고 예외에도 모드를 복원한다. 5명 이상은100개 섬 기록 제한 때문에 군도 밀도5~8%를 쓴다. 일반 미션에는 적용하지 않는다.
- QuickJS 상류 파일·provenance·`-text`와 엔진 헤더를 감추는 ScriptEngine 경계를 보존한다. [D7/CP-MOD-1~5](#cpp-modding)의 공통 모드 API만 추가하며 quickjs-libc·파일/네트워크/OS 기능·임의 진단 평가/미션 대본 확장은 노출하지 않는다. 메모리 한도는 할당자 callback 예산이고 게임 난수/논리와 모드 실행을 분리한다.
- 세부 가상표/필드/호출 순서 계약은 [1310 보관본4.1](LEFT_JOBS.old.md#archive-20261114-through-1310)과 [M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md)을 따른다.

<a id="baselines"></a>

### 4.2 알려진 실패와 기준선 — 최신 전수 통과로 바꾸지 않는다

| 대상 | 마지막 확인 기준 |
| --- | --- |
| mission_entry(1320) | **전체119/119 통과**(1316 Template owner 교정115건 + 1320 flush·종료 수신/호출 수명4건). [근거](docs/exe/cpp-mission-transition-1320-20261117.md). |
| pop_context(1321) | **선정325: 324통과·1실패 → 일반 Sprite `0050cc08` 지원 기대값 교정 후 통과.** fixture988파일 불변. 전체1175건/옛 실패24건 재집계는 아니다. [근거](docs/exe/cpp-pop-test-baseline-1321-20261117.md). |
| world_generation(1319) | **제네레이터1/1·SharedKernel4/4 통과**(그림자 대상색 인자·외부 Client 프로세스 정리 가정 교정). AiCarrierActions 옛 실패는 제외 범위. 전체 통과로 확대하지 않는다. [근거](docs/exe/cpp-world-test-contracts-1319-20261117.md). |
| guide_fort_request(1324) | 선정89: 최초87통과·2실패 → 표본 복사/State6 오류 문자열 계약 반영 뒤 89/89(1327 재확인). |
| file_directory(1318) | **전체18/18 통과**(실제 존재조회37칸 소비 반영). [근거](docs/exe/cpp-startup-name-test-1318-20261117.md). |
| menu_session·main_popup·file(1324·1331) | 최초 menu4·file5 실패 → 교정 후 최신 menu194/194·popup79/79·file390 중389(NB08 1실패 → 교정 후 통과, 1327). 과거 전체 실패수와 구별한다. 1331 메뉴 확장256 중254통과·포획 안내2예외 → 검사 장치 교정 후 관련3/3 통과(전체 재실행 아님). [1331](docs/exe/cpp-carrier-notice-tests-1331-20261123.md). |
| 실제 미션 하네스 | 옛 AGENTS 해시 때문에 passed:false 기록이 있다. 실행/종료 결과와 보호 해시를 따로 확인한다. |

변경 전과 같은 실패인지 실제 기준선으로 비교한다. 과거 세부 로그·수치는 보관본4.2에 있다.

<a id="rules-verify"></a>

## 5. 검증 제외·남은 한계

- **실행 범위.** HJOW-Athlon은 AGENTS.md의 게임 실행 확인 예외 호스트다. 1389~1444는 메뉴·도움말·미션 진입·영상, 압축 해제본 GUI, 모드 관리 실제 GUI(1410), 로컬 TCP 봇 실행(1414~1428), 사제 훈련 완료 기록 GUI(1433), 메뉴 타이틀 네 화면비 실제 실행(1435·1443)과 최초 Edit 로딩창 제품 GUI(1439~1440)를 확인했고 자연 플레이는 수행하지 않았다. 1444는 창 없는 실제 Session/Kernel 검사만 했다. ZIP1388은 정적 검증만 했으며 실제 실행 미검증을 유지한다. 과거 허용을 근거로 자연 완주 등 검증 범위를 넓히지 않는다.
- **1447 실행 범위.** 실제 Native 검색/메타 연결2경로·수정 전 R 음성 대조1경로·기존 직접 대기실2참가자를 확인했다. Native19 진입은 CLI 전용 검사이며 성공/ACK 주입은 없다. R은 자기 PID만 강제 정리했고 정상 종료로 세지 않는다. 실제 두 PC의 발견·물리 LAN은0.3 사용자 확인이다.
- 사제 포획/희생·특정 적 공격·시나리오 승리·전체 자연 완주·사용자 직접 확인 검사는 건너뛴다. 2026-12-02 새 goal의 단순 미션 진입/대기/생산/건설 검사는 허용되며, 사용자 직접 확인 항목은 제외한다.
- 예외(2026-11-21 사용자 요청, 1312 방식): **캠페인1-1~1-5·스커미시에 한해서** 테스트 전용 자동 플레이(`--test-*`, [AI 사용 안내](docs/testing/cpp-autoplay-test-guide.md))로 아군 AI가 캠페인/스커미시를 진행·승리하는지 확인하는 실행은 허용된다. 이는 사람 플레이·원본 동일성 검증을 대신하지 않으며 결과는 "테스트 자동 플레이"로 구분해 기록한다.
- 2026-11-26 사용자 goal로 TCP/IP 로컬 상대 봇 개발과 MP 실행 검증을 재개해 1364~1380에서 마쳤다(D9로 범위 확정). 기존 디컴파일을 기준으로 구현하며 실제 LAN·물리 환경의 사용자 확인은 유지한다. 옛 MP 단위/통신 실행 제외는 이 범위에 적용하지 않는다. 공중3종(훨리기그·맨오워·더스트 데빌) 전용 생성/생산/행동 관측도 실행 제외다.
- 스펠 도움말 그림·연녹색 직사각형 추가 분석은 보류다. 물리 입력/캡처는 이전 환경에서 반복 timeout이었으므로 환경 변화 전 재시도하지 않는다.
- 일반 Battle/자연 완주 잔여를 임의 demo=1·상태 주입·전략/승리 단언 약화로 우회하지 않는다. TEST02 자동 공략 지원은 별도 요청 전 하지 않는다.
- 설정/경로의 EncodeOriginalText와 화면용 EncodeDisplayText/DecodeDisplayText를 구별한다. [부호화 경계](docs/exe/cpp-font-face-encoding-20261103.md)를 따른다.
- 원문32비트 ABI·미작성값·x87 전 입력·물리 I/O 장애·ARM 실기·전체 화면/청취는 검증 한계다. 활성 호출자 미연결을 이 한계로 숨기지 않는다. 약200자를 넘는 설치 경로에는 원문256BYTE 경로 작성기 한계가 있다.

<a id="rules-ops"></a>

## 6. 착수·검증·커밋 규칙

1. AGENTS.md·이 문서와 git status/log를 확인한다(AGENTS 2026-12-01: cpppj·공통은 이 문서, dotnetpj는 LEFT_JOBS.dotnetpj.md, webpj·elecpj는 LEFT_JOBS.webpj.md). 공통 요구를 건드리면 해당 인계도 읽는다. 마지막 디컴파일 호스트가 다르거나 결과 폴더 `extracted/refined/`가 없으면([D10](#decisions) 같은 새 체크아웃) cpppj/원문 분석 전에 `tools/ghidra/refine_all.ps1`, 필요 시 `refine_root_server.ps1`을 다시 수행하고 호스트를 기록한다.
2. 단위마다 현행 상태/다음 번호·근거·인계를 갱신하고 **자기 파일만** `YYYYMMDD-NN CP 요약`+Co-Authored-By로 로컬 커밋한다. 실패해도 작업은 계속한다. DN/WB/EL 파일·stage와 저장소/전역 설정을 건드리지 않고 **push하지 않는다**.
3. HJOW-Athlon은 VS18/MSBuild18, HJOW-X3D는 VS17/v143이다. 아래4병렬 명령의 실제 종료0을 확인한다. **빌드 중 제품 소스를 수정하지 않는다.** 큰 헤더 변경은 긴 재컴파일을 일으킨다.
4. 최초 실패/교정 원시·기대값을 보존한다. 관련 집중 검사 뒤 다음 단위로 가며 전체 검사/ZIP은 관문에서만 반복한다. 준비본·정적 대조·컴파일·단위 실행·GUI·실물 검증을 구별한다.
5. AGENTS.md·originals/originalCD 기존 파일·기존 fixture·README.md **개요**를 보호한다. 실행 전후 해시/허용 설정 복원·내가 시작한 프로세스만 종료를 유지한다. 현재 HJOW-Athlon은 게임/별도 창 실행 확인의 호스트 예외다.
6. 제품은 Netstorm.exe·11.01·Patch Credits(HJOW/AI/카피라이트)를 유지한다. 무인자 GUI/--help/--run/분석 CLI/--quickjs-selftest, EXE 옆 game/netstorm.tarc 우선·원본 자동 탐색 금지, 배포 스크립트의 무인자 경로 입력/빈 값 취소·에셋/글꼴/라이선스 동봉을 보존한다.
7. 외부 접속은 [정책](docs/exe/cpp-external-services-20261101.md)·[목록](cpppj/external-endpoints-20261101.json)에 기록하며 폐기 클라이언트 검증은 비활성화한다.
8. 응답·새 주석은 한국어, 새 코드/문서는 UTF-8이다. 네임스페이스·상수·함수·구조체·클래스·멤버·반복문 주석, AGENTS 번역명·외부 fonts 규칙을 따른다. **LEFT_JOBS.md 작업 트리는 CRLF**로 저장한다(전역 `core.autocrlf=true`라 저장소 blob은 CP1444 `7f35da31d`부터 LF이고, 혼합 blob인 LEFT_JOBS.old.md는 보관본 바이트가 그대로 저장된다). 원시/fixture/`-text` 소스의 기존 바이트·혼합 줄바꿈은 국소 수정으로 보존한다. 코드 줄 중간의 `//`가 뒤 코드를 삼키지 않게 한다.
9. 현행 지시가 옛 보고서의 "다음"보다 우선한다. **현재 cpppj 필수 구현·AI 검증 잔여는 없다(CP-UDPREUSE-1~2 완료1446~1447)**(CP-MOD-1~5·후속1430~1431, CP-EDLOAD-1~3([0.11](#edit-first-load))1438~1440, 타이틀 업스케일1441~1443, 제보 수정1444 완료). 요구 등록 문서 작업을 구현 재개나 게임 실행 허용으로 세지 않는다. D9는 원본 범위 유지로 확정됐고 CD 실행 복원(D1, [CD-R1~R4](#cd1072-resume))·D8은 보류다. DN/WB/EL 후속은 각 인계의 미완료 작업으로 유지하고 해당 프로젝트 재개 지시에 따른다.
10. **LEFT_JOBS 정리 요청 시**(AGENTS.md `1fc63cb1a`): 정리 직전 원문 전체를 [LEFT_JOBS.old.md](LEFT_JOBS.old.md) 끝에 앵커·SHA-256과 함께 보관한 뒤 만료·상세 불필요 내용은 요약만 남기고, 완료됐는데 미표시인 항목을 점검하며, 너무 큰 작업 단위는 완료 기준이 있는 세부 단위로 나눈다.
11. **공통 복원 결함 수정**(예: 1444)은 같은 대응 파일을 가진 DN(`dotnetpj/PORT_MAP.tsv`)·WB/EL(`webpj/PORT_MAP.tsv`·`elecpj/PORT_MAP.tsv`)의 반영 여부를 커밋 전에 확인하고, 미반영이면 해당 인계에 완료 기준이 있는 `[ ]` 항목으로 등록한다. 2026-12-03 정리1445에서 CP1444의 DN 미반영이 인계에 없던 것을 찾아 추가한 규칙이다.

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
```

<a id="refs"></a>

## 7. 근거·보관

**2026-12-03 정리(문서 정리1445, 12차).** [1444 전문](LEFT_JOBS.old.md#archive-20261203-through-1444)을 보관했다. ① 0.1의 CP1442~1443 완료 문단·현재 작업 행의 단위별 검사 수치, 0.11 CP-EDLOAD [x] 세 항목의 원 요구 설명과 측정 전 원인 후보, 1절 1441 조사 행, 7절의 1437 정리 기록을 요약·이관했다. ② 사용자 요청으로 CP1444 아크 스파이어 수정의 세 판본 반영을 대조해 **DN 미반영**(코드 발자국 하한1·PORT_MAP base 수정 이전)을 확인하고 DN 인계에 [DN-ARC0-1~3](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)로 등록했으며 같은 누락을 막는 6절 11번을 더했다. 현재 작업 행의 낡은 'DN/WB/EL 타이틀 적용 진행 중'·'다음 번호1444'와 0.9·DN·WB·EL 행을 각 인계 정리 결과(DN 1.564 뒤 일시 정지·H-1f3a a1~a5 분할·DN-ARC0-1~3 신설·PORT_MAP base 재대조470행/171파일, WB/EL E1662 뒤 일시 정지·EL-9a2/9a3 등 하위 [x]4·port-map 판정 필요0행)로 고쳤다. 사용자 커밋 `e1f4d1ba5`의 `original1037/` 제거 영향을 0.5 보호 행에, WB 정리가 찾은 작업 트리의 Git 제외 산출물 부재(디컴파일 `extracted/refined/`·Release EXE·ZIP 포함)를 D10·0.5·6절 1번에 적었다. ③ cpppj의 남은 `[ ]`는 보류 D1(CD-R1~R4, 이미 분할)·D8·사용자 확인뿐이라 새 분할은 없다. 저장소 blob 줄바꿈이 CP1444 커밋부터 LF여서 6절 8번을 고쳤다. **정리 직후 사용자 결정(2026-12-03):** D10은 옛 위치에서 없는 파일만 복사해 해결했고, DN은 DN-ARC0-1~2를 재개 첫 단위로 확정(CP1441~1443 대응 PORT_MAP 행 base도 DN-ARC0-2에서 함께 갱신, H-1f3a a1~a5 분할·순서 확정), WB/EL은 EL-9a2·9a3 [x]·EL-8b4d·8b3b2 유지와 E1664 정기 회복을 확정했으며, `elecpj/README.md` 현재 단계 줄을 E1662 기준으로 고쳤다.

**보관본(최신순).** 모두 정리 직전 문서 전체를 원문 바이트로 보존했으며 기존 보관본은 수정하지 않았다.

- [1444 정리 전 보관본](LEFT_JOBS.old.md#archive-20261203-through-1444): 0.1의 CP1442~1443 완료 문단과 현재 작업 행의 단위별 검사 수치, 0.1 AGENTS 변경 문단 원문, 0.11 CP-EDLOAD [x] 세 항목의 원 요구 설명·측정 전 원인 후보, 1절 1441 조사 행, 7절의 1437 정리 기록.
- [1436 정리 전 보관본](LEFT_JOBS.old.md#archive-20261202-through-1436): 0.1 AGENTS 변경 문단의 커밋별 서술, WB·EL·DN 행의 E1541·1.415 기준 서술, 0.9의 DN 중지 문장, 7절의 1436 정리 기록.
- [1435 정리 전 보관본](LEFT_JOBS.old.md#archive-20261202-through-1435): 0절 머리의 CP1435 완료 문단, 0.1 AGENTS 변경 문단 원문과 WB·EL·DN 행의 옛 서술, 0.5 제품1433 행(EXE SHA-256), 0.8 elecpj 미적용 행, 7절의 1434 정리 기록.
- [1433 정리 전 보관본](LEFT_JOBS.old.md#archive-20261201-through-1433): 머리·0.1 현재 위치의 1396~1433 경과, 0.1의 '완료한 사용자 요청1382~1389'·'튜토리얼 안내' 행과 옛 'DN/WB 후속' 한 칸 서술, CP-MOD-5 직후 후속 절의 [x] 두 항목 원문, 1절 요청/배포 행(1382~1394)의 검사 수치, 3절 ZIP1394 행(경로·바이트·SHA-256), 7절의 1432 정리 기록.
- [1431 정리 전 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431): 머리·0.1의 1396~1431 단위별 경과 문장, 0.10의 CP-MOD-1~5 세부 체크(2a~5c)와 "구현 재개 시" 진행 문단, 3절 이전 배포 ZIP 행(1332·1378·1388·1391), 7절의 1395 정리 기록.
- [1394 정리 전 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394): 0.1의 1382~1394 요청별 행·이전 FSR/배포 goal 완료 항목, 0.5 ZIP 행과 3절의 ZIP 경과 문장, 0.9 CP-FR-1~4·2.2 착수 전 공통 계획·2.3 CP-LANG-1~5의 완료 기준, 5절·6절 9번의 진행 문장, 7절의 모딩 요구 반영·1385 정리 기록.
- [1384 정리 전 보관본](LEFT_JOBS.old.md#archive-20261129-through-1384): 0.1의 1382~1384 단위 문단·중지 인계 문단, 0.3 MP·LAN 행의 단위별 경과, 0.5 ZIP 행과 3절의 ZIP1376 해시, 0.7 webpj 행 세부, 7절의 1381·2026-11-26 정리 기록.
- [1380 정리 전 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380): 1371~1380의 중복 경과·완료 세부(TUT-1~5 세부 완료 기준 포함)와 D9 응답 대기 기록. 당시 정리 근거는 [1381 문서](docs/handoff-cleanup-1381-20261127.md).
- [1370 정리 전 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370): 1340~1370 단위별 완료 행(일본어·LAN), 2절 일본어 세부 단위 체크와 단위 공통 완료 기준.
- [1339 정리 전 보관본](LEFT_JOBS.old.md#archive-20261124-through-1339): 1328~1339 단위별 경과, 추가 요구 세 항목의 원 설명.
- [2차 정리 전 보관본](LEFT_JOBS.old.md#archive-20261123-second-through-1327): 0.7의 WB E1288 점검 세부, 1절 검사 교정 단위별 행.
- [1327 전체 보관본](LEFT_JOBS.old.md#archive-20261123-through-1327): 1314~1327 단위별 상태, 0.6~0.8 완료 세부, 3.1 이전 관문1311 표.
- [1310 전체 보관본](LEFT_JOBS.old.md#archive-20261114-through-1310): 1302~1310 경과·끝난 작업 상세·AGENTS 변경 이력표.

주요 기준: [SOURCE_MAP](cpppj/SOURCE_MAP.md)·[디컴파일 신뢰도](docs/exe/decompile-reliability.md)·[제품](docs/exe/cpp-product-1101-20261101.md)·[미션 대응](docs/gameplay/demo-campaign-map.md)·[MCP/session dump](docs/exe/cpp-session-state-dump-20261109.md). DN/WB 요청·상태는 각 인계 문서를 따른다. AGENTS.md는 수정하지 않으며 현행1~15차·DN4~16차·WB/EL4~15차 범위는 각 프로젝트에서 유지한다.
