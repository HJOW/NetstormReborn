# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

**현재 상태(2026-12-26, E3034까지).** webpj는 브라우저에서 플레이할 수 있고 고정 cpppj 기준선의 이식 잔여가 0이다. elecpj는 개발 실행과 Windows x64·Linux x64 ZIP에서 싱글플레이·편집·LAN 전투·단독 서버가 동작한다. 2026-12-26 사용자 결정인 [다른 네트워크 참가자 받기](#el-remote-players)는 구현했고(E3028) 실제 다른 네트워크의 확인이 남았다. cpppj 1580까지의 변경은 [모두 반영했다](#cpp-1577-1580)(E3027·E3029). 나머지는 사용자 확인과 다른 장치가 필요한 일이라 전체 목표는 미완료다. 이번 정리 전 전문은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026)에 있다.

| 구분 | 할 일 | 자세히 |
| --- | --- | --- |
| 지금 이 PC에서 할 수 있는 일 | 종료 지연 관찰 EL-5-01. 정기 회귀는 Electron이 E3034, 웹이 E3030에서 끝났다 | [진행 순서](#next) |
| 사용자가 할 일 | 웹 직접 플레이(UV-1), Electron 편집·LAN·미션 확인(UV-2), 문장 검수(UV-3), 최종 엔딩(UV-6), 어려움 이상 개선 AI 상대(WB-AI20-02·EL-AI20-02), 대기실 범위 답(EL-RMT-08) | [사용자 개입](#user-needed) |
| 장치가 필요한 일 | 물리 모니터·소리·터치(UV-4), PC 두 대·다른 네트워크·다른 GPU·ARM64·macOS·Linux 실행(UV-5) | [0.13](#verification-bundles) |
| 보류(지시가 있을 때까지 착수하지 않음) | EL-9-89 채팅 줄 18픽셀, D14 영어·독일어 외 첫 실행 인트로, WB-AI20-03(= cpppj CP-AIDEF-1), 16차 | [보류 목록](#on-hold) |

<a id="user-decisions-20261226"></a>

**2026-12-26 사용자 결정 네 가지**([공통 기록](LEFT_JOBS.md#user-decisions-20261226)).

1. "elecpj LAN 서버가 다른 네트워크 참가자도 받음." → D-EL-11을 닫고 [EL-RMT-01~08](#el-remote-players)을 등록했다. 구현은 [E3028](docs/elecpj-remote-participants-3028-20261226.md)에서 마쳤고, 실제 다른 네트워크의 확인(EL-RMT-07)과 대기실 범위의 답(EL-RMT-08)이 남았다.
2. "18픽셀 차이 맞추는 건 보류." → [EL-9-89](#el-9d)를 [보류](#on-hold)로 옮겼다.
3. "일본어 글꼴은 NotoSansJP 를 사용해야 함." → webpj(CDN Noto Sans JP, `www/assets/japanese-asset-config.js`)와 elecpj(`fonts/NotoSansJP-VariableFont_wght.ttf`, `src/platform/game-platform.js` 43행)는 이미 그렇게 쓴다. 바꿀 것이 없다. [공통](LEFT_JOBS.md#japanese-font)
4. "일단 보류"(영어·독일어 외 언어의 첫 실행 인트로) → 공통 [D14](LEFT_JOBS.md#d14-intro-language). webpj·elecpj는 어느 언어에서도 인트로 영상을 재생하지 않는다(웹 E1202 제외, elecpj D-EL-2). 할 일이 없다.

<a id="resume-check"></a>

**재개 전 확인.**

- **정기 전체 회귀:** 최신 결과와 다음 차수는 0.1절 표만 따른다. 세는 규칙은 0.5절 5번이다.
- **미해결 원인:** ① E2805 웹 Node26 첫 실행에서 `webpj/tests/path-search.test.mjs`가 852초 동안 끝나지 않아 중단됐다. 그 뒤 회차에서는 재발하지 않았다. 재발하면 `npm test`의 `--test-force-exit`를 뺀 실행과 비교한다([E2805](docs/webpj-elecpj-regression-2805-20261219.md)). ② E2636 Electron 전체 첫 실행의 MCP 첫 페이지 빈 목록(7.4절 EL-7). ③ `cpp-runtime-title`의 Connect70 시험이 전체 부하 때 한 번 실패했다(E2927 무렵, 단독 3/3).
- **유지되는 제한:** 편집기의 유닛·다리 실제 배치 시험은 사용자 지시로 하지 않는다(EL-8-03·04, UV-2). 실제 창은 `NETSTORM_USER_DATA`를 격리한다([D13](LEFT_JOBS.md#decisions)). `extracted/` 미러·초안의 junction(`LinkType`)을 확인한다. 정기 전체 회귀 중에는 추적 소스 변경·번들 빌드·다른 전체 회귀·실제 창 실행을 겹치지 않는다.
- **교차 도구:** 구현 간 LAN 교차는 `elecpj/tools/smoke-lan-cross.mjs`·`cpp-lan-side.py`, 메타 cpppj 교차는 `smoke-meta-cpp-cross.mjs`(`CROSS_CASE`, 단독 Node 서버는 `CROSS_ROOT=node`), 메타 DN 교차는 `smoke-meta-dn-cross.mjs`다. DN용 선택지 목록은 [0.21](#mp-server-ip)에 있다. CPP 쪽은 Git 제외 Release `Netstorm.exe`·`R.exe`를 쓰므로 결과에 제품 번호를 적는다(현재 소스 1579).
- **Linux 확인:** 이 PC의 WSL `Ubuntu-26.04`는 등록만 있고 가상 디스크가 없어 시작하지 않는다(E3014, 2026-12-25). Linux 확인은 디스크를 복구하거나 다른 Linux 장치가 생길 때 한다. [WSL 절차](#wsl-linux)

**구조(2026-12-15 재편).** 남은 체크는 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(예 `EL-9-01`·`M4-03`)을 쓰고 검증은 [0.13 검증 묶음](#verification-bundles)(EV·WV·UV)으로 묶는다. 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 찾는다.

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** 위 표 → [재개 전 확인](#resume-check) → 0.1 현재 값·[다음 작업](#next) → [0.13 검증 묶음](#verification-bundles) → [7절 Electron 진행판](#elecpj) → 0.5 작업 절차.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-26 E3026)

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 시작 그림·클릭하여 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로와 스커미시, 최종 승리 엔딩이 동작한다. 생산·건설·주문·승패 흐름·진행 저장, 길게 눌러 오른쪽 클릭과 조각 회전 버튼, 5단계 난이도, 어려움 이상의 개선 AI(E3011·E3012)를 쓸 수 있다. | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 웹 기능에 더해 해상도/전체화면, FSR 1.0·안티앨리어싱, 향상된 에셋(E3015·E3016), Edit·Test Battle·시나리오 편집, 사용자 제작 미션(E3020), 내장 서버·LAN 대기실·전투·희생 보상·재접속, 메타 검색과 서버 IP·포트 직접 접속(E3007), 단독 Node 서버(E2987·E3014), 로컬 MCP가 동작한다. Linux x64 ZIP은 E2938까지 실행했고 macOS·ARM64는 실행하지 않았다. | 게임 코어는 웹 판정을 공유하고 파일·패킷·저장 자료는 CPP와 대조했다. LAN 시작·재접속은 CPP 세 창의 같은 입력 재생과 Session·객체 풀·난수까지 일치하고(E2895~E2978), 메타 기하·투영 float도 비트까지 일치한다(E3003·E3006). cpppj·dotnetpj와 한 PC에서 두 방향으로 교차했다. PC 두 대의 메타 전투·다른 GPU·사용자 확인이 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **LAN 검증 층(7.4절 EL-9):** 모듈 port·CPP/Node 대조, 한 프로세스 두/세 제품 Client 검사, CPP 같은 입력 재생, 실제 두 창 관측, 구현 간 교차를 구분한다. 한 층의 일치를 다른 층으로 확대하지 않는다. [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [두 창 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [두 창 재접속](docs/elecpj-packaged-resume-2020-20261212.md)

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | 최신 소스 1579/11.01, 최신 ZIP·전체 회귀 1580(CTest 5,567/5,567, `61c2e53e0`). WB/EL 반영 판정은 [3.6](#cpp-1577-1580). 웹 대응표 기준선은 제품1579 `f99bf84d7`(E3029), 오라클 기준선은 제품1313 `225553df`다. |
| 웹 대응표 | 1,196행·대상1,032(port300·session732)·제외164·partial/todo0·오류0. 기준선 뒤 cpppj 변경 없음(2026-12-26 E3029 `port-map` exit0). |
| Electron 대응표 | 239행: port140·adapt42·partial38·todo0·skip18·제외1, 원천과 일치(2026-12-26). 이 검사는 원천 행만 보고 cpppj 변경이 반영됐는지는 보지 않는다. |
| 번들·자료 | 웹 커밋 번들6,229,713바이트(E3027, 웹 소스와 같은 커밋이라 신선함, 한도9.9MB). `check-assets` 통과(2026-12-26). 웹 fixture manifest1,353항목. Electron renderer·host 번들은 Git 제외다. |
| 공유 경계 | 56파일·직접 throw28곳/15파일(2026-12-26 `boundaries`). 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| 정기 전체: Electron E3034(대상 `01086f3f4`) | 4,131/4,131, 1,210초. 실패·취소·skip·todo 0([E3034](docs/elecpj-regression-3034-20261226.md)) | 0/3 |
| 정기 전체: 웹 Node26 E3030(v26.13.0) | 7,577/7,577, 185초 | 3/4 |
| 정기 전체: 웹 Node22 E3030(v22.23.3) | 7,577/7,577, 226초 | 3/8 |
| 고정 시각 L2/L3 E1912 | 기존 메뉴·L2 9/9·허용 AI·튜토리얼 L3 5/5·캠페인16개 시작·대기16/16(WB-LPRC-3a). E1876의 기존 실패9건은 E1881~E1884에서 원인/허용 범위 집중 재생으로 마감. E3027에서 AI가 나오는 넷(1-1 AI 12,000프레임, 1-4·2-4 대기, 2-2·3-4 대기)을 다시 맞췄다 | 전 구간 재실행 아님 |
| 단위별 집중 검사 | 단위마다 필요한 집중/연관·lint/build·번들 일치·대응표/경계를 확인했다. 수치는 단위 문서에 있다 | — |

차수는 각 묶음의 마지막 성공 뒤에 끝난 비회귀 단위를 센 값이다. 실패하거나 중단한 첫 실행은 정기 완료로 합산하지 않는다.

<a id="next"></a>

#### 다음 작업

**2026-12-24 사용자 지시(유지): 캠페인 완주나 플레이가 필요한 확인(자연 승리·완주·최종 엔딩 등)은 모두 연기하고 사용자가 직접 플레이한다.** 아래 순서만 자율로 진행한다.

- **실행 확인 기준:** 실제 게임·원본·cpppj·Electron 창을 띄우는 검증은 AGENTS 예외 호스트(vm-debian-codex·VM-W11-Codex·HJOW-Athlon)에서는 자율로, 그 밖의 PC에서는 실행 목적·필요성을 설명해 사용자 확인을 받은 뒤 진행한다(`NETSTORM_USER_DATA` 격리는 어디서나 필수).
- **정기 전체 회귀:** 0.1절 표가 도래하면 아래 단계 사이에 끼운다. 회귀만 한 단위와 주기 정정은 세지 않는다(0.5절).
- 막히면 사유를 해당 체크에 기록하고 다음 번호로 넘어간다.

<a id="next-elecpj"></a>

**elecpj 자율 진행 순서**

1. **정기 회귀** — 끝났다([E3034](docs/elecpj-regression-3034-20261226.md)). 다음 차수는 0.1절 표를 따른다.
2. **다른 네트워크 참가자 받기** — EL-RMT-01~06 완료([E3028](docs/elecpj-remote-participants-3028-20261226.md)). 남은 07은 두 네트워크의 PC, 08은 사용자 답이 필요하다. [0.21](#el-remote-players)
3. **메타 화면의 안내 창 EL-CP1579-01** — 완료([E3029](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md)). 이미 cpppj 1579와 같았다.
4. **종료 지연 원인 EL-5-01** — 실제 창 종료 기록을 계속 모으고 지연이 다시 나면 원인을 구분한다. [EL-5](#el-5)
5. **두 대 PC: EL-9-65 → 82 → 88 → 13, EL-CP1518-1, EL-RMT-07** — 서로 다른 두 PC(AGENTS 예외 호스트 VM 포함)에 접근할 수 있을 때 한다. 접근이 없으면 UV-5로 남긴다.
6. **모드 개발 문서의 배포판 포함 [EL-MODDEV-1](#el-moddev)** — 완료([E3031](docs/elecpj-moddev-package-3031-20261226.md)). 맥 배포판만 macOS에서 만들 때 확인한다.

<a id="next-webpj"></a>

**webpj 자율 진행 순서** (고정 기준선 이식 잔여0, 공유 소스라 elecpj에도 적용된다)

1. **정기 회귀** — 끝났다([E3030](docs/elecpj-regression-3030-20261226.md)). 다음 차수는 0.1절 표를 따른다. elecpj 단위도 센다.
2. **AI 자금 후속 WB-CP1577-01~04** — 완료([E3027](docs/webpj-ai-funds-3027-20261226.md)).
3. **지원 문구 마지막 절 WB-CP1579-01** — 완료([E3027](docs/webpj-ai-funds-3027-20261226.md)).
4. **대응표 판정 WB-PMAP-01** — 완료([E3029](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md)). cpppj가 새로 바뀌면 `port-map`이 다시 알려 준다.
5. **공유 웹 소스 변경 관문** — `webpj/www`를 바꿀 때마다 lint·`npm --prefix webpj run build`(번들 같은 커밋)·`port-map`·`elecpj-separation`·`bundle-fresh`를 통과시킨다.

<a id="on-hold"></a>

**보류 목록** (사용자 지시가 있을 때까지 착수하지 않는다)

- **EL-9-89 메타 채팅 줄 단추 아래 18픽셀** — 2026-12-26 사용자 결정으로 보류. 조사 결과는 [C 묶음](#el-9d)에 있다.
- **D14 영어·독일어 외 언어의 첫 실행 인트로** — 2026-12-26 "일단 보류". webpj·elecpj는 인트로 영상이 없어 답이 나와도 D-EL-2(인트로 제외)를 바꾸는 지시가 함께 있어야 할 일이 생긴다. [D14](LEFT_JOBS.md#d14-intro-language)
- **WB-AI20-03 방어·초반 경제 개선** — cpppj `CP-AIDEF-1`(2026-12-24 사용자 답 "나중에 결정")을 따른다. 자율로 할 일이 없다. [개선 AI](#cpp-ai20-1571)
- **16차** — 2026-12-24 밤 사용자가 고르지 않았다. dotnetpj 전용이다.

<a id="user-needed"></a>

**사용자 개입이 필요한 항목** (자동 검사 결과로 완료 처리하지 않는다)

- **결정**
  - **EL-RMT-08 대기실 범위** — 메인 메뉴 LAN 대기실의 Host(메타 서버를 거치지 않는 로컬 대전)도 다른 네트워크 참가자를 받아야 하는지. 답이 없으면 cpppj처럼 대기실은 같은 네트워크만 받는다. [0.21](#el-remote-players)
  - 메타 장면에서 **원본이 번역하지 않는 문구**(전투 옵션 이름·값 다수, NSInfo `Main Server`·`Game Type`·`Excluded:` 등)를 11.01에서 번역할지 — 네 판본 공통 결정이다(E2961, 현재 원본대로 영어).
  - 기본값 유지 중인 선택(D-EL-1 elecpj 번들 Git 미추적·Credits AI 문구) — 바꾸고 싶을 때만 지시하면 된다.
- **사용자 확인 묶음**(한 번의 세션에서 처리, 절차와 완료 기준은 [0.13](#verification-bundles) 표)
  - UV-1 웹 직접 플레이 — 공개 배포 주소에서 튜토리얼 후반(M4-01·02)·캠페인3-2·3-5(M4-03)·사제 훈련 ‘비밀’(M4-04)을 한국어로 진행하며 중간 안내(M4-05), 마나 아이콘(WB-UC-01)과 제보 2건([0.11](#user-reports-20261210))을 본다(첫 방문 시작 순서 WB-UC-02는 E2936 자동 확인 완료). 알려 줄 것: 미션별 완료 창·다음 미션 해제·저장과 지적. [M4](#wb-m4) · [3.5](#wb-user-checks)
  - UV-2 Electron 직접 확인 — 편집기 유닛·다리 배치와 저장/재열기(EL-8-03·04, 2026-12-12 지시), [절차](docs/elecpj-lan-user-check-20261222.md)(EL-9-40, E2936)대로 두 elecpj 실행본 LAN 전투(EL-9-41)와 승패 한국어 안내(EL-9-84), 전체화면 시작 구간 실제 커서(E2811), 자연 교전의 원격 HP 막대(EL-10-07 잔여). 알려 줄 것: 배치·재열기와 LAN 입장·Start·전투·재접속 결과. [EL-8](#el-8b3b2) · [EL-9](#el-9g)
  - UV-3 문장 검수 — 한국어 문장·용어(M4-06)와 독일어·프랑스어·스페인어 모국어 검수(WB-L13-01~03), 일본어 LAN 문구(WB-L13-05). 네 언어의 LAN 27문구(E2807)는 AI가 작성했다. 알려 줄 것: 언어별 지적 목록. [3.9](#web-language-expansion)
  - UV-4 물리 표시·음향 — 실제 60/120Hz 모니터·모니터 이동/OS 배율·와이드 전투 육안·청취(M5-01~04), 실물 터치의 길게 누르기·회전 버튼(M5-05), Electron 다중 모니터 재실행(EL-5-02)·다른 DPI/두 번째 모니터(EL-6-07). 알려 줄 것: 측정·확인 기록(현재 DISPLAY1 하나). [M5](#wb-m5) · [EL-5](#el-5) · [EL-6](#el-6)
  - UV-5 다른 장치 — 다른 GPU 픽셀·성능(EL-6-03·05), 같은 LAN의 다른 PC 이름(EL-9-33), 두 대 PC의 메타 시작 인계·전투 뒤 메타 복귀·링 전투 Start·메타 UDP 상속 복구·준비 Core(EL-9-65·82·88·13·EL-CP1518-1, 예외 호스트 VM에 접근되면 자율), 다른 네트워크의 두 PC 접속(EL-RMT-07), Linux x64 배포본의 향상된 에셋·단독 서버(EL-14-05·EL-15-09), Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02), macOS에서 `./elecpj/package-mac-arm64.sh`와 압축 해제 실행(EL-11-06·07). 알려 줄 것: 장치별 실행·측정 결과. [EL-11](#el-11)
  - UV-6 최종 미션 자연 엔딩 — Final Confrontation을 직접 승리해 엔딩·메뉴 복귀·저장을 확인한다(EL-END-02, 웹도 같이 가능). 알려 줄 것: 화면·입력·저장 결과와 지적. [절차](docs/elecpj-final-ending-2798-20261218.md)
  - 개선 AI 상대 — 어려움 이상 난이도로 웹(WB-AI20-02)과 Electron(EL-AI20-02)에서 직접 겨룬다. [개선 AI](#cpp-ai20-1571)
- **자료**
  - 10차 NB 자료 미확정14건(3.7절 10차) — 재현 자료·제보.
  - 지도·지형 회전2/3의 실제 원본 저장 사례(4절) — 해당 fort 자료.
- **지난 결정(유지):** 2026-12-24 밤 답 — D-EL-10(배포 ZIP·소스 배포판에 스크립트와 bat/sh 실행기, 사용자가 설치한 Node.js로 실행), D-ENH-1·2(유닛·건물·GIF는 AI, 지형·초상은 MMPX, 기본 꺼짐), dotnetpj 14차 착수 — 는 모두 구현을 마쳤다. D11 조각 회전은 webpj·elecpj만 회전 버튼으로 끝냈고 cpppj·dotnetpj 적용 지시는 없다. [DN 기록](LEFT_JOBS.dotnetpj.md#user-decisions-20261224) · [7.5](#el-decisions)

**재개 시 유지할 조건**

- 실제 공격·사제 포획/희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로 진행할 수 있다. 그 외 스테이지의 해당 검사는 사용자 직접 플레이로 남긴다. 단순 진입·일정 시간 대기·생산·건설 검사는 진행한다.
- **2026-12-12 사용자 지시:** 커스텀 맵 편집기에서 유닛이나 다리를 배치하는 검사는 건너뛰고 사용자가 직접 확인한다. 이 제한은 일반 게임의 생산·건설 시험이나 편집기의 다른 조작을 일괄 금지하지 않는다. 해당 검사를 완료했다고 표시하지 않는다.
- Git 상태·현재 테스트/커밋 번호·자료 경로를 다시 확인한다. 원본/CD·기존 fixture·다른 채팅 DN 변경은 보존하고 push하지 않는다. `extracted/`·`webpj/extracted/`의 조사 자료·오라클은 Git 제외로 유지한다.
- 실제 OS 완료·소유권·종료를 확인하고 임의 성공값/flag로 대체하지 않는다. 다른 채팅의 TCP 점유 충돌은 OS 오류/점유 상태를 기록한 뒤 새 임시 포트로 재시험하며 그 채팅 프로세스는 종료하지 않는다.
- 전체 회귀와 실제 창 검사는 순차 실행한다. 호스트 번들을 읽는 집중 검사도 renderer build의 clean과 순차 실행한다(E1890의 모듈 부재2건 교정). 집중/연관·lint는 변경 단위마다, 정기 전체는 Electron3단위·웹 Node26 4단위/Node22 8단위 주기(0.5절)다. 중단/실패 검사를 정기 통과로 합산하지 않는다.
- **임시 미러·초안:** `extracted/`의 초안·미러는 Git 제외 임시 자료이며 영속 배포 자료가 아니다(2026-12-17 인계의 미반영 초안은 EL-9-56·58~63에서 적용). 일부 디렉터리는 실제 소스에 연결된 junction이므로 쓰거나 복사하기 전에 그 파일과 모든 상위 경로의 `LinkType`을 확인한다(E2388 혼합 소스 중단).
- `thewarbegins.fort`는 캠페인1-1이고 `tutorial1`의 Fort는 `BridgeTheGap`이다. [식별 근거](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

전체 단계 요약은2절, Electron 완료 묶음은7.4절, 단위별 근거는 각 단위 문서에 있다. 정리 전 전문은 [E3026](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026)(E2986~E3026)·[E2985](LEFT_JOBS.webpj.old.md#archive-webpj-20261223-through-e2985)(E2939~E2985)·[E2938](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2938)·[E2931](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2931)(그 앞 보관본 목록 포함) 보관본에 있다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-26 재검사에서도 고정 기준선(제품1555 `859f2b2f2`) 대상의 partial/todo는 **0단위 / 0줄**이다(대응표 오류0). 기준선 이후 CPP 변경은3.6절에서 따로 판정한다. 튜토리얼 조건 안내·출력 프레임·모딩·[길게 눌러 오른쪽 클릭](#long-press-right-click)(조각 회전은 회전 버튼, E2933)·[생산 덱 최소2열](#wb-el-deck-columns)·[최종 엔딩](#final-campaign-ending)은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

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
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·12·15차와 13차6개 언어 구현·자동 검증 끝, 11차는 최신5단계 E2821 완료, 8·9차 웹 제외 → elecpj, DN 18차 향상된 에셋과 EL 19차 단독 Node 서버도 웹 제외 → elecpj EL-14·EL-15) | 0 / 0 | 4차 와이드 종합(=M5-03·04)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인·14차 DN 적합성 대조·cpppj 1577·1579 후속(3.6절) |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

웹 대응표 기준선 `859f2b2f2`(제품1555, E3000)의 대상1,029단위는 **port 이상100%(port297·session732), partial/todo0**이다. 제외164행은 멀티80·Edit42·호스트41·구판1이고 Electron 대응표(239행)가 맡는다. Electron 대응표에는 cpppj root57단위와 웹에서 port지만 LAN 분기가 남은 분할 단위도 들어 있다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이며 오라클 일치를 뜻하지 않는다(`oracle`0). 영역별 집계는 `tools/port_inventory.py`로 낸다. [판정 근거](docs/webpj-port-map-session-20261123.md) · [E3000](docs/webpj-rebaseline-1555-3000-20261224.md)

### 0.4 기준선과 자료

- **대응표 기준선**은 cpppj 제품1555 `859f2b2f2`(E3000), **오라클 기준선**(`ORACLE_BASELINE`)은 제품1313(11.01) `225553df`다. 이후 변경은3.6절에서 판정한다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은E1488에서 추가했다. 별도 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외; 옛 위치 복원 뒤2026-12-04 E1663에서 해시와 고정 시각 검사를 확인했다).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,353항목(구 AI 비교 입력6 포함, E2237 원본 fixture2개 추적 보완, E2383 C++ BYTE 문자열 자료·E2663 채팅 관측 등록)을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. `webpj/www`에 모듈을 새로 추가/분리했으면 Electron 작업 중에도 웹 대응표의 모듈 완전성을 집중 검사한다(E1792의 E1789 동맹 모듈 누락 교정). webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다. **cpppj·elecpj를 실제로 실행할 때(오라클·탐색·smoke 포함)는 먼저 `NETSTORM_USER_DATA`를 `extracted/` 아래 새 경로로 지정해** 실제 사용자 `%USERPROFILE%\Saved Games\Netstorm`(CustomMaps·Editor 카탈로그·`Saves/options.cfg`)을 쓰지 않는다(E2050 첫 cpppj 탐색이 격리 없이 실행돼 434파일·Editor 카탈로그를 만들고 options.cfg를 다시 썼다, [LEFT_JOBS.md D13](LEFT_JOBS.md#decisions)).
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다. **새 남은 항목은 체크 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(다음 빈 번호)으로 등록하고, 검증은 [0.13](#verification-bundles)의 해당 묶음(없으면 새 묶음)에 추가한다. 더 쪼개야 하면 하위 단계를 만들지 말고 같은 깊이의 새 번호 항목으로 나눈다(2026-12-15 재편 규칙).**
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). 최신 결과와 다음 정기 차수는 0.1절 표에서만 갱신한다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** 각 주기는 각각의 마지막 성공 이후 완료한 비회귀 작업 단위만 센다. 다른 프로젝트나 다른 Node 버전의 전체 회귀만 수행한 단위와 그 회귀 결과 기록·커밋은 어느 주기의 작업 횟수에도 포함하지 않는다(2026-12-12 사용자 지시). 회귀와 실질 구현·분석을 함께 끝낸 단위는 해당 구현·분석을 한 번만 센다. 주기 규칙만 정정하는 인수인계 기록도 작업 횟수에서 제외한다. 기존 이력은 이 기준으로 재계산하고 다음 차수는 고정 E번호 대신 남은 작업 수로 표시한다. HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
6. `webpj/www` 소스를 바꾼 단위는 `npm --prefix webpj run lint`를 통과시킨 뒤 `npm --prefix webpj run build`로 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage한다(번들 Git 추적, `tests/bundle-fresh.test.mjs`). 공유 소스를 바꿨다면 `npm --prefix elecpj run build`도 성공해야 한다(elecpj 번들은 Git 제외). 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. 시작 순서는 로딩(게임 제목 없음, E2815) → 시작 그림 세 장 → ‘클릭하여 시작’ → 메인 메뉴다(E2812, 2026-12-20 사용자 요청; AGENTS의 ‘메인 메뉴 전 클릭하여 시작’은 유지). [시작 순서](docs/webpj-start-title-before-click-2812-20261220.md) · [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 웹은 실제 Chrome 탭의 원본 아이콘 확인과 웹/공통 ICO 바이트·원본 PE 동일(E894), elecpj는 favicon·Windows 창 아이콘의 응답 바이트·창16/32픽셀 차이0(EL-11e)이다. 실행 파일 PE 아이콘은E1523 EL-11a다. [웹 근거](docs/webpj-favicon-20261119.md) · [Electron](docs/elecpj-icons-20261201.md)

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="wb-el-deck-columns"></a>

- **생산 덱 최소2열(2026-12-12 공통 사용자 결정, 완료 E2053~E2062):** 유닛 항목 24개 초과 시 최소2열(네 판본 공통 의도적 차이, cpppj1465). WB-DECKCOL-1·EL-DECKCOL-1이며 공유 `inventory-gump.js`의 `minimumTwoColumns`(유닛 덱만)와 Electron 편집 다리 칸 동기화(`syncBridgeSlots`)를 유지한다. [공통 규칙](docs/production-deck-columns-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) · [일반 게임](docs/elecpj-solo-login-deck-2062-20261212.md)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다(E896, [구현·검증](docs/webpj-korean-galmuri11-20261117.md)). 12px 설계 격자, 숫자·영문·공백은 원본 비트맵 글리프, 한글 기준선 `max(원본, 배율×11)`, 굵은 글꼴에 없는 8,271자는 일반 갈무리11 대체, 게임 안 글자는 브라우저 글꼴 설정과 무관한 고정 크기다(E1244·E1254·E1259~E1261·E1288, [12px 격자](docs/webpj-korean-glyph-grid-20261123.md)). 전역 번역 누락 재점검은 E1485에서 했다(사람 문장 검수 완료를 뜻하지 않음, [근거](docs/webpj-global-korean-audit-20261128.md)).

- **사용자 결정:** 굵기는 보통체 유지(2026-11-23), 고해상도 글자 층 미도입(2026-11-24). cpppj와 다르게 둔 점은 근거 문서에 있다. elecpj는 같은 코드·같은 글꼴 파일을 쓰되 글꼴을 배포판 `fonts` 폴더에서 읽으며, 일본어도 웹의 Google Fonts 대신 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf`를 쓴다(E1508, 7.5절 D-EL-4). **2026-12-26 사용자 결정 "일본어 글꼴은 NotoSansJP"는 두 판본 모두 이미 충족한다.** [공통](LEFT_JOBS.md#japanese-font)

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**완료(WB-TUT-1~4, E1386~E1389).** 공식 Tutorial1~6/40단계의 다음 조건을 우측 하단에 표시하며 진행/승패를 바꾸지 않는다. 39키는 6개 언어 모두에 있다. 후반 목표 수행은 사용자 확인으로 남긴다. [공통 계약](docs/tutorial-objectives-porting-20261127.md) · [검증](docs/webpj-tutorial-objective-verification-20261127.md)

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**완료(E1503).** 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 바꿨다. 기본이 유일한 유효 모드이며 원본10.78 내부75 기준 일정을 유지하고, 향상은 잠금 문구와 비활성 행으로 표시한다(설정·백업·직접 Tell 우회 차단). 물리 주사율별 결과는 M5-01(옛 M5-a)이다. [공통 계약](LEFT_JOBS.md#output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md)

<a id="long-press-right-click"></a>

### 0.10 사용자 추가 요구 — 길게 눌러 오른쪽 클릭(WB-LPRC-1~4·EL-LPRC-1~3, 2026-12-06 등록·WB-LPRC-1~4·EL-LPRC-1·2 완료 E1906~E2933)

**2026-12-06 사용자 요청(네 판본 공통).** 오른쪽 버튼을 쓸 수 없는 환경(터치스크린 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 기본 켜짐, 기준 기본1.5초·0.5초 단위1.0~3.0초이며 설정은 메인 메뉴 Options에만 둔다(게임 중 Options 제외). 대상은 ① 월드(편집 포함, elecpj는 메타맵도) 객체 ② UI 오른쪽 클릭이고, ③ 조각을 든 상태의 회전은 변환하지 않고, webpj·elecpj는 우측 하단 회전 버튼으로 대체한다(D11, 2026-12-22 사용자 결정·E2933, [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)). 오른쪽 대상 위 왼쪽 누름은 판정 동안 보류했다가 뗄 때 실행한다(사용자 수용). 확정값(키 `longPressRightClick`·`longPressRightClickMs`·이동 허용치8논리픽셀 등)과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절에 있다.

- **완료(E1906~E1924·E2771·E2933·E2944).** WB-LPRC-1 설정·메인 Options · WB-LPRC-2 Pointer Events 변환(WebMCP 합성 DOM·직접 큐는 변환하지 않음) · WB-LPRC-3 검증(고정 시각 L2/L3 E1912, 월드12종·UI3종 실제 세 입력) · EL-LPRC-1 `options.cfg` 양방향·실제 창 Reset All · EL-LPRC-2 편집기·직접 큐(E1923~E1924)와 메타맵(EL-LPRC-2-01 E2771, 바다 항해·챌린지 링·참가자 섬에서 우클릭과 같은 메뉴, 빈 바다 판정 누락 수정) 실제 창 · WB-LPRC-4 조각 회전 버튼(E2933, 다리·회전 가능한 유닛을 집은 동안 우측 하단에 보이고 한 번 누를 때 한 번 회전, 웹 Chromium 터치 e2e) · EL-LPRC-3 새 Windows x64 ZIP 실제 창의 회전 버튼(E2944). 자연 생성 크리스탈과 실물 터치 기기는 M5-05(UV-4) 사용자 확인이다. 세부와 체크 원문은 [E2938 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2938)·[E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 0.10절. [설정](docs/webpj-long-press-settings-1906-20261211.md) · [물리/폴링](docs/webpj-long-press-input-1910-20261211.md) · [회귀](docs/webpj-long-press-regression-1912-20261211.md) · [Electron 설정](docs/elecpj-long-press-options-1922-20261211.md) · [직접 큐](docs/elecpj-long-press-direct-queue-1923-20261211.md) · [편집기](docs/elecpj-long-press-editor-1924-20261211.md) · [메타맵](docs/elecpj-meta-interaction-2772-20261218.md) · [회전 버튼](docs/webpj-elecpj-rotate-button-2933-20261222.md) · [실제 창·배포본](docs/webpj-elecpj-rotate-distribution-2944-20261223.md)

<a id="user-reports-20261210"></a>

### 0.11 사용자 제보 2건 — 전체 보내기·AI 에너지 부족 위치 건설 (WB·EL, 2026-12-10 등록, E1875~E1884 완료)

**2026-12-10 사용자 제보(webpj에서 확인, 완료 E1875~E1884).** ① 스톰파워 "전체 보내기"(All) 미동작(정적 토큰 `0x005cad98` 미해석) ② 적 AI가 에너지 공급원이 부족한 위치에 건설. 두 건과 MOD SP·L3 재생 구간(WB-SENDALL·AIPOW·MODSP·L3-1, EL-SENDALL-1·EL-AIPOW)을 고치고 Electron 실제 창까지 확인했다. [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md) · [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [Electron 확인](docs/elecpj-user-reports-1877-20261210.md) · cpppj [CP-SENDALL·AIPOW](LEFT_JOBS.md#user-reports-20261210)·[DN 0.9](LEFT_JOBS.dotnetpj.md#user-reports-20261210). 원문은 [E2931 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2931) 0.11절.

- 남은 한계: 사용자 제보 장면 자체는 재현하지 않았다(E1876 기록). 2026-12-11 사용자가 웹에서 직접 확인하기로 했다(결과를 받으면 새 단위로 판정한다). CP1460·1461 에너지 검사로 AI 결정론 결과가 원본과 달라지는 것은 승인된 차이로 기록한다(공통 계약). WB-L3-1에서 자동 재생하지 않은 튜토리얼 후반(공격/포획·희생·승리)은 3.1절 M4 사용자 확인이다.

### 0.12 사용자 제보 — 왼쪽 덱 하단 외관 차이 (2026-12-14)

- [x] **EL-DECK-VISUAL-1은 dotnetpj 결함으로 판정·DN에서 수정(2026-12-14), WB·EL 코드 변경 없음.** 문제가 보인 창은 병행 중이던 DN 시험 실행이었다([DN-DECK-VISUAL-1·2](LEFT_JOBS.dotnetpj.md#dn-deck-visual), [분석 문서](docs/elecpj-hud-minimap-diagnosis-2289-20261214.md#dn-finding)). 67h HUD 재생성 뒤 다시 도킹하지 않는 것은 cpppj `InstallHud`와 같아 결함으로 두지 않는다(실제 67h 화면 대조는 안 함).

<a id="verification-bundles"></a>

### 0.13 검증 묶음과 새 작업 ID (2026-12-15 E2320 뒤 정리)

남은 체크는 **깊이 2단계**(상위 `EL-n`·`M4`·`WB-…` 또는 M5 목록 → 작업 항목)와 **평면 ID `<상위 ID>-NN`**(상위마다 두 자리 일련번호, 다음 빈 번호로 추가)으로 적는다. 항목 표지는 [구현]·[검증]·[판정]·[문서]·[사용자]·[장치]이고, 검증은 아래 묶음에 모아 **같은 실행 환경·도구·입력으로 한 번에** 확인한다. 결함이 나오면 해당 항목에서 고치고(구현 단위로 셈) 같은 묶음 입력으로 다시 확인한다. 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 찾는다.

**자율 검증 묶음(EV: elecpj, WV: webpj)**

| 묶음 | 포함 항목 | 한 번에 할 절차(도구) | 완료 기준 | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| EV-5 실제 elecpj 두 창 잔여 | EL-5-01 | 개발/배포 실행본(`packaged-test-session.mjs`·`native-test-window.mjs`)의 모든 종료 시간을 기록하고, 지연이 다시 나면 실제 OS 생존/창 반납·CDP 해제 전후로 원인을 나눈다 | 실제 창 종료 기록으로 원인 구분 | 없음 | 자율 |
| EV-16 원격 참가자 접속 회귀 — 완료(E3028) | EL-RMT-05 | elecpj 내장 서버·단독 Node 서버·cpppj `R.exe` 1580에 cpppj·dotnetpj·elecpj가 접속(직접 입력·검색 일곱 사례) | 모두 메타 진입, 앱 오류0 | — | 자율 |
| EV-17 메타 안내 창 — 완료(E3029) | EL-CP1579-01 | 메타 링에 앉은 elecpj에서 퇴장 확인 안내를 열고 Esc → 상단 메뉴 → 평상시 Esc를 순서대로 넣는다(cpppj `cpp_meta_master_loss_probe.py --dialog-menu`와 같은 순서) | 안내가 지도 영역 가운데, 닫은 뒤 게임 메뉴 열림, 오류0 | — | 자율 |
| WV-5 AI 자금 재관측 — 완료(E3027) | WB-CP1577-04 | `webpj/tools/observe-ai-wallet.cjs`로 1-1~1-5를 다시 돌리고 AI가 나오는 L3 시험을 실행한다 | 모든 AI 지갑 음수0, 달라진 L3는 원인 판정 | — | 자율 |

메타 두 앱 묶음 EV-4는 EL-9-89 보류(2026-12-26)로 남은 자율 항목이 없다. 두 대 PC 항목은 UV-5에 있다.

**끝난 자율 묶음**(정의·절차 원문은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026)과 그 앞 보관본 0.13절): EV-1~3 같은 입력 재생·조합·재접속 · EV-6 cpppj 교차 · EV-7 멀티 버그 · EV-8 대응표 판정 · EV-9 FSR(이 PC AMD) · EV-10 Linux(E2938) · EV-11 원본 편집기 관측 · EV-12 보안 재감사 · EV-13 엔딩 · EV-14 향상된 에셋 Windows x64(E3015·E3016) · EV-15 단독 Node 서버(E2987~E3014) · WV-1 DN–WB 모드 적합성 · WV-2 공유 엔딩 · WV-3 스커미시 시작 섬 · WV-4 NetstormHQ(E2989).

다시 쓸 도구:
- 같은 입력 재생: 수집 `capture-cpp-lan-scene.py`·`cpp_remote_income.py`, 포장 `pack-cpp-lan-socket-fixture.py`, 재생 `elecpj/tests/cpp-runtime-crt-start.test.mjs`, 재접속 자료 `fixtures/cpp-lan-socket-input-e2937`.
- 다른 GPU의 FSR 대조(EL-6-03·05): `elecpj/tools/fsr-image-oracle`·`compare-fsr-image.py`·`probe-fsr-gather.mjs`·`smoke-fsr-mission-frames.mjs`([E2760](docs/elecpj-fsr-scenes-2760-20261218.md)).
- 보안 재확인: `smoke-csp-policy.mjs`·`smoke-navigation-policy.mjs`·`smoke-permission-policy.mjs`. 새 IPC·권한·외부 접속이 바뀌면 그 부분만 돌린다(EL-RMT 뒤에도 해당).

**사용자 확인 묶음(UV: 사용자·물리 장치, 자동 검사로 완료 처리하지 않음)**

| 묶음 | 포함 항목 | 한 번의 세션에서 할 일 | 알려 줄 결과(완료 기준) | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| UV-1 웹 직접 플레이 | M4-01~05·WB-UC-01·0.11 제보 2건(WB-UC-02는 E2936 자동 확인 완료) | 공개 배포 주소에서 한국어로 튜토리얼 후반·캠페인3-2·3-5·사제 훈련 ‘비밀’을 진행하며 중간 안내를 보고, 원본 F1·정보 패널의 마나 아이콘과 전체 보내기·AI 건설 위치를 확인한다(첫 방문의 시작 화면도 실기기에서 함께 본다) | 미션별 완료 창·다음 미션 해제·저장, 화면·지적 목록 | 없음 | 사용자 |
| UV-2 Electron 직접 확인 | EL-8-03·04·EL-9-41·84 | 편집기에서 유닛·다리를 배치해 저장/재열기하고, [EL-9-40 절차](docs/elecpj-lan-user-check-20261222.md)로 두 elecpj 실행본 LAN 입장·Start·전투(승패 한국어 안내 포함)·재접속을 하고, 전체화면 시작 구간에서 실제 마우스 커서를 움직여 본다. 자연 교전의 원격 HP 막대(EL-10-07 잔여)와 사용자 제작 미션의 목표 달성(E3020)도 본다 | 배치·재열기 결과와 LAN 확인 결과·지적 | 없음(EL-9-40 절차는 E2936 완료) | 사용자 |
| UV-3 문장 검수 | M4-06·WB-L13-01~03·05 | 한국어 문장·용어, 독일어·프랑스어·스페인어 문장과 일본어 LAN 문구를 모국어 화자가 검수한다 | 언어별 지적 목록(반영은 새 단위) | 없음 | 사용자 |
| UV-4 물리 표시·음향 | M5-01~05·EL-5-02·EL-6-07 | 60/120Hz 등 실제 모니터·두 번째 모니터·OS 배율·스피커·실물 터치 기기 앞에서 웹 기본 표시/속도·모니터 이동·와이드 전투·청취·길게 누르기와 회전 버튼, Electron 다중 모니터 재실행·다른 DPI 선택/복구를 확인한다 | 측정·확인 기록 | 없음 | 사용자·물리 장치 |
| UV-5 다른 장치 | EL-6-03·05·EL-9-13·33·65·82·88·EL-CP1518-1·EL-11-01·02·06·07·EL-14-05·EL-15-09·EL-RMT-07 | 다른 GPU에서 FSR 대조·성능, 같은 LAN의 이름 있는 다른 PC에서 Player 메뉴 이름 입력, 두 대 PC의 메타 시작 인계·링 전투 Start(cpppj 교차 포함)·전투 뒤 메타 복귀·메타 UDP 상속 복구·준비 Core(예외 호스트 VM에 접근되면 자율), Windows/Linux ARM64와 macOS Apple Silicon에서 패키징·압축 해제 실행, Linux x64에서 향상된 에셋·단독 서버 실행, 서로 다른 네트워크의 두 PC에서 접속·전투 | 장치별 실행·측정 결과 | EL-9-33은 EL-9-32 | 사용자·장치 |
| UV-6 최종 미션 자연 엔딩 | EL-END-02(Electron)·웹 자연 완주 확인 | 실제 Final Confrontation을 승리해 메시지 확인 → 엔딩 → 종료 후 메뉴 이동·저장 재실행을 승인된11.01 흐름으로 확인한다(원본과의 완전 일치 불필요). Electron 절차는 [E2798](docs/elecpj-final-ending-2798-20261218.md) | 각 제품의 자연 완주·표시/복귀·진행 보존 기록 | 없음(WB-END-01·EL-END-01 완료) | 사용자 |

<a id="final-campaign-ending"></a>

### 0.14 최종 미션 승리 후 엔딩 — webpj·elecpj(WB-END·EL-END, 2026-12-18 사용자 결정 반영)

**webpj/elecpj 구현·자동 검증 완료(E2797~E2799), 사용자 자연 완주만 남음.** 사용자가 원본10.78과 달라도 `Final Confrontation 승리 → 승리/미션 종료 메시지 확인 → 게임 화면 전체 엔딩 → 엔딩 종료 → 메인 메뉴 이동`을 네 판본에 적용하기로 결정했다(승인된 의도적 차이, [공통 결정·완료 기준](docs/final-campaign-ending-1473-20261218.md)·[CP-END-1~3](LEFT_JOBS.md#final-campaign-ending)). 원본 연출 확인은 선행 조건이 아니며, 이식 잔여0·일반 승패·1-1 승리는 최종 엔딩 완료의 근거가 아니다. EL 상위 진행률에 따로 세지 않는다.

- 완료: WB-END-01 공유 엔딩 흐름(E2797, `core/final-campaign-ending.js`·`netstorm.js` 결선·`d/victory.gif`; 일반 미션·실패·중단·재시작·스커미시/LAN에는 적용하지 않고 완료 진행을 보존) · WB-END-02 영어/한국어 × 세 화면비 Chromium 검증과 양쪽 전체 검사(WV-2, E2797·E2799) · EL-END-01 개발·새 Windows x64 ZIP 적용·저장/재실행(EV-13, E2798, 판정 입력으로 만든 승리). [공유](docs/webpj-final-campaign-ending-2797-20261218.md) · [Electron](docs/elecpj-final-ending-2798-20261218.md)
- [ ] **EL-END-02 Electron 자연 완주·11.01 엔딩 확인 [사용자, UV-6].** 실제 최종 승리 뒤 메시지 확인 → 게임 화면 전체 엔딩 → 종료 후 메인 메뉴 이동·완료 저장을 확인한다. 원본10.78/10.72와의 완전 일치는 완료 조건이 아니며 결과 주입/이전1-1 승리는 자연 완주를 대신하지 않는다. **선행(EL-END-01) 완료. 사용자가 최종 미션을 직접 승리해야 하며(AI 자동 승리는 1-1~1-5·스커미시만 허용) [확인 절차](docs/elecpj-final-ending-2798-20261218.md)를 준비했다.**

<a id="multiplayer-cancel-return"></a>

### 0.15 멀티플레이어 선택 화면 취소 복귀 — Electron 전용(2026-12-18 사용자 제보 등록)

**EL-9-66·67 완료(E2796, 2026-12-18).** Multiplayer 선택 화면의 Cancel이 `LeaveBattle(2,2)`를 거쳐 정상 메인 메뉴(State3)와 버튼 입력을 복원하고, LAN 선택·대기실의 한글 `취소` 단추 누락(Native HTML 확장 문자 분기)도 고쳤다(영어·한국어 × 개발/새 ZIP). cpppj(CP1479·1480)·dotnetpj(2.334)도 마쳤다. [E2796](docs/elecpj-multiplayer-cancel-2796-20261218.md) · [공통 요구](LEFT_JOBS.md#multiplayer-cancel-return)·[DN](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return).

<a id="difficulty-system-change"></a>

### 0.16 난이도 체계 변경(webpj·elecpj, 2026-12-20 사용자 요청) — 완료 E2817~E2824

- [x] **WB-DIFF-01·WB-DIFF-1·2·03·EL-DIFF-1.** 5단계(기본 보통) 수치·적 AI/간헐천, 양 끝 난이도 숨김과 공식 결과 해금·Reset All, cpppj 호환 `options.cfg`, 새 Windows x64 ZIP 4회 실행, 실제 1-3 패배 뒤 아주 쉬움 해금(아주 어려움 해금은 최종 미션 자연 완주라 UV-6). [공통 표](LEFT_JOBS.md#difficulty-system-change) · [공통 계약](docs/difficulty-contract-20261221.md) · [해금](docs/webpj-difficulty-unlock-2820-20261221.md) · [Electron](docs/elecpj-difficulty-package-2821-20261221.md)
- 범위 구분: 한국어·일본어 글꼴의 일반 굵기 변경은 cpppj·dotnetpj만, 소스 전면 재점검과 DirectX 12/Vulkan 전환은 dotnetpj만 대상이다([DN 0.15](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)). webpj·elecpj의 글꼴은 현행을 유지한다.

<a id="unit-production-cost-change"></a>

### 0.17 특정 유닛의 생산 비용 변경(추가 요청 5번, webpj·elecpj, 2026-12-21) — 완료 E2827·E2829

- [x] **WB-COST-1·EL-COST-1.** Sun disc Thrower 300 → 200 SP, Stone Tower 400 → 300 SP(공통 일반 TYPE의 cost). 웹 운영 번들과 새 Windows x64 ZIP에서 199/200/201·299/300/301의 부족 거부·실제 완공·정확 차감과 정보창 값을 확인했다. [공통 요구](LEFT_JOBS.md#unit-production-cost-change) · [계약](docs/unit-production-cost-contract-20261221.md) · [웹](docs/webpj-unit-production-cost-2827-20261221.md) · [Electron](docs/elecpj-unit-production-cost-2829-20261221.md)

<a id="ai-production-funds"></a>

### 0.18 사용자 요청 — 적 AI의 스톰파워 부족 생산 조사(webpj·elecpj, 2026-12-21) — 완료 E2844~E2854

- [x] **WB-AIPROD-1·2·EL-AIPROD-1·2.** 최종 배치의 현재 자기 예산 관문, 업그레이드 중복 청구 차단·수신 때 재검사와 재시도(E2844~E2854). 1-1~1-5를 웹 8,000프레임, 1-5를 새 Electron ZIP 8,000프레임 돌려 모든 AI 지갑에 음수가 없음을 확인했다(E3013). [공통 요구](LEFT_JOBS.md#ai-production-funds) · [조사](docs/webpj-elecpj-ai-funds-audit-2844-20261221.md) · [최종 배치](docs/webpj-elecpj-ai-budget-2845-20261221.md) · [E3013](docs/webpj-elecpj-ai-wallet-3013-20261225.md)
- 2026-12-26 cpppj 1577과 코드를 견주어 남은 차이 세 가지를 찾았다 → [WB-CP1577-01~04](#cpp-1577-1580). 네 항목 모두 E3027에서 마쳤다.

<a id="dist-scripts-20261223"></a>

### 0.19 사용자 요구 — 배포 스크립트(webpj·elecpj, 2026-12-23 AGENTS `d606a6e16`) — 완료

**완료(E2941·E2942).** 저장 위치는 인수 또는 입력으로 받고 빈 값은 취소한다(배포 스크립트 공통 규칙). 19차 단독 서버도 소스 배포 목록에 들어 있다(EL-15-06, E3014). 체크 원문은 [E2985 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261223-through-e2985) 0.19절.

- [x] **WB-ZIPPKG-1 webpj 배포 ZIP bat/sh(E2941).** `webpj/package-webpj.{bat,ps1,sh}` — 생성 경로 입력, 전체/축소(번들하지 않은 js·`debug.html` 제외) 선택, elecpj 전용 코드0, 두 방식 ZIP의 압축 해제 실행. [단위 문서](docs/webpj-package-zip-2941-20261223.md)
- [x] **EL-SRCPKG-1 elecpj 소스코드 배포 bat/sh(E2942).** `elecpj/package-source-elecpj.{bat,ps1,sh}`·`source-package.list` — 빌드에 필요한 소스(공유 webpj 소스 포함)·에셋·문서만 담고, 배포본만으로 새 폴더 빌드 성공·제외 대상0. [단위 문서](docs/elecpj-source-package-2942-20261223.md)

<a id="netstormhq-removal"></a>

### 0.20 AGENTS 공통 요구 — NetstormHQ 안내 삭제·기술지원 주소(webpj·elecpj, 2026-12-23 AGENTS `be500b44d`·`5d55114df`)

도움말과 게임 내 팁에서 NetstormHQ 관련 내용을 지우고 기술지원 도움말에는 `https://github.com/HJOW/NetstormReborn`을 안내한다(네 판본 공통, cpppj 1555·DN 2.401과 같은 규칙).

- [x] **WB-HQ-1·EL-HQ-1 완료(E2989).** 파일을 읽을 때 바꾸며(`webpj/www/assets/retired-site-text.js`, 제품 모드만·원본 비교 모드는 원본 유지), 6개 언어 도움말·팁·기술 도움말의 NetstormHQ 0건을 웹 시험과 Electron 실제 창에서 확인했다. 원본·공통 번역 파일은 바꾸지 않는다. [E2989](docs/webpj-retired-site-text-2989-20261224.md)
- cpppj 1579가 고친 "마지막 절" 경계는 웹에도 반영했다(E3027).

<a id="mp-server-ip"></a>
### 0.21 AGENTS 3차 — 멀티플레이어 서버 IP·포트 접속과 다른 네트워크 참가자(elecpj 전용)

- [x] **EL-MPIP-1 서버 주소(IP·포트) 입력 완료(E3007).** LAN 선택 창의 직접 접속 단추·입력창, `options.cfg` `multiplayerServerAddress`, 15초 기한, 실패 안내를 cpppj 1561·DN 2.439와 같게 넣고 단독 Node 서버·cpppj `R.exe`에 실제로 접속했다. 공인 주소 접속은 E3028에서 열었다. 선택 메뉴는 E3023에서 cpppj처럼 세로로 바꿨다. [E3007](docs/elecpj-direct-server-3007-20261224.md) · [E3023](docs/elecpj-lan-choice-menu-3023-20261225.md)
- [x] **D-EL-11 결정(2026-12-26 사용자): "elecpj LAN 서버가 다른 네트워크 참가자도 받음."** 구현은 아래 EL-RMT(E3028)다. AGENTS의 "외부 서버(중계, 시그널링 등) 없이"는 그대로 지킨다. 참가자가 서버 주소로 직접 접속하는 방식만 쓴다.

<a id="el-remote-players"></a>

- [ ] **EL-RMT 다른 네트워크 참가자 받기(2026-12-26 사용자 결정, 구현 완료·실제 확인 남음).** 주소를 직접 입력한 메타 접속과 그 메타의 전투, 내장·단독 서버의 TCP 수락과 로그인이 공인 IPv4(첫 숫자 1~223)를 받는다. UDP 검색·이름 조회·관리 소켓·LAN 대기실은 같은 네트워크만이다. 기본은 받음이고 내장 서버는 `options.cfg`의 `rootAllowRemoteConnections=0`, 단독 서버는 `--allow-remote 0`으로 끈다. cpppj `R.exe`의 기본은 받지 않음이라 다르다. cpppj·dotnetpj의 대기실도 공인 주소를 쓰지 않는다([DN](LEFT_JOBS.dotnetpj.md#mp-server-ip)). 전투가 원격 참가자를 받으려면 방장도 주소 입력으로 메타에 들어와야 한다. [E3028](docs/elecpj-remote-participants-3028-20261226.md)
  - [x] **EL-RMT-01 참가자 쪽 직접 접속** — 직접 접속에서만 공인 IPv4로 나간다. 검색으로 접속하면 같은 네트워크 한정으로 돌아간다.
  - [x] **EL-RMT-02 서버 쪽 수락** — `peerAddressAllowed`(`elecpj/main/root-socket-device.js`)와 로그인 관문이 cpppj `RootRemotePeerTests.cpp`와 같은 판정을 쓴다.
  - [x] **EL-RMT-03 설정과 기본값** — 값이 없으면 받음, 0이면 받지 않음. 시작 로그에 `RemoteConnections=1|0`을 남긴다.
  - [x] **EL-RMT-04 전투 직접 연결** — 전투가 메타의 TCP 전송을 넘겨받아 정책도 이어진다. 일반 LAN 전투는 같은 네트워크 한정이다.
  - [x] **EL-RMT-05 자동 시험과 교차 회귀** — 새 `remote-peer-policy.test.mjs`를 포함한 집중 634/634와 EV-16.
  - [x] **EL-RMT-06 사용법과 외부 접속 문서** — [단독 서버 사용법](docs/elecpj-standalone-server-usage.md)·`elecpj/README.md`·[실행 파일](docs/elecpj-executables-and-tools-2182-20261212.md)·[외부 접속](docs/elecpj-external-access-2179-20261212.md).
  - [ ] **EL-RMT-07 실제 다른 네트워크 확인** [사용자·장치] — 완료 기준: 서로 다른 네트워크의 두 PC에서 로그인·메타 진입·전투 시작까지의 관측 기록. 공유기 뒤의 방장은 사설 주소가 전달돼 닿지 않을 수 있으며 중계 서버는 두지 않는다. UV-5.
  - [ ] **EL-RMT-08 대기실 Host의 범위** [사용자] — 메인 메뉴 LAN 대기실(`elecpj/src/network/lan-battle-lobby.js`)은 메타 서버와 다른 경로이고 cpppj 대기실도 같은 네트워크만 받는다. 이번 결정이 대기실까지 뜻하는지 사용자 말에 나와 있지 않다. 완료 기준: 사용자 답 기록. 답 전에는 LAN 한정을 유지한다.
- [x] **EL-LAN-BRIDGEDECAY-1 LAN 전투 다리 붕괴** — 공유 세션 `RawCampaignSession.load()`가 LAN에서도 결선함을 코드로 확인했다(수정 불필요, 2026-12-24).

**`elecpj/tools/smoke-lan-cross.mjs`의 DN 선택지**(결과는 DN 단위 2.416~2.435): `CROSS_DN_BUILD`·`CROSS_DN_UPGRADE`·`CROSS_DN_SALVAGE`·`CROSS_DN_START_SHOTS`, `CROSS_PRESTART_LOSS`+`CROSS_SEED_FORT`, `CROSS_DN_CARRIER`(벌프 Drop/Pickup), `CROSS_DN_SPELL`(주문 Cast), `CROSS_DN_RECHARGE`, `CROSS_DN_OBJECTS`·`CROSS_DN_MOVE_TYPE`·`CROSS_DN_GOLEM`·`CROSS_DN_GEYSER_SP`(DN 서버 검사 전용), `CROSS_ACID_HOST`(`NETSTORM_LAN_TEST_ACID=1`과 함께), `CROSS_DN_TYPE_AT_START`, `CROSS_DN_TRACE`. 메타 DN 교차 `smoke-meta-dn-cross.mjs`는 `DN_PICKS`(오른쪽 클릭·ESC)·`DN_CASE=sail-error`(추방 → 재착석 25h)를 받는다.

## 1. 범위와 유지되는 결정

- **범위.** webpj는 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, Edit·커스텀 맵·User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외하며, 그중 AGENTS가 정한 것은 elecpj가 맡는다(7절). 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다(EL-2c 확장 지점도 미등록이면 같은 오류라 웹 동작은 그대로). 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(번들 Git 추적, `www` 폴더를 그대로 배포). 번들 없는 디버그 페이지는 `www/debug.html`이다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다. **`webpj/www`는 elecpj를 import하지 않는다**(`webpj/tests/elecpj-separation.test.mjs`).
- **시간·입력·수명.** ‘클릭하여 시작’ 입력에서 오디오를 활성화하고, 그 앞 시작 그림 중의 입력은 남은 그림만 건너뛴다(E2812). 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락은 영어로 대체하고(6개 언어) 미션 문구는 cpppj 확정본을 기본으로 삼는다.
- **외부 링크.** Tell/도움말의 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다(elecpj는 같은 세 프로토콜만 OS 기본 프로그램으로 연다). [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(3-3·3-4는 2026-12-07 사용자 보고)와 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 캠페인3-2·3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 후속 검증에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다(elecpj 포함).

## 2. 완료 범위 요약

주제 묶음마다 대표 근거만 남겼다. 행별 세부·근거 링크 원문과 회귀만 기록한 단위 번호는 [E2985 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261223-through-e2985)·[E2938 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2938)·[E2931 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2931)·[E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805)·[E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 2절에 있다.

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c·E1~E801 | 시작·메뉴·설정/진행·도움말·언어/제품 표기·자산 조회, 월드 규칙·타입 표·Fort·지형·섬·단독 미션 전송, 렌더러·Gump·카메라/HUD, 제품1313 재기준선, typed Session `Load()`·Login·Start. [기반 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E802~E1505 | 31개 미션·데모·스커미시 진행, 생산·건설·메뉴·승패·도움말, 한국어·6개 언어, partial 34→0행(E1328), 고정 시각 L2·Tutorial·캠페인16개 L3, WebMCP·튜토리얼 조건 안내·모딩·출력 프레임·webpack 번들. [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) · [E1505 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) |
| E1506~E2062 | Electron EL-0~4·해상도/전체화면/종료·Windows 패키징/아이콘, Edit 진입·저장·CPP 교차·Test Battle·시나리오, LAN 로컬 서버·검색·접속·대기실·일반 전투 시작·Native 장기 송신과 제품 활성화, 저장·복구·재접속 배선, 사용자 제보 2건·MOD SP·L3 재생 구간, 길게 눌러 오른쪽 클릭, 한 프로세스 두/세 Client, 실제 두 창 Start·전투·재접속, 로컬 MCP(electron-mcp-server), 생산 덱 최소2열. [계획](docs/elecpj-plan-20261201.md) · [E1721 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) · [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [MCP](docs/elecpj-mcp-local-2025-20261212.md) |
| E2065~E2795 | FSR 1.0·고해상도·안티앨리어싱, 1-1 자연 승리·저장, Edit/UCM 버그 5건·NB31·NB09, CSP·외부 접속·Linux x64 ZIP·맥 배포 스크립트, C++ 세 창 전체 장면의 같은 입력 재생, 메타 장면과 두 앱 관측, 원본 편집기 대조. [FSR](docs/elecpj-fsr-product-2123-20261212.md) · [전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md) · [두 앱](docs/elecpj-meta-two-app-2775-20261218.md) · [재감사](docs/elecpj-security-reaudit-2791-20261218.md) |
| E2796~E2816 | 멀티 선택 화면 취소 복귀, 최종 미션 엔딩, 메타 서버 명령 페이지·전투 시작 수신·전체 저장, 스페인어 `Quit` 교정, 네 언어 LAN 문구, Edit 재진입 로딩창, 시작 그림을 ‘클릭하여 시작’보다 먼저 표시, 로딩 화면 제목 제거(E2815는 단위 문서 없이 이 행이 기록). [취소](docs/elecpj-multiplayer-cancel-2796-20261218.md) · [문구](docs/elecpj-multiplayer-korean-2806-20261220.md) · [시작 순서](docs/webpj-start-title-before-click-2812-20261220.md) |
| E2817~E2854 | 5단계 난이도와 해금, 생산 비용 변경, cpppj 1483~1546 분류와 반영, 한국어 Edit 메뉴, AI 생산 자금 관문. [해금](docs/webpj-difficulty-unlock-2820-20261221.md) · [비용](docs/webpj-unit-production-cost-2827-20261221.md) · [분류표](docs/webpj-elecpj-cp1546-audit-2836-20261221.md) · [자연 관측](docs/webpj-elecpj-ai-natural-2854-20261221.md) |
| E2855~E2932 | Capture WebM·개발자 도움말 목록, 복구 조회 분리와 부분 상실 보존(NB30), 현재 cpppj 세 창 LAN 시작의 재생 일치, 두 창 원격 HP·벌프·애시드·주문, 윈드 타워 방어 통합. [Capture](docs/elecpj-capture-runtime-2855-20261221.md) · [재생](docs/elecpj-current-cpp-lan-replay-2895-20261222.md) · [부분 상실](docs/elecpj-native-partial-loss-2880-20261222.md) · [애시드](docs/elecpj-lan-acid-rotation-2931-20261222.md) · [윈드 타워](docs/webpj-elecpj-wind-tower-flow-2929-20261222.md) |
| E2933~E2962 | 조각 회전 버튼, LAN 사용자 확인 절차, WSL Linux ZIP, webpj 배포 ZIP·elecpj 소스 배포, 네 역할 재접속 재생, 배치 가능 좌표 MCP 도구, dotnetpj·cpppj 대기실 교차, 한국어 메타 장면. [회전 버튼](docs/webpj-elecpj-rotate-button-2933-20261222.md) · [WSL](docs/elecpj-wsl-linux-2938-20261222.md) · [재접속](docs/elecpj-reconnect-remote2-restart-2947-20261223.md) · [MCP](docs/webpj-elecpj-mcp-placement-2949-20261223.md) · [DN 교차](docs/elecpj-dn-lan-cross-2952-20261223.md) |
| E2963~E2985 | 재접속 객체 풀·프레임 경계·MOD 거절, 메타 검색 경로의 cpppj 교차, 검색 취소·항해 거절·서버 명령 페이지, NSInfo/PlayerInfo 픽셀 대조. [객체 풀](docs/elecpj-reconnect-core-2963-20261223.md) · [MOD 거절](docs/elecpj-mod-mismatch-2976-20261223.md) · [메타 교차](docs/elecpj-meta-cpp-cross-2965-20261223.md) · [링 PlayerInfo](docs/elecpj-meta-ring-cpp-2984-20261223.md) |
| E2986~E3012 | 자기 서버 루프백 접속(E2986), 19차 단독 Node 서버와 세 판본 접속(E2987·E3001), NetstormHQ 안내 삭제(E2989), cpppj 1549~1554 반영과 LAN 퇴각 결과 창·Continue(E2992~E2998), 대응표 기준선을 제품1555로 이동(E3000), 메타 기하·투영 float 대조(E3003·E3006), 서버 IP·포트 직접 접속(E3007), 경고 메시지 종류·메타 로그인 경합·LAN 희생 훅(E3008~E3010), 20차 개선 AI(E3011·E3012). [단독 서버](docs/elecpj-standalone-server-2987-20261223.md) · [퇴각](docs/elecpj-lan-retreat-continue-2998-20261224.md) · [재기준선](docs/webpj-rebaseline-1555-3000-20261224.md) · [메타 전역](docs/elecpj-meta-globals-trace-3006-20261224.md) · [직접 접속](docs/elecpj-direct-server-3007-20261224.md) · [개선 AI](docs/webpj-elecpj-ai-improved-20261224.md) |
| E3013~E3026 | AI 지갑 음수 없음 관측(E3013), 단독 서버와 향상된 에셋의 배포본 포함(E3014~E3016), LAN 희생 보상 창·길드 입력(E3017~E3019), 사용자 제작 미션 시작과 대본 명령(E3020), 지운 맵 기록 공유(E3022), LAN 선택 메뉴(E3023), 제단에 붙은 표시가 있을 때 진행이 멈추던 문제(E3024), 개선 AI 관측 행·난이도별 간헐천 자원량 시험(E3025·E3026). cpppj가 받는 입력 명령 전체와 대조해 실제로 닿는 누락이 없음도 확인했다(`3e9b11f42`). [희생](docs/webpj-elecpj-sacrifice-guild-input-3017-20261225.md) · [미션 명령](docs/elecpj-mission-script-commands-3020-20261225.md) · [향상된 에셋](docs/elecpj-enhanced-assets-package-3016-20261225.md) · [제단](docs/webpj-dais-gump-on-altar-3024-20261225.md) |
| 정기 전체 회귀(E2819~E3034) | 성공·실패 회차는 단위 문서에 남긴다(실패 회차는 성공으로 합산하지 않음). 최신 결과와 차수는 0.1절 표를 따른다. |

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
  - 완료(자연 승패·저장): 자동 승리·저장 1-1·1-2·1-5(E1394·E1369·E1371)·스커미시(E1439), 사용자 실제 완주 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(2026-11-29~12-07 보고, 재실행 후 저장·오라클 대조 없음), 사제 훈련 ‘비밀’ 제외8개(2026-12-01)와 1·2단계 기록 보완(E1505), 한국어 자동 점검(E1430·E1462·E1485). [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련](docs/webpj-priest-training-progress-20261201.md)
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
- [ ] **M5-05 실물 터치 기기의 길게 누르기·회전 버튼** [장치] — 길게 눌러 오른쪽 클릭(E1906~E1921)과 조각 회전 버튼(E2933)은 Pointer Events 변환과 Chromium 터치 에뮬레이션(`hasTouch`)까지 확인했다. 완료 기준: 실물 터치스크린·펜·모바일 브라우저에서 길게 누르기의 우클릭 동작과 회전 버튼(표시·회전·숨김)을 사용자가 확인한 기록. UV-4.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남긴다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs` 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 웹은 고정 시각 모드(`?fixed=25`, `stepFixedFrames`)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`, L3는 `e2e/l3-*.spec.js`와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다.

과거 M1 원래크기 비교에는 `screen-compare.mjs --historical-title-size`를 명시한다(E1544). 기본 headless/제품은 E1541 높이 확대를 유지하며 과거 그림의 일치를 현행 확대 메뉴 전체 동일성으로 세지 않는다. [사용법·검증](docs/webpj-historical-menu-oracle-20261202.md)

### 3.4 cpppj 현황과 기준선 관계

cpppj 최신 소스는 1579, 최신 ZIP·전체 회귀는 1580이다. 웹 대응표 기준선은 제품1579, 오라클 기준선은 제품1313이며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **기준선 뒤 CP 변경 판정(웹·Electron 소비 완료):** CP1446~1471 길게 누르기·사용자 제보·생산 덱·운반체/사제 현재 권한·UDP 공유/메타 삭제/영역 읽기, CP1472 시작 화면·Edit 장부 이동([3.6](#el-cp1472)), CP1476~1478 최종 엔딩(웹② E2797, Electron 공유), CP1479 멀티 취소 복귀(웹 제외, Electron E2796, 행 base 기록만 EL-8-07), CP1480·1481 기록(제품 변경 없음). 항목별 원문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 3.4절과 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 3.4·3.6절. [엔딩](docs/final-campaign-ending-1101-contract.md) · [생산 덱](docs/production-deck-columns-20261212.md) · [길게 누르기](docs/long-press-right-click-20261206.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

<a id="wb-user-checks"></a>

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4-05·M4-06, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-01~04(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] **WB-UC-01 도움말·안내 마나 아이콘(E1336) 육안 대조** [사용자] — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다. UV-1.
- WB-UC-02 시작 화면의 배포본 처음 방문은 E2936에서 닫았다: 공개 배포 주소를 새 프로필(headless Chromium, 한국어)로 열어 로딩(제목 없음) → 시작 그림 → 클릭하여 시작 → 메뉴를 오류 없이 확인했다(근거는 Git 제외 `extracted/wb-uc-02/`와 이 줄, 단위 문서 없음). 실기기 눈 확인은 UV-1 중 함께 본다.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴은 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 갈무리11 woff2(일반·굵은)는 공개 데이터 `www/data/fonts`에서 직접 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 공통 글꼴 줄의 ‘webpj는 Google Fonts CDN’ 문구에 맞춘 변경 단위는 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

<a id="cpp-recent-1546"></a>

**최근 변경의 판정 요약.** cpppj 1483~1580 가운데 이식 대상은 아래 남은 항목만 빼고 모두 반영했다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, LAN·Edit 변경은 웹에서 ①이라도 elecpj 판정을 단위 문서에 따로 적는다.

| cpppj | 내용 | WB/EL 상태 |
| --- | --- | --- |
| 1467~1546 | 운반체/사제 현재 권한·UDP 공유·시작 화면·Edit 장부·최종 엔딩·BYTE HP·건설 실패·메타 등 | 완료(EL-CP1518-1만 두 대 PC). [변경표](docs/cpp-recent-changes-handoff-20261221.md) · [분류](docs/webpj-elecpj-cp1546-audit-2836-20261221.md) · [행 base](docs/webpj-cp1546-row-base-2940-20261223.md) |
| 1547·1548 | 자기 서버 루프백 접속, 검색 진행 창 | 완료(EL-CP1547-1 [E2986](docs/elecpj-self-server-loopback-2986-20261223.md), 진행 창은 E2968이 먼저) |
| 1549~1554 | 메타 master 부재, 메뉴 끝 단독 `%`, 결과 Continue, 개인 fort 배포 제외, 번역·스커미시 시작 6언어 | 완료(EL-CP1549-1·WB/EL-CP1550-1·EL-CP1551-1·EL-CP1552-1·WB/EL-CP1554-1). [E2992](docs/webpj-elecpj-cpp-end-1550-1554-2992-20261224.md) · [E2993](docs/elecpj-cpp-end-1549-1552-2993-20261224.md) · [E2995](docs/elecpj-cpp-end-1550-1554-screens-2995-20261224.md) · [E2997](docs/elecpj-meta-master-leave-2997-20261224.md) · [E2998](docs/elecpj-lan-retreat-continue-2998-20261224.md) |
| 1555 | NetstormHQ 안내 삭제 | 완료(E2989). 원본 비교 모드의 웹과 cpppj 제품은 도움말 표시가 다르다 |
| 1560·1561 | 서버 IP·포트 직접 접속 | 완료(E3007) |
| 1562 | 원격 참가자 수락 설정 | 완료(E3028). 실제 다른 네트워크 확인만 남음 → [EL-RMT-07](#el-remote-players) |
| 1563~1566 | 메타→전투 로그인 경합, LAN 희생 훅·랭크, 메시지 종류 | 완료(E3008~E3010·E3018). [7.4절](#cpp-stage3-1568) |
| 1569~1572 | 20차 개선 AI | 완료(E3011·E3012). [7.4절](#cpp-ai20-1571) |
| 1576·1580 | MSVC 호환·회귀·배포 | 이식 대상 아님 |
| 1577 | AI 자금 재차감 | 완료(E3027) → WB-CP1577 |
| 1578 | 제단 표시 필터·사제 해방 배치·희생 기한 | 이미 같음: E3024·E1269와 `sacrificeTooEarly`(`raw-campaign-session-carrier-input.js`, E3017). 자연 희생·해방의 화면은 사용자 확인 |
| 1579 | 로딩 글꼴, 안내 창 위치와 Esc, 지원 문구 | 로딩 글꼴은 cpppj의 ANSI 변환 문제라 해당 없음. 지원 문구는 완료(E3027), 안내 창은 이미 같음(E3029) |

<a id="cpp-1577-1580"></a>

**남은 항목(2026-12-26 코드 대조로 등록)**

- [x] **WB-CP1577 AI 자금 후속(공유 웹, elecpj에도 적용).** cpppj [1577](docs/exe/cpp-ai-funds-1577-20261226.md)이 고친 경로 가운데 웹에 남은 차이다. 파일별 대조: `RawAiDeployment.cpp`는 반영됨(`ai-deployment-budget.js`가 재고·난수 전에 거절), `RawFactoryUpgradeCommand.cpp`도 반영됨(`raw-campaign-session-factories.js` 96행이 수신 때 재검사하고 예약을 반납해 대기열로 되돌림, 요청 전 관문은 `mayUpgrade`), 완료 때 재차감 없음도 같다(E2845~E2850). `RawAiCollectors.cpp`·`RawAiFactoryProduction.cpp`와 표시 SP 동기화는 다르다. E3013 관측에서 음수는 없었으므로 증상이 확인된 결함은 아니다. **완료:** [E3027](docs/webpj-ai-funds-3027-20261226.md). 지갑 관측 여섯 번 모두 음수가 없었고 구 AI 비교 시험도 다시 통과한다.
  - [x] **WB-CP1577-01 로컬 AI 지갑과 표시 SP의 재가산** [구현] — `webpj/www/core/raw-campaign-session-ai-world.js` 88행 `addLocalSp`가 `hp.addSp`를 거쳐 같은 AI 지갑에 차이를 한 번 더 더하거나 뺄 수 있다. 완료 기준: 동기화가 표시 SP만 바꾸고 지갑은 그대로인 시험. **완료:** 표시 SP만 지갑에 맞춘다.
  - [x] **WB-CP1577-02 비행 수집자의 자금 검사** [구현] — `webpj/www/core/raw-ai-collectors.js` 171행 `placeInHome`과 203행 부근의 비행 분기는 난수·위치 탐색 전에 자금을 보지 않아, 배치가 거절돼도 자리 찾기 난수를 쓰고 `deployWithNotice`가 안내·소리·다음 생각 시각을 진행한다(dotnetpj도 같은 차이). 완료 기준: 자금이 모자라면 난수 소비·안내·배치가 없는 시험. **완료:** 자금이 모자라면 난수·안내 전에 끝난다.
  - [x] **WB-CP1577-03 업그레이드 시작 금액** [구현] — `webpj/www/core/raw-ai-factory-production.js` 195행의 고정 관문 `> 1199`가 실제 비용 검사와 함께 남아 있다. cpppj 제품은 실제 비용만 보므로, 웹은 비용 800·1000인 시설도 1,200 이상이 있어야 업그레이드를 시작한다. 완료 기준: 비용과 같은 금액에서 시작하고 1 모자라면 시작하지 않는 시험. **완료:** 실제 비용만 본다. 데모 예외도 없앴다.
  - [x] **WB-CP1577-04 재관측** [검증] — 완료 기준: 1-1~1-5의 모든 AI 지갑 음수0과, 전개가 달라진 L3 시험의 원인 판정. WV-5. **완료:** 1-1~1-5 음수0. L3 1-1·1-4·2-4의 실패는 이 변경이 아니라 12월 21일의 난이도 배율·단가·이중 청구 수정이 원인이었고, 비교에서만 옛 조건을 되살려 다시 완전히 일치한다.
- [x] **WB-CP1579-01 지원 문구가 마지막 절일 때** [구현] — `webpj/www/assets/retired-site-text.js`의 `TECH_SUPPORT`는 뒤에 다른 절이 있어야 바꾼다. 느슨한 번역 파일 다섯 개는 모두 뒤에 절이 있어 지금 화면에는 영향이 없다(영어는 TAFF 안이라 따로 보지 않음). 완료 기준: 마지막 절·줄바꿈 없는 끝·두 번 적용을 cpppj `RetiredSiteTextTests.cpp`와 같은 기대값으로 통과. **완료:** E3027.
- [x] **EL-CP1579-01 메타 화면의 안내 창 위치와 Esc** [검증] — cpppj는 메타에서 안내를 열고 Esc를 누르면 종료했고, 안내도 지도가 아닌 화면 전체 가운데에 놓였다. elecpj는 Esc를 다른 경로(`_escapeCloseTell`)로 처리하지만 실제 메타에서 보지 않았다. 위치는 `webpj/www/netstorm.js` `_openTell`이 전투 화면일 때만 지도 기준을 쓰므로 메타에서 어느 쪽인지 확인해야 한다. 완료 기준: 메타 안내가 지도 가운데 놓이고 Esc 뒤 게임 메뉴가 정상으로 열린 관측, 다르면 수정. EV-17. [cpppj 1579](docs/exe/cpp-ui-followups-1579-20261226.md) **완료:** [E3029](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md). 안내가 지도 가운데에 열리고, Esc로 닫히고, 다음 Esc에서 게임 메뉴가 열린다. 고칠 것이 없었다.
- [x] **WB-PMAP-01 대응표 21행 판정과 새 파일 6개 등록** [판정] — 2026-12-26 `port-map`의 ②/③ 판정 필요21행(1563~1566·1571·1572·1576~1579)은 대부분 이미 반영한 변경이라 행 base만 남았다. 새 파일은 `AiImprovedDirector`·`AiImprovedStrategy`·`RawDaisMultiplayer`의 `.cpp`·`.h`다(WB-AI20-04와 함께). `npm --prefix elecpj run port-map`은 이 변경을 알려 주지 않으므로 LAN·Edit·메타 행(`UberMeta.inc`·`UberLan.inc`·`RootServerEndpoint.cpp`·`UberEditor.inc` 등)의 Electron base도 같이 본다. 완료 기준: 판정 필요0행, 행별 판정 기록. 선행: WB-CP1577·WB-CP1579-01. **완료:** [E3029](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md). 30행 판정과 새 단위 셋 등록, 기준선 제품1579.
- [ ] **EL-CP1518-1 메타→전투의 준비 Core — 메타 두 앱 실행 확인만 남음.** 웹①(GeneralBattle 미설치), EL②. 제품/생성자 수정과 일반·메타 포인터 검사는 E2857(`b3476d879`)에서 끝났다. 완료 기준: 실제 메타 두 Client의 입력 중 시작·최종 전투14·입력 정리·정상 종료. 메타 전투 시작은 서로 다른 두 PC가 필요해 EL-9-65와 같은 실행이다. UV-5(두 대 PC). [CPP 근거](docs/testing/cpp-native-core-1518-20261221.md) · [E2857](docs/elecpj-prepared-meta-core-2857-20261221.md)
- <a id="cpp-end-1557"></a><a id="el-cp1472"></a>**지난 판정 원문:** 1547~1557 전달 항목은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026) 3.6절, 1483~1546은 [E2985 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261223-through-e2985)·[E2931 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2931), 1472 시작 화면·Edit 장부 이동은 [웹 판정](docs/webpj-cp1472-startup-audit-2523-20261216.md)·[Electron 검증](docs/elecpj-editor-relocation-2510-20261216.md), 그 앞은 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 3.6절에 있다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료, AGENTS 4차 2차 이유(AI 작업)의 배치 가능 좌표 조회 도구는 E2949([WB/EL-MCP-1](#mcp-placement)). 와이드 전투 종합 확인은 M5-03·04. [해상도](docs/resolution-policy-1280-20261128.md) |
| 5 | localStorage 설정·진행 저장·오류 대응·Reset All 완료. 실제 승리의 완료값 저장·새로고침·다음 미션 해제(E1394·E1369·E1371)와 사제 훈련 완료 키 보완(E1505) 확인. |
| 6 | 메뉴·Tell·도움말·대본·게임 안 문구·글자 품질·M2 오라클·첫 안내 줄폭·고DPI·전역 누락 점검(E1485)까지 구현. 중간 안내 실제 화면과 사람 검수가 남았다(M4). Electron 멀티플레이 화면 문구는 E2806, Edit 메뉴 문구 누락은 E2841/EL-8-08에서 보완했다. |
| 7 | 초기화·적재·프레임·이벤트·화면 관찰·오디오 오류를 console에 보고하고 프레임 예외 뒤 계속 진행(E862·E944·E1338). 남은 일 없음. |
| 8·9 | 웹 범위 제외(AA/FSR, Edit 시나리오 편집) → elecpj EL-6·EL-8. |
| 10 | NB 34개 대조(E1455): 웹 수정 7·자료 필요 10·미재현 4·웹 제외 13. 자료 미확정 14건은 사용자 제보/재현 자료 범위, 웹 제외 13건 중 멀티·Edit 관련은 elecpj EL-10. [개별 판정](docs/webpj-known-bugs-scope-audit-20261127.md) |
| 11 | 종전 쉬움/보통/어려움 계산·연결·Options·실제 예약 배율(E1418)·채취 유닛 절반(E1436)·미션 중 변경 차단(E1487) 완료. **최신 5단계 수치·숨김/해금은 웹·공유 E2820, Electron 파일/새 ZIP E2821 완료다.** [기존 난이도](docs/webpj-skirmish-difficulty-20261121.md) |
| 12 | 스커미시 UI·무작위 섬·간헐천·AI 진행·패배·아군 AI 승리(E1439)·Outpost 연결(E1434·E1447·E1448) 완료. 시작 섬 후보2개 제외와 유지20개 지면 검사는 E2840 완료했다([WB-SKM-01](#wb-skm)). [규칙](docs/webpj-skirmish-setup-20261120.md) · [Outpost](docs/webpj-outpost-construction-close-20261127.md) |
| 13 | 6개 언어 구현·브라우저 검증 완료(E1410·E1412·E1504), 네 언어 LAN 27문구 추가(E2807). 모국어 문장 교정은 3.9절 사람 확인. |
| 14 | QuickJS 불필요. webpj가 공통 모드 API 기준 구현이다(아래). |
| 15 | Reset All 확인 창·확정 가드와 모드 저장 키 삭제(E863·E1251·E1480·E1483), JSON 두 행(E1487) 완료. |
| DN 16~18 | dotnetpj 전용 차수(16 DLSS/FSR 3.1·17 업스케일링 도구)는 웹 대상이 아니다. **18차 향상된 에셋은 AGENTS `d8598ed8a`에 따라 webpj 제외, elecpj 포함([EL-14](#el-14)).** 웹 배포물·번들·`webpj/www/data`·`prepare-assets` 결과에 향상 자산·옵션 행·저장 키·코드가 들어가지 않음을 EL-14-01 분리 검사로 지킨다. 기존 공통 메뉴 타이틀 RGB(CP1442·E1603 `titleMenu2x.bmp`)는 18차 이전 개선이라 웹에서 현행을 유지한다. |
| EL 19 | elecpj 전용 차수(AGENTS `4d40ffaef`): cpppj `R.exe` 대용 단독 Node.js 서버는 웹 대상이 아니다 → [EL-15](#el-15). 스크립트·서버 번들이 webpj 배포물에 들어가지 않음을 EL-15-07로 확인한다. |

<a id="mcp-placement"></a>

- [x] **WB/EL-MCP-1 배치 가능 좌표 조회 WebMCP 도구** (AGENTS 4차 2차 이유, 2026-12-23 `6ba6b1d58`) **완료(E2949).** 웹 `netstorm_placement_candidates`·elecpj 같은 이름 메서드가 덱에서 집은 다리·유닛의 커서 주변 배치 가능 좌표를 돌려준다(게임 조작은 기존 `netstorm_input`, `webpj/www/platform/webmcp-tools.js` elecpj 공유). 실제 1-1 월드에서 조회 좌표 배치 성공·상태 불변을 시험했다(웹 3·elecpj 2). 실제 창 호출은 다음 실제 창 묶음에서 함께 본다. [E2949](docs/webpj-elecpj-mcp-placement-2949-20261223.md)

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[예제](shared/modding/v0/examples/session-observer.nsmod.json). WB 쪽 공개 계약·이름 정렬·모드 로드·관리 화면은 E1471~E1483에서 끝났다([근거](docs/webpj-mod-session-math-20261128.md) · [사용법](docs/webpj-mod-options-20261128.md)). cpppj는 CP-MOD-1~5를 끝냈고([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)), DN은 MOD-1만 완료했다([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)). CP1431의 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. elecpj는 같은 모드 실행기(sandbox iframe·Worker)를 쓰며 Node API를 노출하지 않는다.
- [x] **WB-MOD 공통 적합성 시험(WB-MOD-01·02, 2026-12-25 완료).** 같은 모드 패키지를 webpj·cpppj·dotnetpj에서 돌려 등록·사건 출력, 수학 285벡터의 비트, 난수 표본, 유니코드·한도 결과가 모두 같음을 확인했다. [적합성 입력](shared/modding/v0/conformance/README.md) · [DN 2.454](docs/dotnet-canon-2454-20261225.md) · [DN 2.455](docs/dotnet-canon-2455-20261225.md)
- [x] <a id="el-moddev"></a> **EL-MODDEV-1 모드 개발 문서를 elecpj 배포판에 넣기(2026-12-26 AGENTS `a306783b0`).** 문서 세트 `moddev`는 네 판본 공통이며 [CM-DOC-1](LEFT_JOBS.md#docs-moddev-helps)에서 만든다. 완료 기준: 다섯 배포 스크립트(Windows x64·ARM64, 리눅스 x64·ARM64, 맥)의 결과물에 `moddev`의 md판과 html판이 들어가고, 이 PC에서 만들 수 있는 배포판의 압축 해제본에서 링크와 그림이 열린다. webpj 배포판은 AGENTS.md가 요구하지 않는다. 선행: CM-DOC-1.
  공통 문서 선행은 CP1581~1582에서 완료했다: [오프라인 색인](moddev/index.html), 세 언어 튜토리얼/API의 md·html, 세 예제와 계약 사본이 있다. **완료([E3031](docs/elecpj-moddev-package-3031-20261226.md)).** Windows x64·ARM64와 리눅스 x64·ARM64 ZIP에서 문서와 링크 120개를, Windows x64에서 세 예제의 실제 동작을 확인했다. 맥은 macOS가 없어 만들지 못했다(UV-5). 배포 검증 도구가 누락을 막는다.

<a id="wb-skm"></a>

- [x] **WB-SKM-01 스커미시 시작 섬 후보 2건 판정(E2840).** 지지 지면이 없는 `sh3_n_2`4·`tnron51`4를 실제 공유 월드에서 재현해 제외했고(CPP1504와 같은 20후보, 공개 fort10·자산511) 남은 후보의 사제 지면/이동 가능을 확인했다. [근거](docs/webpj-elecpj-skirmish-ground-2840-20261221.md)

### 3.8 원본 관측 연결 이월

완료: 입력·장치(E1269)·렌더러·음악(E1263)·채팅 허브(E1169~E1175)·점 명령/HTML(E1192, HTML `$Input=`은 웹 범위 밖). 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336). [원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**구현·자동 검증 완료.** 영어·한국어·일본어·독일어·프랑스어·스페인어 6개 언어를 지원하며, CP1392~1394의 원천 조사·공통 확정본을 `webpj/www` 공개 자산으로 썼다. 선택·자동 감지·저장, 메뉴/Tell·도움말·미션·11.01 UI·조건 안내39키, 악센트·합자 등 원본 비트맵 글리프를 확인했다. [웹 결과](docs/webpj-six-languages-20261129.md) · [공통 원천](docs/language-expansion-20261129.md)

- [ ] **WB-L13 신규3개 언어 사람 확인** — 모국어 문장 교정과 중간 안내·자연 플레이 화면. 영어 대체나 CP/DN 검증으로 대신하지 않는다. 완료 기준: 언어별 검수 결과와 지적 반영 단위가 기록된다.
  - [ ] **WB-L13-01 독일어** [사용자] — UV-3.
  - [ ] **WB-L13-02 프랑스어** [사용자] — UV-3.
  - [ ] **WB-L13-03 스페인어** [사용자] — UV-3.
  - **공통1508:** 단축키 없는 `View Netstorm Knowledge` 번역을 다섯 언어 자산에 추가했다. 웹/Electron 공개 자산과 각 언어 값·경계 검사는 통과했다([근거](docs/language-knowledge-menu-1508-20261221.md)).
  - 완료: WB-L13-04 독일어 `Quit` 계열 오역 교정(공통1506, [근거](docs/language-german-quit-1506-20261221.md)) · WB-L13-06 해상도 번역의 웹 사본 재생성과 한국어 웹 번역표의 해상도 21행 보충(E2939, `check-assets` exit0, [근거](docs/webpj-elecpj-resolution-xlat-copies-2939-20261223.md)).
  - [ ] **WB-L13-05 일본어 LAN 전용 27문구** [사용자] — E2807에서 AI가 작성했다(독일어·프랑스어·스페인어의 같은 문구는 WB-L13-01~03에서 함께 본다). 완료 기준: 검수 결과와 지적 반영 기록. UV-3.

## 4. 남은 차이와 검증 한계

영역별 서술 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 4절에 있다.

| 영역 | 남은 확인 |
| --- | --- |
| 지도·지형 | 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증(합성 검사는 별도). [근거](docs/webpj-terrain-residual-audit-20261128.md) |
| 시작 화면 | 의도적 차이(2026-12-20 사용자 요청): 로딩 → 시작 그림 세 장 → ‘클릭하여 시작’ → 메뉴 순서(E2812), 로딩 화면에 게임 제목 없음(E2815). ‘클릭하여 시작’과 이 로딩 화면은 webpj·elecpj 자체 화면이다. 배포본 확인은 WB-UC-02(E2936 자동)·EL-11-09(E2935)에서 끝났고 실기기 눈 확인은 UV-1이다. |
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
- Electron 전체는 현재 CPP LAN 재생(`tests/cpp-runtime-crt-start.test.mjs`)을 포함해 약580초다(E3021, Node 26). 시험을 나눠 돌릴 때의 시험 수 합산 방법은 [E2814](docs/webpj-elecpj-regression-2814-20261220.md)를 따른다.
- `webpj/node_modules`가 오래되면(예: 2026-11-28 추가된 `ses`·`@stdlib/*`·`@endo/*` 누락) webpj·elecpj 빌드가 모두 실패한다. `npm --prefix webpj install`로 잠금 파일 기준 의존성을 맞춘다(E1506에서 DESKTOP-HJOW 보충).
- [이식 대응표 사용법](docs/webpj-port-map-20261106.md) · [실행 자산](docs/runtime-resources.md) · [형식 목록](docs/formats/README.md) · [공유 명칭](assets/unit-names.korean.json) · [cpppj 소스 지도](cpppj/SOURCE_MAP.md) · [외부 접속 정책](docs/webpj-external-access-20261105.md) · [elecpj README](elecpj/README.md)

<a id="elecpj"></a>

## 7. elecpj — Electron 판 (2026-12-01 신설)

webpj 소스를 공유하고 웹에서 뺀 커스텀 맵(Edit)·LAN 멀티플레이·게임 종료·해상도/전체화면·파일 저장·로그·업스케일링, 그리고 dotnetpj 18차의 향상된 에셋(EL-14), AGENTS 19차 단독 Node.js 서버(EL-15)를 더한 데스크톱 판이다. 대상은 Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)이다. 요구 사항 원문은 AGENTS.md elecpj 항목(`5920ad91b` 신설, `3d4fe4701`·`29286ba26`·`309ffd034`·`d8598ed8a`·`d606a6e16`·`6ba6b1d58`·`4d40ffaef` 보완), 설계 근거·위험·검증은 [elecpj 계획](docs/elecpj-plan-20261201.md), 폴더와 명령은 [elecpj/README.md](elecpj/README.md)에 있다.

### 7.1 AGENTS 요구 요약

- **공유·분리:** webpj 소스를 공유한다. 전용 소스·빌드 산출물은 `elecpj/`에 두고, `webpj/www`에는 elecpj 코드를 두지 않으며 webpj 배포물에 포함하지 않는다. 공유 소스 수정은 양쪽 검사를 모두 통과해야 하고 webpj 동작이 바뀌면 안 된다. Edit·멀티는 cpppj를 분석해 이식한다(디컴파일 불필요).
- **차수별 적용:** 4차 로컬 MCP는 webpj의 WebMCP 방식을 쓰고 electron-mcp-server 사용을 검토한다(`29286ba26`; WebMCP 미지원 시 사용은 사용자 지시로 확정, D-EL-3). 4차의 2차 이유(AI 작업·AI 기반 인공지능 가능성)로 덱에서 집은 다리·유닛의 배치 가능 좌표 조회 도구를 둔다(`6ba6b1d58`, [WB/EL-MCP-1](#mcp-placement) E2949 완료). 와이드 해상도는 cpppj와 같다. 5·7·9·15차는 cpppj 방식(설정·진행·커스텀 맵·로그 파일 저장, 초기화 후 종료)이고 리눅스·맥은 `$HOME/.netstorm`, Windows는 cpppj와 같은 경로라 같은 파일(options.cfg·커스텀 맵 등)을 cpppj와 같은 형식으로 읽고 쓴다. 8차는 FSR 1.0(WebGL2 등 셰이더 이식) 또는 준하는 업스케일링으로 기본 꺼짐·옵션 선택이며, 해상도 목록은 cpppj와 같다(실질 최대 1280×720·800·960·1024, 1920×1080·2560×1440·3840×2160 선택 시 실질 1280×720을 자동 업스케일). 안티앨리어싱은 후순위. 10차는 멀티·Edit 관련 버그 포함. 14차는 webpj JS 모드 API(QuickJS 없음). 19차는 cpppj `R.exe` 서버 역할을 대신하는 node.js 기반 서버를 별도 js 스크립트로 단독 실행할 수 있게 만든다(`4d40ffaef`, [EL-15](#el-15)). 그 밖의 webpj 기능(6·11·12·13차 포함)은 모두 포함.
- **화면·글꼴·아이콘:** “클릭하여 시작” 화면은 유지한다. 글꼴은 CDN 없이 배포판 `fonts`(맥 `Netstorm.app/Contents/Resources/fonts`)만 쓴다(AGENTS `309ffd034` 공통 글꼴 줄도 같은 내용: webpj는 Google Fonts CDN, elecpj는 fonts의 웹폰트, 7.5절 D-EL-4). 원본 실행 파일 아이콘을 favicon으로 탑재한다(`3d4fe4701`).
- **멀티:** TCP/IP 로컬 네트워크. 3차(`6d57c7d72`)로 서버 IP·포트 입력이 포함됐고, **2026-12-26 사용자 결정으로 LAN 서버가 다른 네트워크 참가자도 받는다**(E3028, [EL-RMT](#el-remote-players)). 로컬 서버(cpppj `R.exe`)도 elecpj 안에 구현해 모든 OS에서 별도 실행 파일 없이 열고(EL-9a·b), Electron 없이 띄우는 js 스크립트는 19차(EL-15)다. 외부 서버(중계·시그널링)는 쓰지 않는다. TCP가 어려울 때만 대체 통신(로컬 네트워크, elecpj끼리).
- **보안·외부 접속:** 자동 업데이트·충돌 보고 업로드 등 외부 접속 기능을 쓰지 않고, 렌더러·모드 실행 환경에 Node.js API를 직접 노출하지 않는다. 로컬 서버 접속 외 외부 접속 기능은 문서화한다(공통 규칙, EL-12c).
- **배포:** Windows bat, 리눅스·맥 sh. 매개변수·저장 위치 입력·빈 값 취소·압축 해제 후 실행 규칙은 cpppj/dotnetpj와 같다. 맥 스크립트는 macOS에서 실행하고 공증 없이 ad-hoc 서명. Windows 실행 파일은 `Netstorm.exe`, 아이콘은 원본과 같다. 버전 표기 11.01. 소스코드 배포판 bat/sh는 elecpj 빌드에 필요한 소스·에셋·문서만 담는다(`d606a6e16`, [EL-SRCPKG-1](#dist-scripts-20261223) E2942 완료).
- **실행 확인:** elecpj를 실제 창으로 띄우는 시험은 AGENTS “별도 창이 뜨는 작업” 확인 규칙을 적용한다.
- **공통 규칙(`3d4fe4701`):** 새 코드 주석 규칙, 작업 전 이 문서 읽기, 진행 요약(실행·플레이/동일성), 디컴파일 분석 불필요가 elecpj에도 적용된다.
- **2026-12-20 난이도 변경:** AGENTS 11차의 5단계 수치·양 끝 난이도 숨김/조건부 영구 해금·Reset All 초기화를 webpj와 공유하고, 저장 파일은 cpppj와 호환시킨다. 공유 구현·웹 검증은 E2820, [EL-DIFF-1](#difficulty-system-change) 파일/새 배포 검증은 E2821 완료다.
- **2026-12-22 18차 향상된 에셋(`d8598ed8a`):** dotnetpj 18차(에셋 자체를 업스케일링한 묶음, 원본 에셋도 함께 배포, Options 「향상된 에셋 사용」)가 elecpj에도 포함되고 webpj에는 포함되지 않는다. 17차 업스케일링 도구는 dotnetpj 전용이므로 elecpj는 DN이 만든 공용 묶음과 공용 `options.cfg` 키를 쓴다. [EL-14](#el-14) · [계획](docs/enhanced-assets-plan-20261222.md)
- **2026-12-23 AGENTS 변경(`6ba6b1d58`·`d606a6e16`·`be500b44d`·`5d55114df`·`4d40ffaef`):** 4차 MCP 2차 이유의 배치 가능 좌표 조회 도구(WB/EL-MCP-1, E2949 완료), elecpj 소스코드 배포판 bat/sh(EL-SRCPKG-1, E2942 완료), 도움말·게임 내 팁의 NetstormHQ 내용 삭제와 기술지원 도움말의 `https://github.com/HJOW/NetstormReborn` 안내(공통, [0.20](#netstormhq-removal) WB-HQ-1·EL-HQ-1), 19차 cpppj `R.exe` 서버 역할을 대신하는 node.js 기반 서버를 별도 js 스크립트로 단독 실행(elecpj 전용, [EL-15](#el-15)).

### 7.2 구조와 공유 원칙(EL-0, E1506)

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 239행:** mp98·edit42·host41·legacy1·root57. 상태는 port140·adapt42·partial38·todo0·skip18·제외1이고 partial은 mp36·edit2다(2026-12-26). 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다. 행 base가 최신인지는 보지 않으므로 새 cpppj 변경은 3.6절처럼 따로 판정한다. [E2693](docs/elecpj-meta-port-map-2693-20261217.md)
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 새 IPC·권한·외부 접속이 바뀌면 그 부분만 다시 본다(EL-RMT가 여기에 해당한다). 상위 체크는 **9/16**이다: EL-0~EL-4·EL-7·EL-10·EL-12·EL-13 완료, 나머지 일곱은 세부 일부가 남았다. EL-14·EL-15는 Linux 실제 실행만 남았다. EL-RMT(0.21절)는 상위 수에 세지 않는다.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 기본 완료 E1519~1522, a1a 진단 기준선 E1718; 종료 지연 원인 EL-5-01·다중 모니터 EL-5-02 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 일부(FSR 1.0·고해상도12개·안티앨리어싱·AMD C++ 대조·성능 완료; 다른 GPU 픽셀·성능·다중 모니터 EL-6-03·05·07 장치 확인 남음) |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | **완료(E2021~E2028, WebMCP 미지원 → electron-mcp-server)** |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(구현·cpppj 교차·원본 대조·대응표·한국어 문구 완료; 유닛·다리 배치 사용자 확인 EL-8-03·04만 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(서버·전송·대기실·전투·저장·재접속·메타·교차 접속 완료). 남은 것: 다른 네트워크의 실제 접속 확인 [EL-RMT-07](#el-remote-players), 두 대 PC EL-9-13·65·82·88·EL-CP1518-1, 다른 PC EL-9-33, 사용자 EL-9-41·84. EL-9-89는 보류 |
| EL-10 | 10차 멀티·Edit 관련 버그 | **완료(E2152~E2931, 13건 판정; 배포본·자연 교전·다른 PC 확인은 해당 EL-9/UV 항목)** |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525, Linux x64 c1 E2185·새 ZIP/이름공간/아이콘 EL-11-03~05 E2351·공백 경로 EL-11-08과 최신 ZIP 재확인 EL-11-10 E2938, 새 Windows x64 배포본 EL-11-09 E2935 완료; Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02)·맥(EL-11-06·07) 실제 실행 남음 — c3a·d1 코드는 E2270 사용자 지정 선착수) |
| EL-12 | 보안·CSP·외부 접속 문서 | **완료**(최종 재감사 E2791; 이후 새 IPC·권한·외부 접속이 바뀌면 그 부분만 재확인) |
| EL-13 | 문서·사용법 | **완료(E1722·E2182~E2183, README·실행 파일/도구 사용법·기술 도움말)** |
| EL-14 | 18차 향상된 에셋(DN 공용 묶음 소비, webpj 제외) | 개발 완료(E2960·E3015·E3016), Linux 실행 확인(EL-14-05)만 남음 |
| EL-15 | 19차 단독 Node.js 서버(cpppj `R.exe` 대용, webpj 제외) | 개발·배포 완료(E2987·E3001·E3014), Linux 실행 확인(EL-15-09)만 남음 |

### 7.4 단계별 체크

끝난 세부 체크의 연결·검증 전문은 날짜별 보관본 7.4절(최근 [E2756](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425), 전체 목록은 0.1절 [완료 이력 요약](#e951-e1081))에 있고, 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문이 있다. **2026-12-15 E2320 뒤 정리부터 체크 목록은 최대 2단계**(상위 `EL-n` → 작업 항목 `EL-n-NN`)이고 그 아래는 설명 bullet 1단계만 둔다. 상위마다 ‘완료(…)’ 요약 줄과 남은 작업 항목을 두며(끝난 세부를 부모의 ‘완료:’ 줄로 모으는 2026-12-08 사용자 결정의 연장), 항목 끝 표지와 묶음 ID(EV·UV)는 [0.13](#verification-bundles), 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)를 따른다. 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후57, E2237 이후 현재56)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5<a id="el-5"></a> 해상도·전체화면·종료.** 완료 기준: 종료·해상도 목록·전체화면 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트)·EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6)·EL-5a1a 종료 진단 도구/비교 기준선(E1718, 제품 코드 변경 없음)·EL-5c1 전체화면 전환·저장(E1521, 두 Options·Alt+Enter·15초 복구·cpppj 호환 왕복·전체화면 재실행)·EL-5c2 전체화면 입력(E1522, F12 원본 커서·레터박스 밖 모니터 끝 스크롤)·메인 메뉴 전 소프트웨어 커서 정지 교정(E2811). [커서](docs/elecpj-cursor-before-menu-2811-20261220.md) · [종료](docs/elecpj-quit-20261201.md) · [해상도](docs/elecpj-resolution-20261201.md) · [진단](docs/elecpj-quit-isolation-1718-20261204.md)
  - [ ] **EL-5-01 창 반납 뒤 간헐 종료 지연 원인** (EL-5a1b) [검증] E2981에서 개발 종료 47회·배포본 3회 모두 0.4초 안이라 미재현이다. [E2981](docs/elecpj-exit-delay-audit-2981-20261223.md) — E1715 첫 개발/E1717 첫 배포의30초 초과와 E1762 배포 peer 약20초 지연의 원인은 미확정이다(E1718~E1721 실제 창·E1992 새 배포 두 차례 약148~182ms 종료0으로 재현 없음). 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 기한 연장·강제 종료·미재현만으로 완료하지 않고 다른 채팅 프로세스를 종료하지 않는다. 완료 기준: 새 지연의 원인 구분 기록(LAN 실물 검증 마감 전 재감사). EV-5. [E1762](docs/elecpj-multiplayer-menu-1762-20261205.md) · [E1992](docs/elecpj-packaged-lan-start-1992-20261212.md) 2026-12-26 E3028·E3029의 실제 창 실행도 모두 종료0이고 잰 한 번은 185ms였다. 배포본을 24회 껐을 때도 94~294ms로 지연이 없었다([E3032](docs/elecpj-exit-delay-packaged-3032-20261226.md)). dotnetpj 배포본과의 LAN 전투 뒤 종료 7회도 182~429ms였다([E3033](docs/elecpj-dn-packaged-lan-3033-20261226.md)). 원인을 찾은 것은 아니어서 열어 둔다. 다시 나타나면 `measure-packaged-exit.mjs`로 살아 있는 프로세스를 기록한다.
  - [ ] **EL-5-02 다중 모니터·재실행** (EL-5c3) [장치] — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록(현재 DISPLAY1 하나). UV-4.
- [ ] **EL-6<a id="el-6"></a> 업스케일링(8차)·안티앨리어싱(후순위).** 완료 기준: FSR 1.0 또는 준하는 방식(WebGL2 표시 경로·EASU/RCAS 이식, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경 선택 차단)의 옵션·자동 전환·미지원 처리 검사와 화면 확인, 안티앨리어싱 옵션(기본 꺼짐)과 화면 확인.
  - 완료(E2080~E2192·E2407·E2759·E2760): 대체 확대 장치·FSR 1.0 제품 결선과 C++ 픽셀 대조·옵션/미지원 처리·업스케일 해상도12개·강제125/150/200% 배율·대응표 판정·WebGL2 미지원 별도 프로세스(EL-6-06), 안티앨리어싱(EL-6-08·09, `GpuPresenter.cpp` 행 adapt), SwiftShader 4K 잔여 판정·1-1 장면 AMD 오차0·이 PC 성능 p50 기본31.2ms/4K62.6ms(EL-6-01·02·04). [제품 FSR](docs/elecpj-fsr-product-2123-20261212.md) · [안티앨리어싱](docs/elecpj-anti-aliasing-2759-20261217.md) · [FSR 장면](docs/elecpj-fsr-scenes-2760-20261218.md) · [WebGL2 미지원](docs/elecpj-webgl-unavailable-2407-20261216.md)
  - [ ] **EL-6-03 다른 물리 GPU 픽셀 대조** (EL-6a1b8b3) [장치] — 완료 기준: 다른 GPU 장치의 같은 대조 기록. UV-5.
  - [ ] **EL-6-05 다른 GPU/기기 성능** (EL-6a1b9b) [장치] — 완료 기준: 다른 장치의 같은 측정 기록. UV-5.
  - [ ] **EL-6-07 다른 DPI·다중 모니터 선택/복구** (EL-6a3d2) [장치] — 완료 기준: 실제 다른 배율·두 번째 모니터에서 선택/복구 확인 기록. UV-4.
- [x] **EL-7 4차 MCP(E2021~E2028).** WebMCP는 Electron 45.5.0 실제 앱에서 출처 격리 부족으로 미지원 판정(EL-7a, E2021)해 D-EL-3대로 [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 고정 로컬 설치·Netstorm 전용 포트/페이지 제한으로 연결했고(EL-7b, 대상 조회 경계 E2022·연결 E2025), 명시 MCP 모드의 게임 도구5·마우스/키 입력·Canvas PNG·소리 포함 WebM 녹화와 게임 반납·재초기화를 실제 창에서 확인했다(EL-7c, E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법·검증](docs/elecpj-mcp-local-2025-20261212.md) · [녹화](docs/elecpj-mcp-recording-2028-20261212.md)
  - 미해결 관측(E2636): Electron 정기 전체 첫 실행에서 `netstorm-mcp-server.test.mjs`의 첫 `list_pages`가 빈 목록이었다(단독 1/1 통과). E2641이 실패 메시지에 요청 경로·시각·응답 완료 여부를 더했고 그 뒤 E2814까지의 Electron 전체에서 이 시험의 재발이 없다(E2773·E2805 첫 실행 실패는 다른 시험). 재발하면 그 진단으로 원인을 판정해 새 항목(EL-7-01)으로 등록한다(EL-7 완료 상태는 유지). [E2636](docs/elecpj-electron-regression-failure-2636-20261217.md) · [E2641](docs/elecpj-mcp-regression-diagnostic-2641-20261217.md)
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀, 새 맵 생성과 섬·다리 배치 조작.
  - 완료(EL-8a~f, E1526~E2144): 맵 목록·파일(두 경로·무제한 목록·스크롤), CPP 양방향 저장 교차, Test Battle 왕복·기본 English 생성, 시나리오 편집 UI, <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창**(E1604~E1606, [공통 계약](LEFT_JOBS.md#edit-first-load)), 재초기화 뒤 편집 수명, 편집 입력·섬/다리·신전·간헐천·회복 주문 저장. [목록](docs/elecpj-editor-list-ui-20261201.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md) · [Test Battle](docs/elecpj-editor-test-battle-return-1620-20261203.md)
  - 완료(제보·후속·대조): 한국어 섬 배치 대화상자 예외 수정(E2485)·CP1472 편집 장부 이동(EL-CP1472-1 E2510, [3.6](#el-cp1472))·대응표 판정(EL-8-05, E2758) · <a id="el-8b3b2"></a>원본 10.78 편집기의 간헐천·회복 주문 같은 장면 대조 일치(EL-8-01·02, E2790) · 첫 진입 로딩창 재확인(E2808)과 이관 뒤 재진입 로딩창(E2809). [로딩창](docs/elecpj-edit-first-loading-check-20261220.md) · [섬 배치](docs/elecpj-korean-island-dialog-2485-20261216.md) · [원본 대조](docs/elecpj-original-editor-compare-2790-20261218.md)
  - [ ] **EL-8-03 편집 중 유닛·다리 배치** (EL-8b3b2c) [사용자] — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’)의 편집 Session 입력과 Save as 재열기. 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 완료 기준: 사용자 확인 기록. UV-2.
  - [ ] **EL-8-04 새 맵 다리 배치·저장/재열기** (EL-8b4e) [사용자] — 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 기존 맵의 다리 이동/삭제 검사는 E1597~E1601·E1609이고, 중단된 E2079 탐색은 완료가 아니다. 완료 기준: 사용자 확인 기록. UV-2.
  - 완료(뒤 단위): `UberEditor.inc` 대응표 행 판정 EL-8-07(E2865, 복구 조회 InspectSaved는 EL-CP1527-1로 E2870 완료) · 한국어 Edit 메뉴 문구 EL-8-08(E2841). [대응표](docs/elecpj-port-map-corrections-2865-20261221.md) · [한국어](docs/elecpj-editor-korean-2841-20261221.md)
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - 완료(EL-9a·b, E1632~E1716): 로컬 서버를 내부 Node worker로 이식(별도 R.exe 없음)·Client TCP/UDP 전송/수명, 개발/배포 두 앱. [앱/배포](docs/elecpj-local-root-app-1692-20261204.md) · [UDP 앱](docs/elecpj-lan-udp-app-1708-20261204.md)
  - 완료(EL-9c·e1·e2, E1719~E2195): 검색·접속·옵션·일반 Fort 로컬 대기실, 일반 전투 시작과 두 앱 Start, Native 송신/로그인 수신, 진행 상태 저장과 C++ checkpoint 교차39건, 멀티플레이어 진입 뒤 화면의 한국어·네 언어 문구(E2806·E2807). [문구](docs/elecpj-multiplayer-korean-2806-20261220.md) · [검색](docs/elecpj-local-server-discovery-1719-20261204.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md)
  - <a id="el-9e3c1-progress"></a>완료(EL-9e3 재접속 배선·세 Client 선행·EL-9e4 실제 두 창, E1860~E2020): 복구 자료/저장소·재접속 결정/인계·State15 인수·Native 건설/Carrier·두 창 Start/전투/재접속. `UberReconnect.inc`는 Electron 행 partial. [캡슐](docs/elecpj-mod-lan-recovery-capsule-1860-20261209.md) · [배포 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [감시 Poll](docs/elecpj-health-frame-1900-20261211.md)
  - 완료(같은 조건 C++ 대조·원격 수입, E2005~E2323): 세 Client 부분 대조, C++ 세 창 전체 장면·패킷505건, 같은 입력 JS 재생의 세 역할 전체 Session 일치, 덤프 밖 전역 일부·건설 기록, EL-9-01 수입 재생(remote6440까지20,384작업, 차이0). [전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md) · [수입](docs/elecpj-native-content-income-2323-20261215.md)
  - 완료(판정·교차 자료): 대응표 밖 LAN14파일 7쌍(EL-9f2)·복구 자료 C++ 교차·메타 그림 삭제 대조·<a id="el-mp-unassigned"></a>미배정 mp todo13행 담당 배정(E2197). [복구 판정](docs/elecpj-lan-recovery-audit-1987-20261212.md) · [배정](docs/elecpj-meta-todo-assignment-2197-20261213.md)
  - <a id="el-9e3c1i"></a>**A. 같은 조건 C++↔JS 전체 LAN 장면(옛 i3a2d2) — 완료(EL-9-01~10·51·64·74~79, E2323~E2924).** 현재 CPP(`e1a3c421c`) 세 창 수집을 같은 입력으로 재생한 8건에서 세 역할의 Session 전체·전역·생산 Deck·Gump 일련번호·난수가 일치한다. 금지 유닛 조합(EL-9-78)은 LAN에서 도달할 수 없고, 종료 저장 `.fort` 차이(EL-9-79)는 SP 저장 영역의 잡음 비트와 움직인 객체 좌표다. 한 장면의 일치를 다른 장면으로 확대하지 않는다. [재생](docs/elecpj-current-cpp-lan-replay-2895-20261222.md) · [조합](docs/elecpj-factory-state-combos-2896-20261222.md) · [수입](docs/elecpj-native-content-income-2323-20261215.md)
  - <a id="el-9-nsinfo"></a>**A-1. NSInfo 실제 HUD(EV-1) — 완료(EL-9-43~45·47~50·52·53, E2426~E2624).** 시험용 대역을 쓴 부분은 제품 화면·LAN 일치로 세지 않으며 실제 메타 장면 대조는 EL-9-46에 있다. [생성 조립](docs/elecpj-ns-info-create-2430-20261216.md) · [State7 시점](docs/elecpj-lan-replace-uber-2553-20261216.md) · [자연 배치](docs/elecpj-build-record-placement-2624-20261217.md)
  - <a id="el-9-reconnect"></a>**B. 재접속 전체 복원(옛 i3a3c·i3b·i3c) — 완료(EL-9-11·12·14~16·80·81·85·86, E2928~E2978; EL-9-13만 두 대 PC).** 실제 C++ 세 창 재접속 수집을 네 역할로 재생해 객체 풀·난수·프레임 경계·예측 지형·MOD 고정 사본과 거절까지 CPP와 같다. `UberReconnect.inc` 행은 port다. [네 역할](docs/elecpj-reconnect-remote2-restart-2947-20261223.md) · [객체 풀](docs/elecpj-reconnect-core-2963-20261223.md) · [프레임 경계](docs/elecpj-reconnect-scene-order-2967-20261223.md) · [행 판정](docs/elecpj-mod-release-2978-20261223.md)
  - [ ] **EL-9-13 메타 UDP 상속 복구 수명·반납** (옛 i3a3c3b2) [검증] **(E2970 정리: 메타 경로 전투가 전제라 EL-9-88과 같이 두 대 PC 필요.** 메타 UDP 검색 소켓 자체의 반납은 E2965·E2968에서 확인: 발견·Cancel·종료 뒤 검색 UDP 0. 전투로 상속되는 복구 장면만 남는다.) — 메타 UDP를 상속하는 실제 복구에서 UDP와 다른 비동기 장치의 현재 수명·반납과 실제 소켓 포트. 완료 기준: 반납 기록. UV-5(두 대 PC, 예외 호스트 VM에 접근되면 자율).
  - <a id="el-9d"></a>**C. 메타 장면(옛 EL-9d·EL-9e1c1b, 구현 뒤 EV-4).** 완료 기준: 실제 로컬 TCP 메타 장면의 전환·표시·입력. 배정13행(E2197)은 구현 완료가 아니며 착수 때 실제 호출 관계를 다시 확인한다.
  - 완료(E2647~E2802): State19 본문·분배기·자연 진입(EL-9-17·55~57), Source 선택<a id="el-9e1c"></a>(EL-9-18), 메타 장면/표시·참가자·그림·전투 목록·설명·채팅(EL-9-20·22·23·26·58~61), 객체·포인터·항해 메뉴 입력과 챌린지 링 우클릭(EL-9-24·28·62·63), 정보창 입력·메뉴·옵션·추방·`Zsend` 송신(EL-9-25, E2779~E2784·E2800), State7 메타 정리·인계(EL-9-21)·<a id="el-9c3c"></a>1ah/1bh 시작 수신기와 `dispatchNativeBattleStart`(EL-9-29, E2801)·메타 진입 전체 저장(EL-9-30, E2802). 실제 화면/두 PC 관측은 EL-9-65·68. [분배기](docs/elecpj-meta-state-dispatch-2768-20261218.md) · [두 앱](docs/elecpj-meta-two-app-2775-20261218.md) · [정보창](docs/elecpj-meta-info-panel-2779-20261218.md) · [전투 시작](docs/elecpj-meta-battle-start-2801-20261218.md) · [전체 저장](docs/elecpj-meta-entry-save-2802-20261218.md)
  - 완료(E3003·E3006): EL-9-19 메타 기하/투영 — 실제 메타에서 CameraRig·섬 spring·26h 배치·투영 전역이 cpppj와 비트까지 일치한다. 남은 차이는 앱별 게임 시각 기점과 할당 핸들뿐이다. [E3003](docs/elecpj-meta-rig-trace-3003-20261224.md) · [E3006](docs/elecpj-meta-globals-trace-3006-20261224.md)
  - 완료(E2961~E2984): EL-9-83 한국어 메타 장면과 번역 누락 8키 보충(E2961, 원본이 번역하지 않는 문구는 결정 대기) · EL-9-27 추방 참가자 재참가의 25h 거절과 "You have been kicked off!" 안내(E2971) · EL-9-68 서버 명령 페이지(41h)·`Zsend` 두 앱 왕복(E2972, `smoke-meta-server-page.mjs`; 길드 만들기·관리 로그인 입력은 E3019) · EL-9-46 NSInfo 참가자 패널 픽셀 대조(E2979, 창 돌 단추 외곽선을 cpppj `ButtonColors`로 수정)와 링 착석 뒤 PlayerInfo 단추의 CPP 두 순서 픽셀·입력 대조(E2984, `CROSS_CASE=ring-seat`, `HudNsInfoMeta`·`NativeNsInfoInput`·`HudPlayerButtonDraw` 행 port). [한국어](docs/elecpj-meta-korean-2961-20261223.md) · [항해 거절](docs/elecpj-meta-sail-error-2971-20261223.md) · [서버 페이지](docs/elecpj-meta-server-page-2972-20261223.md) · [NSInfo](docs/elecpj-nsinfo-compare-2979-20261223.md) · [PlayerInfo](docs/elecpj-meta-ring-cpp-2984-20261223.md)
  - 완료(E2998): <a id="el-9-90"></a>EL-9-90 LAN 전투 퇴각(`LeaveBattle,1`) 뒤 결과 창 미표시 — Native 정리 중 끼어든 음악 감독이 원인이었다. 실제 두 창에서 퇴각 → Battle Over → Continue → LAN 선택 창을 확인했다. [E2998](docs/elecpj-lan-retreat-continue-2998-20261224.md)
  - [ ] **EL-9-89 메타 채팅 줄 돌 단추 아래 1줄(18픽셀)** [보류 — 2026-12-26 사용자 결정, 지시 전에는 착수하지 않음] — 링 착석 뒤 어떤 Gump도 덮지 않는 y767·(175,766)의 18픽셀에서 cpppj는 앞 화면 색이 비치고 elecpj는 검정이다. cpppj 값은 도킹 전 프레임의 잔상으로 보이며, 맞추려면 elecpj가 지도 밖 백버퍼를 지우지 않아야 한다. 단추·바탕의 크기와 외곽선은 같다. [E2984](docs/elecpj-meta-ring-cpp-2984-20261223.md) · [E2993](docs/elecpj-cpp-end-1549-1552-2993-20261224.md)
  - [ ] **EL-9-65 두 대 PC 메타 시작 인계 관측** [장치] — 참가자는 방장에게 자기 `gameServerPort`로 접속하므로 같은 PC에서는 두 번째 앱이 포트를 열 수 없다(원본도 같은 한계, E2782). 완료 기준: 서로 다른 두 PC(AGENTS 예외 호스트 VM 포함, 격리 사용자 자료)에서 개발/배포 두 앱의 7c 접속, 방장의 시작 단추(`Start Battle`), 1ah/1bh 시작 수신, State7의 메타 World 정리·반납과 전투 State 인계를 CPP 경로와 대조한 관측 기록. EV-4·UV-5. [E2782](docs/elecpj-meta-start-2782-20261218.md)
  - [ ] **EL-9-82 전투 뒤 메타 복귀 수명** [검증] — EL-9-46에서 분리. 1ah/1bh 인계 뒤에도 Electron 네트워크 Client가 같은 Meta Runtime을 계속 가진다(E2801 한계). 완료 기준: 전투 뒤 메타 복귀의 Runtime 재사용·반납이 CPP 경로와 같다는 기록. 선행: EL-9-65의 메타 전투 시작 환경(두 PC). EV-4·UV-5. [전투 시작](docs/elecpj-meta-battle-start-2801-20261218.md)
  - 완료: EL-9-69 메타 대응표 행 정합(E2865) · <a id="el-9-devhelp"></a>EL-9-71 개발자 조각 목록 HTML 이식·새 ZIP(E2863) · EL-9-72 Capture 명령 실제 창과 WebM 파일(E2855) · EL-9-73 Help HTML 원문 출력 기반(E2859). [대응표](docs/elecpj-port-map-corrections-2865-20261221.md) · [HelpList](docs/elecpj-help-list-2863-20261221.md) · [Capture](docs/elecpj-capture-runtime-2855-20261221.md) · [Help 스트림](docs/webpj-elecpj-help-html-stream-2859-20261221.md)
  - <a id="el-9e4"></a>**E. 실제 두 창 잔여·검색(옛 EL-9e4·EL-9c3a, EV-5).** 완료 기준: 개발/배포 두 실행본의 관측·판정 기록(별도 창 실행 확인 규칙, 공격/포획·희생·승리 검사는 사용자 제한을 따른다).
  - 완료: EL-9-31 주문 자연 획득(E2932, 두 창 `Pray` 메뉴의 주문이 양쪽에 같게 생김, [근거](docs/elecpj-lan-prayer-2932-20261222.md)) · EL-9-34 두 창 Fort 준비 순서(같은 입력 재생의 모든 프레임 경계가 일치) · EL-9-35 검색34/35 재송신·만료 직접 계수 · EL-9-54 대기실 포트 간헐 충돌(검사의 후보 포트 TOCTOU로 판정·검사 수정, E2922) · EL-9-66·EL-9-67 선택 화면 취소 복귀와 영어/한국어 개발·배포 3회 왕복(E2796, [근거](docs/elecpj-multiplayer-cancel-2796-20261218.md)) · EL-9-32 다른 LAN PC 이름의 로컬 전용 해석(E2734 외부 DNS 제거·E2741 취소/반납·E2753 Player 동기 조회; 실제 다른 PC는 EL-9-33) · EL-9-42 일반 LAN Players 표시(E2735~E2752, 개발/배포 두 창 E2745·E2747·랭크 진단 E2749, 레벨 차이는 각 Client의 현재 Core 차이로 판정, 메타·저장 복구 장부로 일반화하지 않음). [동기 이름](docs/elecpj-sync-lan-name-2753-20261217.md) · [Core 판정](docs/elecpj-players-core-comparison-2751-20261217.md)
  - 완료(E2950·E2968): <a id="el-9c3a"></a>EL-9-36 공통 확정 프레임의 두 창 마감(개발·배포 실제 앱의 검색 재송신·R.exe 세 번 응답의 중복 수신·만료→내장 서버·검색 중 종료·진행 창 Cancel→State3→4→재검색 관측, Cancel 뒤 네트워크 State가 계속 돌던 결함을 cpppj `LeaveBattle(3)`대로 수정) · EL-9-70 참가자 이탈 뒤 호스트 안내 없음이 cpppj 두 창과 같음. [검색 장면](docs/elecpj-meta-search-scene-2968-20261223.md) · [이탈 대조](docs/elecpj-lan-leave-cpp-compare-2950-20261223.md)
  - [ ] **EL-9-33 실제 다른 PC 이름** (EL-9e4c6b2) [장치] — 완료 기준: 같은 LAN의 다른 PC 이름으로 Player 메뉴 입력이 동작한 두 창 관측. UV-5.
  - [ ] **EL-9-84 LAN 전투 종료(승패) 안내의 한국어 표시** [사용자] — EL-9-70에서 분리. 사제 포획·희생이 있어야 나오므로 자동 시험에서 건너뛴다(사용자 제한). 완료 기준: 두 실행본 LAN 전투의 승패 안내 한국어 화면 확인 기록과 누락 보완. UV-2.
  - <a id="el-9g"></a>**F. 판정·교차 접속·사용자 확인(옛 EL-9f·EL-9g, EV-8·EV-6·UV-2).** 교차 접속은 추가 확인이다(D-EL-6 서버 UDP 첫 bind 공유, CP1446~1447 반영 완료).
  - <a id="el-9f"></a>완료(EL-9-37, E2325): E1511 LAN 10행의 oldBase→base와 현재 제품 caller를 대조해 웹10행·Electron 담당3행 note에 개별 판정을 기록했다. 일반 LAN 반영과 기존 메타/재접속 잔여를 구분했으며 새 누락은 EL-9-42다. [근거](docs/elecpj-lan-delta-audit-2325-20261215.md). EL-9-40 사용자 확인 절차(E2936): [절차](docs/elecpj-lan-user-check-20261222.md)와 elecpj README에 적었고 같은 PC는 `elecpj/tools/set-lan-game-port.mjs`로 참가자 게임 포트를 바꾼다. 준비 중 `options.cfg`의 `gameServerPort`·`lanLobbyPort`·`lanServerAddress`를 읽지 않던 결함을 고쳤다.
  - 완료(교차 접속, E2952~E2983): EL-9-38·39 메타 검색 경로의 cpppj `R.exe`·`Netstorm.exe` ↔ elecpj 두 방향·두 순서(E2965, CPP launch 경로 멈춤은 CP-UDPREUSE-3 → CP1547) · 11.01 LAN 대기실 Host/Join 직접 교차(E2957) · EL-9-87 dotnetpj ↔ elecpj 대기실·전투 시작·신전·서버 인수/재접속·채팅(서버 채팅 중계 결함 수정 E2955)·송금·상대 서버 아래 건설/생산·DN 참가자 워크샾 생산(E2952~E2959·E2983; DN 생산 요청 채널 9는 DN 2.404 수정, DN `… is present` 안내 지속은 DN-MP-02-03). 도구 `elecpj/tools/smoke-lan-cross.mjs`·`cpp-lan-side.py`(E2962)·`smoke-meta-cpp-cross.mjs`. [메타 교차](docs/elecpj-meta-cpp-cross-2965-20261223.md) · [CPP 대기실](docs/elecpj-cpp-lan-cross-2957-20261223.md) · [DN 교차](docs/elecpj-dn-lan-cross-2952-20261223.md) · [DN 워크샾](docs/elecpj-dn-workshop-cross-2983-20261223.md)
  - [ ] **EL-9-88 메타 링 전투 Start 교차** [검증] **(E2969: 두 대 PC 필요로 재분류, UV-5)** 참가자는 방장 IP에 자기 `gameServerPort`로 접속하므로(원본·cpppj·elecpj 같음) 같은 PC의 두 앱(서로 다른 포트)으로는 Start 조건(참가자 0x2000)이 생기지 않는다. 준비 단추의 두 창 전파는 확인했다. [E2969](docs/elecpj-meta-start-2969-20261223.md) — EL-9-38·39에서 분리(E2965). 같은 메타 서버(CPP `R.exe` 또는 elecpj 내장 서버)에 들어간 cpppj·elecpj가 같은 링에 앉아 전투를 시작하고 양쪽이 전투에 들어가는지 본다. elecpj끼리의 메타 전투 Start 실제 창도 아직 없다(`smoke-meta-two.mjs`는 참가·옵션·이탈까지). 완료 기준: 링 참가·Start·양쪽 전투 진입 관측. UV-5(두 대 PC). 도구: `elecpj/tools/smoke-meta-cpp-cross.mjs`.
  - [ ] **EL-9-41 두 elecpj 실행본 LAN 전투 확인** (EL-9g1b) [사용자] — 완료 기준: 사용자 확인 결과와 지적 반영 단위 기록. UV-2. [절차](docs/elecpj-lan-user-check-20261222.md)
- [x] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 13건 모두 판정·기록해 닫았다(2026-12-22 정리에서 상위 완료 표시).
  - 완료: <a id="el-10b"></a>Edit·UCM 5건(NB07·08·14·24·33, EL-10a E2152~E2172) · NB31 해상도 재시작 뒤 로그인 잔류(EL-10b7 E2173) · EL-10-01 NB09 긴 길드 태그 메뉴(E2787) · EL-10-02 NB12 시작 중 입력(E2922) · EL-10-03 NB15 원격 애시드 회전(E2931, 좌표 검색 결선 결함 수정) · EL-10-04·EL-10-05 NB16·17 원격 벌프 줍기/내려놓기(E2930, 현행 미재현) · EL-10-06 NB30 호스트 종료 시 fort 보존(E2880) · EL-10-07 NB34 원격 HP 표시(E2925, 자연 교전의 원격 막대는 UV-2 사용자 확인). [NB08](docs/elecpj-user-campaign-product-2159-20261212.md) · [NB33](docs/elecpj-editor-ice-delete-fix-2172-20261212.md) · [NB31](docs/elecpj-lan-resolution-nb31-2173-20261212.md) · [애시드](docs/elecpj-lan-acid-rotation-2931-20261222.md) · [벌프](docs/elecpj-lan-carrier-2930-20261222.md) · [fort 보존](docs/elecpj-native-partial-loss-2880-20261222.md) · [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md) · cpppj [CP-MPBUG](LEFT_JOBS.md#mp-bugs)
- [ ] <a id="cpp-ai20-1571"></a>**20차 개선 AI(cpppj 1571·1572, 이식 완료 E3011·E3012·E3025).** 어려움 이상의 적 AI와 시험용 아군 AI만 개선 전략을 쓰고 편집·LAN은 기존 전략이다. 공유 웹 소스라 elecpj 전용 코드는 없다(WB-AI20-01·05·EL-AI20-01). cpppj 헤더의 가중치를 읽어 대조하는 시험이 있어 값이 바뀌면 먼저 실패한다. `installAllyAi`를 쓰는 도구의 아군 전개는 E3011 전과 다르며, 옛 오라클과 견주는 두 도구만 `allyPolicy: 'legacy'`로 고정했다. [cpppj 1571](docs/exe/cpp-ai-improved-1571-20261224.md) · [E3011·E3012](docs/webpj-elecpj-ai-improved-20261224.md)
  - [ ] **WB-AI20-02 실제 브라우저에서 상대하기** [사용자] — 1-1 아군 AI의 개선 전략 동작은 실제 Chromium에서 확인했다. 완료 기준: 어려움/아주 어려움으로 직접 겨룬 결과.
  - [ ] **EL-AI20-02 Electron에서 상대하기** [사용자] — 완료 기준: 싱글·스커미시의 어려움 이상 전투와, 편집 Test Battle에서 기존 전략이 유지되는지의 확인.
  - [ ] **WB-AI20-03 방어·초반 경제 개선** [보류] — cpppj [CP-AIDEF-1](LEFT_JOBS.md)(2026-12-24 사용자 답 "나중에 결정")을 따른다. 자율로 할 일이 없다. cpppj 전략이 바뀌면 `ai-improved-strategy.js`와 `raw-campaign-session-ai-improved.js`에 같은 변경을 옮긴다.
  - [x] **WB-AI20-04 개선 AI·대전 희생 모듈의 대응표 행 등록** [판정] — `ai-improved-strategy.js`·`ai-improved-director.js`·`raw-dais-multiplayer.js`가 `webpj/tools/port-map.mjs`의 `WEB_ONLY`에 임시로 있다. 완료 기준: cpppj 새 파일 6개와 짝지은 행 등록. [WB-PMAP-01](#cpp-1577-1580)과 함께 한다. **완료:** E3029.
- <a id="cpp-stage3-1568"></a>**cpppj 3차 마감(1560~1568) 전달 — 완료, 원격 수락만 새 항목으로.** EL-CP1562-1(원격 참가자 수락)은 2026-12-26 결정으로 [EL-RMT-02·03](#el-remote-players)이 맡는다.
  - 완료: EL-CP1563-1 메타→전투 초기 로그인 경합([E3009](docs/webpj-elecpj-meta-login-race-3009-20261224.md), 실제 시작은 두 대 PC) · EL-CP1564-1·EL-CM-DAIS-MP-1 LAN 희생 훅([E3010](docs/webpj-elecpj-dais-multiplayer-3010-20261224.md), 실제 LAN 희생은 [E3018](docs/webpj-elecpj-sacrifice-guild-input-3017-20261225.md); 계급 상승 안내는 보지 못함) · WB-CP1565-1 경고 공장·WB-CP1566-1 전투 메시지 kind 12~15([E3008](docs/webpj-elecpj-message-kinds-3008-20261224.md)).
  - 확인하지 못한 화면(E3017~E3019): 계급 상승 안내, 제단 업그레이드·스톰 파워 보상 선택, 길드 가입 신청·승인·탈퇴·해산. 두 대 PC나 사용자 LAN 확인(UV-2·UV-5) 때 함께 본다.
- **cpppj 1577~1579 후속(elecpj에도 적용):** 공유 소스 AI 자금 WB-CP1577-01~04·지원 문구 WB-CP1579-01과 메타 안내 창 EL-CP1579-01을 모두 마쳤다(E3027·E3029). 체크는 [3.6](#cpp-1577-1580)에 있다.
- [ ] **EL-11<a id="el-11"></a> 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - 완료: EL-11a 패키징 도구·배치(E1523, 고정 도구·`Netstorm.exe` 11.01·원본 PE 아이콘·자산509개·외장 fonts·Windows x64 실제 실행) · EL-11b1 Windows x64 bat(E1525, 입력/취소·한글/공백 경로 ZIP·압축 해제 실제 실행) · EL-11b2 Windows ARM64 bat(E1525, ZIP 생성·PE0xaa64 정적 검사) · EL-11e favicon·창 아이콘(E1524, 응답 바이트 동일·창16/32픽셀 차이0). [a](docs/elecpj-packaging-20261201.md) · [b1·b2](docs/elecpj-windows-distribution-20261201.md) · [e](docs/elecpj-icons-20261201.md)
  - 완료: EL-11c1 리눅스 x64 sh(E2185; `package-linux-x64.sh`·`package-linux-arm64.sh`의 인수·입력·빈 값 취소·기존 파일 보존, x64 압축 해제본의 WSLg 실제 메뉴·1-1·저장·종료0, `--no-sandbox` 미사용)와 사용자 지정 선착수 코드(E2270; 맥 `package-mac-arm64.sh`·`tools/package-mac.sh`, Linux ZIP `run-netstorm.sh` 이름공간 제한 안내, Windows 대역 검사까지). [Linux](docs/elecpj-linux-distribution-2185-20261212.md) · [E2270](docs/elecpj-deploy-scripts-2270-20261214.md)
  - 완료: **EL-11-03·04·05(E2351)** — Debian x64 새 ZIP(2,663항목, 실행 파일/도우미0755, ZIP 검사4/4·실행 도우미3/3), 실제 이름공간 제한의 실패133·한/영 안내와 root/4755 뒤 Wayland 메뉴·1-1·저장·종료0·커널 샌드박스, X11 아이콘 원본32픽셀 차이0·Wayland 장식, 기본 Wayland 숨겨진 창 대기 수정. setuid 공백 경로 한계는 EL-11-08(E2938 완료)이다. [근거](docs/elecpj-linux-verification-2351-20261215.md)
  - 완료(사용자 제보, E2437): 오래된 CRLF 글꼴 체크아웃 대신 매니페스트에 등록된 글꼴·허가문을 검증한 웹 공개 자산으로 동봉하도록 고치고 Windows x64 ZIP 생성·510개 자산 해시를 확인했다. [근거](docs/elecpj-package-font-bytes-2437-20261216.md)
  - 완료(E2935·E2938): EL-11-09 새 Windows x64 ZIP의 시작 순서·메뉴 전 커서·Edit 첫/재진입 로딩창([E2935](docs/elecpj-package-check-2935-20261222.md)) · EL-11-08 setuid 샌드박스 공백 경로(WSL 실제 이름공간 제한에서 종료133 재현, `run-netstorm.sh`가 폴더 이동 또는 시스템 도우미 설치를 안내하고 설치 뒤 `CHROME_DEVEL_SANDBOX` 지정, 공백·한글 경로 메뉴·1-1·저장·종료0·샌드박스 유지; AppArmor 등 배포판 정책과 이번 변경 뒤 Debian은 미확인) · EL-11-10 최신 Linux x64 ZIP(`6b165b81a`) 공백 경로의 기본·X11 메뉴·1-1·저장·종료0, `--no-sandbox` 없음, Python 검사7/7(Wayland stderr `SharedImage` 40줄은 영향 미관측·원인 미조사). [WSL](docs/elecpj-wsl-linux-2938-20261222.md)
  - <a id="wsl-linux"></a>**WSL 검증 환경(2026-12-22, HJOW-Athlon).** `Ubuntu-26.04`(WSL2·WSLg, 커널 6.18.58.1)가 2026-12-22에는 기동했으나 **2026-12-25 현재 가상 디스크가 없어 시작하지 않는다**(`ERROR_PATH_NOT_FOUND`, E3014). 아래는 복구했을 때의 절차다. 창 실행은 예외 호스트라 자율이되 `NETSTORM_USER_DATA`는 격리한다. nvm Node v24.21.0(`~/.nvm/versions/node/v24.21.0/bin`을 PATH 앞에; 비로그인 셸은 Windows `npm`이 잡힘)을 쓰고, `/mnt/h`에서 `npm ci`하면 Windows `node_modules`를 덮으므로 커밋 상태를 ext4(`~/`)에 복제해 `npm ci` 뒤 `./elecpj/package-linux-x64.sh`로 패키징·압축 해제한다(`/mnt/*`는 Linux 권한을 유지하지 않음). 이름공간 제한은 기본 없음(`user.max_user_namespaces=55597`)이라 `wsl -u root`의 시험용 이름공간 안에서만 재현한다(하네스 `extracted/e2938-wsl/harness/`, Git 제외). [기록](docs/elecpj-wsl-linux-2938-20261222.md)
  - [ ] **EL-11-01 Windows ARM64 실제 실행** (EL-11b3) [장치] — 완료 기준: ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인. UV-5.
  - [ ] **EL-11-02 리눅스 ARM64 실제 실행** (EL-11c2) [장치] — E2185에서 ZIP 생성·AArch64 ELF·무결성을 확인했다. 완료 기준: ARM64 장치의 압축 해제 실행 기록과 elecpj README의 Linux ARM64 사용법 보탬. UV-5.
  - [ ] **EL-11-06 맥 패키징/서명** (EL-11d1) [장치] — E2270 스크립트(11.01 표시 버전, 맥 번들의 버전·아이콘·arm64 검증, 대역 검사5/5·합성 번들1/1)를 macOS에서 실행한다. 완료 기준: 매개변수·저장 위치 입력·빈 값 취소·ZIP 생성, ad-hoc 서명과 외장 글꼴/아이콘 경로 확인. UV-5.
  - [ ] **EL-11-07 맥 압축 해제 실행** (EL-11d2) [장치] — 완료 기준: Apple Silicon에서 메뉴·미션·저장·정상 종료, 앱 아이콘 실제 표시 확인. UV-5.
- [x] **EL-12 보안·외부 접속(E2175~E2179, 최종 재감사 E2791).** CSP(실제 모드 iframe·Worker·캠페인 중 위반0, 인라인/eval 허용 제약 기록)·탐색/새 창·네 권한·외부 접속 문서와 <a id="el-12d"></a>최종 재감사(EL-12-01). 남은 기능이 새 IPC·권한·외부 접속을 바꾸면 그 부분만 재확인한다. [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [권한](docs/elecpj-permission-origin-2175-20261212.md) · [외부 접속](docs/elecpj-external-access-2179-20261212.md) · [재감사](docs/elecpj-security-reaudit-2791-20261218.md)
- [x] **EL-13 문서·기술 도움말(E1722·E2182~E2183).** EL-13a 실행 파일·도구 사용법(E2182; Windows x64 배포의 실행 파일은 `Netstorm.exe` 하나이고 로컬 서버는 게임에 내장, 개발·패키징·검사 도구) · EL-13b elecpj README 현행화(E1722; 현재 단계 줄은 README 최신화 때 갱신) · EL-13c TechnicalHelp2의 앱 내부 기술 도움말 대체(E2183; 영어·한국어 메인/미션 메뉴, 대응표 두 행 adapt, 웹 기존 메뉴 불변). 맥 ZIP 사용법은 E2270에서 README에 넣었고(macOS 실행 확인은 EL-11-06·07), Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다. [사용법](docs/elecpj-executables-and-tools-2182-20261212.md) · [기술 도움말](docs/elecpj-technical-help-2183-20261212.md) · [README](elecpj/README.md)
- [ ] **EL-14<a id="el-14"></a> 18차 향상된 에셋(2026-12-22 AGENTS `d8598ed8a` 등록).** dotnetpj 18차를 elecpj에 적용한다. 업스케일링 도구(17차)는 DN 전용이므로 DN이 만든 공용 묶음(`assets/enhanced/` 아래, manifest SHA 고정)과 공용 `options.cfg` 키를 그대로 쓰고, 원본 에셋도 함께 배포한다. webpj에는 넣지 않는다(AGENTS). 설계·위험 전문은 [계획](docs/enhanced-assets-plan-20261222.md), DN 진행은 [DN 3.6](LEFT_JOBS.dotnetpj.md#dotnet-asset-upscaling). 완료 기준: Options 「향상된 에셋 사용」의 켜기/끄기·저장·복구, 꺼짐의 기존 화면 불변, 켜짐의 대표 장면 대조, 모든 OS 패키지 동봉, webpj 배포물·번들 불변.
  - 완료: EL-14-01 공용 묶음 소비 설계·분리 경계(E2960) — 배치 `resources/app/enhanced/pack-2x/`(webpj 자산 밖)·메인 SHA 검증 `main/enhanced-pack-verify.js`·렌더러 NSEP 해독 `src/platform/enhanced-pack.js`와 시험 4건, 선행 DN-UPTOOL-1은 DN 2.382([형식 명세 3절](docs/enhanced-assets-design-20261222.md)). [E2960](docs/elecpj-enhanced-assets-consume-2960-20261223.md)
  - 완료: EL-14-02 표시 합성층·EL-14-03 옵션과 저장([E3015](docs/elecpj-enhanced-assets-display-3015-20261225.md), 합성 중앙값 12.5ms, DN↔EL 설정 교차 확인) · EL-14-04 배포([E3016](docs/elecpj-enhanced-assets-package-3016-20261225.md), Windows x64 압축 해제본의 두 상태와 손상 묶음 확인).
  - [ ] **EL-14-05 Linux x64 배포본의 두 상태 실행** [장치] (E3016에서 나눔) — 완료 기준: Linux x64 압축 해제본에서 `smoke-enhanced-assets.mjs` 통과. 이 PC의 WSL은 가상 디스크가 없어 시작하지 않는다. UV-5.
- [ ] **EL-15<a id="el-15"></a> AGENTS 19차 — 단독 실행 Node.js 서버(cpppj `R.exe` 대용, 2026-12-23 AGENTS `4d40ffaef`).** `elecpj/server/netstorm-server.cjs`가 내장 서버와 같은 본체(`elecpj/src/root/`)를 Electron 없이 띄운다. webpj 배포물에는 들어가지 않는다. 완료 기준: 세 판본 Client 접속, 정상 종료·포트 반납, 배포판·소스 배포판 포함과 각 OS 실행.
  - 완료: EL-15-01~05·07([E2987](docs/elecpj-standalone-server-2987-20261223.md): 진입 스크립트와 인자·사용자 자료 경로·신호 종료와 포트 반납·cpppj/elecpj 접속·사용법·분리 확인) · EL-15-08 dotnetpj Client 접속([E3001](docs/elecpj-node-server-dn-client-3001-20261224.md)) · EL-15-06 배포판 포함([E3014](docs/elecpj-standalone-server-package-3014-20261225.md): `run-server.bat`·`run-server.sh`, Windows x64 ZIP과 소스 배포판에서 시작·종료 확인). [사용법](docs/elecpj-standalone-server-usage.md)
  - [ ] **EL-15-09 Linux 배포본의 단독 서버 실제 실행** [장치] (E3014에서 나눔) — 완료 기준: Linux x64 압축 해제본에서 `./run-server.sh` 시작·`stop` 종료 0·포트 반납 기록. 이 PC의 WSL `Ubuntu-26.04`는 2026-12-25 현재 가상 디스크 파일이 없어 시작하지 않는다. UV-5.
<a id="el-single-play-check"></a>
- [x] **EL-SPV-1 Electron 실제 창 싱글플레이 승리·진행 저장 확인(2026-12-11 사용자 결정 등록, 상위 수에 세지 않음).** 개발 실행(EL-SPV-1a E2132)과 새 Windows x64 ZIP 압축 해제본(EL-SPV-1b E2134)에서 각각 새 격리 데이터의 1-1 아군 AI 자연 승리·`Saves/options.cfg` 완료값·별도 프로세스 재시작·실제 1-2 브리핑을 확인했다. 기본 자금·기술·난이도·규칙을 유지했다(E2131 아군 AI 시작 보존 확인). [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) · [ZIP](docs/elecpj-packaged-ally-victory-2134-20261212.md)
- **사용자 추가 요구 EL-LPRC-1~3(2026-12-06 등록, 상위 수에 세지 않음, EL-LPRC-1·2 완료 E1922~E1924·E2771, EL-LPRC-3 회전 버튼 실제 창 E2944).** 체크와 완료 기준은 [0.10](#long-press-right-click)에 있다. 웹 공유 입력 변환(WB-LPRC-2)·회전 버튼(WB-LPRC-4) 위에서 `options.cfg` 교차 호환과 편집기·메타맵·실제 창 경로를 확인한다.

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **2026-12-12 공통 사용자 결정: 생산 덱 유닛24개 초과 최소2열.** 네 판본 공통이며 원본과의 의도적 차이다. 웹·Electron은 [WB-DECKCOL-1·EL-DECKCOL-1](#wb-el-deck-columns)로 E2053~E2062에 완료했다. [공통 규칙](docs/production-deck-columns-20261212.md)
- **완료·확정된 지난 결정(경과는 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E1828 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828) 7.5절):** 2026-12-11 결정 3건([EL-SPV-1](#el-single-play-check) 등록·완료, EL-8b3a2b2c 두 창 검사와 함께 닫음, 길게 누르기 착수 순서) · EL-10b7 완료 기준(로컬 서버로 재현, “해당 없음” 판정도 완료, E2173) · D-EL-2 인트로 영상 당분간 제외(cpppj에는 있음, 웹 E1202 제외; 지시가 있으면 재검토) · D-EL-3 WebMCP 미지원 시 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)(E1515 지시, EL-7 E2021~E2028, [근거](docs/elecpj-webmcp-fallback-20261201.md)) · D-EL-5 첫 Edit 로딩창 우선(E1604~E1606, 두 열 목록은 원본 배치, [근거](#el-edit-first-load)) · AGENTS 남은 줄 해소(공통 규칙 대상에 elecpj 포함 `3d4fe4701`, ‘Netstorm.exe 외 실행 파일 사용법’은 cpppj·dotnetpj만 — elecpj는 로컬 서버 내장, 19차 단독 서버 스크립트의 사용법은 EL-15-05).
- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Electron E1721 정책을 유지했고 사용자 결정에 따라 CPP도 CP1446~1447에서 같게 고쳤다. 수정된 양쪽 실행본의 교차 실물 검사(EL-9-38·39)는 E2965에서 끝났다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가했다**(`port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, `[web-split]`, mp todo). LAN 재접속 분기는 EL-9 B 묶음(EL-9-11~16)에서 판정해 E2978에 행을 port로 닫았다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다. 2026-12-26 "일본어 글꼴은 NotoSansJP" 결정과도 맞는다.
- **D-EL-8·9 확정(2026-12-21 사용자 답변, E2826).** Capture는 **현행 WebM 저장 유지**, CreateHelpList는 **Electron에도 이식**한다. 두 선택은 더 이상 사용자 결정 대기가 아니다. HTML 구현은 EL-9-71, 기존 Capture 명령의 실제 창/파일 확인 누락은 EL-9-72로 추적한다. [결정/완료 기준](docs/elecpj-capture-helplist-decisions-2826-20261221.md) Capture 실제 검증은 E2855·HTML 이식/새 ZIP은 E2863에서 완료했다.
- **D11(공통): 조각 회전 대체 방안.** webpj·elecpj는 2026-12-22 우측 하단 회전 버튼으로 결정·구현했다(E2933, [0.10](#long-press-right-click)). cpppj·dotnetpj는 적용 지시가 없다. 후보 자료는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11), 결정 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)에 있다.
- **D-EL-10 확정(2026-12-24 사용자 결정):** 단독 서버는 배포 ZIP과 소스 배포판에 스크립트와 bat/sh 실행기를 넣고 사용자가 설치한 Node.js(`^22.13.0 || >=24.0.0`)로 실행한다. E3014에서 구현했다.
- **D-EL-11 확정(2026-12-26 사용자 결정): "elecpj LAN 서버가 다른 네트워크 참가자도 받음."** 구현은 E3028([EL-RMT](#el-remote-players))이다. 중계·시그널링 서버는 두지 않는다. cpppj `R.exe`의 기본값(받지 않음)과 달라진다.
- **EL-9-89 보류(2026-12-26 사용자 결정).** 채팅 줄 18픽셀은 맞추지 않은 채 둔다. [보류 목록](#on-hold)
- **D14(공통) 보류(2026-12-26 사용자 결정).** 영어·독일어 외 언어의 첫 실행 인트로. elecpj는 D-EL-2로 인트로 영상 자체가 없다. [D14](LEFT_JOBS.md#d14-intro-language)

## 8. 정리 기록

**2026-12-26 E3026 뒤 문서 정리.** 정리 전 원문(209,832바이트, SHA-256 `111377a3d0c052f338ed1dcae33cd1d81ee8eef56b5b5cc3a78f0bdd996d7c7d`, `61c2e53e0`)은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026)에 있다. 지난 정리(`de63e0338`) 뒤 WB는 E2986~E3026이다.

- **옮긴 것:** 머리와 0.1절의 날짜별 진행 문단·재개 지점, 끝난 순서 항목, `[x]` 항목에 남아 있던 착수 전 설명(0.18·0.20·0.21·3.6·3.7·7.4의 EL-9-19·90, EL-14, EL-15, cpppj 1547~1572 전달).
- **바로잡은 것:** E2985에 머물던 현황, 이식량(1,160행 → 1,193행)과 Electron 대응표(228행 → 239행), EL-15 "06 결정 대기"(E3014 완료), 끝난 검증 묶음 EV-14·EV-15·WV-4, "대응표 밖 56파일"(E3000에서 등록), cpppj에도 제단 결함이 있다는 문장(cpppj 1578에서 고침), 없는 이름 CP-AI20-T2(→ CP-AIDEF-1), 기동한다고 적힌 WSL, 정기 회귀 차수(2/3·0/4·0/8 → 5/3·5/4·5/8).
- **새로 넣은 것·나눈 것:** 2026-12-26 사용자 결정 네 가지, EL-RMT-01~08(EL-CP1562-1을 나눔), WB-CP1577-01~04, WB-CP1579-01, EL-CP1579-01, WB-PMAP-01, 보류 목록, EV-16·EV-17·WV-5.
- **재검사:** 웹 `port-map` exit0(판정 필요21행·새 파일6), Electron `port-map`·`boundaries`·`check-assets` 통과, 웹 번들 신선. 전체 회귀·앱 실행은 하지 않았고 제품 소스는 바꾸지 않았다.

이전 정리(2026-12-23 E2985 뒤)의 기록은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026) 8절과 그 앞 날짜별 보관본을 따른다.
