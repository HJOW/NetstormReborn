# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

**2026-12-22 `/goal` 재개(E2890: 소스 고정 Node26 전체 7,511/7,511 통과, [근거](docs/webpj-node26-regression-2890-20261222.md)). 아래 일시 중지 문장은 재개 전 기록이며 다음은 EL-9-64다.** 2026-12-22 사용자 요청으로 일시 중지했었다. 진행 중이던 E2889 최신 CPP 세 창 LAN 수집/최초 재생 차이까지 마감하고 문서·fixture·커밋을 보존했다. 실제 수집3/3·정상 종료0/0/0, 재생은 host begin Gump serial CPP868/JS832(차36)로 미완료다. [인계/재개 절차](docs/elecpj-current-cpp-lan-reference-2889-20261222.md). **재개 지시 전 새 작업·정기 전체·실제 창은 시작하지 않는다.** 재개 첫 일은 소스 고정 Node26 전체(예상7,511), 이후 EL-9-64 및 새 CPP 자료 대조다.

**현재 상태(2026-12-22 E2889 뒤, 사용자 요청 일시 중지).** webpj는 브라우저에서 플레이 가능하고 고정 cpppj 기준선의 이식 잔여0이다. **최신 5단계 난이도 변경은 E2817~E2821에서 공유 구현·웹 해금/저장·Electron 파일/새 ZIP 확인을 마쳤다([0.16](#difficulty-system-change)). 생산 비용은 E2827 웹·E2829 새 Electron ZIP에서 실제 경계/완공 확인을 마쳤다. AI 부족 자금 차단·업그레이드 정합/재시도·실제 경계/새 ZIP·자연 자동 생산은 E2844~E2854 완료했다.** 스커미시 시작 섬 후보 2건은 E2840에서 재현·제외했고, 그 밖의 웹 잔여는 DN 모딩 대조와 사용자 확인이다. elecpj는 개발 실행과 Windows/Linux x64 ZIP에서 플레이·편집·LAN 전투가 동작하며, 메타 장면의 남은 관측·같은 입력 재대조·재접속 전체 복원·멀티 버그·새 배포본 확인·다른 장치 확인이 남아 전체 목표는 미완료다. 최근 Electron E2888은4,055중4,040통과·LAN CRT15실패로 미완료다. 마지막 성공 정기 전체 회귀는 Electron E2868(소스 `fb867b2e4`, 4,023/4,023), 웹 Node22 E2885(`3ab34df31`, 7,509/7,509), 웹 Node26 E2883(`30b223911`, 7,508/7,508)이며 모두 통과했다. 이번 정리 전 전문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)에 있다.

**2026-12-21 최근 CPP 인계 등록.** 다음 착수 전에 [CPP1483~1546 후속 반영 목록](docs/cpp-recent-changes-handoff-20261221.md)와 [반영 체크](#cpp-recent-1546)를 먼저 읽는다. 최신 CPP 실행 기준은 제품1546/11.01이며 CP1530~1544는 검사 교정이다. 기존 WB/EL 제품·대응표 base·정기 검사 결과/차수는 그대로이고 실제 재반영은 미완료다.

<a id="resume-check"></a>

**재개 전 확인(2026-12-20 정리).**

- **결정(2026-12-22 사용자, E2926):** 과거 LAN 캡처 15건(e2233·e2238·e2247·e2250·e2251·e2252·e2253·e2254·e2254-zero·e2259·e2261·e2264·e2267·e2286·e2303)은 **폐기하고 현재 CPP 캡처로 대체**한다. 대체 정식 시험은 e2895·e2897·e2900·e2901·e2914·e2918·e2923·e2924다. **적용 완료(E2927, 사용자 '회귀 수정 후 적용'):** `cpp-runtime-crt-start.test.mjs`의 재생 목록에서 15건을 뺐다. 그 fixture 폴더는 관측 형식 파서·표 검사 등 다른 시험이 입력으로 계속 쓰므로 지우지 않았고(`.gitattributes`도 유지) 옛 캡처 분기 코드는 실행되지 않는 채로 남아 있다. 적용 뒤 현재 CPP 재생 8건(e2895·e2897·e2900·e2901·e2914·e2918·e2923·e2924)은 8/8 통과하고, **Electron 전체 4,061/4,061 통과(취소·skip·todo 0, 1,067초)로 정기 회차 성공을 센다.** 같은 전체에서 앞선 실행의 `메타 포인터` 회귀는 시험을 실제 메타 진입처럼 Multiplayer Options 모달을 먼저 반납하도록 고쳐(원문도 열린 모달이 메타 입력을 막는다) 해소했고, `cpp-runtime-title` Connect70 시험은 단독 3/3이라 전체 부하 때의 일시 실패로 본다(이번 전체에서는 통과).
- **회귀 결과(2026-12-22, E2926, 사용자 요청 1회 실행·실행 뒤 중단):** 웹 Node22 7,516/7,516 통과(Node26 7,511/7,511은 E2924 이전 실행). Electron 전체 4,076중 4,059 통과·17 실패(취소/skip/todo 0, 1,690초). 실패 17건은 ① 폐기 예정 옛 LAN 캡처 15건, ② 같은 계열의 옛 캡처 시험 `Connect70 캡처 뒤 전역 Host854·Peer71`, ③ **새 실패 `client-meta-pointer-frame.test.mjs`('메타 포인터는 실제 입력 큐·Gump 순서와 장면 수명을 따른다')**다. ③은 E2924에서 `webpj/www/netstorm.js` 캠페인 입력 루프에 더한 '현재 모달이 있으면 명령·ESC가 아닌 입력은 Gump로만 보낸다' 분기가 원인이다(그 분기를 뺀 7bc93e5 소스에서는 통과, 되돌려 확인). 메타 장면의 모달(`currentDialog`)이 열려 있을 때 메타 포인터 입력(`input.command`가 아닌 세계 입력)이 막힌 것으로 보인다. **다음 지시 때 할 일:** 이 분기를 CPP `UberGump::Event`처럼 '세계가 있고 메타 입력이 없는 장면'으로 한정(또는 `editor_->metaInput` 경로 제외)해 ③을 고치고 e2918 재생·웹 전체·Electron 관련 시험을 다시 확인한다. 이 회귀는 아직 고치지 않았다.
- **전체 실패 조사 중(E2874·E2876·E2882·E2888):** 실제4,053중4,032통과·21실패, 취소/skip/todo0. 일반 저장/재접속6건은 E2875에서 실제 시작 완료/입력 부모 전제로 교정했다(관련 Node26/22 각57/57). LAN15건의 과거 조기 저장 오라클과 현재 저장 차단 계약 차이는 미해결이다. E2876·E2882·E2888 재실행은 일반 전부 통과·LAN15실패이며 마지막 성공/차수는 유지한다. [첫 실패](docs/elecpj-regression-failure-2874-20261221.md) · [재회귀](docs/elecpj-regression-failure-2876-20261221.md) · [E2882](docs/elecpj-regression-failure-2882-20261222.md) · [최신](docs/elecpj-regression-failure-2888-20261222.md)
- **전체 실패 교정 완료(E2831~E2833):** Electron3,959중3,958통과·host-plan1실패다. E2826 결정 기록 때 두 todo host 행의 기존 출처/계획 표지가 빠졌다. E2831에서 기존 단언을 유지하고 두 행의 표지를 복원했다(관련5/5·관문 통과). Node26은 E2832에서7,437/7,437, Electron은 E2833에서3,959/3,959 통과했다. E2830 실패를 성공으로 합산하지 않는다. [실패 근거](docs/elecpj-regression-failure-2830-20261221.md)
- **기본값 교정 완료(E2824):** E2822의 snapshot 누락을 E2823에서 교정했고 Node26 전체7,435/7,435가 통과했다. Electron 전체도 E2825에서3,959/3,959 통과했다. 다음은 확정된 사용자 결정 기록 뒤 생산 비용 변경이다. 실패 회차를 성공 회귀/차수로 합산하지 않는다. [근거](docs/webpj-node26-regression-failure-2822-20261221.md)
- **첫 일:** 현재 정기 차수는 Electron12/3·웹 Node26 4/4·웹 Node22 3/8이다. 난이도·생산 비용과 E2830 대응표 교정 재회귀를 마쳤다. BYTE HP 수신은 E2834, 건설 실패 정리는 E2835 완료했다. 최근 변경 분류는 E2836 완료했다. Electron 전체는 E2842에서3,964/3,964 통과했다. 메타 번개 부모 조회는 E2838 완료했다. Node26 전체는 E2839에서7,444/7,444 통과했다. Node22 전체도 E2843에서7,467/7,467 통과했다. 다음은 [CPP 반영 체크](#cpp-recent-1546)의 준비 Core·삭제 억제·복구/방송 결선과 검사 계약, 각 판본 기존 1번이다. 2026-12-21 목표 추가 지시로 WB/EL AI 생산 자금 조사의 보류를 해제했다. E2844에서 부족 예산 배치를 재현했고 E2845에서 최종 배치 관문/재고 보존·가격 경계를 구현했다. Node26 전체는 E2846에서7,478/7,478 통과했다. E2847 실제 웹 스커미시의 적 AI 생산 경계6/6도 통과했다. Electron 전체도 E2848에서3,964/3,964 통과했다. E2849에서 업그레이드 중복 청구를 실제 재현·교정하고 브라우저 실제58h/완료도 통과했다. E2850에서 업그레이드 대기 중 지출/수신 재검사·중복/재시도와 실제 웹2/2를 마쳤다. E2851 새 Electron ZIP의 실제8/8·정상 종료0·오류/외부 요청0도 마쳤다. Electron 전체도 E2852에서3,964/3,964 통과했다. Node26 전체도 E2853에서7,491/7,491 통과했다. E2854에서 WB-AIPROD 자연 관측(웹1-1/1-3·새 ZIP1-3)까지 완료했다. E2855에서 새 ZIP의 Capture 실제 명령/화면·게임 소리 WebM3개·반복/실패/종료를 확인하고 캠페인에서 가려지던 오류 안내를 고쳤다. E2856 Node22 전체7,491/7,491도 통과했다. E2857에서 준비 Core 제품/생성자 수정을 완료했다(실제 두 PC 시작은 미완료). E2858 Electron 전체3,977/3,977도 통과했다. E2859에서 HTML 원문 스트림/직접 Show 기반 EL-9-73을 완료했다. E2860 fixture 등록1실패는 E2861에서 장부 보완했고 E2862 Node26 전체7,501/7,501이 통과했다. E2863에서 EL-9-71 일반 명령/파일·새 ZIP 영/한4회 생성·실제 오류/재시도까지 완료했다. E2864 Electron 전체3,995/3,995도 통과했다. E2865에서 EL-9-69·EL-8-07 여섯 행의 정적 판정을 마쳤다(EL todo0/partial47 유지). E2866에서 CPP1522 내용물 삭제 억제의 실제 두 Client/Session 재현·제품 수정·16조합을 마쳤다(실제 창 Drop은 미완료). E2867에서 CPP1527 독립 조회 reader와12검사를 완료했다. 시작 안내/복구 broker 결선·실제 경로는 미완료다. E2868 Electron 전체4,023/4,023도 통과했다. E2869 Node26 전체7,505/7,505도 통과했다. E2870에서 startup/실제 broker의 Inspect 연결·새 실행폴더 네 창의 부분 파일/영한 질문/No/Yes Apply 구분을 완료했다(정상 재접속 완료는 미포함). E2871 Node22 전체7,505/7,505도 통과했다. E2872에서 시작 완료 전 Native 저장을 재현·차단하고 실제 타이머 완료/Begin0 이후 저장을 검증했다. 실제 양끝 부분 상실/정상 시작은 미완료다. E2873에서 Ready/Begin·64h를 기존 Native 현재 연결 장치로 연결하고 실제 Native owner/공개 준비 API의5검사를 완료했다(원격 socket 배달은 미검증). E2874 Electron 전체는4,053중4,032통과·21실패(일반 저장/재접속6·LAN CRT15)로 종료했다. 실패 회차로 차수는 유지하며 기존 단언/입력 보존 상태에서 원인을 조사한다. E2875에서 일반6건의 실제 시작 타이머·게임 입력 준비를 교정하고 관련 Node26/22 각57/57을 통과했다. E2876 전체에서 일반4,039/4,039·실패0과 LAN15실패를 확인했다. 실패 회차로 차수는 유지한다. E2877 Node26 전체7,505/7,505도 통과했다. E2878에서 CPP1541 로그인/observer 계약을 실제 완료·부분 효과·전체64BYTE로 보강하고 웹32/32·EL12/12를 양쪽 Node에서 통과했다. E2879 새 실행폴더의 실제 양끝 정상 시작·64h·현재/체크포인트/디스크/재읽기 Core 일치와4정상 종료를 확인했다(EL-CP1528-1 완료). E2880에서 실제 Fort1/2·phase14·Begin0 호스트 상실의 기존/부재 파일 보존·비영 통계/재읽기·정상 대조3/3을 완료했다(EL-CP1526-1·EL-10-06/NB30 마감). E2881에서 CPP1515 Native 벌룬의 유한/NaN 부모·피해 거부와 CPP1537 순차 prefix/실제 PID·부모0 계약을 대조·보강했다(웹47/EL209를 양쪽 Node에서 통과). 룬 Pop/완공/304 통합과 나머지 계약은 미완료다. E2882 Electron 전체는 실제4,054중4,039통과·LAN CRT15실패로 일반 전부 통과·소스 불변을 확인했다. 실패 차수는 유지한다. E2883 Node26 전체7,508/7,508도 소스 불변으로 통과했다. E2884에서 실제 룬 생성/Pop/건설 Form 완료/Unpop·Repop/304 예약과 전송10→9 통합을 마감했다(웹73/EL5를 양쪽 Node에서 통과). E2885 Node22 전체7,509/7,509도 소스 불변으로 통과했다. E2886에서 CPP1544 마나25개 보호 CD 직접 대조·NB08 raw/실제 Tell 전체 목록·Present 정확1회를 마감했다(웹51/EL14를 양쪽 Node에서 통과). E2887에서 CPP1530/1540의 동일 앱 두 Session Template/장기 물리·실제 Session pin·외부 PID 생존/명시 반납을 보강했다(웹173/EL25를 양쪽 Node에서 통과). 전체 자식 소멸 순서/부분 실패는 미완료다. E2888 Electron 전체는 실제4,055중4,040통과·LAN CRT15실패로 일반 전부 통과·소스 불변을 확인했다. 실패 차수는 유지한다. E2889에서 최신 CPP 세 창 정상 시작/대기 수집3/3·정상 종료0/0/0과 새 정규 fixture102파일을 보존했다. 현재 재생은 host begin serial CPP868/JS832 차36에서 실패했다. 사용자 요청으로 이 단위까지만 마감·커밋 후 일시 중지한다. 재개 시 Node26 전체와 EL-9-64부터 남은 감사/오라클·기존 메타/LAN 작업을 잇는다. 다른 작업의 변경이 있을 수 있으므로 stage는 파일명을 지정한다.
- **전체 실패 교정 완료(E2860~E2862):** Node26 전체7,501중7,500통과·fixture 등록1실패다. E2859 새 검사의 독립 원본 `quick-help-list-html-x86.tsv`를 웹 fixture manifest에 등록하지 않았다. E2861에서 원본/단언을 유지하고 출처/소비자/해시 등록·관련29/Node22 9 통과를 마쳤다. E2862 전체7,501/7,501·실패0 재회귀도 통과했다. 첫 실패는 보존한다. [근거](docs/webpj-node26-regression-failure-2860-20261221.md)
- **미해결 원인:** ① E2805 웹 Node26 첫 실행에서 `webpj/tests/path-search.test.mjs` 파일 프로세스가 852초 동안 끝나지 않아 15분 제한에 중단됐다(단독·재실행·Node22는 통과, 원인 미확인; `20261218-107`이 `npm test`에 `--test-force-exit`를 넣은 것과의 관계도 확인하지 않았다. 그 뒤 E2810·E2816은 첫 실행에 통과했다. 재발하면 옵션을 뺀 실행과 비교한다, [E2805](docs/webpj-elecpj-regression-2805-20261219.md)). ② E2636 Electron 전체 첫 실행의 MCP 첫 페이지 빈 목록(7.4절 EL-7 하위 설명). ③ E2444 대기실 취소 뒤 같은 포트 재할당 Winsock 10048(EL-9-54).
- **유지되는 제한:** 편집기의 유닛·다리 실제 배치 시험은 사용자 지시로 금지(EL-8-03·04, UV-2), D11 조각 회전 대안은 사용자 보류, 실제 창은 예외 호스트(HJOW-Athlon 등)에서 자율이되 `NETSTORM_USER_DATA`를 격리한다. `extracted/` 미러·초안의 junction(`LinkType`)을 확인하고, 정기 전체 회귀 중에는 추적 소스 변경·번들 빌드·다른 전체 회귀·실제 창 실행을 겹치지 않는다.

**구조(2026-12-15 재편).** 남은 체크는 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(예 `EL-9-01`·`M4-03`)을 쓰고 검증은 [0.13 검증 묶음](#verification-bundles)(EV·WV·UV)으로 묶는다. 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 새 ID·묶음·상태로 찾는다.

- **시험 제한:** 사제 포획/희생·특정 적 공격·승리는 캠페인1-1~1-5·스커미시의 아군 AI로만 시험하고, 그 밖의 해당 구간과 편집기 유닛·다리 배치는 사용자가 직접 확인한다. 상세는 0.1절 ‘재개 시 유지할 조건’이다.
- **회귀 주기:** 현재 차수는 0.1 표, 세는 규칙은 0.5절 5번이다.
- **사용자 저장 루트(D13, 2026-12-15 정리 완료):** 실제 창·시험은 계속 `NETSTORM_USER_DATA` 격리 루트를 쓴다([기록](LEFT_JOBS.md#decisions)).

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 각 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 정리 전 전문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)과 그 앞 날짜별 보관본에 보존했다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** [재개 전 확인](#resume-check) → 0.1 현재 값·[다음 작업](#next)(자율 진행 순서·사용자 개입 목록) → [0.13 검증 묶음](#verification-bundles)·[옛 ID 대응표](docs/elecpj-task-id-map-20261215.md) → [7절 Electron 진행판](#elecpj) → 3.1 웹 잔여 확인 → 0.5 작업 절차. 진행 요약은 각 프로젝트의 실행·플레이 가능 여부와 원본과의 동일성을 구분한다.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-20 E2816)

**현재 위치(2026-12-20 E2816).** E2806~E2815는 사용자 제보·요청을 처리했다: 멀티플레이어 진입 뒤 화면의 한국어 문구(E2806)와 네 언어 LAN 문구(E2807), Edit 재진입 로딩창(E2808·E2809), 전체화면 시작 구간의 커서 정지(E2811), 시작 그림을 ‘클릭하여 시작’보다 먼저 표시(E2812), 로딩 화면의 게임 제목 제거(E2815). `high-dpi` 시험 결함을 고쳤고(E2813) 정기 전체 회귀 3종이 통과했다(E2814·E2816). 그 앞 E2796~E2805는 [최종 미션 엔딩](#final-campaign-ending)·[멀티플레이어 취소 복귀](#multiplayer-cancel-return)와 메타 서버 명령·전투 시작 수신이다. LAN 메타 시작 인계는 구현됐으나 서로 다른 두 PC 관측(EL-9-65)이 없고, E2396 재생은 NSInfo 이전 단계의 serial 36 차이(EL-9-64)로 아직 실패한다. 단위별 경과는 2절 표에 있다.

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 시작 그림·클릭하여 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로 진입과 스커미시, 최종 승리 엔딩(E2797)이 동작한다. 생산·건설·주문·게임 메뉴·승패 흐름·진행 저장, 길게 눌러 오른쪽 클릭(E1906~E1921)과 생산 덱 최소2열(E2053~E2056)을 연결했고, 미션 선택 직후 로딩 표시(E2544)와 퇴장 뒤 반복 오류 수정(E2546)도 반영했다. 지면 밖 사제를 만드는 시작 섬 후보2개는 E2840에서 재현해 제외했다([WB-SKM-01](#wb-skm)). | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 개발 실행과 Windows x64 ZIP에서 메뉴·미션·파일 저장·종료, 해상도/전체화면, FSR 1.0·안티앨리어싱·고해상도12개가 동작하고, Linux x64 ZIP은 WSLg(E2185)와 Debian Wayland/X11(E2351)에서 실행했다(setuid 공백 경로 EL-11-08·macOS 실행 남음). 1-1 아군 AI 자연 승리·진행 저장(E2132·E2134), Edit·Test Battle·시나리오 편집, User Made Campaigns, 내장 로컬 서버·LAN 대기실·실제 두 창 전투·재접속(E1991~E2020)·Players 목록, 로컬 MCP, 최종 승리 엔딩(E2798)을 쓸 수 있다. | 게임 코어는 웹 판정을 공유하고 파일·패킷·저장 자료는 CPP 관측과 대조했다. FSR 실제 메뉴·1-1 장면은 AMD에서 C++ 대비 RGB 오차0(E2192·E2760, SwiftShader 4K 차이는 백엔드 차이로 판정)이다. LAN 시작 장면은 같은 입력 재생으로 세 역할 전체 Session 일치(E2240)까지 왔으나 덤프 밖 전역 재생(E2396)·메타 장면의 남은 관측(EL-9-19·27·46·65·68)·재접속 전체 복원(11~16)·두 창 잔여·교차 접속(31·33~36·38~41·54), Electron 창의 CPP L2 픽셀 대조와 나머지 자연 완주가 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1·**3-3·3-4(2026-12-07 사용자 보고: 완주, 문제 없음)**, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련 기록 보완](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **현재 LAN 경계(7.4절 EL-9):** 모듈 port·CPP/Node 대조, 한 프로세스 두/세 제품 Client 검사(E1842·E1849·E1976~E1986)와 실제 두 창 관측(E1762 입장·E1991~E2020 Start/전투/재접속)을 구분한다. [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [두 창 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [두 창 재접속](docs/elecpj-packaged-resume-2020-20261212.md)
  - 완료 묶음은 2절 표와 7.3절 EL-9 행에, 남은 일과 착수 순서는 [elecpj 자율 진행 순서](#next-elecpj)와 [0.13 검증 묶음](#verification-bundles)에 있다.

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | **최신 제품1546/11.01**, 끝 커밋 `aa6cd9b98`, 게임 소스는 CP1529 `e1a3c421c`와 동일한 재빌드. 최신 ZIP2,139항목·기본 CTest5,494/5,494·실제 게임8/8 종료0. [CPP1483~1546 후속 반영 목록](docs/cpp-recent-changes-handoff-20261221.md)의 해시/범위로 비교한다. **웹 고정 기준선1313 `225553df`·기존 행별 base는 그대로**이며 CP1479까지의 소비 판정을 이후 전체 반영 완료로 확대하지 않는다. |
| 웹 대응표 | 1,160행, 대상1,007단위(port275·session732), partial/todo0·오류0(2026-12-20 `port-map` exit0). 제외153행은 Electron 범위로 추적한다. 판정 필요0행(① 자동6행)이며 대응표 밖53파일은3.6절에 있다. |
| Electron 대응표 | 228행: port124·adapt42·partial47·todo0·skip14·제외1(2026-12-21 E2865 `port-map --check` exit0·원천 일치). 이 검사는 원천 행 일치만 본다 — EL-9-69·EL-8-07의 여섯 행 정합은 E2865 완료했으며 partial과 이후 CPP 반영은 각 항목을 따른다. |
| 번들·자료 | 웹 커밋 번들6,174,265바이트(마지막 변경 E2873, 한도9.9MB, 2026-12-21 `bundle-fresh` 통과). 공개 자산511파일(E2827 TYPE2개 추가·E2840 미사용 fort2개 제외, 2026-12-21 `check-assets` 통과), 웹 fixture manifest1,352항목. Electron renderer·host는 Git 제외다. |
| 공유 경계 | 56파일·직접 throw28곳/15파일(E2237 집합 부모의 FIFO 제외 표지1개 해소·`boundaries` 재확인). 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| 정기 전체: Electron E2868 (`fb867b2e4`), 웹 Node22 E2885 (`3ab34df31`), 웹 Node26 E2898 (`d8e69f997`) | Electron 4,023/4,023 · Node22 7,509/7,509 · Node26 7,511/7,511 | Electron 12/3+EL-9-74·51·09·10(성공 회차 불가: 과거 LAN 캡처15건 실패 미결정)·Node22 3/8+4(E2890 이후 비회귀4단위, 8회 전 아님)·Node26 0/4.  [E2868](docs/elecpj-regression-2868-20261221.md) · [E2885](docs/webpj-node22-regression-2885-20261222.md) · [E2898](docs/webpj-node26-regression-2898-20261222.md) |
| 고정 시각 L2/L3 E1912 | 기존 메뉴·L2 9/9·허용 AI·튜토리얼 L3 5/5·캠페인16개 시작·대기16/16(WB-LPRC-3a). E1876의 기존 실패9건은 E1881~E1884에서 원인/허용 범위 집중 재생으로 마감 | 전 구간 재실행 아님 |
| E2052~E2815 단위별 집중 검사 | 단위마다 필요한 집중/연관·lint/build·웹 번들 일치·대응표/경계를 확인했다. 범위와 수치는 단위 문서와 보관본의 0절에 있다 | — |

마지막 성공 전체 검사는 실패·취소·미실행·todo0이다. 실패하거나 중단한 첫 실행은 정기 완료로 합산하지 않고, 전체 회귀 중에는 번들을 빌드하지 않는다. 과거 실패·중단 사례는 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 0.1절과 그 앞 보관본에 있다. 최신 집중 검사와 전체 회귀의 범위를 혼동하지 않는다.

<a id="next"></a>

#### 다음 작업

**재개 지점(2026-12-21 E2827).** 난이도는 E2821·WB-DIFF-03은 E2824 완료했다. E2827에서 공유 생산 비용과 웹 실제 경계/완공을 마쳤다. Node22 전체도 E2828 통과했고 E2829에서 EL-COST-1 새 ZIP 실제 확인을 마쳤다. Electron 전체 뒤 CPP 반영 체크를 이어간다. [최근 CPP 분류/체크](#cpp-recent-1546)와 두 프로젝트의 기존 순서는 이어서 처리한다. 그 뒤 착수 가능한 최근 CPP 수정/검사와 아래 순서를 잇는다. 각 기능의 기존 ID를 유지하고 같은 작업을 중복 구현하지 않는다. 이전 순서·재개 문단은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 0.1절과 그 앞 보관본에 있다.

- **실행 확인 기준:** 실제 게임·원본·cpppj·Electron 창을 띄우는 검증은 AGENTS 예외 호스트(10.0.0.15 vm-debian-codex·10.0.0.17 VM-W11-Codex·192.168.0.94 HJOW-Athlon)에서는 사용자 확인 없이 자율로 진행하고, 그 밖의 PC에서는 실행 목적·필요성을 설명해 사용자 확인을 받은 뒤 진행한다(`NETSTORM_USER_DATA` 격리는 어디서나 필수).
- **정기 전체 회귀(아래 모든 단계 사이에 끼움):** 최근 성공·차례는 0.1절 표만 기준으로 삼고 0.5절 규칙대로 센다(관측 도구·조사 단위도 비회귀 단위로 센다; 세는 방식 변경은 2026-12-15 사용자가 보류). 회귀만 한 단위(실패한 첫 실행·중단 포함)와 주기 정정은 세지 않는다. 다음 정기 회귀는 비회귀2단위 뒤 Electron/Node26·3단위 뒤 Node22다.
- 막히면 사유를 해당 체크에 기록하고 다음 번호로 넘어간다.

<a id="next-elecpj"></a>

**elecpj 자율 진행 순서**

- [x] **WB-DIFF-1~2·EL-DIFF-1 난이도 체계 변경(E2817~E2821).** 공유 계산·UI·해금 변경에 참여하고 cpppj와 호환되는 파일 저장·Reset All·새 배포 ZIP을 확인한다. 세부·완료 기준은 [0.16](#difficulty-system-change). 난이도와 아래 생산 비용 변경 뒤 [CPP 반영 체크](#cpp-recent-1546)의 착수 가능한 수정/검사와 기존 1번을 잇는다.
- [x] **추가 요청 5번: WB-COST-1·EL-COST-1 생산 비용 변경(E2827·E2829 완료).** Sun disc Thrower 300 → 200 SP, Stone Tower 400 → 300 SP. 난이도 변경 뒤 아래 기존 1번보다 먼저 진행한다. 세부·완료 기준은 [0.17](#unit-production-cost-change).
- [x] **WB-AIPROD-1·EL-AIPROD-1 적 AI 생산 자금 조사·차단(E2844~E2854).** 최종 예산 관문·업그레이드 중복/현재 잔액/재시도, 웹·새 Electron 경계8건과 자연1-1/1-3 생산/완공·음수 지갑 없음까지 완료했다. [세부](#ai-production-funds)

1. **메타 장면 잔여: EL-9-19 → 27 → 46, 두 창 관측 EL-9-68** — Rig float 경계, 항해 거절 안내 화면, NSInfo HUD 종단, 서버 명령 페이지·`Zsend` 왕복 관측이다. 시작 수신기·State7 정리·전체 저장(EL-9-21·29·30)과 정보창 송신(EL-9-25)은 E2800~E2802에 구현했다. 완료 기준: 각 항목 기준. [C 묶음](#el-9d)
2. **작은 보완과 정적 판정: EL-8-08(한국어 Edit 메뉴 문구) → EV-8의 앞부분 EL-9-69·EL-8-07** — 번역표·대응표를 고치고, 개발자 HTML 이식 EL-9-71은 E2863 새 ZIP에서 완료했다. EL-8-08 한국어 화면은 E2841 완료했다. Capture 실제 명령 EL-9-72는 E2855 새 ZIP에서 완료했다.
3. **같은 입력 재대조 EV-1: EL-9-74(EL-9-64 판정 완료) → EL-9-51 → EL-9-02~05** — serial 36 차이가 생기는 첫 단계를 판정한 뒤 E2396 재생과 나머지 전역(E2303·E2374·E2396 입력)을 대조하고, 관측이 없는 전역은 한 번의 새 C++ 수집으로 묶는다(E2258 범위 목록). [A 묶음](#el-9e3c1i) · [A-1](#el-9-nsinfo)
4. **EV-2 다른 시작·자연 저장 Deck·다른 Factory: EL-9-09 → 06·07·08·10** — 조합 범위를 먼저 정해 한 번의 새 C++ 세 창 수집 계획으로 묶는다. 3·4번이 닫히면 A 묶음이 닫힌다.
5. **재접속 전체 복원 EV-3(EL-9-11~15) → EV-8(EL-9-16)** — `UberReconnect.inc` 행 판정으로 옛 EL-9e3이 닫힌다. [A·B 묶음](#el-9e3c1i)
6. **실제 두 창 잔여 EV-5: EL-9-31·34·35·36·54·70과 새 배포본 EL-11-09** — E2809~E2815를 담은 새 ZIP을 먼저 만들어 개발/배포 두 실행 형태의 관측·판정을 기록한다(EL-9-35는 E2792에서 만료 5.05초·발견 0.17초를 관측했고 재송신 직접 계수가 남는다. EL-9-33 실제 다른 PC는 UV-5). [E 묶음](#el-9e4)
7. **cpppj 교차 접속 EV-6: EL-9-38·39** — 순서별 검색·입장·Start 결과. [F 묶음](#el-9g)
8. **사용자 확인 준비 EL-9-40** — 개발/배포 LAN 확인 절차를 단위 문서와 elecpj README에 적는다(→ UV-2).
9. **멀티 버그 EV-7: EL-10-02~05·07** — 선행인 cpppj의 원인 판정 [CP-MPBUG-1~5](LEFT_JOBS.md#mp-bugs)가 끝난 건부터 착수한다. [EL-10](#el-10b)
10. **종료 지연 원인 EL-5-01** — EV-5~EV-7 실제 창 종료 기록으로 원인을 구분한다(미재현만으로 완료하지 않음). [EL-5](#el-5)
11. **두 대 PC 메타 시작 인계 EL-9-65** — 서로 다른 두 PC(AGENTS 예외 호스트 VM 포함)에 접근할 수 있을 때 관측한다. 접근이 없으면 UV-5로 남긴다.
12. **Linux 공백 경로 EV-10: EL-11-08** — Debian 예외 호스트(vm-debian-codex)에서 샌드박스를 유지하는 경로 해결과 재검사(Windows PC에서는 못 한다). [EL-11](#el-11)
13. **끝난 자율 묶음:** EV-9(FSR·표시 품질)·EV-11(편집기 원본 대조)·EV-12(최종 보안 재감사; 이후 새 IPC·권한·외부 접속이 바뀌면 그 부분만 재확인)·EV-13(Electron 엔딩)·WV-2(공유 엔딩).

<a id="next-webpj"></a>

**webpj 자율 진행 순서** (고정 기준선 이식 잔여0)

- [x] **WB-DIFF-1~2 난이도 체계 변경(E2817~E2820 완료).** 최신 5단계 수치·숨김/해금·localStorage/Reset All을 적용하고 elecpj 공유 소스 회귀도 함께 통과시킨다. 세부·완료 기준은 [0.16](#difficulty-system-change). 난이도와 아래 생산 비용 변경 뒤 [CPP 반영 체크](#cpp-recent-1546)의 착수 가능한 수정/검사와 기존 1번을 잇는다.
- [x] **추가 요청 5번: WB-COST-1 생산 비용 변경(E2827 완료).** Sun disc Thrower 300 → 200 SP, Stone Tower 400 → 300 SP. 난이도 변경 뒤 아래 기존 1번보다 먼저 진행하고 elecpj 공유 소스도 함께 확인한다. 세부·완료 기준은 [0.17](#unit-production-cost-change).
- [x] **WB-AIPROD-1 적 AI 생산 자금 조사·차단(E2854 마감).** 공유 관문·웹/새 ZIP 경계·업그레이드 정합/재시도와 자연 자동 생산을 확인했다. [세부](#ai-production-funds)

1. **완료: 스커미시 시작 섬 후보 2건 판정 [WB-SKM-01](#wb-skm) (E2840/WV-3)** — 공유 실제 월드에서 재현해 두 후보를 제외했고 유지20후보의 사제 지면을 검사했다.
2. **공통 번역 반영 유지** — WB-L13-04 독일어2건은 공통1506 완료, 한국어LAN27문구1507·Knowledge 메뉴1508도 공개 자산 반영 근거가 있다. 최신 자산 재생성/EL 배포에서 값 보존을 확인한다([공통 목록](docs/cpp-recent-changes-handoff-20261221.md#runtime)). 완료된 번역을 새 미착수 구현으로 세지 않는다.
3. **정기 웹 전체 회귀** — 위 차례대로 Node26(4단위)·Node22(8단위)를 순차 실행한다(elecpj 단위도 센다). 완료 기준: 실패·취소·skip·todo0 결과를 0.1 표에 기록.
4. **공유 웹 소스 변경 관문** — elecpj 단위가 `webpj/www`를 바꿀 때마다 lint·`npm --prefix webpj run build`(번들 같은 커밋)·`port-map` 모듈 완전성·`elecpj-separation`·`bundle-fresh`를 통과시킨다. 완료 기준: 번들이 같은 커밋에 있고 `port-map` 오류0·exit0.
5. **cpppj 새 변경 판정** — CP1483~1546은 [WB/EL-CP1546-1~3](#cpp-recent-1546)으로 대조하고, 뒤 새 CP 소스도 웹①②③과 elecpj 판정을 남긴다. CP1479까지의 기존 판정/EL-8-07과 새 검토 범위를 구별한다. 완료 기준: `port-map` 판정 필요0행. [3.6](#cpp-delta)
6. **대응표 밖53파일 등록(다음 재기준선, elecpj 순서를 마친 뒤)** — `webpj/PORT_MAP.tsv` 행으로 등록·분류하고 고정 기준선을 새 cpppj 제품으로 옮긴다. 완료 기준: `port-map`의 ‘새 파일’0행과 행별 분류·판정 기록, 기존 완료율 분모와의 관계 기록. [3.6](#cpp-delta)
7. **DN–WB 모드 적합성 대조 WV-1(WB-MOD-02)** — DN MOD-2~4 결과(WB-MOD-01)가 나오면(dotnetpj 인계 담당, 현재 미착수) 같은 패키지·정규화 입력의 출력·RNG·수학 비트를 대조한다. 완료 기준: 일치 또는 계약 문서 판정. [3.7 14차](#modding-api) · [0.13](#verification-bundles)

그 밖의 webpj 잔여는 모두 아래 사용자 확인 묶음(UV-1·UV-3·UV-4)이다.

<a id="user-needed"></a>

**사용자 개입이 필요한 항목** (자동 검사 결과로 완료 처리하지 않는다)

- **재개·착수 시점**
  - 재개 상태 — 별도 지시가 없으면 [난이도 체계 변경](#difficulty-system-change)과 [생산 비용 변경](#unit-production-cost-change)을 진행한 뒤 [elecpj 순서](#next-elecpj)와 [webpj 순서](#next-webpj)를 잇되 [CPP 반영 체크](#cpp-recent-1546)를 함께 소비한다. AI 생산 조사는 별도 지시 전 보류다.
  - dotnetpj 모딩 착수 — WV-1(WB-MOD-02)은 DN MOD-2~4(WB-MOD-01)가 있어야 한다. dotnetpj의 14차 모딩은 착수 시점을 사용자가 정한다([dotnetpj 사용자 개입 목록](LEFT_JOBS.dotnetpj.md#user-needed)).
  - 기존 Windows PC의 WSL 복구 — 2026-12-15 사용자가 보류했다. Linux 검증은 Debian 예외 호스트에서 했고(E2351) 공백 경로 EL-11-08은 해당 Linux에서 진행한다.
- **결정**
  - D11 조각 회전 대체(WB-LPRC-4·CP-LPRC-5) — 사용자가 대체 방안을 정해 알려 줘야 착수한다. [0.10](#long-press-right-click)
  - 기본값 유지 중인 선택(D-EL-1 elecpj 번들 Git 미추적·Credits AI 문구) — 바꾸고 싶을 때만 지시하면 된다.
- **사용자 확인 묶음**(한 번의 세션에서 처리, 절차와 완료 기준은 [0.13](#verification-bundles) 표)
  - UV-1 웹 직접 플레이 — 공개 배포 주소 첫 방문(WB-UC-02, 로딩 → 시작 그림 → 클릭하여 시작 → 메뉴)으로 시작해 튜토리얼 후반(M4-01·02)·캠페인3-2·3-5(M4-03)·사제 훈련 ‘비밀’(M4-04)을 한국어로 진행하며 중간 안내 화면(M4-05)을 보고, 원본 F1·정보 패널의 마나 아이콘(WB-UC-01)과 사용자 제보 2건(전체 보내기·AI 에너지 부족 건설, [0.11](#user-reports-20261210))을 확인한다. 알려 줄 것: 미션별 완료 창·다음 미션 해제·저장과 지적 목록. [M4](#wb-m4) · [3.5](#wb-user-checks)
  - UV-2 Electron 직접 확인 — 편집기 유닛·다리 배치와 저장/재열기(EL-8-03·04, 2026-12-12 지시), 두 elecpj 실행본 LAN 전투(EL-9-41, EL-9-40 절차 준비 뒤), 전체화면 시작 구간의 실제 마우스 커서(E2811). 알려 줄 것: 배치·저장/재열기 결과와 LAN 입장·Start·전투·재접속 결과. [EL-8](#el-8b3b2) · [EL-9](#el-9g)
  - UV-3 문장 검수 — 한국어 문장·용어(M4-06)와 독일어·프랑스어·스페인어 모국어 검수(WB-L13-01~03), 일본어 LAN 문구(WB-L13-05). 네 언어의 LAN 27문구(E2807)는 AI가 작성했다. 알려 줄 것: 언어별 지적 목록. [3.9](#web-language-expansion)
  - UV-4 물리 표시·음향 — 60/120Hz 등 실제 모니터·모니터 이동/OS 배율·와이드 전투 육안·청취(M5-01~04), Electron 다중 모니터 재실행(EL-5-02)·다른 DPI/두 번째 모니터 선택/복구(EL-6-07). 알려 줄 것: 측정·확인 기록(현재 DISPLAY1 하나). [M5](#wb-m5) · [EL-5](#el-5) · [EL-6](#el-6)
  - UV-5 다른 장치 — 다른 물리 GPU 픽셀·성능(EL-6-03·05), 같은 LAN의 이름 있는 다른 PC(EL-9-33)와 서로 다른 두 PC의 메타 시작 인계(EL-9-65, 예외 호스트 VM 접근이 가능하면 자율), Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02), macOS Apple Silicon에서 `./elecpj/package-mac-arm64.sh`(E2270)와 압축 해제 실행(EL-11-06·07). 알려 줄 것: 장치별 실행·측정 결과. [EL-11](#el-11)
  - UV-6 최종 미션 자연 엔딩 — Final Confrontation을 직접 승리해 엔딩·메뉴 복귀·저장을 확인한다(EL-END-02, 웹도 같이 가능). 알려 줄 것: 화면·입력·저장 결과와 지적. [절차](docs/elecpj-final-ending-2798-20261218.md)
- **자료**
  - 10차 NB 자료 미확정14건(3.7절 10차) — 재현 자료·제보.
  - 지도·지형 회전2/3의 실제 원본 저장 사례(4절) — 해당 fort 자료.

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

전체 단계 요약은2절, Electron 완료 묶음은7.4절, 단위별 근거와 재개/중지·회귀 차수 이력은 날짜별 보관본의 머리·0.1·7.4절에 있다: [E2816](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)(정리 전 전문, E2806~E2816 포함)·[E2805](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805)(E2796~E2805)·[E2756](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)(E2426~E2756)·[E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)(E2321~E2425)·[E2320](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320)(E2290~E2320)·[E2289](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2289)(E2249~E2289)·[E2248](LEFT_JOBS.webpj.old.md#archive-webpj-20261214-through-wb04-e2248)(E2196~E2248)·[E2195](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195)(E2190~E2195)·[E2189](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189)(E2052~E2189)·[E2051](LEFT_JOBS.webpj.old.md#archive-webpj-20261212-through-wb04-e2051)(E1906~E2051)·[E1905](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)(E1887~E1905)·[E1886](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886)(E1874~E1886)·[E1873](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1873)(E1864~E1873)·[E1863](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)(E1829~E1863)·[E1828](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828)(E1825~E1828)·[E1824](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1824)(E1820~E1824)·[E1819](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819)(E1817~E1819)·[E1816](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1816)(E1773~E1816)·[E1772](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)(E1760~E1772)·[E1759](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759)(그 이전). 각 보관본 머리의 소개 문단이 그때 옮긴 범위를 적고, 이전 보관본은 같은 문서의 날짜별 앵커에서 이어진다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-20 재검사에서도 고정 기준선 `225553df` 대상의 partial/todo는 **0단위 / 0줄**이다(대응표 오류0). 기준선 이후 CPP 변경은3.6절에서 따로 판정한다. 튜토리얼 조건 안내·출력 프레임·모딩·[길게 눌러 오른쪽 클릭](#long-press-right-click)(D11 보류분 제외)·[생산 덱 최소2열](#wb-el-deck-columns)·[최종 엔딩](#final-campaign-ending)은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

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
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·12·15차와 13차6개 언어 구현·자동 검증 끝, 11차는 최신5단계 E2821 완료, 8·9차 웹 제외 → elecpj) | 0 / 0 | 4차 와이드 종합(=M5-03·04)·12차 후보 판정 E2840 완료·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인·13차 독일어 오역 교정(WB-L13-04)·14차 DN 적합성 대조 |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

고정 기준선 `225553df`의 대상1,007단위는 **port 이상1,007(100%; port275·session732), partial/todo0**이다(2026-12-20 재확인). 제외153단위(멀티73·Edit42·호스트37·구판1)를 합쳐 대응표는1,160행이다. 제외153단위와 cpppj root57단위·LAN 분할18단위(`UberReconnect.inc`·`ClientCampaignTransport.cpp`·`NativeLoginPacketReceivers.cpp`·`NativeGameplayPacketReceivers.cpp`·`NativeConstructionPacketReceivers.cpp`·`NativeCarrierPacketReceivers.cpp`·`RawSurfaceStorage.cpp`·`RawProcessHostStorage.cpp`·`SquidFormDispatch.cpp`·`RawSquidDestroy.cpp`·`RawSurfaceReward.cpp`·`RawSurfaceDepend.cpp`·`RawSurfaceGump.cpp`·`RawSurfaceContent.cpp`·`GumpFormHost.cpp`·`DependFormHost.cpp`·`ContentFormLifetime.cpp`·`SquidDestroyLifecycle.cpp`)는 Electron 대응표228행으로 추적한다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이고 오라클 일치의 의미는 아니다(`oracle`0). [판정 근거](docs/webpj-port-map-session-20261123.md)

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

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. 시작 순서는 로딩(게임 제목 없음, E2815) → 시작 그림 세 장 → ‘클릭하여 시작’ → 메인 메뉴다(E2812, 2026-12-20 사용자 요청; AGENTS의 ‘메인 메뉴 전 클릭하여 시작’은 유지). [시작 순서](docs/webpj-start-title-before-click-2812-20261220.md) · [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 실제 Chrome 탭의 원본 아이콘을 시각 확인했고 웹/공통 ICO 바이트 동일과 원본 PE 동일성(E894)을 유지한다. [웹 근거](docs/webpj-favicon-20261119.md). elecpj도 원본 ICO를 favicon·Windows 창에 연결했고 실제 응답 바이트·창16/32픽셀 차이0·제목 표시줄을 확인했다([EL-11e](docs/elecpj-icons-20261201.md)). 실행 파일 PE 아이콘은E1523 EL-11a다.

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="wb-el-deck-columns"></a>

- **생산 덱 최소2열(2026-12-12 공통 사용자 결정, 완료 E2053~E2062):** 유닛 항목 24개 초과 시 최소2열을 보장한다(네 판본 공통, 원본1열을 개선한 의도적 차이, cpppj는1465). 웹 WB-DECKCOL-1·Electron EL-DECKCOL-1이다. 공유 `inventory-gump.js`는 `minimumTwoColumns`(유닛 덱만)를 쓰고 Electron 편집 다리 칸 동기화(`syncBridgeSlots`)는 유지한다. 세부는 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 0.6절. [공통 규칙](docs/production-deck-columns-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) · [일반 게임](docs/elecpj-solo-login-deck-2062-20261212.md)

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

### 0.10 사용자 추가 요구 — 길게 눌러 오른쪽 클릭(WB-LPRC-1~4·EL-LPRC-1~2, 2026-12-06 등록·WB-LPRC-1~3·EL-LPRC-1·2 완료 E1906~E2771)

**2026-12-06 사용자 요청(네 판본 공통).** 오른쪽 버튼을 쓸 수 없는 환경(터치스크린 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 기본 켜짐, 기준 기본1.5초·0.5초 단위1.0~3.0초이며 설정은 메인 메뉴 Options에만 둔다(게임 중 Options 제외). 대상은 ① 월드(편집 포함, elecpj는 메타맵도) 객체 ② UI 오른쪽 클릭이고, ③ 조각을 든 상태의 회전은 변환하지 않으며 대체 방안은 사용자 결정까지 보류한다(D11, [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)). 오른쪽 대상 위 왼쪽 누름은 판정 동안 보류했다가 뗄 때 실행한다(사용자 수용). 확정값(키 `longPressRightClick`·`longPressRightClickMs`·이동 허용치8논리픽셀 등)과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절에 있다. 남은 것은 D11 보류 WB-LPRC-4뿐이다.

- **완료(E1906~E1924).** WB-LPRC-1 설정·메인 Options · WB-LPRC-2 Pointer Events 변환(WebMCP 합성 DOM·직접 큐는 변환하지 않음) · WB-LPRC-3 검증(고정 시각 L2/L3 E1912, 월드12종·UI3종 실제 세 입력) · EL-LPRC-1 `options.cfg` 양방향·실제 창 Reset All. 자연 생성 크리스탈·실물 모바일/iOS 터치는 M5 사용자 확인이다. 세부와 체크 원문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 0.10절. [설정](docs/webpj-long-press-settings-1906-20261211.md) · [물리/폴링](docs/webpj-long-press-input-1910-20261211.md) · [회귀](docs/webpj-long-press-regression-1912-20261211.md) · [Electron 설정](docs/elecpj-long-press-options-1922-20261211.md)

- [ ] **WB-LPRC-4 조각 회전 대체(D11 보류 — 사용자 결정 통보·CP-LPRC-5 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)과 같다(elecpj는 공유 소스로 포함).
- [x] **EL-LPRC-2 Electron 전용 경로(E1923~E1924·E2771).** 편집기·직접 큐(2a)와 메타맵(EL-LPRC-2-01, 실제 내장 서버의 바다 항해·챌린지 링·참가자 섬에서 우클릭과 같은 메뉴·빈 바다 판정 누락 수정) 실제 창 확인을 마쳤다. [직접 큐](docs/elecpj-long-press-direct-queue-1923-20261211.md) · [편집기](docs/elecpj-long-press-editor-1924-20261211.md) · [메타맵](docs/elecpj-meta-interaction-2772-20261218.md)

<a id="user-reports-20261210"></a>

### 0.11 사용자 제보 2건 — 전체 보내기·AI 에너지 부족 위치 건설 (WB·EL, 2026-12-10 등록, E1875~E1884 완료)

**2026-12-10 사용자 제보(webpj에서 확인)와 결과.** ① 다른 플레이어에게 스톰파워를 보내는 메뉴 중 "전체 보내기"(All)가 동작하지 않았다. ② 적 인공지능이 에너지 공급원(제네레이터·신전 등)이 부족한 위치에도 건설했다. 코드 경로·재현 틀·완료 기준은 [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)을 따른다. cpppj 쪽은 [CP-SENDALL·CP-AIPOW·CP-MODSP-1](LEFT_JOBS.md#user-reports-20261210)(CP1458~1462 완료), dotnetpj는 DN-SENDALL-1·DN-AIPOW-1·2를 2.292·2.293에 마쳤고 MOD 사본 DN-MODSP-1이 남았다([DN 0.9](LEFT_JOBS.dotnetpj.md#user-reports-20261210)). 체크별 원래 범위·완료 기준 원문은 [E1886 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886) 0.11절에 있다.

- 완료: WB-SENDALL-1·2(E1875; 미션 All 항목 `Tell` 인자의 정적 토큰 `0x005cad98`을 해석하지 않은 웹 이식 결함) · WB-AIPOW-1·2(E1876; 저장 후보 실행의 최종 에너지 재검사, CP1460과 같음)·3(E1878; D12 `raw-ai-collectors.js` `placeInHome`) · WB-MODSP-1(E1880) · WB-L3-1(E1881~E1884; 고정 시각 L3 기존 실패9건의 재생 구간 고정) · EL-SENDALL-1·EL-AIPOW-1(E1877)·2(E1879)의 실제 창 확인. 세부는 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 0.11절. [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [저장 후보](docs/webpj-ai-energy-recheck-1876-20261210.md) · [Electron 확인](docs/elecpj-user-reports-1877-20261210.md)
- 남은 한계: 사용자 제보 장면 자체는 재현하지 않았다(E1876 기록). 2026-12-11 사용자가 웹에서 직접 확인하기로 했다(결과를 받으면 새 단위로 판정한다). CP1460·1461 에너지 검사로 AI 결정론 결과가 원본과 달라지는 것은 승인된 차이로 기록한다(공통 계약). WB-L3-1에서 자동 재생하지 않은 튜토리얼 후반(공격/포획·희생·승리)은 3.1절 M4 사용자 확인이다.

### 0.12 사용자 제보 — 왼쪽 덱 하단 외관 차이 (2026-12-14)

- [x] **EL-DECK-VISUAL-1은 dotnetpj 결함으로 판정·DN에서 수정(2026-12-14), WB·EL 코드 변경 없음.** 문제가 보인 창은 병행 중이던 DN 시험 실행이었다([DN-DECK-VISUAL-1·2](LEFT_JOBS.dotnetpj.md#dn-deck-visual), [분석 문서](docs/elecpj-hud-minimap-diagnosis-2289-20261214.md#dn-finding)). 67h HUD 재생성 뒤 다시 도킹하지 않는 것은 cpppj `InstallHud`와 같아 결함으로 두지 않는다(실제 67h 화면 대조는 안 함).

<a id="verification-bundles"></a>

### 0.13 검증 묶음과 새 작업 ID (2026-12-15 E2320 뒤 정리)

남은 체크는 **깊이 2단계**(상위 `EL-n`·`M4`·`WB-…` 또는 M5 목록 → 작업 항목)와 **평면 ID `<상위 ID>-NN`**(상위마다 두 자리 일련번호, 다음 빈 번호로 추가)으로 적는다. 항목 표지는 [구현]·[검증]·[판정]·[문서]·[사용자]·[장치]이고, 검증은 아래 묶음에 모아 **같은 실행 환경·도구·입력으로 한 번에** 확인한다. 묶음 실행 중 결함이 나오면 해당 항목에서 고치고(구현 단위로 셈) 같은 묶음 입력으로 다시 확인한다. 옛 ID(`d2a3c2c2c2b`·`i3a2d2b2b3c3b2b3b2b2b9`·`EL-9e3c1i`·`EL-6a1b8b1`·`EL-9e4c6b2` 등)는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 새 ID·묶음·상태를 찾는다. 실제 게임·원본·cpppj·Electron 창 실행은 AGENTS 확인 규칙(예외 호스트는 자율)과 `NETSTORM_USER_DATA` 격리를 따른다.

**자율 검증 묶음(EV: elecpj, WV: webpj)**

| 묶음 | 포함 항목 | 한 번에 할 절차(도구) | 완료 기준 | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| EV-1 같은 입력 재생·나머지 전역 | EL-9-01(E2323)·43~45·47~50·52(완료)·EL-9-02~05·46·51·64(남음) | 실제 C++ 세 창 입력 fixture(원격 수입 `elecpj/tests/fixtures/cpp-lan-socket-input-e2303`, 표면 목록 `cpp-lan-socket-input-e2374`, 청크 `cpp-lan-socket-input-e2396`; 수집 `elecpj/tools/cpp_remote_income.py`, 보존 `pack-cpp-lan-socket-fixture.py`의 `--client-globals`·`--game-aux*`·`--session-event`·`--income-allocation` 등 관측)를 `elecpj/tests/cpp-runtime-crt-start.test.mjs`의 JS 세 Client 재생으로 끝까지 진행하고, 같은 begin/settled 관측 시점에서 Gameplay·표면/청크·State/Registry·Player/Fort/UI 전역과 Gump 보고(`cpp-lan-gump-reports-e2396`)를 함께 비교한다. 관측이 없는 전역은 C++ 수집 관측을 늘린 한 번의 재수집으로 묶는다. NSInfo HUD는 제품 공장까지 옮겼으나(E2541~E2574) E2396 재생 host begin serial은 JS832/C++868로 실패하며 차이는 NSInfo 생성 이전 단계부터 있다(E2563~E2568). EL-9-64로 첫 차이 단계를 판정한 뒤 EL-9-51로 다시 대조한다 | 전체 Session·관측 전역·Gump 보고 차이0 또는 원인 판정과 필요 전역(E2258 범위 목록)의 같은 입력 대조 기록(차이 임의 보정·성공 주입 없음) | 없음(진행 가능) | 자율 |
| EV-2 새 C++ 세 창 수집: 다른 시작·자연 Deck·Factory 조합 | EL-9-06~10 | EL-9-09로 조합을 정한 뒤 다른 시작 상태(첫 SP 읽기/쓰기 순서)·항목 있는 자연 저장 Deck·Factory/상태 조합을 한 번의 새 실제 C++ 세 창 수집 계획(`capture-cpp-lan-scene.py`·`finish-cpp-lan-scene.mjs` 전체 장면, `cpp_remote_income.py` 계열 입력 수집)에 넣고 같은 입력 JS 재생으로 대조한다 | 항목별 무시0/차이0 또는 원인 판정(합성 Deck 없음) | EV-1(재생 경로·관측기 확정) | 자율 |
| EV-3 재접속 세 Client C++↔JS | EL-9-11~15 | 호스트 끊김→선출 인수/원격 재입장 장면을 실제 C++ 세 창에서 MOD 끔/켬 두 구성으로 수집하고(초안 `extracted/lan-battle-reconnect-three-draft-1903.mjs`를 i3a1 시간 소켓 검사와 합침) 같은 입력 JS 세 Client로 재생한다 | 항목별 차이0 또는 원인 판정, 포트/수명 반납(차이 임의 마스킹·성공 주입 없음) | EV-1의 재생 장치, EL-9-13은 EL-9-17 | 자율 |
| EV-4 실제 로컬 TCP 메타 두 앱 | EL-9-19·27·46·65·68과 EL-9-70의 메타 화면(17·18·20~26·28~30·55~63·EL-LPRC-2-01은 완료) | 내장 서버의 개발/배포 두 앱으로 서버 명령 페이지·`Zsend` 왕복·항해 거절 안내·NSInfo HUD 종단을 한 세션군에서 관측한다(`smoke-multiplayer-lobby.mjs`·`packaged-test-session.mjs` 계열 실제 창 도구). 시작 인계(EL-9-65)는 서로 다른 두 PC가 필요하다 | 항목별 기준과 Client 종료0·포트 반납 | EL-9-19·27 구현 | 자율 |
| EV-5 실제 elecpj 두 창 LAN 잔여 | EL-9-31·34·35·36·54·70·EL-5-01·EL-11-09(EL-9-71·72·73은 E2863·E2855·E2859 완료, EL-9-32·42는 E2753·E2751/2752, EL-9-66·67은 E2796 완료) | 개발/새 배포 두 실행본(`smoke-lan-battle-start.mjs`·`packaged-test-session.mjs`·`native-test-window.mjs`)으로 검색34/35 재송신·만료·실패·중복·재시도, Start 직후 Fort 준비 순서, 전투 중 주문 자연 획득, 대기실 취소 뒤 같은 포트 재할당(E2444 Winsock 10048), 새 ZIP의 시작 화면·전체화면 커서·Edit 재진입 로딩창과 한국어 문구를 관측하고 모든 종료 시간을 기록한다 | 항목별 기준. EL-5-01은 EV-5~EV-7의 실제 창 종료 기록으로 원인 구분 | 없음 | 자율(HTML·Capture 추가 검증 완료) |
| EV-6 cpppj 교차 접속 | EL-9-38·39 | 현재 CPP 제품 R.exe/Netstorm.exe(격리 사용자 자료)와 elecpj 내장 서버/Client를 서버 선기동·Client 선기동 두 순서로 교차한다 | 순서별 검색·입장·Start 결과 | EV-5(검색 마감) | 자율 |
| EV-7 멀티 버그 재현·수정 | EL-10-01~07 | NB별 재현 시나리오를 두 창(필요하면 C++ 대조)으로 한 번에 수집해 재현/미재현을 판정하고 결함은 고친 뒤 같은 시나리오를 다시 실행한다. 공격·포획 등 사용자 제한 검사에 걸리는지 먼저 확인한다 | 건별 재현/수정 검사 | EL-9 A~E 묶음 | 자율 |
| EV-8 대응표 정적 판정 | EL-9-16(EL-9-69·EL-8-07은 E2865, EL-9-37은 E2325, EL-8-05는 E2758 완료) | `npm --prefix elecpj run port-map`·Electron 대응표 base/note·단위 문서의 행별 판정(창 실행 없음) | 행 판정 기록 | EL-9-16만 EV-3 뒤 | 자율 |
| EV-9 FSR·표시 품질(이 PC AMD) | 완료(E2759·E2760) | C++ FSR 검사기(`elecpj/tools/fsr-image-oracle`)와 `compare-fsr-image.py`·`probe-fsr-gather.mjs`로 SwiftShader 4K 잔여·다른 실제 장면을 대조하고, 같은 실행 묶음에서 `smoke-fsr-mission-frames.mjs`로 전투 장면 연속 프레임, 별도 프로세스 WebGL2 미지원 시작은 E2407에서 완료했다 | 항목별 기준(임의 마스킹·표시 호출 횟수만의 합격 없음) | AA 항목은 EL-6-08·09 구현 | 자율 |
| EV-10 Linux 실행 | EL-11-03~05 완료(E2351)·EL-11-08 남음 | Debian에서 새 ZIP·Python7/7·실제 이름공간 제한/실패133·두 권한 조치 뒤 기본 Wayland 실행·X11 아이콘 차이0을 확인했다. 남은 것은 setuid 도우미의 공백 경로 제약 해결·같은 제한에서 재검사다 | 각 확인 기록(`--no-sandbox` 우회 없음) | Linux 실행 환경 있음, 호스트/시험 데이터 격리 유지 | 자율 |
| EV-11 원본 10.78 편집기 관측 | EL-8-01·02(완료, E2790 일치 판정) | 원본 편집기(`originals`, analyzeManager 또는 직접 조작, 격리 사용자 자료)를 같은 맵·위치로 한 번 띄워 간헐천 저장 소유자/중립화와 회복 주문 저장/로딩을 함께 관측하고 Electron 쪽 `smoke-editor-geyser.mjs`·`smoke-editor-spell.mjs` 결과(E2138~E2144)와 비교한다 | 일치 또는 차이 판정 | 없음 | 자율(예외 호스트) |
| EV-12 최종 보안 재감사 | EL-12-01(완료, E2791) | CSP·IPC/preload·권한·외부 접속 문서를 다시 감사하고 E2175~E2179 실제 창 검사(`smoke-csp-policy.mjs`·`smoke-navigation-policy.mjs`·`smoke-permission-policy.mjs`)를 재실행한다 | 최종 감사 기록 | EL-6·8·9·10·11의 남은 자율 항목 | 자율 |
| EV-13 Electron 엔딩 경로 | 완료(EL-END-01, E2798) | 개발·새 Windows x64 ZIP에서 4:3·16:9·16:10·FSR·전체화면, 확인·종료 입력, 파일 저장·재실행(`smoke-final-ending.mjs`) | [E2798](docs/elecpj-final-ending-2798-20261218.md) | CP-END-1·2, WB-END-01 | 자율 |
| WV-1 DN–WB 모드 적합성 대조 | WB-MOD-02 | DN 결과와 공통 적합성 입력(`shared/modding/v0/conformance`)의 정규화 출력·RNG·수학 비트를 대조한다 | 일치 또는 계약 문서 판정 | WB-MOD-01(DN MOD-2~4, 착수 시점 사용자 결정) | 자율(선행 뒤) |
| WV-2 공유 엔딩 경로 | 완료(WB-END-02, E2797) | 단위5·Chromium e2e7(영/한 × 3화면비)·웹/Electron 전체·lint·번들·대응표 관문 | [E2797](docs/webpj-final-campaign-ending-2797-20261218.md) | CP-END-1·2, WB-END-01 | 자율 |
| WV-3 스커미시 시작 섬 후보 | WB-SKM-01 | 후보 22개의 월드 생성을 Node 검사로 돌려 사제 시작 칸과 지면을 확인한다(창 실행 없음) | 후보별 재현/미재현 기록과 필요한 수정·검사 | 없음 | 자율 |

**사용자 확인 묶음(UV: 사용자·물리 장치, 자동 검사로 완료 처리하지 않음)**

| 묶음 | 포함 항목 | 한 번의 세션에서 할 일 | 알려 줄 결과(완료 기준) | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| UV-1 웹 직접 플레이 | WB-UC-02·M4-01~05·WB-UC-01·0.11 제보 2건 | 공개 배포 주소를 처음 방문해 시작 화면(로딩 → 시작 그림 → 클릭하여 시작)을 보고, 한국어로 튜토리얼 후반·캠페인3-2·3-5·사제 훈련 ‘비밀’을 진행하며 중간 안내를 보고, 원본 F1·정보 패널의 마나 아이콘과 전체 보내기·AI 건설 위치를 확인한다 | 미션별 완료 창·다음 미션 해제·저장, 화면·지적 목록 | 없음 | 사용자 |
| UV-2 Electron 직접 확인 | EL-8-03·04·EL-9-41 | 편집기에서 유닛·다리를 배치해 저장/재열기하고, EL-9-40 절차로 두 elecpj 실행본 LAN 입장·Start·전투·재접속을 하고, 전체화면 시작 구간에서 실제 마우스 커서를 움직여 본다 | 배치·재열기 결과와 LAN 확인 결과·지적 | EL-9-41은 EL-9-40 | 사용자 |
| UV-3 문장 검수 | M4-06·WB-L13-01~03·05 | 한국어 문장·용어, 독일어·프랑스어·스페인어 문장과 일본어 LAN 문구를 모국어 화자가 검수한다 | 언어별 지적 목록(반영은 새 단위) | 없음 | 사용자 |
| UV-4 물리 표시·음향 | M5-01~04·EL-5-02·EL-6-07 | 60/120Hz 등 실제 모니터·두 번째 모니터·OS 배율·스피커 앞에서 웹 기본 표시/속도·모니터 이동·와이드 전투·청취와 Electron 다중 모니터 재실행·다른 DPI 선택/복구를 확인한다 | 측정·확인 기록 | 없음 | 사용자·물리 장치 |
| UV-5 다른 장치 | EL-6-03·05·EL-9-33·65·EL-11-01·02·06·07 | 다른 GPU에서 FSR 대조·성능, 같은 LAN의 이름 있는 다른 PC에서 Player 메뉴 이름 입력, Windows/Linux ARM64와 macOS Apple Silicon에서 패키징·압축 해제 실행 | 장치별 실행·측정 결과 | EL-9-33은 EL-9-32 | 사용자·장치 |
| UV-6 최종 미션 자연 엔딩 | EL-END-02(Electron)·웹 자연 완주 확인 | 실제 Final Confrontation을 승리해 메시지 확인 → 엔딩 → 종료 후 메뉴 이동·저장 재실행을 승인된11.01 흐름으로 확인한다(원본과의 완전 일치 불필요). Electron 절차는 [E2798](docs/elecpj-final-ending-2798-20261218.md) | 각 제품의 자연 완주·표시/복귀·진행 보존 기록 | 없음(WB-END-01·EL-END-01 완료) | 사용자 |

<a id="final-campaign-ending"></a>

### 0.14 최종 미션 승리 후 엔딩 — webpj·elecpj(WB-END·EL-END, 2026-12-18 사용자 결정 반영)

**webpj/elecpj 구현·자동 검증 완료(E2797~E2799), 사용자 자연 완주만 남음.** 사용자가 **원본10.78과 달라도 `Final Confrontation 승리 → 승리/미션 종료 메시지 확인 → 게임 화면 전체 엔딩 → 엔딩 종료 → 메인 메뉴 이동`**을 네 판본 모두 적용하기로 결정했다(승인된 의도적 차이). [공통 결정·근거·완료 기준](docs/final-campaign-ending-1473-20261218.md)·[CP-END-1~3](LEFT_JOBS.md#final-campaign-ending)을 따르며 원본 연출 확인은 선행 조건이 아니다. 이식 잔여0·일반 승패 배경·1-1 승리는 최종 엔딩 완료의 근거가 아니다. EL 상위14개 진행률에 별도 항목을 더하지 않는다.

- 완료: WB-END-01 공유 엔딩 흐름(E2797, `core/final-campaign-ending.js`·`netstorm.js` 결선·`d/victory.gif`; 일반 미션·실패·중단·재시작·스커미시/LAN에는 적용하지 않고 완료 진행을 보존) · WB-END-02 영어/한국어 × 세 화면비 Chromium 검증과 양쪽 전체 검사(WV-2, E2797·E2799) · EL-END-01 개발·새 Windows x64 ZIP 적용·저장/재실행(EV-13, E2798, 판정 입력으로 만든 승리). [공유](docs/webpj-final-campaign-ending-2797-20261218.md) · [Electron](docs/elecpj-final-ending-2798-20261218.md)
- [ ] **EL-END-02 Electron 자연 완주·11.01 엔딩 확인 [사용자, UV-6].** 실제 최종 승리 뒤 메시지 확인 → 게임 화면 전체 엔딩 → 종료 후 메인 메뉴 이동·완료 저장을 확인한다. 원본10.78/10.72와의 완전 일치는 완료 조건이 아니며 결과 주입/이전1-1 승리는 자연 완주를 대신하지 않는다. **선행(EL-END-01) 완료. 사용자가 최종 미션을 직접 승리해야 하며(AI 자동 승리는 1-1~1-5·스커미시만 허용) [확인 절차](docs/elecpj-final-ending-2798-20261218.md)를 준비했다.**

<a id="multiplayer-cancel-return"></a>

### 0.15 멀티플레이어 선택 화면 취소 복귀 — Electron 전용(2026-12-18 사용자 제보 등록)

**EL-9-66·67 완료(E2796, 2026-12-18).** 메인 메뉴 → Multiplayer 선택 화면의 Cancel이 `LeaveBattle(2,2)`를 거쳐 정상 메인 메뉴(State3)와 버튼 입력을 복원한다. 검증 중 찾은 LAN 선택·대기실의 한글 `취소` 단추 누락(Native HTML 확장 문자 분기 이식 누락)도 고쳤다. 영어·한국어 × 개발/새 ZIP 실제 창 통과. cpppj(CP1479·1480)와 dotnetpj(2.334)도 마쳤다. 대기실 취소 뒤 포트 재할당 문제 EL-9-54는 별개로 남는다. [E2796](docs/elecpj-multiplayer-cancel-2796-20261218.md) · [공통 요구](LEFT_JOBS.md#multiplayer-cancel-return)·[DN](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return).

<a id="difficulty-system-change"></a>

### 0.16 다음 작업 — 난이도 체계 변경(webpj·elecpj, 2026-12-20 사용자 요청)

**2026-12-21 추가 변경 `a5ddcd7b7`:** 어려움·아주 어려움 간헐천은 모두 2000 SP, 적 시작 자금은 각각 +1000/+2000, 적 채취 유닛 수는 각각 기존보다 1개 추가한다. [공통 표](LEFT_JOBS.md#difficulty-system-change)를 따른다.

**CPP1493 난이도 이식 기준:** 기존 `difficulty` 1/2/3을 보존하고 아주 쉬움/아주 어려움은 4/5, 해금 키는 `difficultyVeryEasyUnlocked`·`difficultyVeryHardUnlocked`다. 정수 채취 수·공통 간헐천·결과 및 저장 경계와 실제 1-3 패배 후 재시작 결과는 [공통 계약](docs/difficulty-contract-20261221.md)을 따른다. 이 프로젝트의 구현·검증 완료로 간주하지 않는다.

**공유·웹 완료(E2820), Electron 파일/새 배포 확인 완료(E2821).** 순수 계산·실제 적 자원/간헐천·선택/잠금, 플레이 시작 난이도 고정·공식 결과 해금·localStorage/Reset All을 반영했다. 실제1-3 Failed와 재로딩 아주 쉬움만 해금을 확인했다. 최종 자연 승리는 기존 사용자 확인을 유지한다. AGENTS.md 11차의 최신 변경(`e1ddf5a36`·`e8294ff49`·`db28a249e`)과 [네 판본 공통 수치·해금 조건](LEFT_JOBS.md#difficulty-system-change)을 적용한다. 종전 쉬움/보통/어려움 체계의 완료 기록과 구별한다. 목표는 5단계(기본 보통), 적 AI 제어 주기·채취 유닛 수·간헐천 SP·적 시작 SP 변경, 아주 쉬움/아주 어려움의 최초 숨김과 캠페인 결과에 따른 영구 해금 및 Reset All 초기화다. 메인 Options와 스커미시 AI별 선택을 함께 반영한다.

- [x] **WB-DIFF-01 순수 계산 이식(E2817, WB-DIFF-1의 공개 계산 API 분할).** 5단계 번호·주기/정수 채취·적 자원 가산·기본 간헐천 계산과 독립 경계 검사를 마쳤다. 기존 Session 생성의 쉬움 배율 검사도 새 계약으로 교정했다. 실제 가산/간헐천 연결과 숨김/해금은 아래 항목에 남긴다. [근거](docs/webpj-difficulty-calculation-2817-20261221.md)
- [x] **WB-DIFF-1 공유 계산·선택 UI(E2818).** 일반/Native 옵션 수신과 적 자원 가산·선택 잠금, 한국어 Options/스커미시5단계 실제 브라우저 표시와 재로딩을 확인했다. [근거](docs/webpj-difficulty-runtime-ui-2818-20261221.md)  CPP의 확정된 공통 규칙에 맞춰 5단계 수치와 실제 적 AI/간헐천 적용, Options·스커미시 AI별 목록/숨김을 연결한다. 완료 기준: 단계별 계산·채취 유닛 최소 1·보통 불변·선택 UI의 집중 검사와 웹/Electron 공유 제품 경로 확인.
- [x] **WB-DIFF-2 해금·웹 저장·양쪽 회귀(E2820).** 시작 난이도와 실제 표시된 공식 결과만 사용한다. 조건 행렬·웹49/EL13 집중·Chromium5/5(Reset 포함)·양쪽 빌드/공유 관문과 실제1-3 패배 후 해금/재로딩을 확인했다. [근거](docs/webpj-difficulty-unlock-2820-20261221.md)  플레이 당시 난이도와 캠페인 승패로 해금을 판정하고 기존 설정의 의미를 보존하면서 localStorage 저장/재로딩·Reset All을 반영한다. 완료 기준: 해금/비해금 조건·영구 보존·초기화 검사, 브라우저 표시 확인, 공유 변경에 필요한 webpj·elecpj 양쪽 검사·번들/경계 관문 통과. 자연 최종 완주는 기존 사용자 확인 범위를 유지한다.
- [x] **WB-DIFF-03 설정 기본값 전체 기대 교정(E2824 완료).** Node26 전체7,435/7,435로 닫았다. [전체](docs/webpj-node26-regression-2824-20261221.md)  popup.test에 두 해금 기본값0·키 개수36을 명시했고 기존 검증을 보존했다. 웹28/EL7·lint 통과. [교정](docs/webpj-settings-expectations-2823-20261221.md) 완료 기준: 관련 집중 검사와 Node26 전체 재실행 기록.
- [x] **EL-DIFF-1 파일 호환·배포 확인(E2821).** 새 Windows x64 ZIP 압축 해제본의 잠금/해금5단계·AI별 선택·native 저장/재실행·Reset All 취소/확정과4회 종료0을 확인했다. 관련 파일 검사7/7·lint 통과. [근거](docs/elecpj-difficulty-package-2821-20261221.md)  위 공유 구현을 Electron에 반영하고 cpppj와 호환되는 `options.cfg`·해금 상태 저장/재실행·Reset All을 연결한다. 완료 기준: 새 Windows x64 ZIP 일반 실행에서 5단계 표시·숨김/해금·스커미시 AI별 선택과 저장 복구/초기화를 확인하고 양쪽 회귀 결과를 기록한다.

**요청 범위 구분.** 한국어·일본어 글꼴의 일반 굵기 변경은 cpppj·dotnetpj만 대상이다. webpj·elecpj는 이미 적절한 굵기로 표시되므로 현행을 유지한다. 소스 전면 재점검과 DirectX 12/Vulkan 전환도 dotnetpj 전용이며 [DN 인계 0.15](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)에 등록했다. 실제 구현·검증은 E2817~E2821에 기록했으며 다음은 생산 비용 변경이다.

<a id="unit-production-cost-change"></a>

### 0.17 다음 작업 — 특정 유닛의 생산 비용 변경(추가 요청 5번, webpj·elecpj, 2026-12-21)

**최신 기준은 CPP1525의 일반 TYPE cost이며 CPP1546 압축 해제본에서도 플레이어 경계6회/종료0이 통과했다.** 먼저 이 판본의 플레이어 적용/배포를 검증한다. AI 비용 실증·부족 자금 조사는 이번 목표에 추가되어 E2844~E2854에서 공유 차단·웹/새 Electron 경계·업그레이드·자연 자동 생산까지 완료했다. [최신 인계](docs/cpp-recent-changes-handoff-20261221.md#runtime)

**공유 적용·웹 실제 검증은 E2827, 새 Electron ZIP 실제 확인은 E2829 완료했다.** [네 판본 공통 요구](LEFT_JOBS.md#unit-production-cost-change)에 따라 Sun disc Thrower는 **300 → 200 SP**, Stone Tower는 **400 → 300 SP**로 변경한다. 공유 자료/계산을 사용하므로 webpj·elecpj를 함께 반영한다.

**CPP1496~1497 이식 기준:** 두 유닛 단가·플레이어 생산 표시/자금 경계와 기존 원본 검사 구분은 [공통 계약](docs/unit-production-cost-contract-20261221.md)을 따른다. 현행 WB 검증은 E2827, EL 배포는 아래 EL-COST-1로 구분한다.

- [x] **WB-COST-1 공유 비용 적용·양쪽 검증(E2827).** 공통 일반 TYPE 두 개를 메뉴 필수 자산으로 배포하고 기존 VFS/Client/Session을 통해200/300 SP로 적용했다. 웹 운영 번들 Tutorial5의199/200/201·299/300/301에서 부족 거부·실제 완공·정확 차감, 정보창200/300을 확인했다. 전체188 TYPE에서 두 cost 외 레코드 보존·웹25/EL46·양쪽 lint/build·웹 관문12·EL 대응표/경계를 통과했다. AI도 같은 core.types를 참조하며 부족 자금 조사는 E2844에서 착수했다. [근거](docs/webpj-unit-production-cost-2827-20261221.md)
- [x] **EL-COST-1 Electron 배포 확인(E2829).** 새 Windows x64 ZIP2,254항목에 공통 일반 TYPE가 포함됐고 전체 자산 해시가 일치했다. 압축 해제본의6개 독립 프로세스에서 정보창200/300·생산199/200/201 및299/300/301의 부족 거부/실제 완공/차감이 일치했다. 모두 정상 종료0·오류/외부 HTTP0. [근거](docs/elecpj-unit-production-cost-2829-20261221.md)

<a id="ai-production-funds"></a>

### 0.18 사용자 요청 — 적 AI의 스톰파워 부족 생산 조사(webpj·elecpj, 2026-12-21)

**2026-12-21 목표 추가 범위 WB-AIPROD-1·EL-AIPROD-1은 E2844~E2854 완료했다.** [네 판본 공통 요구](LEFT_JOBS.md#ai-production-funds) 중 WB/EL의 실제 내부 지갑·최종 배치 관문·업그레이드 중복/수신 시 현재 예산과 재시도·웹 및 새 Electron 배포 경계·자연 자동 생산을 확인했다. CPP/DN의 별도 보류/판정은 바꾸지 않는다.

- [x] **WB-AIPROD-1 공유 생산 자금 조사·차단(E2854 마감).** 실제 AI 지갑과 표시 SP를 구분하고 부족 시 재고/배치/차감 금지, 현재 자기 예산·두 대기 요청·소유자별 자금·무료/데모 보존을 검증했다. 업그레이드 중복 청구와 요청 대기 중 지출/중복 수신도 차단하고 정상 재시도·완공을 확인했다. 웹 비용200/300의6경계, 실제58h 정상/대기 생산2경로, 자연1-1의 예산0/무생산6000프레임·1-3의 적7건 정상 생산/완공12000프레임·양쪽 지갑 비음수/오류0이다. 공유 변경은 양쪽 집중/빌드/관문과 정기 전체(E2852 EL3,964/3,964·E2853 Node26 7,491/7,491)를 통과했다. [조사](docs/webpj-elecpj-ai-funds-audit-2844-20261221.md) · [최종 배치](docs/webpj-elecpj-ai-budget-2845-20261221.md) · [웹 경계](docs/webpj-ai-funds-runtime-2847-20261221.md) · [중복 청구](docs/webpj-elecpj-ai-upgrade-2849-20261221.md) · [최종 수신/재시도](docs/webpj-elecpj-ai-upgrade-pending-2850-20261221.md) · [자연 관측](docs/webpj-elecpj-ai-natural-2854-20261221.md)
- [x] **EL-AIPROD-1 Electron 적용·배포 확인(E2851).** 최신 공유 수정으로 새 Windows x64 ZIP을 만들고 실제 Netstorm.exe8회 독립 실행에서200/300 비용6경계·업그레이드 정상/대기 생산→거절→재시도2경로를 확인했다. 실제 완공/잔액·재고 보존·정상 종료8/8·오류/외부 요청0이며 동봉 번들/전 자산·아이콘/글꼴/버전도 검증했다. 웹 결과로 대신하지 않았다. 자연 전략도 E2854 새 ZIP1-3에서 적7건 완공·양쪽 지갑 비음수·오류/외부 요청0·정상 종료0을 추가 확인했다. [근거](docs/elecpj-ai-funds-packaged-2851-20261221.md)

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

주제 묶음마다 대표 근거만 남겼다. 행별 세부·근거 링크 원문과 회귀만 기록한 단위 번호는 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805)·[E2756 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 2절에 있다.

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c·E1~E801 | 시작·메뉴·설정/진행·도움말·언어/제품 표기·자산 조회, 월드 규칙·타입 표·Fort·지형·섬·단독 미션 전송, 렌더러·Gump·카메라/HUD, 제품1313 재기준선, typed Session `Load()`·Login·Start. [기반 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E802~E1505 | 31개 미션·데모·스커미시 진행, 생산·건설·메뉴·승패·도움말, 한국어·6개 언어, partial 34→0행(E1328), 고정 시각 L2·Tutorial·캠페인16개 L3, WebMCP·튜토리얼 조건 안내·모딩·출력 프레임·webpack 번들. [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) · [E1505 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) |
| E1506~E1721 | Electron EL-0~4·해상도/전체화면/종료·Windows 패키징/아이콘, Edit 진입·저장·CPP 교차·Test Battle·시나리오, LAN 로컬 서버·전송/수명. [계획](docs/elecpj-plan-20261201.md) · [E1721 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) |
| E1722~E1905 | LAN 검색·접속·대기실·일반 전투 시작, Native 장기 송신과 제품 활성화, 저장·복구·재접속 배선, 사용자 제보 2건·MOD SP·L3 재생 구간 고정. [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) · [세션 묶음](docs/elecpj-lan-recovery-session-1862-20261209.md) |
| E1906~E2062 | 길게 눌러 오른쪽 클릭, Native 건설·Carrier 장기 결선, 한 프로세스 두/세 Client, 실제 두 창 Start·전투·재접속, 로컬 MCP(electron-mcp-server), 생산 덱 최소2열. [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [MCP](docs/elecpj-mcp-local-2025-20261212.md) |
| E2065~E2195 | 편집기 확인, 확대 출력·FSR 1.0·고해상도, 1-1 자연 승리·저장, Edit/UCM 버그 5건·NB31, CSP·외부 접속·문서·Linux x64 ZIP, C++ 세 창 전체 장면 수집. [FSR](docs/elecpj-fsr-product-2123-20261212.md) · [C++ 장면](docs/elecpj-cpp-three-scene-capture-2193-20261213.md) |
| E2196~E2425 | 같은 입력 C++↔JS LAN 시작 재생(전체 Session 일치 E2240)·원인 판정, 덤프 밖 전역 관측·수집·재생 결선, 원격 수입 재생(EL-9-01), 건설 기록, 맥 배포 스크립트·Linux 검증. [전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md) · [수입 재생](docs/elecpj-native-content-income-2323-20261215.md) |
| E2426~E2756 | NSInfo HUD 제품 공장, 메타 Player 메뉴·참가자/섬 Rig·State19 본문·Sprite, LAN 이름 조회의 외부 DNS 제거·Players 목록, 사용자 제보(로딩 표시·퇴장 오류·CP1472 장부 이동·글꼴·섬 배치 대화상자). [HUD](docs/elecpj-ns-hud-product-2541-20261216.md) · [State19](docs/elecpj-meta-state-2647-20261217.md) |
| E2757~E2795 | CP1472 행 판정·안티앨리어싱·FSR 전투 장면, 메타 연결/참가자/입력 초안 적용·State19 분배기·자연 진입·실제 두 앱 관측, NB09, 원본 편집기 대조, 최종 보안 재감사. [두 앱](docs/elecpj-meta-two-app-2775-20261218.md) · [재감사](docs/elecpj-security-reaudit-2791-20261218.md) |
| E2796~E2799 | 멀티플레이어 선택 화면 취소 복귀(LAN 한글 `취소` 단추 누락 함께 수정)·최종 미션 엔딩(웹·Electron)·배포본 확인. [취소](docs/elecpj-multiplayer-cancel-2796-20261218.md) · [검사](docs/webpj-elecpj-regression-2799-20261218.md) |
| E2800~E2804 | 메타 서버 명령 페이지·`Zsend` 송신, 1ah/1bh 전투 시작 수신·State7 정리/인계, 메타 진입 전체 저장, `Capture` WebM, 객체·프로세스 덤프 키·호스트 행 판정. [Zsend](docs/elecpj-meta-zsend-2800-20261218.md) · [전투 시작](docs/elecpj-meta-battle-start-2801-20261218.md) · [덤프](docs/elecpj-diagnostic-dump-2804-20261218.md) |
| E2805·그 뒤 | 정기 전체 회귀 3종(실패 2건은 `20261218-108`에서 수정, `npm test` 강제 종료 옵션 `-107`), 20261219-43 CM 스페인어 `Quit` 오역을 `Salir`로 교정(`webpj/www/data`). [회귀](docs/webpj-elecpj-regression-2805-20261219.md) |
| E2837 | Electron 전체3,959/3,959·실패/취소/skip/todo0·760.726초. HP/건설 수정 뒤 Native/세 Client 회귀 통과. [근거](docs/elecpj-regression-2837-20261221.md) |
| E2838 | EL-CP1512-1 현재 참가자 부모의 메타 번개·카메라 조회. 실제 채팅 .flash64 Form 생성/자연 반납·종료0, EL8/8(Node26/22)·웹16/16·양쪽 빌드/관문. [근거](docs/elecpj-meta-thunder-2838-20261221.md) |
| E2839 | 웹 Node26 전체7,444/7,444·실패/취소/skip/todo0·185.865초. HP/건설/메타 번개 공유 변경 뒤 통과. [근거](docs/webpj-node26-regression-2839-20261221.md) |
| E2840 | WB-SKM-01 두 후보의 실제 공유 월드 지면 밖 사제 재현·제외, 유지20후보 검사. 공유38/38(Node26/22)·EL 관련18/18·양쪽 관문. [근거](docs/webpj-elecpj-skirmish-ground-2840-20261221.md) |
| E2841 | EL-8-08 한국어 Edit8문구·추가 다리 설정 제목. 실제 Game/Edit/수준/테스트 전투·복귀/이름·종료0, 관련12/12(Node26/22)·웹50/50·관문. [근거](docs/elecpj-editor-korean-2841-20261221.md) |
| E2842 | Electron 전체3,964/3,964·실패/취소/skip/todo0·680.340초. 메타 번개/후보 제외/한국어 Edit 뒤 여섯 그룹 종료0. [근거](docs/elecpj-regression-2842-20261221.md) |
| E2843 | 웹 Node22 전체7,467/7,467·실패/취소/skip/todo0·224.915초. 최근 공유 변경·한국어 자산 뒤 통과. [근거](docs/webpj-node22-regression-2843-20261221.md) |
| E2844 | 사용자 추가 범위 WB/EL-AIPROD 착수. 실제 AI 지갑0으로 신전 생성·-5000 재현, 내부 예산/표시 SP 및 호출자 비용 검사 분리. 기존 관련36/36. 차단/실제 자동 경로/배포는 남음. [근거](docs/webpj-elecpj-ai-funds-audit-2844-20261221.md) |
| E2845 | AI 최종 배치의 현재 자기 예산 관문. 부족 재고/Pool/본체/예약 무효과·200/300 경계 완공·대기/소유자·무료/데모, 공유47/47·Node22 11/11·EL 관련18/18·양쪽 관문. [근거](docs/webpj-elecpj-ai-budget-2845-20261221.md) |
| E2846 | 웹 Node26 전체7,478/7,478·실패/취소/skip/todo0·182.470초. AI 최종 예산 관문 뒤 통과. [근거](docs/webpj-node26-regression-2846-20261221.md) |
| E2847 | 실제 웹 적 AI 생산 경계6/6. 스커미시 신전/워크샾 정상 건설·TYPE71/78 부족 무효과/일치·충분 완공·잔액0/1·오류0. 자연 자동 전략·업그레이드·EL 새 ZIP은 남음. [근거](docs/webpj-ai-funds-runtime-2847-20261221.md) |
| E2848 | Electron 전체3,964/3,964·여섯 그룹 종료0·실패/취소/skip/todo0·660.583초. AI 최종 관문 뒤 공유 회귀 통과. [근거](docs/elecpj-regression-2848-20261221.md) |
| E2849 | AI 워크샾 업그레이드 중복 청구 재현/교정. 실제 Kernel6건·관련56/56·Node22 17/17·EL7/7·양쪽 관문·브라우저 실제58h/완공400·오류0. [근거](docs/webpj-elecpj-ai-upgrade-2849-20261221.md) |
| E2850 | AI 업그레이드 대기 중 예산/중복 차감 차단·거절 뒤 재시도. 관련69/69·Node22 24/24·EL7/7·양쪽 관문·웹 실제2/2. [근거](docs/webpj-elecpj-ai-upgrade-pending-2850-20261221.md) |
| E2851 | EL-AIPROD-1 새 ZIP2,252항목·전 자산/번들 검증·실제8/8(생산6경계+업그레이드2)·정상 종료8/8·오류/외부 요청0. [근거](docs/elecpj-ai-funds-packaged-2851-20261221.md) |
| E2852 | Electron 전체3,964/3,964·여섯 그룹 종료0·실패/취소/skip/todo0·660.625초. AI 업그레이드/새 ZIP 뒤 통과. [근거](docs/elecpj-regression-2852-20261221.md) |
| E2853 | 웹 Node26 전체7,491/7,491·실패/취소/skip/todo0·197.548초. AI 업그레이드 자금13개 검사 포함. [근거](docs/webpj-node26-regression-2853-20261221.md) |
| E2854 | WB-AIPROD-1 자연 경로 마감. 웹1-1 예산0/무생산6000프레임·웹/새 ZIP1-3 각12000프레임 적7건 정상 완공·지갑 비음수·오류0·EL 정상 종료0. [근거](docs/webpj-elecpj-ai-natural-2854-20261221.md) |
| E2855 | Capture 실제 명령/새 ZIP의 WebM3개·영상/게임 소리·오류/반복/활성 종료 확인, 캠페인 오류 안내 보완. [근거](docs/elecpj-capture-runtime-2855-20261221.md) |
| E2856 | 웹 Node22 전체7,491/7,491·236.429초·실패/취소/skip/todo0·동일 소스. [근거](docs/webpj-node22-regression-2856-20261221.md) |
| E2857 | CPP1518 준비 Core 대여 수정·실제 cleanup/전체 Session·일반/메타 포인터 검사, EL 관련74/웹20·공유12 통과. 실제 두 PC 시작은 미완료. [근거](docs/elecpj-prepared-meta-core-2857-20261221.md) |
| E2858 | Capture·준비 Core 뒤 Electron 전체3,977/3,977·여섯 그룹 종료0·700.491초·실패/취소/skip/todo0. [근거](docs/elecpj-regression-2858-20261221.md) |
| E2859 | Help HTML 원문 스트림/직접 Show 기반, 독립 PE3행·웹30/Node22 30·EL11·공유12 통과. 파일/명령은 미완료. [근거](docs/webpj-elecpj-help-html-stream-2859-20261221.md) |
| E2860 | 웹 Node26 전체7,501중7,500통과·fixture 소비자 등록1실패·종료1. 장부 등록 뒤 재회귀 필요, 통과/주기 초기화로 합산하지 않음. [근거](docs/webpj-node26-regression-failure-2860-20261221.md) |
| E2861 | Help 원본 fixture 한 항목 출처/소비자/해시 등록, 기존1,351항목·원본/단언 불변·관련29/Node22 9 통과. 전체 재회귀 필요. [근거](docs/webpj-help-fixture-registration-2861-20261221.md) |
| E2862 | fixture 등록 교정 뒤 웹 Node26 전체7,501/7,501·188.300초·실패/취소/skip/todo0·동일 소스. [근거](docs/webpj-node26-regression-2862-20261221.md) |
| E2863 | 개발자 CreateHelpList 이식 마감. 원문 HTML3/입력128행·새 ZIP 영/한4회 생성·실제 오류/재시도·꼬리 보존·정상 종료2/2, 관련47·Node22 18·웹15 통과. [근거](docs/elecpj-help-list-2863-20261221.md) |
| E2864 | HTML 이식 뒤 Electron 전체3,995/3,995·여섯 그룹 종료0·680.474초·실패/취소/skip/todo0·동일 소스. [근거](docs/elecpj-regression-2864-20261221.md) |
| E2865 | 메타/Editor 대응표6행 정합·CPP 실제 커밋 교정, EL todo0/partial47·관련23/Node22 5 통과. 이후 복구 반영/실제 장면은 유지. [근거](docs/elecpj-port-map-corrections-2865-20261221.md) |
| E2866 | Native 내용물 삭제 억제 전파 누락 재현·수정. 실제 두 Client/Session16조합·정상200/억제0·반납/최근표식5, EL147·웹65/Node22 65·양쪽 관문 통과. 실제 창 Drop은 남음. [근거](docs/elecpj-content-deletion-2866-20261221.md) |
| E2867 | 복구 조회 전용 reader의 독립 출력/파일·이미지12검사 완료. 기존 원본538관측/Apply 포함 Node26·22 각29 통과. 시작 안내/복구 호출자·실제 경로는 남음. [근거](docs/elecpj-state-inspection-2867-20261221.md) |
| E2868 | Electron 정기 전체4,023/4,023·여섯 그룹 종료0·실패/취소/skip/todo0·소스 불변. [근거](docs/elecpj-regression-2868-20261221.md) |
| E2869 | 웹 Node26 정기 전체7,505/7,505·종료0·실패/취소/skip/todo0·소스 불변. [근거](docs/webpj-node26-regression-2869-20261221.md) |
| E2870 | 복구 Inspect/broker·두 startup 연결, 관련104/Node22 51·실제 새 실행폴더 네 창 정상 종료0·현재 Fort 보존/명시 Apply 구분 완료. 정상 양끝 재접속은 남음. [근거](docs/elecpj-state-inspection-2870-20261221.md) |
| E2871 | 웹 Node22 정기 전체7,505/7,505·종료0·실패/취소/skip/todo0·소스 불변. [근거](docs/webpj-node22-regression-2871-20261221.md) |
| E2872 | Native 시작 완료 전 저장 유예·실제 타이머 완료 표식 구현. 실제 세션/FILE10검사·기존 writer 포함59·웹/Node22 51 통과. 실제 양끝 상실/시작은 남음. [근거](docs/elecpj-checkpoint-ready-2872-20261221.md) |
| E2873 | Native Ready/Begin·64h를 기존 현재 Player/Registry/Source 방송 장치로 연결. 새5·관련64/Node22 64·웹51/51 통과. 실제 원격 배달/양끝 완료는 남음. [근거](docs/elecpj-native-broadcast-2873-20261221.md) |
| E2874 | Electron 전체4,053중4,032통과·21실패(일반6·LAN15), 취소/skip/todo0·소스 불변. 실패로 차수 유지·원인 조사 우선. [근거](docs/elecpj-regression-failure-2874-20261221.md) |
| E2875 | 일반6실패 검사의 실제 Begin/타이머 완료·게임 입력 부모 준비 교정. 기존 단언 유지·Node26/22 각57/57·관문3/3 통과. 과거 LAN15 오라클 차이 미해결. [근거](docs/elecpj-recovery-test-start-2875-20261221.md) |
| E2876 | Electron 실제4,053중4,038통과·LAN CRT15실패. 일반4,039/4,039·교정6건 포함 실패0·소스 불변. 차수 유지. [근거](docs/elecpj-regression-failure-2876-20261221.md) |
| E2877 | 웹 Node26 전체7,505/7,505·실패/취소/skip/todo0·종료0·소스 불변. 웹 Node26만0/4 초기화, EL LAN15실패 유지. [근거](docs/webpj-node26-regression-2877-20261221.md) |
| E2878 | CPP1541 로그인·mutable/고정 observer 계약 보강. 웹32/32·EL12/12를 Node26/22에서 통과·관문12/12·원본392행 불변. 나머지 감사와 LAN15 미완료. [근거](docs/webpj-packet-contract-2878-20261221.md) |
| E2879 | 새 실행폴더의 실제 양끝 정상 시작·64h·Core 현재/체크포인트/디스크/재실행 일치·Inspect 보존·4정상 종료. EL-CP1528-1 완료, 부분 상실/전체 복구 미완료. [근거](docs/elecpj-native-checkpoint-2879-20261221.md) |
| E2880 | 실제 Fort1/2 호스트 상실의 기존/부재 체크포인트·비영 통계/재읽기 및 정상 대조3/3. 정상10·의도 중단2, NB30/EL-CP1526-1 마감. [근거](docs/elecpj-native-partial-loss-2880-20261222.md) |
| E2881 | CPP1515 Native 벌룬 유한/NaN/선택 피해 거부·CPP1537 실제 PID/부모0 검사 보강·기존 prefix 보존. 웹47/EL209를 Node26/22에서 통과·대응표 note5행만 갱신. [근거](docs/webpj-elecpj-regression-contract-2881-20261222.md) |
| E2882 | Electron 전체 실제4,054중4,039통과·LAN CRT15실패. 일반4,040/4,040(제외 파일 표지1 포함)·소스 불변·차수 유지. [근거](docs/elecpj-regression-failure-2882-20261222.md) |
| E2883 | 웹 Node26 전체7,508/7,508·실패/취소/skip/todo0·소스 불변·197.077초. Node26만0/4로 초기화. [근거](docs/webpj-node26-regression-2883-20261222.md) |
| E2884 | CPP1515 실제 룬 생성/공간 Pop/건설 Form 완료/304·전송10→9 통합 완료. 웹73/EL5를 양쪽 Node에서 통과·제품/fixture 불변. [근거](docs/webpj-rune-integration-2884-20261222.md) |
| E2885 | 웹 Node22 전체7,509/7,509·실패/취소/skip/todo0·소스 불변·234.147초. Node22만0/8로 초기화. [근거](docs/webpj-node22-regression-2885-20261222.md) |
| E2886 | CPP1544 UI25 전체 보호 CD·NB08 raw/제품 Tell·Present1회 대조 완료. 웹51/EL14를 양쪽 Node에서 통과·제품/fixture 불변. [근거](docs/webpj-elecpj-ui-contract-2886-20261222.md) |
| E2887 | CPP1530/1540 소유권 부분: 실제 두 Session 동일 Template/장기 물리·실제 Session pin·외부 PID 최종 반납. 웹173/EL25를 양쪽 Node에서 통과. 첫 Node22 중단은 미합산. [근거](docs/webpj-elecpj-session-owner-2887-20261222.md) |
| E2888 | Electron 실제4,055중4,040통과·LAN CRT15실패. 일반4,041/4,041(제외 파일 표지1 포함)·소스 불변·400.367초·차수 유지. [근거](docs/elecpj-regression-failure-2888-20261222.md) |
| E2889 | 최신 CPP 세 창 정상 시작/대기3/3·정상 종료0/0/0·새 fixture102파일. 현재 재생은 host begin serial CPP868/JS832 차36으로 미완료. 사용자 요청으로 이 단위/문서/커밋 후 목표 일시 중지. [근거](docs/elecpj-current-cpp-lan-reference-2889-20261222.md) |
| E2836 | 최근 CPP 제품/검사/관측 소비 분류 완료·미연결 호출자/기존 ID 연결. 준비 Core 두 번째 검사·Native 삭제 억제 경계 확인. [근거](docs/webpj-elecpj-cp1546-audit-2836-20261221.md) |
| E2835 | 건설 Form 생성 전 실패의 실제 Kernel 반납·소유권/pin 경계, 웹55/Node22 12/EL35·공유 관문 통과. WB/EL-CP1514-1 완료. [근거](docs/webpj-elecpj-construction-cleanup-2835-20261221.md) |
| E2834 | 공유 BYTE HP 상위 잔존 수정·실제 송수신/막대5경계·웹26/Node22 8/EL11·공유 관문 통과. WB/EL-CP1529-1 완료. [근거](docs/webpj-elecpj-hp-byte-2834-20261221.md) |
| E2833 | Electron 전체3,959/3,959·실패/취소/skip/todo0·700.608초. E2830 교정 재회귀 완료. [근거](docs/elecpj-regression-2833-20261221.md) |
| E2832 | 웹 Node26 전체7,437/7,437·실패/취소/skip/todo0·183.453초. [근거](docs/webpj-node26-regression-2832-20261221.md) |
| E2831 | HelpListDisk·QuickHelpList의 기존 판정 출처/현행 계획 표지 복원, 기존 검사5/5·관문 통과. 전체 재실행 대기. [근거](docs/elecpj-host-plan-markers-2831-20261221.md) |
| E2830 | Electron 전체3,959중3,958통과·host-plan1실패, LAN15개 모두 통과. 출처/계획 표지 복원 뒤 재회귀 필요. [근거](docs/elecpj-regression-failure-2830-20261221.md) |
| E2829 | 새 Electron ZIP 생산 비용/자금 경계/실제 완공6/6·독립 종료6회0, EL-COST-1 완료. [근거](docs/elecpj-unit-production-cost-2829-20261221.md) |
| E2828 | 웹 Node22 전체7,437/7,437·실패/취소/skip/todo0·224.391초. [근거](docs/webpj-node22-regression-2828-20261221.md) |
| E2827 | 공통 TYPE 생산 비용200/300 적용·웹 실제 경계/완공6/6·웹25/EL46·공유 관문 통과. 새 EL ZIP 남음. [근거](docs/webpj-unit-production-cost-2827-20261221.md) |
| E2826 | 사용자 결정: Capture WebM 유지(D-EL-8), CreateHelpList Electron 이식(D-EL-9). HTML EL-9-71·Capture 실제 명령 EL-9-72 등록, 미완료 유지. [근거](docs/elecpj-capture-helplist-decisions-2826-20261221.md) |
| E2825 | Electron 전체3,959/3,959·실패/취소/skip/todo0·전체764.520초. 제품 변경 없음. [근거](docs/elecpj-regression-2825-20261221.md) |
| E2824 | 웹 Node26 전체7,435/7,435·실패/취소/skip/todo0. WB-DIFF-03 마감, 제품 변경 없음. [근거](docs/webpj-node26-regression-2824-20261221.md) |
| E2823 | 설정 snapshot의 두 해금 기본값0·키 개수36 기대 교정, 웹28/EL7·lint 통과. 제품 변경 없음·전체 재실행 대기. [근거](docs/webpj-settings-expectations-2823-20261221.md) |
| E2822 | 웹 Node26 전체7,435중 설정 snapshot1실패·나머지7,434통과. 새 해금 기본값 두 키/키 개수 기대 교정 WB-DIFF-03 등록. [근거](docs/webpj-node26-regression-failure-2822-20261221.md) |
| E2821 | Electron 난이도 native 파일 검사7/7·새 Windows x64 ZIP 실제4회 정상 종료·5단계/잠금/AI별 선택·저장 재실행·Reset 확인. [근거](docs/elecpj-difficulty-package-2821-20261221.md) |
| E2820 | 공식 결과의 시작 난이도·해금/영구저장·Reset All. 실제1-3 Failed13,200프레임·재로딩 아주 쉬움만 해금, 웹49/EL13·Chromium5/5·공유관문10/10 통과. [근거](docs/webpj-difficulty-unlock-2820-20261221.md) |
| E2819 | Electron 정기 전체3,958/3,958·실패/취소/skip/todo0. 6프로세스 합산3,959에서 전부 제외된 재생 파일 항목1개를 뺐다. 제품 변경 없음. [근거](docs/elecpj-regression-2819-20261221.md) |
| E2818 | 적 시작 자원·일반/Native 간헐천·5단계 선택/잠금 연결. 웹110·Electron43 집중·관문10, Chromium 메뉴/스커미시3개 통과. 결과 해금/배포 미완료. [근거](docs/webpj-difficulty-runtime-ui-2818-20261221.md) |
| E2817 | 5단계 난이도 순수 계산·signed 경계·기존 Session 쉬움 기대 교정. 실제 자원/간헐천·UI·해금/저장은 미완료. [근거](docs/webpj-difficulty-calculation-2817-20261221.md) |
| E2806~E2809·E2811 | Electron 사용자 제보·요청: 멀티플레이어 진입 뒤 화면의 한국어 문구·깨진 `취소` 단추·참가 실패 내부 코드(E2806), 일본어·독일어·프랑스어·스페인어 LAN 27문구(E2807, 공통 언어 자료), 첫 Edit 로딩창 확인(E2808)과 이관 뒤 재진입의 약2.5초 정지 동안 로딩창(E2809), 전체화면에서 메인 메뉴 전 소프트웨어 커서 정지(E2811). [문구](docs/elecpj-multiplayer-korean-2806-20261220.md) · [Edit 로딩창](docs/elecpj-edit-first-loading-check-20261220.md) · [커서](docs/elecpj-cursor-before-menu-2811-20261220.md) |
| E2812·E2815 | 사용자 요청(webpj·elecpj): 시작 그림 세 장을 ‘클릭하여 시작’보다 먼저 표시(E2812), 첫 로딩 화면의 게임 제목 `NetStorm` 제거(E2815, 로딩 실패 화면의 제목은 유지; 단위 문서 없이 보관본 2절 행에 기록, 눈 확인 전). [시작 순서](docs/webpj-start-title-before-click-2812-20261220.md) |
| E2810·E2813·E2814·E2816 | 정기 전체 회귀(E2810 Electron 3,955·Node26 7,422, E2814 Electron 3,956·Node22 7,422, E2816 Node26 7,422 전부 통과)와 `e2e/high-dpi.spec.js` 시험 결함 수정(E2813, 제품 변경 없음). [E2810](docs/webpj-elecpj-regression-2810-20261220.md) · [E2813](docs/webpj-high-dpi-title-layer-2813-20261220.md) · [E2814](docs/webpj-elecpj-regression-2814-20261220.md) · [E2816](docs/webpj-elecpj-regression-2816-20261220.md) |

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

cpppj는 제품1479·최신 ZIP1431(제품1428)이고 웹 기준선은 제품1313 `225553df`다. 전역 기준선/오라클은 유지하며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **기준선 뒤 CP 변경 판정(웹·Electron 소비 완료):** CP1480·1481 검증·회귀 기록(제품 변경 없음) · CP1479 멀티 취소 복귀(웹 제외, Electron E2796, 행 base 기록만 EL-8-07) · CP1476~1478 최종 엔딩(웹② E2797, Electron 공유) · CP1472 시작 화면·Edit 장부 이동([3.6](#el-cp1472)) · CP1446~1471 길게 누르기·사용자 제보·생산 덱·운반체/사제 현재 권한·UDP 공유/메타 삭제/영역 읽기. 항목별 원문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 3.4절과 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 3.4·3.6절. [엔딩](docs/final-campaign-ending-1101-contract.md) · [생산 덱](docs/production-deck-columns-20261212.md) · [길게 누르기](docs/long-press-right-click-20261206.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

<a id="wb-user-checks"></a>

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4-05·M4-06, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-01~04(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] **WB-UC-01 도움말·안내 마나 아이콘(E1336) 육안 대조** [사용자] — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다. UV-1.
- [ ] **WB-UC-02 시작 화면(안정화 E1300·E1308, 순서 변경 E2812·제목 제거 E2815)의 배포본 처음 방문** [사용자] — 완료 기준: E2815 이후 번들이 올라간 배포 주소의 첫 방문에서 로딩 → 시작 그림 → 클릭하여 시작 → 메뉴를 확인한 기록이 있다. UV-1.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴은 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 갈무리11 woff2(일반·굵은)는 공개 데이터 `www/data/fonts`에서 직접 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 공통 글꼴 줄의 ‘webpj는 Google Fonts CDN’ 문구에 맞춘 변경 단위는 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

<a id="cpp-recent-1546"></a>

**2026-12-21 CPP1483~1546 후속 반영(다음 착수 필수 확인).** [공통 변경표/제품·검사 구분](docs/cpp-recent-changes-handoff-20261221.md)을 기준으로 기존 항목에 실제 판정을 연결한다. 최신 CPP 실행 기준은1546, 웹 고정 기준선은 유지한다. 행 base는 실제 소비한 난이도·HP(E2834)·건설(E2835)처럼 확인된 행만 갱신한다. 아래 상위 체크는 전체 묶음의 완료가 아니다.

- [x] **WB/EL-CP1546-1 최근 변경 분류·누락 확인(E2836).** 모든 제품/관측/검사 묶음의 웹①②③·EL 별도 판정과 현재 소비자·완료/잔여를 연결했다. 준비 Core의 공유 Tables 두 번째 거부와 Content 수명 본문이 아닌 Native 삭제 억제 전파 누락을 추가 확인했다. 미연결/미검증 호출자와 기존 소비 ID를 기록했고 제품/미대조 base는 바꾸지 않았다. [분류표](docs/webpj-elecpj-cp1546-audit-2836-20261221.md)
- [x] **WB/EL-CP1546-2 회귀 검사 계약 대조.** CPP1501·1515와 [CP1530~1544 묶음](docs/cpp-recent-changes-handoff-20261221.md#tests)의 실제 소유자/Source·Form 메타데이터·송신·순차 prefix/observer·prepared/Player getter·그림/목록/Present를 각 대응 검사/제품 결선과 대조한다. 완료 기준: 묶음별 적용/이미 충족/해당 없음의 근거와 필요한 관련 검사 통과. CPP 테스트 교정을 신규 게임 규칙으로 옮기거나 기존 fixture/부분 효과 단언을 약화하지 않는다. CPP1541은 E2878, CPP1537과1515 Native 벌룬 부분은 E2881로 대조/보강했다. 1515 룬 통합은 E2884,1544 UI는 E2886로 마감했고 나머지는 계속 미완료다. **E2923 진행:** 1530~1543 묶음을 세 읽기 전용 조사와 직접 확인으로 대조해 [표](docs/webpj-elecpj-cp1546-audit-2836-20261221.md#cp15301543-검사-교정-묶음의-js-대조e2923-wbel-cp1546-2-진행)로 정리했다. 제품 변경 필요 없음, 대부분 이미 충족/해당 없음이며 사제 월드 송신 기록·PathAnimation 송신 횟수·그림자 비어 있지 않음 단언을 더했다(웹 시험 통과·린트 통과). **E2924:** ①은 `raw-campaign-session-load.test.mjs`에 시험으로 닫았다(소유자1 거주 구역 89의 원시 Terr 레코드를 다이스 165 레코드로 바꿔 `refreshFortObjectRecords` 뒤 실제 로더로 읽으면 다이스·제단이 하나씩 같은 좌표·owner1로 생기고 Player1의 첫 SID 쌍이 다이스로 채워지며 다른 Player는 0). WB/EL-CP1530-2도 닫혔다. **남은 필수 하나:** 1534의 ② 윈드 타워 준비 입력→25/29BYTE 송신→완공→4면 방어 통합 시험. **E2924 완료(분할):** 묶음별 대조표가 끝났고 1534의 다이스 시험도 닫혀 이 단위의 완료 기준(묶음별 적용/이미 충족/해당 없음의 근거와 관련 검사 통과)을 채웠다. 남은 윈드 타워 통합 시험은 CPP 하네스 전용 입력(준비142 원시 부품·실제 로컬 로그인 전송·우클릭 4방향·16판정)을 JS에 새로 조립하는 큰 작업이라 별도 단위 WB/EL-CP1546-4로 분리했다.
  - [x] **WB/EL-CP1546-4 윈드 타워 우클릭→25/29BYTE→완공→4면 방어 통합 시험(E2929).** `webpj/tests/campaign-wind-tower.test.mjs`가 원시 저장 준비 부품 142·실제 로컬 로그인·UserInput 우클릭 방향 0/2/4/6·25BYTE/29BYTE·Builder 완공·L/M/N/O 4면 방어를 한 흐름으로 잇는다. Node26/22 4/4·린트 통과, 제품·fixture 불변. [근거](docs/webpj-elecpj-wind-tower-flow-2929-20261222.md)
- [x] **WB/EL-CP1541-1 로그인/observer 검사 계약(E2878).** 실제 simulconnect 완료·전투섬 누락 부분 효과·정확한 Ready와 실제 등록의 가변/고정 방향·전체64BYTE·서버72 센티넬 거부를 검증했다. 제품/기존 fixture는 불변이며 웹32/32·EL12/12를 Node26/22에서 통과했다. [근거](docs/webpj-packet-contract-2878-20261221.md)
- [x] **EL-CP1515-1 Native 벌룬 부모 계약(E2881).** 실제 Default Host/Kernel의 일반 사건0.25·NaN0x7fc12345 비트/frame/미대여 보존과 선택 피해 장치 누락을 확인했다. 기존8VT fixture 불변. [근거](docs/webpj-elecpj-regression-contract-2881-20261222.md)
- [x] **WB/EL-CP1537-1 건설 순차/실제 PID·부모0 계약(E2881).** 기존21/29/30 읽기 prefix·부족 쓰기 불변은 충족했다. 다른 Form의 같은 실제 PID 갱신·상위 PID/다른 클래스 거부·새 부모0의 실제 Form/PID1 및 슬롯0 링크 보존을 확인했다. PATCH 대상이며 CD 제외 유지. [근거](docs/webpj-elecpj-regression-contract-2881-20261222.md)
- [x] **WB/EL-CP1544-1 UI 그림·목록·Present(E2886).** 보호 CD 마나25레코드 전체 헤더/특수/그림·투명도, NB08 전체 링크/꼬리/NUL/주변 물리와 실제 Electron Tell의 파일 Config 수명, 카메라 Draw/Present 정확1회를 확인했다. 웹51/EL14를 Node26/22에서 통과했다. [근거](docs/webpj-elecpj-ui-contract-2886-20261222.md)
- [x] **WB/EL-CP1530-1 공유 소유권 첫 대조(E2887).** CPP1530/1540의 동일 앱 두 Session Template/Pool/Hash/TYPE/Kernel·세대, 실제 Session Runtime pin, 외부 PID 생존과 검사 소유자의 명시 최종 반납을 검증했다. 웹173/EL25를 Node26/22에서 통과했다. [근거](docs/webpj-elecpj-session-owner-2887-20261222.md)
- [x] **WB/EL-CP1530-2 공유 소유권 나머지 통합.** CPP1530/1540의 실제 Host 자식 소멸 순서·AI/Player/Deck 수명·부분 생성 실패 뒤 같은 Template/현재 전역/잔류와 잘못된 owner/세대 거부를 전체 Session 조합으로 추가 대조한다. 기존 저장소 수준 단언과 E2887 부분 통과를 이 전체 완료로 합산하지 않는다. **E2923 진행:** AI→Player 링크→Deck 정리를 Host 자식 Process 소멸 전에 한 Session 종료에서 함께 관측하는 통합 시험을 `raw-campaign-session-load.test.mjs`에 더했다(소멸 시점 brain0·AI 반납·링크0·Deck 없음, 132/132 통과). **WindowTitle Load 실패 재현도 시험으로 닫았다**(제목 갱신 실패→loaded 꺼짐·앞선 설정 쓰기 보존·반복 Load 거부·반납 뒤 Gameplay 대여 없음, 133/133). **E2924 완료:** 실제 앱의 Session 생성이 옵션 단계에서 실패한 뒤에도 Template·월드 물리(Pool/Hash/TYPE)·Kernel·Gameplay·Player 기록이 그대로이고(storage 반납·세대 1·Kernel 비어 있음) 다음 Session이 같은 owner를 세대 2로 다시 빌리며, 대여 중 두 번째 Session 생성은 거부되고 세대를 올리지 않는 전체 조합 시험을 더했다(133→134). 잘못된 owner/세대 거부의 저장소 수준은 `raw-campaign-session-owners.test.mjs`(이전 세션·중복 대여·반납 증빙)가 소유한다.
- [x] **WB/EL-CP1515-2 룬 전체 통합(E2884).** 실제 Factory·Owner·Pop→Construction Form/Host/Kernel 완료→Unpop/Repop→304 예약과 PATCH 전송10→9를 연결했다. 웹73/EL5를 Node26/22에서 통과했다. CD 제외·기존 fixture 불변. [근거](docs/webpj-rune-integration-2884-20261222.md)
- [ ] **WB/EL-CP1546-3 판본별 관문·배포 확인.** 위 반영을 기존 WV/EV·WB-COST-1/EL-COST-1·EL-10·EL-11-09와 같은 실행으로 마감한다. 완료 기준: 공유 변경은 웹/Electron 관련 검사·lint·양쪽 빌드·웹 추적 번들·대응표/경계 관문 통과, 새 웹 공개 자산/EL ZIP의 생산199/200/201·299/300/301/차감·해당 언어·실제 진입 기록. LAN은 EL 자체 두 참가자/통신으로 확인하고 CPP 성공을 대신 쓰지 않는다. 정기 전체 주기는 기존대로 유지한다.

EL-10-06 복구/시작은 아래 세 하위 단위로 나눠 마감한다. 원문 저장/패킷 형식은 유지하고 Begin DWORD·phase14만으로 완료를 합성하지 않는다. 웹의 GeneralBattle 미사용과 공유 수신/수명 모듈의 실제 소비를 따로 판정한다.

- [x] **WB/EL-CP1529-1 BYTE HP 수신의 상위 바이트 잔존(E2834).** 최대5000의HP0→4864·255→5119를 재현한 뒤 BYTE 복사 성공 후 상위BYTE0 확장을 반영했다. 실제 writer/decoder/공통 수신/HP 막대의0·255·WORD256·최대값 생략·signed WORD와 wire 불변을 확인했다. 웹26·Node22 8·EL11·양쪽 lint/build·공유 관문 통과, 해당 PORT_MAP 행 base를CPP1529로 갱신했다. 실제 피해/회복·원격 막대는 EL-10-07에 남긴다. [근거](docs/webpj-elecpj-hp-byte-2834-20261221.md)

- **CP1519 메타 정보창 두 창 판정.** 웹①(메타 정보창 미사용), EL①(`client-ns-input.js`의 정상 재부착 후 소비가 E2779에서 이미 반영됨). CPP도 같은 UI 어댑터 대응으로 두 창 좌우 옵션·정렬 왕복·제외 추가/제거·87바이트 동기화·정상 종료를 확인했다. EL의 새 실행으로 세지 않으며 다른 미대조 변경·PORT_MAP 기준선을 유지한다. [CPP 근거](docs/testing/cpp-meta-info-1519-20261221.md)

- [ ] **EL-CP1518-1 메타→전투의 준비 Core 대여 검사.** 웹①(GeneralBattle 미설치), EL②. `src/network/general-battle-world-install.js:31`과 공유 `raw-campaign-session-tables.js::bind`의 기본 경로는 Player1/10BYTE Core를 요구해 원본 cleanup이 phase29/33에서 남기는 NULL을 거부한다. CPP1518은 NULL·Active0·known0·owner0/1을 그대로 빌려 실제 Login 뒤 복원을 기다리도록 고쳤다. 완료 기준: phase29/33/일반 Fort의 정상·잘못된 Core 선택을 대조하고, 실제 메타 두 Client의 입력 중 시작·최종 전투14·입력 정리·정상 종료를 EL에서 확인한다. EL-10-02의 CPP 판정 선행은 해소됐으나 EL 자체 검증은 미완료다. [CPP 근거](docs/testing/cpp-native-core-1518-20261221.md) **E2857 제품/생성자 수정 완료:** 같은 실제 cleanup의 NULL 계약과 일반/메타 포인터 검사를 보존했다(EL 관련74·웹20·공유12 통과). 실제 두 PC 입력 중 시작은 EL-9-65와 함께 미완료로 유지한다. [근거](docs/elecpj-prepared-meta-core-2857-20261221.md)

- [x] **WB/EL-CP1514-1 건설 표시의 Form 생성 전 실패 정리(E2835).** 실제 Host의 Form 생성 전 예외에서 Kernel 등록 잔류를 재현해 등록 전 지역 소멸·등록 후 Host 반납을 구분했다. 같은 Host/현재 Kernel/Form0만 반납하고 원래 예외·기존 표시/Regular·부모 체인·다음 정상 생성·Runtime pin을 보존했다. 웹55/최종12·Node22 12·EL35·양쪽 lint/build·공유 관문 통과, 두 PORT_MAP 행을CPP1514로 갱신했다. [근거](docs/webpj-elecpj-construction-cleanup-2835-20261221.md)

- **2026-12-20 재검사(오류0):** 웹1,160행·port275/session732·partial/todo0·오류0(`port-map` exit0), 판정 필요0행(① 자동6행: `EditorMapCatalogFiles`·`SoloMapCatalog`·`UberEditor.inc`·`RawPacketDelay`·`RawRootLoginReply`·`ClientMetaPointerInput`)·대응표 밖53파일이다. Electron228행은 원천과 일치하고(port122·adapt41·partial47·todo3·skip14·제외1) 경계56파일·28곳/15파일이다. Electron 도구는 base 신선도를 검사하지 않으므로 새 CPP 변경은 따로 감사한다(2026-12-19 감사에서 `UberEditor.inc` 행 base → EL-8-07, 커밋이 아닌 base 4행·실제 구현과 어긋난 todo 1행 → EL-9-69).
- <a id="el-cp1472"></a>**CP1472 시작 화면·Edit 장부 경로 이동 — 소비 완료:** 웹 세 행 ①(E2523), Electron 장부 이동 E2510·행 판정 E2758(EL-8-05). [웹 판정](docs/webpj-cp1472-startup-audit-2523-20261216.md) · [Electron 검증](docs/elecpj-editor-relocation-2510-20261216.md) · [CP1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md)
- **지난 판정(소비 완료):** CP1467·1468·1470·1471 웹②·EL②(E2301·E2303·E2331·E2332), CP1460·1461 에너지(E1876·E1878)·CP1462 MOD SP(E1880), CP1456 메타 객체 기본 이름(E2011), CP1447(E1731)·CP1448(E1774). 행별 base·근거 원문은 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 3.6절. [CP1467](docs/elecpj-current-carrier-sender-2301-20261215.md) · [CP1470](docs/elecpj-motion-current-authority-2331-20261215.md) · [CP1447](docs/webpj-cpp1447-audit-1731-20261205.md)

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9, Edit은 EL-8)의 단위 문서에 적는다.
- **대응표 밖53파일:** 모드 단독/관리11(CP1462 `ModStormPower.h` 포함)·LAN14·진단8·기존 판정14·메뉴 RGB2·길게 누르기2·최종 엔딩2파일(`FinalCampaignEnding.cpp`·`.h`, CP1476~1478; 웹 모듈은 E2797에 있음)이다. LAN14파일(7쌍)은 EL-9f2에서 모두 판정했다(E1700~E1987). 다음 재기준선 전까지 기존 완료율 분모에 섞지 않는다.
- 이전 재검사·E1511/E1721 시점의 행 base 표기 차이 원문은 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759)·[E1819 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819) 3.6절과 [기존 근거](docs/webpj-cpp-delta-20261201.md)에 있다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료. 와이드 전투 종합 확인은 M5-03·04. [해상도](docs/resolution-policy-1280-20261128.md) |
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

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[예제](shared/modding/v0/examples/session-observer.nsmod.json). WB 쪽 공개 계약·이름 정렬·모드 로드·관리 화면은 E1471~E1483에서 끝났다([근거](docs/webpj-mod-session-math-20261128.md) · [사용법](docs/webpj-mod-options-20261128.md)). cpppj는 CP-MOD-1~5를 끝냈고([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)), DN은 MOD-1만 완료했다([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)). CP1431의 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. elecpj는 같은 모드 실행기(sandbox iframe·Worker)를 쓰며 Node API를 노출하지 않는다.
- [ ] **WB-MOD 공통 적합성 시험** — 같은 모드 스크립트를 webpj와 dotnetpj·cpppj에서 돌려 결과를 비교한다. 완료 기준: WB 시험 통과와 DN MOD-4·CP-MOD-4 대조 결과 일치.
  - 완료: WB 쪽 — 공통 입력·순수 API(E1471), Chromium/Firefox 격리 5경계(E1478), 실제 Session 사건/장벽과 고정 JS 수학 285벡터(E1480) · CPP–WB 대조 — CP1397·1401·1407 일치, 계약 판정을 남길 차이 없음. [적합성 입력](shared/modding/v0/conformance/README.md)
  - [ ] **WB-MOD-01 DN 결과 수집** [DN 선행] — DN MOD-2~4 구현으로 같은 패키지·정규화 입력의 결과를 낸다(DN 인계 담당, 착수 시점 사용자 결정). 완료 기준: DN 결과가 공통 형식으로 남는다.
  - [ ] **WB-MOD-02 DN–WB 대조** [검증] — 완료 기준: 정규화 출력·RNG·수학 비트가 일치하고, 차이가 있으면 계약 문서에 판정을 남긴다. WV-1.

<a id="wb-skm"></a>

- [x] **WB-SKM-01 스커미시 시작 섬 후보 2건 판정(E2840).** 실제 공유 Session/Pool/Graph/Template로 두 참가자 월드를 후보별 생성했다. `sh3_n_2`4·`tnron51`4는 만HP·강제정지0인데 지지 지면이 없어 이동 불가를 재현했다. 두 후보를 제외해 CPP1504와 같은20후보로 정리하고 공개 fort12→10(자산513→511)으로 줄였다. 남은20후보와 각 대조 사제의 지면/이동 가능 판정, 공유38/38(Node26/22)·Electron 관련18/18·양쪽 빌드/관문을 확인했다. 원본과 공통 자료는 보존했다. [근거](docs/webpj-elecpj-skirmish-ground-2840-20261221.md)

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
  - [x] **WB-L13-04 독일어 `Quit` 계열 오역 교정(공통1506).** 공통 자료와 웹 공개 사본을 교정·재생성했고 자산 일치 및 웹/Electron 관련 검사를 통과했다. [근거](docs/language-german-quit-1506-20261221.md)
  - [ ] **WB-L13-05 일본어 LAN 전용 27문구** [사용자] — E2807에서 AI가 작성했다(독일어·프랑스어·스페인어의 같은 문구는 WB-L13-01~03에서 함께 본다). 완료 기준: 검수 결과와 지적 반영 기록. UV-3.

## 4. 남은 차이와 검증 한계

영역별 서술 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 4절에 있다.

| 영역 | 남은 확인 |
| --- | --- |
| 지도·지형 | 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증(합성 검사는 별도). [근거](docs/webpj-terrain-residual-audit-20261128.md) |
| 시작 화면 | 의도적 차이(2026-12-20 사용자 요청): 로딩 → 시작 그림 세 장 → ‘클릭하여 시작’ → 메뉴 순서(E2812), 로딩 화면에 게임 제목 없음(E2815). ‘클릭하여 시작’과 이 로딩 화면은 webpj·elecpj 자체 화면이다. 눈 확인은 WB-UC-02·EL-11-09. |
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
- Electron 전체는 LAN 재생 15개(`tests/cpp-runtime-crt-start.test.mjs`)를 다섯 묶음으로 나눠 나머지와 함께 여섯 프로세스로 돌리면 약833초다(한 프로세스1,666초). 시험 수 합산 방법은 [E2814](docs/webpj-elecpj-regression-2814-20261220.md)를 따른다.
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
- **2026-12-20 난이도 변경:** AGENTS 11차의 5단계 수치·양 끝 난이도 숨김/조건부 영구 해금·Reset All 초기화를 webpj와 공유하고, 저장 파일은 cpppj와 호환시킨다. 공유 구현·웹 검증은 E2820, [EL-DIFF-1](#difficulty-system-change) 파일/새 배포 검증은 E2821 완료다.

### 7.2 구조와 공유 원칙(EL-0, E1506)

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 228행:** mp91·edit42·host37·legacy1·root57. 2026-12-21 E2865 집계는 port124·adapt42·partial47·todo0·skip14·제외1이며 mp는 port41·adapt5·partial45, edit는 port37·adapt3·partial2, host는 port1·adapt22·skip14, root는 port45·adapt12다. 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다(base 신선도는 보지 않아 새 CPP 변경은 3.6절처럼 따로 감사한다). [E2693](docs/elecpj-meta-port-map-2693-20261217.md).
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
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 일부(FSR 1.0·고해상도12개·안티앨리어싱·AMD C++ 대조·성능 완료; 다른 GPU 픽셀·성능·다중 모니터 EL-6-03·05·07 장치 확인 남음) |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | **완료(E2021~E2028, WebMCP 미지원 → electron-mcp-server)** |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(목록·저장/cpppj 교차·객체/섬/지형 편집·Test Battle·시나리오 UI·원본 대조 완료; 유닛·다리 배치 사용자 확인 EL-8-03·04, 대응표 행 기록 EL-8-07은 E2865, 한국어 문구 EL-8-08은 E2841 완료) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(서버·전송·대기실·전투 시작·저장·재접속 배선·실제 두 창·같은 입력 재생·메타 장면과 시작 인계 구현까지 완료, 묶음은2절; EL-9-02~16·19·27·31·33~36·38~41·46·51·54·64·65·68~70 남음) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 일부(EL-10a Edit·UCM 5건 E2152~E2172·NB31 EL-10b7 E2173 완료, 멀티 7건 중 EL-10-01 NB09 E2787·EL-10-06 NB30 E2880 완료, EL-10-02~05·07 남음) |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525와 Linux x64 c1 E2185 완료; Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02) 실제 실행, Linux 새 ZIP·이름공간 제한·아이콘(EL-11-03~05 E2351 완료, 공백 경로 EL-11-08 남음), 맥(EL-11-06·07) 실행, 최근 변경의 새 배포본 확인(EL-11-09) 남음 — c3a·d1 코드는 E2270 사용자 지정 선착수) |
| EL-12 | 보안·CSP·외부 접속 문서 | **완료**(최종 재감사 E2791; 이후 새 IPC·권한·외부 접속이 바뀌면 그 부분만 재확인) |
| EL-13 | 문서·사용법 | **완료(E1722·E2182~E2183, README·실행 파일/도구 사용법·기술 도움말)** |

### 7.4 단계별 체크

끝난 세부 체크의 연결·검증 전문은 날짜별 보관본 7.4절(최근 [E2756](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425), 전체 목록은 0.1절 [완료 이력 요약](#e951-e1081))에 있고, 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문이 있다. **2026-12-15 E2320 뒤 정리부터 체크 목록은 최대 2단계**(상위 `EL-n` → 작업 항목 `EL-n-NN`)이고 그 아래는 설명 bullet 1단계만 둔다. 상위마다 ‘완료(…)’ 요약 줄과 남은 작업 항목을 두며(끝난 세부를 부모의 ‘완료:’ 줄로 모으는 2026-12-08 사용자 결정의 연장), 항목 끝 표지와 묶음 ID(EV·UV)는 [0.13](#verification-bundles), 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)를 따른다. 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후57, E2237 이후 현재56)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5<a id="el-5"></a> 해상도·전체화면·종료.** 완료 기준: 종료·해상도 목록·전체화면 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트)·EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6)·EL-5a1a 종료 진단 도구/비교 기준선(E1718, 제품 코드 변경 없음)·EL-5c1 전체화면 전환·저장(E1521, 두 Options·Alt+Enter·15초 복구·cpppj 호환 왕복·전체화면 재실행)·EL-5c2 전체화면 입력(E1522, F12 원본 커서·레터박스 밖 모니터 끝 스크롤)·메인 메뉴 전 소프트웨어 커서 정지 교정(E2811). [커서](docs/elecpj-cursor-before-menu-2811-20261220.md) · [종료](docs/elecpj-quit-20261201.md) · [해상도](docs/elecpj-resolution-20261201.md) · [진단](docs/elecpj-quit-isolation-1718-20261204.md)
  - [ ] **EL-5-01 창 반납 뒤 간헐 종료 지연 원인** (EL-5a1b) [검증] — E1715 첫 개발/E1717 첫 배포의30초 초과와 E1762 배포 peer 약20초 지연의 원인은 미확정이다(E1718~E1721 실제 창·E1992 새 배포 두 차례 약148~182ms 종료0으로 재현 없음). 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 기한 연장·강제 종료·미재현만으로 완료하지 않고 다른 채팅 프로세스를 종료하지 않는다. 완료 기준: 새 지연의 원인 구분 기록(LAN 실물 검증 마감 전 재감사). EV-5. [E1762](docs/elecpj-multiplayer-menu-1762-20261205.md) · [E1992](docs/elecpj-packaged-lan-start-1992-20261212.md)
  - [ ] **EL-5-02 다중 모니터·재실행** (EL-5c3) [장치] — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록(현재 DISPLAY1 하나). UV-4.
- [ ] **EL-6<a id="el-6"></a> 업스케일링(8차)·안티앨리어싱(후순위).** 완료 기준: FSR 1.0 또는 준하는 방식(WebGL2 표시 경로·EASU/RCAS 이식, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경 선택 차단)의 옵션·자동 전환·미지원 처리 검사와 화면 확인, 안티앨리어싱 옵션(기본 꺼짐)과 화면 확인.
  - 완료(E2080~E2192·E2407·E2759·E2760): 대체 확대 장치·FSR 1.0 제품 결선과 C++ 픽셀 대조·옵션/미지원 처리·업스케일 해상도12개·강제125/150/200% 배율·대응표 판정·WebGL2 미지원 별도 프로세스(EL-6-06), 안티앨리어싱(EL-6-08·09, `GpuPresenter.cpp` 행 adapt), SwiftShader 4K 잔여 판정·1-1 장면 AMD 오차0·이 PC 성능 p50 기본31.2ms/4K62.6ms(EL-6-01·02·04). [제품 FSR](docs/elecpj-fsr-product-2123-20261212.md) · [안티앨리어싱](docs/elecpj-anti-aliasing-2759-20261217.md) · [FSR 장면](docs/elecpj-fsr-scenes-2760-20261218.md) · [WebGL2 미지원](docs/elecpj-webgl-unavailable-2407-20261216.md)
  - [ ] **EL-6-03 다른 물리 GPU 픽셀 대조** (EL-6a1b8b3) [장치] — 완료 기준: 다른 GPU 장치의 같은 대조 기록. UV-5.
  - [ ] **EL-6-05 다른 GPU/기기 성능** (EL-6a1b9b) [장치] — 완료 기준: 다른 장치의 같은 측정 기록. UV-5.
  - [ ] **EL-6-07 다른 DPI·다중 모니터 선택/복구** (EL-6a3d2) [장치] — 완료 기준: 실제 다른 배율·두 번째 모니터에서 선택/복구 확인 기록. UV-4.
- [x] **EL-7 4차 MCP(E2021~E2028).** WebMCP는 Electron 45.5.0 실제 앱에서 출처 격리 부족으로 미지원 판정(EL-7a, E2021)해 D-EL-3대로 [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 고정 로컬 설치·Netstorm 전용 포트/페이지 제한으로 연결했고(EL-7b, 대상 조회 경계 E2022·연결 E2025), 명시 MCP 모드의 게임 도구5·마우스/키 입력·Canvas PNG·소리 포함 WebM 녹화와 게임 반납·재초기화를 실제 창에서 확인했다(EL-7c, E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법·검증](docs/elecpj-mcp-local-2025-20261212.md) · [녹화](docs/elecpj-mcp-recording-2028-20261212.md)
  - 미해결 관측(E2636): Electron 정기 전체 첫 실행에서 `netstorm-mcp-server.test.mjs`의 첫 `list_pages`가 빈 목록이었다(단독 1/1 통과). E2641이 실패 메시지에 요청 경로·시각·응답 완료 여부를 더했고 그 뒤 E2814까지의 Electron 전체에서 이 시험의 재발이 없다(E2773·E2805 첫 실행 실패는 다른 시험). 재발하면 그 진단으로 원인을 판정해 새 항목(EL-7-01)으로 등록한다(EL-7 완료 상태는 유지). [E2636](docs/elecpj-electron-regression-failure-2636-20261217.md) · [E2641](docs/elecpj-mcp-regression-diagnostic-2641-20261217.md)
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀, 새 맵 생성과 섬·다리 배치 조작.
  - 완료(EL-8a·b·c·d·e·f, E1526~E2144): 맵 목록·파일(두 경로·무제한 목록·스크롤), CPP 양방향 저장 교차, Test Battle 왕복·기본 English 생성, 시나리오 편집 UI, <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창**(E1604~E1606, [공통 계약](LEFT_JOBS.md#edit-first-load)), 재초기화 뒤 편집 수명, 편집 세션·입력·섬/다리·신전·간헐천·회복 주문 저장. [목록](docs/elecpj-editor-list-ui-20261201.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md) · [Test Battle](docs/elecpj-editor-test-battle-return-1620-20261203.md) · [객체 입력](docs/elecpj-editor-object-input-1609-20261202.md)
  - 완료(제보·후속·대조): 한국어 섬 배치 대화상자 예외 수정(E2485)·CP1472 편집 장부 이동(EL-CP1472-1 E2510, [3.6](#el-cp1472))·대응표 판정(EL-8-05, E2758) · <a id="el-8b3b2"></a>원본 10.78 편집기의 간헐천·회복 주문 같은 장면 대조 일치(EL-8-01·02, E2790) · 첫 진입 로딩창 재확인(E2808)과 이관 뒤 재진입 로딩창(E2809). [로딩창](docs/elecpj-edit-first-loading-check-20261220.md) · [섬 배치](docs/elecpj-korean-island-dialog-2485-20261216.md) · [원본 대조](docs/elecpj-original-editor-compare-2790-20261218.md)
  - [ ] **EL-8-03 편집 중 유닛·다리 배치** (EL-8b3b2c) [사용자] — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’)의 편집 Session 입력과 Save as 재열기. 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 완료 기준: 사용자 확인 기록. UV-2.
  - [ ] **EL-8-04 새 맵 다리 배치·저장/재열기** (EL-8b4e) [사용자] — 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 기존 맵의 다리 이동/삭제 검사는 E1597~E1601·E1609이고, 중단된 E2079 탐색은 완료가 아니다. 완료 기준: 사용자 확인 기록. UV-2.
  - [x] **EL-8-07 `UberEditor.inc` 대응표 행 판정(E2865)** [판정] — E2796 제품/개발·배포 실제 취소 복귀와 CP1479를 대조하여 base를 `699a0c26d`로 갱신했다. 이후 CP1527 InspectSaved는 별도 EL-CP1527-1에 미완료로 유지하고 행 partial을 보존했다. [근거](docs/elecpj-port-map-corrections-2865-20261221.md)
  - [x] **EL-8-08 한국어 Edit 메뉴 문구 누락(E2841).** 공통표와 같은8개 값·공개 자산을 보완했다. 실제 창에서 추가 발견한 Set All Bridge도 제품 표시 경계에서 번역했다. 한국어 Game/Edit/다리 수준·Test Battle/편집 복귀와 실제 사람 이름을 확인했고 오류/외부 요청0·정상 종료0이다. 원문 메뉴216행을 유지해 관련12/12(Node26/22)·웹50/50·양쪽 빌드/관문을 통과했다. 유닛/다리 배치 없음. [근거](docs/elecpj-editor-korean-2841-20261221.md)
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - 완료(EL-9a·b, E1632~E1716): 로컬 서버를 내부 Node worker로 이식(별도 R.exe 없음)·Client TCP/UDP 전송/수명, 개발/배포 두 앱. [앱/배포](docs/elecpj-local-root-app-1692-20261204.md) · [UDP 앱](docs/elecpj-lan-udp-app-1708-20261204.md)
  - 완료(EL-9c·e1·e2, E1719~E2195): 검색·접속·옵션·일반 Fort 로컬 대기실, 일반 전투 시작과 두 앱 Start, Native 송신/로그인 수신, 진행 상태 저장과 C++ checkpoint 교차39건, 멀티플레이어 진입 뒤 화면의 한국어·네 언어 문구(E2806·E2807). [문구](docs/elecpj-multiplayer-korean-2806-20261220.md) · [검색](docs/elecpj-local-server-discovery-1719-20261204.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md)
  - <a id="el-9e3c1-progress"></a>완료(EL-9e3 재접속 배선·세 Client 선행·EL-9e4 실제 두 창, E1860~E2020): 복구 자료/저장소·재접속 결정/인계·State15 인수·Native 건설/Carrier·두 창 Start/전투/재접속. `UberReconnect.inc`는 Electron 행 partial. [캡슐](docs/elecpj-mod-lan-recovery-capsule-1860-20261209.md) · [배포 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [감시 Poll](docs/elecpj-health-frame-1900-20261211.md)
  - 완료(같은 조건 C++ 대조·원격 수입, E2005~E2323): 세 Client 부분 대조, C++ 세 창 전체 장면·패킷505건, 같은 입력 JS 재생의 세 역할 전체 Session 일치, 덤프 밖 전역 일부·건설 기록, EL-9-01 수입 재생(remote6440까지20,384작업, 차이0). [전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md) · [수입](docs/elecpj-native-content-income-2323-20261215.md)
  - 완료(판정·교차 자료): 대응표 밖 LAN14파일 7쌍(EL-9f2)·복구 자료 C++ 교차·메타 그림 삭제 대조·<a id="el-mp-unassigned"></a>미배정 mp todo13행 담당 배정(E2197). [복구 판정](docs/elecpj-lan-recovery-audit-1987-20261212.md) · [배정](docs/elecpj-meta-todo-assignment-2197-20261213.md)
  - <a id="el-9e3c1i"></a>**A. 같은 조건 C++↔JS 전체 LAN 장면(옛 i3a2d2, EV-1·EV-2).** 완료 기준: 서버 +4/+6/+36/+42·예측 영역·Client 시계 차이와 덤프 밖 전역이 로컬 장식·시간차·실제 결함으로 원인별 판정되고 결함은 수정된다. C++↔JS 같은 역할 일치를 Client 간 동일성으로, 합성 지도·Deck·외부 장치 대조를 전체 장면 일치로 세지 않는다.
  - 완료(EL-9-01, E2323): E2303 실제 세 Client 입력의 두 번째/세 번째 다리·이동·자연 수입을 remote6440까지20,384작업 재생했다. Native 내용물·HP/보상·공통 삭제의 장기 소유자 누락 수정 후 Node26/22의 전체 Session6개·기존 관측 전역 차이0, 수입 할당1회·SP1100→1300을 확인했다. [근거](docs/elecpj-native-content-income-2323-20261215.md).
  - [x] **EL-9-02 Gameplay 전역** (옛 d2b) [검증] — 22필드·권한·배열(E2326·E2328), 이동 현재 권한·모드·두 TYPE(CP1470·1471, E2331·E2332), 하위 owner(Player/커서/선택/finder/world/에너지·카메라/진단) 관측기·수집·재생 결선(E2333·E2335·E2337)까지 했다. E2396 재생에서 host begin의 Gameplay 비교는 통과했으나 이후 State 진행창 차이로 전체 대조 전이다(EL-9-51). 완료 기준: 같은 입력 C++↔JS 대조 기록. EV-1. **E2895:** 현재 CPP(`e1a3c421c`) 세 창 수집을 같은 입력으로 끝까지 재생해 통과했다(begin·settled, 세 역할, 연결 관측 판 3 포함). [근거](docs/elecpj-current-cpp-lan-replay-2895-20261222.md) Gameplay 전역 비교 차이0.
  - [x] **EL-9-03 표면·건설 전역** (옛 d2c) [검증] — TYPE(E2338·E2340)·SID 풀/해시/spot(E2342·E2344)·정적 SID 목록·섬(E2362~E2370, 실제 수집 E2374)·청크 지도(E2387~E2395, 실제 수집 E2396·숫자 방향 교정 E2401)의 독립 관측·같은 요청 수집·재생 결선을 마쳤다. 남은 것은 새 실제 자료의 같은 입력 재생 대조(EL-9-51 뒤)와 Session 덤프 밖 배치·도장/투표·보상의 필요 물리·대여 수명이다. 완료 기준: 같은 입력 대조 기록. EV-1. **E2895:** 현재 CPP(`e1a3c421c`) 세 창 수집을 같은 입력으로 끝까지 재생해 통과했다(begin·settled, 세 역할, 연결 관측 판 3 포함). [근거](docs/elecpj-current-cpp-lan-replay-2895-20261222.md) 표면 TYPE·공간·목록·청크 비교 차이0(Session 덤프 밖 배치·도장/투표·보상은 이후 장면 수집에서 대조).
  - [x] **EL-9-04 State·연결 전역** (옛 d2d) [검증] — LocalState·시계·활동(E2346·E2348·E2352·E2353)과 연결 Registry(E2347·E2356·E2358·E2359·E2361)의 독립 관측·C++ 결선·수집·재생 결선을 마쳤다(미등록 노드 물리는 미해결, E2356). 남은 것은 실제 새 수집 자료 대조, 버퍼·지연 큐·패킷 장부·복구 원문(회귀 중 검토 초안 `extracted/e2355-registry-review/PLAN.md`)과 재접속/메타 잔여의 구분이다. Client 장기 설정·Chat·주변음·시간 감시 연결(E2377~E2404)은 E2396 진단 차이 해소의 일부다. 완료 기준: 같은 입력 대조 기록. EV-1. **E2895:** 현재 CPP(`e1a3c421c`) 세 창 수집을 같은 입력으로 끝까지 재생해 통과했다(begin·settled, 세 역할, 연결 관측 판 3 포함). [근거](docs/elecpj-current-cpp-lan-replay-2895-20261222.md) LocalState·연결 Registry(지연 큐 내용 포함 판 3) 비교 차이0·미해결0. 복구 원문·재접속/메타 잔여는 EL-9-11~16 몫이다.
  - [x] **EL-9-05 Player·Fort·UI 전역** (옛 d2e) [검증] — Player/Core/Fort/변환/배지와 해당 장면에서 활성인 입력·창·문자 전역. Subscriber·배지는 회귀 중 JS 합성 초안만 있다(`extracted/e2353-subscriber-draft/PLAN.md`·`extracted/e2354-badges-draft/PLAN.md`, C++ 원문 대조 전). 표시·오디오·미사용 메타는 기존 별도 작업에 연결한다. 완료 기준: 같은 입력 대조 기록. EV-1. **E2922 완료:** C++ 원문 대조를 마쳤다. 생산 Deck 관측을 판 2로 확장해 같은 요청의 Subscriber(my/login/handle 64B)·Fort 현재/pending 이름·선택 모드·배지 장부 28×220바이트를 읽고, 새 실행 e2923과 기존 Fort 두 번째 실행 e2924 모두 세 역할 begin/settled에서 차이 0으로 정식 등록했다([기록](docs/elecpj-production-deck-observation-2900-20261222.md#관측-판-2-subscriberfort-이름배지-장부e2922-el-9-05)). 초안(`extracted/e2353-subscriber-draft`·`e2354-badges-draft`)은 이 실제 관측으로 대체한다. Player/Core는 Gameplay owner·Player 기록 관측, 입력·창·문자 전역은 Gump 일련번호·등록부·입력 큐 대조(e2895~e2924)가 소유하고, Fort 변환표 255바이트는 할당 직후 초기화되지 않은 바이트라 관측 대상이 아니다.
  - <a id="el-9-nsinfo"></a>**A-1. NSInfo 실제 HUD와 E2396 재생 진행창 대조(EV-1).** E2412 재생의 진행창 serial 차이 원인 후보로 시작했다. 2026-12-16 미러 초안(`extracted/e2401-monitor-draft/mirror/`)은 EL-9-43~45·48·49로 모두 제품에 옮겼다. 시험용 대역을 쓴 부분은 제품 화면·LAN 일치로 세지 않는다.
  - 완료: EL-9-43 정리 순서(E2426) · EL-9-44 메뉴 장치 대여(E2428, 공유 웹 소스) · EL-9-45 실제 생성 조립(E2430) · EL-9-53 Uber 선택 지식 공장(E2433) · EL-9-47 메타 전투 설정 관측 빌드(E2432) · EL-9-48 PlayerInfo 입력 이전(E2434) · EL-9-49 BattleInfo 전투 옵션 관측 보존(E2551) · EL-9-50 `replaceUber` State7 재생성 시점(E2553) · EL-9-52 건설 기록 자연 배치의 C++ CRT 전체 바이트 대조(E2624). 실제 UI/CS/송신은 EL-9-22·23·25에 남는다. [생성 조립](docs/elecpj-ns-info-create-2430-20261216.md) · [State7 시점](docs/elecpj-lan-replace-uber-2553-20261216.md) · [자연 배치](docs/elecpj-build-record-placement-2624-20261217.md)
  - [ ] **EL-9-46 NSInfo 실제 장치·HUD 결선** [구현] — 입력 분배·조립 공장(E2524~E2539), 제품 공장 등록(E2541)·숨김 루트/참가자8행/버튼 출력(E2550)·130개 자식 C++ 대조(E2555)·메타 수신 갱신(E2574)까지 했다. 남은 것은 실제 메타 장면에서의 표시·입력·종단 대조와, 1ah/1bh 인계 뒤에도 Electron 네트워크 Client가 같은 Meta Runtime을 계속 가지므로 전투 뒤 메타 복귀 수명 확인이다(E2801 한계). 완료 기준: 제품 호출자(grep)와 실제 이벤트/그리기/해제 순서의 cpppj 대조, Electron 대응표 `HudNsInfoMeta`·`NativeNsInfoInput`·`HudPlayerButtonDraw` 행 status·note 갱신. EV-1(EL-9-51). [제품 공장](docs/elecpj-ns-hud-product-2541-20261216.md) · [130개 자식](docs/elecpj-ns-hud-count-2555-20261216.md) · [수신 갱신](docs/elecpj-ns-info-refresh-2574-20261217.md)
  - [x] **EL-9-64 LAN 진입 전 Gump serial 36 차이 원인(E2891 판정 완료: 메뉴 이전 일시 Gump 18 + 메뉴 시점 살아 있는 18=메인 메뉴 부모/Stone 17+1, [근거](docs/elecpj-lan-serial-origin-2891-20261222.md); 수정은 EL-9-74)** [판정] — E2563에서 현재 HUD를 적용한 뒤에도 host begin serial은 JS832/C++868이다. E2565 Fort 선행 count는 모두 201이고 serial은 556/592, E2567 분할선·NSInfo 루트도 모두 36 차이, E2568 메인 메뉴 count/serial은 C++185/371·JS167/335(첫 NSInfo 루트 200·182)라 차이는 NSInfo 생성 이전부터 있다. 원인 후보는 C++ 실제 Gump 메인 메뉴와 웹 별도 UI의 생성 차이다. 완료 기준: 차이가 처음 생기는 단계와 원인 판정(임의 보정 없음), 결함이면 수정 항목 등록. EV-1. [E2567](docs/elecpj-lan-hud-serial-2567-20261217.md) · [E2568](docs/elecpj-lan-menu-serial-2568-20261217.md) E2889 최신 CPP `e1a3c421c` 세 창 수집/현재 재생에서도 host begin CPP868/JS832·차36을 재현했다. 원인은 미판정이며 새 정규 fixture `cpp-lan-socket-input-e2889`와 [중지 인계](docs/elecpj-current-cpp-lan-reference-2889-20261222.md)를 보존했다.
  - [x] **EL-9-74 시작~메뉴 Gump 등록부 생성 순서 CPP 일치(E2894 완료)** — 사용자 답이 없어 권장안(그림자 노드, 비교 약화 없음)으로 진행했다. Electron 전용 `host-display-shadow.js`가 첫 메뉴 묶음·인트로 영상·배경 GIF·둘째 메뉴 묶음을 CPP 순서·크기로 등록하며 E2396 첫 메뉴가 count/serial 185/371·NSInfo 200·Fort NSInfo 385로 CPP와 일치한다. Electron 일반4,045/4,045, 새 4/4, LAN15는 과거 오라클로 그대로 실패. 다음은 EL-9-51(재생이 다음 단계 CRT 시계 위치에서 멈춤). [근거](docs/elecpj-host-display-shadow-2894-20261222.md) · [판정](docs/elecpj-lan-serial-origin-2891-20261222.md)
  - [x] **EL-9-51 E2396 재생 진행창 재대조** [검증] — EL-9-64 뒤 `elecpj/tests/fixtures/cpp-lan-socket-input-e2396` 입력을 다시 재생한다(host begin serial은 E2412 JS312 → E2563 현재 HUD 적용 뒤 JS832, C++868). E2418 Gump 보고(`elecpj/tests/fixtures/cpp-lan-gump-reports-e2396`, host frame57 201/592·대기 192/644·시작 175/947)와 JS 관측이 같은 처리 단계인지 먼저 확인하고 count/serial을 비교한다. 완료 기준: host·peer·remote의 Fort·대기·시작·안정화 시점 차이0 또는 원인 판정(임의 보정 없음)과 이어지는 재생 범위 기록. EV-1. [E2412](docs/elecpj-build-recorder-owner-2412-20261216.md) · [E2418](docs/elecpj-gump-report-2418-20261216.md) · [E2563](docs/elecpj-lan-serial-diagnostic-2563-20261217.md) **E2895:** EL-9-74 뒤 새 CPP 자료(E2889) 재생은 host begin 전부 통과하고 최초 차이가 peer begin Registry `delay-queue-content` 미해결 2슬롯(관측기가 지연 큐 바이트를 내지 않음)으로 옮겨 갔다. 다음은 관측기에 큐 바이트 덤프를 더한 재수집과 비교기 확장이다. [근거](docs/elecpj-host-display-shadow-2894-20261222.md) **E2895:** 현재 CPP(`e1a3c421c`) 세 창 수집을 같은 입력으로 끝까지 재생해 통과했다(begin·settled, 세 역할, 연결 관측 판 3 포함). [근거](docs/elecpj-current-cpp-lan-replay-2895-20261222.md) E2396 입력은 더 이전 CPP의 오라클이라 현재 CPP 캡처가 대체한다.
  - [x] **EL-9-06 다른 시작 상태** (옛 d2f) [검증] — 첫 SP 읽기와 쓰기의 순서를 포함해 다른 실제 시작 상태를 골라 같은 입력 결과와 관측 범위를 판정한다. 완료 기준: 판정 기록. EV-2. **E2922 완료(판정):** 현재 CPP 수집·같은 입력 재생으로 다음 실제 시작 상태를 모두 닫았다. ① 새 사용자 폴더에서 게임이 직접 만든 Fort로 시작(e2895·e2897·e2900·e2901·e2914: State 할당·첫 SP 읽기/쓰기·수입 할당 포함), ② 기존 Fort·저장 Deck·저장 옵션으로 시작하는 두 번째 실행(e2918: 새 State 할당 없음, `ReadMoney` 난수 160·`WriteFortSp` 1536·`SaveFortMoney` 1010까지 게임 난수열이 CPP와 같고 Session·Gump·시각·Deck 차이 0), ③ 부팅 설정 분기(`getTeleportTechFree=1`: e2901, `intro` 보정: e2918). 복구 저장(`!state.dat`) 시작은 재접속 항목(EL-9-11·12)의 범위다. 관측 범위: 세 역할의 Session 전체·Registry·Deck·Gump 일련번호·시각·난수는 위 정식 시험이 소유한다.
  - [x] **EL-9-07 자연 저장 Deck C++ 입력 수집** (옛 b10a) [검증] — E2193 세 본문은00이었다. 완료 기준: 실제 C++ 세 창 LAN 전투에서 비어 있지 않은 Deck이 자연 저장되는 같은 실행의 입력/시각/IO·전체 장면을 독립 자료로 보존한 기록(합성 Deck 없음). EV-2. **E2913 진행:** 현재 CPP 수집 e2900(free=0)·e2901(free=1)의 세 역할 `*.fort`(1,336~1,342바이트)에는 게임이 종료 때 자연 저장한 **비어 있지 않은 Deck 항목**(`0x85/0x99, 1, 1`)이 들어 있고 같은 실행의 입력·시각·IO·Session·Deck 관측과 함께 fixture에 보존돼 있다(합성 Deck 없음). 남은 것: 이 저장본을 다음 전투가 적재하는 두 번째 실행 수집(수집 도구는 새 사용자 루트만 허용). **E2915 진행:** 수집 도구에 `--reuse-user-from <이전 수집 폴더>`(각 역할 UserData를 새 폴더로 복사, 이전 관측 출력 `Diagnostics`만 제외)를 구현했다. 이 상태로 두 번째 실행을 시작하면 로비 입력이 달라진다: 기존 `ScenePeer.fort`가 있는 Peer는 Multiplayer→이름→Fort 선택(`screen:480,420`) 뒤 로비가 아니라 `loading` 페이지로 가 `Join Local Battle`을 찾지 못한다(Host는 로비 진입). 다음: 기존 Fort 선택의 실제 화면(Fort 목록)과 클릭 위치를 확인해 두 번째 실행용 로비 입력을 정하고, 포장기가 시작 시점 파일(`CustomMaps/D/*.fort`·`Saves`)을 보존하며 재생 하네스가 JS 저장소에 미리 넣게 한다. **E2916:** `--reuse-user-from`의 두 번째 실행 입력은 복구 저장(`Saves/!state.dat`·`!state.dat.lan`)을 제외해야 로비 흐름이 첫 실행과 같다(복구 파일이 있으면 'Reconnecting to Game Server'·`mod-recovery-error` 화면이 먼저 뜬다). 이 조정으로 두 번째 실행 수집이 통과했고(세 창 정상 종료) 멀티플레이 옵션 화면의 `Save Game`에 이전 Fort 이름이 채워진다. 그러나 첫 실행(ws-runtime)이 종료 때 저장한 Peer Deck 항목(`0x4b`·`0x80`)은 두 번째 실행 begin Deck(개수 0)에 나타나지 않고 종료 저장본에서도 사라진다 — Fort 파일의 Deck이 적재되는 경로(로그인 `Fort` 패킷의 `LoadFortDeck`)와 저장 형식을 CPP에서 확인해야 EL-9-07의 '자연 저장 Deck 적재'를 수집할 수 있다. **E2917 완료:** 호출 스택 추적으로 CPP가 두 번째 실행의 Fort 설치 단계에서 저장된 Deck(`0x4b`·`0x80`)을 실제로 적재함을 확인했고(전투 begin에는 풀 초기화로 남지 않음), 자연 저장 Deck 수집은 e2914 fixture와 두 번째 실행 자료로 충족된다. [근거](docs/elecpj-production-deck-observation-2900-20261222.md)
  - [x] **EL-9-08 자연 저장 Deck 같은 입력 JS 대조** (옛 b10b) [검증] — 완료 기준: EL-9-07 입력의 일반 로드·전체 Session을 JS 세 Client로 재생해 무시0/차이0 또는 원인 판정 기록. EV-2. **E2913 진행:** 같은 입력의 JS 세 Client 재생(e2900·e2901)은 Session·Deck·시각이 차이 0이다. 종료 때 저장되는 `*.fort` 바이트 대조는 재생이 C++ 종료 시점까지 가지 않아 아직 못 했고, 두 번째 실행(EL-9-07)에서 적재되는 저장 Deck의 JS 로드 대조가 남는다. **E2915 진행:** 수집 도구에 `--reuse-user-from <이전 수집 폴더>`(각 역할 UserData를 새 폴더로 복사, 이전 관측 출력 `Diagnostics`만 제외)를 구현했다. 이 상태로 두 번째 실행을 시작하면 로비 입력이 달라진다: 기존 `ScenePeer.fort`가 있는 Peer는 Multiplayer→이름→Fort 선택(`screen:480,420`) 뒤 로비가 아니라 `loading` 페이지로 가 `Join Local Battle`을 찾지 못한다(Host는 로비 진입). 다음: 기존 Fort 선택의 실제 화면(Fort 목록)과 클릭 위치를 확인해 두 번째 실행용 로비 입력을 정하고, 포장기가 시작 시점 파일(`CustomMaps/D/*.fort`·`Saves`)을 보존하며 재생 하네스가 JS 저장소에 미리 넣게 한다. **E2917:** 남은 대조는 CPP의 설치 단계 Deck 적재(Peer `deckCount=2`)와 JS의 같은 파일 읽기이며 시작 파일 보존·미리 넣기가 필요하다. **E2918 진행:** 수집 도구가 두 번째 실행의 시작 Fort를 `startup.fort`로 보존하고(`startupFort` 선언), 포장기·`cpp-lan-socket-input.mjs`·`cpp-startup-config.mjs`·재생 하네스(`cpp-runtime-lan-support.mjs`)가 이를 `<role>.startup.fort`로 담아 임시 작업 폴더의 `D/Scene<역할>.fort`에 미리 두도록 했다(두 번째 실행에는 State 할당 관측이 없어 `--state-allocation` 없이 포장). 두 번째 실행 수집(`extracted/run2-fixture`, Git 제외)의 첫 재생 차이: State 3 준비의 `EditorLocalTransport.open → #initialize`가 기존 Fort가 있을 때 시계(`wallSeconds`)를 읽는데 CPP 기록은 그 자리에 프레임 경계가 먼저다(`C++ 시각 재생 순서 불일치: 요청1, 관측4`). 다음: 기존 Fort 시작에서 CPP가 시각을 읽는 호출 위치를 스택 추적으로 확인해 JS의 읽기 시점을 맞춘다. 정식 시험 등록은 그 뒤. **E2919:** 두 번째 실행 재생의 앞 차이 둘을 정리했다. ① 저장된 `Saves/options.cfg`의 `intro=1`이 C++ 두 번째 실행에서 인트로 영상 흐름(State 39/40의 수 초 시계 읽기, 시각 테이프 약 99M 호출)을 만들었다 — Electron은 영상을 제외(D-EL-2)하므로 두 번째 실행 수집은 `--extra-setting intro=0`으로 첫 실행과 같은 State 흐름을 쓰고 재생기는 부팅 설정의 `intro`를 앱 설정에 적용한다(`startup.options.cfg`·`startup.fort`도 함께 보존/미리 배치). ② 이 보정 뒤 시각 순서는 맞고(테이프 약 42만) 다음 차이는 `input.dialog`(Multiplayer 클릭 뒤 이름 입력 창)가 JS에서 열리지 않는 것이다. CPP는 같은 입력에서 이름 창(`current_dialog 581`)을 열고 JS는 기존 `SceneHost/Peer/Remote.fort`가 시작 파일로 있으면 다른 분기를 탄다. 다음: JS의 Multiplayer 연결 진입(`MULTIPLAYER_CONNECT`·`installNetstormMultiplayerFortState`의 기존 Fort 분기)을 CPP와 대조한다. 정식 시험 등록은 그 뒤(수집 자료 `extracted/run2-runtime`·`run2-fixture`, Git 제외). **E2920:** `input.dialog` 단언은 새 Fort 흐름 전용이다(두 번째 실행은 이름 창 뒤 기존 Fort를 읽는 `READ_FORT` 경로, CPP도 `ReadExistingFortDeck`으로 저장 Deck을 적재). 이 단언을 시작 Fort가 있는 캡처에서 건너뛰고 재생하면(임시 변경, 되돌림) 한 단계 더 진행해 **난수 쌍이 CPP와 갈라진다**: `assertBoundary`의 게임 난수 JS 2990241846 대 CPP 772679697(둘째 값 동일). 기존 Fort의 비어 있지 않은 Deck 적재(`LoadFortDeck`→`OpenRestoredDeck(deck, random, seed)`, 항목 2개)에서 JS의 난수 소비가 CPP와 다른 것이 1순위 후보다. 다음: CPP 난수 호출 스택(`Random::Next` 추적)으로 설치 단계 Deck 적재의 소비 횟수를 확인해 JS `RawFortDeckLoad`/`OpenRestoredDeck`와 대조한다. 정식 등록은 그 뒤. **E2921 완료:** 원인은 Deck 적재가 아니었다. 두 번째 실행의 CPP는 Multiplayer 클릭 직후 기존 Fort를 설치하고 Multiplayer Options 모달(`ShowMultiplayerOptions`)을 띄운 채 입력을 받는다. 이 모달이 열려 있으면 `UberGump::Event`가 세계 입력 꼬리(클릭·선택 키·생산 키)를 막는다(`rawButtons_->CurrentDialog()` 관문, cpppj `UberGump.cpp` 2006행 주석). 그런데 JS는 입력 글자 `ScenePeer`의 `n`을 다음 유닛 선택(`selectNextUnit`, 모드 5)으로 받아들이고 이어 `m`·`o`는 미구현 입력으로 큐 머리에 쌓았다(3초 대기를 위한 시계 읽기 추가). 그 뒤 `screen:480,420` 클릭이 선택된 사제의 이동 명령(`RawCarrierInput.acknowledge`의 난수 `0..2000`·이동 요청)이 돼 게임 난수가 CPP와 갈라졌다(JS 2990241846 대 CPP 772679697). CPP 쪽 근거는 난수·`PriestSelectionShortcut`·`RawCarrierInput::Commit` 호출 추적(두 함수는 이 실행에서 한 번도 불리지 않음)과 시계 호출 스택 추적이다. 수정: `webpj/www/netstorm.js`의 캠페인 입력 루프가 `명령 사건이 아니고 ESC가 아닌` 입력에서 Gump의 현재 모달이 있으면 Gump로만 보내고 세계로는 보내지 않는다(웹은 기존 `_campaignInputDialogOpen` 모달과 같은 동작이라 달라지지 않는다). `elecpj/tests/cpp-runtime-crt-start.test.mjs`에 e2918(정지 프레임 759, 작업 4389)을 등록했고 시작 Fort가 있으면 이름 입력 창 단언·새 State 할당 완전 소비 단언을 건너뛴다. 결과: 세 Client의 Session·Gump 일련번호·시각·난수·Deck(Peer `deckCount=2`)이 같은 입력 재생에서 모두 같다. 종료 때 저장되는 `*.fort` 바이트 대조는 EL-9-79로 분리했다. 검사: 웹 Node26 전체 7,511/7,511 통과, 현재 CPP 재생 e2895·e2897·e2900·e2901·e2914·e2918 6/6 통과, 린트·대응표·경계·번들 최신 검사 통과.
  - [x] **EL-9-79 종료 때 저장되는 `*.fort` 바이트 대조** [검증] — EL-9-08 분리. 두 번째 실행 재생(e2918)과 자연 전투 재생(e2900·e2901·e2914)은 C++ 종료 시점까지 가지 않아 게임이 종료 때 저장하는 `Scene*.fort`(세 역할)와 JS 저장 결과의 바이트를 대조하지 못했다. 완료 기준: 같은 입력 재생을 C++ 종료 저장 시점까지 이어 JS가 만드는 `.fort`가 수집한 세 역할 파일과 같거나 원인 판정을 기록.  **E2922 완료(원인 판정):** 두 번째 실행 재생(e2918) 반납 때 JS가 저장하는 `Scene*.fort`(세 역할, 1336·1339·1338바이트)를 수집 때 C++이 종료하며 저장한 `<역할>.fort`와 바이트 단위로 비교했다. 길이가 같고 다른 곳은 두 구간뿐이다: ① 65~328바이트(스크램블된 SP 저장 영역 — `SaveFortMoney`가 `Next(1010)`·`WriteFortSp`가 `Next(32)`×1536으로 무작위 잡음 비트를 섞으므로 저장 시점의 게임 난수 상태가 다르면 달라진다. JS는 재생 정지 프레임(759)에서, C++은 몇 초 뒤 종료에서 저장), ② 1244~1246바이트 세 바이트(객체 레코드의 float 좌표 하위 바이트 — 저장 시점이 다른 움직이는 객체 위치). 그 밖의 헤더·객체·기술·Deck 항목(Peer의 `deckCount=2` 항목 포함)은 세 역할 모두 바이트가 같다. 같은 저장 시점·난수 상태까지 맞추려면 재생을 C++ 종료까지 이어야 하는데 종료 입력은 수집이 기록하지 않으므로(창 닫기), 정지 프레임 저장과의 이 차이를 원인 판정으로 닫는다.EV-2.
  - [x] **EL-9-09 Factory/상태 조합 범위** (옛 b11a) [판정] — 완료 기준: 대조할 Factory/상태 조합 목록과 선정 근거(실제 C++ 경로, E2069~E2073 부분 대조와의 관계) 기록. EV-2 선행. **E2896:** 판정 완료 — Refresh 분기 A~H와 기존 E2069·E2071·E2073 대조의 관계, EL-9-10 입력 조합 1~4(자연 세 창 생산 전투·금지 목록·무료 기술0·자연 저장 Deck)를 [기록](docs/elecpj-factory-state-combos-2896-20261222.md)했다.
  - [x] **EL-9-75 생산 Deck 관측 sidecar와 설정 인자(EL-9-10 선행)** [구현] — 전체 Session 덤프에 없는 Player 생산 Deck(블록당 352바이트)을 같은 MCP 응답의 새 sidecar로 관측해 C++↔JS 같은 입력 재생에 넣는다. C++ 읽기 경로는 `Client::PlayerRecords()->ProductionDeckMemory()`의 `blocks_`(관측 TU의 `#define private public`, EL-9-51 판 3 방식), JS는 `app._clientPlayers.productionDeckMemory()`다. 접촉 파일은 chunk-map 선례를 따른다: `lan-scene-oracle/observed-production-deck.{cpp,h}`+`CMakeLists.txt` 문자열 연결 체인, `capture-cpp-lan-scene.py`(옵션·`--extra-setting K=V` 추가), `tools/cpp_production_deck_observation.py`(분리·구문), `pack-cpp-lan-socket-fixture.py`, `cpp-lan-socket-input.mjs`, `cpp-production-deck.mjs`(덤프·파서·비교)와 `cpp-runtime-*-observation`·`cpp-runtime-crt-start.test.mjs` 결선, 단위 시험(chunk-map 6종 선례). 완료 기준: 현재 CPP 수집(e2897 같은 조합)에서 begin·settled Deck이 세 역할 모두 차이0이고 설정 인자로 `getTeleportTechFree=0` 수집이 같은 입력으로 재생된다. EV-2. [근거](docs/elecpj-factory-state-combos-2896-20261222.md) **E2900 완료:** C++ 관측기·수집(`--production-deck`·`--extra-setting`)·포장·JS 덤프/비교와 정식 시험 e2900(신전·골렘·다리·수입, `getTeleportTechFree=0`)이 통과했다. 의미 바이트 차이0, 힙 잔여만 residue. [근거](docs/elecpj-production-deck-observation-2900-20261222.md)
  - [x] **EL-9-77 작업장 생산 수집 시나리오(EL-9-10 조합 E·F, E2914 완료; 금지 유닛 D는 EL-9-78)** [검증] — 현재 CPP 수집 도구(`cpp_remote_income.py`)는 신전→골렘→다리→수입까지만 조작한다. 작업장 생산(조합 E·F)은 사제 메뉴 `Construct → Workshop → ' Build Sun Workshop for 800'`(실제 관측된 메뉴 이름, 신전과 같은 `menu-command` 클릭) → 합법 자리 선택 → 완공 대기 → 작업장 선택 후 생산 메뉴의 같은 TYPE 두 번 생산(중복 `seen`)을 `--workshop-production` 옵션으로 추가해야 하고, 금지 유닛(D)은 로비/방 설정 입력(`--extra-setting`으로 금지 목록 키)을 확인한 뒤 수집한다. 완료 기준: 두 조합의 현재 CPP 수집이 같은 입력 재생에서 Session·Deck·Gump·시각 차이 0 또는 원인 판정. 선행: 없음(EL-9-75·76 완료). EV-2. [근거](docs/elecpj-factory-state-combos-2896-20261222.md) **E2914 진행:** 작업장 부분(조합 E·F)은 `--workshop-production`(`cpp_workshop_production.py`)으로 구현·수집해 같은 입력 재생(e2914)이 차이 0으로 통과했다([근거](docs/elecpj-production-deck-observation-2900-20261222.md)). 같은 TYPE 중복 생산은 UI가 선택된 지식을 목록에서 빼므로 불가라 제외한다. 남은 것: 금지 유닛(D)의 방 설정 입력.
  - [x] **EL-9-78 금지 유닛 조합(EL-9-10 조합 D) 입력 확보** [판정] — `RawTotalMade`의 금지 판정(`allowed_.Allowed(type)`)은 Fort/Template의 제한 자료에서 오며, LAN 로비의 설정 키가 아니다(소스 조사: 로비·`--set`에 금지 목록 키 없음, 12차 스커미시의 `bans`는 단독 모드 UI). 현재 수집 도구는 새 사용자 폴더에서 게임이 직접 만든 Fort만 쓰므로 제한이 있는 Fort를 만들려면 편집 메뉴로 제한을 저장한 Fort를 먼저 만들고(편집기 유닛·다리 배치 금지 지시와 별개로 제한 입력만) 두 번째 실행에서 적재하는 수집이 필요하다. 이는 EL-9-07·08의 두 번째 실행 수집 확장(이전 사용자 폴더 사본 시작)과 같은 선행 작업이다. 완료 기준: 제한이 있는 Fort의 LAN 전투 수집과 같은 입력 재생에서 Deck·Session 차이 0 또는 원인 판정. EV-2. **E2915 진행:** 수집 도구에 `--reuse-user-from <이전 수집 폴더>`(각 역할 UserData를 새 폴더로 복사, 이전 관측 출력 `Diagnostics`만 제외)를 구현했다. 이 상태로 두 번째 실행을 시작하면 로비 입력이 달라진다: 기존 `ScenePeer.fort`가 있는 Peer는 Multiplayer→이름→Fort 선택(`screen:480,420`) 뒤 로비가 아니라 `loading` 페이지로 가 `Join Local Battle`을 찾지 못한다(Host는 로비 진입). 다음: 기존 Fort 선택의 실제 화면(Fort 목록)과 클릭 위치를 확인해 두 번째 실행용 로비 입력을 정하고, 포장기가 시작 시점 파일(`CustomMaps/D/*.fort`·`Saves`)을 보존하며 재생 하네스가 JS 저장소에 미리 넣게 한다. **E2922 완료(도달성 판정):** 금지 표(`RawTotalMade::Allowed`의 `restrictions_`)는 캠페인 미션 머리 `ApplyMissionTechnology`만 쓰고 미션 종료 때 `SetTotalMadeAllowAll`로 되돌려지므로 일반 LAN 전투에서는 항상 전부 허용이다. 금지 분기는 LAN 입력으로 도달할 수 없고 캠페인 경로의 JS 시험(`mission-technology`·`tutorial-one/two/later`·`raw-campaign-production-bindings`)이 소유한다. 편집 메뉴 수집은 필요 없다. [근거](docs/elecpj-factory-state-combos-2896-20261222.md#조합-d금지-유닛의-lan-도달성-판정e2922-el-9-78·76·10)
  - [x] **EL-9-76 부팅 설정 적용과 Deck 조합 수집(EL-9-10 잔여)** [검증] — 재생기는 부팅 설정의 정해진 키만 추출하고 JS 앱에 적용하지 않아 `getTeleportTechFree=1` 같은 설정 분기가 시험되지 않는다(E2900 한계). `cpp-startup-config.mjs` 추출 키에 `getTeleportTechFree` 등 Deck 관련 키를 더해 재생 앱 설정에 적용하고, `--extra-setting`으로 free=1 수집, 금지 유닛(방 설정), 작업장 유닛 생산·용량·중복 조합을 같은 방식으로 수집·재생한다. 완료 기준: [EL-9-09](docs/elecpj-factory-state-combos-2896-20261222.md) 조합 B·D·E·F의 Deck 의미 바이트 차이0 또는 원인 판정. EV-2. **E2901 진행:** 부팅 설정 적용(`getTeleportTechFree`)은 구현했고 e2900은 통과한다. free=1 수집(`extracted/lan-free1-fixture`)에서 C++ Deck 첫 항목이 0x99로 바뀌는 것을 확인했고, 설정을 적용한 JS 재생은 생산 패널 refresh의 `InventoryItemGump.attach`→`GumpLifetime.cleanup`이 남은 로그인 창 Gump를 파괴하며 시계를 읽는 위치에서 시각 재생 순서가 달라진다(`호출308064116, 요청1, 관측4`). 다음은 이 순서 차이의 CPP 대조 판정이다. [근거](docs/elecpj-production-deck-observation-2900-20261222.md) **E2903:** CPP 호출 스택 추적으로 로그인 창 파괴가 `Client::Run→UberGump::CleanupGumps`(프레임 경계 phase2 뒤)에서만 일어남을 확인했다. JS는 도킹의 `finishInstall`→격자 부착 정리에서 더 일찍 파괴한다. 다음: CPP의 생산 패널 격자 재부착 지점(`RawProductionControls::Open`·`kRefreshProductionEvent` 발송)을 확정하고 공유 소스 변경 여부를 웹 영향과 함께 판단한다. **E2904 실험:** 도킹의 즉시 격자 재부착(`finishInstall`의 `refresh(3)`)을 임시 제거하면 시각 순서 차이가 사라지고 host begin 풀 객체 1개 차이(JS18/CPP17)로 넘어간다(되돌림). 다음: Electron LAN만 CPP처럼 Idle 재부착으로 분기하는 웹 불변 설계와 풀 객체 차이 원인 확정. **E2906:** free=1에서 JS만 TYPE 153 내용물(TYPE 77 객체의 자식)을 begin 전에 만드는 원인은 `ClientProductionPanel.open()`의 `handleHudMode(1)`→`RawProductionSync`(원문 43df80)다. CPP는 LAN 시작 도킹(`first==3`)에서 동기화하지 않는다. 다음: Electron LAN만 `open()` 동기화와 도킹 `refresh(3)`를 건너뛰는 웹 불변 확장 지점을 설계·구현하고 e2901을 정식화한다. **E2907:** CPP 호출 스택 추적으로 CPP도 Fort 설치(checkpoint 뒤 동기화)에서 TYPE 153 내용물을 만들지만 begin 덤프에는 없음을 확인했다(호출 순서는 JS와 같다). 다음: CPP의 설치 World→전투 World 분리(객체 풀 교체)와 JS에서 내용물이 전투 World까지 이어지는 경로를 대조한다. 앞선 E2904의 `refresh(3)` 제거 가설과 별개로 이 수명 차이가 풀 객체 18/17의 직접 원인이다. **E2908:** CPP 동기화의 기술 부모는 SID 5, begin의 TYPE 77 기술 객체는 SID 14라 설치 World와 전투 World는 다른 풀이다. JS는 설치(`applyExistingEditorAfterCheckpoint`) 동기화를 전투 World에서 실행해 내용물이 남는다. 다음: JS Fort 설치의 World 소유를 CPP 설치 Session 분리와 대조하고 Electron 구조 변경 범위(웹 불변)를 정한다. **E2909 정정:** JS의 기술 부모 SID도 5라 E2908의 '다른 풀' 추정은 근거가 없다. 확정: 양쪽 모두 SID 5 아래에 TYPE 153을 만들고 CPP에서만 begin 전에 사라진다(동기화 파괴 경로 아님). 다음: CPP의 객체 파괴 호출 스택으로 지워지는 지점을 찾는다. **E2910 수정:** 원인 확정 — CPP는 LAN 전투 World 적재의 `ResetSquidWorldPool`로 설치 단계의 TYPE 153 내용물을 지우고 동기화를 다시 하지 않는다. JS는 풀 초기화 뒤 `bindNetstormWorldProduction`의 동기화가 이를 다시 만든다. LAN 완료만 동기화를 끄는 Electron 전용 수정으로 Session/Deck 차이를 해소했다. 다음 최초 차이: host begin State Gump serial JS892/CPP882(차 10, free=1 생산 패널 항목 부착). e2901 정식화는 그 뒤. **E2911:** Gump 생성 순서 정렬로 재고 글자 Text Gump의 `stockEnabled` 읽기 시점(JS 기본1 대 CPP `Prepare`의 설정값)을 정정해(공유 `netstorm.js` 한 줄, 웹 불변) free=1의 host begin Gump serial 차를 10→2로 줄였다. 남은 2: State 준비의 `syncBridgeSlots` 격자 재부착이 이미 존재하는 TYPE 153 내용물에 항목+그림을 만드는 것 — JS의 HUD 모드 동기화가 CPP보다 먼저 기술 부모를 얻는 차이가 다음 후보. e2901 정식화는 그 뒤. **E2912:** 남은 Gump 2개는 도킹 `finishInstall`의 즉시 격자 재부착(CPP는 프레임 Idle에 맡김)이었고, 호스트 확장 `production.deferGridAttach`(Electron만 등록, 웹 불변)로 해소했다. free=1 수집 e2901이 같은 입력 재생을 통과해 정식 시험으로 등록했다(Deck 분기 B 닫힘). 남은 조합: 금지 유닛(D)·작업장 생산(E·F). **E2922 완료:** 남은 조합 D는 EL-9-78에서 LAN 도달 불가로 판정했다. 조합 B(e2901)·E·F(e2914)·G·H(e2918)와 합쳐 모두 닫혔다.
  - [x] **EL-9-10 조합별 대조** (옛 b11b) [검증] — 완료 기준: EL-9-09 목록의 조합마다 실제 C++ 입력 수집과 같은 입력 JS 전체 장면 대조 기록. EV-2. 입력 조합은 EL-9-09([기록](docs/elecpj-factory-state-combos-2896-20261222.md))의 1~4다. **E2897:** 조합 1의 일부(한 소유자의 신전·골렘 생산·다리·수입)는 현재 CPP 자연 전투 세 창 수집을 같은 입력으로 재생해 통과했다(`cpp-lan-socket-input-e2897`, [기록](docs/elecpj-current-cpp-lan-replay-2895-20261222.md)). 남은 조합: 작업장 유닛 생산·용량·중복(E·F), 금지 목록(D), 무료 기술0(B), 자연 저장 Deck(G·H). **E2899 확인:** 전체 Session 덤프(`*.begin/settled.tsv.gz`)는 객체·플레이어·SP·난수만 담고 생산 Deck(352바이트)·Factory 목록·허용표는 담지 않는다(`deck` 행 0). 따라서 남은 조합 B·D·E·F·G·H는 새 C++ 수집만이 아니라 **Deck/Factory 관측 행을 `lan_scene_oracle` 관측기·JS 덤프·비교기에 먼저 추가**해야 같은 입력 재생이 그 분기를 실제로 검사한다(연결 관측 판 3과 같은 방식). 설정 인자(`getTeleportTechFree` 등)는 수집 도구 `--set` 문자열에 추가 인자가 없어 `--extra-setting` 도입이 필요하다. **E2900:** 조합 1·B(free=0)의 Deck은 현재 CPP 자연 전투에서 의미 바이트 차이0이다. 남은 조합은 EL-9-76으로 등록했다. **E2922 완료:** 조합 1(e2897·e2900)·B(e2901)·E·F(e2914)·G·H(e2918)는 같은 입력 재생 통과, D는 LAN 도달 불가 판정(EL-9-78). EL-9-09 목록이 모두 닫혔다.
  - **B. 재접속 전체 복원(옛 i3a3c·i3b·i3c, EV-3·EV-8).** 완료 기준: 실제 세 Client의 호스트 끊김→선출 인수/원격 재입장→상태 복원을 주입 관찰 장치·성공 상태 주입 없이 확인하고 `UberReconnect.inc` 행을 판정해 옛 EL-9e3c1i·EL-9e3c1·EL-9e3c·EL-9e3이 닫힌다. 같은 필드의 원본 의미는 초기 전투 대조에서 판정됐다(서버 +4·+6 E2241, 거주 구역 +42 E2242, 같은 Client 예측 지형 변화 E2243).
  - [ ] **EL-9-11 재접속 예측 지형·난수·서버 내부값** (옛 i3a3c2b2b) [검증] — 전체 객체50BYTE 차이·비영 전투 seed·게임 난수 소비와 거주 구역·연결 필드를 동일 조건 CPP·실제 패킷과 대조한다. 원격 재입장 이후 차이를 임의 마스킹하지 않는다. 완료 기준: 차이0 또는 원인 판정. EV-3. **E2928 설계 메모:** 재접속 수집은 처음부터 새로 만들 필요가 없다. 기존 CPP 복구 도구 `tools/cpp_mod_mismatch_recovery.py`(`start_pair`·`checkpoint`·`disconnect_saved`·`restore_matching`·`resume_prompt`)와 `tools/cpp_lan_opponent.py`(`reconnect_checkpoint_ready`·`compare_recovery_worlds`)가 두 CPP 클라이언트의 전투 중 저장·연결 끊김·같은 저장으로 복구를 이미 구동한다. 남은 일은 (1) 이 흐름을 `lan_scene_oracle` 관측 실행본(`extracted/lan-deck-build`)과 세 창(`capture-cpp-lan-scene.py`의 `ScenePeer`)에 결합해 복구 직전·직후 `netstorm_session_with_globals` 관측과 두 번째 프로세스의 시각·입력·소켓 기록(별도 역할 `remote2`)을 보존하는 것, (2) 포장기·`cpp-lan-socket-input.mjs`가 한 역할에 두 프로세스 기록을 담도록 확장하는 것, (3) JS 재생 하네스(`cpp-runtime-crt-start.test.mjs`)가 해당 역할의 앱을 끊김 프레임에서 반납하고 두 번째 기록으로 새 앱을 올리는 것이다. 현재 하네스는 역할당 프로세스 한 번의 일생만 가정하므로 (3)이 가장 크다. **E2928 (1) 완료:** `capture-cpp-lan-scene.py`에 `--reconnect-remote`를 더했다. 세 창 전투 도달·settled 관측 뒤 원격의 정기 복구 저장(976바이트)을 기다려 정상 종료하고, 남은 두 참가자가 끊김을 겪은 뒤 같은 UserData(복구 저장 유지)로 `remote2`를 새로 띄워 시작 복구 질문(`Attempt to reconnect?`)을 관측하고 Yes로 재접속해 전투14에 도달시킨 뒤 세 참가자의 전체 관측(`reconnected`)과 질문 화면 관측(`resume-prompt`)을 남긴다. 관측 실행본으로 실제 한 번 돌려 `passed:true`, 네 프로세스 종료 코드 0을 얻었다(수집 `extracted/rc1-runtime`, Git 제외). 남은 단계는 (2) 포장기·입력 로더의 두 프로세스 역할 확장과 (3) JS 재생 하네스의 앱 교체다.
  - [ ] **EL-9-12 재접속 장면 호출 순서·예측 지형** (옛 i3a3c2c2b) [검증] — C++ 전체 장면이 생성하는 호출 순서·입력과 예측 지형 결과(재생성, C++ `RawTerrainStamp` 이후 영역 사이 난수 호출·재설정 포함)를 실제 재접속 장면에 비교한다. 완료 기준: 비교·판정 기록. EV-3.
  - [ ] **EL-9-13 메타 UDP 상속 복구 수명·반납** (옛 i3a3c3b2) [검증] — 메타 UDP를 상속하는 실제 복구에서 UDP와 다른 비동기 장치의 현재 수명·반납과 실제 소켓 포트. 완료 기준: 반납 기록. EV-3(EL-9-17 뒤).
  - [ ] **EL-9-14 MOD 고정 사본·불일치 진단** (옛 i3b1) [검증] — 완료 기준: MOD 켬 실제 세 Client 재접속에서 현재 전투 고정 사본 일치와 불일치/오류 거절 진단(Tell·중지)이 CPP와 같다. EV-3.
  - [ ] **EL-9-15 복구 뒤 MOD 실행 수명** (옛 i3b2) [검증] — 완료 기준: 원격 입장·복구 뒤 MOD 실행·종료·오류 중지와 반납이 CPP와 같다. EV-3.
  - [ ] **EL-9-16 `UberReconnect.inc` 행 최종 판정** (옛 i3c) [판정] — A·B 결과와 B 완료 기준을 대조해 Electron 대응표 행(현재 partial, elec 칸 `netstorm-lan-reconnect.js` 등 E1885~E1886 등록)의 완료/잔여를 판정한다. 완료 기준: 행 판정 기록. EV-8.
  - <a id="el-9d"></a>**C. 메타 장면(옛 EL-9d·EL-9e1c1b, 구현 뒤 EV-4).** 완료 기준: 실제 로컬 TCP 메타 장면의 전환·표시·입력. 배정13행(E2197)은 구현 완료가 아니며 착수 때 실제 호출 관계를 다시 확인한다.
  - 완료(E2647~E2802): State19 본문·28~33·실제 분배기·자연 진입(EL-9-17·EL-9-55·EL-9-56·EL-9-57), Source 선택<a id="el-9e1c"></a>(EL-9-18), 메타 장면/표시·참가자·그림·전투 목록·설명·채팅(EL-9-20·EL-9-22·EL-9-23·EL-9-26·EL-9-58·EL-9-59·EL-9-60·EL-9-61), 객체·포인터·항해 메뉴 입력과 챌린지 링 우클릭(EL-9-24·EL-9-28·EL-9-62·EL-9-63), 정보창 입력·메뉴·옵션·추방·`Zsend` 송신(EL-9-25, E2779~E2784·E2800), State7 메타 정리·인계(EL-9-21, E2801)·<a id="el-9c3c"></a>1ah/1bh 시작 수신기와 `dispatchNativeBattleStart`(EL-9-29, E2801)·메타 진입 전체 저장(EL-9-30, E2802). EL-9-21·25·29의 실제 화면/두 PC 관측은 EL-9-65·68로 옮겼다. [분배기](docs/elecpj-meta-state-dispatch-2768-20261218.md) · [두 앱](docs/elecpj-meta-two-app-2775-20261218.md) · [정보창](docs/elecpj-meta-info-panel-2779-20261218.md) · [Zsend](docs/elecpj-meta-zsend-2800-20261218.md) · [전투 시작](docs/elecpj-meta-battle-start-2801-20261218.md) · [전체 저장](docs/elecpj-meta-entry-save-2802-20261218.md)
  - [ ] **EL-9-19 메타 기하/투영** (EL-9d1b) [구현] — `NativeMetaGeometry`·`NativeMetaProjection`의 실제 계산/보정과 배정 `NativeSpring3d`(같은0x5c 필드·float/시각 경계, EL-9-20 rig 소비). 원근 좌표·보정/객체 배율·배치 통지·26h 수신/송신(E2576~E2583)과 spring 초기화/시간/연속(E2586~E2589)의 CPP 대조를 마쳤고 Rig 결선 쪽 float 경계가 남는다. 완료 기준: CPP 좌표/float 비트·현재 CS 대조(초기 물리만으로 완료 처리하지 않음).
  - [ ] **EL-9-27 메타 항해/오류** (EL-9d3c) [구현] — `NativeMetaSail`·`NativeMetaSailError`. 항해·오류·메뉴 초안은 EL-9-62다. 완료 기준: 목적지/항해 결과와 실패 안내의 상태·화면 검사. **E2775:** 두 창에서 항해 목적지가 상대 화면에 반영됨을 확인했고 `ChalSailPos` 대화창 단추를 연결했다. 서버 거절 오류(`NativeMetaSailError`)의 화면 확인만 남는다. **E2784:** 추방 뒤 재참가·잘못된 좌석 참가 명령으로는 서버 거절 안내(25h)를 재현하지 못했다. 거절 안내 화면은 서버가 상태 1~6을 보내는 상황(금지 목록·버전 불일치 등)을 만들어 확인해야 한다.
  - [ ] **EL-9-65 두 대 PC 메타 시작 인계 관측** [장치] — 참가자는 방장에게 자기 `gameServerPort`로 접속하므로 같은 PC에서는 두 번째 앱이 포트를 열 수 없다(원본도 같은 한계, E2782). 완료 기준: 서로 다른 두 PC(AGENTS 예외 호스트 VM 포함, 격리 사용자 자료)에서 개발/배포 두 앱의 7c 접속, 방장의 시작 단추(`Start Battle`), 1ah/1bh 시작 수신, State7의 메타 World 정리·반납과 전투 State 인계를 CPP 경로와 대조한 관측 기록. EV-4·UV-5. [E2782](docs/elecpj-meta-start-2782-20261218.md)
  - [ ] **EL-9-68 서버 명령 페이지·`Zsend` 두 창 왕복** [검증] — E2800은 단위 검사까지다. 완료 기준: 실제 두 앱에서 서버 명령 페이지(41h) 표시와 `$Zsend` 세 문자열 송신·응답 관측. EV-4. [근거](docs/elecpj-meta-zsend-2800-20261218.md)
  - [x] **EL-9-69 메타 대응표 행 정합(E2865)** [판정] — 이미 구현된 ClientMetaBattleObjects의 실제 Factory/QA/Pop 결선을 port로 기록하고, 입력/표시 네 행의 blob3/미등록1 base를 실제 CPP 커밋으로 교정했다. 네 행 partial과 자연 장면/두 PC 검증은 유지했다. 관련23·Node22 host/map5·원천/경계/lint 통과. [근거](docs/elecpj-port-map-corrections-2865-20261221.md)
  - [x] <a id="el-9-devhelp"></a>**EL-9-71 개발자 조각 목록 HTML 이식(E2863).** 원문 HTML3/입력128행·같은 Help/파서·고정 사용자 Cache/UTF-8·r+b 꼬리·부분 실패/반납·실제 일반 명령/스크립트·사용법을 연결했다. 새 Windows ZIP에서 영/한4회 생성(메뉴/1-1)·103개 Show·실제 파일 차단→오류/같은 앱 재시도·정상 종료2/2를 확인했다. 웹 제외/기존 fixture를 유지하고 관련47·Node22 18·웹15·양쪽 빌드/lint와 두 host 행 판정을 마쳤다. 별도 이미지 생성이 없는 원본 계약과36개 앵커 부재도 문서화했다. [근거/사용법](docs/elecpj-help-list-2863-20261221.md)
  - [x] **EL-9-72 Capture 명령 실제 창과 WebM 파일 확인(E2855).** 새 Windows ZIP의 실제 BeginCapture→녹화/저장 WebM3개·영상/비영 게임 소리·반복/선행 종료 중복 방지·오류 안내/로그·재녹화/활성 종료 트랙 반납·정상 종료0을 확인했다. 캠페인에서 가려지던 Capture 오류는 여섯 언어 Tell로 보완했다. 사용자/OS 음량은 유지했다. [근거](docs/elecpj-capture-runtime-2855-20261221.md)
  - [x] **EL-9-73 Help HTML 원문 출력 기반(E2859)** [구현·검증] — 선택적 파서 스트림·정보 단일 출력·이력 없는 같은 창 직접 Show를 연결했다. 독립 PE3행·NUL/실패 접두·기존 도움말 화면 포함 웹30/Node22 30·EL 관련11·공유12와 양쪽 빌드 통과. 파일 생성/명령도 E2863의 EL-9-71에서 완료했다. [근거](docs/webpj-elecpj-help-html-stream-2859-20261221.md)
  - <a id="el-9e4"></a>**E. 실제 두 창 잔여·검색(옛 EL-9e4·EL-9c3a, EV-5).** 완료 기준: 개발/배포 두 실행본의 관측·판정 기록(별도 창 실행 확인 규칙, 공격/포획·희생·승리 검사는 사용자 제한을 따른다).
  - 완료: EL-9-66·EL-9-67 선택 화면 취소 복귀와 영어/한국어 개발·배포 3회 왕복(E2796, [근거](docs/elecpj-multiplayer-cancel-2796-20261218.md)) · EL-9-32 다른 LAN PC 이름의 로컬 전용 해석(E2734 외부 DNS 제거·E2741 취소/반납·E2753 Player 동기 조회, 같은 PC 모의 응답과 개발/배포 두 창 IPC; 실제 다른 PC는 EL-9-33) · EL-9-42 일반 LAN Players 표시(E2735 원문530관측·E2736 막대/F9 결선·E2745/E2747 개발/배포 두 창·E2749 랭크 진단·E2751/2752 레벨 차이는 각 Client의 현재 Core 차이로 판정, 메타·저장 복구 장부로 일반화하지 않음). [동기 이름](docs/elecpj-sync-lan-name-2753-20261217.md) · [Core 판정](docs/elecpj-players-core-comparison-2751-20261217.md)
  - [ ] **EL-9-31 주문 자연 획득** (EL-9e4c5h) [검증] — 완료 기준: 두 창 관측 기록(사용자 제한 검사 제외). EV-5.
  - [ ] **EL-9-33 실제 다른 PC 이름** (EL-9e4c6b2) [장치] — 완료 기준: 같은 LAN의 다른 PC 이름으로 Player 메뉴 입력이 동작한 두 창 관측. UV-5.
  - [x] **EL-9-34 두 창 Fort 준비 순서 판정** (EL-9e4d) [검증] — 한 프로세스 두 Client에서 단계14/Ready 뒤 Fort 패킷이 도착한 E1916 관측을 배포 기본 구성과 CPP에 대조한다. E2193 실제 C++ 세 창은 로컬 로그인14 뒤 로딩창이 유지되는 초기5066/6760/6760슬롯과 후속 로딩창 소멸·7245슬롯을 보였다. 완료 기준: 양쪽 Fort 적용과 실제 HUD/게임 시작 순서 및 영향·판정 기록. EV-5. [E1916](docs/elecpj-reconnect-fort-settle-1916-20261211.md) · [C++ 관측](docs/elecpj-cpp-three-scene-capture-2193-20261213.md) **E2922 완료(판정):** E1916의 한 프로세스 두 Client 관측 대신 같은 입력 재생이 이 판정을 소유한다. 현재 CPP 세 창 수집을 같은 입력으로 재생한 정식 시험(e2895·e2897·e2900·e2901·e2914·e2918·e2923·e2924)은 로컬 로그인14·Ready 뒤 Fort 패킷 수신·로딩창 소멸·HUD 부착·게임 시작까지 모든 프레임 경계에서 세 역할의 Session·Gump 일련번호·풀 슬롯(초기 5066/6760/6760 및 후속 7245 포함)·시각·난수가 CPP와 같다. 즉 양쪽 Fort 적용과 HUD/게임 시작 순서는 CPP와 같은 순서이며 차이가 없어 영향 판정은 '없음'이다. 배포 기본 구성은 같은 소스(`webpj/www`+`elecpj/src`)라 같은 결과다.
  - [x] **EL-9-35 검색34/35 재송신·만료**<a id="el-9c3a"></a> (EL-9c3a2) [검증] — 같은 Client CRT·현재 NSInfo broadcast port/두 기한·실제 UDP open/broadcast·선택한 실제 서버 존재 조회/팔레트(`ClientChallengeGlobals` 등 실제 선행은 이식 때 세분화). 완료 기준: 실제 Root 찾기·재송신/만료와 실패/수명 경계(임의 존재/성공값 대체 없음). EV-5. [검색](docs/elecpj-local-search-runtime-1725-20261205.md) **E2792 관측:** 두 창 메타 시험(`smoke-meta-start.mjs` 앱 로그)에서 서버가 없는 첫 앱은 State34 시작 뒤 State35를 163회 돌고 약 5.05초 만에 만료해 State37(내장 서버 실행)로 넘어갔고(코드의 `searchEnd=wall+5`와 일치, 재송신 간격은 0.5~0.599초), 서버가 있는 둘째 앱은 약 0.17초 만에 발견해 State36→26으로 갔다. 재송신 횟수의 직접 계수와 실패/수명 경계는 남는다. **E2922 완료:** `local-server-discovery.test.mjs`에 60프레임 가짜 벽 시계로 검색을 끝까지 돌리는 직접 계수 검사 둘을 더했다. 서버가 없으면 첫 송신 뒤 재송신 간격이 0.5~0.6초(`retry`=`rand%100*0.001+0.5`)이고 5초에 한 프레임 이내로 State37 만료하며 5초 동안 첫 송신 포함 9~11회, 모두 같은 토큰의 같은 패킷이다. 서버 창이 이미 있으면 만료에서 37로 가지 않고 기한을 4초 연장하며 재송신을 계속한다. 발견 수신·소유자 교체/실패 수명은 기존 C++ 실측51행·비동기 수명 검사가 소유한다. 실제 두 창의 5.05초 만료는 E2792다.
  - [ ] **EL-9-36 공통 확정 프레임의 두 창 마감** (EL-9c3a3) [검증] — 다섯144BYTE Request/Poll/Run의 순서와 비동기 부모 재개를 실제 화면/입력에 결합해 정상 앱 검색34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포에서 확인한다(26 이후 메타 본문은 EV-4와 함께 판정). 완료 기준: phase/old·즉시/다음 예약·재진입/종료/재시도 관측. EV-5. [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md)
  - [x] **EL-9-54 대기실 포트 반납 간헐 충돌** [판정·검증] — E2444 전체 회귀의 취소 뒤 같은 포트 재할당에서 Winsock 10048이 발생했다. 단독 60회와 E2445 전체 재회귀는 통과했으나 포트 점유와 listener 반납 지연은 구별하지 못했다. 완료 기준: 재현 또는 원인 판정과 필요한 수정·회귀. EV-5. [E2444](docs/elecpj-electron-regression-failure-2444-20261216.md) · [E2445](docs/elecpj-electron-regression-2445-20261216.md). **E2922 완료:** 원인은 검사의 후보 포트 TOCTOU(반납 뒤 다른 검사 프로세스가 같은 번호를 받음)로 판정하고(제품 반납 경로는 검사가 확인), 점유 PID를 `netstat`으로 읽어 다른 프로세스일 때만 새 포트로 재시도하며 이 프로세스 점유·판정 불가는 그대로 실패시키도록 고쳤다. 대기실 검사 25/25·린트 통과. [근거](docs/elecpj-electron-regression-failure-2444-20261216.md#원인-판정과-수정e2922-el-9-54)
  - [ ] **EL-9-70 멀티 한국어 문구의 남은 화면** [검증] — E2806은 전투 종료·이탈 안내, 재접속 질문, 메타 장면을 번역 항목 존재로만 시험했다. 완료 기준: 실제 두 창(메타는 EV-4 세션)의 한국어 표시 기록과 누락 보완. EV-4·EV-5. [근거](docs/elecpj-multiplayer-korean-2806-20261220.md)
  - <a id="el-9g"></a>**F. 판정·교차 접속·사용자 확인(옛 EL-9f·EL-9g, EV-8·EV-6·UV-2).** 교차 접속은 추가 확인이다(D-EL-6 서버 UDP 첫 bind 공유, CP1446~1447 반영 완료).
  - <a id="el-9f"></a>완료(EL-9-37, E2325): E1511 LAN 10행의 oldBase→base와 현재 제품 caller를 대조해 웹10행·Electron 담당3행 note에 개별 판정을 기록했다. 일반 LAN 반영과 기존 메타/재접속 잔여를 구분했으며 새 누락은 EL-9-42다. [근거](docs/elecpj-lan-delta-audit-2325-20261215.md).
  - [ ] **EL-9-38 CPP 서버 ↔ elecpj Client** (EL-9g2a) [검증] — 현재 CPP 제품 R.exe 선기동/Client 선기동 두 순서의 검색·입장·Start. 완료 기준: 순서별 결과 기록. EV-6. [CPP 수정](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
  - [ ] **EL-9-39 elecpj 내장 서버 ↔ CPP Netstorm.exe** (EL-9g2b) [검증] — 같은 두 순서. 완료 기준: 순서별 결과 기록. EV-6.
  - [ ] **EL-9-40 사용자 확인 절차 준비** (EL-9g1a) [문서] — EV-5 뒤 개발/배포 실행 절차와 확인 항목(입장·Start·전투·재접속)을 단위 문서와 elecpj README에 정리한다. 완료 기준: 사용자가 따라 할 절차 문서. UV-2 선행.
  - [ ] **EL-9-41 두 elecpj 실행본 LAN 전투 확인** (EL-9g1b) [사용자] — 완료 기준: 사용자 확인 결과와 지적 반영 단위 기록. UV-2.
- [ ] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 완료 기준: 건별 판정·수정 기록.
  - 완료: EL-10a Edit·UCM 5건(NB07·08·14·24·33, E2152~E2172) · EL-10b7 NB31 해상도 재시작 뒤 로그인 잔류(E2173, 두 창) · <a id="el-10b"></a>EL-10-01 NB09 긴 길드 태그 메뉴(E2787, `smoke-meta-tag.mjs` 오류0). EL-10-06 NB30 Fort 보존(E2880, 직접 로컬 TCP)도 완료했다. 남은 멀티 5건은 아래이며 선행은 cpppj의 [CP-MPBUG-1~5](LEFT_JOBS.md#mp-bugs)다. [NB08](docs/elecpj-user-campaign-product-2159-20261212.md) · [NB33](docs/elecpj-editor-ice-delete-fix-2172-20261212.md) · [NB31](docs/elecpj-lan-resolution-nb31-2173-20261212.md) · [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md)
  - [x] **EL-10-02 NB12 Battlemaster 시작 중 입력** (EL-10b2) [구현·검증] — 완료 기준: 입력 중 시작돼도 게임에서 즉시 나가지 않음 검사. EV-7. CPP 선행 판정은1518에서 현행 미재현으로 해소됐다. 먼저 EL-CP1518-1의 같은 준비 Core 검사를 반영하고 자기 실제 입력 중 시작을 검증한다([근거](docs/testing/cpp-native-core-1518-20261221.md)). **E2922 완료:** `smoke-lan-battle-start.mjs`에 `NETSTORM_LAN_TEST_TYPING=1`을 더했다. 실제 개발 Electron 두 창에서 Host의 Start Battle 직후 두 창이 모두 글자(a~z, 조합 단축키 p·r·n·h·q 포함)를 계속 입력하는 동안 양쪽이 나가지 않고 전투 단계14·World 준비·HUD까지 정상 도달했다(결과 `ok:true`, 두 창 `alive`·phase14). 시작 전 채팅 입력줄은 대기실 단계에 없어 시작 구간의 키 입력으로 재현했다. 메타 전투 복귀(phase29/33)의 준비 Core 대여는 E2857이 맡고 실제 두 PC 입력 중 시작은 EL-9-65·EL-CP1518-1에 남는다.
  - [x] **EL-CP1512-1 메타맵 번개 부모 조회(E2838).** CP1512의 현재 CS 참가자 `+0xb8` DWORD를 플랫폼 장치에서 읽어 실제 ThunderProcess 부모로 사용한다. 메타 건너뛰기를 없애고 일반 Player 경로·카메라 조회를 보존했다. 실제 창의 채팅 `.flash 64`에서 부모14·TYPE55 Form18·자연 반납·종료0, 집중 EL8/8(Node26/22)·웹16/16·관문을 확인했다. [근거](docs/elecpj-meta-thunder-2838-20261221.md)
  - [x] **EL-10-03 NB15 원격 애시드 바리케이드 회전** (EL-10b3) [구현·검증] — 완료 기준: 원격 Client의 회전 반영 검사. EV-7. CPP 선행 판정은1520에서 두 무작위 섬의 실제 원격 회전 현행 미재현으로 해소됐다([검증](docs/testing/cpp-lan-acid-1520-20261221.md)). EL 자체 원격 회전 검사와 판정은 계속 필요하다. 기존 참조 [CP-MPBUG-2](LEFT_JOBS.md#mp-bugs)(cpppj에 옮길 수정 코드 없음, 2026-12-18 확인). **E2925 시도(미완):** 실제 두 창 스모크에서 서버 사제 곁에 애시드(TYPE 145 `rainFence`)와 에너지 공급자(`rainBattery`, 76)를 시험 준비로 만들어(Pop 플래그 1) 양쪽 프레임을 20초 읽었으나 서버 쪽에서도 회전하지 않았다(프레임 1종류). 시험 준비 객체만으로는 애시드의 주기 예약 조건(에너지 예약 `reserve()`·같은 축 동맹 이웃·건물 그래프 연결)이 충족되지 않는 것으로 보인다. CPP 검증(1520)처럼 실제 사제 메뉴로 Temple·Workshop을 짓고 워크샾에서 Generator와 Acid Barricade를 생산·배치해야 한다. 다음: `smoke-lan-battle-start.mjs`의 `NETSTORM_LAN_TEST_PRODUCTION` 경로(신전·워크샾·생산)를 레인 계열로 확장해 같은 흐름을 만든 뒤 두 시설의 양쪽 프레임을 센다. **E2931 완료(2026-12-22):** 실제 두 창에서 Rain 신전·워크샾·제네레이터·바리케이드를 생산해 호스트/원격 양쪽 회전(프레임 0~3)을 확인. 검증 중 장기 기본 Regular의 좌표 검색이 `findTypeAt`에 잘못 결선돼 y≥188에서 `RangeError`로 게임이 중단되던 결함(아크 스파이어·애시드, elecpj 단독 미션도 해당)을 고쳤다. [근거](docs/elecpj-lan-acid-rotation-2931-20261222.md)
  - [x] **EL-10-04 NB16 원격 벌프 줍기** (EL-10b4) [구현·검증] — 완료 기준: 원격 Client의 줍기 반영 검사. EV-7. CPP NB16 선행 판정은1521에서 실제 Pickup0x4f/동일 Form의 원격 반영 현행 미재현으로 해소됐다. EL 자체 원격 검증은 남는다. Drop SP 불일치는 EL-10-05와 구별한다. [CPP 근거](docs/testing/cpp-lan-carrier-1521-20261221.md) **E2930 완료(2026-12-22):** 두 창에서 Host 소유(원격 관측)·Peer 소유(원격 요청) 벌프의 Drop→Pickup→Drop 내용물·바닥 결정·SP가 양끝 일치(NB16 현행 미재현, 시험 준비 결정 사용). [검증](docs/elecpj-lan-carrier-2930-20261222.md)
  - [x] **EL-10-05 NB17 원격 벌프 내려놓기** (EL-10b5) [구현·검증] — 완료 기준: 원격 Client의 Drop·내용물/결정·SP 일치 검사. EV-7. CPP1521의 별도 원격 SP200 증가를1522에서 수정·실제 TCP 왕복으로 확인해 CPP 선행은 해소됐다. 공유 `content-form-lifetime.js`는 이미+22를 참조하는 원문 몸체다. E2866에서 Native 송신 두 부모/Session 수신의+22 억제 전파를 수정했다. 실제 두 독립 Client/Session에서 수정 전1600/1800을 재현했고 수정 뒤16조합의 억제 무지급/정상 반납200지급·반납/링크/최근표식5가 통과했다. 아직 실제 창 두 참가자의 정상 Drop/Pickup/Drop·내용물/바닥 결정·SP 일치는 확인하지 않아 이 항목을 미완료로 유지한다. [제품/검사](docs/elecpj-content-deletion-2866-20261221.md). CPP 통신을 읽는 경로는0x2e 상위 flags4000(원 flags0x40000000)의11.01 의미를 맞춘다. 웹의 비멀티 동작/공유 검사는 유지한다. [CPP 수정·계약](docs/testing/cpp-lan-carrier-1522-20261221.md) **E2930 완료(2026-12-22):** 두 소유자 모두 Drop SP 보존(6500)·내용물/바닥 결정 일치(NB17 현행 미재현). [검증](docs/elecpj-lan-carrier-2930-20261222.md)
  - [x] **EL-CP1522-1 Native 삭제 지급 억제 전파(E2866).** 실제 Content VT의+22를 삭제 flags40000000/WORD4000으로 전달·복원하고 원본 writer/receiver/수명·독립 typed 경로를 보존했다. 제품과16조합 검사를 완료했으며 실제 창 Drop은 EL-10-05에 남긴다. [근거](docs/elecpj-content-deletion-2866-20261221.md)
  - [x] **EL-10-06 NB30 호스트 종료 시 fort 보존(E2880).** E2872 저장 게시 관문·E2870 Inspect/Apply 구분·E2873/79 현재 Native 방송/정상 시작에 이어, 실제 두 창 Fort1/2·phase14·Begin0에서 호스트 상실의 기존/부재 파일·비영 통계·디스크/재읽기 보존과 정상 대조를 완료했다. 최종3조건 통과·정상10/의도 중단2다. 같은 Windows PC 직접 TCP 조건이며 다른 PC/메타 시작과 전체 재접속 복원은 EL-9에 계속 미완료다. [근거](docs/elecpj-native-partial-loss-2880-20261222.md)
    - [x] **EL-CP1526-1 불완전 복구 게시 차단(E2880).** 실제 Fort1/2 부분 적재·시작 전 호스트 상실에서 기존 Native/metadata 해시 보존과 부재 유지·비영 통계/재읽기를 확인했다. 정상 완료 대조도 통과했다. E2872 제품 관문과 합쳐 같은 PC 직접 TCP 검증을 마감했다. [근거](docs/elecpj-native-partial-loss-2880-20261222.md)
    - [x] **EL-CP1526-2 Native 저장 관문(E2872).** 이 Session의 false 초기값과 실제 시작 후반 타이머에서만 true 설정, Native 비battle/미완료의 FILE/SP 진단/복구 전역 앞 유예를 구현했다. 실제 Native 세션·FILE10검사와 기존 writer/원문 타이머를 보존했다. 실제 양끝 상실/정상 시작은 E2880의 EL-CP1526-1에서 확인했다. [근거](docs/elecpj-checkpoint-ready-2872-20261221.md)
    - [x] **EL-CP1527-1 복구 안내 조회와 반영 분리(E2867·E2870).** 두 startup과 직접/원격 broker를 Inspect에 연결하고 실제 새 실행폴더 네 창에서 부분 파일/영한 질문/No/Yes의 Apply 선택을 확인했다. 질문/No는 현재 Core11·7·1 보존, No만 복구 파일 삭제, Yes의 실제 StateReconnect 부모만 명시 저장 Core 반영이다. 정상 양끝 전체 재접속 완료는 이 항목의 조회/반영 구분과 별개로 EL-9 복구 항목에 미완료로 남긴다. EL-CP1528-1의 정상 시작/활동은 E2879에서 별도 완료했다. 관련104/Node22 51·네 창 오류/경고/외부0·정상 종료0이다. [근거](docs/elecpj-state-inspection-2870-20261221.md)
    - [x] **EL-CP1527-2 조회 전용 reader(E2867).** 실제 디스크/검증 이미지의 원문 읽기를 독립 출력으로 실행해 현재 통계/포인터·복구 전역을 보존한다.12새 검사·기존 Apply/원본538관측 포함 Node26/22 각29·lint/build 통과. 안내/broker 호출자와 실제 창은 EL-CP1527-1에 남긴다. [근거](docs/elecpj-state-inspection-2867-20261221.md)
    - [x] **EL-CP1528-1 현재 연결의 Ready/Begin/활동 방송(E2879).** 새 실행폴더의 실제 두 창에서 양쪽 타이머 완료·상호64h·비영 Core의 현재/체크포인트/디스크/재읽기 일치·Inspect 보존과4정상 종료를 확인했다. 직접 대기실/같은 PC 조건이며 phase14만으로 판정하지 않았다. Fort1/2 부분 상실과 메타 두 PC/전체 재접속은 별도로 남는다. [근거](docs/elecpj-native-checkpoint-2879-20261221.md)
    - [x] **EL-CP1528-2 Native 방송 호출자(E2873).** Ready/Begin과 공개 Session64h를 같은 장기 Native Player/Registry/Source 장치에 연결하고 호출별 mutable/정확 바이트·예외/반납/기존 typed를 검증했다. 실제 원격 배달·두 타이머 완료/저장/재읽기는 E2879의 EL-CP1528-1에서 확인했다. [근거](docs/elecpj-native-broadcast-2873-20261221.md)
  - [x] **EL-10-07 NB34 원격 HP 표시** (EL-10b8) [구현·검증] — 완료 기준: 원격 Client의 HP(특히 Whirlibase)가 전체로 되돌아 보이지 않음 검사. EV-7. CPP1529가 BYTE HP 상위BYTE 잔존의 이식 가능한 수정을 제공했다(WB/EL-CP1529-1). 같은 숫자/표시 경계와 자체 두 Client 건설·피해/회복을 대조한다. CPP의 최대200 훨리베이스 건설은 통과했으나 자연 교전/원격 막대 원증상은 사용자 확인으로 남아 전체 판정 선행이 끝난 것은 아니다. [CPP 근거](docs/testing/cpp-lan-hp-1529-20261221.md). **E2925 진행:** 실제 개발 Electron 두 창(`smoke-lan-battle-start.mjs`의 `NETSTORM_LAN_TEST_SPELL=1 NETSTORM_LAN_TEST_HEAL_PATIENT=1`)에서 피해를 입은 아군 유닛의 HP가 치유 전·치유 완료 때 양쪽 Client에서 같은 값(전체로 되돌아 보이지 않음)임을 확인했다(`ok:true`, `heal-effect-complete`). **E2925 건설 HP:** 같은 스모크의 `NETSTORM_LAN_TEST_CONSTRUCTION=temple`에 건설 중 양쪽 HP 표본(37개)을 더했다. 원격이 먼저 완공으로 보이거나 로컬보다 앞서 전체로 보이는 표본이 없고(건설 시작 표본 로컬300/원격125처럼 원격은 늦게 따라온다) 완공 뒤 양쪽 HP가 5000으로 같다. 신전(HP 5000)이라 BYTE HP의 훨리베이스 최대200 경계 자체는 아직 보지 못했다. **E2925 완료:** 훨리베이스(`sunAviary`, BYTE HP 최대 200)도 같은 스모크(`NETSTORM_LAN_TEST_PATIENT_TYPE=sunAviary`)로 확인했다. 피해 상태 HP 50이 양쪽 Client에서 50으로 같고(전체 200으로 되돌아 보이지 않음) 치유 완료 뒤 125로 양쪽이 같다(`ok:true`). 건설 중 HP는 신전으로 확인했다. 자연 교전에서의 원격 막대 원증상은 사용자 확인으로 UV-1 범위에 남는다(자동으로 대신하지 않음).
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
  - [ ] **EL-11-09 최근 변경의 새 배포본 확인** [검증] — E2809·E2811·E2812·E2815는 개발 실행까지만 봤고 E2815 화면은 아직 눈으로 보지 않았다. 완료 기준: 새 Windows x64 ZIP 압축 해제본에서 로딩(제목 없음) → 시작 그림 → 클릭하여 시작 → 메뉴, 전체화면 시작 구간의 커서 이동, Edit 재진입 로딩창을 확인한 기록. EV-5. [커서](docs/elecpj-cursor-before-menu-2811-20261220.md) · [시작 순서](docs/webpj-start-title-before-click-2812-20261220.md) · [Edit](docs/elecpj-edit-first-loading-check-20261220.md)
- [x] **EL-12 보안·외부 접속(E2175~E2179, 최종 재감사 E2791).** CSP(실제 모드 iframe·Worker·캠페인 중 위반0, 인라인/eval 허용 제약 기록)·탐색/새 창·네 권한·외부 접속 문서와 <a id="el-12d"></a>최종 재감사(EL-12-01). 남은 기능이 새 IPC·권한·외부 접속을 바꾸면 그 부분만 재확인한다. [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [권한](docs/elecpj-permission-origin-2175-20261212.md) · [외부 접속](docs/elecpj-external-access-2179-20261212.md) · [재감사](docs/elecpj-security-reaudit-2791-20261218.md)
- [x] **EL-13 문서·기술 도움말(E1722·E2182~E2183).** EL-13a 실행 파일·도구 사용법(E2182; Windows x64 배포의 실행 파일은 `Netstorm.exe` 하나이고 로컬 서버는 게임에 내장, 개발·패키징·검사 도구) · EL-13b elecpj README 현행화(E1722; 현재 단계 줄은 README 최신화 때 갱신) · EL-13c TechnicalHelp2의 앱 내부 기술 도움말 대체(E2183; 영어·한국어 메인/미션 메뉴, 대응표 두 행 adapt, 웹 기존 메뉴 불변). 맥 ZIP 사용법은 E2270에서 README에 넣었고(macOS 실행 확인은 EL-11-06·07), Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다. [사용법](docs/elecpj-executables-and-tools-2182-20261212.md) · [기술 도움말](docs/elecpj-technical-help-2183-20261212.md) · [README](elecpj/README.md)
<a id="el-single-play-check"></a>
- [x] **EL-SPV-1 Electron 실제 창 싱글플레이 승리·진행 저장 확인(2026-12-11 사용자 결정 등록, 상위 수에 세지 않음).** 개발 실행(EL-SPV-1a E2132)과 새 Windows x64 ZIP 압축 해제본(EL-SPV-1b E2134)에서 각각 새 격리 데이터의 1-1 아군 AI 자연 승리·`Saves/options.cfg` 완료값·별도 프로세스 재시작·실제 1-2 브리핑을 확인했다. 기본 자금·기술·난이도·규칙을 유지했다(E2131 아군 AI 시작 보존 확인). [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) · [ZIP](docs/elecpj-packaged-ally-victory-2134-20261212.md)
- **사용자 추가 요구 EL-LPRC-1~2(2026-12-06 등록, 상위 수에 세지 않음, EL-LPRC-1·2 완료 E1922~E1924·E2771).** 체크와 완료 기준은 [0.10](#long-press-right-click)에 있다. 웹 공유 입력 변환(WB-LPRC-2) 위에서 `options.cfg` 교차 호환과 편집기·메타맵 경로를 확인한다.

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **2026-12-12 공통 사용자 결정: 생산 덱 유닛24개 초과 최소2열.** 네 판본 공통이며 원본과의 의도적 차이다. 웹·Electron은 [WB-DECKCOL-1·EL-DECKCOL-1](#wb-el-deck-columns)로 E2053~E2062에 완료했다. [공통 규칙](docs/production-deck-columns-20261212.md)
- **2026-12-11 사용자 결정 3건은 모두 반영했다:** [EL-SPV-1](#el-single-play-check) 등록·완료, EL-8b3a2b2c는 실제 두 창 검사와 함께 닫음, 길게 누르기 착수 순서. 원문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 7.5절.
- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Electron E1721 정책을 유지했고 사용자 결정에 따라 CPP도 CP1446~1447에서 같게 고쳤다. 남은 것은 수정된 양쪽 실행본의 교차 실물 검사(EL-9-38·39, EV-6)다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가했다**(`port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, `[web-split]`, mp todo). LAN 재접속 분기는 EL-9의 B 묶음(EL-9-11~16)에서 함수별로 판정한다.
- **EL-10b7 완료 기준 확정(2026-12-04 사용자 확인):** 공식 존 서버 대신 로컬 서버로 재현 경로를 정하고, "해당 없음" 판정 기록도 완료로 인정한다. E2173에서 이 기준으로 완료했다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c(E2021~E2028; WebMCP 미지원 판정 뒤 electron-mcp-server)에서 끝났다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다.
- **D-EL-8·9 확정(2026-12-21 사용자 답변, E2826).** Capture는 **현행 WebM 저장 유지**, CreateHelpList는 **Electron에도 이식**한다. 두 선택은 더 이상 사용자 결정 대기가 아니다. HTML 구현은 EL-9-71, 기존 Capture 명령의 실제 창/파일 확인 누락은 EL-9-72로 추적한다. [결정/완료 기준](docs/elecpj-capture-helplist-decisions-2826-20261221.md) Capture 실제 검증은 E2855·HTML 이식/새 ZIP은 E2863에서 완료했다.
- **D-EL-5 첫 Edit 로딩창 우선 지시 완료(E1604~E1606).** 두 열 목록은 원본 배치다. [근거](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** 공통 규칙 대상에 elecpj가 들어갔다(`3d4fe4701`). ‘Netstorm.exe 외 실행 파일 사용법’ 대상이 cpppj·dotnetpj뿐인 것은 의도다(elecpj는 로컬 서버를 내장해 별도 실행 파일이 없음). 경과는 [E1828 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828) 7.5절에 있다.
- **D11(공통, 보류, 2026-12-06): 조각 회전 대체 방안.** 사용자가 결정해 알려 줄 때까지 고르거나 착수하지 않는다([0.10](#long-press-right-click)). 후보와 권고는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11), 결정 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)에 있다.

## 8. 정리 기록

**2026-12-20 E2816 뒤 문서 정리.** AGENTS.md 정리 규칙1~3을 적용했다. 정리 전 저장소 원문 153,069바이트·SHA-256 `fd2a565b6f9c2bd63e8e2b266b676be610e81fc0bfa50f2b58176cdb44bb5c15`(`acf1e0348`)이고 이관 원문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)에 있다. 지난 정리 뒤 WB는 E2806~E2816, CP는 제품 변경 없는 1480·1481이며 AGENTS.md(마지막 `309ffd034`)는 바뀌지 않아 7.1 요약은 현행과 맞다.

- **뺀 것(보관본으로):** 2절의 E2806~E2816 단위별 행(주제 3행으로 합침), 0.1의 나뉜 회귀 행과 옛 상태 문장, 0.6·0.10~0.14 완료 설명의 세부, 7.5의 2026-12-11 결정 원문, 8절 E2805 정리 기록.
- **새로 넣은 것:** EL-8-08(한국어 Edit 메뉴 문구), EL-9-70(멀티 한국어 문구의 남은 화면), EL-11-09(새 배포본 확인), WB-L13-05(일본어 LAN 문구 검수), 4절의 시작 화면 의도적 차이. [ID 대응표](docs/elecpj-task-id-map-20261215.md) 6절에 E2756 뒤 새 ID를 모았다.
- **바로잡은 것:** 머리의 마지막 정기 회귀(Electron·Node26 E2810·Node22 E2805 → E2814·E2816), cpppj 취소 복귀 ‘검증 진행’ → 1480 완료, DN 취소 복귀 ‘후속’ → 2.334 완료. 미완료에서 `[x]`로 바꿀 항목은 없었다.
- **재검사:** 웹 대응표1,160행·오류0·partial/todo0·판정 필요0, Electron228행 원천 일치·경계56파일·28곳/15파일, `bundle-fresh`·`check-assets` 통과. 전체 회귀·앱 실행은 하지 않았고 제품 소스는 바꾸지 않았다.

이전 정리(2026-12-19 E2805 뒤)의 기록은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 8절, 그 앞은 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 8절과 그 앞 날짜별 보관본을 따른다.
