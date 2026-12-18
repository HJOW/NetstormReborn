# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

**2026-12-18 E2800~E2804 — 검증을 미루고 남은 구현 진행.** 메타 서버 명령 페이지 표시·`Zsend` 송신(E2800, EL-9-25), 1ah/1bh 전투 시작 수신과 State7 메타 정리·인계(E2801, EL-9-21·29), 메타 진입 전체 저장(E2802, EL-9-30 완료), `Capture` 명령의 WebM 녹화(E2803), 객체·프로세스 덤프 키와 호스트 대응표 판정(E2804)을 마쳤다. 모두 단위/같은 PC 검사까지이며 두 앱·두 PC·실제 창 관측은 남았다. **정기 전체 회귀 3종 통과(E2805, 2026-12-19, 소스 `5d069517f`)**: Electron 3,950/3,950·웹 Node26 7,422/7,422·Node22 7,422/7,422. 다음 차례는 비회귀 작업 Electron 0/3·Node26 0/4·Node22 0/8이며 0.1 표의 이전 차수 문장보다 이 줄이 최신이다. Node26 첫 실행은 `path-search` 파일이 끝나지 않아 15분에 끊겼고 원인은 확인하지 못했다. [E2805](docs/webpj-elecpj-regression-2805-20261219.md) Electron 대응표의 남은 todo 3행 중 조각 목록 HTML(`CreateHelpList`)은 여는 단추가 없는 개발자 기능이라 옮기지 않았다. EL-10의 cpppj 선행은 [LEFT_JOBS.md](LEFT_JOBS.md#mp-bugs)에 등록했다.

**2026-12-18 E2799 — 최종 엔딩·취소 복귀 완료.** [최종 미션 엔딩](#final-campaign-ending) WB-END-01·02·EL-END-01과 [멀티플레이어 취소 복귀](#multiplayer-cancel-return) EL-9-66·67을 마쳤다(E2796~E2798, Electron 전체 3,937/3,937·웹 7,419/7,419 E2799). 엔딩에서 남은 것은 사용자의 최종 미션 자연 완주(EL-END-02, UV-6)뿐이다.

**현재 상태(2026-12-18, 사용자 요청으로 정기 전체 회귀 3종을 마치고 문서 정리).** 소스 `b9a787632`에서 웹 Node26(7,413/7,413)·웹 Node22(7,413/7,413)·Electron(3,936/3,936)을 순차 실행해 모두 통과했다(E2793~E2795, 0.1 표). 목표 전체는 미완료이며 진행 중이다. webpj는 고정 기준선 이식 잔여0이며 사용자 확인만 남았다. elecpj는 2026-12-17 중지 인계의 미반영 초안 적용과 State19 실제 분배기·메타 자연 진입을 마치고(EL-9-55~63, E2762~E2769) 실제 두 앱 메타 관측(E2771~E2792)까지 왔다. 메타 정보창 송신 잔여·항해 거절 화면·접속 인계(EL-9-25·27·29·30), 같은 입력 재대조(EL-9-64·51·02~05), 재접속 전체 복원, 실제 장치·사용자 확인이 남았다. E2426~E2756의 단위별 문단과 2026-12-17 중지 인계 원문은 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756) 머리에, 이번 정리 전 머리·0.1 문단은 [E2795 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261218-through-wb04-e2795)에 있다.

<a id="resume-check"></a>

**재개 전 확인(2026-12-18 정리).**

- **첫 일:** 정기 차수는 이번 세 전체 회귀(E2793~E2795)로 Electron 0/3·웹 Node26 0/4·웹 Node22 0/8로 돌아갔다. 다음 구현은 [elecpj 순서](#next-elecpj) 3번(메타 장면 구현 잔여)이다. 회귀 중 작업 트리에 다른 채팅의 dotnetpj 미커밋 변경이 생겼으므로 stage는 파일명을 지정해 분리한다.
- **미반영 초안 — 해소:** 2026-12-17 인계가 적은 `extracted/e2653-*`~`e2728-*` 초안은 EL-9-56·58~63(E2762~E2765)에서 제품에 적용했다(e2649는 E2668과, e2728은 E2696과 중복이라 미적용). 남은 파일은 Git 제외 임시 자료이며 영속 자료가 아니고, 공유 웹 소스를 바꾸는 변경은 모두 웹 관문(0.5절 6)을 지났다.
- **미해결 원인:** E2636 Electron 전체 첫 실행의 MCP 첫 페이지 빈 목록(E2641 진단 보강 뒤 정기 14회 재발 없음, 7.4절 EL-7 하위 설명)과 E2444 대기실 취소 뒤 같은 포트 재할당 Winsock 10048(EL-9-54)은 원인 미확정이다.
- **남은 큰 일:** 메타 정보창 송신 잔여(Zsend 세 문자열·시작 단추, EL-9-25)·항해 거절 안내 화면 재현(EL-9-27)·Rig float 경계(EL-9-19)·State7 정리(EL-9-21)·접속 인계의 시작 수신기 연결(EL-9-29·30)과 HUD 종단(EL-9-46), E2396 재생의 Gump serial 36 차이(NSInfo 생성 이전 단계부터, EL-9-64·51), 같은 입력 재대조·재접속 전체 복원, 실제 다른 PC 이름과 두 대 PC 메타 시작(EL-9-33·65, UV-5).
- **유지되는 제한:** 편집기의 유닛·다리 실제 배치 시험은 사용자 지시로 금지(EL-8-03·04, UV-2), D11 조각 회전 대안은 사용자 보류, 실제 창은 예외 호스트(HJOW-Athlon 등)에서 자율이되 `NETSTORM_USER_DATA`를 격리한다. `extracted/` 미러·초안의 junction(`LinkType`)을 확인하고, 정기 전체 회귀 중에는 추적 소스 변경·번들 빌드·다른 전체 회귀·실제 창 실행을 겹치지 않는다.

**2026-12-15 구조 재편.** 남은 체크는 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(예 `EL-9-01`·`M4-03`)으로 다시 붙였고, 검증은 [0.13 검증 묶음](#verification-bundles)(EV·WV·UV)으로 묶었다. 옛 ID(`d2a3c2c2c2b`·`i3a2d2b2b3c3b2b3b2b2b9`·`EL-9e3c1i`·`EL-6a1b8b1` 등)는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 새 ID·묶음·상태로 찾는다.

- **시험 제한:** 사제 포획/희생·특정 적 공격·시나리오 승리는 캠페인 1-1~1-5 및 스커미시에서 아군 AI로만 시험한다. 그 밖의 해당 구간과 커스텀 맵 편집기 유닛·다리 배치는 사용자가 직접 확인한다. 단순 미션 진입·대기·생산·건설은 허용된다. 실제 창에서는 AGENTS.md의 확인 규칙/호스트 예외를 따르고 `NETSTORM_USER_DATA`를 격리한다.
- **회귀 주기:** 회귀 전용 작업은 다른 회귀 주기의 작업 횟수에 넣지 않는다. 현재 각 주기의 수치는 0.1 표를 따른다.
- **기존 사용자 자료(D13, 2026-12-15 정리):** 사용자 결정으로 실제 사용자 저장 루트의 `options.cfg`(기본 제공이 아니라 최초 실행 때 생성되어야 함)와 시험이 만든 `Saves/!state.dat`를 지워 폴더는 비어 있다. 실제 창·시험은 계속 `NETSTORM_USER_DATA` 격리 루트를 쓴다([기록](LEFT_JOBS.md#decisions)).

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 각 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 정리 전 전문은 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)과 그 앞 날짜별 보관본에 보존했다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** [재개 전 확인](#resume-check) → 0.1 현재 값·[다음 작업](#next)(자율 진행 순서·사용자 개입 목록) → [0.13 검증 묶음](#verification-bundles)·[옛 ID 대응표](docs/elecpj-task-id-map-20261215.md) → [7절 Electron 진행판](#elecpj) → 3.1 웹 잔여 확인 → 0.5 작업 절차. 진행 요약은 각 프로젝트의 실행·플레이 가능 여부와 원본과의 동일성을 구분한다.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-18 E2795)

**현재 위치(2026-12-18 E2795, 정기 전체 회귀 3종 뒤).** E2757~E2792에서 CP1472 Electron 대응표 판정(E2758), 안티앨리어싱(E2759)과 FSR 전투 장면 C++ 일치·SwiftShader 판정·4K 성능(E2760), 메타 연결 상태 28~33·참가자·전투 제거·항해·설명·입력 초안 적용(E2762·E2764·E2765), State19 실제 분배기와 자연 진입(E2768·E2769), 실제 두 앱 메타 관측(참가자·전투 목록·정보창 옵션/정렬/추방·길게 누르기·챌린지 링 우클릭·검색 만료, E2771~E2792), NB09 긴 길드 태그(E2787), 원본 편집기 간헐천·회복 주문 대조(E2790), 최종 보안 재감사(E2791)를 마쳤다. E2396 재생은 NSInfo 이전 단계의 serial 36 차이(EL-9-64)로 아직 실패하고, 시작 수신기·정보창 일부 송신과 두 대 PC 관측이 남아 실제 LAN 메타 시작 인계는 열리지 않는다. webpj는 고정 기준선 이식 잔여0이며 공유 웹 소스는 E2757~E2792 가운데 7커밋이 바꿨다(1커밋은 번들 바이트 불변, `bundle-fresh` 통과). 단위별 경과는 아래 2절 표와 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756) 머리에 있다.

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 클릭 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로 진입과 스커미시가 동작한다. 생산·건설·주문·게임 메뉴·승패 흐름·진행 저장, 길게 눌러 오른쪽 클릭(E1906~E1921)과 생산 덱 최소2열(E2053~E2056)을 연결했고, 2026-12-16 사용자 우선 요청으로 미션 선택 직후 로딩 표시(E2544)와 미션 퇴장 뒤 반복 오류 수정(E2546)을 넣었다. | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 개발 실행과 Windows x64 ZIP에서 메뉴·미션·파일 저장·정상 종료, 해상도/전체화면, FSR 1.0과 1920/2560/3840폭 고해상도12개 자동 확대가 동작하고, Linux x64 ZIP은 WSLg(E2185)와 Debian Wayland/X11(E2351)에서 실행했다(setuid 공백 경로 제한 EL-11-08·macOS 실행 남음). 두 실행에서 1-1 아군 AI 자연 승리·진행 저장·재실행을 확인했다(E2132·E2134). Edit·Test Battle 왕복·시나리오 편집·설치/사용자 폴더 이동 뒤 장부 유지(E2510), User Made Campaigns, 앱 내부 기술 도움말, 내장 로컬 서버와 LAN 대기실, 로컬 MCP(electron-mcp-server)를 쓸 수 있다. LAN은 실제 두 창(개발·배포)에서 대기실 Start·이동·원격 화면·건설·생산·시험 주문/치유와 호스트 장애 인수·시작 질문 Yes 재접속(E1991~E2020), Players 막대/F9(E2745·E2747)와 같은 링크 이름 조회(E2753)까지 확인했다. | 게임 코어는 웹 판정을 공유한다. 파일·패킷·저장/메뉴·복구 자료는 CPP 관측과 대조했다(복구 캡슐·`.lan`·Client 판정 E1988~E1990, 실제 C++ checkpoint E2195). FSR 1.0은 C++ 출력과 합성 입력 최대 오차7(E2115), 실제 메뉴 AMD 1080p/1440p/4K RGB 오차0(E2192)이며 SwiftShader 4K 최대41은 남았다(EL-6-01). LAN 시작 장면은 같은 입력 JS 재생으로 세 역할 전체 Session 일치(E2240)·장기 전역/Session 사건 일치(E2252~E2287)·원격 수입 같은 입력 재생(E2323)까지 왔으나 덤프 밖 전역의 E2396 재생은 진행창 Gump serial 36 차이(NSInfo 이전 단계부터, E2563~E2568)에서 멈췄다. 메타 장면은 본문 C++ 대조와 현재 Client 결선(E2556~E2733)까지 했고 State19 분배기·자연 진입(EL-9-55·57)이 없다. 나머지 전역(EL-9-02~05)·다른 시작/Deck/Factory(06~10)·재접속 복원(11~16)·메타 장면/입력/접속 인계와 초안 적용(17~30·55~63)·두 창 잔여·교차 접속(31·33~36·38~41·54), Electron 창의 CPP L2 직접 픽셀 대조와 나머지 자연 완주가 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1·**3-3·3-4(2026-12-07 사용자 보고: 완주, 문제 없음)**, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련 기록 보완](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **현재 LAN 경계(7.4절 EL-9):** 모듈 port·CPP/Node 대조, 한 프로세스 두/세 제품 Client 검사(E1842·E1849·E1976~E1986)와 실제 두 창 관측(E1762 입장·E1991~E2020 Start/전투/재접속)을 구분한다. [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [두 창 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [두 창 재접속](docs/elecpj-packaged-resume-2020-20261212.md)
  - 완료 묶음은 2절 표와 7.3절 EL-9 행(E2756까지: Native 로그인 지연 수신·LAN 전송, 저장 마감, C++ 세 창 전체 장면·패킷 수집, 같은 입력 JS 재생의 세 역할 전체 Session 일치 E2240·Client 간 차이 원인 판정 E2241~E2245, 장기 전역·Session 사건의 같은 입력 일치 E2252~E2287, 원격 수입 같은 입력 재생 E2323, 덤프 밖 전역 관측·수집·재생 결선 E2326~E2401, NSInfo HUD 제품 공장 E2426~E2574, 메타 장면 본문·Client 결선 E2556~E2733, Players 목록 E2735~E2752, LAN 이름 조회 E2734~E2753 포함)에, 남은 일과 착수 순서는 [elecpj 자율 진행 순서](#next-elecpj) 1~20번과 [0.13 검증 묶음](#verification-bundles)에 있다.

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | 제품1472 `b318a6326`(시작 화면·Edit 장부 경로 이동 CP1472; 1471 사제 이동 현재 모드·1470 현재 권한·1468 운반체 도착·1467 현재 송신); 최신 ZIP1431은 제품1428이라 이후 수정 미포함. 웹 고정 기준선은 제품1313 `225553df`다. CP1472 웹 세 행은 E2523에서 ①로 판정해 base를 올렸고, Electron은 E2510에서 장부 이동을 구현하고 `EditorMapCatalogFiles.cpp` 행을 E2758에서 판정해 base를 올렸다(EL-8-05 완료). |
| 웹 대응표 | 1,160행, 대상1,007단위(port275·session732), partial/todo0·오류0(2026-12-18 정리 `port-map` exit0). 제외153행은 Electron 범위로 추적한다. CP1472 세 행(E2523)까지 base를 올려 판정 필요0행(① 자동5행만)이며 대응표 밖51파일은3.6절에 있다. |
| Electron 대응표 | 228행: port120·adapt31·partial46·todo18·skip12·제외1(2026-12-18 `port-map --check` exit0·원천 일치 재확인). `port-map --check`는 원천 행 일치만 확인하며 메타 전투 시작 인계(EL-9-29·30)는 미완료다. 메타 행 세 곳(NativeBattleInfoMenus·NativePlayerInfoInput·ClientMetaPlayerMenu)은 E2779·E2784에 todo→partial로 올렸다. |
| 번들·자료 | 웹 커밋 번들6,160,591바이트(마지막 웹 소스 변경 E2777 `037e91acf`와 같은 커밋, 한도9.9MB 통과; E2757~E2792의 웹 소스 변경 7커밋 가운데 번들 동봉 6커밋, `637bf5450`은 번들 불변). Electron renderer·host는 Git 제외다. 공개 자산510파일, 웹 fixture manifest1,351항목(E2663 채팅 관측 등록). 실제 수입 E2303 fixture는56파일·3,326,656바이트다. |
| 공유 경계 | 56파일·직접 throw28곳/15파일(E2237 집합 부모의 FIFO 제외 표지1개 해소·`boundaries` 재확인). 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| 정기 3종 E2805 (`5d069517f`) | Electron 3,950/3,950·웹 Node26 7,422/7,422·Node22 7,422/7,422 | Electron 0/3·Node26 0/4·Node22 0/8. [E2805](docs/webpj-elecpj-regression-2805-20261219.md) |
| Electron 전체 E2799, v26.13.0 | 3,937/3,937 | 1,446,047ms·실패/취소/skip/todo0. 엔딩·취소 복귀(E2796~E2798) 뒤, `_wantedCursor` 한 토큰 수정 전 소스(수정 뒤 집중41·e2e10 재확인). Electron 비회귀 작업 0/3. [E2799](docs/webpj-elecpj-regression-2799-20261218.md) |
| 웹 Node26 E2799, v26.13.0 | 7,419/7,419 | 165,366ms·실패/취소/skip/todo0. 첫 실행 7,418/7,419는 `_wantedCursor` 가짜 객체 시험 실패로 정기에 합산하지 않는다. 비회귀 작업 0/4(Node22 3/8). |
| Electron 전체 E2795 정기, v26.13.0 | 3,936/3,936 | 1,424,058.0237ms·실패/취소/skip/todo0·종료0. `extracted/reg-20261218c/electron.log`·사용자 자료 격리, 소스 `b9a787632` 고정(실행 중 다른 채팅의 dotnetpj 미커밋 변경이 작업 트리에 생겼으나 webpj·elecpj 파일은 불변). 이후 차수는 E2799 행. 회귀 전용 단위는 다른 주기에서도 제외. |
| 웹 Node26 E2793 정기, v26.13.0 | 7,413/7,413 | 168,119.3272ms·실패/취소/skip/todo0·종료0. `extracted/reg-20261218c/web26.log`·사용자 자료 격리, 소스 `b9a787632` 고정. 사용자 요청으로 Node22·Electron과 순차 실행. |
| 웹 Node22 E2794 정기, v22.23.3 | 7,413/7,413 | 222,398.6569ms·실패/취소/skip/todo0·종료0. `extracted/reg-20261218c/web22.log`·사용자 자료 격리, 소스 `b9a787632` 고정. Node22는 E2796~E2798 뒤 3/8. |
| Electron 전체 E2636 첫 실행 실패, v26.13.0 | 3,779/3,780 | 1,541,647.4711ms·실패1·종료1. MCP 첫 `list_pages` 빈 목록, 단독 1/1 통과. E2641 진단 보강 뒤 Electron 전체 20회(E2642~E2795) 동안 이 시험의 재발 없음(E2773 첫 실행 실패는 다른 시험), 원인 미확정이며 정기 완료에 포함하지 않는다(7.4절 EL-7 하위 설명). `extracted/e2636-electron-full.log`. |
| 고정 시각 L2/L3 E1912 | 기존 메뉴·L2 9/9·허용 AI·튜토리얼 L3 5/5·캠페인16개 시작·대기16/16(WB-LPRC-3a). E1876의 기존 실패9건은 E1881~E1884에서 원인/허용 범위 집중 재생으로 마감 | 전 구간 재실행 아님 |
| E2052~E2792 단위별 집중 검사 | 단위마다 집중/연관·Node22 집중·양쪽 lint/build·웹 번들 일치·대응표/경계 통과. 수치는 단위 문서와 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 머리·0절 단위 문단(그 앞은 0.1 [완료 이력 요약](#e951-e1081)) | — |

위 마지막 성공 Node 전체 검사는 실패·취소·미실행·todo0이다. 실패한 첫 실행은 정기 완료로 합산하지 않고 전체 회귀 중에는 번들을 빌드하지 않는다(E1825 Electron 첫 실행2,060/2,089·E1889 첫 실행3건 실패·E1895 첫 실행2,791개 시점 중단·E2293 Electron 첫 실행3,523/3,524 실패1, E2507·E2547 Electron 실패·E2662 웹 Node26 첫 실행 실패·E2773 Electron 첫 실행 3,924/3,925 실패(단독·반복 통과, 부하 시점 흔들림)와 E2436·E2543·E2545 중단 사례). 실패 첫 실행·부하 관측 이력은 [E1863 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)과 그 앞 보관본의 0.1절, 최근 사례는 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756) 머리·0.1절에 있다. 최신 집중 검사와 범위를 혼동하지 않는다.

<a id="next"></a>

#### 다음 작업

**재개 지점(2026-12-18 정리).** 다음 구현은 아래 elecpj 순서 3번이다. 이전 재개의 순서·재개 문단은 [E2795 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261218-through-wb04-e2795) 0.1절과 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756) 0.1절에 있다.

- **실행 확인 기준:** 실제 게임·원본·cpppj·Electron 창을 띄우는 검증은 AGENTS 예외 호스트(10.0.0.15 vm-debian-codex·10.0.0.17 VM-W11-Codex·192.168.0.94 HJOW-Athlon)에서는 사용자 확인 없이 자율로 진행하고, 그 밖의 PC에서는 실행 목적·필요성을 설명해 사용자 확인을 받은 뒤 진행한다(`NETSTORM_USER_DATA` 격리는 어디서나 필수).
- **정기 전체 회귀(아래 모든 단계 사이에 끼움):** 최근 성공·차례는 0.1절 표만 기준으로 삼고 0.5절 규칙대로 센다(관측 도구·조사 단위도 비회귀 단위로 센다; 세는 방식 변경은 2026-12-15 사용자가 보류). E2799 뒤 Electron 0/3·웹 Node26 0/4·Node22 3/8(E2796~E2798)이므로 비회귀 3단위 뒤 Electron, 4단위 뒤 Node26, 5단위 뒤 Node22 차례다. 회귀만 한 단위(실패한 첫 실행·중단 포함)와 주기 정정은 세지 않는다. 지난 회차 누락·혼합 트리·실패 첫 실행·중단 사례는 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 머리와 0.1절에 있다.
- 막히면 사유를 해당 체크에 기록하고 다음 번호로 넘어간다.

<a id="next-elecpj"></a>

**elecpj 자율 진행 순서**

1. **Electron·웹 정기 전체 회귀 — 완료(E2793~E2795).** 다음 차례는 0.1 표를 따른다(비회귀 3단위 뒤 Electron, 4단위 뒤 Node26, 8단위 뒤 Node22). 격리 `NETSTORM_USER_DATA`와 전체 로그를 지정하고 다른 작업과 겹치지 않는다.
2. **CP1472 Electron 대응표 판정 EL-8-05 — 완료(E2758).** [판정](docs/elecpj-cp1472-port-map-2758-20261217.md)
3. **메타 장면 구현 잔여: EL-9-19 → 21 → 25 → 27 → 29 → 30 → 46** — State19 실제 분배기·자연 진입·참가자·전투 목록·객체/포인터 입력·그림·챌린지 링 우클릭(EL-9-17·18·20·22~24·26·28·55~63)은 E2762~E2787에 끝났다. 남은 것은 Rig float 경계, State7 정리·인계, 정보창 `Zsend` 세 문자열·시작 단추 송신, 항해 거절 안내 화면, 시작 수신기(1ah/1bh)·`dispatchNativeBattleStart` 연결, NSInfo HUD 종단이다. 완료 기준: 각 항목 기준. [C 묶음](#el-9d)
4. **같은 입력 재대조 EV-1: EL-9-64 → EL-9-51 → EL-9-02~05** — serial 36 차이가 생기는 첫 단계를 판정한 뒤 E2396 재생과 나머지 전역(E2303·E2374·E2396 입력)을 대조하고, 관측이 없는 전역은 한 번의 새 C++ 수집으로 묶는다. 완료 기준: 각 항목 기준(E2258 범위 목록). [A 묶음](#el-9e3c1i) · [A-1](#el-9-nsinfo)
5. **EV-2 다른 시작·자연 저장 Deck·다른 Factory: EL-9-09 → 06·07·08·10** — 조합 범위를 먼저 정해 한 번의 새 C++ 세 창 수집 계획으로 묶는다. 완료 기준: 각 항목 기준. 7·8번이 닫히면 A 묶음이 닫힌다.
6. **재접속 전체 복원 EV-3(EL-9-11·12·13·14·15) → EV-8(EL-9-16)** — EL-9-13의 선행 EL-9-17은 끝났다. 완료 기준: 항목 기준과 `UberReconnect.inc` 행 판정으로 옛 EL-9e3c1i·EL-9e3이 닫힌다. [A·B 묶음](#el-9e3c1i)
7. **실제 두 창 잔여 EV-5: EL-9-31·34·35·36·54** (취소 복귀 EL-9-66·67은 E2796 완료) — 완료 기준: 개발/배포 두 실행 형태의 관측·판정 기록(EL-9-35는 E2792에서 서버 없는 앱의 만료 5.05초·발견 0.17초를 관측했고 재송신 직접 계수가 남는다. EL-9-33 실제 다른 PC는 UV-5). [E 묶음](#el-9e4)
8. **cpppj 교차 접속 EV-6: EL-9-38·39** — 완료 기준: 순서별 검색·입장·Start 결과. [F 묶음](#el-9g)
9. **사용자 확인 준비 EL-9-40** — 완료 기준: 사용자가 따라 할 개발/배포 LAN 확인 절차(입장·Start·전투·재접속)가 단위 문서와 elecpj README에 있다(→ UV-2).
10. **멀티 버그 EV-7: EL-10-02~07** — EL-10-01(NB09, E2787)은 끝났다. 완료 기준: 건별 재현/수정 검사. [EL-10](#el-10b)
11. **종료 지연 원인 EL-5-01** — EV-5~EV-7 실제 창 종료 기록으로 원인을 구분한다(미재현만으로 완료하지 않음). [EL-5](#el-5)
12. **두 대 PC 메타 시작 인계 EL-9-65** — EL-9-29·30(3번) 뒤, 서로 다른 두 PC(AGENTS 예외 호스트 VM 포함)에 접근할 수 있을 때 7c 접속·시작 수신·전투 State 인계를 관측한다. 접근이 없으면 UV-5로 남긴다.
13. **Linux 공백 경로 EV-10: EL-11-08** — Debian 예외 호스트(vm-debian-codex)에서 샌드박스를 유지하는 안전한 경로 해결과 실제 이름공간 제한·공백 경로 재검사(Windows PC에서는 못 한다). [EL-11](#el-11)
14. **끝난 자율 묶음:** FSR·표시 품질 EV-9(EL-6-01·02·04·08·09, E2759·E2760), 편집기 원본 대조 EV-11(EL-8-01·02 일치 판정, E2790), 최종 보안 재감사 EV-12(EL-12-01, E2791; 이후 새 IPC·권한·외부 접속이 바뀌면 해당 부분만 재확인).

<a id="next-webpj"></a>

**webpj 자율 진행 순서** (고정 기준선 이식 잔여0, 단독 구현 단위 없음)

1. **정기 웹 전체 회귀** — 위 차례대로 Node26(4단위)·Node22(8단위)를 순차 실행한다(elecpj 단위도 센다). 최근 성공과 다음 차례는 위 0.1절 표를 따른다(E2799 뒤 Node26 0/4·Node22 3/8). 완료 기준: 실패·취소·skip·todo0 결과를 0.1 표에 기록.
2. **공유 웹 소스 변경 관문** — elecpj 단위가 `webpj/www`를 바꿀 때마다 lint·`npm --prefix webpj run build`(번들 같은 커밋)·`port-map` 모듈 완전성·`elecpj-separation`·`bundle-fresh`를 통과시킨다(미반영 초안 e2676·e2701·e2724는 공유 웹 소스를 바꾼다). 완료 기준: 번들이 같은 커밋에 있고 `port-map` 오류0·exit0.
3. **cpppj 새 변경 판정** — 새 CP 커밋이 `cpppj/src`를 바꾸면 웹①②③과 elecpj 판정을 남긴다(CP1472 웹 세 행은 E2523 완료, Electron 행 EL-8-05는 E2758 완료). 완료 기준: `port-map` 판정 필요0행. [3.6](#cpp-delta)
4. **대응표 밖51파일 등록(다음 재기준선, elecpj 순서를 마친 뒤)** — 모드 단독/관리11·LAN14·진단8·기존 판정14·메뉴 RGB2·길게 누르기2파일을 `webpj/PORT_MAP.tsv` 행으로 등록·분류하고 고정 기준선을 새 cpppj 제품으로 옮긴다(공통 인계 WB 행의 남은 일). 완료 기준: `port-map`의 ‘새 파일’0행과 행별 분류·판정 기록, 기존 완료율 분모와의 관계 기록. [3.6](#cpp-delta)
5. **DN–WB 모드 적합성 대조 WV-1(WB-MOD-02)** — DN MOD-2~4 결과(WB-MOD-01)가 나오면(dotnetpj 인계 담당, 현재 미착수) 같은 패키지·정규화 입력의 출력·RNG·수학 비트를 대조한다. 완료 기준: 일치 또는 계약 문서 판정. [3.7 14차](#modding-api) · [0.13](#verification-bundles)

그 밖의 webpj 잔여는 모두 아래 사용자 확인 묶음(UV-1·UV-3·UV-4)이다.

<a id="user-needed"></a>

**사용자 개입이 필요한 항목** (자동 검사 결과로 완료 처리하지 않는다)

- **재개·착수 시점**
  - 재개 상태 — 2026-12-17 중지 뒤 사용자 요청으로 재개해 2026-12-18에 정기 전체 회귀 3종(E2793~E2795)을 마쳤다. 별도 지시가 없으면 [elecpj 순서](#next-elecpj) 3번부터 잇는다.
  - dotnetpj 모딩 착수 — WV-1(WB-MOD-02)은 DN MOD-2~4(WB-MOD-01)가 있어야 한다. dotnetpj의 14차 모딩은 착수 시점을 사용자가 정한다([dotnetpj 사용자 개입 목록](LEFT_JOBS.dotnetpj.md#user-needed)).
  - 기존 Windows PC의 WSL 복구 — 2026-12-14 자원 부족으로 시작에 실패해 2026-12-15 사용자가 복구를 보류했다. Linux 검증 자체는 Debian 예외 호스트에서 E2351에 EL-11-03~05를 마쳤으므로 환경 대기는 해소됐다. 공백 경로 EL-11-08은 해당 Linux에서 자율 진행할 수 있다.
- **결정**
  - D11 조각 회전 대체(WB-LPRC-4·CP-LPRC-5) — 사용자가 대체 방안을 정해 알려 줘야 착수한다. [0.10](#long-press-right-click)
  - 기본값 유지 중인 선택(D-EL-1 elecpj 번들 Git 미추적·Credits AI 문구) — 바꾸고 싶을 때만 지시하면 된다.
- **사용자 확인 묶음**(한 번의 세션에서 처리, 절차와 완료 기준은 [0.13](#verification-bundles) 표)
  - UV-1 웹 직접 플레이 — 공개 배포 주소 첫 방문(WB-UC-02)으로 시작해 튜토리얼 후반(M4-01·02)·캠페인3-2·3-5(M4-03)·사제 훈련 ‘비밀’(M4-04)을 한국어로 진행하며 중간 안내 화면(M4-05)을 보고, 원본 F1·정보 패널의 마나 아이콘(WB-UC-01)과 사용자 제보 2건(전체 보내기·AI 에너지 부족 건설, [0.11](#user-reports-20261210))을 확인한다. 알려 줄 것: 미션별 완료 창·다음 미션 해제·저장과 지적 목록. [M4](#wb-m4) · [3.5](#wb-user-checks)
  - UV-2 Electron 직접 확인 — 편집기 유닛·다리 배치와 저장/재열기(EL-8-03·04, 2026-12-12 지시), 두 elecpj 실행본 LAN 전투(EL-9-41, EL-9-40 절차 준비 뒤). 알려 줄 것: 배치·저장/재열기 결과와 LAN 입장·Start·전투·재접속 결과. [EL-8](#el-8b3b2) · [EL-9](#el-9g)
  - UV-3 문장 검수 — 한국어 문장·용어(M4-06)와 독일어·프랑스어·스페인어 모국어 검수(WB-L13-01~03). 알려 줄 것: 언어별 지적 목록. [3.9](#web-language-expansion)
  - UV-4 물리 표시·음향 — 60/120Hz 등 실제 모니터·모니터 이동/OS 배율·와이드 전투 육안·청취(M5-01~04), Electron 다중 모니터 재실행(EL-5-02)·다른 DPI/두 번째 모니터 선택/복구(EL-6-07). 알려 줄 것: 측정·확인 기록(현재 DISPLAY1 하나). [M5](#wb-m5) · [EL-5](#el-5) · [EL-6](#el-6)
  - UV-5 다른 장치 — 다른 물리 GPU 픽셀·성능(EL-6-03·05), 같은 LAN의 이름 있는 다른 PC(EL-9-33)와 서로 다른 두 PC의 메타 시작 인계(EL-9-65, 예외 호스트 VM 접근이 가능하면 자율), Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02), macOS Apple Silicon에서 `./elecpj/package-mac-arm64.sh`(E2270)와 압축 해제 실행(EL-11-06·07). 알려 줄 것: 장치별 실행·측정 결과. [EL-11](#el-11)
  - UV-6 최종 미션 자연 엔딩 — Final Confrontation을 직접 승리해 엔딩·메뉴 복귀·저장을 확인한다(EL-END-02, 웹도 같이 가능). 알려 줄 것: 화면·입력·저장 결과와 지적. [절차](docs/elecpj-final-ending-2798-20261218.md)
- **자료**
  - 10차 NB 자료 미확정14건(3.7절 10차) — 재현 자료·제보.
  - 지도·지형 회전2/3의 실제 원본 저장 사례(4절) — 해당 fort 자료.

**재개 시 유지할 조건**

- 실제 공격·사제 포획/희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로 진행할 수 있다. 그 외 스테이지의 해당 검사는 사용자 직접 플레이로 남긴다. 단순 진입·일정 시간 대기·생산·건설 검사는 진행한다.
- **2026-12-12 사용자 지시:** 커스텀 맵 편집기에서 유닛이나 다리를 배치하는 검사는 건너뛰고 사용자가 직접 확인한다. 이 제한은 일반 게임의 생산·건설 시험이나 편집기의 다른 조작을 일괄 금지하지 않는다. 해당 검사를 완료했다고 표시하지 않는다.
- Git 상태·현재 테스트/커밋 번호·자료 경로를 다시 확인한다. 원본/CD·기존 fixture·다른 채팅 DN 변경은 보존하고 push하지 않는다. `extracted/`·`webpj/extracted/`의 조사 자료·오라클은 Git 제외로 유지한다. 디스크 부족과 자료 복원은 E1663~E1664에서 해결됐으며 과거 여유 공간을 현재 값으로 사용하지 않는다.
- 실제 OS 완료·소유권·종료를 확인하고 임의 성공값/flag로 대체하지 않는다. 다른 채팅의 TCP 점유 충돌은 OS 오류/점유 상태를 기록한 뒤 새 임시 포트로 재시험하며 그 채팅 프로세스는 종료하지 않는다.
- 전체 회귀와 실제 창 검사는 순차 실행한다. 호스트 번들을 읽는 집중 검사도 renderer build의 clean과 순차 실행한다(E1890의 모듈 부재2건 교정). 집중/연관·lint는 변경 단위마다, 정기 전체는 Electron3단위·웹 Node26 4단위/Node22 8단위 주기(0.5절)다. 중단/실패 검사를 정기 통과로 합산하지 않는다.
- **임시 미러·초안(2026-12-16·17 중지 인계):** `extracted/`의 초안·미러(2026-12-17 인계의 미반영 초안은 대부분 제품에 적용됨, [재개 전 확인](#resume-check))는 Git 제외 임시 자료이며 영속 배포 자료가 아니다. 미러의 일부 디렉터리는 실제 소스에 연결된 junction이므로 어떤 파일을 쓰거나 복사하기 전에 그 파일과 모든 상위 경로의 `LinkType`을 확인한다(E2388 혼합 소스 중단). 정기 전체 회귀 중에는 추적 소스 변경·번들 빌드·다른 전체 회귀·실제 창 실행을 겹치지 않는다.
- `thewarbegins.fort`는 캠페인1-1이고 `tutorial1`의 Fort는 `BridgeTheGap`이다. [식별 근거](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

전체 단계 요약은2절, Electron 완료 묶음은7.4절, 단위별 근거와 재개/중지·회귀 차수 이력은 날짜별 보관본의 머리·0.1·7.4절에 있다: [E2756](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)(E2426~E2756)·[E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)(E2321~E2425)·[E2320](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320)(E2290~E2320)·[E2289](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2289)(E2249~E2289)·[E2248](LEFT_JOBS.webpj.old.md#archive-webpj-20261214-through-wb04-e2248)(E2196~E2248)·[E2195](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195)(E2190~E2195)·[E2189](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189)(E2052~E2189)·[E2051](LEFT_JOBS.webpj.old.md#archive-webpj-20261212-through-wb04-e2051)(E1906~E2051)·[E1905](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)(E1887~E1905)·[E1886](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886)(E1874~E1886)·[E1873](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1873)(E1864~E1873)·[E1863](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)(E1829~E1863)·[E1828](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828)(E1825~E1828)·[E1824](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1824)(E1820~E1824)·[E1819](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819)(E1817~E1819)·[E1816](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1816)(E1773~E1816)·[E1772](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)(E1760~E1772)·[E1759](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759)(그 이전). 각 보관본 머리의 소개 문단이 그때 옮긴 범위(단위 문단·끝난 `[x]` 세부 원문·재검사·정리 기록)를 적고, 이전 보관본은 같은 문서의 날짜별 앵커에서 이어진다. 최근 둘: E2756 보관본은 머리의 2026-12-17 중지 인계와 단위 문단265개·이전 재개 전 확인·0.1 현재 위치와 해결된 실패 검증 행·이전 자율 순서·7.4 A-1의 `[x]` 9줄과 EL-9-32·42 줄·8절 E2425 정리 기록·끝의 CP1472 절을, E2425 보관본은 2026-12-16 일시 중지 인계와 E2334~E2425 단위 문단93개를 담는다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-18 정리 재검사에서도 고정 기준선 `225553df` 대상의 partial/todo는 **0단위 / 0줄**이다(대응표 오류0, 3.6절). 기준선 이후 CPP 변경은3.6절에서 따로 판정하며, CP1465 생산 덱2행은 E2056에서 판정해 현재 판정 필요0행이다(CP1450~1456 9행은 E1907~E2011에서 소비). 튜토리얼 조건 안내·출력 프레임·모딩과 길게 눌러 오른쪽 클릭([0.10](#long-press-right-click), WB-LPRC-1~3 완료 E1906~E1921·4는 D11 보류)·생산 덱 최소2열([WB-DECKCOL-1](#wb-el-deck-columns), E2053~E2056 완료)은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

| 순서 | 단계 | 체크·상태 | 남은 단위 / 줄 | 남은 상위 체크(3.1) |
| --- | --- | --- | --- | --- |
| 1~3 | M1·월드 선행 부품 | 완료 | — | — |
| 4 | 4-A 자료·4-B 적재·4-C 전송·4-R 재기준선 | 완료 | — | — |
| 4 | **4-D Session 조립·Tutorial1 Load/Start** | **85/85, L2·Tutorial 자동 검사 허용 범위 닫음** | 0 / 0 | 건너뛴 공격·포획·희생·승리는 사용자 확인 |
| 5 | 5-A 렌더러·Draw | 46/46 | 0 / 0 | — |
| 5 | 5-B 카메라·HUD·미니맵·커서 | 13/13 | 0 / 0 | — |
| 5 | 5-C 화면 허브·미션 진입 | 6/6 | 0 / 0 | — |
| 6 | 입력·게임 메뉴·경제·건설 | 10/10 | 0 / 0 | — |
| 7 | 전투·의식·AI | 7/7 | 0 / 0 | — |
| 8 | 미션 수명·대본·오디오·도움말 | 8/9 → M4 | 0 / 0 | M4 |
| 9 | 표시 품질·브라우저/OS·배포 | 자동 검증·WB-FR-1~3 완료, 물리 확인 미완료 | 0 / 0 | M5(3.2절) |
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·11·12·15차와 13차6개 언어 구현·자동 검증 끝, 8·9차 웹 제외 → elecpj) | 0 / 0 | 4차 와이드 종합(=M5-03·04)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인·14차 DN 적합성 대조 |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

고정 기준선 `225553df`의 대상1,007단위는 **port 이상1,007(100%; port275·session732), partial/todo0**이다(2026-12-18 재확인). 제외153단위(멀티73·Edit42·호스트37·구판1)를 합쳐 대응표는1,160행이다. 제외153단위와 cpppj root57단위·LAN 분할18단위(`UberReconnect.inc`·`ClientCampaignTransport.cpp`·`NativeLoginPacketReceivers.cpp`·`NativeGameplayPacketReceivers.cpp`·`NativeConstructionPacketReceivers.cpp`·`NativeCarrierPacketReceivers.cpp`·`RawSurfaceStorage.cpp`·`RawProcessHostStorage.cpp`·`SquidFormDispatch.cpp`·`RawSquidDestroy.cpp`·`RawSurfaceReward.cpp`·`RawSurfaceDepend.cpp`·`RawSurfaceGump.cpp`·`RawSurfaceContent.cpp`·`GumpFormHost.cpp`·`DependFormHost.cpp`·`ContentFormLifetime.cpp`·`SquidDestroyLifecycle.cpp`)는 Electron 대응표228행으로 추적한다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이고 오라클 일치의 의미는 아니다(`oracle`0). [판정 근거](docs/webpj-port-map-session-20261123.md)

| 범위 | port / 대상 | partial | todo |
| --- | --- | --- | --- |
| `o/` 월드·규칙 | 573 / 573 | 0 | 0 |
| `client/` 세션·UI·표시 | 433 / 433 | 0 | 0 |
| `zacket/` 내부 미션 전송 | 1 / 1 | 0 | 0 |

### 0.4 기준선과 자료

- **이식 기준선**은 cpppj 제품1313(11.01) `225553df`다. 이후 변경은3.6절에서 판정한다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은E1488에서 추가했다. 별도 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외; 옛 위치 복원 뒤2026-12-04 E1663에서 해시와 고정 시각 검사를 확인했다).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,351항목(구 AI 비교 입력6 포함, E2237 원본 fixture2개 추적 보완, E2383 C++ BYTE 문자열 자료·E2663 채팅 관측 등록)을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. `webpj/www`에 모듈을 새로 추가/분리했으면 Electron 작업 중에도 웹 대응표의 모듈 완전성을 집중 검사한다(E1792의 E1789 동맹 모듈 누락 교정). webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다. **cpppj·elecpj를 실제로 실행할 때(오라클·탐색·smoke 포함)는 먼저 `NETSTORM_USER_DATA`를 `extracted/` 아래 새 경로로 지정해** 실제 사용자 `%USERPROFILE%\Saved Games\Netstorm`(CustomMaps·Editor 카탈로그·`Saves/options.cfg`)을 쓰지 않는다(E2050 첫 cpppj 탐색이 격리 없이 실행돼 434파일·Editor 카탈로그를 만들고 options.cfg를 다시 썼다, [LEFT_JOBS.md D13](LEFT_JOBS.md#decisions)).
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다. **새 남은 항목은 체크 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(다음 빈 번호)으로 등록하고, 검증은 [0.13](#verification-bundles)의 해당 묶음(없으면 새 묶음)에 추가한다. 더 쪼개야 하면 하위 단계를 만들지 말고 같은 깊이의 새 번호 항목으로 나눈다(2026-12-15 재편 규칙).**
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). 최신 결과와 다음 정기 차수는 0.1절 표에서만 갱신한다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** 각 주기는 각각의 마지막 성공 이후 완료한 비회귀 작업 단위만 센다. 다른 프로젝트나 다른 Node 버전의 전체 회귀만 수행한 단위와 그 회귀 결과 기록·커밋은 어느 주기의 작업 횟수에도 포함하지 않는다(2026-12-12 사용자 지시). 회귀와 실질 구현·분석을 함께 끝낸 단위는 해당 구현·분석을 한 번만 센다. 주기 규칙만 정정하는 인수인계 기록도 작업 횟수에서 제외한다. 기존 이력은 이 기준으로 재계산하고 다음 차수는 고정 E번호 대신 남은 작업 수로 표시한다. HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
6. `webpj/www` 소스를 바꾼 단위는 `npm --prefix webpj run lint`를 통과시킨 뒤 `npm --prefix webpj run build`로 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage한다(번들 Git 추적, `tests/bundle-fresh.test.mjs`). 공유 소스를 바꿨다면 `npm --prefix elecpj run build`도 성공해야 한다(elecpj 번들은 Git 제외). 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 실제 Chrome 탭의 원본 아이콘을 시각 확인했고 웹/공통 ICO 바이트 동일과 원본 PE 동일성(E894)을 유지한다. [웹 근거](docs/webpj-favicon-20261119.md). elecpj도 원본 ICO를 favicon·Windows 창에 연결했고 실제 응답 바이트·창16/32픽셀 차이0·제목 표시줄을 확인했다([EL-11e](docs/elecpj-icons-20261201.md)). 실행 파일 PE 아이콘은E1523 EL-11a다.

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="wb-el-deck-columns"></a>

- **생산 덱 최소2열(2026-12-12 공통 사용자 결정, 완료 E2053~E2062):** 유닛 항목 24개 초과 시 최소2열을 보장한다(네 판본 공통, 높은 화면/작은 다리 영역의 원본1열을 개선한 의도적 차이, cpppj는1465). 웹 WB-DECKCOL-1(격자 규칙 E2053·Chromium 경계/클릭 E2054·패널 재배치와 웹 대응표 `InventoryGump`·`RawProductionControls` 두 행 E2056)과 Electron EL-DECKCOL-1(편집 실제 창 E2057·E2060, 일반 게임 24/25/48과 단독 로그인 수신기 오류 수정 E2062)이다. 공유 `inventory-gump.js`는 E2050 셀 높이 규칙 대신 `minimumTwoColumns`(유닛 덱만)를 쓰고 Electron 편집 다리 칸 동기화(`syncBridgeSlots`)는 유지한다. 세부 ID·체크 원문은 [E2189 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189)·[E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195). [공통 규칙](docs/production-deck-columns-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) · [일반 게임](docs/elecpj-solo-login-deck-2062-20261212.md)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다(E896, [구현·검증](docs/webpj-korean-galmuri11-20261117.md)). 12px 설계 격자, 숫자·영문·공백은 원본 비트맵 글리프, 한글 기준선 `max(원본, 배율×11)`, 굵은 글꼴에 없는 8,271자는 일반 갈무리11 대체, 게임 안 글자는 브라우저 글꼴 설정과 무관한 고정 크기다(E1244·E1254·E1259~E1261·E1288, [12px 격자](docs/webpj-korean-glyph-grid-20261123.md)). 전역 번역 누락 재점검은 E1485에서 했다(사람 문장 검수 완료를 뜻하지 않음, [근거](docs/webpj-global-korean-audit-20261128.md)).

- **사용자 결정:** 굵기는 보통체 유지(2026-11-23), 고해상도 글자 층 미도입(2026-11-24). cpppj와 다르게 둔 점은 근거 문서에 있다. elecpj는 같은 코드·같은 글꼴 파일을 쓰되 글꼴을 배포판 `fonts` 폴더에서 읽으며, 일본어도 웹의 Google Fonts 대신 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf`를 쓴다(E1508, AGENTS elecpj 항목과 `309ffd034` 공통 글꼴 줄, 7.5절 D-EL-4).

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**완료(WB-TUT-1~4, E1386~E1389).** 공식 Tutorial1~6/40단계의 다음 조건을 우측 하단에 표시하며 진행/승패를 바꾸지 않는다. 39키는 6개 언어 모두에 있다. 후반 목표 수행은 사용자 확인으로 남긴다. [공통 계약](docs/tutorial-objectives-porting-20261127.md) · [검증](docs/webpj-tutorial-objective-verification-20261127.md)

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**완료(E1503).** 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 바꿨다. 기본이 유일한 유효 모드이며 원본10.78 내부75 기준 일정을 유지하고, 향상은 잠금 문구와 비활성 행으로 표시한다(설정·백업·직접 Tell 우회 차단). 물리 주사율별 결과는 M5-01(옛 M5-a)이다. [공통 계약](LEFT_JOBS.md#output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md)

<a id="long-press-right-click"></a>

### 0.10 사용자 추가 요구 — 길게 눌러 오른쪽 클릭(WB-LPRC-1~4·EL-LPRC-1~2, 2026-12-06 등록·WB-LPRC-1~3·EL-LPRC-1·2a 완료 E1906~E1924)

**2026-12-06 사용자 요청(네 판본 공통).** 오른쪽 버튼을 쓸 수 없는 환경(터치스크린, 제스처 지원 브라우저 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 기본 켜짐, 기준 기본1.5초·0.5초 단위1.0~3.0초이며 설정은 메인 메뉴 Options에만 둔다(게임 중 Options 제외). 대상은 ① 월드(편집 포함, elecpj는 메타맵도) 객체 ② UI 오른쪽 클릭(버튼 도움말·생산 메뉴 아이콘 정보 등)이다. ③ 조각을 든 상태의 회전은 변환하지 않으며, 그 대체 방안은 사용자가 나중에 결정해 알려 줄 때까지 보류한다(D11, [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)). 오른쪽 대상 위 왼쪽 누름은 판정 동안 보류했다가 뗄 때 실행한다(사용자 수용). 확정값(키 `longPressRightClick`·`longPressRightClickMs`·이동 허용치8논리픽셀 등)과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절에 있다. cpppj가 [CP-LPRC-1~4](LEFT_JOBS.md#long-press-right-click)를1450~1456에 완료해 **선행이 충족**됐다(CP-LPRC-5는 D11 보류). 2026-12-11 사용자 결정으로 바로 다음 작업이 되어 **E1906~E1924에서 웹 WB-LPRC-1~3과 Electron EL-LPRC-1·2a를 마쳤다**(남은 것은 메타맵 EL-LPRC-2-01(옛 EL-LPRC-2b)과 D11 보류 WB-LPRC-4). 공유 소스를 바꾸므로 webpj·elecpj 양쪽 검사를 통과해야 한다.

- **완료(E1906~E1924).** WB-LPRC-1 설정·메인 Options(두 키·Reset All 기본값·토글/시간 행·한국어, 게임 중 ESC Options 미노출, E1906~E1907) · WB-LPRC-2 Pointer Events 변환(상태기계·대상 조회·물리 허브/폴링·모바일, E1908~E1911; WebMCP 합성 DOM·직접 큐는 변환하지 않음) · WB-LPRC-3 검증(회귀·고정 시각 L2/L3 E1912, 월드12종·UI3종 실제 세 입력 E1913~E1921) · EL-LPRC-1 `options.cfg` 양방향·실제 창 Reset All(E1922) · EL-LPRC-2a(E1923~E1924, 아래). 자연 생성 크리스탈·실물 모바일/iOS 터치는 M5 사용자 확인이다. 세부 ID와 체크 원문은 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195)·[E2189 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189) 0.10절. [설정](docs/webpj-long-press-settings-1906-20261211.md) · [물리/폴링](docs/webpj-long-press-input-1910-20261211.md) · [회귀](docs/webpj-long-press-regression-1912-20261211.md) · [Electron 설정](docs/elecpj-long-press-options-1922-20261211.md)

- [ ] **WB-LPRC-4 조각 회전 대체(D11 보류 — 사용자 결정 통보·CP-LPRC-5 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)과 같다(elecpj는 공유 소스로 포함).
- [x] **EL-LPRC-2 Electron 전용 경로(E1923~E1924·E2771).** 편집기·직접 큐(2a)와 메타맵(EL-LPRC-2-01) 실제 창 확인을 마쳤다.
  - 완료: EL-LPRC-2a 편집기·직접 큐(E1923~E1924; EL-LPRC-2a1 로그인 표시기·편집 이름 창의 원래 왼쪽 사건·물리 변환기 독립과 로그인 수정 키 교정 · EL-LPRC-2a2 계약 2.7절 편집3종 객체 메뉴·생산 정보 메뉴의 우클릭·마우스/터치 길게 누르기). [2a1](docs/elecpj-long-press-direct-queue-1923-20261211.md) · [2a2](docs/elecpj-long-press-editor-1924-20261211.md)
  - [x] **EL-LPRC-2-01 메타맵 길게 누르기**(E2771) — 실제 내장 서버 메타의 바다 항해·챌린지 링·참가자 섬 3종에서 우클릭과 같은 메뉴를 확인했고, 빈 바다 판정 누락을 고쳤다. [근거](docs/elecpj-meta-interaction-2772-20261218.md)

<a id="user-reports-20261210"></a>

### 0.11 사용자 제보 2건 — 전체 보내기·AI 에너지 부족 위치 건설 (WB·EL, 2026-12-10 등록, E1875~E1884 완료)

**2026-12-10 사용자 제보(webpj에서 확인)와 결과.** ① 다른 플레이어에게 스톰파워를 보내는 메뉴 중 "전체 보내기"(All)가 동작하지 않았다. ② 적 인공지능이 에너지 공급원(제네레이터·신전 등)이 부족한 위치에도 건설했다. 코드 경로·재현 틀·완료 기준은 [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)을 따른다. cpppj 쪽은 [CP-SENDALL·CP-AIPOW·CP-MODSP-1](LEFT_JOBS.md#user-reports-20261210)(CP1458~1462 완료), dotnetpj는 [DN-SENDALL-1·DN-AIPOW-1](LEFT_JOBS.dotnetpj.md#user-reports-20261210)(DN 맨 뒤)이다. 체크별 원래 범위·완료 기준 원문은 [E1886 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886) 0.11절에 있다.

- 완료: WB-SENDALL-1·WB-SENDALL-2(E1875; 미션 All 항목 `Tell` 인자의 정적 토큰 `0x005cad98`을 웹이 해석하지 않은 이식 결함, cpppj는 [CP1458](docs/exe/cpp-sendall-1458-20261210.md) 정상) · WB-AIPOW-1·WB-AIPOW-2(E1876; 저장 후보 실행의 최종 TYPE·좌표·owner 에너지 재검사를 CP1459 확인과 사용자 승인으로 CP1460처럼 `raw-ai-drop-actions.js`·공유 Session에 반영) · WB-AIPOW-3(E1878; D12 `raw-ai-collectors.js` `placeInHome` 공급 검사) · WB-MODSP-1(E1880; `modding/mod-game-host.js` 공개 SP 사본 정규화) · WB-L3-1(E1881~E1884; 고정 시각 L3 기존 실패9건의 첫 깨짐·비교 조건·허용 재생 구간 고정) · EL-SENDALL-1·EL-AIPOW-1(E1877)·EL-AIPOW-2(E1879)의 Electron 실제 창 확인. 수치·L3 사례 이름·세부 링크는 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 0.11절. [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [저장 후보](docs/webpj-ai-energy-recheck-1876-20261210.md) · [Electron 확인](docs/elecpj-user-reports-1877-20261210.md)
- 남은 한계: 사용자 제보 장면 자체는 재현하지 않았다(E1876 기록). 2026-12-11 사용자가 웹에서 직접 확인하기로 했다(결과를 받으면 새 단위로 판정한다). CP1460·1461 에너지 검사로 AI 결정론 결과가 원본과 달라지는 것은 승인된 차이로 기록한다(공통 계약). WB-L3-1에서 자동 재생하지 않은 튜토리얼 후반(공격/포획·희생·승리)은 3.1절 M4 사용자 확인이다.

### 0.12 사용자 제보 — 왼쪽 덱 하단 외관 차이 (2026-12-14)

- [x] **EL-DECK-VISUAL-1은 dotnetpj 결함으로 판정·DN에서 수정(2026-12-14), WB·EL 코드 변경 없음.** 사용자가 문제를 본 창은 병행 중이던 DN 시험 실행(`dotnetpj/.../Netstorm.exe --ui-script`)이었다. 수정과 남은 확인은 [DN-DECK-VISUAL-1·2](LEFT_JOBS.dotnetpj.md#dn-deck-visual)에 있다. E2289의 Electron 관찰은 [분석 문서](docs/elecpj-hud-minimap-diagnosis-2289-20261214.md#dn-finding)에 남긴다. 67h HUD 재생성 뒤 다시 도킹하지 않는 것은 cpppj 코드(`UberHud.inc` `InstallHud`: 첫 World 대여만 모드3)와 같아 결함 항목으로 두지 않는다(실제 67h 화면 대조는 안 함).

<a id="verification-bundles"></a>

### 0.13 검증 묶음과 새 작업 ID (2026-12-15 E2320 뒤 정리)

남은 체크는 **깊이 2단계**(상위 `EL-n`·`M4`·`WB-…` 또는 M5 목록 → 작업 항목)와 **평면 ID `<상위 ID>-NN`**(상위마다 두 자리 일련번호, 다음 빈 번호로 추가)으로 적는다. 항목 표지는 [구현]·[검증]·[판정]·[문서]·[사용자]·[장치]이고, 검증은 아래 묶음에 모아 **같은 실행 환경·도구·입력으로 한 번에** 확인한다. 묶음 실행 중 결함이 나오면 해당 항목에서 고치고(구현 단위로 셈) 같은 묶음 입력으로 다시 확인한다. 옛 ID(`d2a3c2c2c2b`·`i3a2d2b2b3c3b2b3b2b2b9`·`EL-9e3c1i`·`EL-6a1b8b1`·`EL-9e4c6b2` 등)는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 새 ID·묶음·상태를 찾는다. 실제 게임·원본·cpppj·Electron 창 실행은 AGENTS 확인 규칙(예외 호스트는 자율)과 `NETSTORM_USER_DATA` 격리를 따른다.

**자율 검증 묶음(EV: elecpj, WV: webpj)**

| 묶음 | 포함 항목 | 한 번에 할 절차(도구) | 완료 기준 | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| EV-1 같은 입력 재생·나머지 전역 | EL-9-01(E2323)·43~45·47~50·52(완료)·EL-9-02~05·46·51·64(남음) | 실제 C++ 세 창 입력 fixture(원격 수입 `elecpj/tests/fixtures/cpp-lan-socket-input-e2303`, 표면 목록 `cpp-lan-socket-input-e2374`, 청크 `cpp-lan-socket-input-e2396`; 수집 `elecpj/tools/cpp_remote_income.py`, 보존 `pack-cpp-lan-socket-fixture.py`의 `--client-globals`·`--game-aux*`·`--session-event`·`--income-allocation` 등 관측)를 `elecpj/tests/cpp-runtime-crt-start.test.mjs`의 JS 세 Client 재생으로 끝까지 진행하고, 같은 begin/settled 관측 시점에서 Gameplay·표면/청크·State/Registry·Player/Fort/UI 전역과 Gump 보고(`cpp-lan-gump-reports-e2396`)를 함께 비교한다. 관측이 없는 전역은 C++ 수집 관측을 늘린 한 번의 재수집으로 묶는다. 2026-12-17 현재 NSInfo HUD는 제품 공장까지 옮겼으나(E2541~E2574) E2396 재생 host begin serial은 JS832/C++868로 실패하며 차이는 NSInfo 생성 이전 단계부터 있다(E2563~E2568). EL-9-64로 첫 차이 단계를 판정한 뒤 EL-9-51로 다시 대조한다 | 전체 Session·관측 전역·Gump 보고 차이0 또는 원인 판정과 필요 전역(E2258 범위 목록)의 같은 입력 대조 기록(차이 임의 보정·성공 주입 없음) | 없음(진행 가능) | 자율 |
| EV-2 새 C++ 세 창 수집: 다른 시작·자연 Deck·Factory 조합 | EL-9-06~10 | EL-9-09로 조합을 정한 뒤 다른 시작 상태(첫 SP 읽기/쓰기 순서)·항목 있는 자연 저장 Deck·Factory/상태 조합을 한 번의 새 실제 C++ 세 창 수집 계획(`capture-cpp-lan-scene.py`·`finish-cpp-lan-scene.mjs` 전체 장면, `cpp_remote_income.py` 계열 입력 수집)에 넣고 같은 입력 JS 재생으로 대조한다 | 항목별 무시0/차이0 또는 원인 판정(합성 Deck 없음) | EV-1(재생 경로·관측기 확정) | 자율 |
| EV-3 재접속 세 Client C++↔JS | EL-9-11~15 | 호스트 끊김→선출 인수/원격 재입장 장면을 실제 C++ 세 창에서 MOD 끔/켬 두 구성으로 수집하고(초안 `extracted/lan-battle-reconnect-three-draft-1903.mjs`를 i3a1 시간 소켓 검사와 합침) 같은 입력 JS 세 Client로 재생한다 | 항목별 차이0 또는 원인 판정, 포트/수명 반납(차이 임의 마스킹·성공 주입 없음) | EV-1의 재생 장치, EL-9-13은 EL-9-17 | 자율 |
| EV-4 실제 로컬 TCP 메타 두 앱 | EL-9-17~27·55~63의 실제 장면 기준·EL-9-28~30·65·EL-LPRC-2-01 | 내장 서버의 개발/배포 두 앱으로 메타 진입·표시·참가자/전투 목록·항해·챌린지 링 우클릭·길게 누르기3종·메타 진입 전체 저장/State 인계를 한 세션군에서 관측한다(`smoke-multiplayer-lobby.mjs`·`packaged-test-session.mjs` 계열 실제 창 도구) | 항목별 기준과 Client 종료0·포트 반납 | EL-9-19·21·25·27·29·30 구현(나머지는 E2787까지 완료) | 자율 |
| EV-5 실제 elecpj 두 창 LAN 잔여 | EL-9-31·34·35·36·54·EL-5-01(EL-9-32·42는 E2753·E2751/2752, EL-9-66·67은 E2796 완료) | 개발/새 배포 두 실행본(`smoke-lan-battle-start.mjs`·`packaged-test-session.mjs`·`native-test-window.mjs`)으로 검색34/35 재송신·만료·실패·중복·재시도, Start 직후 Fort 준비 순서, 전투 중 주문 자연 획득, 대기실 취소 뒤 같은 포트 재할당(E2444 Winsock 10048)을 관측하고 모든 종료 시간을 기록한다 | 항목별 기준. EL-5-01은 EV-5~EV-7의 실제 창 종료 기록으로 원인 구분 | 없음 | 자율 |
| EV-6 cpppj 교차 접속 | EL-9-38·39 | 현재 CPP 제품 R.exe/Netstorm.exe(격리 사용자 자료)와 elecpj 내장 서버/Client를 서버 선기동·Client 선기동 두 순서로 교차한다 | 순서별 검색·입장·Start 결과 | EV-5(검색 마감) | 자율 |
| EV-7 멀티 버그 재현·수정 | EL-10-01~07 | NB별 재현 시나리오를 두 창(필요하면 C++ 대조)으로 한 번에 수집해 재현/미재현을 판정하고 결함은 고친 뒤 같은 시나리오를 다시 실행한다. 공격·포획 등 사용자 제한 검사에 걸리는지 먼저 확인한다 | 건별 재현/수정 검사 | EL-9 A~E 묶음 | 자율 |
| EV-8 대응표 정적 판정 | EL-9-16(EL-9-37은 E2325, EL-8-05는 E2758 완료) | `npm --prefix elecpj run port-map`·Electron 대응표 base/note·단위 문서의 행별 판정(창 실행 없음) | 행 판정 기록 | EL-9-16은 EV-3 | 자율 |
| EV-9 FSR·표시 품질(이 PC AMD) | 완료(E2759·E2760) | C++ FSR 검사기(`elecpj/tools/fsr-image-oracle`)와 `compare-fsr-image.py`·`probe-fsr-gather.mjs`로 SwiftShader 4K 잔여·다른 실제 장면을 대조하고, 같은 실행 묶음에서 `smoke-fsr-mission-frames.mjs`로 전투 장면 연속 프레임, 별도 프로세스 WebGL2 미지원 시작은 E2407에서 완료했다 | 항목별 기준(임의 마스킹·표시 호출 횟수만의 합격 없음) | AA 항목은 EL-6-08·09 구현 | 자율 |
| EV-10 Linux 실행 | EL-11-03~05 완료(E2351)·EL-11-08 남음 | Debian에서 새 ZIP·Python7/7·실제 이름공간 제한/실패133·두 권한 조치 뒤 기본 Wayland 실행·X11 아이콘 차이0을 확인했다. 남은 것은 setuid 도우미의 공백 경로 제약 해결·같은 제한에서 재검사다 | 각 확인 기록(`--no-sandbox` 우회 없음) | Linux 실행 환경 있음, 호스트/시험 데이터 격리 유지 | 자율 |
| EV-11 원본 10.78 편집기 관측 | EL-8-01·02(완료, E2790 일치 판정) | 원본 편집기(`originals`, analyzeManager 또는 직접 조작, 격리 사용자 자료)를 같은 맵·위치로 한 번 띄워 간헐천 저장 소유자/중립화와 회복 주문 저장/로딩을 함께 관측하고 Electron 쪽 `smoke-editor-geyser.mjs`·`smoke-editor-spell.mjs` 결과(E2138~E2144)와 비교한다 | 일치 또는 차이 판정 | 없음 | 자율(예외 호스트) |
| EV-12 최종 보안 재감사 | EL-12-01(완료, E2791) | CSP·IPC/preload·권한·외부 접속 문서를 다시 감사하고 E2175~E2179 실제 창 검사(`smoke-csp-policy.mjs`·`smoke-navigation-policy.mjs`·`smoke-permission-policy.mjs`)를 재실행한다 | 최종 감사 기록 | EL-6·8·9·10·11의 남은 자율 항목 | 자율 |
| EV-13 Electron 엔딩 경로 | 완료(EL-END-01, E2798) | 개발·새 Windows x64 ZIP에서 4:3·16:9·16:10·FSR·전체화면, 확인·종료 입력, 파일 저장·재실행(`smoke-final-ending.mjs`) | [E2798](docs/elecpj-final-ending-2798-20261218.md) | CP-END-1·2, WB-END-01 | 자율 |
| WV-1 DN–WB 모드 적합성 대조 | WB-MOD-02 | DN 결과와 공통 적합성 입력(`shared/modding/v0/conformance`)의 정규화 출력·RNG·수학 비트를 대조한다 | 일치 또는 계약 문서 판정 | WB-MOD-01(DN MOD-2~4, 착수 시점 사용자 결정) | 자율(선행 뒤) |
| WV-2 공유 엔딩 경로 | 완료(WB-END-02, E2797) | 단위5·Chromium e2e7(영/한 × 3화면비)·웹/Electron 전체·lint·번들·대응표 관문 | [E2797](docs/webpj-final-campaign-ending-2797-20261218.md) | CP-END-1·2, WB-END-01 | 자율 |

**사용자 확인 묶음(UV: 사용자·물리 장치, 자동 검사로 완료 처리하지 않음)**

| 묶음 | 포함 항목 | 한 번의 세션에서 할 일 | 알려 줄 결과(완료 기준) | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| UV-1 웹 직접 플레이 | WB-UC-02·M4-01~05·WB-UC-01·0.11 제보 2건 | 공개 배포 주소를 처음 방문해 시작 화면을 보고, 한국어로 튜토리얼 후반·캠페인3-2·3-5·사제 훈련 ‘비밀’을 진행하며 중간 안내를 보고, 원본 F1·정보 패널의 마나 아이콘과 전체 보내기·AI 건설 위치를 확인한다 | 미션별 완료 창·다음 미션 해제·저장, 화면·지적 목록 | 없음 | 사용자 |
| UV-2 Electron 직접 확인 | EL-8-03·04·EL-9-41 | 편집기에서 유닛·다리를 배치해 저장/재열기하고, EL-9-40 절차로 두 elecpj 실행본 LAN 입장·Start·전투·재접속을 한다 | 배치·재열기 결과와 LAN 확인 결과·지적 | EL-9-41은 EL-9-40 | 사용자 |
| UV-3 문장 검수 | M4-06·WB-L13-01~03 | 한국어 문장·용어와 독일어·프랑스어·스페인어 문장을 모국어 화자가 검수한다 | 언어별 지적 목록(반영은 새 단위) | 없음 | 사용자 |
| UV-4 물리 표시·음향 | M5-01~04·EL-5-02·EL-6-07 | 60/120Hz 등 실제 모니터·두 번째 모니터·OS 배율·스피커 앞에서 웹 기본 표시/속도·모니터 이동·와이드 전투·청취와 Electron 다중 모니터 재실행·다른 DPI 선택/복구를 확인한다 | 측정·확인 기록 | 없음 | 사용자·물리 장치 |
| UV-5 다른 장치 | EL-6-03·05·EL-9-33·65·EL-11-01·02·06·07 | 다른 GPU에서 FSR 대조·성능, 같은 LAN의 이름 있는 다른 PC에서 Player 메뉴 이름 입력, Windows/Linux ARM64와 macOS Apple Silicon에서 패키징·압축 해제 실행 | 장치별 실행·측정 결과 | EL-9-33은 EL-9-32 | 사용자·장치 |
| UV-6 최종 미션 자연 엔딩 | EL-END-02(Electron)·웹 자연 완주 확인 | 실제 Final Confrontation을 승리해 메시지 확인 → 엔딩 → 종료 후 메뉴 이동·저장 재실행을 승인된11.01 흐름으로 확인한다(원본과의 완전 일치 불필요). Electron 절차는 [E2798](docs/elecpj-final-ending-2798-20261218.md) | 각 제품의 자연 완주·표시/복귀·진행 보존 기록 | 없음(WB-END-01·EL-END-01 완료) | 사용자 |

<a id="final-campaign-ending"></a>

### 0.14 최종 미션 승리 후 엔딩 — webpj·elecpj(WB-END·EL-END, 2026-12-18 사용자 결정 반영)

**11.01 확정 요구·webpj/elecpj 구현·자동 검증 완료(E2797·E2798), 사용자 자연 완주만 남음.** 사용자가 **원본10.78과 달라도 `Final Confrontation 승리 → 승리/미션 종료 메시지 확인 → 게임 화면 전체 엔딩 호출 → 엔딩 종료 → 메인 메뉴 이동`**을 네 판본 모두 적용하기로 결정했다. 원본과의 승인된 의도적 차이며 [공통 결정·근거·완료 기준](docs/final-campaign-ending-1473-20261218.md)·[CP-END-1~3](LEFT_JOBS.md#final-campaign-ending)을 따른다. 원본10.72/10.78 대본·승리 GIF 동일성과 실제 원본 연출 미확정은 참고로 유지하고 **원본 연출 확인은 구현 선행 조건에서 제외한다.** 승인된11.01 세부 계약·CPP 연결을 기준으로 진행하며 기존 순서/시험 제한은 유지한다. 고정 기준선 이식 잔여0·일반 승패 배경·1-1 승리는 최종 엔딩 완료의 근거가 아니다. EL 상위14개 진행률에 별도 항목을 더하지 않는다.

- [x] **WB-END-01 공유 엔딩 흐름 구현 [구현](E2797).** 승인된11.01 계약에 맞춰 최종 승리 메시지 확인 입력에서 엔딩을 한 번 호출하고 엔딩이 끝난 뒤 메인 메뉴로 이동한다. 완료 진행(localStorage)을 보존하며 일반 미션·실패·중단·재시작·스커미시/LAN에는 적용하지 않는다. 웹은 OS 전체화면 전환 없이 게임 표시 영역에 적용하고 Electron도 같은 공유 흐름을 쓴다. `core/final-campaign-ending.js`와 `netstorm.js` 결선, 자산 `d/victory.gif`. [근거](docs/webpj-final-campaign-ending-2797-20261218.md)
- [x] **WB-END-02 공유 흐름 검증 [검증, WV-2](E2797·E2799).** 집중/연관 검사와 영어/한국어·4:3/16:9/16:10 브라우저 표시·확인/종료 입력·반납·저장 재로딩을 확인하고 웹/Electron 양쪽 검사·빌드·번들 관문을 통과한다. 엔딩 종료 전에 메인 메뉴가 표시되지 않아야 한다. 자연 승리의 승인된11.01 흐름 확인은 UV-6으로 구별하며 원본과의 완전 일치를 요구하지 않는다.
- [x] **EL-END-01 Electron 호스트 적용·검증 [구현·검증, EV-13](E2798).** WB-END-01 공유 흐름을 실제 Electron 개발/배포 경로에 연결해 창/전체화면·지원 화면비·FSR 표시와 엔딩 종료 후 메뉴 이동·완료 파일 저장/재실행을 확인한다. 사용자 폴더를 격리하며 공유 코드에 Electron 전용 코드를 넣지 않는다. 기존 EL-SPV-1(1-1 승리)과 별개다. 개발·새 Windows x64 ZIP × 영어/한국어 통과(판정 입력으로 만든 승리). [근거](docs/elecpj-final-ending-2798-20261218.md)
- [ ] **EL-END-02 Electron 자연 완주·11.01 엔딩 확인 [사용자, UV-6].** 실제 최종 승리 뒤 메시지 확인 → 게임 화면 전체 엔딩 → 종료 후 메인 메뉴 이동·완료 저장을 확인한다. 원본10.78/10.72와의 완전 일치는 완료 조건이 아니며 결과 주입/이전1-1 승리는 자연 완주를 대신하지 않는다. **선행(EL-END-01) 완료. 사용자가 최종 미션을 직접 승리해야 하며(AI 자동 승리는 1-1~1-5·스커미시만 허용) [확인 절차](docs/elecpj-final-ending-2798-20261218.md)를 준비했다.**

<a id="multiplayer-cancel-return"></a>

### 0.15 멀티플레이어 선택 화면 취소 복귀 — Electron 전용(2026-12-18 사용자 제보 등록)

**EL-9-66·67 완료(E2796, 2026-12-18).** 메인 메뉴 → Multiplayer 선택 화면의 Cancel이 `LeaveBattle(2,2)`를 거쳐 정상 메인 메뉴(State3)와 버튼 입력을 복원한다. 검증 중 찾은 LAN 선택·대기실의 한글 `취소` 단추 누락(Native HTML 확장 문자 분기 이식 누락)도 고쳤다. 영어·한국어 × 개발/새 ZIP 실제 창 통과. 대기실 취소 뒤 포트 재할당 문제 EL-9-54는 별개로 남는다. [E2796](docs/elecpj-multiplayer-cancel-2796-20261218.md) · [공통 요구](LEFT_JOBS.md#multiplayer-cancel-return)·[DN 후속](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return).

## 1. 범위와 유지되는 결정

- **범위.** webpj는 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, Edit·커스텀 맵·User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외하며, 그중 AGENTS가 정한 것은 elecpj가 맡는다(7절). 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다(EL-2c 확장 지점도 미등록이면 같은 오류라 웹 동작은 그대로). 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(번들 Git 추적, `www` 폴더를 그대로 배포). 번들 없는 디버그 페이지는 `www/debug.html`이다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다. **`webpj/www`는 elecpj를 import하지 않는다**(`webpj/tests/elecpj-separation.test.mjs`).
- **시간·입력·수명.** 시작 입력에서 오디오를 활성화한다. 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락은 영어로 대체하고(6개 언어) 미션 문구는 cpppj 확정본을 기본으로 삼는다.
- **외부 링크.** Tell/도움말의 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다(elecpj는 같은 세 프로토콜만 OS 기본 프로그램으로 연다). [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(3-3·3-4는 2026-12-07 사용자 보고)와 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 캠페인3-2·3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 후속 검증에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다(elecpj 포함).

## 2. 완료 범위 요약

행마다 대표 근거만 남겼다. 행별 세부·근거 링크 원문은 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 2절에 있다.

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c | 시작·메뉴·설정/진행·도움말·언어/제품 표기, 자산/TAFF/Fort 조회, SID·난수·Kernel·Form/Process 공통층. [기반과 단위 링크](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E1~E328 | 월드 규칙 부품, 자료·타입 표, Fort·지형·섬과 단독 미션 전송 앞단. [순서 3 및 4-A~4-C](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E329~E632 | 이동·비행·전투·의식 선행 부품, 렌더러·Gump·카메라/HUD, 제품 1313으로 재기준선, typed Session 생성자. [선행 부품과 재기준선](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E633~E801 | typed `Load()`·Login/Ready·Start, 출하 스크립트 32종의 Fort 로그인, 사제·골렘·벌룬 이동과 워크샾 완공, Session 카메라·입자·튜토리얼 게이트, World 입력. [typed Load](docs/webpj-session-load-20261118.md) · [Start](docs/webpj-session-mission-start-20261118.md) |
| E802~E950 | 입력 클릭·GameWorld 프레임·운반 유닛 도착·워크샾 완공, Session 덤프와 오라클 시나리오, 앱 Guide·State7·Gump 루트·팔레트·입력 큐·TextEntry/IME·갈무리11, Reset All, 하위 경로 배포. [E1081 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261120-through-wb04-e1081) |
| E951~E1339 | 미션 앱 프레임·브라우저 입력/카메라, 31개 미션·데모·스커미시, 생산·건설·객체/게임 메뉴·승패 흐름·도움말, 한국어, HUD 도킹·채팅 창, partial 34→0행(E1328), 고정 시각 L2·Tutorial1~3 L3, webpack 번들. [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) |
| E1340~E1505 | Tutorial5·6 허용 구간·캠페인16개 L3, WebMCP·튜토리얼 조건 안내·자동 허용 승리·스커미시/Outpost·모딩·6개 언어·출력 프레임·사제 훈련 완료 기록. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) |
| E1506~E1602 | Electron EL-0~4·EL-5 기본 기능·Windows 패키징/아이콘, Edit 진입·저장·CPP 양방향 열기·편집 입력. [계획](docs/elecpj-plan-20261201.md) · [교차 열기](docs/elecpj-fort-cpp-cross-20261202.md) |
| E1603~E1721 | 타이틀 RGB·아크 스파이어 예외, Edit 로딩/섬/지형·Test Battle·시나리오·특별 복귀, EL-9a 서버·EL-9b 전송/수명, 종료 진단·검색/내부 서버/36·38 접속. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) |
| E1722~E1796 | LAN 검색·접속·일반 전투 시작 앞단(EL-9c·EL-9e1): 검색34/35·로그인·LAN 옵션, 전체 Native 저장·Fort/서버 선택·State6·Connect0, 대기실과 두 앱 입장/취소, 일반 전투 완료 규칙·State7·Login·Fort·섬(CP1448 reader 관문 교정)·Native Join, 제품 Start 경로, Native 로그인 수신. [두 앱 입장](docs/elecpj-multiplayer-menu-1762-20261205.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md) |
| E1797~E1849 | Native 장기 송신과 제품 활성화: 송신 장치·장기 Form 부모·기본 Regular 87/87VT, World 소비·Client 장기 장치·Native Session 결선, 제품 설치·guard·실제 루프백7Ah·두 World/Ready·Session/건설 위임, MOD 전투, 두 앱 Start 제품 기준(한 프로세스 두 Client). [기본 Regular](docs/elecpj-default-regular-1824-20261207.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) |
| E1850~E1905 | 저장·복구·재접속 제품 배선(EL-9e2·EL-9e3): 전투 주기/서버 장애 저장, 복구 캡슐·저장소·세션 묶음·읽기 판정, checkpoint 거래·재접속 결정/인계, State15 인수·원격 게시·거절 Tell, 세션 반납·출하 복구·LAN MOD 수명·재접속 입력·감시 Poll, 전체 복원 앞부분(E1852~E1854 번호는 쓰지 않음, 형식 밖 커밋 `322d1a9c6`). [세션 묶음](docs/elecpj-lan-recovery-session-1862-20261209.md) · [출하 IPC](docs/elecpj-remote-recovery-1889-20261211.md) · [63h 복원](docs/elecpj-reconnect-receive-1902-20261211.md) |
| E1875~E1884 | 사용자 제보 2건·D12·MOD SP(0.11)와 고정 시각 L3 기존 실패9건의 첫 깨짐 확정·비교 조건/허용 재생 구간 고정(WB-L3-1, 제품/CPP 자료 불변). [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [수송 유닛](docs/webpj-ai-collector-energy-1878-20261210.md) |
| E1906~E1924 | 길게 눌러 오른쪽 클릭(0.10): 설정·6개 언어, 상태기계·대상 조회·Pointer Events/폴링, 모바일 터치, 회귀·허용 L2/L3, 월드12종·UI3종 실제 세 입력, Electron `options.cfg` 교차·직접 큐·편집 창. [물리/폴링](docs/webpj-long-press-input-1910-20261211.md) · [크리스탈](docs/webpj-long-press-crystal-1921-20261211.md) |
| E1925~E1975 | Native 건설·Carrier 장기 결선(옛 EL-9e3c1i3a2b·c): 현재 Player 비용/Bounds·World 없는 장기 본체, Client 장치·전역·Runtime/Session 대여, 장기 배치/난수/보상/영역/신전 상승, 제품 장치·owner·Session 자동 대여·선행 guard·배치/보충, Carrier15F. [본체](docs/webpj-construction-body-owner-1930-20261211.md) · [Session 대여](docs/webpj-construction-session-runtime-1940-20261211.md) |
| E1976~E1990 | 한 프로세스 두/세 Native Client: 초기 배치·선출 인수·원격 입장, SP·시각·TCP 재bind·압축 객체·지형 캐시·비영 seed·+42·난수9,124호출 C++ 대조, 복구 실패 로그 누락 수정과 복구 캡슐·`.lan`·Client 판정 C++ 교차. [선출](docs/elecpj-three-client-election-1978-20261212.md) · [난수](docs/elecpj-reconnect-random-trace-1986-20261212.md) |
| E1991~E2004·E2014~E2020 | 실제 두 Electron 창 LAN: 비동기 Poll 재진입·시각 역행 수정과 개발/배포 Start, 이동·원격 화면·신전 건설·생산·완공·Player 메뉴 로컬 이름·시험 주문/치유와 배포본 재검증, 호스트 장애 인수·섬 사제 중복 생성 수정·재접속 비동기 설치/미니맵 crop 수정과 개발/배포 Yes 재접속. [Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [건설](docs/elecpj-lan-construction-1995-20261212.md) |
| E2005~E2012·E2030~E2048 | 세 Client 동일 조건 C++ 부분 대조(초기 풀50BYTE·+4 링크·종속 ProcessForm/Regular 부착·종속 목록 C++ 순회·부착 프레임·지형 캐시·CRT/재시드·생성기·전투 난수·덱 열기 난수·실제 Deck 입력·빈 Deck C++ 로드·TEST01 범위), 메타 객체 기본 이름 공유 API(E2011)·복구 안내 `MoveDialog,br` 배치(E2012). [초기 풀](docs/elecpj-three-client-initial-pools-2005-20261212.md) · [C++ 순회](docs/elecpj-three-client-chains-cpp-2031-20261212.md) |
| E2021~E2028 | EL-7 로컬 MCP: Electron45.5.0 WebMCP 미지원 판정(E2021), electron-mcp-server 대상 조회 경계·고정 로컬 설치(E2022·E2025), 게임 도구5·마우스/키·PNG·소리 포함 WebM 녹화(E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법](docs/elecpj-mcp-local-2025-20261212.md) |
| E2050·정기 단위 | 생산 덱 셀 높이18 미만 두 열과 Electron 편집 다리 칸 동기화(E2050, 2026-12-12 최소2열 결정 이전 기준). 단위 문서 없이 정기 전체 회귀만 기록한 단위: Electron E2010·E2013·E2016·E2019·E2023(E2022 재실행)·E2026·E2029·E2037·E2040·E2043·E2046·E2049, 웹 E2019·E2024·E2043·E2047·E2051. [E2050](docs/webpj-production-grid-columns-2050-20261212.md) |
| E2052~E2062 | 생산 덱 최소2열(2026-12-12 공통 결정): 웹 공유 격자 규칙 교체(E2053)·Chromium 경계/클릭(E2054)·패널 재배치와 웹 대응표 두 행(E2056), Electron 편집 실제 창(E2057·E2060)·일반 게임과 단독 로그인 수신기 오류 수정(E2062). [정책](docs/webpj-deck-columns-policy-2053-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) |
| E2065~E2075 | 세 Client 동일 조건 C++ 부분 대조 계속(옛 i3a2d2b): 실제 TCP 세 Client의 저장 Deck 단일 항목·항등 변환표·TypeNames 생성·빈 Factory 생산 재계산·실제 두 창 Factory 재계산·비항등150↔153 변환·지형 생성 사이 긴 난수 구간. [단일 항목](docs/elecpj-populated-deck-cpp-2065-20261212.md) · [TypeNames](docs/elecpj-type-names-cpp-2068-20261212.md) |
| E2076·E2079·E2136~E2144 | 편집기 확인(EL-8): 새 맵 섬·객체 이동/삭제·재열기(E2076), 2026-12-12 사용자 지시로 편집기 유닛·다리 배치 자동 검사 제외와 새 맵 다리 탐색 중단(E2079, `extracted/e2079-new-map-bridge1`), 사제 Construct·Wind Temple 건설과 Save as 재열기·간헐천 위치/저장 소유자0의 C++ 중립화 조건·회복 주문 `fullDeck=1` 분기(E2136~E2144). [새 맵 삭제](docs/elecpj-new-map-delete-2076-20261212.md) · [신전](docs/elecpj-editor-temple-save-2137-20261212.md) |
| E2080~E2108 | Electron 확대 출력·옵션·고해상도(EL-6a1~a3): 대체 확대 장치·기본 꺼짐 결선과 지원 탐색·`fsr1` 파일/IPC/선택·공유 Options 호스트 행 경계(웹 기본 목록 불변)·영어/한국어 메뉴·끔 복귀 첫 프레임·크기 한도/큰 출력·큰 해상도 변환/파일/창 거래/후보 판정·제품 고해상도12개·자동 확대·재시작. [결선](docs/elecpj-adaptive-output-2081-20261212.md) · [메뉴](docs/elecpj-upscale-menus-2091-20261212.md) |
| E2110~E2151 | FSR 1.0(EL-6a1b): AMD 헤더 WebGL2 컴파일·C++ 출력 기준·합성 입력 픽셀 대조 최대 오차7·독립 EASU/RCAS·배포 고지·메뉴 1080p/1440p/4K·제품 연결·배포판 시작 크기 수정·강제 배율과 크기 반올림 보정·1-1 대기 표시 호출·실제 메뉴4K C++ 대조와 gather 오프셋/EASU 단계 조사. [픽셀 기준](docs/elecpj-fsr-webgl-pixels-2115-20261212.md) · [제품](docs/elecpj-fsr-product-2123-20261212.md) |
| E2131~E2134 | Electron 싱글 승리·진행 저장(EL-SPV-1): 1-1 검사 전용 아군 AI의 원래 자금·이름·동맹·기술 보존(E2131)·개발 실행 자연 승리/완료 파일/별도 프로세스 재시작/1-2 브리핑(E2132)·새 Windows x64 ZIP 같은 확인(E2134). [시작](docs/elecpj-ally-campaign-start-2131-20261212.md) · [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) |
| E2152~E2173 | 10차 Edit·UCM·LAN 버그(EL-10): NB07 새 맵 이름 중복·NB08 User Made Campaign 열거/IPC/Tell/제품 목록·NB24 긴 제목79바이트·NB14 멀티 요새 편집 차단·NB33 아이스 타워 섬 삭제 수정·NB31 LAN 해상도 변경 해당 없음 판정과 두 창 확인. [UCM](docs/elecpj-user-campaign-product-2159-20261212.md) · [NB14](docs/elecpj-editor-multiplayer-guard-2164-20261212.md) |
| E2175~E2187 | 보안·문서·배포: 권한 출처·CSP·탐색/새 창·외부 접속 감사(EL-12a~c, 상위는 E2180에서 최종 재감사로 재개방), 실행 파일·도구 사용법·앱 내부 기술 도움말(TechnicalHelp 두 행 adapt)·대응표 출처 문구 복구(EL-13), Linux x64·ARM64 ZIP 스크립트와 x64 WSLg 실행(EL-11c1). [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [외부 접속](docs/elecpj-external-access-2179-20261212.md) |
| E2052~E2189 정기 단위 | 회귀만 기록한 단위(단위 문서 없음): Electron29회(E2052~E2188; E2186 첫 실행3,329/3,330 실패 → E2187 수정), 웹 Node26 21회(E2055~E2189), Node22 10회(E2059~E2184). 번호 목록은 보관본 2절에 있고 E2079(사용자 지시 기록)는 주기 횟수에서 뺐다. |
| E2190~E2195 | FSR·저장 계층·C++ 전체 장면 수집: FSR 대응표 두 행 판정(EL-6a4), SID 소진 dump/Tell의 CD 10.72 전용 판정, FSR CPU 단정도 상수·RCAS 화면 밖0 표본 복원으로 실제 메뉴 AMD RGB 오차0, C++ 검사 실행본의 실제 세 창 전체 장면·Native 패킷505건/LoginBegin seed, 저장 계층 두 행 adapt와 C++ checkpoint 교차39건(EL-9e2 마감). [FSR 경계](docs/elecpj-fsr-cpu-border-2192-20261213.md) · [C++ 장면](docs/elecpj-cpp-three-scene-capture-2193-20261213.md) |
| E2196~E2240 | 같은 입력 C++↔JS LAN 시작 재생(옛 i3a2d2 b8): 동일 실행 입력 검증·메타 미배정13행 배정(E2197)·시각 테이프/프레임 경계·Runtime 원점/첫 Capture/제목·메뉴·첫 입력/세 Client 시각 결속·Multiplayer/Fort 입력·LAN 준비/대기실/Connect63/Host70·Native HTML 공장·실제 IO·Winsock 관측·채널 시계/부팅 설정/CRT/첫 Ready/TYPE 기술 비트/집합 지연·State 할당과 세 Ready·여섯 전체 Session 무시0/차이0. 공유 웹 소스 교정은 E2200·E2204~E2206·E2210~E2212·E2232~E2237·E2240(번들 같은 커밋). [입력](docs/elecpj-correlated-lan-input-2196-20261213.md) · [시각 테이프](docs/elecpj-lan-clock-tape-2198-20261213.md) |
| E2241~E2248 | 전체 슬롯 원인 판정과 덤프 밖 전역(옛 b9): 서버 +4/+6 링크·간헐천 프레임/거주 구역 +42·같은 Client 예측 지형 변화·Client 간 예측 그림 선택·시간 수신/보정(추가 시계 이식 결함 없음), 지형/SP 관측 도구·같은 실행 원자적 관측·시작3관측 접두와 중지 인계. [링크](docs/elecpj-server-link-causes-2241-20261214.md) · [시계](docs/elecpj-clock-flow-2245-20261214.md) |
| E2249~E2269 | 덤프 밖 장기 전역 대조(옛 b9c3·b9c3d): 별도 C++ 전투 프레임 호출자/기한, 번개 효과의 OS 벽시각 두 번 조회를 고정 프레임 벽시각으로 수정(E2252), 최초 SP 할당 입력과 물리 차이 분류, Native 애시드 TYPE·비행체 전역·Gump TYPE·원격 수입 헤더·거주 사건 소유자 결선 수정, 장기 전역 범위 목록, GameAux 103필드·다섯 배열·송신 헤더/버퍼·별도 소유자의 같은 입력 재생 차이0, Native Regular 지정21VT 분배·pin9범위 반납(중단 인계 `db2b36f25`). 정기 회귀는 E번호 없는 회귀 기록 커밋15건. [번개](docs/elecpj-thunder-frame-clock-2252-20261214.md) · [SP](docs/elecpj-sp-allocation-replay-2255-20261214.md) |
| E2270 | 사용자 지정 EL-11 선착수: 맥 `package-mac-arm64.sh`·`tools/package-mac.sh`(맥 표시 버전11.01·번들 버전/아이콘/arm64 검증)와 Linux ZIP `run-netstorm.sh` 이름공간 제한 안내, elecpj README 맥·Linux 안내. Windows 대역 검사까지이며 macOS·제한 Linux 실행은 전이다. [근거](docs/elecpj-deploy-scripts-2270-20261214.md) |
| E2271~E2289 | 별도 Session 사건·수입·기록(옛 d2a3c2c2c): 원격 수입 최초 할당 입력 경계·헤더 복사 순서, 건설 기록 재생 장기 TYPE·바이트 판독·Kernel/Form 프로세스·현재 Player 부착·고정 기록 파일 IPC·Ctrl+F7 제품 입력, 실제 1-1 창에서 드러난 Native 단독 Runtime pin 누락 수정(E2279), C++ 수입 할당 관측 장치·fixture 보존, Session 사건 관측·실제 수집·같은 입력 재생 일치(E2285~E2287), 사용자 중지 전 회귀(E2288)·덱 외관 제보 분석과 dotnetpj 결함 정정(E2289, 0.12). 커밋 -169~-197은 제목에 E번호가 없다. [Runtime pin](docs/elecpj-native-solo-runtime-pin-2279-20261214.md) · [입력·실제 창](docs/elecpj-build-replay-product-2280-20261214.md) |
| E2290~E2320 | 원격 수입·건설 기록(옛 d2a3c2c2c2·c3): 건설 기록 파일 수명·실제 완성·같은 기록 C++ 경로·전체 차이 원인 판정과 웹 대응표 두 행 메모(E2292~E2297), 원격 수입 실제 수집기·C++ 송신 선행 결함 재현(E2291·E2299)·CP1467 현재 송신 반영(E2301)·CP1468 현재 도착 권한 반영과 실제 c2a 수집·fixture56파일(E2303), 같은 입력 JS 재생 EL-9-01(화면 입력·수입 할당 장치·시작 접두·사제 메뉴·비용 표시 프레임 시각·Native 경로 송신 버퍼와 신전 완성·골렘 생산/배치·첫 다리·골렘 이동, E2305~E2320). 정기 회귀: Electron E2293(재접속 SP 수신 비교 경계 교정 포함)·E2298·E2304·E2308·E2313·E2319, 웹 Node26 E2290·E2295·E2302·E2309·E2316, Node22 E2300·E2314(E2290·E2295·E2298·E2300·E2302는 단위 문서 없음). [c3c2](docs/elecpj-build-replay-context-2297-20261215.md) · [CP1467 반영](docs/elecpj-current-carrier-sender-2301-20261215.md) |
| E2321~E2334 | 원격 수입 같은 입력 재생 완료(EL-9-01: 두 번째·세 번째 다리·이동·자연 수입 remote6440까지20,384작업, Native 내용물·HP/보상·공통 삭제의 장기 소유자 수정, E2321·E2323), LAN 10행 판정과 Players 표시 누락 분리(EL-9-37·42, E2325), Gameplay22필드·배열 관측/수집(E2326·E2328), CP1470·1471 반영(E2331·E2332), Gameplay 하위 owner 관측기(E2333), 사용자 요청 중지 전 회귀(E2334). [수입 재생](docs/elecpj-native-content-income-2323-20261215.md) · [10행](docs/elecpj-lan-delta-audit-2325-20261215.md) |
| E2335~E2401 | 덤프 밖 전역의 독립 관측·같은 응답 수집·같은 시점 재생 결선: Gameplay 하위 owner(E2335·E2337), 표면 TYPE·풀/해시/spot(E2338~E2344), LocalState·Registry(E2346~E2361, 미등록 노드 물리는 미해결로 분리), 정적 SID 목록·섬(E2362·E2365·E2368·E2370), 청크 지도(E2387·E2391·E2392·E2395), 실제 C++ 세 참가자 수집(E2373·E2374 표면 목록, E2396 청크), 관측 교정(E2367 결합 부작용·E2375 boolean·E2401 청크 방향), C++ 로비 지도 영역 관측(E2385)과 Fort HUD 초기 도킹 순서 수정(E2390), 사용자 요청 Linux 검증 EL-11-03~05와 Wayland 시작 수정(E2351). [표면 목록 수집](docs/elecpj-surface-lists-live-2374-20261215.md) · [Registry 재생](docs/elecpj-registry-replay-2361-20261215.md) |
| E2377~E2404 | Client 장기 설정·UI 전역(공유 웹 소스): 메뉴 설정 LocalState 동기화(E2377), 고정 BYTE 설정 문자열(E2379)·테스트 전투 주소(E2380), 시간 감시 설정(E2382)·프레임/채팅(E2404), Chat 최초 초기화(E2397), 주변음 장기 상태(E2403). [메뉴 설정](docs/webpj-client-menu-options-2377-20261215.md) · [Chat](docs/webpj-chat-startup-2397-20261215.md) |
| E2406~E2424 | 건설 기록 CRT 서식·파일·교체/preload·Client 기록기 수명·전투/메뉴 Ctrl+F6 입력·실제 창 도구(E2406·E2409·E2411·E2412·E2414·E2417·E2419, 특수 권한·레이블은 합성), WebGL2 미지원 별도 프로세스 시작(EL-6-06, E2407), E2396 Gump 보고 원문 보존(E2418), NSInfo 할당 경계·루트 입력·다중 줄 줄바꿈(E2421·E2423·E2424, 실제 HUD 결선 전). [CRT 서식](docs/elecpj-build-record-format-2406-20261216.md) · [기록기](docs/elecpj-build-recorder-owner-2412-20261216.md) |
| E2321~E2425 정기 단위 | 회귀만 기록한 단위(E2334만 단위 문서): Electron20회(E2324·E2329·E2334·E2339·E2345·E2350·E2354·E2360·E2366·E2372·E2376·E2381·E2389·E2394·E2400·E2405·E2410·E2416·E2420·E2425; E2388 혼합 소스 중단), 웹 Node26 15회(E2322·E2330·E2336·E2343·E2349·E2357·E2363·E2371·E2378·E2386·E2393·E2402·E2408·E2415·E2422), Node22 7회(E2327·E2341·E2355·E2369·E2384·E2399·E2413; E2383·E2398 첫 실행 실패와 자료 목록·시험 준비 교정). 형식 교정 E2364·`4a05c8edd`와 일시 중지 인계 `aa8eaa5d2`는 주기에서 뺐다. |
| E2426~E2555 | NSInfo HUD(EL-9-43~53): 정리 순서·메뉴 장치 대여·실제 생성 조립(E2426~E2430)·Uber 선택 지식 공장(E2433)·메타 전투 설정/PlayerInfo/BattleInfo 관측 보존(E2432·E2434·E2551), 참가자 버튼·특수 버튼·현재 전역·돌 버튼/글꼴(E2439~E2450), HUD 선택 공장·Client 조립·메타 상태/자료 송신(E2452~E2455), 전투 옵션·BattleInfo/PlayerInfo/NSInfo 메타 배치·입력·메뉴와 C++ 독립 대조(E2457~E2539), 제품 공장 등록·구조/출력·State7 재생성 시점·130개 자식(E2541~E2555). [제품 공장](docs/elecpj-ns-hud-product-2541-20261216.md) · [130개 자식](docs/elecpj-ns-hud-count-2555-20261216.md) |
| E2556~E2583 | Player 메뉴 장기 상태·현재 메타 식별자·메타 Player 메뉴 Client 결선(E2556~E2561), 메타 참가자 이름표·88h C++ 대조(E2562·E2570·E2572), E2396 진행창 재진단과 Fort/HUD/메뉴 serial 선행 관측(E2563~E2568, 36 차이는 NSInfo 이전부터), 메타 수신 NSInfo 갱신(E2574), 원근·보정·배치 통지·26h 수신/송신(E2576~E2583). [재진단](docs/elecpj-lan-serial-diagnostic-2563-20261217.md) · [메뉴 serial](docs/elecpj-lan-menu-serial-2568-20261217.md) |
| E2586~E2646 | spring·카메라 Rig(E2586~E2597), 참가자 Core·20h 생성(E2599~E2606), 섬 Rig 본문·Host/Gump C++ 대조·Client 결선(E2608~E2615), 참가자 bitmap·이름표 공장·Form 수명(E2617~E2622), 그림 갱신·참가자/전투섬 표시·좌석·입장 감시(E2623~E2634), 실제 제단 건설 기록(EL-9-52, E2624), 20h/21h/88h 수신 결선·경고 이름·이탈 정리·공통 Chat 기록 제거(E2637~E2646). [섬 Rig](docs/elecpj-meta-island-rig-2608-20261217.md) · [참가자 결선](docs/elecpj-meta-participant-client-2629-20261217.md) |
| E2647~E2733 | 메타 State19 준비·방장 선택·State28~33 본문과 비동기 경계(E2647·E2648·E2668·E2674), 전투섬 23h 본문·Client 결선(E2656·E2658), 채팅 관측 목록 누락 교정(E2663), 존 글리프·장면·이름표·Client·소유 수명(E2679~E2689), Pop/프레임/선택 Sprite 실제 슬롯·카메라 배율(E2686·E2687·E2691·E2692), 메타 대응표 갱신(E2693), 주기 표시 본문·Client·예약(E2694~E2696), Sprite 원문/픽셀/렌더러/팔레트(E2717~E2719·E2730), Form 호스트 수명(E2729), 메타 Session Core 대여 준비(E2733, 제품 호출자는 시험뿐). [State19](docs/elecpj-meta-state-2647-20261217.md) · [장면 소유](docs/elecpj-meta-scene-owner-2689-20261217.md) |
| E2734~E2753 | LAN 이름 조회의 외부 DNS 제거(E2734)·취소와 소켓 반납(E2741)·Player 동기 이름(E2753, EL-9-32), Players 목록 원문·막대/F9·개발/배포 두 창·랭크 진단·레벨 차이의 Core 판정(E2735~E2752, EL-9-42). [동기 이름](docs/elecpj-sync-lan-name-2753-20261217.md) · [Core 판정](docs/elecpj-players-core-comparison-2751-20261217.md) |
| E2426~E2756 사용자 제보·공통 수정 | Electron 배포 글꼴 바이트(E2437), 한국어 섬 배치 대화상자(E2485), Root EOF 검사 경쟁(E2508), CP1472 Electron 편집 장부 경로 이동(E2510)과 웹 세 행 판정(E2523), 미션 선택 직후 로딩 표시(E2544)·미션 퇴장 뒤 반복 오류(E2546, 웹·Electron 공유 소스), 합성 시험 초기화 순서(E2548), 관측기 복원(E2463), MCP 실패 진단 보강(E2641). [로딩 표시](docs/webpj-mission-loading-first-2544-20261216.md) · [퇴장 오류](docs/webpj-mission-leave-health-2546-20261216.md) |
| E2426~E2756 정기 단위 | 회귀만 기록한 단위: Electron52회(E2431~E2748; E2436·E2543·E2545 중단, E2444·E2507·E2547·E2636 실패 → E2445·E2509·E2549·E2642 재회귀), 웹 Node26 41회(E2429~E2756; E2662 첫 실행 실패 → E2663 교정·E2664), Node22 21회(E2427~E2750). E2427·E2429·E2463은 단위 문서가 없다. 쓰지 않은 번호는 E2640·E2707·E2711·E2720·E2727이고, 미반영 초안 번호(재개 전 확인)·E2739/E2740(기록 스크립트만)·E2744(로컬 자료만)·E2752(E2751 문서)·E2754/E2755(E2753 문서)는 문서가 따로 없다. |
| E2757~E2760 | CP1472 Electron 대응표 행 판정(E2758, EL-8-05), 안티앨리어싱 옵션·C++ 일치 표시 패스(E2759, EL-6-08·09), FSR 전투 장면 C++ 일치·SwiftShader 4K 판정·4K 성능 측정(E2760, EL-6-01·02·04). [판정](docs/elecpj-cp1472-port-map-2758-20261217.md) · [안티앨리어싱](docs/elecpj-anti-aliasing-2759-20261217.md) · [FSR 장면](docs/elecpj-fsr-scenes-2760-20261218.md) |
| E2762~E2787 메타 장면 | 연결 상태 28~33·방장 통지·게임 로그인 초안(E2762), 참가자 이동·좌석·채팅·전투 제거·설명·항해·객체/존/포인터/명령 입력 초안 적용(E2764·E2765), State19 실제 분배기·메타 World 설치(E2768)·자연 진입(E2769), 실제 두 앱의 항해·챌린지 링 우클릭·길게 누르기(E2771·E2772), 참가자·그림·전투 목록(E2775·E2777), 정보창 옵션·정렬·대화 요청·추방(E2779·E2780·E2784), 7c 로그인 수신기(E2785), Source 선택(E2774·E2787), 서버 진단 로그 폭증 수정, NB09 긴 길드 태그(E2787, EL-10-01). [연결 상태](docs/elecpj-meta-connected-drafts-2762-20261218.md) · [분배기](docs/elecpj-meta-state-dispatch-2768-20261218.md) · [자연 진입](docs/elecpj-meta-natural-entry-2769-20261218.md) · [상호작용](docs/elecpj-meta-interaction-2772-20261218.md) · [정보창](docs/elecpj-meta-info-panel-2779-20261218.md) |
| E2790~E2792 | 원본 10.78 편집기의 간헐천·회복 주문 저장/재열기 대조 일치(E2790, EL-8-01·02), 최종 보안 재감사(E2791, EL-12-01), 로컬 서버 검색 만료·발견 시간 관측(E2792, EL-9-35 일부). [편집기 대조](docs/elecpj-original-editor-compare-2790-20261218.md) · [재감사](docs/elecpj-security-reaudit-2791-20261218.md) |
| E2757~E2795 정기 단위 | 회귀만 기록한 단위(커밋 번호): Electron 20261217-168·20261218-05·16·43·48과 E2795, 웹 Node26 20261218-07·45·55와 E2793, 웹 Node22 20261218-16·51과 E2794. E2773 Electron 첫 실행 3,924/3,925 실패는 단독·반복 통과로 부하 흔들림 판정해 정기 완료에 합산하지 않았다. DN 정기 회귀 커밋은 주기에서 제외했다. |

## 3. webpj 남은 작업과 실행 순서

### 3.0 개발 방식

Tutorial1 하나를 Load→Start→표시→입력→진행까지 먼저 확인하고 전체 34경로로 넓혔다. cpppj 클래스 단위로 기존 시험을 옮기고 원본 x86 fixture를 직접 읽는다. 플랫폼 경계는 대응표의 `adapt`로 판정한다. 생성 표는 생성 도구의 `--check`로 대조한다.

### 3.1 단계별 항목 목록

단계 안에서 선행 조건을 따라 위에서부터 진행한다. 막힌 사유를 기록하고 다음 항목으로 간다. 여러 독립 작업을 묶은 항목은 `- [ ]` 세부 단위로 나누고 세부마다 완료 기준을 적는다(세부 단위는 머리 수에 넣지 않는다).

**완료한 단계(머리 수에 포함).** 항목별 완료 체크와 근거 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.1절과 그 앞 보관본([E1329](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1329)·[E1336](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336)·[E1288](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288)·[E1166](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166)·[E801](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801))에 있다.

| 단계 | 체크 | 닫은 내용 | 대표 근거 |
| --- | --- | --- | --- |
| 4-D Session 조립·Tutorial1 Load/Start | 85/85 | 4D-1~4D-10(외곽·Load·Login·전송·카메라/프레임·수명·GameWorld·ClientMain·RawSurface·Native 분기·덤프/오라클·L2 판정 E1283), 4D-4b Tutorial 자동 검사 허용 범위(E1304~E1346) | [고정 시각](docs/webpj-fixed-time-mode-20261123.md) · [Tutorial6](docs/webpj-l3-tutorial6-crossbow-build-20261126.md) |
| 5-A 렌더러·Draw | 46/46 | 미션 화면 출력 순서·Kencloud(E1298), 파편·건물·골렘 캡처와 EvilRay·연소·섬 투하(E1316) | [Kencloud](docs/webpj-menu-kencloud-20261124.md) · [섬 투하](docs/webpj-drop-island-session-20261124.md) |
| 5-B 카메라·HUD·미니맵 | 13/13 | UberHud(E1255)·미니맵(E1248)·생산 컨트롤(E1257)·커서와 가장자리 스크롤 L3(E1366) | [가장자리 스크롤](docs/webpj-l3-campaign-edge-scroll-20261126.md) |
| 5-C 화면 허브·미션 진입 | 6/6 | Uber 허브·미션 진입·허브 fixture·타이틀 상태·메뉴 컨트롤(E1325)·M2/L4a(E1323) | [메뉴 컨트롤](docs/webpj-menu-controls-close-20261123.md) |
| 6 입력·게임 메뉴·경제·건설 | 10/10 | 입력 본체·게임 메뉴·공장/지식·객체 우클릭·방향키·ESC 한국어·건설/생산/경제·M3/L3·사제/운반/경로(E1367) | [L3](docs/webpj-l3-tutorial1-20261123.md) |
| 7 전투·의식·AI | 7/7 | 파괴·주문 효과·의식·AI 잔여·전용 시험·주문/포획·전투 바인딩(E1385)·AI 세션 결선(E1370) | [전투 바인딩](docs/webpj-construction-memory-input-20261127.md) · [AI](docs/webpj-campaign-ai-telemetry-20261126.md) |

#### 8 미션 수명·안내·대본·소리·채팅·도움말 (8/9)

완료한 체크: 대본·대화창(E1263)·소리 본체(E1261)·음악(E1258)·글자·설정·그림(E1261)·적응 fixture(E1263)·도움말·Tell(E1197~E1240)·동영상(E1202 웹 제외)·미션 수명(E1085~E1161). 실제 청취 판정은 사용자 확인 범위이다.

- [ ] **M4**<a id="wb-m4"></a> — 일반 31 + 데모 3경로의 진입·진행·저장과 한국어 미션 문구를 확인한다. 자연 완주는 1절의 사용자 확인 범위다.
  - 완료: 31개 미션 연속 시작(E1121·E1157), 장시간 진행과 서비스 연결(E1122~E1124·E1158), 데모 진행·재시작(E1125), 시계 정지 누수(E1132~E1133), 몽키 시험(E1128·E1134·E1165), 승패 뒤 흐름과 진행 저장·다음 미션 해제(E1152·E1161), 한국어31미션 첫 안내 줄폭(E1430). [모든 미션 시작](docs/webpj-all-missions-start-20261120.md) · [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md)
  - 완료(자연 승패·저장): 자동 승리·저장 1-1·1-2·1-5(E1394·E1369·E1371)·스커미시(E1439), 사용자 실제 완주 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(2026-11-29~12-07 보고; 재실행 후 저장·오라클 대조 결과는 없고 1-3/1-4 자동 미승리 관측은 보존), 사제 훈련 ‘비밀’ 제외8개 자연 완주(2026-12-01)와 1·2단계 성공 기록 보완(E1505), 한국어 자동 점검(E1430·E1462·E1485). [보고](docs/webpj-manual-play-results-20261201.md) · [자동 관찰](docs/webpj-supported-autoplay-pause-20261129.md) · [사제 훈련](docs/webpj-priest-training-progress-20261201.md)
  - [ ] **M4-01 Tutorial2·3 후반** [사용자] — E1883이 고정 시각 L3 재생을 Tutorial2 4900·Tutorial3 3000프레임까지로 줄여 Tutorial2 4920 이후 회수·5400 승리와 Tutorial3 3150 이후 적 섬 무기 배치·공격·포획·승리·Tutorial4 해제를 넘겼다([범위표](docs/webpj-l3-tutorial-policy-1883-20261210.md)). 완료 기준: 두 미션의 완료 창·다음 미션 해제 기록. UV-1.
  - [ ] **M4-02 Tutorial4~6 후반** [사용자] — Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후의 공격·포획·희생·승리(E1884 Tutorial6 L3는 건설6100·생산5600까지). 완료 기준: 세 미션의 완료 창·다음 미션 해제 기록. UV-1.
  - [ ] **M4-03 캠페인3-2·3-5** [사용자] — 완료 기준: 미션별 승패·저장·다음 미션 해제 기록. UV-1.
  - [ ] **M4-04 사제 훈련 마지막 ‘비밀’ 스테이지** [사용자] — 완료 기준: 자연 완주·완료 기록 확인(9개 중 마지막). UV-1.
  - [ ] **M4-05 한국어 중간 안내 실제 화면** [사용자] — 미션 본문 줄 나눔 포함. 완료 기준: 안내별 화면 확인 기록과 지적 반영. UV-1.
  - [ ] **M4-06 한국어 문장·용어 사람 검수** [사용자] — 3.7절 6차. 완료 기준: 지적 목록과 반영 단위 기록. UV-3.

### 3.2 실행 순서와 남은 마일스톤

M1 → 4-D L2 → M2 → M3 → M4 → M5 순으로 진행했다. 9단계(M5)는 원본 시계를 유지하며 [기본 출력·향상 잠금](#web-output-frame-quality), 성능·메모리, 브라우저/GUI Linux와 정적 배포를 검증한다. 숫자 60/120 선택 검증은 2026-11-29 사용자 결정으로 대체했다.

**M5 완료(자동 검증 범위):** 네 브라우저 하위 경로 배포·새로고침·캐시(E945·E1395·E1394), Linux GUI 세 화면비·저장·모드(E1397·E1402·E1468·E1484), 시계·메모리(E1403·E1404·E1435), 와이드 승리·화면비 복귀·성능 52.6~54.9FPS·고DPI·1280 논리 상한(E1443·E1449~E1462·E1488). 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.2절.

<a id="wb-m5"></a>

**M5 남음(물리 환경·사람 확인):**
- [ ] **M5-01 물리 주사율별 기본 표시** (M5-a) [장치] — 실제 60/120Hz 등 모니터에서 기본 모드의 표시·게임/음향 속도를 측정하고 향상이 잠겨 있는지 확인한다. 완료 기준: 물리 표시 환경의 측정 기록(원격 32Hz·headless·Xvfb 결과로 대체하지 않음, E1460). UV-4.
- [ ] **M5-02 물리 모니터 이동·OS 배율 변경** (M5-b) [장치] — 완료 기준: 사용자 확인 기록(E1461·E1462는 브라우저 배율 변경까지). UV-4.
- [ ] **M5-03 와이드 전투 육안** (M5-c1) [사용자] — 모든 교전의 16:9 표시. 완료 기준: 사용자 확인 기록. UV-4.
- [ ] **M5-04 효과음·음악·위치음향 청취** (M5-c2) [사용자] — 완료 기준: 사용자 확인 기록. UV-4.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남긴다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs` 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 웹은 고정 시각 모드(`?fixed=25`, `stepFixedFrames`)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`, L3는 `e2e/l3-*.spec.js`와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다.

과거 M1 원래크기 비교에는 `screen-compare.mjs --historical-title-size`를 명시한다(E1544). 기본 headless/제품은 E1541 높이 확대를 유지하며 과거 그림의 일치를 현행 확대 메뉴 전체 동일성으로 세지 않는다. [사용법·검증](docs/webpj-historical-menu-oracle-20261202.md)

### 3.4 cpppj 현황과 기준선 관계

cpppj는 제품1472·최신 ZIP1431(제품1428)이고 웹 기준선은 제품1313 `225553df`다. 전역 기준선/오라클은 유지하며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **기준선 뒤 CP 변경 판정(웹·Electron 모두 소비, CP1472 Electron 행은 E2758):** CP1472 시작 화면·Edit 장부 경로 이동(웹① E2523, Electron 구현 E2510, [3.6](#el-cp1472)) · CP1467·1468·1470·1471 현재 운반체 송신·도착 권한과 사제 이동 현재 권한·모드(3.6절, E2301·E2303·E2331·E2332) · CP1464~1465 생산 덱 최소2열(1465 `InventoryGridNode.minimumTwoColumns`; 웹 두 행 E2056, Electron [EL-DECKCOL-1](#wb-el-deck-columns) E2057~E2062) · CP1450~1456 길게 누르기 CP-LPRC-1~4와 `RawCampaignSession::ObjectBaseName` 결선 교정(판정 필요9행은 E1907·E1909·E1910·E2011에서 소비, 메타맵 EL-LPRC-2-01·EL-9-28은 메타 입력 EL-9-24 뒤; CP1451은 `prepare-assets`로 번역 사본4개·manifest만 갱신) · CP1458~1462 사용자 제보 대응([0.11](#user-reports-20261210), 1458·1459는 `cpppj/src` 변경 없음) · CP1448 Surrounded 영역 읽기 관문(E1774, `RawFortWorldLoad.cpp` base `36f16c42a`) · CP1446~1447 UDP 첫 bind 공유·strict compact 지연·메타 삭제(E1731, 실제 교차 접속은 EL-9-38·39). 항목별 원문은 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 3.4절. [생산 덱](docs/production-deck-columns-20261212.md) · [길게 누르기](docs/long-press-right-click-20261206.md) · [제보](docs/user-reports-sendall-ai-energy-20261210.md) · [CP1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md) · [CP1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

<a id="wb-user-checks"></a>

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4-05·M4-06, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-01~04(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] **WB-UC-01 도움말·안내 마나 아이콘(E1336) 육안 대조** [사용자] — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다. UV-1.
- [ ] **WB-UC-02 시작 화면 안정화(E1300·E1308)의 배포본 처음 방문** [사용자] — 완료 기준: 배포 주소 첫 방문의 확인 기록이 있다. UV-1.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴 문구는 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 공통 글꼴 줄이 ‘webpj, elecpj는 woff2 파일이 없는 글꼴은 Google Fonts CDN’에서 ‘webpj는 Google Fonts CDN을 대신 이용, elecpj는 fonts의 웹폰트’로 바뀌었다. 현재 webpj는 갈무리11 woff2(일반·굵은)를 공개 데이터 `www/data/fonts`에서 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 2026-12-02 사용자 결정으로 이 현행(갈무리11 woff2 직접 제공·일본어 CDN)을 유지하며 변경 단위를 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

- **CP1467·1468·1470·1471 웹②·EL② 완료(E2301·E2303·E2331·E2332):** 현재 운반체 송신(`RawCampaignSession`)·도착 권한(`RawCampaignSession`·`RawCarrierArrival`, 실제 수입 c2a 수집)·사제 이동/경로 정리의 현재 권한(`RawPriestHalt`·`RawPriestArrival`·`RawPathCleanup`·Session)·현재 모드와 두 운반체 TYPE(Session·Halt·Priest3행)을 같은 owner에 연결하고 cpp+h 전체 diff를 대조해 base를 올렸다. 현재 base는 `RawCampaignSession`·`RawPriestHalt`·`RawPriestArrival` `c13ecf66b`, `RawPathCleanup` `bca1adb10`, `RawCarrierArrival` `db18ae19b`이며 판정 필요0행이다. 검사 수치는 단위 문서와 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 3.6절. [CP1467](docs/elecpj-current-carrier-sender-2301-20261215.md) · [CP1468](docs/elecpj-carrier-arrival-authority-2303-20261215.md) · [CP1470](docs/elecpj-motion-current-authority-2331-20261215.md) · [CP1471](docs/elecpj-priest-current-modes-2332-20261215.md)

- <a id="el-cp1472"></a>**CP1472 시작 화면·Edit 장부 경로 이동(2026-12-16 사용자 제보):** 웹은 `ClientMain`·`ClientTitleBitmaps`·`Screen` 세 행을 ①(웹은 EXE/GDI 리소스와 동기식 타이틀 보류 경로가 없음, 향상 모드 잠금·Edit 웹 제외)로 판정해 base를 올렸다(E2523). Electron은 EL-CP1472-1 장부 이동 호환을 구현·검증했으나(`1594b2796`·E2510, 실제 x64 패키지와 사용자 저장소 이동 뒤 Edit 최초/재진입·재시작) 대응표 `EditorMapCatalogFiles.cpp` 행은 E2758에서 EL②(반영 완료)로 판정해 base를 `b318a6326`으로 올렸다(EL-8-05 완료). [웹 판정](docs/webpj-cp1472-startup-audit-2523-20261216.md) · [Electron 검증](docs/elecpj-editor-relocation-2510-20261216.md) · [CP1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md)

- **E1878 에너지 변경 판정 보완:** CP1460(`c079c3601`) 저장 후보는 E1876 이식을 재대조해 `RawAiDropActions` 행 base를 보완했다. CP1461(`bd0661f36`) 수집자 본섬 공급 검사는 이번 공유 구현과 함께 `RawAiCollectors` 행 base를 올렸다(각 웹②·EL②). `RawCampaignSession`의 두 에너지 결선도 ②로 기록했고, 해당 행 base는 CP1456 판정과 함께 E2011에서 `bd0661f36`으로 올렸다. CP1462 MOD 공개 SP는 WB-MODSP-1(E1880)에서 공유 호스트 사본(`www/modding/mod-game-host.js`)으로 반영·검증했다(CPP `ClientMods.cpp`·새 `ModStormPower.h`는 대응표 밖). CP1458·1459는 `cpppj/src` 변경이 없다.

- 완료: **WB/EL-CP1456-1 메타 객체 기본 이름 결선(E2011).** CP1456 실제 TCP 메타맵 챌린지 링 우클릭 종료와 같은 웹 공유 관문(`raw-campaign-session-ai-actions.js::objectBaseName`의 `owner.objectNames`)을 WB-CP1456-1a가 고쳐, 같은 Session의 실제 풀·현재 TYPE/언어/번역/설정 치환으로 기본 이름을 조회한다(79바이트 허용·80바이트 거절, Node26·22 각17/17). `RawCampaignSession.cpp` 행은 웹②·EL② base `bd0661f36`이다. 실제 Electron 메타 우클릭은 7.4절 EL-9-28(옛 EL-CP1456-1b, EV-4)이다. 체크 원문은 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 3.6절. [CP 수정·검증](docs/exe/cpp-long-press-meta-1456-20261207.md) · [E2011](docs/webpj-meta-object-base-name-2011-20261212.md)

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9, Edit은 EL-8)의 단위 문서에 적는다.
- **2026-12-18 정리 재검사(오류0):** 웹1,160행·port275/session732·partial/todo0·오류0(`port-map` exit0), 판정 필요0행(① 자동5행: `EditorMapCatalogFiles`(CP1472 포함 3커밋)·`SoloMapCatalog`·`RawPacketDelay`·`RawRootLoginReply`·`ClientMetaPointerInput`)·대응표 밖51파일이다. 마지막 정리 `43b8c4931` 뒤 `cpppj/src`·AGENTS.md 변경은 없고(CP 커밋 없음), 웹 소스는 E2757~E2792 가운데 7커밋이 바꿨으며(새 모듈 없음) 6커밋이 번들을 같은 커밋에 넣었고 `637bf5450`은 번들 바이트가 불변이다(`bundle-fresh` 통과; 마지막 E2777 `037e91acf`, 6,160,591바이트). Electron228행은 원천과 일치하고(`npm --prefix elecpj run port-map` exit0: port120·adapt31·partial46·todo18·skip12·제외1) 경계56파일·28곳/15파일이다. Electron 도구는 base 신선도를 검사하지 않으므로 새 CPP 변경은 이렇게 따로 감사한다(CP1472의 Electron 행은 E2758 판정). 이전 재검사 원문은 [E2795 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261218-through-wb04-e2795)·[E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756) 3.6절과 그 앞 날짜별 보관본에 있다.
- **이전 재검사:** E1819 단위(웹7행·Electron Storage1행 근거 추가)와 2026-12-06 E1816 뒤 정리(CP1448 E1774 반영)의 전문은 [E1819 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819) 3.6절에 있다.
- **CP1447 판정 완료(E1731):** `ClientCampaignTransport` 웹①·EL②(기존 strict compact 보정), `RawCampaignLifetimeBindings` 웹①·EL②(기존 E1215 같은 VT50c9f0 공통 삭제), `RawCampaignSession` 웹②·EL②(공유 상세 진단). 세 행 base를 `798369eb4`로 올렸다. 실제 메타 장면·교차 접속/종료는 EL-9-17~30·EL-9-38·39에 남긴다. [행별 근거](docs/webpj-cpp1447-audit-1731-20261205.md)
- **대응표 밖51파일:** 모드 단독/관리11(CP1462 `ModStormPower.h` 포함)·LAN14·진단8·기존 판정14·메뉴 RGB2·길게 누르기2파일(`LongPressRightClick.cpp`·`.h`, CP1450~1452)이다. LAN14파일(7쌍)은 `ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`이며 EL-9f2에서 7쌍 모두 판정했다(E1700~E1987). 다음 재기준선 전까지 기존 완료율 분모에 섞지 않는다.
- E1511의20행/제외13행, 메뉴/로딩/언어/출력 등의 지난 판정과 E1721 시점 대표 cpp/헤더 base 표기 차이는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.6절과 [기존 근거](docs/webpj-cpp-delta-20261201.md)에 보존했다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료. 와이드 전투 종합 확인은 M5-03·04. [해상도](docs/resolution-policy-1280-20261128.md) |
| 5 | localStorage 설정·진행 저장·오류 대응·Reset All 완료. 실제 승리의 완료값 저장·새로고침·다음 미션 해제(E1394·E1369·E1371)와 사제 훈련 완료 키 보완(E1505) 확인. |
| 6 | 메뉴·Tell·도움말·대본·게임 안 문구·글자 품질·M2 오라클·첫 안내 줄폭·고DPI·전역 누락 점검(E1485)까지 구현. 중간 안내 실제 화면과 사람 검수가 남았다(M4). |
| 7 | 초기화·적재·프레임·이벤트·화면 관찰·오디오 오류를 console에 보고하고 프레임 예외 뒤 계속 진행(E862·E944·E1338). 남은 일 없음. |
| 8·9 | 웹 범위 제외(AA/FSR, Edit 시나리오 편집) → elecpj EL-6·EL-8. |
| 10 | NB 34개 대조(E1455): 웹 수정 7·자료 필요 10·미재현 4·웹 제외 13. 자료 미확정 14건은 사용자 제보/재현 자료 범위, 웹 제외 13건 중 멀티·Edit 관련은 elecpj EL-10. [개별 판정](docs/webpj-known-bugs-scope-audit-20261127.md) |
| 11 | 쉬움/보통/어려움 계산·연결·Options·실제 예약 배율(E1418)·채취 유닛 절반(E1436) 완료, 미션 중 변경 차단(E1487). [난이도](docs/webpj-skirmish-difficulty-20261121.md) |
| 12 | 스커미시 UI·무작위 섬·간헐천·AI 진행·패배·아군 AI 승리(E1439)·Outpost 연결(E1434·E1447·E1448) 완료. [규칙](docs/webpj-skirmish-setup-20261120.md) · [Outpost](docs/webpj-outpost-construction-close-20261127.md) |
| 13 | 6개 언어 구현·브라우저 검증 완료(E1410·E1412·E1504). 모국어 문장 교정은 3.9절 사람 확인. |
| 14 | QuickJS 불필요. webpj가 공통 모드 API 기준 구현이다(아래). |
| 15 | Reset All 확인 창·확정 가드와 모드 저장 키 삭제(E863·E1251·E1480·E1483), JSON 두 행(E1487) 완료. |

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[예제](shared/modding/v0/examples/session-observer.nsmod.json). WB 쪽 공개 계약·이름 정렬·모드 로드·관리 화면은 E1471~E1483에서 끝났다([근거](docs/webpj-mod-session-math-20261128.md) · [사용법](docs/webpj-mod-options-20261128.md)). cpppj는 CP-MOD-1~5를 끝냈고([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)), DN은 MOD-1만 완료했다([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)). CP1431의 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. elecpj는 같은 모드 실행기(sandbox iframe·Worker)를 쓰며 Node API를 노출하지 않는다.
- [ ] **WB-MOD 공통 적합성 시험** — 같은 모드 스크립트를 webpj와 dotnetpj·cpppj에서 돌려 결과를 비교한다. 완료 기준: WB 시험 통과와 DN MOD-4·CP-MOD-4 대조 결과 일치.
  - 완료: WB 쪽 — 공통 입력·순수 API(E1471), Chromium/Firefox 격리 5경계(E1478), 실제 Session 사건/장벽과 고정 JS 수학 285벡터(E1480) · CPP–WB 대조 — CP1397·1401·1407 일치, 계약 판정을 남길 차이 없음. [적합성 입력](shared/modding/v0/conformance/README.md)
  - [ ] **WB-MOD-01 DN 결과 수집** [DN 선행] — DN MOD-2~4 구현으로 같은 패키지·정규화 입력의 결과를 낸다(DN 인계 담당, 착수 시점 사용자 결정). 완료 기준: DN 결과가 공통 형식으로 남는다.
  - [ ] **WB-MOD-02 DN–WB 대조** [검증] — 완료 기준: 정규화 출력·RNG·수학 비트가 일치하고, 차이가 있으면 계약 문서에 판정을 남긴다. WV-1.

### 3.8 원본 관측 연결 이월

완료: 입력·장치(E1269)·렌더러·음악(E1263)·채팅 허브(E1169~E1175)·점 명령/HTML(E1192, HTML `$Input=`은 웹 범위 밖). 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336). [원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**구현·자동 검증 완료.** 영어·한국어·일본어·독일어·프랑스어·스페인어 6개 언어를 지원하며, CP1392~1394의 원천 조사·공통 확정본을 `webpj/www` 공개 자산으로 썼다. 선택·자동 감지·저장, 메뉴/Tell·도움말·미션·11.01 UI·조건 안내39키, 악센트·합자 등 원본 비트맵 글리프를 확인했다. [웹 결과](docs/webpj-six-languages-20261129.md) · [공통 원천](docs/language-expansion-20261129.md)

- [ ] **WB-L13 신규3개 언어 사람 확인** — 모국어 문장 교정과 중간 안내·자연 플레이 화면. 영어 대체나 CP/DN 검증으로 대신하지 않는다. 완료 기준: 언어별 검수 결과와 지적 반영 단위가 기록된다.
  - [ ] **WB-L13-01 독일어** [사용자] — UV-3.
  - [ ] **WB-L13-02 프랑스어** [사용자] — UV-3.
  - [ ] **WB-L13-03 스페인어** [사용자] — UV-3.

## 4. 남은 차이와 검증 한계

영역별 서술 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 4절에 있다.

| 영역 | 남은 확인 |
| --- | --- |
| 지도·지형 | 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증(합성 검사는 별도). [근거](docs/webpj-terrain-residual-audit-20261128.md) |
| edgeFarm·보상/SP | 원격5a·보상 선택 UI는 웹 제외, 청취와 자연 의식/플레이는 사람 확인. [근거](docs/webpj-reward-sp-residual-audit-20261128.md) |
| 메뉴·입력 | 원본 와이드 위치·물리 OS 커서/터치 육안은 사용자 범위. [근거](docs/webpj-menu-help-residual-audit-20261128.md) |
| 도움말·Tell | mana8~11 원본 F1·정보 패널 외관 육안(3.5절). 특수 목록/다열은 웹 제외/한 열 적응 유지. |
| 소리·환경 | 실제 OS 모니터 이동·청취/위치음향과 사용자 문장 검수(M5·M4). |
| Credits | 영어 AI 문구 `OpenAI Codex, ChatGPT and Anthropic Claude Code`와 한국어 문구는 사용자 수정 지시까지 유지. 수정 시 `www/assets/product.js`와 `tests/product.test.mjs`를 함께 갱신한다. |

## 5. 검증과 완료 판정

| 단계 | 판정 |
| --- | --- |
| L1 모듈 | 원본 10.78 x86 fixture와 cpppj 검사로 반환값·슬롯·정수/float/double 비트·부작용·난수 순서를 대조한다. 체크섬 비교와 바이트 비교를 구분한다. |
| L2 시작 상태 | 같은 Fort·언어·옵션·시드 및 Load/Start 시점의 Session 덤프와 논리 화면을 비교한다. |
| L3 입력 진행 | 같은 프레임·입력 단계표의 상태·보고서·화면을 비교한다. 표시 주사율·비동기 자산 로딩과 게임 시계/난수를 분리한다. |
| L4 화면·소리 | L4a는 논리 화면과 cpppj snapshot, L4b는 소리 시점·곡 선택과 MCP 녹화를 비교한다. 전체 외관과 청취는 사용자 확인 범위다. |
| L5 자연 플레이 | 사용자가 자연 승패 → 새 완료값 저장 → 새로고침/재실행 → 다음 미션 해제를 확인한다. |

실제 브라우저·OS·논리/물리 해상도·DPI·음향/저장 환경과 검사 범위를 기록한다. 원본 fixture를 덮어쓰지 않고 미연결 장치, 웹 적응과 누락 fixture를 단위 문서에 남긴다. elecpj도 같은 단계를 쓰며, 게임 코어 동일성은 webpj 판정을 공유하고 elecpj 전용 기능(Edit·LAN·파일 저장)은 cpppj와의 파일·패킷 왕복으로 판정한다.

## 6. 작업 명령과 참고

```powershell
npm --prefix webpj start
npm --prefix webpj test
node webpj/tools/port-map.mjs
node webpj/tools/fixture-manifest.mjs
node webpj/tools/headless.mjs --scenarios webpj/tests/fixtures/cpppj/m1-scenarios.json --out <폴더>
node webpj/tools/screen-compare.mjs --diff <폴더>
npm --prefix webpj run check-assets
npm --prefix webpj run lint
npm --prefix webpj run build
npm --prefix webpj run test:e2e
# elecpj (webpj 의존성 설치가 선행 조건)
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj test
npm --prefix elecpj run lint
npm --prefix elecpj run port-map
npm --prefix elecpj start   # 실제 창 — AGENTS 실행 확인 규칙 대상
npm --prefix elecpj run boundaries
npm --prefix elecpj run test:shell   # 실제 창 검사(test:quit·test:display·tools/smoke-*.mjs도) — 같은 확인 규칙
```

- 개발 서버는 `http://localhost:9803/`이다. `?map=savetheisland&mute&lang=ko&aspect=4:3`는 규칙 없는 개발용 미리보기다.
- 필요한 항목만 `node webpj/tools/fixture-manifest.mjs --write --only <아이디,아이디>`로 갱신한다. 자산 변경 시 `npm --prefix webpj run prepare-assets`를 쓴다.
- Node v22는 HJOW-Athlon의 webpj 폴더에서 `& "C:\Program Files\nodejs22\node.exe" --test "tests/*.test.mjs"`로 순차 실행한다.
- `webpj/node_modules`가 오래되면(예: 2026-11-28 추가된 `ses`·`@stdlib/*`·`@endo/*` 누락) webpj·elecpj 빌드가 모두 실패한다. `npm --prefix webpj install`로 잠금 파일 기준 의존성을 맞춘다(E1506에서 DESKTOP-HJOW 보충).
- [이식 대응표 사용법](docs/webpj-port-map-20261106.md) · [실행 자산](docs/runtime-resources.md) · [형식 목록](docs/formats/README.md) · [공유 명칭](assets/unit-names.korean.json) · [cpppj 소스 지도](cpppj/SOURCE_MAP.md) · [외부 접속 정책](docs/webpj-external-access-20261105.md) · [elecpj README](elecpj/README.md)

<a id="elecpj"></a>

## 7. elecpj — Electron 판 (2026-12-01 신설)

webpj 소스를 공유하고 웹에서 뺀 커스텀 맵(Edit)·LAN 멀티플레이·게임 종료·해상도/전체화면·파일 저장·로그·업스케일링을 더한 데스크톱 판이다. 대상은 Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)이다. 요구 사항 원문은 AGENTS.md elecpj 항목(`5920ad91b` 신설, `3d4fe4701`·`29286ba26`·`309ffd034` 보완), 설계 근거·위험·검증은 [elecpj 계획](docs/elecpj-plan-20261201.md), 폴더와 명령은 [elecpj/README.md](elecpj/README.md)에 있다.

### 7.1 AGENTS 요구 요약

- **공유·분리:** webpj 소스를 공유한다. 전용 소스·빌드 산출물은 `elecpj/`에 두고, `webpj/www`에는 elecpj 코드를 두지 않으며 webpj 배포물에 포함하지 않는다. 공유 소스 수정은 양쪽 검사를 모두 통과해야 하고 webpj 동작이 바뀌면 안 된다. Edit·멀티는 cpppj를 분석해 이식한다(디컴파일 불필요).
- **차수별 적용:** 4차 로컬 MCP는 webpj의 WebMCP 방식을 쓰고 electron-mcp-server 사용을 검토한다(`29286ba26`; WebMCP 미지원 시 사용은 사용자 지시로 확정, D-EL-3). 와이드 해상도는 cpppj와 같다. 5·7·9·15차는 cpppj 방식(설정·진행·커스텀 맵·로그 파일 저장, 초기화 후 종료)이고 리눅스·맥은 `$HOME/.netstorm`, Windows는 cpppj와 같은 경로라 같은 파일(options.cfg·커스텀 맵 등)을 cpppj와 같은 형식으로 읽고 쓴다. 8차는 FSR 1.0(WebGL2 등 셰이더 이식) 또는 준하는 업스케일링으로 기본 꺼짐·옵션 선택이며, 해상도 목록은 cpppj와 같다(실질 최대 1280×720·800·960·1024, 1920×1080·2560×1440·3840×2160 선택 시 실질 1280×720을 자동 업스케일). 안티앨리어싱은 후순위. 10차는 멀티·Edit 관련 버그 포함. 14차는 webpj JS 모드 API(QuickJS 없음). 그 밖의 webpj 기능(6·11·12·13차 포함)은 모두 포함.
- **화면·글꼴·아이콘:** “클릭하여 시작” 화면은 유지한다. 글꼴은 CDN 없이 배포판 `fonts`(맥 `Netstorm.app/Contents/Resources/fonts`)만 쓴다(AGENTS `309ffd034` 공통 글꼴 줄도 같은 내용: webpj는 Google Fonts CDN, elecpj는 fonts의 웹폰트, 7.5절 D-EL-4). 원본 실행 파일 아이콘을 favicon으로 탑재한다(`3d4fe4701`).
- **멀티:** TCP/IP 로컬 네트워크만. 로컬 서버(cpppj `R.exe`)도 elecpj 안에 구현해 모든 OS에서 별도 실행 파일 없이 연다. TCP가 어려울 때만 대체 통신(외부 서버 없이 로컬 네트워크, elecpj끼리).
- **보안·외부 접속:** 자동 업데이트·충돌 보고 업로드 등 외부 접속 기능을 쓰지 않고, 렌더러·모드 실행 환경에 Node.js API를 직접 노출하지 않는다. 로컬 서버 접속 외 외부 접속 기능은 문서화한다(공통 규칙, EL-12c).
- **배포:** Windows bat, 리눅스·맥 sh. 매개변수·저장 위치 입력·빈 값 취소·압축 해제 후 실행 규칙은 cpppj/dotnetpj와 같다. 맥 스크립트는 macOS에서 실행하고 공증 없이 ad-hoc 서명. Windows 실행 파일은 `Netstorm.exe`, 아이콘은 원본과 같다. 버전 표기 11.01.
- **실행 확인:** elecpj를 실제 창으로 띄우는 시험은 AGENTS “별도 창이 뜨는 작업” 확인 규칙을 적용한다.
- **공통 규칙(`3d4fe4701`):** 새 코드 주석 규칙, 작업 전 이 문서 읽기, 진행 요약(실행·플레이/동일성), 디컴파일 분석 불필요가 elecpj에도 적용된다.

### 7.2 구조와 공유 원칙(EL-0, E1506)

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 228행:** mp91·edit42·host37·legacy1·root57. 2026-12-18 정리 집계는 port120·adapt31·partial46·todo18·skip12·제외1이며 mp는 port39·adapt5·partial44·todo3, edit는 port36·adapt3·partial2·todo1, host는 adapt11·skip12·todo14, root는 port45·adapt12다. 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다(base 신선도는 보지 않아 새 CPP 변경은 3.6절처럼 따로 감사한다). [E2693](docs/elecpj-meta-port-map-2693-20261217.md).
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 단계마다 함께 확인하고 마지막에 닫는다. 상위 체크는 **8/14**(EL-0~EL-4·EL-7·EL-12·EL-13 완료, EL-5·EL-6·EL-8·EL-9·EL-10·EL-11은 세부 일부 완료)이다. EL-7은 계획 순서보다 앞서 E2021~E2028에, EL-13은 E2182~E2183에 끝났다(맥 ZIP 사용법은 E2270에서 elecpj README에 넣었고 실행 확인은 EL-11-06·07, Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다).

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 기본 완료 E1519~1522, a1a 진단 기준선 E1718; 종료 지연 원인 EL-5-01·다중 모니터 EL-5-02 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 일부(옵션·FSR 1.0 제품 연결·고해상도12개·배포 시작·강제 배율 E2080~E2128, 대응표 두 행 판정 E2190, CPU 상수/RCAS 경계 수정으로 실제 메뉴 AMD 오차0 E2192·WebGL2 미지원 별도 프로세스 시작 EL-6-06 E2407 완료; 안티앨리어싱 EL-6-08·09 E2759·장면 대조/SwiftShader 판정/성능 EL-6-01·02·04 E2760 완료; 다른 GPU 픽셀·성능·다중 모니터 EL-6-03·05·07 장치 확인 남음) |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | **완료(E2021~E2028, WebMCP 미지원 → electron-mcp-server)** |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(목록·로딩창·편집 Session·저장/cpppj 교차·제품 진입/복귀·객체/섬/지형 편집·Test Battle 왕복·시나리오 UI E1526~E1625, 특별 복귀 EL-8b3a(E1626~E1631·E2012·E2018·E2020), 편집 Client 수명 E1717·결과별 LAN 복구 기록 삭제 E1870, 새 맵 객체 삭제 EL-8b4d E2076, 편집 중 건설·간헐천·주문 저장 EL-8b3b2a E2136~E2144·한국어 섬 배치 대화상자 E2485·장부 경로 이동 EL-CP1472-1 E2510·CP1472 대응표 판정 EL-8-05 E2758 완료; 원본 동일 장면 대조 EL-8-01·02 일치 판정(E2790) 완료; 유닛·다리 배치 사용자 확인 EL-8-03·04 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(E1632~E2792: 서버·Client 전송/수명·대기실(EL-9c4)·일반 전투 시작·Native 장기 송신과 제품 활성화·LAN 전송(EL-9e1c3)·MOD 전투·저장(EL-9e2, E2195 마감)·복구 모듈·재접속 결정/인계·제품 배선 a~h·Native 건설/Carrier(i3a2a~c)·실제 두 창 Start/전투(EL-9e4a/b·c1~c5g)·실제 두 창 재접속(EL-9e3c2)·복구 자료 C++ 교차(EL-9g2c)·세 Client C++ 부분 대조(E2005~E2075)·C++ 세 창 전체 장면/패킷 수집(E2193~E2194)·같은 입력 JS 재생(E2196~E2323)·덤프 밖 전역 관측·수집·재생 결선(E2326~E2401)·LAN 10행 판정(E2325)·NSInfo HUD 제품 공장(E2426~E2574)·Players 목록(E2735~E2752)·LAN 이름 조회(E2734~E2753)·NB31 두 창(E2173) 완료, 묶음은2절; 메타 장면 본문·Client 결선·State19 분배기·자연 진입·초안 적용·실제 두 앱 관측(E2556~E2792, EL-9-17·18·20·22~24·26·28·55~63) 완료; EL-9-02~16·19·21·25·27·29~31·33~36·38~41·46·51·54·64·65 남음: 같은 조건 장면 대조(serial 36 차이·나머지 전역·다른 시작/자연 Deck/다른 Factory)·재접속 전체 복원·메타 정보창 송신 잔여/항해 거절 화면/접속 인계·두 창 잔여(주문 자연 획득·다른 PC 이름·Fort 순서·포트 충돌)·검색 두 앱 마감·행별 판정·교차 검증·사용자 확인) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 일부(EL-10a Edit·UCM 5건 E2152~E2172·NB31 EL-10b7 E2173 완료, 멀티 7건 중 EL-10-01 NB09 E2787 완료, EL-10-02~07 남음) |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525와 Linux x64 c1 E2185 완료; Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02) 실제 실행, Linux 새 ZIP·이름공간 제한·아이콘(EL-11-03~05 E2351 완료, 공백 경로 EL-11-08 남음), 맥(EL-11-06·07) 실행 남음 — c3a·d1 코드는 E2270 사용자 지정 선착수) |
| EL-12 | 보안·CSP·외부 접속 문서 | **완료**(EL-0 보안 기본값, E1703 LAN 이름 조회 접속 기록, CSP·탐색/권한·외부 접속 문서 EL-12a~c E2175~E2179, 최종 재감사 EL-12-01 E2791; 이후 새 IPC·권한·외부 접속이 바뀌면 그 부분만 재확인) |
| EL-13 | 문서·사용법 | **완료(E1722·E2182~E2183, README·실행 파일/도구 사용법·기술 도움말)** |

### 7.4 단계별 체크

끝난 세부 체크의 연결·검증 전문은 날짜별 보관본 7.4절(최근 [E2756](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425), 전체 목록은 0.1절 [완료 이력 요약](#e951-e1081))에 있고, 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문이 있다. **2026-12-15 E2320 뒤 정리부터 체크 목록은 최대 2단계**(상위 `EL-n` → 작업 항목 `EL-n-NN`)이고 그 아래는 설명 bullet 1단계만 둔다. 상위마다 ‘완료(…)’ 요약 줄과 남은 작업 항목을 두며(끝난 세부를 부모의 ‘완료:’ 줄로 모으는 2026-12-08 사용자 결정의 연장), 항목 끝 표지와 묶음 ID(EV·UV)는 [0.13](#verification-bundles), 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)를 따른다. 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후57, E2237 이후 현재56)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5<a id="el-5"></a> 해상도·전체화면·종료.** 완료 기준: 종료·해상도 목록·전체화면 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트)·EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6)·EL-5a1a 종료 진단 도구/비교 기준선(E1718, 제품 코드 변경 없음)·EL-5c1 전체화면 전환·저장(E1521, 두 Options·Alt+Enter·15초 복구·cpppj 호환 왕복·전체화면 재실행)·EL-5c2 전체화면 입력(E1522, F12 원본 커서·레터박스 밖 모니터 끝 스크롤). [종료](docs/elecpj-quit-20261201.md) · [해상도](docs/elecpj-resolution-20261201.md) · [진단](docs/elecpj-quit-isolation-1718-20261204.md)
  - [ ] **EL-5-01 창 반납 뒤 간헐 종료 지연 원인** (EL-5a1b) [검증] — E1715 첫 개발/E1717 첫 배포의30초 초과와 E1762 배포 peer 약20초 지연의 원인은 미확정이다(E1718~E1721 실제 창·E1992 새 배포 두 차례 약148~182ms 종료0으로 재현 없음). 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 기한 연장·강제 종료·미재현만으로 완료하지 않고 다른 채팅 프로세스를 종료하지 않는다. 완료 기준: 새 지연의 원인 구분 기록(LAN 실물 검증 마감 전 재감사). EV-5. [E1762](docs/elecpj-multiplayer-menu-1762-20261205.md) · [E1992](docs/elecpj-packaged-lan-start-1992-20261212.md)
  - [ ] **EL-5-02 다중 모니터·재실행** (EL-5c3) [장치] — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록(현재 DISPLAY1 하나). UV-4.
- [ ] **EL-6<a id="el-6"></a> 업스케일링(8차)·안티앨리어싱(후순위).** 완료 기준: FSR 1.0 또는 준하는 방식(WebGL2 표시 경로·EASU/RCAS 이식, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경 선택 차단)의 옵션·자동 전환·미지원 처리 검사와 화면 확인, 안티앨리어싱 옵션(기본 꺼짐)과 화면 확인.
  - 완료(E2080~E2192·E2407): 대체 확대 장치(EL-6a1a)·FSR 1.0 제품 결선과 C++ 픽셀 기준/대조·배포 시작(EL-6a1b1~b7, E2081~E2125)·옵션/미지원 처리(EL-6a2, E2082~E2091)·업스케일 해상도12개·재시작(EL-6a3a~c, E2095~E2108)·강제125/150/200% 배율(E2127~E2128)·대응표 판정(EL-6a4, E2190; `FsrConstants.cpp` adapt, `GpuPresenter.cpp`는 안티앨리어싱이 남아 partial)·CPU 단정도 상수/RCAS 범위 밖0 경계 수정으로 실제 메뉴 AMD 1080p/1440p/4K RGB 오차0(EL-6a1b8a, E2192)·WebGL2 미지원 실제 별도 프로세스의 고해상도 차단·설정 복구·기본 화면·종료0 두 차례(EL-6-06, E2407). [제품 FSR](docs/elecpj-fsr-product-2123-20261212.md) · [옵션 메뉴](docs/elecpj-upscale-menus-2091-20261212.md) · [고해상도](docs/elecpj-upscale-resolution-product-2108-20261212.md) · [WebGL2 미지원](docs/elecpj-webgl-unavailable-2407-20261216.md)
  - [x] **EL-6-01 SwiftShader 4K 잔여**(E2760) — 같은 입력·셰이더의 D3D11(AMD) 12조합 RGB 오차0, SwiftShader만 차이라 백엔드 부동소수 차이로 판정·허용(제품 표시 경로 아님, 다른 GPU는 EL-6-03). [근거](docs/elecpj-fsr-scenes-2760-20261218.md)
  - [x] **EL-6-02 실제 게임 장면 AMD C++ 대조**(E2760) — 1-1 대기·교전 3장면과 메뉴의 1080/1440/2160 출력 RGB 오차0. [근거](docs/elecpj-fsr-scenes-2760-20261218.md)
  - [ ] **EL-6-03 다른 물리 GPU 픽셀 대조** (EL-6a1b8b3) [장치] — 완료 기준: 다른 GPU 장치의 같은 대조 기록. UV-5.
  - [x] **EL-6-04 이 PC 전투 장면 연속 성능**(E2760) — 1-1 교전에서 300프레임씩 rAF 간격·GPU 동기 완료 측정: 기본 p50 31.2ms(32Hz), 4K FSR p50 62.6ms. [근거](docs/elecpj-fsr-scenes-2760-20261218.md)
  - [ ] **EL-6-05 다른 GPU/기기 성능** (EL-6a1b9b) [장치] — 완료 기준: 다른 장치의 같은 측정 기록. UV-5.
  - [ ] **EL-6-07 다른 DPI·다중 모니터 선택/복구** (EL-6a3d2) [장치] — 완료 기준: 실제 다른 배율·두 번째 모니터에서 선택/복구 확인 기록. UV-4.
  - [x] **EL-6-08·09 안티앨리어싱**(E2759) — `options.cfg`의 `antiAliasing`(기본 꺼짐)·두 Options 토글·IPC와 `PSAntiAlias`/`PSBlit` WebGL2 패스를 연결했고, AMD D3D11 합성12종·실제 메뉴4출력 C++ 오차0, 실제 창 켜기·재시작 복원·게임 중 끄기를 확인했다. `GpuPresenter.cpp` 행 adapt. [안티앨리어싱](docs/elecpj-anti-aliasing-2759-20261217.md)
- [x] **EL-7 4차 MCP(E2021~E2028).** WebMCP는 Electron 45.5.0 실제 앱에서 출처 격리 부족으로 미지원 판정(EL-7a, E2021)해 D-EL-3대로 [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 고정 로컬 설치·Netstorm 전용 포트/페이지 제한으로 연결했고(EL-7b, 대상 조회 경계 E2022·연결 E2025), 명시 MCP 모드의 게임 도구5·마우스/키 입력·Canvas PNG·소리 포함 WebM 녹화와 게임 반납·재초기화를 실제 창에서 확인했다(EL-7c, E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법·검증](docs/elecpj-mcp-local-2025-20261212.md) · [녹화](docs/elecpj-mcp-recording-2028-20261212.md)
  - 미해결 관측(E2636): Electron 정기 전체 첫 실행에서 `netstorm-mcp-server.test.mjs`의 첫 `list_pages`가 빈 목록이었다(단독 1/1 통과). E2641이 실패 메시지에 요청 경로·시각·응답 완료 여부를 더했고 그 뒤 Electron 전체 20회(E2642~E2795)에서 이 시험의 재발이 없다(E2773 첫 실행 실패는 다른 시험). 재발하면 그 진단으로 원인을 판정해 새 항목(EL-7-01)으로 등록한다(EL-7 완료 상태는 유지). [E2636](docs/elecpj-electron-regression-failure-2636-20261217.md) · [E2641](docs/elecpj-mcp-regression-diagnostic-2641-20261217.md)
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀, 새 맵 생성과 섬·다리 배치 조작.
  - 완료: EL-8a 맵 목록·파일(E1526~E1530; 기존 폴더와 사용자 `CustomMaps` 두 경로·무제한 목록·50행 두 열/작은 화면 스크롤·실제 영어/한국어503개 목록, a1 보호 파일 E1526·a2a 목록/메타 E1527·a2b 이관 장부 E1528·a3a 목록 IPC E1529·a3b `LoadEditable` 두 열 스크롤 E1530) · EL-8c 저장(E1602 CPP 양방향 교차, 전체7,269자산/896다리; `RawCampaignNewFort.inc` port, `NativeFortSnapshot.cpp`는 E1754에서 port, 실제 LAN/메타 caller 완료는 별도) · EL-8d Test Battle·편집 복귀(E1619~E1620, TEST01·English 없는 새 맵의 기본 English 생성·왕복/재열기) · EL-8e 시나리오 편집 UI(E1621~E1625, 초기 SP·기술·한글 AI·동맹·브리핑과 English 저장·Test Battle 반영, CPP 저장 바이트 대조) · <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창**(E1604~E1606, 공유 메뉴 진입점·실제 이관 계측·첫0%/4파일마다 진행률·재진입/재시작 표시, 두 열 목록은 원본 배치, [공통 계약](LEFT_JOBS.md#edit-first-load)) · EL-8f 같은 앱 재초기화의 편집 소비자 수명(E1717, 개발/새 x64의 Edit→메뉴→재초기화→Edit). [목록](docs/elecpj-editor-list-ui-20261201.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md) · [Test Battle](docs/elecpj-editor-test-battle-return-1620-20261203.md)
  - 완료(EL-8b 편집 세션·입력·섬/다리, E1531~E2144; `UberEditor`·`RawNewFort`·`NewFortManagerDevices`·`EditorFortFileDevices`·Editor island·`RawIslandAdd`/Placement·`RawBridgeEditor` 단위): 선택·신규 자료/Subscriber·Fort 장치·checkpoint와 실제 파일·등록 장치(EL-8b2, E1531~E1592), 보통/특별 진입·종료와 결과 음악·삭제 거래·이어 설치·Guide·`MoveDialog,br`·Yes 재접속(EL-8b3a, E1585~E1631·E1870·E2012·E2018·E2020), 같은 World 입력·팔레트·메뉴막대·객체 취득/이동/배치(EL-8b3b1, E1583~E1609), 편집 중 사제 Construct·Wind Temple·간헐천 저장 소유자0·회복 주문 `fullDeck=1`의 저장·재열기(EL-8b3b2a, E2136~E2144), 다리 품질·객체 메뉴·섬 창/드롭/저장·지형 삭제·새 맵 섬/거주 구역 이동·삭제(EL-8b4b~d, E1597~E1618·E2076; 섬 전체 이동/삭제는 원본에 없어 제외). [checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md) · [복귀](docs/elecpj-editor-main-menu-exit-20261202.md) · [객체 입력](docs/elecpj-editor-object-input-1609-20261202.md)
  - 완료(사용자 제보·CP1472 후속): 한국어 `PlacingIslands` 누락으로 섬 배치 대화상자가 예외로 멈추던 문제와 HTML 설명의 UTF-16 절단 수정(E2485, 새 x64 배포판 한/영 실제 창) · EL-CP1472-1 편집 장부 경로 이동 호환(`1594b2796`·E2510, 실제 x64 패키지와 사용자 저장소 이동 뒤 Edit 최초/재진입·재시작, [3.6](#el-cp1472)). [섬 배치](docs/elecpj-korean-island-dialog-2485-20261216.md) · [장부 이동](docs/elecpj-editor-relocation-2510-20261216.md)
  - [x] **EL-8-01 간헐천 원본 동일 장면 대조**<a id="el-8b3b2"></a>(E2790) — 원본 10.78 편집기에서 같은 맵에 간헐천을 놓고 Save as한 파일이 Electron 저장 직후 파일과 같은 `7a 01` 기록·2003바이트이고, 다시 연 맵을 저장하면 소유자 0으로 중립화된다(E2141 설명과 일치). [근거](docs/elecpj-original-editor-compare-2790-20261218.md)
  - [x] **EL-8-02 회복 주문 원본 동일 장면 대조**(E2790) — 저장 직후 기록이 같고, 저장본을 다시 열면 원본·Electron 모두 화면에서 주문이 보이지 않는다(Electron은 숨김 `flags=128` 객체가 같은 자리에 남아 `Lg.english`의 "사라지고 자리는 건설 불가"와 일치). 일치로 판정. [근거](docs/elecpj-original-editor-compare-2790-20261218.md)
  - [ ] **EL-8-03 편집 중 유닛·다리 배치** (EL-8b3b2c) [사용자] — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’)의 편집 Session 입력과 Save as 재열기. 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 완료 기준: 사용자 확인 기록. UV-2.
  - [ ] **EL-8-04 새 맵 다리 배치·저장/재열기** (EL-8b4e) [사용자] — 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 기존 맵의 다리 이동/삭제 검사는 E1597~E1601·E1609이고, 중단된 E2079 탐색은 완료가 아니다. 완료 기준: 사용자 확인 기록. UV-2.
  - [x] **EL-8-05 CP1472 장부 이동 대응표 판정**(E2758) — `EditorMapCatalogFiles.cpp` 행을 EL②로 판정해 base `b318a6326`·note를 갱신했고 `port-map` 통과. 제품 코드는 E2510에서 이미 반영. [판정](docs/elecpj-cp1472-port-map-2758-20261217.md)
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - 완료: EL-9a 로컬 서버(E1632~E1692; root57단위(port45·adapt12)를 보호 내부 Node worker에 이식, 개발/최종 x64 창의 기동/reset/종료·재시작·포트 반납, 별도 R.exe 없음) · EL-9b Client 전송/수명(E1693~E1716; TCP/UDP·MessagePort·Client owner/기록/지연·MOD 입장·hostname/bind·MissionNetwork·Root 로그인/서버 목록·자연 Client 생성/반납, 개발/배포 두 앱 TCP·UDP, `MetaConnectionRuntime`의 나머지 메타 본문은 partial). [앱/배포](docs/elecpj-local-root-app-1692-20261204.md) · [TCP 앱](docs/elecpj-lan-app-port-1696-20261204.md) · [UDP 앱](docs/elecpj-lan-udp-app-1708-20261204.md)
  - 완료(EL-9c 검색·로비, E1719~E1762·E1991~E1992; `UberLan`·`LanBattleLobby`·`MultiplayerOptionsWindow`·`RawMenuMultiplayer`·`NativeLocalServerLaunch`(`LocalServerProcess`는 보호 내부 `LocalRootService` adapt)·`RawLocalServerDiscovery`): 검색 몸체/Client66h(EL-9c1)·내부 서버 시작(EL-9c2)·메뉴 선행/현재 전역(EL-9c3b)·발견36/로컬38 접속과 로그인(EL-9c3a1·a4)·검색34/35와 공통 확정의 선행(E1723~E1735)·옵션 창/전체 Native 저장/현재 이름·State6(EL-9c3c1~3)·Connect0/메뉴·Cancel(EL-9c3c4a·b)·일반 Fort 로컬 대기실(EL-9c4; 두 앱 입장·취소 E1762, 두 창 Start E1991~E1992). [검색](docs/elecpj-local-server-discovery-1719-20261204.md) · [존재 범위](docs/elecpj-root-presence-profiles-1729-20261205.md) · [메뉴/Guide](docs/elecpj-meta-state-handoff-1735-20261205.md)
  - 완료(EL-9e1 전투 시작·EL-9e2 저장, E1763~E2195; `RawOrdinaryBattleStart`·`RawStateBattleStart`·`NativeJoinTestBattle`, 저장 `SavedStateFiles`·`SavedStateFileWrite` adapt·`RawSavedStateWrite`·읽기 `SavedStateFileRead`·`RawSavedStateRead` port): 일반 완료 규칙·상태 시작 수신·MOD 전투·두 앱 Start 제품 기준(EL-9e1a·b·d·e), 일반 LAN Fort 앞단(EL-9e1c1a), World/owner·State7 후반·자기/원격 Fort·전투 섬·FortDescend 준비·Native Join/입력 caller·완료/제품 caller(EL-9e1c2a~d·c2c1~c4b), LAN 전송·Native 로그인 지연 수신·두 World Ready(EL-9e1c3, E1788~E2191), 진행 상태 저장과 실제 C++ checkpoint 교차39건(EL-9e2, E2195). Patch1078 `Bind*Devices`는 제품 `tryInstallProductNativeClientDevices`(`netstorm.js`)가, Runtime 대여15종은 `RawSurfaceWorld` `bindRuntime`이 호출한다(2026-12-09 grep). [일반 완료](docs/elecpj-ordinary-battle-start-1763-20261205.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md)
  - <a id="el-9e3c1-progress"></a>완료(EL-9e3 재접속 a~h·실제 두 창, E1860~E2020): 복구 자료/저장소(EL-9e3a; `LanRecoverySession`·`ClientLanRecovery`)·재접속 결정/인계(EL-9e3b, `RawBattleReconnect` port)·제품 배선 a~h(State15 인수·원격 게시·거절 Tell·세션 반납·출하 복구 장치(`ProductLanRecoveryOwner`)·복구 캡처/LAN MOD 수명·StateReconnect/ForceServerDeath·입력 뒤 감시 Poll(`PollConnectionHealth`), E1874·E1885~E1900; `requestLanBattleReconnect`는 `elecpj/src/editor/netstorm-editor-state.js`의 일반 입력, `pollLanBattleReconnect`는 `webpj/www/netstorm.js`의 `battle.pollConnectionHealth`에서 호출, 2026-12-11 grep)·OS 서버 인수 대기 i1·63h 수신 복원 i2(E1901~E1902)·실제 개발/배포 두 창 인수와 시작 질문 Yes 재접속(EL-9e3c2, E2014~E2020). `UberReconnect.inc`는 Electron 행 partial(E1873). [캡슐](docs/elecpj-mod-lan-recovery-capsule-1860-20261209.md) · [요청 인계](docs/elecpj-battle-reconnect-request-1873-20261209.md) · [감시 Poll](docs/elecpj-health-frame-1900-20261211.md)
  - 완료(세 Client 일반 재접속의 선행, E1903~E1986): 장기 시간 수신기(i3a1)·Native 건설8F·ClientConstructionGlobals·Carrier15F(i3a2a~c, E1904~E1975)·두 Native Client 초기 배치(i3a2d1)·초기 전투 완료 비교·선출 인수/원격 입장(i3a3a·b)·SP 원본 비트·압축 객체·지형 캐시·+42·비영 seed·난수9,124호출·포트 재bind·직접 TCP UDP(i3a3c 일부, E1979~E1986). [시간 수신](docs/elecpj-clock-receiver-1903-20261211.md) · [Carrier](docs/webpj-native-carrier-session-lease-1975-20261212.md) · [선출](docs/elecpj-three-client-election-1978-20261212.md)
  - 완료(옛 i3a2d2 같은 조건 C++ 대조, E2005~E2303): 세 Client 초기 풀·링크·종속/부착·난수·Deck 부분 대조(E2005~E2075), C++ 세 창 전체 장면·Native 패킷505건(E2193~E2194), 같은 입력 JS 재생의 세 역할 전체 Session 무시0/차이0(b8, E2196~E2240), Client 간 차이 원인 b9a·b9b(E2241~E2245), 덤프 밖 전역 관측·시작 접두·번개 프레임 시각 수정·SP 물리(b9c1~b9c3c, E2246~E2255), 전역 범위 목록과 GameAux 필드/배열/송신/별도 소유자·Native 결선·Regular/pin·Session 사건의 같은 입력 일치(b9c3d0·d1·d2a1~d2a3c2c2c1, E2257~E2287), 건설 기록 재생(옛 d2a3c2c2c3: 파일 수명 c3a·실제 완성 c3b·같은 기록 C++ 대조/원인 판정 c3c, E2273~E2297; 전체 장면 L2 일치로 세지 않음), 원격 수입 실제 발생 수집(옛 d2a3c2c2c2a, E2303). [초기 풀](docs/elecpj-three-client-initial-pools-2005-20261212.md) · [C++ 장면](docs/elecpj-cpp-three-scene-capture-2193-20261213.md) · [전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md)
  - 완료(EL-9e4 실제 두 창, E1991~E2004): 개발/배포 Start(EL-9e4a·b)·양방향 이동·원격 화면·신전 건설(c1~c4)·생산·배치·완공·시험 주문·치유와 배포본 재검증(c5a~g)·localhost/현재 PC 이름(c6a). [Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [건설](docs/elecpj-lan-construction-1995-20261212.md) · [배포 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md)
  - 완료(판정·교차 자료): 대응표 밖 LAN14파일 7쌍(EL-9f2, E1700~E1987)·복구 자료 C++ 교차(EL-9g2c, E1988~E1990)·메타 그림 삭제 대조(EL-CP1447-META, E1731)·<a id="el-mp-unassigned"></a>미배정 mp todo13행 담당 배정(EL-9d-ASSIGN-13, E2197; status todo 유지, 배정 행은 아래 C 묶음 항목에 적음). 서버의 첫 bind 공유 정책(D-EL-6)과 과거 Windows10013/10048 관측은 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 7.4절에 있다. [복구 판정](docs/elecpj-lan-recovery-audit-1987-20261212.md) · [Client 교차](docs/elecpj-recovery-client-cross-1990-20261212.md) · [배정](docs/elecpj-meta-todo-assignment-2197-20261213.md)
  - <a id="el-9e3c1i"></a>**A. 같은 조건 C++↔JS 전체 LAN 장면(옛 i3a2d2, EV-1·EV-2).** 완료 기준: 서버 +4/+6/+36/+42·예측 영역·Client 시계 차이와 덤프 밖 전역이 로컬 장식·시간차·실제 결함으로 원인별 판정되고 결함은 수정된다. C++↔JS 같은 역할 일치를 Client 간 동일성으로, 합성 지도·Deck·외부 장치 대조를 전체 장면 일치로 세지 않는다.
  - 완료(EL-9-01, E2323): E2303 실제 세 Client 입력의 두 번째/세 번째 다리·이동·자연 수입을 remote6440까지20,384작업 재생했다. Native 내용물·HP/보상·공통 삭제의 장기 소유자 누락 수정 후 Node26/22의 전체 Session6개·기존 관측 전역 차이0, 수입 할당1회·SP1100→1300을 확인했다. [근거](docs/elecpj-native-content-income-2323-20261215.md).
  - [ ] **EL-9-02 Gameplay 전역** (옛 d2b) [검증] — 22필드·권한·배열(E2326·E2328), 이동 현재 권한·모드·두 TYPE(CP1470·1471, E2331·E2332), 하위 owner(Player/커서/선택/finder/world/에너지·카메라/진단) 관측기·수집·재생 결선(E2333·E2335·E2337)까지 했다. E2396 재생에서 host begin의 Gameplay 비교는 통과했으나 이후 State 진행창 차이로 전체 대조 전이다(EL-9-51). 완료 기준: 같은 입력 C++↔JS 대조 기록. EV-1.
  - [ ] **EL-9-03 표면·건설 전역** (옛 d2c) [검증] — TYPE(E2338·E2340)·SID 풀/해시/spot(E2342·E2344)·정적 SID 목록·섬(E2362~E2370, 실제 수집 E2374)·청크 지도(E2387~E2395, 실제 수집 E2396·숫자 방향 교정 E2401)의 독립 관측·같은 요청 수집·재생 결선을 마쳤다. 남은 것은 새 실제 자료의 같은 입력 재생 대조(EL-9-51 뒤)와 Session 덤프 밖 배치·도장/투표·보상의 필요 물리·대여 수명이다. 완료 기준: 같은 입력 대조 기록. EV-1.
  - [ ] **EL-9-04 State·연결 전역** (옛 d2d) [검증] — LocalState·시계·활동(E2346·E2348·E2352·E2353)과 연결 Registry(E2347·E2356·E2358·E2359·E2361)의 독립 관측·C++ 결선·수집·재생 결선을 마쳤다(미등록 노드 물리는 미해결, E2356). 남은 것은 실제 새 수집 자료 대조, 버퍼·지연 큐·패킷 장부·복구 원문(회귀 중 검토 초안 `extracted/e2355-registry-review/PLAN.md`)과 재접속/메타 잔여의 구분이다. Client 장기 설정·Chat·주변음·시간 감시 연결(E2377~E2404)은 E2396 진단 차이 해소의 일부다. 완료 기준: 같은 입력 대조 기록. EV-1.
  - [ ] **EL-9-05 Player·Fort·UI 전역** (옛 d2e) [검증] — Player/Core/Fort/변환/배지와 해당 장면에서 활성인 입력·창·문자 전역. Subscriber·배지는 회귀 중 JS 합성 초안만 있다(`extracted/e2353-subscriber-draft/PLAN.md`·`extracted/e2354-badges-draft/PLAN.md`, C++ 원문 대조 전). 표시·오디오·미사용 메타는 기존 별도 작업에 연결한다. 완료 기준: 같은 입력 대조 기록. EV-1.
  - <a id="el-9-nsinfo"></a>**A-1. NSInfo 실제 HUD와 E2396 재생 진행창 대조(EV-1).** E2412 재생의 진행창 serial 차이 원인 후보로 시작했다. 2026-12-16 미러 초안(`extracted/e2401-monitor-draft/mirror/`)은 EL-9-43~45·48·49로 모두 제품에 옮겼다. 시험용 대역을 쓴 부분은 제품 화면·LAN 일치로 세지 않는다.
  - 완료: EL-9-43 정리 순서(E2426) · EL-9-44 메뉴 장치 대여(E2428, 공유 웹 소스) · EL-9-45 실제 생성 조립(E2430) · EL-9-53 Uber 선택 지식 공장(E2433) · EL-9-47 메타 전투 설정 관측 빌드(E2432) · EL-9-48 PlayerInfo 입력 이전(E2434) · EL-9-49 BattleInfo 전투 옵션 관측 보존(E2551) · EL-9-50 `replaceUber` State7 재생성 시점(E2553) · EL-9-52 건설 기록 자연 배치의 C++ CRT 전체 바이트 대조(E2624). 실제 UI/CS/송신은 EL-9-22·23·25에 남는다. [생성 조립](docs/elecpj-ns-info-create-2430-20261216.md) · [State7 시점](docs/elecpj-lan-replace-uber-2553-20261216.md) · [자연 배치](docs/elecpj-build-record-placement-2624-20261217.md)
  - [ ] **EL-9-46 NSInfo 실제 장치·HUD 결선** [구현] — 입력 분배·조립 공장(E2524~E2539), 제품 공장 등록(E2541)·숨김 루트/참가자8행/버튼 출력(E2550)·130개 자식 C++ 대조(E2555)·메타 수신 갱신(E2574)까지 했다. 남은 것은 실제 메타 장면에서의 표시·입력·종단 대조다(자연 진입 EL-9-57 뒤). 완료 기준: 제품 호출자(grep)와 실제 이벤트/그리기/해제 순서의 cpppj 대조, Electron 대응표 `HudNsInfoMeta`·`NativeNsInfoInput`·`HudPlayerButtonDraw` 행 status·note 갱신. EV-1(EL-9-51). [제품 공장](docs/elecpj-ns-hud-product-2541-20261216.md) · [130개 자식](docs/elecpj-ns-hud-count-2555-20261216.md) · [수신 갱신](docs/elecpj-ns-info-refresh-2574-20261217.md)
  - [ ] **EL-9-64 LAN 진입 전 Gump serial 36 차이 원인** [판정] — E2563에서 현재 HUD를 적용한 뒤에도 host begin serial은 JS832/C++868이다. E2565 Fort 선행 count는 모두 201이고 serial은 556/592, E2567 분할선·NSInfo 루트도 모두 36 차이, E2568 메인 메뉴 count/serial은 C++185/371·JS167/335(첫 NSInfo 루트 200·182)라 차이는 NSInfo 생성 이전부터 있다. 원인 후보는 C++ 실제 Gump 메인 메뉴와 웹 별도 UI의 생성 차이다. 완료 기준: 차이가 처음 생기는 단계와 원인 판정(임의 보정 없음), 결함이면 수정 항목 등록. EV-1. [E2567](docs/elecpj-lan-hud-serial-2567-20261217.md) · [E2568](docs/elecpj-lan-menu-serial-2568-20261217.md)
  - [ ] **EL-9-51 E2396 재생 진행창 재대조** [검증] — EL-9-64 뒤 `elecpj/tests/fixtures/cpp-lan-socket-input-e2396` 입력을 다시 재생한다(host begin serial은 E2412 JS312 → E2563 현재 HUD 적용 뒤 JS832, C++868). E2418 Gump 보고(`elecpj/tests/fixtures/cpp-lan-gump-reports-e2396`, host frame57 201/592·대기 192/644·시작 175/947)와 JS 관측이 같은 처리 단계인지 먼저 확인하고 count/serial을 비교한다. 완료 기준: host·peer·remote의 Fort·대기·시작·안정화 시점 차이0 또는 원인 판정(임의 보정 없음)과 이어지는 재생 범위 기록. EV-1. [E2412](docs/elecpj-build-recorder-owner-2412-20261216.md) · [E2418](docs/elecpj-gump-report-2418-20261216.md) · [E2563](docs/elecpj-lan-serial-diagnostic-2563-20261217.md)
  - [ ] **EL-9-06 다른 시작 상태** (옛 d2f) [검증] — 첫 SP 읽기와 쓰기의 순서를 포함해 다른 실제 시작 상태를 골라 같은 입력 결과와 관측 범위를 판정한다. 완료 기준: 판정 기록. EV-2.
  - [ ] **EL-9-07 자연 저장 Deck C++ 입력 수집** (옛 b10a) [검증] — E2193 세 본문은00이었다. 완료 기준: 실제 C++ 세 창 LAN 전투에서 비어 있지 않은 Deck이 자연 저장되는 같은 실행의 입력/시각/IO·전체 장면을 독립 자료로 보존한 기록(합성 Deck 없음). EV-2.
  - [ ] **EL-9-08 자연 저장 Deck 같은 입력 JS 대조** (옛 b10b) [검증] — 완료 기준: EL-9-07 입력의 일반 로드·전체 Session을 JS 세 Client로 재생해 무시0/차이0 또는 원인 판정 기록. EV-2.
  - [ ] **EL-9-09 Factory/상태 조합 범위** (옛 b11a) [판정] — 완료 기준: 대조할 Factory/상태 조합 목록과 선정 근거(실제 C++ 경로, E2069~E2073 부분 대조와의 관계) 기록. EV-2 선행.
  - [ ] **EL-9-10 조합별 대조** (옛 b11b) [검증] — 완료 기준: EL-9-09 목록의 조합마다 실제 C++ 입력 수집과 같은 입력 JS 전체 장면 대조 기록. EV-2.
  - **B. 재접속 전체 복원(옛 i3a3c·i3b·i3c, EV-3·EV-8).** 완료 기준: 실제 세 Client의 호스트 끊김→선출 인수/원격 재입장→상태 복원을 주입 관찰 장치·성공 상태 주입 없이 확인하고 `UberReconnect.inc` 행을 판정해 옛 EL-9e3c1i·EL-9e3c1·EL-9e3c·EL-9e3이 닫힌다. 같은 필드의 원본 의미는 초기 전투 대조에서 판정됐다(서버 +4·+6 E2241, 거주 구역 +42 E2242, 같은 Client 예측 지형 변화 E2243).
  - [ ] **EL-9-11 재접속 예측 지형·난수·서버 내부값** (옛 i3a3c2b2b) [검증] — 전체 객체50BYTE 차이·비영 전투 seed·게임 난수 소비와 거주 구역·연결 필드를 동일 조건 CPP·실제 패킷과 대조한다. 원격 재입장 이후 차이를 임의 마스킹하지 않는다. 완료 기준: 차이0 또는 원인 판정. EV-3.
  - [ ] **EL-9-12 재접속 장면 호출 순서·예측 지형** (옛 i3a3c2c2b) [검증] — C++ 전체 장면이 생성하는 호출 순서·입력과 예측 지형 결과(재생성, C++ `RawTerrainStamp` 이후 영역 사이 난수 호출·재설정 포함)를 실제 재접속 장면에 비교한다. 완료 기준: 비교·판정 기록. EV-3.
  - [ ] **EL-9-13 메타 UDP 상속 복구 수명·반납** (옛 i3a3c3b2) [검증] — 메타 UDP를 상속하는 실제 복구에서 UDP와 다른 비동기 장치의 현재 수명·반납과 실제 소켓 포트. 완료 기준: 반납 기록. EV-3(EL-9-17 뒤).
  - [ ] **EL-9-14 MOD 고정 사본·불일치 진단** (옛 i3b1) [검증] — 완료 기준: MOD 켬 실제 세 Client 재접속에서 현재 전투 고정 사본 일치와 불일치/오류 거절 진단(Tell·중지)이 CPP와 같다. EV-3.
  - [ ] **EL-9-15 복구 뒤 MOD 실행 수명** (옛 i3b2) [검증] — 완료 기준: 원격 입장·복구 뒤 MOD 실행·종료·오류 중지와 반납이 CPP와 같다. EV-3.
  - [ ] **EL-9-16 `UberReconnect.inc` 행 최종 판정** (옛 i3c) [판정] — A·B 결과와 B 완료 기준을 대조해 Electron 대응표 행(현재 partial, elec 칸 `netstorm-lan-reconnect.js` 등 E1885~E1886 등록)의 완료/잔여를 판정한다. 완료 기준: 행 판정 기록. EV-8.
  - <a id="el-9d"></a>**C. 메타 장면(옛 EL-9d·EL-9e1c1b, 구현 뒤 EV-4).** 완료 기준: 실제 로컬 TCP 메타 장면의 전환·표시·입력. 배정13행(E2197)은 구현 완료가 아니며 착수 때 실제 호출 관계를 다시 확인한다.
  - [x] **EL-9-17 메타 상태/연결 인계**(E2647·E2668·E2762·E2768) — State19 본문·28~33·실제 분배기·연결 상태와 19→21 인계, 실패/반납 검사. [근거](docs/elecpj-meta-state-dispatch-2768-20261218.md)
  - [x] **EL-9-55 State19 실제 분배기·설치 전 표시/선택**(E2768) — 자연 분배기의 19에서 실제 장치·메타 World·메타 입력을 설치하고 메타 프레임 경로·반납·파일 실패를 검사했다. 실제 창 표시는 EL-9-57·EV-4. [근거](docs/elecpj-meta-state-dispatch-2768-20261218.md)
  - [x] **EL-9-56 메타 연결 상태 초안 적용**(E2762) — e2666 master 통지·e2667 7ch 로그인·e2669 peer 주소·e2670/e2671 State28~33 실행기와 상태 분배를 적용했다(e2649는 E2668과 중복이라 미사용). State19→28 연속 확인은 EL-9-55·57. [근거](docs/elecpj-meta-connected-drafts-2762-20261218.md)
  - [x] **EL-9-18 메타 Source 선택**<a id="el-9e1c"></a>(E2774·E2787) — `currentNativeBattleSource()`가 World 전송 → 현재 Meta Runtime(SharedNetwork) → 편집 전송 순으로 선택하고 모두 없으면 원문 Source 부재 오류를 유지하며(`product-test-battle-input.test.mjs` 메타 분기 시험), `ViewMeta`의 Descend는 Fort 하강 스냅샷 뒤 next19 예약을 연결했다(World 없으면 거부). 실제 JoinTestBattle은 개발자 이름 관문이 있어 두 창 시험 대상이 아니다. [근거](docs/elecpj-meta-two-app-2775-20261218.md)
  - [ ] **EL-9-19 메타 기하/투영** (EL-9d1b) [구현] — `NativeMetaGeometry`·`NativeMetaProjection`의 실제 계산/보정과 배정 `NativeSpring3d`(같은0x5c 필드·float/시각 경계, EL-9-20 rig 소비). 원근 좌표·보정/객체 배율·배치 통지·26h 수신/송신(E2576~E2583)과 spring 초기화/시간/연속(E2586~E2589)의 CPP 대조를 마쳤고 Rig 결선 쪽 float 경계가 남는다. 완료 기준: CPP 좌표/float 비트·현재 CS 대조(초기 물리만으로 완료 처리하지 않음).
  - [x] **EL-9-20 메타 장면/표시**(E2769·E2772) — 실제 창 진입·링/섬/참가자 목록/NSInfo 패널 표시, 종료 코드0. [근거](docs/elecpj-meta-interaction-2772-20261218.md)
  - [x] **EL-9-57 메타 자연 진입**(E2769) — `next19`를 받은 제품 프레임이 상태 분배기·장치를 만들고 실제 창에서 19→34→35→37(내장 서버)→38→26~29→33, 참가자·챌린지 링·환영 창 표시를 오류 0으로 관찰했다(e2728 예약 확장은 E2696과 중복이라 미적용). 입력·우클릭·인계는 EV-4. [근거](docs/elecpj-meta-natural-entry-2769-20261218.md)
  - [ ] **EL-9-21 State7 앞단 메타 정리·인계** (EL-9e1c1b2) [구현] — 메타 World/표시/입력 정리·장기 장치 인계·반납을 EL-9-20 장면 수명 뒤 같은 State7 앞단에 연결한다(값 경계의 Native token/현재 이름은 c1a 집중 검사에 포함했으며 실제 Meta 소비 완료로 세지 않음). 완료 기준: 정리/인계/반납 관측이 CPP와 같다. **E2801:** 1ah/1bh 인계의 State7 앞단이 메타 World를 정리하는 분기를 구현했다(실제 메타 장면의 정리·반납 관측은 남음). [근거](docs/elecpj-meta-battle-start-2801-20261218.md)
  - [x] **EL-9-22 메타 참가자**(E2775) — 두 창에서 참가자 생성·항해 이동·전투 좌석·이탈·창 닫기 뒤 목록 제거를 현재 CS/화면에 반영했고, 누락된 0x7b 주소 수신기를 연결했다. 채팅(EL-9-59)은 별도다. [근거](docs/elecpj-meta-two-app-2775-20261218.md)
  - [x] **EL-9-58 참가자 이동·좌석 효과 초안 적용**(E2764) — 22h 이동·좌석/슬롯 효과와 지면 효과 공개(공유 웹 소스), 현재 Client·두 전송표 결선, CPP 관측 대조. 실제 장면은 EV-4. [근거](docs/elecpj-meta-participant-drafts-2764-20261218.md)
  - [x] **EL-9-59 메타 채팅 초안 적용**(E2764) — 실제 CS·Chat 멤버/접두와 22h 뒤 갱신. [근거](docs/elecpj-meta-participant-drafts-2764-20261218.md)
  - [x] **EL-9-23 메타 전투 목록**(E2775·E2777) — 진입 때 전투 링 9개가 두 창에 생기고 좌석 참가·이탈·설명 변경이 두 화면에 반영됐다(종료 코드0). root 서버가 링을 고정하므로 24h 삭제는 단위 시험·C++ 관측(E2764/E2765) 대상이다. 옵션 변경 메뉴는 EL-9-25에 남는다. [근거](docs/elecpj-meta-description-chat-2777-20261218.md)
  - [x] **EL-9-60 전투 제거 초안 적용**(E2764) — 24h 본문·Client 결선, CPP 관측 대조, `NativeMetaBattleRemove.cpp` 행 갱신. [근거](docs/elecpj-meta-participant-drafts-2764-20261218.md)
  - [x] **EL-9-61 전투 설명 초안 적용**(E2765) — 71h 수신·Client 표시·확정/송신·두 전송표/TCP11·CS 주소 수명과 CPP 관측 대조. 실제 장면은 EV-4. [근거](docs/elecpj-meta-input-drafts-2765-20261218.md)
  - [x] **EL-9-24 메타 객체·포인터·플레이어 메뉴 입력**(E2772) — 항해·링/섬/바다 메뉴와 명령·좌석 참가를 실제 창에서 처리(선택/운반 입력·명령 분배 결선). [근거](docs/elecpj-meta-interaction-2772-20261218.md)
  - [x] **EL-9-63 객체·존·포인터·명령 입력 초안 적용**(E2765) — 객체/존 입력·CRT 서식·Client 객체 입력·포인터 분배·공유 입력기 결선·명령 장치와 CPP 관측 대조, 세 대응표 행 partial. 자연 입력은 EL-9-55·57 뒤. [근거](docs/elecpj-meta-input-drafts-2765-20261218.md)
  - [ ] **EL-9-25 메타 정보창 입력·송신** (옛 EL-9d3a 배정 행, 2026-12-15 분할) [구현] — 배정 `HtmlZsend`(87h 274BYTE·RequestMenu/세 문자열·현재11번 송신)·`NativeNsInfoInput`·`NativePlayerInfoInput`(현재 선택/버튼·상태/옵션 송신·메뉴)·`NativeBattleInfoInput`·`NativeBattleInfoMenus`(실제 입력·5종 메뉴·옵션/제외·재부착/송신, EL-9-23 옵션과 연결). 완료 기준: 각 정보창 입력·메뉴·송신 처리. **E2775:** `DecendToChalLevel`·`MetaRefresh` 단추와 입력 소비자를 연결했다(존이 하나뿐인 root 서버라 하강은 단위 시험만). **E2777:** 전투 설명 입력창과 메타 채팅 송신을 연결했다. **E2779:** 옵션 값·금지 유닛 메뉴의 송신과 상대 반영, 참가자 왼쪽/오른쪽 클릭을 두 창에서 확인했다(태그 대응·67h 수신기 결함 수정). **E2780:** `RequestMenu`·`RefreshPlayers` 소비자와 정렬 메뉴 화면을 마쳤다. **E2784:** PlayerInfo 추방 확인(Yes)으로 참가자가 전투에서 빠짐을 두 창에서 확인했다. 남은 것은 서버 HTML `<meta>`의 `Zsend` 세 문자열 송신과 시작 단추(참가자의 방장 접속 선행)뿐이다. [근거](docs/elecpj-meta-info-panel-2779-20261218.md) **E2800:** `Zsend` 세 문자열 송신과, 빠져 있던 서버 명령 페이지(41h) 화면 표시를 구현했다(단위 시험까지). 남은 것은 두 창에서의 서버 페이지·`Zsend` 왕복 관측(EV-4)과 시작 단추(방장 접속 선행)다. [근거](docs/elecpj-meta-zsend-2800-20261218.md)
  - [x] **EL-9-26 메타 그림**(E2775·E2779) — 두 창에서 참가자 섬 그림의 생성(입장)·갱신(항해 이동·좌석)·삭제(상대 창 닫기)와 정보창 준비/특수/계급/색 아이콘 출력을 화면으로 확인했다(Sprite 원문/픽셀/렌더러 E2717~E2730 선행). [근거](docs/elecpj-meta-two-app-2775-20261218.md)
  - [ ] **EL-9-27 메타 항해/오류** (EL-9d3c) [구현] — `NativeMetaSail`·`NativeMetaSailError`. 항해·오류·메뉴 초안은 EL-9-62다. 완료 기준: 목적지/항해 결과와 실패 안내의 상태·화면 검사. **E2775:** 두 창에서 항해 목적지가 상대 화면에 반영됨을 확인했고 `ChalSailPos` 대화창 단추를 연결했다. 서버 거절 오류(`NativeMetaSailError`)의 화면 확인만 남는다. **E2784:** 추방 뒤 재참가·잘못된 좌석 참가 명령으로는 서버 거절 안내(25h)를 재현하지 못했다. 거절 안내 화면은 서버가 상태 1~6을 보내는 상황(금지 목록·버전 불일치 등)을 만들어 확인해야 한다.
  - [x] **EL-9-62 항해·오류·항해 메뉴 초안 적용**(E2764·E2765) — 항해 본문/Client·실패 안내·객체 안내(공유 웹 소스)·빈 공간 항해 메뉴와 CPP 관측 대조. [근거](docs/elecpj-meta-input-drafts-2765-20261218.md)
  - [x] **EL-9-28 실제 메타 챌린지 링 우클릭**(E2772) — "Challenge Ring / About" 메뉴·도움말, Client 종료 코드0. [근거](docs/elecpj-meta-interaction-2772-20261218.md)
  - [ ] **EL-9-29 Native 접속 인계 시작 수신기**<a id="el-9c3c"></a> (EL-9c3c4c) [구현] — cpppj `InstallClientStateBattleStartReceivers`의 1ah/1bh 시작 수신기와 `UberGump::DispatchNativeBattleStart`·`RunNativeBattleState`를 제품 UI 부모에 연결한다(Electron에는 1bh 본문 `receiveClientBattleStartPeer`와 State7 앞단만 있다). 7c 로그인 수신기는 E2785에 이식했고 방장·참가자 준비 체크와 시작 단추 조건은 E2782에서 두 창으로 관측했다. 완료 기준: 수신기·caller의 단위 시험과 CPP가 선택하는 저장 경로 대조(실제 두 앱 관측은 EL-9-65). EV-4. [근거](docs/elecpj-meta-start-2782-20261218.md) **E2801:** 수신기 두 개·다음 Poll/직접 실행 인계·State7/8 결선을 구현하고 단위·같은 PC host 종단 시험을 마쳤다. 남은 것은 CPP 저장 경로 대조(EL-9-30)와 참가자 직접 실행의 실제 접속(EL-9-65)이다.
  - [x] **EL-9-30 제품 접속 인계 마감** (EL-9e1c2c4c) [구현·검증] — E1856 `dispatchNativeBattleStart`가 명시 오류로 남긴 실제 State 부모 인계와 메타 진입의 전체 저장. 일반 LAN Start 쪽 전체 저장·두 앱 인계는 E1849, State7 앞단 저장은 E1765 선행이며 FortDescend 입력을 임의 추가하지 않는다. 완료 기준: CPP가 선택하는 실제 저장 경로의 단위 검사와 전체 저장 기록(개발/배포 두 앱 관측은 EL-9-65). 선행은 EL-9-29다. EV-4. **E2802:** State 부모 인계(E2801)와 메타 진입의 전체 저장을 연결하고 단위 검사로 확인했다(두 앱 관측은 EL-9-65). [근거](docs/elecpj-meta-entry-save-2802-20261218.md)
  - [ ] **EL-9-65 두 대 PC 메타 시작 인계 관측** [장치] — 참가자는 방장에게 자기 `gameServerPort`로 접속하므로 같은 PC에서는 두 번째 앱이 포트를 열 수 없다(원본도 같은 한계, E2782). 완료 기준: 서로 다른 두 PC(AGENTS 예외 호스트 VM 포함, 격리 사용자 자료)에서 개발/배포 두 앱의 7c 접속·시작 수신·전투 State 인계 관측 기록. 선행 EL-9-29·30. EV-4·UV-5.
  - <a id="el-9e4"></a>**E. 실제 두 창 잔여·검색(옛 EL-9e4·EL-9c3a, EV-5).** 완료 기준: 개발/배포 두 실행본의 관측·판정 기록(별도 창 실행 확인 규칙, 공격/포획·희생·승리 검사는 사용자 제한을 따른다).
  - 완료: EL-9-32 다른 LAN PC 이름의 로컬 전용 해석(E2734 외부 DNS 제거·E2741 취소/반납·E2753 Player 동기 조회, 같은 PC 모의 응답과 개발/배포 두 창 IPC; 실제 다른 PC는 EL-9-33) · EL-9-42 일반 LAN Players 표시(E2735 원문530관측·E2736 막대/F9 결선·E2745/E2747 개발/배포 두 창·E2749 랭크 진단·E2751/2752 레벨 차이는 각 Client의 현재 Core 차이로 판정, 메타·저장 복구 장부로 일반화하지 않음). [동기 이름](docs/elecpj-sync-lan-name-2753-20261217.md) · [Core 판정](docs/elecpj-players-core-comparison-2751-20261217.md)
  - [ ] **EL-9-31 주문 자연 획득** (EL-9e4c5h) [검증] — 완료 기준: 두 창 관측 기록(사용자 제한 검사 제외). EV-5.
  - [ ] **EL-9-33 실제 다른 PC 이름** (EL-9e4c6b2) [장치] — 완료 기준: 같은 LAN의 다른 PC 이름으로 Player 메뉴 입력이 동작한 두 창 관측. UV-5.
  - [ ] **EL-9-34 두 창 Fort 준비 순서 판정** (EL-9e4d) [검증] — 한 프로세스 두 Client에서 단계14/Ready 뒤 Fort 패킷이 도착한 E1916 관측을 배포 기본 구성과 CPP에 대조한다. E2193 실제 C++ 세 창은 로컬 로그인14 뒤 로딩창이 유지되는 초기5066/6760/6760슬롯과 후속 로딩창 소멸·7245슬롯을 보였다. 완료 기준: 양쪽 Fort 적용과 실제 HUD/게임 시작 순서 및 영향·판정 기록. EV-5. [E1916](docs/elecpj-reconnect-fort-settle-1916-20261211.md) · [C++ 관측](docs/elecpj-cpp-three-scene-capture-2193-20261213.md)
  - [ ] **EL-9-35 검색34/35 재송신·만료**<a id="el-9c3a"></a> (EL-9c3a2) [검증] — 같은 Client CRT·현재 NSInfo broadcast port/두 기한·실제 UDP open/broadcast·선택한 실제 서버 존재 조회/팔레트(`ClientChallengeGlobals` 등 실제 선행은 이식 때 세분화). 완료 기준: 실제 Root 찾기·재송신/만료와 실패/수명 경계(임의 존재/성공값 대체 없음). EV-5. [검색](docs/elecpj-local-search-runtime-1725-20261205.md) **E2792 관측:** 두 창 메타 시험(`smoke-meta-start.mjs` 앱 로그)에서 서버가 없는 첫 앱은 State34 시작 뒤 State35를 163회 돌고 약 5.05초 만에 만료해 State37(내장 서버 실행)로 넘어갔고(코드의 `searchEnd=wall+5`와 일치, 재송신 간격은 0.5~0.599초), 서버가 있는 둘째 앱은 약 0.17초 만에 발견해 State36→26으로 갔다. 재송신 횟수의 직접 계수와 실패/수명 경계는 남는다.
  - [ ] **EL-9-36 공통 확정 프레임의 두 창 마감** (EL-9c3a3) [검증] — 다섯144BYTE Request/Poll/Run의 순서와 비동기 부모 재개를 실제 화면/입력에 결합해 정상 앱 검색34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포에서 확인한다(26 이후 메타 본문은 EV-4와 함께 판정). 완료 기준: phase/old·즉시/다음 예약·재진입/종료/재시도 관측. EV-5. [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md)
  - [x] **EL-9-66 프로토콜·프로필 선택 화면 취소 복귀** [구현](E2796) — 최상위 Cancel → `LeaveBattle(2,2)` → 일반 Fort State3 복귀, 프로필·설정 보존, 하위 입력/대기실 Cancel 유지. 한글 대기실 `취소` 단추 누락 함께 수정. [근거](docs/elecpj-multiplayer-cancel-2796-20261218.md)
  - [x] **EL-9-67 취소 복귀·재진입 실제 검증** [검증, EV-5](E2796·E2799) — `smoke-multiplayer-cancel.mjs`로 영어/한국어 개발·새 Windows x64 ZIP에서 3회 왕복·Campaign/Options 재진입·하위 취소·Host 대기실 취소·정상 종료0 확인. [근거](docs/elecpj-multiplayer-cancel-2796-20261218.md)
  - [ ] **EL-9-54 대기실 포트 반납 간헐 충돌** [판정·검증] — E2444 전체 회귀의 취소 뒤 같은 포트 재할당에서 Winsock 10048이 발생했다. 단독 60회와 E2445 전체 재회귀는 통과했으나 포트 점유와 listener 반납 지연은 구별하지 못했다. 완료 기준: 재현 또는 원인 판정과 필요한 수정·회귀. EV-5. [E2444](docs/elecpj-electron-regression-failure-2444-20261216.md) · [E2445](docs/elecpj-electron-regression-2445-20261216.md).
  - <a id="el-9g"></a>**F. 판정·교차 접속·사용자 확인(옛 EL-9f·EL-9g, EV-8·EV-6·UV-2).** 교차 접속은 추가 확인이다(D-EL-6 서버 UDP 첫 bind 공유, CP1446~1447 반영 완료).
  - <a id="el-9f"></a>완료(EL-9-37, E2325): E1511 LAN 10행의 oldBase→base와 현재 제품 caller를 대조해 웹10행·Electron 담당3행 note에 개별 판정을 기록했다. 일반 LAN 반영과 기존 메타/재접속 잔여를 구분했으며 새 누락은 EL-9-42다. [근거](docs/elecpj-lan-delta-audit-2325-20261215.md).
  - [ ] **EL-9-38 CPP 서버 ↔ elecpj Client** (EL-9g2a) [검증] — 현재 CPP 제품 R.exe 선기동/Client 선기동 두 순서의 검색·입장·Start. 완료 기준: 순서별 결과 기록. EV-6. [CPP 수정](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
  - [ ] **EL-9-39 elecpj 내장 서버 ↔ CPP Netstorm.exe** (EL-9g2b) [검증] — 같은 두 순서. 완료 기준: 순서별 결과 기록. EV-6.
  - [ ] **EL-9-40 사용자 확인 절차 준비** (EL-9g1a) [문서] — EV-5 뒤 개발/배포 실행 절차와 확인 항목(입장·Start·전투·재접속)을 단위 문서와 elecpj README에 정리한다. 완료 기준: 사용자가 따라 할 절차 문서. UV-2 선행.
  - [ ] **EL-9-41 두 elecpj 실행본 LAN 전투 확인** (EL-9g1b) [사용자] — 완료 기준: 사용자 확인 결과와 지적 반영 단위 기록. UV-2.
- [ ] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 완료 기준: 건별 판정·수정 기록.
  - [x] EL-10a Edit·UCM 5건(E2152~E2172) — EL-10a1 NB07 새 맵 이름 중복 안내·기존 맵 미열기(E2152) · EL-10a2 NB08 User Made Campaign 열거/IPC/Tell/제품 목록, 영어·한국어 68개 링크(E2154~E2159) · EL-10a3 NB14 MP fort의 목록 제외·직접 열기 거부(E2163~E2164) · EL-10a4 NB24 긴 제목 표시79바이트·문자 경계(E2162) · EL-10a5 NB33 아이스 타워 섬 정리와 두 기존 맵 삭제·저장/재열기(E2166~E2172). [NB07](docs/elecpj-editor-duplicate-nb07-2152-20261212.md) · [NB08](docs/elecpj-user-campaign-product-2159-20261212.md) · [NB14](docs/elecpj-editor-multiplayer-guard-2164-20261212.md) · [NB24](docs/elecpj-user-campaign-long-title-2162-20261212.md) · [NB33](docs/elecpj-editor-ice-delete-fix-2172-20261212.md)
  - 완료: EL-10b7 NB31 해상도 재시작 뒤 로그인 잔류(E2173; 공식 존 재시작 경로는 해당 없음, 실제 LAN 두 창에서 즉시 해상도 변경 뒤 연결·이동 전달·종료와 포트 반납). 남은 멀티 7건은 EL-9 뒤 EV-7이다. [판정](docs/elecpj-lan-resolution-nb31-2173-20261212.md) · [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md)
  - [x] **EL-10-01 NB09 길드 태그 메뉴**<a id="el-10b"></a>(E2787) — 이름표 작성기가 cpppj처럼 긴 태그를 줄여 서식에 맞추고(단위 시험 `native-meta-participant-name.test.mjs`) 실제 두 창에서 29자 태그·60자 이름의 참가자 이름표(122바이트)를 다시 만든 뒤 그 참가자를 오른쪽 클릭해도 오류 없이 메뉴가 열린다(`smoke-meta-tag.mjs`, 오류 0·종료 코드 0).
  - [ ] **EL-10-02 NB12 Battlemaster 시작 중 입력** (EL-10b2) [구현·검증] — 완료 기준: 입력 중 시작돼도 게임에서 즉시 나가지 않음 검사. EV-7. 선행 [CP-MPBUG-1](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인).
  - [ ] **EL-10-03 NB15 원격 애시드 바리케이드 회전** (EL-10b3) [구현·검증] — 완료 기준: 원격 Client의 회전 반영 검사. EV-7. 선행 [CP-MPBUG-2](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인).
  - [ ] **EL-10-04 NB16 원격 벌프 줍기** (EL-10b4) [구현·검증] — 완료 기준: 원격 Client의 줍기 반영 검사. EV-7. 선행 [CP-MPBUG-3](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인).
  - [ ] **EL-10-05 NB17 원격 벌프 내려놓기** (EL-10b5) [구현·검증] — 완료 기준: 원격 Client의 내려놓기 반영 검사. EV-7. 선행 [CP-MPBUG-3](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인).
  - [ ] **EL-10-06 NB30 호스트 종료 시 fort 보존** (EL-10b6) [구현·검증] — 완료 기준: 모든 fort 적재 전 호스트가 끝나도 fort 자료·통계가 보존되는지 검사. EV-7. 선행 [CP-MPBUG-4](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인).
  - [ ] **EL-10-07 NB34 원격 HP 표시** (EL-10b8) [구현·검증] — 완료 기준: 원격 Client의 HP(특히 Whirlibase)가 전체로 되돌아 보이지 않음 검사. EV-7. 선행 [CP-MPBUG-5](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인).
- [ ] **EL-11<a id="el-11"></a> 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - 완료: EL-11a 패키징 도구·배치(E1523, 고정 도구·`Netstorm.exe` 11.01·원본 PE 아이콘·자산509개·외장 fonts·Windows x64 실제 실행) · EL-11b1 Windows x64 bat(E1525, 입력/취소·한글/공백 경로 ZIP·압축 해제 실제 실행) · EL-11b2 Windows ARM64 bat(E1525, ZIP 생성·PE0xaa64 정적 검사) · EL-11e favicon·창 아이콘(E1524, 응답 바이트 동일·창16/32픽셀 차이0). [a](docs/elecpj-packaging-20261201.md) · [b1·b2](docs/elecpj-windows-distribution-20261201.md) · [e](docs/elecpj-icons-20261201.md)
  - 완료: EL-11c1 리눅스 x64 sh(E2185; `package-linux-x64.sh`·`package-linux-arm64.sh`의 인수·입력·빈 값 취소·기존 파일 보존, x64 압축 해제본의 WSLg 실제 메뉴·1-1·저장·종료0, `--no-sandbox` 미사용)와 사용자 지정 선착수 코드(E2270; 맥 `package-mac-arm64.sh`·`tools/package-mac.sh`, Linux ZIP `run-netstorm.sh` 이름공간 제한 안내, Windows 대역 검사까지). [Linux](docs/elecpj-linux-distribution-2185-20261212.md) · [E2270](docs/elecpj-deploy-scripts-2270-20261214.md)
  - 완료: **EL-11-03·04·05(E2351)** — Debian x64의 새 ZIP 2,663항목·실행 파일/도우미0755, ZIP 검사4/4·실행 도우미3/3, 실제 이름공간 제한에서 실패133·한/영 안내·root/4755 설정 뒤 Wayland 메뉴·1-1·저장·종료0·커널 샌드박스, X11 아이콘 원본32픽셀 차이0과 Wayland 장식 표시를 확인했다. 기본 Wayland 숨겨진 창 대기도 수정했다. setuid 공백 경로 한계는 아래 EL-11-08이다. [근거](docs/elecpj-linux-verification-2351-20261215.md).
  - 완료(사용자 제보, E2437): 오래된 CRLF 글꼴 체크아웃 대신 매니페스트에 등록된 글꼴·허가문을 검증한 웹 공개 자산으로 동봉하도록 고치고 Windows x64 ZIP 생성·510개 자산 해시를 확인했다. [근거](docs/elecpj-package-font-bytes-2437-20261216.md)
  - [ ] **EL-11-01 Windows ARM64 실제 실행** (EL-11b3) [장치] — 완료 기준: ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인. UV-5.
  - [ ] **EL-11-02 리눅스 ARM64 실제 실행** (EL-11c2) [장치] — E2185에서 ZIP 생성·AArch64 ELF·무결성을 확인했다. 완료 기준: ARM64 장치의 압축 해제 실행 기록과 elecpj README의 Linux ARM64 사용법 보탬. UV-5.
  - [ ] **EL-11-06 맥 패키징/서명** (EL-11d1) [장치] — E2270 스크립트(11.01 표시 버전, 맥 번들의 버전·아이콘·arm64 검증, 대역 검사5/5·합성 번들1/1)를 macOS에서 실행한다. 완료 기준: 매개변수·저장 위치 입력·빈 값 취소·ZIP 생성, ad-hoc 서명과 외장 글꼴/아이콘 경로 확인. UV-5.
  - [ ] **EL-11-07 맥 압축 해제 실행** (EL-11d2) [장치] — 완료 기준: Apple Silicon에서 메뉴·미션·저장·정상 종료, 앱 아이콘 실제 표시 확인. UV-5.
  - [ ] **EL-11-08 setuid 샌드박스의 공백 경로** [구현·검증] — E2351 실제 이름공간 제한에서 root/4755 도우미 경로가 공백에서 잘려 종료133, 공백 없는 동일 ZIP은 정상 실행됨을 확인했다. 현재 사용법은 해당 환경에서 공백 없는 폴더에 압축 해제다. 완료 기준: 샌드박스를 유지하는 안전한 경로 해결과 실제 제한/공백 경로의 메뉴·미션·저장·종료 확인. EV-10. [근거](docs/elecpj-linux-verification-2351-20261215.md).
- [x] **EL-12 보안·외부 접속(최종 재감사 E2791 완료).** CSP·창 이동/새 창·권한 검사와 외부 접속 감사의 세부 단위는 완료했다. 남은 기능을 구현할 때마다 보안을 확인하고 마지막에 최종 재감사한다. 모드 호환을 위한 CSP 인라인/eval 허용 제약은 EL-12a 문서에 기록했다.
  - 완료: EL-12a CSP(E2177; 실제 모드 iframe·Worker와 캠페인 실행 중 위반0·HTTP 차단, 인라인/eval 허용 제약 기록) · EL-12b 탐색·권한(E2175·E2178; 외부 이동·새 창 차단, 허용 링크 전달, 네 권한의 요청/조회·하위 프레임 거부) · EL-12c 외부 접속 문서(E2179; 링크·OS resolver·LAN·로컬 MCP·글꼴·구 검증 경로 정적 감사). E2179에서 한때 닫은 상위는 E2180에서 최종 재감사 조건으로 다시 열었다. [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [권한](docs/elecpj-permission-origin-2175-20261212.md) · [실제 창](docs/elecpj-navigation-permission-2178-20261212.md)
  - [x] **EL-12-01 최종 재감사**<a id="el-12d"></a>(E2791, 현재 소스 기준) — CSP·탐색/새 창·권한 실제 창 검사 세 개를 다시 실행해 모두 통과했고 창 설정·preload·외부 접속 항목을 다시 확인했다. 남은 EL-9·EL-10 기능이 바뀌면 새 IPC·권한·외부 접속 여부만 재확인한다. [근거](docs/elecpj-security-reaudit-2791-20261218.md)
- [x] **EL-13 문서·기술 도움말(E1722·E2182~E2183).** EL-13a 실행 파일·도구 사용법(E2182; Windows x64 배포의 실행 파일은 `Netstorm.exe` 하나이고 로컬 서버는 게임에 내장, 개발·패키징·검사 도구) · EL-13b elecpj README 현행화(E1722; 현재 단계 줄은 README 최신화 때 갱신) · EL-13c TechnicalHelp2의 앱 내부 기술 도움말 대체(E2183; 영어·한국어 메인/미션 메뉴, 대응표 두 행 adapt, 웹 기존 메뉴 불변). 맥 ZIP 사용법은 E2270에서 README에 넣었고(macOS 실행 확인은 EL-11-06·07), Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다. [사용법](docs/elecpj-executables-and-tools-2182-20261212.md) · [기술 도움말](docs/elecpj-technical-help-2183-20261212.md) · [README](elecpj/README.md)
<a id="el-single-play-check"></a>
- [x] **EL-SPV-1 Electron 실제 창 싱글플레이 승리·진행 저장 확인(2026-12-11 사용자 결정 등록, 상위 수에 세지 않음).** 개발 실행(EL-SPV-1a E2132)과 새 Windows x64 ZIP 압축 해제본(EL-SPV-1b E2134)에서 각각 새 격리 데이터의 1-1 아군 AI 자연 승리·`Saves/options.cfg` 완료값·별도 프로세스 재시작·실제 1-2 브리핑을 확인했다. 기본 자금·기술·난이도·규칙을 유지했다(E2131 아군 AI 시작 보존 확인). [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) · [ZIP](docs/elecpj-packaged-ally-victory-2134-20261212.md)
- **사용자 추가 요구 EL-LPRC-1~2(2026-12-06 등록, 상위 수에 세지 않음, EL-LPRC-1·2a 완료 E1922~E1924, 2b 메타맵(EL-LPRC-2-01)은 메타 입력 EL-9-24 뒤).** 체크와 완료 기준은 [0.10](#long-press-right-click)에 있다. 웹 공유 입력 변환(WB-LPRC-2) 위에서 `options.cfg` 교차 호환과 편집기·메타맵 경로를 확인한다.

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **2026-12-12 공통 사용자 결정: 생산 덱 유닛24개 초과 최소2열.** 네 판본 공통이며 원본과의 의도적 차이다. 웹·Electron은 [WB-DECKCOL-1·EL-DECKCOL-1](#wb-el-deck-columns)로 E2053~E2062에 완료했다. [공통 규칙](docs/production-deck-columns-20261212.md)
- **2026-12-11 사용자 결정 3건(E1905 뒤 정리 보고에 대한 답).** ① Electron 실제 창 싱글플레이 승리·진행 저장 확인을 [EL-SPV-1](#el-single-play-check)로 등록한다(E2132·E2134 완료). ② EL-8b3a2b2c(저장 있는 Yes 복귀)는 별도 Node 검사 단위 없이 EL-9e3c2 실제 두 창 검사와 함께 닫는다. ③ 길게 눌러 오른쪽 클릭 WB-LPRC-1~3·EL-LPRC-1~2를 바로 다음 작업으로 한다(당시 0.1 다음 작업 1, WB-LPRC-4는 D11 보류 유지; E1906~E1924에서 WB-LPRC-1~3·EL-LPRC-1·2a 완료).
- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Electron E1721 정책을 유지했고 사용자 결정에 따라 CPP도 CP1446~1447에서 같게 고쳤다. 남은 것은 수정된 양쪽 실행본의 교차 실물 검사(EL-9-38·39, EV-6)다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가했다**(`port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, `[web-split]`, mp todo). LAN 재접속 분기는 EL-9의 B 묶음(EL-9-11~16)에서 함수별로 판정한다.
- **EL-10b7 완료 기준 확정(2026-12-04 사용자 확인):** 공식 존 서버 대신 로컬 서버로 재현 경로를 정하고, "해당 없음" 판정 기록도 완료로 인정한다. E2173에서 이 기준으로 완료했다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c(E2021~E2028; WebMCP 미지원 판정 뒤 electron-mcp-server)에서 끝났다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다.
- **D-EL-5 첫 Edit 로딩창 우선 지시 완료(E1604~E1606).** 두 열 목록은 원본 배치다. [근거](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** `3d4fe4701`로 공통 규칙 대상에 elecpj가 들어갔다. ‘Netstorm.exe 외 실행 파일 사용법’ 대상이 cpppj·dotnetpj뿐인 것은 의도다(로컬 서버를 게임에 내장해 elecpj는 별도 실행 파일을 만들지 않음). `wepbj` 오타 수정(`4b9eb5a34`)·배포 스크립트 규칙 해결 경과는 [E1828 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828) 7.5절에 있다.
- **D11(공통, 보류, 2026-12-06): 조각 회전 대체 방안.** 길게 눌러 오른쪽 클릭에서 조각을 든 상태의 회전은 변환하지 않으며, 그 대체 방안은 사용자 지시로 보류한다. 사용자가 나중에 결정해 알려 줄 때까지 고르거나 착수하지 않는다. 후보와 권고는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11), 결정 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)에 있다.

## 8. 정리 기록

**2026-12-18 E2795 뒤 문서 정리.** AGENTS.md 정리 규칙1~3을 적용했다. 정리 전 저장소 원문 {size:,}바이트·SHA-256 `{sha}`(`b9a787632`)이고 이관 원문은 [E2795 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261218-through-wb04-e2795)에 있다. 지난 정리 `43b8c4931`(20261217-157) 뒤 81커밋(WB35·DN46, CP·CM 없음)이며 `cpppj/src`와 AGENTS.md(마지막 `309ffd034`)는 바뀌지 않아 7.1 요약은 현행과 맞다. 같은 날 사용자 요청으로 웹 Node26·Node22·Electron 전체 회귀 3종(E2793~E2795)을 소스 `b9a787632`에서 순차 실행했고 모두 통과했다.

- **뺀 것(보관본으로):** 머리 현재 상태 문단과 재개 전 확인 4줄(첫 일·미반영 초안·남은 큰 일), 0.1 현재 위치 문단(2026-12-17 중지), 0.1 기준 값·최신 검증 표의 옛 행(E2781·E2773 첫 실행 실패·E2786·E2783)과 낡은 문장, elecpj 자율 진행 순서 1~20, 3.6 2026-12-17 재검사 문단, 7.2~7.4의 낡은 집계·상태 줄(EL-8·EL-9·EL-12 행, EL-9-29·30 원문), 8절 2026-12-17 정리 기록.
- **새로 넣은 것(③ 분할):** EL-9-29·30을 구현(시작 수신기·`dispatchNativeBattleStart` 연결·전체 저장 단위 검사)과 두 대 PC 관측으로 나눠 새 항목 EL-9-65 [장치]를 등록하고(UV-5·EV-4에 포함), elecpj 자율 순서 14단계(끝난 묶음 요약 포함), 2절 행4개(E2757~E2760·E2762~E2787·E2790~E2792·정기 단위).
- **바로잡은 것:** 머리·재개 전 확인이 2026-12-17 중지 기준이던 것, 순서 18(EL-8-01·02)·20(EL-12-01)이 E2790·E2791에 끝났는데 남은 순서에 있던 것, 순서 1~5번의 완료분(회귀·EL-9-55~63), 0.1 기준 값 cpppj 행의 EL-8-05 "남음"(E2758 완료), 번들 크기(6,157,566→6,160,591바이트)·마지막 웹 소스 변경(E2736→E2777 `037e91acf`), 7.2 Electron 대응표 집계(partial35·todo30 → partial46·todo18, `port-map --check` 실측), 7.3 상위 체크 수(7/14 → 8/14), EV-1·EV-4·EV-11·EV-12·UV-5 행, E2636 MCP 재발 없음 횟수(14회 → 20회).
- **완료 전환:** EL-12 상위 체크를 `[x]`로 바꿨다(하위 EL-12-01이 E2791에 끝났고 나머지는 이미 완료). 다른 항목은 완료 기준이 채워지지 않았다 — EL-9-19(Rig float 경계 대조 전)·21(State7 정리 연결 전)·25(Zsend 세 문자열·시작 단추 송신 전)·27(거절 안내 화면 미재현)·46(실제 HUD 종단 전)·35(재송신 직접 계수 전).
- **재검사:** 웹 대응표1,160행·오류0·partial/todo0·판정 필요0(① 자동5행)·대응표 밖51파일(`port-map` exit0), Electron228행 원천 일치(`port-map --check` exit0)·경계56파일·28곳/15파일, 웹 번들6,160,591바이트가 마지막 웹 소스 변경 E2777과 같은 커밋(`bundle-fresh` 통과), fixture manifest1,351항목, 정기 차수(Electron 0/3·Node26 0/4·Node22 0/8)는 이번 회귀 3종으로 재설정했다. 제품 소스·번들 변경은 없고, 회귀 실행 중 다른 채팅이 만든 dotnetpj 미커밋 변경은 이 정리에서 stage하지 않는다.

이전 정리(2026-12-17 E2756 뒤)의 기록은 [E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756) 8절, 그 앞(E2425 정리)은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 8절과 그 앞 날짜별 보관본을 따른다.
