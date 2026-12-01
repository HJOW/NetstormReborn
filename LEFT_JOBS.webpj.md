# LEFT_JOBS.webpj — 현행 상태와 남은 작업

현재 진행 상황, 남은 단계와 유효한 결정을 기록한다. 단위별 구현과 검증은 `docs/webpj-*.md` 및 [PORT_MAP.tsv](webpj/PORT_MAP.tsv), 지난 인계 원문은 보관 문서 끝의 최신 [2026-11-30 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4)·[E1504 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504)·[E1488 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488)과 보관 문서 머리의 [E1339 정리 전 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261126-through-wb04-e1339)부터 이어지는 날짜별 보관본을 참조한다. 공통 사항과 cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)를 따른다.

**읽는 순서:** 0.1(현재 값·다음 작업) → 0.2(단계 진행판) → 3.1(단계별 항목) → 0.5(단위 착수·종료 절차) → 필요할 때 나머지 절. 진행 요약을 요청받으면 0.1의 **실행·플레이**와 **원본과의 동일성** 두 항목으로 답한다(AGENTS.md).

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-01 사용자 플레이 결과 반영, 마지막 완료 단위 WB04-E1505·사제 훈련 완료 기록 보완)

- **실행·플레이**
  - **화면:** 브라우저 ‘클릭하여 시작’(첫 적재 뒤 최소 6초, E1308), 시작 title 그림, 메인 메뉴·캠페인/데모 목록·도움말·옵션·Credits와 개발용 지형 미리보기가 동작한다. 옵션에는 Reset All 게임 안 확인 창, 영어/한국어/일본어/독일어/프랑스어/스페인어 선택(E1504), 프레임 출력 기본·향상(잠김)(E1503), 모드 관리(E1483), 설정·진행 JSON 복사/불러오기(E1487)가 있다.
  - **스커미시 메뉴(E1489):** Campaign의 Skirmish 바로 위 구분선을 원본 `offical5sep` 파일로 복원했고, AI 수·개별 난이도·동맹·금지 유닛은 Options와 같은 선택 아이콘을 쓴다. [변경·검증](docs/webpj-skirmish-selection-icons-20261129.md)
  - **미션:** 캠페인 목록 31개(Early Missions 6·세 캠페인 묶음 16·Priest Training 9)와 데모 3개가 시작되고, 장시간 진행과 임의 조작(몽키) 시험에서 오류·먹통이 없다. Campaign ▸ Skirmish는 무작위 섬·간헐천 월드에서 AI와 진행되며 AI 생산·공격으로 사제가 죽으면 패배 안내까지 이어진다(E1262, 약 18분 관찰). Tutorial2는 시작부터 완료 창·Tutorial3 시작까지 자연 진행으로 확인했고, 승패 안내 뒤 흐름(Continue·Replay Mission·Leave/Next Mission·진행 저장)도 확인했다. 미션 프레임은 다리 붕괴 검사·전투 자원·제단 결과 알림·주변음/공유 바람·장면 음악·미니맵 갱신을 원본 주 루프 순서로 돈다(E1230~E1234·E1266). 공식 Tutorial1~6은 다음 단계 조건을 우측 하단에 표시하고([0.8절](#tutorial-objective-port)), 스커미시는 Outpost 허용·금지와 실제 건설까지 연결했다(E1447~E1448).
  - **조작:** 사제 선택·이동, 가장자리·Alt·가운데 버튼 스크롤, 미니맵 클릭·끌기, 생산 격자 클릭·단축키(D 포함)·조각 회전(C·회전 방향 옵션)·다리 배치, 사제·워크샾·제단·신전·배터리·제네레이터·운반체 우클릭 메뉴(회수·기도·Cast/Drop·Carrying/Drop·폭탄 Detonate!), 객체 명령(Detonate·Meltdown·신전 명령), 주문 시전과 주문 보유 골렘의 적 사제 포획·Drop(E1318~E1319), 화면 위치 키(F4/H·F5·TAB·U·Shift+숫자 저장/숫자 복귀)와 방향키 카메라 이동(32픽셀, 조각을 든 ←/→는 회전, E1291), 미니맵·스톰 파워 표시(원본처럼 About, E1324)·생산 창·채팅 도우미 단추의 우클릭 빠른 도움말이 동작한다.
  - **게임 메뉴:** ESC 또는 화면 우측 상단 버튼(웹 전용)으로 Game·View·Options·Players·About 메뉴막대를 열고(열 때 원본처럼 SP 검산 회전, E1327), Leave/Restart Mission(ABORT 확인 창), F1·F2·F6·F7·F8·F9·Shift-F3·T, Pause(Shift-F9·Pause 키·메뉴), Shift-F7 화면 GIF 저장, Players 메뉴의 송금(Send X 숫자 입력 창 포함, 수신 안내 E1326)·동맹이 실행된다. ESC는 열린 Tell 창(브리핑·로딩 제외)을 원본처럼 닫는다(E1264). 버전 창의 11.01 패치·`Copyright 2026 HJOW` 줄(E1289)과 한국어 메뉴 전수 점검(E1290)을 마쳤다. 브리핑·완료 창의 Review Knowledge·GetTechnology 단추와 Priest Training 7의 Training Menu(원본 오타 별칭, E1245)도 동작한다.
  - **HUD 틀·채팅 창:** 실제 Uber 루트가 좌측 사이드바(SP·생산 덱)·하단 미니맵 칸·구분선을 원본 위치로 도킹하고 지도 영역이 `{85,0,W,H}`다(4:3·16:9·16:10·창 크기 변경 확인; E1488부터 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 표시만 확대). F3 채팅 창의 로그·입력줄·제출(로컬 서버 경유 `You> 본문`)·점 명령·Tab 이름 완성(동맹 AI)·붙여넣기/복사/잘라내기·도우미 메뉴·Edit Back/Front Format 창이 동작하고(E1169~E1179) 로그는 원본처럼 앱 수명 동안 유지된다(E1320).
  - **사용자 플레이 완주:** 캠페인1-1~1-6은 사용자가 실제로 플레이해 완주했다(2026-11-29, 적 사제 모두 희생·미션 완료 메시지 확인). 자동 검사에서 미승리였던1-3/1-4(E1502)와 자동 허용 밖의1-6도 이것으로 닫았다. 2026-12-01 추가 보고로 캠페인1-3~1-6·2-1~2-3을 직접 완주했고 캠페인 진행에 문제가 없었음을 반영했다. [사용자 플레이 결과](docs/webpj-manual-play-results-20261201.md)
  - **사제 훈련(Priest Training):** 마지막 ‘비밀’을 제외한 8개 스테이지는 사용자 직접 완주를 확인했다(2026-12-01 보고). 1·2단계 클리어 표시 제보는 E1505에서 성공 안내의 공식 완료 키 기록을 보완했다. 첫 단계의 기록 누락을 재현했고 두 번째 단계의 기존 76 대본 성공 기록은 정상임을 확인했다. 영어·한국어의 실제 판정·Tell·목록 체크·새로고침 유지는 Chromium5/5로 검증했다([수정·검증](docs/webpj-priest-training-progress-20261201.md)).
  - **미완성·범위 밖:** 캠페인2의 나머지·캠페인3·사제 훈련 마지막 ‘비밀’과 튜토리얼 후반의 목표 수행·자연 완주는 사용자 직접 확인으로 남았다(3.1절 M4). 지식 NSInfo 패널·Players 하위의 Ignore chat·Whisper To·정보 보기·의식 보상 선택 UI·인트로 영상은 웹 범위 밖이다(E1167·E1171·E1180·E1202).
- **원본과의 동일성**
  - **M1 메뉴:** 영어 4:3 메뉴 8장면은 cpppj 오라클과 알려진 차이 영역(Campaign 창 크기·Options 팝업 위치) 밖에서 픽셀 차이 0이고 구름 배경도 같다(Kencloud 캐시, E1298).
  - **L2 시작 상태(E1283 닫음):** 검사 전용 고정 시각 모드(`?fixed=25`)에서 Tutorial1 Load/Start의 Game 난수열(90프레임 6,851회)·논리 화면·Session 덤프가 cpppj 기준선 오라클과 같다. 4:3·16:9(1366×768)·16:10(1280×800, E1322)의 90프레임 화면 0픽셀(16:9는 E1488부터 논리 1280×720이며 새 CP1384 오라클과 90프레임 0픽셀·90/130프레임 덤프 허용 행 밖 0), 90·130프레임 덤프는 환경 의존인 `sp 1`·`player:*` 행만 다르다. 한국어(E1323)는 상태가 같고 첫 안내 창 밖 0픽셀이며 창 안 차이는 웹 독립 번역·글꼴 차이로 분리 확인했다([근거](docs/webpj-korean-m2-20261124.md)). 31개 미션의 시작 5·30·120프레임 덤프도 모두 같다(E1313).
  - **L3 입력 진행:** cpp `--ui-script` 입력 단계표를 그대로 적용해 Tutorial1(4,200프레임)·Tutorial2(5,400프레임)·Tutorial3(Capture The Priest, 6,200프레임)의 시작~'Mission Accomplished!' 완료 창·다음 미션 해제와 Tutorial4 단계 E1 `'Sacrificing Priests, Part 1'` 안내 창 진입(7,240프레임, E1335)·Tutorial5 단계 B 안내(1,000프레임, E1340)·ESC 메뉴 여닫기(360프레임, E1327)까지 체크포인트 화면 0픽셀·덤프 일치다. 단계별 근거와 이 대조로 고친 결함 목록(E1301~E1333)은 [E1380 보관본 0.1 진행 요약](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) L3 행·[2026-11-30 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4) 0.1절과 3.1절 4D-4b에 있다. E1336 마나 그림 보충 뒤 Tutorial4 `a220`의 생산 하위 메뉴 영역은 기준선 오라클과 8,656픽셀 달라 E1337부터 사유·영역·픽셀 수를 명시한 알려진 차이로 검사하며(영역 밖 0픽셀), E1336 이전의 0픽셀 결과를 그 뒤로 넓혀 읽지 않는다.
  - **L3 캠페인(16/16):** E1350~E1365에서 모든 미션의 브리핑·시작·대기1200프레임을 미션마다 화면3곳0픽셀·덤프3곳 허용 밖0으로 대조했다. 허용 미션의 실제 목표 수행·승리는 별도 단위다.
  - **부품:** 월드·UI 부품은 원본 10.78 x86 fixture 또는 독립 계산으로 대조했다(원본 공통 메뉴 788행·Factory 메뉴 39행·Uber 루트 160행·장면 음악 3,113행, 채팅 입력줄 대상 720행(E1265), 파편·건물 캡처 4,474행(E1275~E1276)·골렘/받침 264행(E1312), 실제 Session의 EvilRay·Burning·섬 투하(E1314~E1316) 등). 대응표 1,007단위 중 732행은 Tutorial1 실행에서 웹 모듈의 함수가 모두 실행된 `session`이다(E1283). 좌측 HUD 하단 85×82픽셀은 원본 스크린샷과 일치한다.
  - **한국어 글자:** 갈무리11 12px 격자로 그리되 제목 배율·굵기(사용자 결정으로 보통체)·한글 기준선을 cpppj와 다르게 둔다([0.7절](#korean-font-change)).
  - **미검증:** 세 캠페인 묶음의 목표 수행 L3·L4b 소리(16개 진입/대기는 완료, 1-1·1-2·1-5의 실제 아군 AI 승리는 오라클 대조가 아닌 자연 진행 확인). 캠페인1-1~1-6·2-1~2-3과 사제 훈련의 마지막 ‘비밀’을 제외한 자연 완주는 사용자 확인 결과이며, L3·L4b 동일성 대조를 완료한 것으로 세지 않는다. Tutorial4 E1~I1·Tutorial5 D 이후·Tutorial6 E 이후의 특정 적 공격·포획·희생·승리는 사용자 지시로 건너뛰고 사용자가 직접 확인한다. Tutorial6 A~D 생산·건설·납품은 E1343~E1346 완료다.
- **기준 값(2026-11-30 정리 재확인)**
  - **마지막 완료 단위:** E1505(사제 훈련 성공 기록 보완, [검증](docs/webpj-priest-training-progress-20261201.md)). 직전은 E1504(독일어·프랑스어·스페인어를 더해 6개 언어, [웹 결과](docs/webpj-six-languages-20261129.md)·[공통 원천](docs/language-expansion-20261129.md)). 그 전은 E1503 출력 프레임 기본/향상 잠금([0.9절](#web-output-frame-quality))이고 E1489~E1502는 아래 완료 이력 요약 표를 따른다. E1500·E1501(patient·sweep·rush 조건 관찰)은 사용자 지시로 중단해 단위 문서 없이 Git 제외 로그 `webpj/extracted/webpj-e1500-*`·`webpj-e1501-rush-probe.log`만 남겼다.
  - **최신 cpppj:** 제품1433·배포 ZIP1431(제품1428, 이번 완료 기록 수정 미포함)이다(CP-MOD-1~5 1396~1429, DN 모딩 계획1430, MOD 제작 안내·예제1431). 단위별 웹 반영은 3.4절에 있고, **CP1390 표시 2행과 CP1405~1428 모드/LAN/진단 18행, 모두 20행의 대응표 판정 기록이 남았다(정리 때 예비 판정은 모두 ①, [3.6](#cpp-delta), 다음 작업 1).** 웹 이식 기준선 `225553df`(제품 1313)와 고정 오라클은 자동 교체하지 않으며, 16:9 1280 확인용 CP1384 오라클(`3f12a2bd4`)만 E1488에서 따로 추가했다.
  - **운영 번들·자료:** `www/dist/netstorm.bundle.js` 5,883,891바이트(E1505; 크기 관문 9,900,000바이트), 공개 자산 매니페스트 509파일(E1504), fixture manifest 1,337항목(실측, E1488 이후 같음).
  - **작업 지시(2026-12-01 최신):** 일반 복원 목표는 사용자 요청으로 일시정지 상태다. 1-3/1-4는 테스트 전용 지원 조건(아군100만SP·어려움/가속, 적 쉬움/감속)의 각60,000프레임에서도 미승리였고 이후 사용자가 실제 플레이로1-1~1-6 완주를 확인했으므로(2026-11-29) 자동 재시도하지 않는다. 사용자 후속 지시로 사제 훈련 완료 기록만 webpj E1505·cpppj1433에서 수정·검증했다. dotnetpj는 다른 세션에서 진행 중이므로 이번 작업에서 수정하지 않았다. 일반 복원·자동 플레이의 재개 대기는 유지한다. 2026-12-01 새 결과는 M4에 반영하고, 그 밖의 외부 확인·버그 자료는 기존 “새 결과 없음 — 미완료 유지” 결정과 일반 복원 목표의 재개 대기를 유지한다. [결과·중단/재개 인계](docs/webpj-supported-autoplay-pause-20261129.md)
  - **모딩 진행 범위:** WB가 공통 계약을 주도한다(2026-11-28 사용자 결정). 계약(E1470)과 WB 구현·관리·자동 검증(E1471~E1484)은 끝났다. cpppj는 2026-11-29 사용자 결정의 CP-MOD-1~5를 1396~1429에서 완료했고 CPP–WB 대조(CP1397·1401·1407)도 일치했다. 남은 것은 DN MOD-2~4 결과와의 적합성 대조다([3.7절](#modding-api)).
  - **재적용 금지:** CP 오류 문맥/Residence/epoch 초안은 E1390~E1392 제품에 반영했다. `webpj/extracted/cpp-post1381-plan-20261127.json`의 clock 판정은 E1392로 대체됐다.
- **전체 회귀**
  - **최신 전체:** Node22는 E1504 **7,058/7,058**(1133.08초·실패0), Node26.13.0은 E1503 **7,048/7,048**(606.0초, 수정 전7,047/7,047)이 마지막 전부 통과다. E1504의 Node26 전체는 7,058 중7,055통과·3실패(신규 모듈2개의 대응표 미등록·언어 이름 고유 표기 예외 목록 누락, 제품 동작 실패 아님)였고 보완 뒤 관련41/41만 다시 돌렸다(전체 재실행 아님). 두 버전은 순차 실행했다. [E1504](docs/webpj-six-languages-20261129.md)·[E1503](docs/webpj-frame-output-basic-20261129.md)
  - **주기:** E1505 집중51/51·Chromium5/5를 확인했다(전체 회귀 아님). 현재 v26=1/4(다음E1508)·v22=1/8(다음E1512)이며 마지막 전체 결과는 위 기준을 유지한다.
  - **Chromium:** E1313 전 미션 시작 상태 옵트인 전체 32/32 통과(24.3분, `webpj/extracted/webpj-e1313-final-e2e.log`). 기존 전체 e2e는 E1312 199건 중 186 통과·12 옵트인 미실행·한국어 브리핑 1건 부하 중 시간 초과(단독·3회 반복 통과)다. 단위별 실패·교정은 [E1313](docs/webpj-l3-mission-starts-20261124.md)과 각 단위 문서, 이전 회귀 이력은 [E1327 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1327)을 따른다.
- **브라우저 검사:** 미션 화면은 단위마다 Chromium e2e로 확인한다(최근 전체 실행 E1312, 고정 시각 L2·L3 `e2e/fixed-time.spec.js`·`e2e/l3-tutorial1.spec.js`·`e2e/l3-tutorial2.spec.js`·`e2e/l3-tutorial3.spec.js`·`e2e/l3-tutorial4.spec.js`(E1337부터 345프레임까지만 재실행)·`e2e/l3-tutorial5.spec.js`(E1339), 프레임 예외 뒤 진행 `e2e/error-reporting.spec.js` E1338, 앱 서비스 결선 `e2e/session-services-wiring.spec.js` E1328, 한국어 글자 배치 `e2e/korean-glyph-layout.spec.js` E1288). 메뉴는 2026-11-17 Chromium 2/2(갈무리11 일반·굵은 글꼴, 한국어 메뉴·도움말, 적재 실패 시 영어 대체), 최초 실행·진행 잠금/체크·저장 재실행은 E616 Chromium 2/2. [갈무리11](docs/webpj-korean-galmuri11-20261117.md) · [최초 실행](docs/webpj-first-run-20261116.md)

<a id="next"></a>

#### 다음 작업 — 재개 지시 대기

고정한 이식 대상의 partial·todo는0이다. 재개 지시가 오면 아래 순서로 본다. 끝난 일(E1490~E1492 CP 판정·보완, E1503 출력 프레임과 Node26 전수, E1504 6개 언어)은 완료 이력 요약 표에 있다.

1. **CPP 변경 대응표 20행 판정 기록(3.6절, 이번 정리에서 재집계).** `node webpj/tools/port-map.mjs`가 CP1390 표시 2행(`ClientTitleBitmaps.cpp`·`Screen.cpp`)과 CP1405~1428 모드/LAN/진단 18행을 ‘②/③ 판정 필요’로 보고한다(직전 정리 때 2행). 정리 때 diff 정적 검토의 예비 판정은 모두 ①이다. 완료 기준: 3.6절 세부 넷.
2. **M4 사용자 확인·제보 후속(3.1절).** 캠페인1-1~1-6·2-1~2-3과 사제 훈련 마지막 ‘비밀’을 제외한 8개 스테이지는 사용자 실제 완주를 확인했다(최신 보고2026-12-01). 사제 훈련1·2단계의 성공 기록 보완은 E1505에서 완료했다. 캠페인2 나머지·캠페인3·‘비밀’·튜토리얼 후반 목표 수행과 한국어 중간 안내·문장/용어 검수, 신규3개 언어 문장 교정(3.9절)은 사용자 직접 확인으로 유지한다. [보고](docs/webpj-manual-play-results-20261201.md)·[완료 기록 수정](docs/webpj-priest-training-progress-20261201.md)
3. **물리 환경 대기 — M5(3.2절).** 실제 60/120Hz 등 모니터에서 기본 모드 표시·향상 잠금, 모니터 이동/OS 배율, 와이드 전투 육안·효과음/음악/위치음향 청취다. headless·원격 결과로 대신하지 않는다.
4. **모딩 공통 적합성(3.7절14차).** CPP–WB 대조는 cpppj가 CP1397·1401·1407에서 같은 패키지/정규화 입력으로 WB 기준 출력과 일치를 확인해 닫았다. DN MOD-2~4 결과가 나오면 같은 입력으로 대조한다. WB 쪽 구현/검사는 완료이며 공통 계약·적합성 입력이나 CP1431 검증 도구가 직접 쓰는 `www/modding/mod-package.js`를 고쳐야 하면 WB 단위로 연다.
5. **자료 대기 — 원본 알려진 버그14건(3.7절10차).** 자료 필요10·미재현4이며 새 재현 자료/제보가 있을 때 단위로 연다.

**완료 범위:** Tutorial1~6의 자동 검사 허용 범위는 E1346, 캠페인16개 브리핑/시작/대기는 E1365, CP 변경16행 판정은 E1348, 튜토리얼 조건 안내는 E1389, 자동 허용 승리(1-1·1-2·1-5·스커미시)는 E1394·E1369·E1371·E1439, 스커미시 나머지(예약 주기·채취 절반·C++ 대조)는 E1418·E1436·E1437, WB 모딩은 E1483, 출력 프레임 기본/향상 잠금은 E1503, 6개 언어는 E1504에서 마쳤다. 입력 좌표·단위별 오라클 폴더·로컬 산출물 경과와 오래된 다음 작업 번호는 [정리 전0.1](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380)에 보존했다. 조사 자료·오라클은 Git 제외 `extracted/`·`webpj/extracted/`에 그대로 두며 지우거나 커밋하지 않는다.
- **미션 식별.** 공통 fixture의 `thewarbegins.fort`는 캠페인 1-1이고, 실제 `tutorial1`이 선택하는 Fort는 `BridgeTheGap`이다(E753 재대조). [미션명 정정](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

E951~E1380의 단위별 완료 문장·근거 표는 [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380)의 0.1 진행 요약, E1382~E1488은 [E1488 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488)의 0.1절, E1489~E1504의 머리 문단·기준 값·다음 작업 원문은 [E1504 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504)과 각 `docs/webpj-*.md`에 있다. 아래는 E1382~E1504의 주제별 요약이며 현재 범위는 위 실행/동일성·3.1 체크가 기준이다. 완료된 구현을 다시 만들지 않는다.

| 주제 | 단위 | 연결·확인한 것 | 남은 것 | 대표 문서 |
| --- | --- | --- | --- | --- |
| HUD 생성·State 수명 | E1382~E1385 | 앱 HUD 생성과 World 도킹 분리, State7 선행 HUD 생성, 공통 State 부모·Runtime 반납, 건설17 종류별 입자 메모리 입력 → 실제 AI 7덤프·7화면 0픽셀(7단계 7/7) | — | [HUD 생성](docs/webpj-hud-app-factories-20261127.md) · [State 부모](docs/webpj-app-state-world-parent-20261127.md) · [입자 입력](docs/webpj-construction-memory-input-20261127.md) |
| 튜토리얼 조건 안내 | E1386~E1389 | 40단계/39키 조건·문구, 투명 Gump, 실제 gate·State 수명, 영어/한국어 3화면비·전환 검증 | 후반 목표 수행은 사용자 확인 | [0.8절](#tutorial-objective-port) · [검증](docs/webpj-tutorial-objective-verification-20261127.md) |
| CP 변경 반영 | E1390~E1393·E1490~E1492·E1503·E1504 | 정리1381 당시 9행·신규 10파일(오류 문맥·Residence·epoch·Login SP), CP1384 메뉴 주석 ① 판정(E1490), CP1386 생산 격자 부모 소실 재현·보완(WB-GRID-1~2, E1491~E1492), CP1390 출력 값·두 메뉴 2행(E1503), CP1393 언어 7행(E1504) | CP1390·CP1405~1428 20행 판정 기록([3.6](#cpp-delta)) | [epoch](docs/webpj-client-clock-epoch-20261127.md) · [재접속 SP](docs/webpj-login-reconnect-sp-20261127.md) · [CP1384](docs/webpj-cpp1384-menu-judgment-20261129.md) · [생산 격자](docs/webpj-production-grid-parent-loss-20261129.md) |
| 배포·브라우저·Linux | E1395·E1397·E1402·E1446·E1468·E1484 | HTTP 캐시·같은 URL 교체·네 브라우저 새로고침, Linux GUI 세 화면비 L2·저장 읽기·하위 경로, 비고정 시작 재시도, Linux 원래 6검사 6/6·모드 8/8, 실제 Chrome 탭 favicon 시각 확인 | Linux 반복 debug 탐색 60초 실패 2건은 원인 미확정(관측 한계로 보존) | [캐시](docs/webpj-http-cache-20261127.md) · [Linux 후속](docs/webpj-linux-startup-load-followup-20261128.md) · [favicon](docs/webpj-favicon-20261119.md) |
| ESLint·빌드 관문 | E1400·E1406 | flat ESLint와 번들 생성 전 검사, 미사용 선언 건수 예외(177→176, E1416), 동일 출력의 mtime 갱신 | — | [ESLint](docs/webpj-eslint-20261127.md) · [mtime](docs/webpj-webpack-fresh-mtime-20261127.md) |
| 캠페인 실제 아군 AI | E1394·E1396·E1398·E1399·E1401·E1408·E1417·E1419·E1423·E1424·E1427 | 1-1 완료값 저장·다음 미션의 네 브라우저 복원(E1394; 1-2·1-5는 E1369·E1371), 1-3·1-4·1-6 장시간 관찰(패배·상한·사용자 중단, 게임 오류 0), 1-3·1-4·1-6 자동 승리 거부 | 1-3·1-4·1-6은 2026-11-29 사용자 실제 플레이로 완주 확인(M4) | [1-1](docs/webpj-campaign1-1-progress-20261127.md) · [사용자 이월](docs/webpj-autoplay-scope-manual-campaigns-20261127.md) · [검사 안내](docs/testing/webpj-autoplay-test-guide.md) |
| 월드 수명·메모리 | E1404·E1413·E1416·E1419·E1431·E1433·E1435 | 공용 진단 팩터리 약한 참조, 제단 예약 피해 가상 함수, 그래프 소진 복구 정책과 실제 복구, 내용물 통지 getter 세션 참조 해제, SID 소진 다리 회수, 정상 rAF 30분 27회 World/Session 회수 | 모든 전투의 장시간 메모리·물리 120Hz는 M5 | [반납 진단](docs/webpj-mission-memory-release-20261127.md) · [그래프](docs/webpj-graph-exhaustion-recovery-20261127.md) · [SID](docs/webpj-sid-allocation-recovery-20261127.md) · [30분](docs/webpj-long-mission-memory-20261127.md) |
| 스커미시·간헐천·Outpost | E1418·E1434·E1436·E1437·E1439·E1443·E1445·E1447·E1448 | 난이도별 실제 예약 주기(쉬움 4배·어려움 0.5배), 쉬움 채취 유닛 절반(쉬움 3·보통 6기), C++1377 다리 정체 대조, 실제 아군 AI 승리·반납, 와이드 승리와 화면비 복귀(당시 1920×1080), 보충 간헐천 3709초 오류 0, Outpost 삭제·시작 기술·실제 건설 | 엄격 전상태 동등·원본 NB01 모든 조건 해결로 세지 않음 | [주기](docs/webpj-skirmish-ai-periods-20261127.md) · [채취 절반](docs/webpj-skirmish-collector-half-20261127.md) · [승리](docs/webpj-skirmish-ai-victory-20261127.md) · [Outpost](docs/webpj-outpost-construction-close-20261127.md) |
| Native GameAux·Form 경계 | E1440·E1444·E1451·E1457 | 실제 Client 건설 차단/충돌 마스크/지역 요청 수·공급자 순환 수명, 아비어리·공용 Form 46/46, 잔여 24칸 = typed 21·원격/개발자 제외 3 | — (Native 129 주소 동일성은 주장하지 않음) | [소비자](docs/webpj-client-gameaux-consumers-20261127.md) · [헤더](docs/webpj-gameaux-native-header-audit-20261127.md) · [역할](docs/webpj-gameaux-native-role-audit-20261127.md) |
| 표시 성능·고DPI | E1403·E1449·E1454·E1456·E1460·E1461·E1462 | 메뉴 60/120 시계·짧은 메모리 표본, 와이드 AI 미션 11.3~14.1 → 36.4~45.0 → 52.6~54.9FPS(부분 표시·전송 합산·색 번호 대조), 일반 Chrome GPU·원격 32Hz와 headless SwiftShader 구분, DPR 알림 누락 복구, 한국어 고DPI | 물리 60/120Hz 확인(M5-a) | [성능](docs/webpj-indexed-conversion-cache-20261127.md) · [표시 경로](docs/webpj-browser-display-path-20261127.md) · [고DPI](docs/webpj-high-dpi-fallback-20261127.md) |
| 언어 | E1410·E1412·E1430·E1485·E1504 | 총6개 언어·공통 새129본문/각579키·선택/감지/저장·11.01 UI·실제 라틴 글리프/세 화면비·신규93첫안내/F1·전체 회귀 | 모국어 문장 교정·중간 안내/자연 플레이 사람 확인 | [6개 언어](docs/webpj-six-languages-20261129.md)·[공통](docs/language-expansion-20261129.md) |
| 잔여 재판정 | E1455·E1465~E1467 | 알려진 버그 34개(웹 수정 7·자료 필요 10·미재현 4·제외 13), 지형·보상/SP·메뉴/도움말 잔여 문장을 현재 연결과 대조 | 자료 미확정 14건, 육안·청취(4절) | [버그](docs/webpj-known-bugs-scope-audit-20261127.md) · [지형](docs/webpj-terrain-residual-audit-20261128.md) · [메뉴·도움말](docs/webpj-menu-help-residual-audit-20261128.md) |
| 모딩 API(14차) | E1470~E1484 | 계약 v0.1.0, 공개 API·RNG, 실제 입력 큐 호스트, 패키지 검증·기본 꺼짐, 참가자·결과 사건, Worker 격리·단일 번들, 시계 장벽·관리자, 실제 Session·고정 JS 수학, 적재 순서 복구, Options 관리 화면, Linux GUI 8/8 | DN 재개 뒤 적합성(CPP–WB는 CP1397·1401·1407 일치) | [계약](docs/netstorm-common-mod-api-v0-20261128.md) · [Session·수학](docs/webpj-mod-session-math-20261128.md) · [관리 화면](docs/webpj-mod-options-20261128.md) · [남은 관문](docs/webpj-mod-linux-gui-20261128.md) |
| 사용자 추가 요구(2026-11-28) | E1486~E1488 | F3 채팅 닫기·작성 문자열 보존, 정지 커서 에너지/공간 재판정(CP1382), 크로스보우 가격 변수(현 자료 550)·설정/진행 JSON 복사·불러오기·미션 중 난이도 차단(CP1383), 논리 최대 1280×720·800·960·1024와 CSS/DPR 확대(CP1384, 웹 FSR 제외) | 물리 클립보드/IME·전 브라우저 재검증은 하지 않음 | [F3·커서](docs/webpj-input-placement-fixes-20261128.md) · [가격·JSON·난이도](docs/game-user-followups-20261128.md) · [해상도](docs/resolution-policy-1280-20261128.md) |
| 스커미시 메뉴 사용자 수정(2026-11-29) | E1489 | 세 언어 Campaign 구분선 복원·Options 기존 선택 아이콘 통일, CP1387 세미콜론 인자/기존 쉼표 호환과 금지 화면 탐색 순서 유지. Node 93/93·Chromium 4/4 | — | [변경·검증](docs/webpj-skirmish-selection-icons-20261129.md) |
| 1-3·1-4 아군 AI 조건 관찰 | E1494~E1499·E1502 | 허용 범위를 1-1~1-5·스커미시로 정렬(밖의 미션은 활성화기·승리 CLI가 시작 전에 거부, E1494), `guard-priest`·메뉴 대기 조건(E1495·E1496), 수집자 목표1 `lean-guard`(E1497·E1498), 테스트 전용 아군100만SP·가속/적 감속 `boosted`(E1499), 지원 조건 두 미션 각60,000프레임·오류0·미승리 뒤 건너뜀(E1502). 배포 게임 규칙·운영 번들 변경 없음 | — (1-3·1-4는 2026-11-29 사용자 실제 플레이로 완주 확인) | [범위](docs/webpj-autoplay-scope-20261129.md) · [조건](docs/webpj-ally-ai-conditions-20261129.md) · [지원 조건](docs/webpj-ally-ai-economy-strategies-20261129.md) · [중단 인계](docs/webpj-supported-autoplay-pause-20261129.md) |
| 출력 프레임 기본/향상 잠금(사용자 결정 2026-11-29) | E1503 | 메인/ESC Options의 숫자 FPS 선택을 기본/향상(잠김)으로 교체, `frameQuality` 기본0 정규화, 옛 `maxFPS`·백업·직접 Tell·URL 우회 차단, 원본 내부75 일정 유지. Node26 전체7,048/7,048·실제 Chromium11경로 | 물리 주사율별 기본 표시(M5-a) | [0.9절](#web-output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md) |
| 전체 회귀 | E1397~E1504 | E1397 양쪽 6,895 뒤 Node26 14회(E1405 6,897 ~ E1486 7,033)·Node22 7회(E1411 6,901 ~ E1485 7,032), E1493 양쪽7,046(낡은 기대값4건·Config 준비1건 교정), E1503 Node26 7,048, E1504 Node22 7,058. 첫 실행 실패(E1438 등록 누락·E1474 분류 누락·E1481 적재 순서·E1504 대응표 등록/예외 목록)는 보완 뒤 재확인했다 | 주기는 위 '전체 회귀' | [E1493](docs/webpj-regression-expectations-20261129.md) · [E1503](docs/webpj-frame-output-basic-20261129.md) · [E1504](docs/webpj-six-languages-20261129.md) |

### 0.2 단계 진행판

`n/m`은 상위 체크 수이며 보관한 완료 항목을 포함한다. 상위 항목 안의 완료 부분(세부 단위 `- [x]`)은 중복 가산하지 않는다. 남은 단위·줄 수는 `PORT_MAP.tsv`의 partial·todo 기준(partial은 파일 전체 줄 수)이며, 2026-11-30 정리 재집계(`node webpj/tools/port-map.mjs`·`python -X utf8 tools/port_inventory.py`)도 **partial 0·todo 0, 0단위 / 0줄**이다(마지막 partial은 E1328). 이 수치는 고정한 이식 대상(기준선 `225553df`)의 집계다. 기준선 뒤 cpppj 변경은 3.6절에서 판정하며 **지금 대응표 20행(CP1390 2·CP1405~1428 18)의 판정 기록이 남았다**(대응표 밖 신규 46파일의 분류도 3.6절). 튜토리얼 안내 WB-TUT-1~4(0.8절)·출력 프레임 WB-FR-1~3(0.9절)·모딩(3.7절 14차)은 이식 대상 밖 추가 기능이다. 남은 일은 표의 '남은 상위 체크'(3.1절 미체크 상위 항목), 3.2절 M5, 3.6절 판정 기록, 3.7절 후순위 요구다. 4-D는 E1346에서 자동 검사 허용 범위85/85를 마쳤다.

| 순서 | 단계 | 체크·상태 | 남은 단위 / 줄 | 남은 상위 체크(3.1) |
| --- | --- | --- | --- | --- |
| 1~3 | M1·월드 선행 부품 | 완료 | — | — |
| 4 | 4-A 자료·4-B 적재·4-C 전송·4-R 재기준선 | 완료(4-C 통합 잔여는 4D-3에서 닫음) | — | — |
| 4 | **4-D Session 조립·Tutorial1 Load/Start** | **85/85, L2·Tutorial 자동 검사 허용 범위 닫음** | 0 / 0 | 건너뛴 공격·포획·희생·승리는1절 사용자 확인 |
| 5 | 5-A 렌더러·Draw | 46/46 | 0 / 0 | — |
| 5 | 5-B 카메라·HUD·미니맵·커서 | 13/13 | 0 / 0 | — |
| 5 | 5-C 화면 허브·미션 진입 | 6/6(E1325) | 0 / 0 | — |
| 6 | 입력·게임 메뉴·경제·건설 | 10/10 | 0 / 0 | — |
| 7 | 전투·의식·AI | 7/7 | 0 / 0 | E1385 전투 바인딩·AI7화면 완료 |
| 8 | 미션 수명·대본·오디오·도움말 | 8/9 → M4 | 0 / 0 | M4 |
| 9 | 표시 품질·브라우저/OS·배포 | 기존 자동 검증과 WB-FR-1~3(E1503) 완료, 물리 확인 미완료 | 0 / 0 | M5(3.2절: M5-a 물리 주사율별 기본 표시·M5-b 모니터 이동·M5-c 와이드 전투 육안·청취) |
| 10 | AGENTS 후순위 웹 요구 | 3.7절 참조(5·7·11·12·15차와13차6개 언어의 구현·자동 검증 끝남, 8·9차 제외) | 0 / 0 | 4차 와이드 종합(=M5-c)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인([3.9](#web-language-expansion))·14차 DN 적합성 대조(CPP–WB는 CP1397·1401·1407 일치) |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행, 추가 기능 WB-TUT-1~4는 0.8절에서 완료·WB-FR-1~3은0.9절에서 완료) |

### 0.3 이식량

기준선 `225553df`의 이식 대상 1,007단위는 **port 이상 1,007(100%; `port` 275·`session` 732)·partial 0·todo 0**이다(2026-11-30 정리 재집계, E1328 이후 같음). 제외 153단위(멀티 73·Edit 42·호스트 37·구판 1)를 합하면 대응표 1,160행이다. 앱 수명 연결을 뜻하는 `session` 732행은 E1283 에서 `e2e/session-coverage.spec.js`(고정 시각 Tutorial1 4:3 130프레임 V8 함수 커버리지)와 `tools/port-map-session.mjs` 로 올렸다: **행의 웹 모듈이 모두 그 실행에서 함수를 하나 이상 실행했을 때만** 올리는 보수적 판정이며, 남은 `port` 275행의 `session` 승격은 시나리오를 늘려 같은 커버리지 도구로 재검사한다(전투·AI·의식·편집 아닌 UI 등). 오라클 대조를 뜻하는 `oracle`은 0이다(승격 규칙은 이후 시나리오가 늘 때 같은 도구로 다시 돌린다; [근거](docs/webpj-port-map-session-20261123.md)). E1098~E1237의 재판정 내역은 대응표 메모와 [E1166 보관본 0.3절](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166)·[E1237 보관본 0.3절](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1237)에, E1238~E1288의 행 닫기는 대응표 메모와 [E1288 보관본 0.2절](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288)에 있다.

| 범위 | port / 대상 | partial | todo |
| --- | --- | --- | --- |
| `o/` 월드·규칙 | 573 / 573 | 0 | 0 |
| `client/` 세션·UI·표시 | 433 / 433 | 0 | 0 |
| `zacket/` 내부 미션 전송 | 1 / 1 | 0 | 0 |

남은 partial·todo 단위는 0이다. 재기준선 추가분 RawClockSynchronization은 E1317에서 플랫폼 적응으로 닫았다. 메모 머리 태그와 이전 집계는 [E801 보관본 0.3절](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801), 현행 계열은 `python -X utf8 tools/port_inventory.py --families wb`(남은 계열이 없어 지금은 출력이 없다)를 따른다.

### 0.4 기준선과 자료

- **이식 기준선**은 cpppj 제품 1313(11.01) `225553df`다. 이후 변경 판정은 3.6절을 따른다. 16:9 1280 논리 화면 확인용 CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은 E1488에서 따로 추가했다. 별도 오라클 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,337항목(2026-11-30 실측, 현행 fixture-manifest 검사 기준)을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·웹 인계를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. 대응표 검사와 기준선 뒤 변경을 확인한다. 3.1절의 단계 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행에는 AGENTS.md의 확인·예외 규칙을 적용한다. 웹 이식에는 디컴파일 소스 분석이 필요 없다.
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표의 web·base(8자리)·status·메모와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다.
5. 각 작업 단위마다 해당 변경의 집중 검사와 연관 검사를 수행한다. HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 수행한다. 두 버전의 전체 회귀가 함께 필요한 경우 순차 실행하며 동시에 실행하지 않는다. 다른 PC에서는 사용 가능한 최신 Node 버전으로 완료된 작업 단위 4회마다 전체 회귀를 수행한다. 필요하면 변경의 위험이나 통합 범위에 맞춰 추가 검사를 수행한다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다. (2026-11-19 사용자 지시)
6. `www` 소스를 바꾼 단위는 `npm --prefix webpj run build`로 webpack 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage 한다(번들 Git 추적, E1297; `tests/bundle-fresh.test.mjs`가 낡은 번들을 실패로 잡는다). JavaScript 수정은 `npm --prefix webpj run lint`를 통과시킨 뒤 번들을 만들며(빌드도 ESLint 선행 관문을 거친다, E1400), 기존 예외를 고친 경우 `--prune-suppressions`로 줄인다. 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 Codex 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화는 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. **15차 Reset All은 E863에서 구현·검증했다.** 설정·진행 JSON 복사/불러오기(사용자 요구 2026-11-28)는 E1487에서 Options 최하단에 넣었다([근거](docs/game-user-followups-20261128.md)). [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md)

<a id="favicon"></a>

- [x] **favicon 탭 시각 확인 — E1446 완료.** 실제Chrome전체창의localhost:9803 NetStorm탭왼쪽노랑/파랑NS아이콘을직접시각확인했다. 현재웹/공통ICO바이트동일과E894원본PE동일성도유지한다. 초기도구시간초과/반환창재선정은분리기록했다. [창증빙/근거](docs/webpj-favicon-20261119.md).

<a id="about-version"></a>

- [x] **정보(About) ▸ 버전 창의 Copyright(사용자 요구 2026-11-23) — E1289 완료.** 게임 메뉴·메인 메뉴의 버전 창에 `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md) · [공통](LEFT_JOBS.md#user-requests-20261123)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

E896에서 실제 미션 설치의 You→당신 번역과 Player 표시 바이트를 연결했고, 제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다. Chromium 메뉴·도움말(영어 대체 포함)과 Tutorial1 한국어 브리핑 두 페이지에서 확인했다. [설치](docs/webpj-app-install-display-20261119.md) · [구현·검증](docs/webpj-korean-galmuri11-20261117.md) · [한국어 미션](docs/webpj-korean-tutorial1-20261120.md)

- **글자 품질(E1244·E1254·E1259~E1261·E1288):** 갈무리11은 12px 설계 격자로 그린다(제목 24·슬롯 4 48px, 4배 그리기·칸 평균, E1288). 숫자·영문·공백은 cpppj처럼 원본 비트맵 글리프, 슬롯 1·6의 한글 기준선은 `max(원본, 배율×11)`, 큰 슬롯은 원문 정수 배율(E1259), Tell 본문 폭은 가장 긴 낱말 이상(E1260), 굵은 글꼴에 없는 8,271자는 일반 갈무리11로 대체(E1244)한다. 게임 안 글자는 브라우저 최소·기본 글꼴 설정과 무관한 고정 크기다(예외: 웹 전용 ☰ 메뉴 DOM 버튼). [12px 격자](docs/webpj-korean-glyph-grid-20261123.md) · [제목 판독](docs/webpj-korean-title-legibility-20261123.md) · [굵은 글꼴 대체](docs/webpj-galmuri-bold-fallback-20261123.md)
- **사용자 결정:** 굵기는 원문 Bold 대신 지금의 보통체를 유지한다(2026-11-23 "지금은 그대로"). 글자만 출력 해상도로 덧그리는 고해상도 글자 층은 도입하지 않고 현재 픽셀 표시를 유지하기로 사용자가 결정했다(2026-11-24, 3.5절). cpppj와 다르게 둔 점(제목 배율·굵기·한글 기준선)은 근거 문서에 있다. 같은 점검의 cpppj·dotnetpj 후속은 사용자 지시로 작업을 보류하고 [LEFT_JOBS.md](LEFT_JOBS.md)·[LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)에만 기록했다(`92ea7bfd1`).

- [x] **전역 번역 누락 재점검(2026-11-28, E1485).** 공통 Tell의 영어 대체32곳·HUD/채팅 표시를 보완하고 소스 참조 기반 누락 검사·실제 창 배치를 확인했다. 기존 ESC 메뉴 행 점검(E1290)과 첫 안내31미션 점검(E1430)을 공통 확인창/경고까지 확장했다. 문장 사람 검수 완료를 뜻하지 않는다. [근거](docs/webpj-global-korean-audit-20261128.md).

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**2026-11-27 필수 반영, TUT-1~4 완료(E1386~E1389).** 공식 Tutorial1~6/40단계에서 다음 알림창·미션 종료창의 실제 조건을 우측 하단에 배경 없이 계속 표시한다. 실제 gate·예약/타이머는 읽기만 하고 진행/승패를 바꾸지 않는다. 기존 원본 이식의85/85·1,007단위 완료에 포함하지 않는 추가 기능이다. [공통 계약](docs/tutorial-objectives-porting-20261127.md)·[CP 화면/근거](docs/exe/cpp-tutorial-objective-display-1372-20261127.md).

**완료한 체크:** WB-TUT-1 조건·문구(E1386, [근거](docs/webpj-tutorial-objective-catalog-20261127.md)), WB-TUT-2 우측 하단 표시(E1387, [근거](docs/webpj-tutorial-objective-gump-20261127.md)), WB-TUT-3 진행·수명(E1388, [근거](docs/webpj-tutorial-objective-lifetime-20261127.md)), WB-TUT-4 검증·배포(E1389, Node26/22 전체 각각6,878/6,878, [근거/증빙](docs/webpj-tutorial-objective-verification-20261127.md)). 39키는 일본어(E1410/E1412)와 독일어·프랑스어·스페인어(E1504)에도 반영했다. 후반 목표 수행은 사용자 확인으로 남긴다. 체크별 완료 내용·검사 수 원문은 [E1504 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504) 0.8절에 있다.

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**WB04-E1503 구현/검증 완료.** [공통 계약](LEFT_JOBS.md#output-frame-quality)에 따라 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 교체했다. **기본은 기본값이자 유일한 유효 모드**이며 원본10.78의 내부75 기준 표시 일정과 기존 대상별 타이머·이동/그림 처리를 유지한다. **향상은 잠금 문구와 실제 비활성 행**으로 표시한다. 설정·백업·직접 Tell에서도 향상 또는 숫자 FPS를 적용할 수 없다. [근거·실패/교정·검증](docs/webpj-frame-output-basic-20261129.md)

**완료한 체크(E1503):** WB-FR-1 메뉴·잠금·설정 이행(`frame-rate-option.js`·Options/게임 메뉴·설정 분배), WB-FR-2 원본 기준 기본 출력(rAF는 표시 기회, 내부 일정/대기는 원본 기준, 향상 보간 미실행), WB-FR-3 검증·번들. 물리 주사율별 결과는 M5-a(3.2절)로 구별하며 옛 60/120 선택 검사 결과를 새 요구 완료로 세지 않는다. 체크별 완료 기준 원문은 [E1504 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504) 0.9절에 있다.

## 1. 범위와 유지되는 결정

- **범위.** 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, Edit·커스텀 맵·User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외한다. 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다. 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 으로 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(E1293, 번들은 사용자 결정으로 Git 에 추적한다 — `www` 소스를 고친 단위는 `npm --prefix webpj run build`로 번들을 다시 만들어 함께 커밋하며 `tests/bundle-fresh.test.mjs`가 낡은 번들을 잡는다). 번들 없이 이전 방식(ES 모듈 직접 적재)으로 구동하는 디버그 페이지는 `www/debug.html`이며, 앱과 같은 모듈 인스턴스가 필요한 e2e(`import()` 사용 11개 파일)도 이 페이지를 연다. `index.html`은 최소 변경하고 스타일은 JS에서 관리한다. 기존 CommonJS 서버와 `www/` ES 모듈 경계를 유지한다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다.
- **시간·입력·수명.** 시작 입력에서 오디오를 활성화한다. 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 4:3부터 확인하고 16:9·16:10, 입력 역변환·DPI를 비교한다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락 파일·섹션·주제는 영어로 대체하고(6개 언어, E1504) 미션 문구는 cpppj 확정본을 기본으로 삼는다. 사용자 검수와 언어별 글꼴은 3.5·3.7절을 따른다.
- **외부 링크.** Tell/도움말에서 치환된 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다. 개발 서버는 모든 인터페이스에서 수신한다. [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6은 2026-11-29 사용자 실제 플레이로 완주를 확인했다(1-3/1-4의 E1502 자동 미승리는 관찰 기록으로 남긴다). 2026-12-01에는1-3~1-6·2-1~2-3의 진행 문제 없는 완주와 사제 훈련 마지막 ‘비밀’ 제외 완주를 추가로 보고받았다. 사제 훈련1·2단계의 성공 기록 보완은 E1505에서 완료했다. 캠페인2 나머지·캠페인3·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 단순 진입/대기/생산/건설의 기존 허용 범위는 유지하되, 현재 목표는 일시정지되어 실행하지 않는다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다.

## 2. 완료 범위 요약

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c | 시작·메뉴·설정/진행·도움말·언어/제품 표기, 자산/TAFF/Fort 조회, SID·난수·Kernel·Form/Process 공통층. [기반과 단위 링크](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E1~E328 | 월드 규칙 부품, 자료·타입 표, Fort·지형·섬과 단독 미션 전송 앞단. [순서 3 및 4-A~4-C](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E329~E632 | 이동·비행·전투·의식 선행 부품, 렌더러·Gump·카메라/HUD, 제품 1313으로 재기준선, typed Session 생성자·공유 snapshot writer 선행. 최초 실행(E616)과 내부 미션 전환 flush/종료 수신(E620) 반영. [선행 부품과 재기준선](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E633~E702 | 외곽 생성자·snapshot/콜백과 typed `Load()` 완료분. 실제 1-1 Fort 적재, Battle snapshot 재적재, 기술·로컬/세계 간헐천 및 단일 미션 너겟 관문 확인. [typed Load](docs/webpj-session-load-20261118.md) · [Battle snapshot](docs/webpj-session-battle-snapshot-20261118.md) |
| E703~E774 | 실제 typed Login/Ready·Start, 출하 스크립트 32종의 Fort 로그인, 같은 Session의 사제·골렘·벌룬 이동과 워크샾 배치·격리 완공. [Login](docs/webpj-session-login-ready-20261118.md) · [Start](docs/webpj-session-mission-start-20261118.md) · [워크샾](docs/webpj-workshop-isolated-completion-20261118.md) |
| E775~E801 | Session 카메라·입자·튜토리얼 게이트, AI/Player/Process 반납 경계, 지연 GameWorld·팔레트·자산 보기·선택. World 입력 부품과 UserInput 폴링·단축키·우클릭까지 연결. [공통 게이트](docs/webpj-session-tutorial-gate-20261118.md) · [지연 GameWorld](docs/webpj-campaign-game-world-front-20261118.md) · [입력](docs/webpj-campaign-selection-keys-20261118.md) |
| E802~E950 | 입력 클릭·NB20 취소, GameWorld 프레임·세 운반 유닛 도착, 워크샾 Kernel 완공·연구 동기화, 전투 완료 관문, Client 진단·프레임 시계, Session 덤프 형식과 오라클 시나리오(4D-9b), 앱 Guide·State7·Gump 루트·팔레트·Screen·입력 큐·TextEntry/IME·갈무리11 편집, Reset All(E863), 16:9 최대 1920×1080(E943; E1488에서 논리 상한 1280×720·800·960·1024로 변경), 하위 경로 배포(E945). [E1081 보관본 0.1·3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261120-through-wb04-e1081) |
| E951~E1339 | 미션 앱 프레임·브라우저 입력/카메라, 31개 미션·데모·스커미시 진입과 장시간 진행, 생산·건설·객체/게임 메뉴·승패 흐름·도움말, 한국어 대본·글자 품질, HUD 도킹·채팅 창, 웹 범위 판정·Native 대조, partial 34→0행(E1328), 고정 시각 L2(E1283)·Tutorial1~3 L3와 Tutorial4 단계 E1(E1335), webpack 번들, 마나 그림 보충(E1336)·Tutorial4 검사 범위 제한(E1337)·프레임 예외 뒤 진행(E1338). 주제별 표는 [E1380 보관본 0.1 진행 요약](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380)에 있다. |
| E1340~E1504 | Tutorial5·6 허용 구간과 캠페인 16개 진입·대기 L3(E1365), CP 변경 16행 판정(E1348), 가장자리 스크롤·저장 사제 경로 L3(E1366~E1367), AI 행동 대조(E1370), WebMCP(E1372), HUD 생성·State 수명과 전투 7화면 0픽셀(E1385), 튜토리얼 조건 안내(E1389), 1-1·1-2·1-5·스커미시 실제 아군 AI 승리, 메모리·SID·그래프 회복, 성능·고DPI, 일본어(13차), Outpost(12차), 모딩 API(14차), 사용자 요구(E1486~E1488), 스커미시 선택 아이콘(E1489), CP1384·CP1386 판정/보완(E1490~E1492), 1-3/1-4 조건 관찰(E1494~E1502), 출력 프레임 기본/향상 잠금(E1503), 6개 언어(E1504). E1382 이후 주제별 표는 [0.1 완료 이력 요약](#e951-e1081), E1340~E1380 행 원문은 [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380)에 있다. |

## 3. 남은 작업과 실행 순서

### 3.0 개발 방식

Tutorial1 하나를 Load→Start→표시→입력→진행까지 먼저 확인하고, Early Missions·캠페인 1-1/1-2와 전체 34경로로 넓힌다. cpppj 클래스 단위로 기존 시험을 옮기고 원본 x86 fixture를 직접 읽는다. 플랫폼 경계는 대응표의 `adapt`로 판정한다. 생성 표는 생성 도구의 `--check`로 대조한다.

### 3.1 단계별 항목 목록

단계 안에서 선행 조건을 따라 위에서부터 진행한다. 막힌 사유를 기록하고 해당 단계의 다음 항목으로 간다. 완료 체크에 단위 링크를 붙이고 0.2절과 단계 머리글을 함께 갱신한다. 여러 독립 작업을 묶은 항목은 `- [ ]` 세부 단위로 나누고 세부마다 완료 기준을 적는다(세부 단위는 머리 수에 넣지 않는다, 0.2절). 닫힌 체크는 단계마다 '완료한 체크' 줄이나 표로 줄이고 점검·완료 근거 원문은 보관본에 둔다.

#### 4-D Session 조립·Tutorial1 Load/Start (85/85)

**완료 기준 L2는 E1283에서 닫았다.** 같은 시점·난수에서 Tutorial1 Load/Start의 덤프·첫 프레임 논리 화면이 cpppj 오라클과 같다(영어 4:3·16:9, 90·130프레임: 화면 0픽셀, 덤프는 환경 의존인 `sp 1`·`player:*` 행만 다름 — `player`의 +1·+2 바이트는 주소 잔재, Player 1 +0x68·+0x69는 Deck 할당 토큰의 표현·시점 차이). 기준선 구간 지도와 E633~E801의 완료 체크는 [E801 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801), E802~E1166의 항목별 완료 나열은 [E1166 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166), 아래 닫힌 항목의 점검·완료 근거 원문(E1263~E1283)은 [E1288 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288)에, 그 뒤 항목별 닫은 근거 표 원문은 [E1329 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1329)에, Tutorial3 단계별 완료 줄과 Tutorial4 단계 A~E1 상세는 [E1336 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336)에 있다. cpppj 줄 번호는 `225553df`의 [RawCampaignSession.cpp](cpppj/src/client/RawCampaignSession.cpp) 기준이다.

- [x] **4D-4b Tutorial 게이트·표시 장치의 자동 검사 허용 범위** — Tutorial1~3 기존 완주(E1304·E1307·E1333), Tutorial4 E1 안내(E1335·E1337), Tutorial5 D 안내(E1342), Tutorial6 E 안내(E1343~E1346)까지 완료했다. 이후 특정 적 공격·포획·희생·승리 자연 전환은 사용자 확인이다. E1336 뒤 Tutorial4 a220의 알려진 생산 메뉴 차이8,656픽셀을 유지하며 이전0픽셀 결과를 새 판에 확대하지 않는다. 단계별 화면/덤프 수치·입력 표는 [정리 전3.1](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380)과 [E1346](docs/webpj-l3-tutorial6-crossbow-build-20261126.md)에 있다. 새 진행 조건 안내는 [WB-TUT-1~4](#tutorial-objective-port)로 별도 관리한다.

완료한 체크(머리글 수에 포함; 항목별 닫은 근거 표 원문은 [E1329 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1329)):
- **4D-1~4D-3:** 4D-1 외곽·snapshot(E946·E1270, 비미션 너겟은 미션 모드라 미도달), 4D-2 typed Load(E697), 4D-3a Login(E1263), 4D-3b ClientCampaignTransport(E1274), 4D-3c 전송 앞단(E1268), 4D-3d Squid 수신(E1263), 4D-3e 명령 등록(E1267), 4D-3f 통합 시험(E1263). [Fort 경계](docs/webpj-session-fort-snapshot-boundary-20261119.md) · [기본 수신기](docs/webpj-client-default-receivers-scope-20261123.md)
- **4D-4a~4D-7:** 4D-4a 카메라·프레임(E1266, 주 루프 순서), 4D-5a 종료 수명·4D-5b Client State 정리(`_releaseCampaignWorld`)·4D-5c 이탈·전투 판정(`missionPost` 관문)(E1263·E1268), 4D-6a GameWorld·4D-6b Client 서비스(CampaignClientServices port E1296)·4D-6c Session 공개 조회(E1263), 4D-7a~7d ClientMain·Client 전역(E1263; 일반 프레임 예외 뒤 다음 프레임 진행은 E1338, 3.5절 2026-11-26 결정). [프레임 순서](docs/webpj-frame-order-20261123.md) · [이탈 정리](docs/webpj-mission-leave-state-reset-20261123.md)
- **4D-8~4D-10:** 4D-8a RawSurface 삭제·수명(E1273·E1321), 4D-8b~8f Native 분기(E1193~E1221)·4D-8g `UsesNativeTransmissionDevices()` 재대조(E1263), 4D-9a·9b 덤프·오라클과 앱 `sessionDump()`(E869·E1263), 4D-10a 실제 소유자 재대조(E1263), 4D-10b L2 판정(E1283). [정상 복귀](docs/webpj-destroy-patch-continue-20261124.md) · [Native 수신기](docs/webpj-native-receivers-audit-20261122.md) · [고정 시각](docs/webpj-fixed-time-mode-20261123.md)

#### 5-A 렌더러·Draw·시각 시스템 (46/46)

완료한 체크(머리글 수에 포함, 보관한 44개 외; 아래 두 개의 본문은 [E1327 보관본 3.1절](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1327)):
- **ClientRendererFrame** — E1298. 미션 화면 출력의 원본 순서(E978~E1082)와 메인 메뉴 Kencloud 구름 캐시(M1 구름 차이 37,054픽셀 → 0). [Kencloud](docs/webpj-menu-kencloud-20261124.md)
- **E197·E198·E201 재대조** — E1316. 파편·건물(E1275~E1276)·골렘/받침(E1312) 캡처와 실제 Session의 EvilRay(E1314)·피해 연소(E1315)·섬 투하(E1316)를 C++ 시험과 대조했다. [마지막 근거](docs/webpj-drop-island-session-20261124.md)

#### 5-B 카메라·HUD·미니맵 (13/13)

완료한 체크(머리글 수에 포함, 보관한 9개 외): **UberHud**(E1255, [근거](docs/webpj-uber-hud-close-20261123.md)), **RawMinimapControls**(E1248, [근거](docs/webpj-minimap-controls-close-20261123.md)), **FloatingSpGump·RawProductionControls**(E1257, [근거](docs/webpj-production-controls-close-20261123.md)), **Cursor·RawCursor 표시**(E1366: L2/L3 카메라 투영·커서(E1280~E1286), 가장자리 스크롤 입력 대응(C++ `inspectPoll` 좌버튼 뗌·웹 N−1프레임)과 오른쪽 스크롤·정지 4화면 0픽셀, 마나 볼트(E1332~E1333), [근거](docs/webpj-l3-campaign-edge-scroll-20261126.md)).

#### 5-C 게임 화면 허브·미션 진입 (6/6)

완료한 체크(머리글 수에 포함): **Uber 허브**(E912~E917·E1082·E1169~E1179, 배경 GIF·NSInfo 자식은 웹 범위 밖 E1243, [판정](docs/webpj-uber-root-background-scope-20261123.md)), **미션 진입 명령**(E1263, [Tutorial 시작](docs/webpj-browser-tutorial-menu-start-20261120.md)), **허브 fixture**(E1265, [근거](docs/webpj-chat-hub-fixtures-20261123.md)), **메인 메뉴·타이틀 상태**(E1184, [문서](docs/webpj-title-screens-20261122.md)), **메뉴·버튼 컨트롤**(E1325, RawButtonControls·RawMenuChat·RawMenuHtml·RawMenuControls·RawMenuLoading·RawTextEntryControls port, [메뉴 컨트롤](docs/webpj-menu-controls-close-20261123.md)), **M2 / L4a**(E1323, 영어 4:3·16:9·16:10과 한국어, [한국어](docs/webpj-korean-m2-20261124.md)).

#### 6 입력·게임 메뉴·사제/운반·경제·건설 (10/10)

완료한 체크(머리글 수에 포함, 보관한 1개 외): **입력 본체**(E1263, [E802](docs/webpj-campaign-user-input-movement-click-20261118.md)), **게임 메뉴**(E1264, [게임 메뉴막대](docs/webpj-game-menu-bar-20261120.md)), **공장·지식 메뉴와 기술**(E1076~E1079·E1189, [E1189](docs/webpj-fury-war-technology-20261122.md)), **객체 우클릭 메뉴**(E1310, [e2e](docs/webpj-object-menu-rows-20261124.md)), **방향키 카메라 이동(사용자 요구 2026-11-23)**(E1291, [근거](docs/webpj-arrow-camera-20261124.md)), **ESC 게임 메뉴 한국어 점검(사용자 제보 2026-11-23)**(E1290, [근거](docs/webpj-esc-menu-korean-20261123.md)), **건설·생산·경제**(다리 조각 연속 배치 E1299~E1307로 마감, 건설 기록 재생은 웹 범위 밖 E1242, [다리 조각](docs/webpj-l3-tutorial1-20261123.md#확장-다리-조각-연속-배치wb04-e1299-2026-11-24)), **M3 / L3**(Tutorial1 입력 단계표 세부 넷 E1284~E1307, Tutorial3~6 확장은 4D-4b, [L3](docs/webpj-l3-tutorial1-20261123.md)), **사제·운반·경로 바인딩**(운반 입력·사제 이동 E794·E1139, 제단 희생·기도·Cast/Drop·Factory 명령 E1223~E1227, Bulf 줍기/Drop E1311, 주문 포획 E1318~E1319, 저장 미션 경로 L3 E1367 4화면 0픽셀·덤프 일치; MetaMap은 도달하지 않음 E1188, [근거](docs/webpj-l3-campaign-priest-path-20261126.md) · [E794](docs/webpj-session-carrier-input-20261118.md)).

#### 7 전투·의식·AI (7/7)

완료한 체크(머리글 수에 포함): **파괴·주문 효과**(E1199), **의식**(E1180, 보상 선택 UI는 웹 범위 밖, [의식 판정](docs/webpj-ritual-reward-scope-20261122.md)), **AI 잔여·전투 이탈**(E1198), **전용 시험이 없었던 시스템**(E1316, [근거](docs/webpj-drop-island-session-20261124.md)), **주문(스펠) 사용·골렘 사제 포획(사용자 제보 2026-11-23)**(E1318~E1319, cpppj 1339도 같게 교정, [주문](docs/webpj-spell-cast-20261124.md) · [포획](docs/webpj-spell-priest-pickup-20261124.md)), **전투 바인딩**(Hit·GunQueries·Archer·Motion·BombBlast·Damageable 여섯 행의 Session 결선 `raw-campaign-session-{hits,guns,gun-views,combat,flyers,damageable}.js`, 교전 N프레임 대조 E1334~E1335, 전투 장면 오라클은 실제 AI 7덤프·7화면 0픽셀 E1385, [근거](docs/webpj-construction-memory-input-20261127.md)), **AI 세션 결선**(Start의 일반/데모 AI·동맹과 typed 프레임 연결 `raw-campaign-session-ai*.js`·`netstorm-campaign-ai.test.mjs` E1122~E1216, AI 행동 N프레임 대조 E1370, DestroyPatch 표시 후 정상 복귀 E1321,[근거](docs/webpj-campaign-ai-telemetry-20261126.md)).

#### 8 미션 수명·안내·대본·소리·채팅·도움말 (8/9)

완료한 체크(머리글 수에 포함): **대본·대화창**(E1263, [E1190 점검](docs/webpj-script-commands-audit-20261122.md)), **소리 본체**(E1261), **음악**(E1258, [근거](docs/webpj-scene-music-close-20261123.md)), **글자·설정·그림**(E1261, [근거](docs/webpj-korean-title-legibility-20261123.md)), **적응 fixture**(E1263), **도움말·Tell**(E1197~E1240 해당 대응표 행 모두 port, [근거](docs/webpj-main-menu-help-type-20261123.md)), **동영상**(E1202 사용자 결정으로 웹 제외, [결정 기록](docs/webpj-intro-movie-decision-20261122.md)), **미션 수명**(E1085~E1161, [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md)). 실제 청취 판정은 사용자 확인 범위이다.

- [ ] **M4** — 일반 31 + 데모 3경로의 진입·진행·저장과 한국어 미션 문구를 확인한다. 자연 완주는 1절의 사용자 확인 범위다.
  - 완료: 캠페인 목록 31개 미션의 연속 시작(E1121, Priest Training 9개는 E1157에서 실제 연결하고 Auto-Demo가 대신 돈 e2e 거짓 통과를 정정), 캠페인 16개 장시간 진행과 AI 시점 미연결 서비스·좌표 오류 네 가지 수정·소리/안내 서비스 여섯 개 연결(E1122), Early Missions·Priest Training 15개 100초 진행(E1123)과 Priest Training 9개 150초씩 26분(E1158), 스커미시 AI 7명 300초(E1124), 데모 420초 진행과 360초 재시작(E1125), 후반 4개·중반 13개 장시간 진행으로 시계 정지 누수 수정(E1132~E1133), 몽키 시험(E1128·E1134·E1165, 죽은 Gump 정리 수정 포함), 승패 안내 뒤 흐름과 진행 저장·다음 미션 해제(E1152·E1161).
  - [ ] 자연 승패 진행 저장·자연 완주 — 자동 확인1-1·1-2·1-5·스커미시는 완료이며 나머지는 아래 사용자 확인/건너뛰기 범위를 따른다.
    - [x] 승리·저장 확인 완료 — 1-1·1-2·1-5 실제 승리 → 신규 완료값 저장 → 새로고침 → 다음 미션 해제(E1394·E1369·E1371), 스커미시 승리/나가기/재실행(E1439).
    - [x] 1-3·1-4 승리 — **사용자 실제 플레이 확인(2026-11-29):** 캠페인1-1~1-6을 사용자가 직접 플레이해 완주했다(적 사제 모두 희생·미션 완료 메시지 확인). 자동 검사는 E1502 지원 조건(아군100만SP·가속/적 감속)에서도 각60,000프레임·오류0·미승리였으며 관찰 기록으로 남긴다. [자동 관찰·중단](docs/webpj-supported-autoplay-pause-20261129.md).
    - [x] 1-6 승리 — **사용자 실제 플레이 확인(2026-11-29):** 캠페인1-1~1-6을 사용자가 직접 플레이해 완주했다(적 사제 모두 희생·미션 완료 메시지 확인). 공용 아군 AI/승리 CLI는 자동 허용 밖이라 시작 전에 거부한다(E1494).
    - [x] 캠페인1-3~1-6·2-1~2-3 자연 완주 — **사용자 실제 플레이 보고(2026-12-01):** 해당 7개 미션을 직접 완주했으며 캠페인 진행에 문제가 없었다. 1-3~1-6은 기존 완주 확인에 대한 추가 보고이고, 2-1~2-3은 이번에 완주 확인 범위에 추가했다. [보고 기록](docs/webpj-manual-play-results-20261201.md)
    - [ ] 그 밖의 자연 완주·완료 기록 — 캠페인2 나머지·캠페인3, 사제 훈련 ‘비밀’, Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후 등의 목표 수행·완료 기록. 완료 기준: 사용자 확인 결과가 기록되고 지적 사항이 반영된다.
      - [ ] 튜토리얼 후반 — Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후의 공격·포획·희생·승리. 완료 기준: 세 미션의 완료 창·다음 미션 해제 기록.
      - [ ] 캠페인2 나머지·캠페인3 — 2-1~2-3은 위 사용자 완주 확인으로 제외한다. 완료 기준: 남은 미션별 승패·저장·다음 미션 해제 기록.
      - [ ] 사제 훈련(Priest Training) — 완료 기준: 9개 미션의 진행·완료 기록. 1·2단계 성공 기록 보완은 아래 E1505에서 완료했다.
        - [x] 마지막 ‘비밀’을 제외한 8개 스테이지 자연 완주 — 사용자 직접 플레이 보고(2026-12-01). 1·2단계의 완료 표시 보완과 재검증은 아래 E1505에 기록한다.
        - [ ] 마지막 ‘비밀’ 스테이지 — 사용자 완주 미확인. 완료 기준: 자연 완주·완료 기록 확인.
        - [x] **1·2단계 성공 기록 보완(E1505, 2026-12-01)** — 첫 단계 일반 포획 분기의 기록 누락을 재현하고 공식 목록의 완료 키를 명시했다. 두 번째 단계는 기존76 대본의 성공 기록이 정상임을 확인하고 구판 이름도 같은 공식 키를 기록하도록 보완했다. 실제 Session의 포획 조건 → 성공 Tell → 목록 재진입·새로고침의 영어/한국어 체크 유지가 Chromium5/5로 통과했다. [증상·검증 범위](docs/webpj-priest-training-progress-20261201.md)
  - [x] 한국어31미션첫안내창/실제내용줄폭자동확인 — E1430. 중간안내/사람문장검수와분리한다. [범위/화면](docs/webpj-korean31-initial-layout-20261127.md).
  - [ ] 한국어 전체 확인 — 사람 검수(3.7절 6차)와 미션 본문 줄 나눔 실제 화면. 완료 기준: 사용자 검수 결과가 기록되고 지적 사항이 반영된다.
    - [ ] 중간 안내 실제 화면 — 미션 진행 중 나오는 안내의 줄 나눔(E1430 판정으로 사용자 확인 범위). 완료 기준: 안내별 화면 확인 기록.
    - [ ] 문장·용어 사람 검수 — 완료 기준: 지적 목록과 반영 단위가 기록된다(자동 점검 E1430·E1462·E1485는 완료).
  - 근거: [모든 미션 시작](docs/webpj-all-missions-start-20261120.md) · [장시간 진행](docs/webpj-mission-services-long-run-20261120.md) · [데모 재시작](docs/webpj-demo-restart-20261120.md) · [시계 정지 누수](docs/webpj-mission-leave-pause-20261121.md) · [Gump 정리](docs/webpj-gump-cleanup-frame-20261121.md) · [몽키·미니맵](docs/webpj-monkey-minimap-20261121.md) · [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md) · [Priest Training](docs/webpj-priest-training-missions-20261121.md)

### 3.2 실행 순서와 남은 마일스톤

M1은 메뉴 관문을 통과했다. 4-D의 Tutorial1 L2 → 5-A/5-B·5-C의 Tutorial1 화면(M2) → 6단계 입력과 플레이(M3) → 7/8단계 전체 범위(M4) → 9단계 배포(M5) 순으로 진행한다. 9단계는 원본 시계를 유지하며 [기본 출력·향상 잠금](#web-output-frame-quality), 성능·메모리, Chrome/Edge/Firefox·GUI Linux와 하위 경로 정적 배포·새로고침·캐시·저장 호환을 검증한다. 숫자 60/120 선택을 검증하는 이전 목표는 2026-11-29 사용자 결정으로 대체했다. AGENTS 후순위는 3.7절을 따른다.

**M5 완료(자동 검증 범위):**
- 배포·저장: Windows 네 브라우저(Chromium·Chrome·Edge·Firefox)의 하위 경로 정적 모듈·자산 로드와 새로고침 뒤 설정 복원(E945), 조건부 HTTP 캐시·같은 URL 배포 교체(E1395), 1-1 완료값의 네 브라우저 복원(E1394). [E945](docs/webpj-static-deployment-20261119.md) · [캐시](docs/webpj-http-cache-20261127.md)
- Linux GUI: 세 화면비 L2·진행 저장 읽기·하위 경로(E1397), 비고정 시작 단독 재시도(E1402), 원래 6검사 6/6·동일 파일 번들 비교 12회(E1468), 최신 모드 8/8(E1484). [Linux 후속](docs/webpj-linux-startup-load-followup-20261128.md) · [최신 모드 Linux](docs/webpj-mod-linux-gui-20261128.md)
- 시계·메모리: 메뉴 60/120 선택의 게임 시계 경과(E1403; 숫자 선택은 E1503에서 기본/향상 잠금으로 대체), 짧은 반복(E1404)과 정상 rAF 30분 27회 반납/GC(E1435).
- 표시·성능: 최종 수집 정책의 와이드 실제 AI 승리와 16:10/4:3/와이드 복귀(E1443), 와이드 AI 미션 11.3~14.1 → 52.6~54.9FPS(E1449·E1454·E1456), 일반 Chrome GPU·원격 어댑터 32Hz와 headless SwiftShader 구분(E1460), 고DPI(E1461·E1462), 1280 논리 상한·미션 중 6크기 전환(E1488).

**M5 남음(물리 환경·사람 확인):**
- [ ] M5-a 물리 주사율별 기본 표시 — 실제 60/120Hz 등 모니터에서 원본 기준 기본 모드의 표시·게임/음향 속도를 측정하고 향상은 잠겨 있는지 확인한다([WB-FR](#web-output-frame-quality)은 E1503에서 구현 완료). 완료 기준: 물리 표시 환경의 측정 기록이며 옛 60/120 FPS 선택은 검증하지 않는다(원격 32Hz·headless·Xvfb 결과로 대체하지 않음). 이 환경의 60FPS 미달은 게임 계산만의 병목으로 단정하지 않는다(E1460).
- [ ] M5-b 물리 모니터 이동·OS 배율 변경 — 실제 창을 다른 모니터로 옮기거나 배율을 바꾸는 경우(E1461·E1462는 브라우저 배율 변경까지). 완료 기준: 사용자 확인 기록.
- [ ] M5-c 와이드 전투 종합 표시·소리 청취 — 모든 교전의 와이드 육안과 효과음·음악·위치음향 청취. 완료 기준: 사용자 확인 기록.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남기며 해결로 세지 않는다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs`의 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 알려진 차이는 영역·픽셀 수·원인을 기록한다. 웹은 검사 전용 고정 시각 모드(`?fixed=25`, `stepFixedFrames`, E1271)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`(E1283 닫음), L3는 같은 단계표를 웹에 적용하는 `e2e/l3-tutorial1.spec.js`(E1284)와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`(E1305)이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. 난수 소비 순서는 cpp 임시 난수 추적(호출 스택 RVA와 링크 맵)으로 대조할 수 있다(E1280). L4b는 cpppj MCP 녹화를 쓴다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md) · [L3](docs/webpj-l3-tutorial1-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다. Node 검사는 저장된 결과를 읽는다.

### 3.4 cpppj 현황과 기준선 관계

공통 인계상 최신 cpppj는 제품1433·배포 ZIP1431(제품1428, 1433 수정 미포함)이며 웹 비교 기준선은 제품1313(`225553df`)이다. 전역 이식 기준선/오라클은 올리지 않고 행별 base로 판정한다(3.6절). 단위별 설명 원문은 [E1504 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504) 3.4절에 있다. [공통 인계](LEFT_JOBS.md)

- **1395~1431(2026-11-29~30):** 1395는 cpppj 인계 정리다. 1396~1429는 CP-MOD-1~5(단일 플레이 계약·QuickJS 격리·고정 JS 수학·실제 Session/입력 1396~1407, 관리5a 1408~1410, LAN 구성/입장/복구5b 1411~1428, 배포5c 1429)이고 1430은 DN 모딩 계획, 1431은 MOD 제작 한국어/영어 안내·공통 예제 `hello-observer.nsmod.json`·`tools/validate_mod_package.mjs`다. `cpppj/src` 변경 중 대응표 20행은 3.6절 판정 대기(예비 ①), 제외 행 11개는 ① 자동 기록, 신규 32파일은 대응표 밖이다. 비모딩 변경인 1426 State7 준비 뒤 커서 장치 조기 결선(`UberLan.inc`, exclude-mp)과 1428 MP Escape의 Players rank/Level 훅·메뉴 진단 UTF-8도 멀티/진단 전용이다.
- **1433(2026-12-01):** 사제 훈련1·2단계 성공 안내의 공식 완료 키 보완을 E1505에서 이식했다. `Mission.cpp` 대응 행 base는 `66cfb05a`다. [CPP](docs/exe/cpp-priest-training-progress-1433-20261201.md)·[WB](docs/webpj-priest-training-progress-20261201.md)
- **1382~1394(2026-11-28~29):** 1382~1384 사용자 요구(정지 커서·튜토리얼 가격/난이도·1280 상한)는 E1486~E1488, 1386 생산 격자 부모 소실 보완은 E1491~E1492, 1387 스커미시 선택 아이콘은 E1489에서 반영했다. 1389 FSR 자동 전환은 웹 제외다. [1390 출력 프레임](docs/exe/cpp-frame-output-1390-20261129.md)은 E1503에서 출력 값/두 메뉴를 대조해 `FrameRateOption.cpp`·`RawGameMenus.cpp` 두 대응 행의 base를8e24aa52로 갱신했고, BGRA·커서·GPU·표시 대기는 웹 향상 잠금에 따라 이식하지 않는다(같은 커밋의 `ClientTitleBitmaps.cpp`·`Screen.cpp` 행 기록은 3.6절 판정 대기). 1393 신규6언어 공통 자료·제품 코드는 E1504에서7대응 행(bcc0afed)에 반영했다. 1388·1391·1394(배포)·1392(CD 원천 조사)와 모딩 계획 커밋 `49d8233a5`는 `cpppj/src`를 바꾸지 않았다(1394의 OK 표시 교정은 공통 번역 자료).
- **1314~1372(반영·판정 끝):** 1314 최초 실행·1320 미션 전환(E616·E620), 1322(갈무리11)·1325(Reset All)·1326(테스트 AI 진단) 판정(E1241), 1323 아이콘(favicon, 0.6절), 1328~1330 사용자 추가 요구(방향키 E1291·ESC 한국어 E1290·버전 창 E1289), 1335의 언어 무관 마나 그림 별칭·CD 25프레임 보충(E1336), 1339 주문/포획 교정(E1319, 대응표 base `13e74579`), 1345 AI 기본 이름 길이 제한·1363 공통 도움말 플래그/숫자 칸 우클릭(E1347), 1364~1370 TCP 상대 봇·LAN 멀티플레이의 port 분류 파일 변경(E1348), 1371~1372 튜토리얼 안내(E1386~E1389). 1331~1338·1340~1362의 나머지는 시험 교정·배포 확인과 일본어(13차) 번역이다.
- **유지할 확인:** 1315의 한국어 `Type` 번역 교정본은 8단계 공식 한국어 자료에 적용하고, cpppj 시험만 바뀐 항목(1316~1319·1321·1324)은 해당 시험을 옮길 때 현행 기대값을 확인한다.

### 3.5 사용자 확인과 결정 대기

**남은 사용자 확인.** 아래는 자동 검사 결과로 완료 처리하지 않는다(0.1절의 ‘미완료 유지’ 결정).
- **자연 완주·실제 사제 포획/희생·공격·승리:** 1절 범위와 3.1절 M4 하위 체크를 따른다. 1-1·1-2·1-5·스커미시 실제 아군 AI 승리 검증은 끝났다. 캠페인1-1~1-6은2026-11-29 사용자 실제 플레이로 완주를 확인했고, 2026-12-01에는1-3~1-6·2-1~2-3의 진행 문제 없는 완주와 사제 훈련 마지막 ‘비밀’ 제외 완주를 추가 보고받았다(1-3/1-4의 E1494~E1502 자동 미승리는 관찰 기록). 남은 자연 완주는 캠페인2 나머지·캠페인3·사제 훈련 ‘비밀’·튜토리얼 후반이다. 사제 훈련1·2단계의 성공 기록 보완과 영어/한국어 저장·목록 재검증은 E1505에서 완료했다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 미션 한국어는 cpppj K1~K5 확정본을 기본으로 한다. 자료 분리 여부와 실제 미션 줄바꿈/혼합 제목·대체 표시의 사람 확인은 M4 ‘한국어 전체 확인’, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-a~c(3.2절)다. 16:9 논리 크기 전환은 E1443(와이드 승리 뒤 화면비 복귀)·E1488(미션 중 6크기 전환)에서 확인했다. WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화·다운로드로 완료했고 미지원 브라우저의 일반 실행도 검증했다. [사용법](docs/webpj-webmcp-20261126.md)
- **원본 실행·사람 확인:** 주변음·효과음·음악 실제 청취는 M5-c, 한국어 사람 검수와 미션 본문 줄 나눔 실제 화면은 M4가 맡는다. 예산 칸 원본 우클릭은 E1324에서 확인했다. 따로 남은 것은 아래 둘이다.
  - [ ] 도움말·안내 마나 아이콘(E1336) 육안 대조 — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다.
  - [ ] 시작 화면 안정화(E1300·E1308)의 배포본 처음 방문 — 완료 기준: 배포 주소 첫 방문의 확인 기록이 있다.

**유지되는 사용자 결정(끝남).**
- **2026-11-24:** 채팅 로그 앱 수명 유지(E1320, E1170의 미션 종료 초기화 적응 해제)·DestroyPatch 진단 열두 지점 표시 후 계속(E1321)·16:10 논리 크기 1280×800(E1322)·한국어 고해상도 글자 층 미도입과 보통체 유지(0.7절). 결정 문장 원문은 [E1339 보관본 3.5절](LEFT_JOBS.webpj.old.md#archive-webpj-20261126-through-wb04-e1339)에 있다.
- **2026-11-25:** 사제 포획/희생이 들어간 L3 대조(Tutorial4 단계 E1~I1·Tutorial5 단계 E~G)는 건너뛰고 사용자가 직접 확인한다(3.1절 4D-4b). 7단계 '교전 N프레임 대조'는 플레이어가 공격하는 교전 체크포인트 일치(E1334~E1335)로 완료 표시를 유지하며, AI가 공격해 오는 장면은 '전투 장면 오라클'·'AI 행동 N프레임 대조'에 남는다.
- **2026-11-26:** 일반 프레임 예외는 상세 오류를 기록한 뒤 다음 프레임을 진행한다(E1338 구현·실제 미션 검증, DestroyPatch 정상 복귀와 구별, [근거](docs/webpj-frame-error-continue-20261126.md)). 허용 미션의 검사 helper가 원래 Start 직후 실제 Session AI를 활성화한다(E1349, 현재 SP·이름·동맹·기술 보존, 제품 CampaignTestPlay 제외 분류 유지, [절차](docs/webpj-ally-ai-test-control-20261126.md)). `webpj/extracted/` 무시 규칙은 사용자 커밋 `6b9b11ccf`로 해결됐다.
- **2026-11-29:** 출력 프레임은 기본만 쓰고 향상은 잠근다(E1503, 0.9절). 지원 언어는 6개다(E1504, 3.9절). 1-3/1-4 추가 자동 테스트는 건너뛰고(E1502) 사용자 실제 플레이로1-1~1-6 완주를 확인했다. cpppj에도 모딩 CP-MOD-1~5를 적용한다(CP1396~1429 완료, 3.7절 14차).

<a id="cpp-delta"></a>

### 3.6 cpppj 변경 재반영

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정한다. ②는 별도 단위로 반영하고 ③은 대상 단계에 남긴다. 판정 근거를 대응표와 단위 문서에 기록한다.
- **현재 재집계(2026-11-30 정리, `node webpj/tools/port-map.mjs`):** 대응표1,160행/오류0·port275/session732·partial/todo0이다. 변경 보고는33행으로, 판정 필요20행(아래)과 제외 분류의① 자동 기록13행이다. ① 자동은 `GpuPresenter.cpp`(CP1390)·`ScreenResolutions.h`(CP1384)와 CP1412~1426 LAN 11행(`LanBattleLobby`·`LocalTcpTransport`·`MetaConnectionRuntime`·`SavedStateFiles`·`SavedStateFileRead`·`SavedStateFileWrite`·`UberEditor.inc`·`UberLan.inc`·`RawBattleReconnect`·`RawPacketDelay`·`RawSavedStateWrite`)이다. 고정 기준선225553df/대상1,007단위/오라클은 올리지 않았다.
  - [ ] **CPP 변경 대응표 20행 판정 기록** — 2026-11-30 정리 때 행별 diff를 정적 검토한 예비 판정은 모두 ①(웹 영향 없음)이며 기록은 WB 단위로 한다. 완료 기준: 20행의 판정을 대응표 base·메모와 단위 문서에 기록하고 port-map 재실행 보고에서 ‘판정 필요’가0행이다.
    - [ ] CP1390 표시 2행 — `ClientTitleBitmaps.cpp`(port/session, base `225553df`; `frameQuality_==1`이면 `PresentPaletteClear`)·`Screen.cpp`(adapt/session, base `1f00a25a`; `FrameOutputState`·`SetFrameQuality`·`PresentColorFrame` 등 91줄). 예비 ①: 추가 코드는 향상 분기나 `frameOutput_`가 있을 때만 돌고 기본 경로는 그대로다(`SetMode`의 `ResetFrameOutput`은 기본 모드에서 무동작). E1503은 향상을 웹 잠금으로 이식하지 않았다([E1503](docs/webpj-frame-output-basic-20261129.md)). 완료 기준: 두 행 base `8e24aa52`·① 메모.
    - [ ] 모드 단일 플레이·관리 결선 5행 — `ClientMain.cpp`(1405·1415·1420)·`ProductPresentation.cpp`·`RawGameMenus.cpp`(1409)·`UberGump.cpp`(1405~1426의 9커밋)·`RawMenuControls.cpp`(1407 Help 버튼 좌표 조회·1428 진단 보고 UTF-8). 예비 ①: 입력 직전/프레임 뒤 사건·관리 Tell·Reset All 모드 안내·고정 입력 강제 끄기는 WB 기준 구현(E1471~E1484, `netstorm.js`의 `forcedOff: fixedFrameMs > 0`)이 이미 제공하고, LAN 복구·`simulconnect`·MCP 보고는 웹 제외/진단 전용이다. 완료 기준: 다섯 행 base·메모.
    - [ ] LAN·TCP·재접속 10행 — `CampaignClientServices`·`CampaignTransportServices`·`ClientCampaignTransport`·`ClientConnectionGlobals`·`CompositeMissionTransport`·`MissionFortRequest`(.h)·`RawCampaignSession`·`UberReconnect.inc`·`RawConnectionRegistry`·`RawPacketDispatch`(1412~1428). 예비 ①: 새 TCP 입장 정책·재접속 저장(웹 제외 `SavedStateFileWrite` 경로)·진입 장부 계수·LAN 일반 전투 요청이다. `RawCampaignSession`의 Players rank/Level 훅(1428 MP Escape 교정)은 웹 `raw-game-menus.js`가 이식하지 않은 비미션(`0x594fa4`=0) 가지다. 완료 기준: 열 행 base·메모.
    - [ ] 다리 복구 관측 3행 — `RawBridgeDecay`·`RawSquidReceive`·`RawSquidTransmission`(1422). 예비 ①: `RawBridgeObservation`은 지정 SID 관측(`Watch`) 때만 기록하는 진단이며 게임 분기·전송을 바꾸지 않는다. 완료 기준: 세 행 base·메모.
- **판정 끝 이력(행 base 갱신):** CP1433 사제 훈련 `Mission.cpp` 1행(E1505, `66cfb05a`), CP1393 언어7행(E1504), CP1390 출력 값·두 메뉴 `8e24aa52`(E1503), CP1386 생산 격자 ②(E1492), CP1384 메뉴 주석 ①(E1490), CP1382~1384 사용자 요구(E1486~E1488), 정리1381 당시 9행/신규10파일(E1387~E1393, [감사 JSON](docs/webpj-e1393-evidence/cpp-delta-judgments.json)), LAN 16행 ①11·②5(E1348, [판정표](docs/webpj-cpppj-lan-change-audit-20261126.md))·공통 도움말/AI 이름(E1347), 일본어 여섯 행(E1336), 1339 주문/포획(E1319), 1328~1330(E1289~E1291), 1322·1325·1326 아홉 행(E1241). 행별 판정 문장과 근거 링크는 [2026-11-30 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4) 3.6절, 그 앞 경과는 [E1329](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1329)·[E1336](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336) 보관본 3.6절에 있다.
- **대응표 밖46파일:** 직전 14파일(E1393 표/JSON의10파일 — `TutorialObjective` 3파일은 E1386~E1389, 외부 글꼴 Native 경계·Reset All은 플랫폼 적응, `ManaPictureData.inc` 등 2파일은 E1336 — 과 CP1390 `FrameInterpolation.cpp/.h`(향상 잠금으로 미이식)·CP1393 `EuropeanProductCatalog.inc`·`EuropeanSkirmishCatalog.inc`(`european-ui.js`로 대응))에 CP1403~1424의 32파일이 더해졌다. 모드 단일 플레이/관리10(`ClientMods`·`ModSessionRunner`·`ModInputBoundary`·`ModGameClock`·`ClientModManager`)은 WB 기준 구현이 같은 계약을 제공하고, LAN 확장14(`ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`)는 웹 제외, 진단8(`PacketExecutionLedger`·`PacketExecutionDiagnostics`·`BridgeRecoveryDiagnostics`·`RawBridgeObservation`)은 이식 대상이 아니다. 다음 재기준선 때 등록하며 현재 이식 완료율에 혼합하지 않는다.
- **처리 단계별 남은 판정·연결:** 4D-3·4D-6·4D-8·5-A~5-C·6~7단계는 없다(‘Creating Islands.’ `creatingIslands` 단독 미션 미도달 E1328, 건설 기록 제외 E1242, Native GameAux 잔여 E1451·E1457 등 근거 표는 [2026-11-30 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4) 3.6절). 8~10단계는 한국어 사람 검수(3.7절6차)와 신규3개 언어 사람 확인(3.9절)만 남았다.

커밋·함수별 이력은 [E801 보관본 3.6절](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801), [대응표](webpj/PORT_MAP.tsv), [Login 변경 판정](docs/webpj-session-login-commit-audit-20261118.md)에 있다(typed 수신/송신 E594·E734·E735·E767~E770, Native 대여 E1193~E1194).

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

| 차수 | 요구와 남은 일 |
| --- | --- |
| 4 | 웹 논리 화면은 E1488부터 화면비별 최대 1280×720(16:9)·1280×800(16:10)·1280×960(4:3)·1280×1024(5:4)다. 작은 4:3 창은 원본 1024×768 등 기존 크기를 유지하고 더 큰 창은 CSS/DPR 표시만 확대한다(FSR은 웹 제외; AGENTS `33aae129b` 반영, E943의 최대 1920×1080을 대체). E1366의 카메라·HUD 단계13/13과 E1372의 WebMCP 실제 입력·PNG·효과음/음악 WebM·다운로드를 완료했다. 와이드 전투의 종합 확인은 M5-c다. [해상도](docs/resolution-policy-1280-20261128.md) · [WebMCP](docs/webpj-webmcp-20261126.md) |
| 5 | localStorage 설정·진행 저장과 오류 대응, Reset All을 구현했다. E1394·E1369·E1371에서 실제1-1·1-2·1-5 승리의 신규 완료값 저장·새로고침 유지·다음 미션 해제를 확인했다. 사제 훈련1·2단계 성공 기록의 공식 키 보완은 E1505에서 완료했고 실제 판정·Tell·localStorage·목록 재진입/새로고침을 영어·한국어로 검증했다([근거](docs/webpj-priest-training-progress-20261201.md)). |
| 6 | 메뉴·Tell·도움말·갈무리11, 모든 미션 대본(E1108~E1116)과 게임 안 메뉴·객체 메뉴·미션 화면·채팅 문구(E1118~E1250), 글자 품질([0.7절](#korean-font-change)), 5-C M2 한국어 오라클(E1323), 31미션 첫 안내 줄폭(E1430), 고DPI(E1462), 전역 공통 창/경고 32곳·미니맵·채팅·사제 수 보완(E1485, 원본 미니맵 제목의 고정 영어는 웹 표시만 번역)까지 구현했다. 중간 안내의 실제 화면과 전체 문장의 사람 검수는 남았다(3.1절 M4). |
| 7 | E862의 초기화·적재·프레임·이벤트와 E944의 화면 관찰·한국어 적재·오디오는 단계·상태·시각과 원본 예외를 console에 보고한다. E1338에서 사용자 결정에 따라 실제 미션 프레임 예외를 기록한 뒤 다음 프레임 진행을 구현·검증했다. 오류·시계 관련 Node13/13·실제 Chromium3/3 통과. 웹 7차의 남은 일은 없다(2026-11-26 정리). [계속 진행 정책](docs/webpj-frame-error-continue-20261126.md). [E862·E944](docs/webpj-browser-error-reporting-20261119.md) |
| 8·9 | 웹 범위 제외(AA/FSR, Edit 시나리오 편집). |
| 10 | E1455에서 NB 34개 전부를 현재 웹과 대조했다: 웹 적용 수정 7 반영·자료 필요 10·기존 미재현 4·웹 제외 13. E1436/E1445의 실제 간헐천 집계 보완·보충 간헐천 3709초 오류 0과 스커미시/Outpost 실행 완료를 연결했다. 원본 의미 미확정 14건은 공통 D4와 사용자 제보/재현 자료 범위이며 전부 수정으로 세지 않는다. [개별 판정](docs/webpj-known-bugs-scope-audit-20261127.md) |
| 11 | 쉬움/보통/어려움(기본 보통; 쉬움은 적 AI 다리/생산 주기 4배와 충분한 SP에서 채취 유닛 절반(최소 1), 어려움은 주기 절반)의 계산·AiCreate 연결(E554·E555), Options 선택·저장(E1096), 난이도별 실제 스커미시 진행과 옵트인 e2e(E1149), 같은 지도/자금 조건의 실제 예약 배율(E1418)과 쉬움 3·보통 6기 채취 유닛(E1436)으로 자동 검증을 마쳤다. E1487 사용자 요구로 미션 내 선택 행과 직접 Tell 변경을 차단하고 메인 Options만 유지한다. [난이도 진행](docs/webpj-skirmish-difficulty-20261121.md) · [채취 절반](docs/webpj-skirmish-collector-half-20261127.md) |
| 12 | Campaign의 Skirmish와 AI 수·개별 난이도/동맹·금지 유닛 최대 5(Outpost 포함)·시작/취소 UI, 무작위 섬·간헐천(E1101~E1107·E1270, 미션 모드라 비미션 너겟 배치·보충은 도달하지 않음), AI 생산·공격과 사제 사망 패배 안내(E1262), 실제 아군 AI 승리/나가기/재실행(E1439), AI 다리 정체 구간의 현재 C++ 관찰 대조(E1437, 원본 실행/엄격 전상태 동등성으로 세지 않음), Outpost 연결(아래)을 마쳤다. E1484 남은 관문 대조에서 자동 검증 범위의 남은 일은 없다. [규칙](docs/webpj-skirmish-setup-20261120.md) · [UI](docs/webpj-skirmish-ui-20261120.md) · [시작](docs/webpj-skirmish-start-20261120.md) · [관찰](docs/webpj-skirmish-watch-20261123.md) · [승리](docs/webpj-skirmish-ai-victory-20261127.md) |
| 13 | **총6개 언어 구현·브라우저 검증 완료.** 일본어 E1410/E1412와 신규 독일어·프랑스어·스페인어 E1504의 공통43본문/579키·39조건 안내·선택/자동감지/저장·추가 UI·실제 원본 라틴 글리프와31첫안내×3/세 화면비·F1을 확인했다. 마지막 Node22 전체7058/7058도 통과했으며 모국어 문장 교정은 3.9절의 사람 확인으로 남는다. [WB-LANG](#web-language-expansion)·[검증](docs/webpj-six-languages-20261129.md). |
| 14 | 웹 자체 JS 사용으로 QuickJS 탑재 불필요. **2026-11-23 사용자 결정:** dotnetpj가 QuickJS로 제공할 모드 API를 webpj 이름 체계의 공통 계약으로 만들고 webpj가 기준 구현이 된다. **2026-11-29 사용자 결정:** cpppj에도 같은 계약으로 CP-MOD-1~5를 적용했다(1396~1429 완료·CPP–WB 대조 일치, [모딩 API](#modding-api)). |
| 15 | Reset All 완료: E863/E1251의 Options 최하단 확인 창·확정 가드를 유지한다. E1480에서 모드 저장 키를 삭제 목록에 넣었고 E1483에서 세 언어의 모드 삭제 안내·취소 때 보존/확정 때 설정·진행·모드 삭제/다른 앱 키 보존·새로고침을 확인했다. [모드 초기화/검증](docs/webpj-mod-options-20261128.md) · [E1251](docs/webpj-reset-all-tell-20261123.md)  E1487 사용자 요청의 JSON 두 행을 그 아래에 추가했으며 확인/확정 동작은 유지한다. |

- **12차 Outpost 연결 완료(E1434/E1447/E1448).** 실제두목록/지역소유통지·Factory/연구/운반·AI/전투/Client결선을확인하고실제건설/허용·금지메뉴를검증했다. 일반22/데모3에는자동추가하지않고원래PriestTraining3개의명시기술은보존한다. 전용실제전투/모든자연플레이동일성은별개다. [마감/예외/검사범위](docs/webpj-outpost-construction-close-20261127.md).

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. **E1470 계약 확정 완료:** [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[기계 판독 이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[동일 패키지 예제](shared/modding/v0/examples/session-observer.nsmod.json). 네 항목 중 세 항목과 WB 쪽 적합성 검사는 E1483까지 완료했다. DN은 MOD-1만 이 계약으로 완료했고 MOD-2~5는 미착수다([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)·[세부 계획1430](docs/dotnet-modding-port-plan-20261130.md)). **cpppj는 CP-MOD-1~5를 1396~1429에서 완료했다**([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)·[계획](docs/exe/cpp-modding-plan-20261129.md)). CP1396이 `contract.json` `profiles`에 더한 `cpp`는 WB `tests/mod-api.test.mjs`가 비교하지 않아 영향이 없다(정적 확인). CPP LAN 확장([LAN v1](docs/netstorm-common-mod-lan-v1-20261130.md))은 웹 제외다. CP1431의 [한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md) 제작 안내와 함께 나온 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. 게임 로직의 JS 재작성은 추가하지 않는다.
  - 완료(E1471~E1483): **공개 계약 층**(순수 API/값·RNG·실제 사본/원래 큐·참가자/유계 결과·격리·시계/관리자·실제 앱/Session/입력/반납·고정 JS 수학, 원래 게임 루프/입력 경계 사용, Raw/주소/객체 비노출, [근거](docs/webpj-mod-session-math-20261128.md)), **이름 정렬**(공개 root10개/명령7개·사건/오류/한도를 공통 JSON과 정확 대조, 내부 Raw 이름 비노출), **모드 로드**(패키지/기본 꺼짐/명시 교체·실패 보존, 격리/단일 번들, Options 파일 선택/켜기·끄기/명시 교체·취소·삭제/오류 표시/Reset All과 실제 미션 메뉴, UI9/9, [사용법](docs/webpj-mod-options-20261128.md)).
  - [ ] **공통 적합성 시험** — 같은 모드 스크립트를 webpj와 dotnetpj·cpppj에서 돌려 결과를 비교하는 시험 묶음. 완료 기준: webpj 쪽 시험 통과와 DN MOD-4·CP-MOD-4 대조 결과 일치.
    - [x] WB 쪽 — 공통 패키지/정규화 상태·출력/RNG/수학 벡터와 순수 API 검사(E1471, [적합성 입력](shared/modding/v0/conformance/README.md)), 실제 Chromium/Firefox 격리의 같은 5경계 출력(E1478), 실제 Session 자동 사건/장벽과 두 브라우저 고정 JS 수학 285벡터(E1480).
    - [ ] DN 결과 수집 — DN 중지 해제 뒤 MOD-2~4 구현으로 같은 패키지·정규화 입력의 결과를 낸다(DN 인계 담당). 완료 기준: DN 결과가 공통 형식으로 남는다.
    - [ ] 양쪽 대조 — 완료 기준: 정규화 출력·RNG·수학 비트가 WB 결과와 일치하고, 차이가 있으면 계약 문서에 판정을 남긴다.
    - [x] CPP–WB 대조(2026-11-29 추가) — cpppj가 같은 `core-probe`/`core-trace`의 5경계 출력·로그 정확 일치(CP1397; C++ JSON 필드 순서 차이는 CPP bridge에서 교정, 공통 기대값 불변), 고정 JS 수학29+256벡터 285/285 비트·RNG(CP1401), 입력 시작점 FIFO의 WB2경계(CP1407)를 확인해 CP-MOD-4 완료 기준의 CPP–WB 대조를 통과했다. 계약 판정을 남길 차이는 없었다. [적합성 입력](shared/modding/v0/conformance/README.md)·[CP1397](docs/exe/cpp-modding-1397-20261129.md)·[CP1401](docs/exe/cpp-modding-1401-20261129.md)·[CP1407](docs/exe/cpp-modding-1407-20261129.md)
  - 검토 근거(2026-11-23): 해당 합성 벤치마크에서 QuickJS가 V8 JIT보다 합계 약41배 느렸다(일반 성능 보장 아님). API는 이벤트·명령 단위다. Math double 차이는 E1480에서 고정 JS 프로필로 WB를 교정했으며 DN MOD-3/4의 같은 프로필/비트 대조는 재개 후 남는다. 웹의 VM 메모리/스택 강제 상한 부재도 계약 §6에 명시했다.

### 3.8 원본 관측 연결 이월

완료한 체크: **입력·장치**(E1269, 화면 위치 키·D 키·객체 명령·회전 키·Pause 키 분배기와 `raw-priest-placement-*` Session 설치), **렌더러·음악**(E1263, `renderer-projection-x86.tsv`·`scenemusic-x86.tsv` 소비), **채팅 허브**(E1169~E1175, `chat-callbacks`·`chat-input-recipients` 실제 연결), **점 명령/HTML**(E1192, HTML `$Input=`은 웹 범위 밖). 본문과 근거 링크 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336)에 있다.

[원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**E1504 전체 구현·자동 검증 완료.** 지원 목표는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. 기존3개 언어와 번호를 유지하고 신규3개 언어를 실제 제품에 연결했다. CP1392의 CD/10.78 조사에서 실제 독일어와 프랑스어/스페인어 시험 자료를 구별했고 CP1393/1394 공통 확정본을 사용했다. CD 설치/실행은 웹 범위에 추가하지 않으며 확인된 번역 자료를 활용한다.

**완료한 체크(E1504):** WB-LANG-1 원천 확인·공개 자산 준비(CP-LANG-1~3 조사표와 확정 공통 번역을 `webpj/www` 내부 자산으로), WB-LANG-2 선택·감지·저장(Options·브라우저 언어 자동 감지·직접 지정·localStorage/설정 JSON, 기존3개 언어 설정 보존), WB-LANG-3 본문·글꼴·배치(메뉴/Tell·도움말·미션/튜토리얼·11.01 추가 UI·Credits/About·조건 안내39키, 악센트·합자·ß·ñ·¿/¡는 원본 비트맵 글리프), WB-LANG-4 검증·번들·인계. [웹 결과](docs/webpj-six-languages-20261129.md)·[공통 원천](docs/language-expansion-20261129.md). 체크별 완료 기준 원문은 [E1504 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504) 3.9절에 있다.

- [ ] **신규3개 언어 사람 확인** — 독일어·프랑스어·스페인어의 모국어 문장 교정과 중간 안내·자연 플레이 화면이다(새 번역은 기계 번역과 주요 용어 교정을 거쳤고 자동 검증은 메뉴·31미션 첫 안내·F1까지). 완료 기준: 검수 결과와 지적 반영 단위가 기록된다. 영어 대체나 CP/DN 검증으로 대신하지 않는다.

## 4. 남은 차이와 검증 한계

| 영역 | 후속 확인 |
| --- | --- |
| 지도·지형 | 중립색·가운데 카메라·고정 구름은 개발 미리보기 정책이다. 실제 Session의 지형 연결과 기존 L1/L2는 완료 근거를 따른다. E1465 전수 집계상 절벽 외 현재 지형에는 lit/unlit 후보가 없어 0x10/0x18 추가 선택은 현 자산 비적용이다. 기존 Fort465개의 활성2060영역은 방향0뿐으로 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증이다(합성 회전 검사는 별도). [현재 연결·한계](docs/webpj-terrain-residual-audit-20261128.md). |
| edgeFarm·보상/SP | 같은 실제 Pool/spots/finder·MayPlace·Retype/HP 연결은E302/E619·E1465에서 확인했다. 보상/SP 재시드·실제지갑·공유장부·알림/위치소리·의식Tell은E1466에서 현재연결과기존검증을재확인했다. 연결된원격5a와보상선택UI는웹제외이며청취와모든자연의식/플레이는사람확인범위다. [연결·한계](docs/webpj-reward-sp-residual-audit-20261128.md). |
| 메뉴·입력 | Kencloud/M1·기준점·Edge Scroll/Auto-Demo는기존완료다. E1461/E1462 고DPI 메뉴와E1467 네브라우저/세화면비의F1본문끌기·포인터붙잡기/반납12경로를확인했다. 미션커서18종/단순건설표시는E1007·기존L3완료다. 원본와이드위치·물리OS커서/터치의육안확인은사용자범위다. [분류/범위](docs/webpj-menu-help-residual-audit-20261128.md). |
| 도움말·Tell | TYPE정보/그림·임시미션치환·Back은후속구현/검증완료다(E1467감사). 현재대본138개에는#·&그림식0·nsisles/nsstartGIF도없어현자료비적용이다. 특수목록/다열은기존웹제외/한열적응을유지한다. mana8~11원본F1·정보패널외관의육안확인은사용자이며현행별칭/CD보충/레이어0·그림자없음정책을유지한다. [개별판정/한계](docs/webpj-menu-help-residual-audit-20261128.md). |
| 소리·환경 | 브라우저/GUI Linux는E1395/E1397/E1402, 영어고DPI125/200%·실제입력/창크기/DPR통합은E1461에서확인했다. 한국어메뉴/첫안내고DPI는E1462에서완료했다. 실제OS모니터이동·청취/위치음향과사용자문장검수는남는다. |
| Credits | 영어 AI 문구 `OpenAI Codex, ChatGPT and Anthropic Claude Code`와 한국어 문구는 사용자 수정 지시까지 유지한다. 수정 시 `www/assets/product.js`와 `tests/product.test.mjs`를 함께 갱신한다. |

## 5. 검증과 완료 판정

| 단계 | 판정 |
| --- | --- |
| L1 모듈 | 원본 10.78 x86 fixture와 cpppj 검사로 반환값·슬롯·정수/float/double 비트·부작용·난수 순서를 대조한다. 체크섬 비교와 바이트 비교를 구분한다. |
| L2 시작 상태 | 같은 Fort·언어·옵션·시드 및 Load/Start 시점의 Session 덤프와 논리 화면을 비교한다. |
| L3 입력 진행 | 같은 프레임·입력 단계표의 상태·보고서·화면을 비교한다. 표시 주사율·비동기 자산 로딩과 게임 시계/난수를 분리한다. |
| L4 화면·소리 | L4a는 논리 화면과 cpppj snapshot, L4b는 소리 시점·곡 선택과 MCP 녹화를 비교한다. 전체 외관과 청취는 사용자 확인 범위다. |
| L5 자연 플레이 | 사용자가 자연 승패 → 새 완료값 저장 → 새로고침/재실행 → 다음 미션 해제를 확인한다. |

실제 브라우저·OS·논리/물리 해상도·DPI·음향/저장 환경과 검사 범위를 기록한다. 원본 fixture를 덮어쓰지 않고 미연결 장치, 웹 적응과 누락 fixture를 단위 문서에 남긴다.

## 6. 작업 명령과 참고

```powershell
npm --prefix webpj start
npm --prefix webpj test
node webpj/tools/port-map.mjs
node webpj/tools/fixture-manifest.mjs
node webpj/tools/headless.mjs --scenarios webpj/tests/fixtures/cpppj/m1-scenarios.json --out <폴더>
node webpj/tools/screen-compare.mjs --diff <폴더>
npm --prefix webpj run check-assets
npm --prefix webpj run build
npm --prefix webpj run build:dev
npm --prefix webpj run check-bundle
npm --prefix webpj run test:e2e
```

- 개발 서버는 `http://localhost:9803/`이다. `?map=savetheisland&mute&lang=ko&aspect=4:3`는 규칙 없는 개발용 미리보기다.
- 필요한 항목만 `node webpj/tools/fixture-manifest.mjs --write --only <아이디,아이디>`로 갱신한다. 자산 변경 시 `npm --prefix webpj run prepare-assets`를 쓴다.
- Node v22는 HJOW-Athlon의 webpj 폴더에서 `& "C:\Program Files\nodejs22\node.exe" --test "tests/*.test.mjs"`로 순차 실행한다.
- [이식 대응표 사용법](docs/webpj-port-map-20261106.md) · [실행 자산](docs/runtime-resources.md) · [형식 목록](docs/formats/README.md) · [공유 명칭](assets/unit-names.korean.json) · [cpppj 소스 지도](cpppj/SOURCE_MAP.md) · [외부 접속 정책](docs/webpj-external-access-20261105.md)

## 7. 정리 기록

**2026-11-30 정리(E1504·M4 완주 반영 뒤).** 정리 직전 전문을 [2026-11-30 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4)에 바이트 수·SHA-256과 함께 보관했다(AGENTS.md `1fc63cb1` 정리 규칙, `33aae129` 뒤 AGENTS.md 변경 없음). 직전 정리 `35abf2011` 뒤 WB 커밋은 `876b46801`(사용자 실제 플레이로 1-1~1-6 완주) 하나이고 새 E 단위는 없다.
- **옮긴 것:** 0.1 L3 교정 목록, 2절 E951~E1339 세부 나열, 3.6 판정 끝 문장 셋의 상세와 처리 단계 표, 3.7 CP-MOD 미착수 문장, 7절 E1504 정리 기록.
- **바로잡은 것:** 최신 cpppj 제품1393·ZIP1394 → 1428·ZIP1431, port-map 재실행으로 3.6 판정 필요 2 → 20행·① 자동 2 → 13행·대응표 밖 14 → 46파일, 14차 ‘cpppj 구현 미착수’ → CP-MOD-1~5 완료, 3.7 CPP–WB 대조 `[ ]` → `[x]`(CP1397·1401·1407), CP1396 `cpp` 프로필의 WB 시험 영향 없음(정적 확인), 재집계 날짜(번들·fixture 수치는 같음).
- **나눈 것:** 3.6 판정 기록 `[ ]`을 CP1390 표시·모드 단일 플레이/관리·LAN/TCP/재접속·다리 복구 관측의 세부 `[ ]` 넷(예비 판정·완료 기준)으로 나눴다. 단계 머리 수와 상위 체크 상태는 그대로다.

**이전 정리.** 2026-11-29 E1504 뒤 정리([E1504 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504), 상세 기록은 2026-11-30 보관본 7절)·E1488 뒤 정리([E1488 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488))와 2026-11-27 정리1381([E1380 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380), [정리/검증 근거](docs/handoff-cleanup-1381-20261127.md)), 그 앞의 기록은 보관본의 날짜별 원문 7절에서 확인한다. AGENTS.md 기준은 `faecb9cb`(15차)·`2c8ca3bf`(갈무리11·다른 언어 글꼴)·`d047bf9a`(실행 파일 아이콘, 웹 해당 없음)·`11b16b77`(favicon, [0.6절](#favicon))·`1fc63cb1`(LEFT_JOBS 정리 규칙)·`33aae129`(4차 와이드 최대 1280×720·8차 FSR; 웹은 4차만, E1488)까지 반영했다. `96d81381`의 Noto Sans KR·`fonts/webfonts.css`(Google Fonts CDN 예시)는 한국어 게임 글꼴 규칙(갈무리11)을 바꾸지 않는다(3.7절 13차).

**E1342 이후 표시 검증 범위(2026-11-26).** 부분 invalidate가 전체 갱신으로 바뀌던 앱 연결을 교정하고 Tutorial5 C 화면5곳·덤프2곳, 4:3 반복 결정론·16:9/16:10 시작 상태를 Chromium5/5로 재검증했다. 기존 Tutorial1~3 완주 L3는 공격·포획·희생·승리가 포함돼 현재 사용자 제한에 따라 재실행하지 않았으며 당시 코드의 결과로 유지한다.
