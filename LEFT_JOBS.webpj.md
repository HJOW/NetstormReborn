# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

webpj(웹 판)와 elecpj(Electron 판, 2026-12-01 신설)의 진행 상황·남은 단계·유효한 결정을 기록한다. AGENTS.md에 따라 두 프로젝트는 이 문서를 함께 쓰고 커밋 코드는 둘 다 WB다. 단위별 구현과 검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`, [webpj 대응표](webpj/PORT_MAP.tsv)·[elecpj 대응표](elecpj/PORT_MAP.tsv)에 있다. 지난 인계 원문은 보관 문서 끝의 최신 [2026-12-04 E1721 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721)과 그 앞의 [E1704 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704)·[E1662 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261203-through-wb04-e1662)·[E1602 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602)·[E1541 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1541)·[E1520 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520)·[E1505 뒤 elecpj 신설](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj)·[2026-11-30](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4)·[E1504](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504)·[E1488](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488)·[E1380](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) 정리 전 전문, 보관 문서 머리의 [E1339 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261126-through-wb04-e1339)부터 이어지는 날짜별 보관본을 참조한다. 공통 사항과 cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)를 따른다.

**읽는 순서:** 0.1(현재 값·다음 작업) → 0.2(webpj 단계 진행판) → [7절 elecpj](#elecpj) → 3.1(webpj 단계별 항목) → 0.5(단위 착수·종료 절차) → 필요할 때 나머지 절. 진행 요약을 요청받으면 webpj·elecpj 각각 0.1의 **실행·플레이**와 **원본과의 동일성** 두 항목으로 답한다(AGENTS.md).

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-05 E1759 실제 TCP/MOD 대기실·사용자 요청 일시 중지)

**상태(2026-12-05 E1759 마감 후 사용자 요청 일시 중지):** E1721(EL-9c3a1)까지 LAN 검색/내부 서버 시작/발견·로컬 접속, E1722 문서, E1723~E1729 검색34/35 비동기 몸체·실제 Client 장치·Root 창/내장 IPC·독립 프로필 공통 존재 경로, E1730 비동기 공통 실행기·E1731 CP1447 판정·E1732 프레임 재개 경계를 완료했다. E1733 자연 Client의 실제 Raw 상태·slot2/4·비동기 FIFO/수신·편집 합성·종료 대기에 이어 E1734에서 Run20~27·별도 Challenge1Ch·현재 Chat/Core/언어/이름과1Dh canonical 수신을 연결했다. 실제 worker의21→23/0Fh→25→26/1Ch→27→1Dh/28 경계·CPP 응답7관측, 관련 웹65/EL90·lint/빌드를 통과했다. E1735에서 같은 next3을 기존 Native 메뉴3/다음4에 인계하고 World 없는 실제 Guide7·버전 실패12/실제 Tell도 연결했다. 정기 Electron 전체937/937·460.754523초와 lint/빌드도 통과했다. E1736에서 CS21328BYTE/최초 좌표·current/Prepare/실제 물리 접두와 자연 Client 수명을 구현해 CPP6사례/318행·CS 양쪽 Node5·관련43·고정 시각4·웹 Node26/22 전체 각각7,171/7,171을 순차 통과했다. E1737에서 CS 스칼라/투영 초기값·peer/참가자/전투 조회를 CPP45사례/315행·관련46·Node22 집중8·최종 뷰/실제 앱4·빌드/lint로 마감했다. E1738에서 독립 가변 배열·ClearArray의 순차 해제/부분 상태를 CPP25사례/200행·집중11·Node22 6·분리2와 정기 Electron948/948·492.855969초로 마감했다. E1739에서 CS 이미지/두 Animator TYPE·기존 RawImage crop/RLE를 연결하고 CPP35사례/455행·집중13·Node22 8·실제 앱 관련56·분리2·lint/빌드를 통과했다. E1740에서 FortDescend의 현재 Territory/섬/지도·생산 Route·쓰기·최종 snapshot callback 선행을 CPP 실제 Client23사례/322행·집중/자연 Client3·관련59·Node22 2·lint/빌드와 정기 웹 Node26 7,171/7,171로 마감했다. E1741에서 LAN 옵션 창 공장/현재 getter·설정/Attach·serial 입력/모달/부분 생성 반납을 CPP37사례/629행·자연 Client 집중2·Node22 1·대응표/경계6·lint/빌드·정기 Electron955/955(535.8770884초)로 마감했다. E1742에서 NoWorld 저장의 현재 Object/Content Robust·HasLevel/제단·다이스/기본 Level을 CPP54사례/162행·자연 Client 집중3·Node22 2·관련48·lint/빌드로 마감했다. E1743에서 같은 Template의 현재 stream 고정 반환 수명·일반/인라인 writer와 순수 NoWorld State Get·최소 확장을 CPP18사례/54행·집중4·Node22 3·관련52·분리2·lint/빌드로 마감했다. E1744에서 내용물/공간 cursor와 현재 finder/같은 Pool·Hash를 CPP28사례/28행·집중2·Node22 1·lint/빌드·정기 Electron964/964(450.2213793초)·웹 Node26/22 각7,171/7,171(729.4456382/579.1339231초)로 마감했다. E1745에서 TypeNames의 고정 count/현재 이름·owner/State/stream과 Native 진단을 CPP 공개 접두16사례/64행·집중3·Node22 2·관련57·분리2·lint/빌드로 마감했다. E1746에서 같은 장기 Deck 메모리/현재 금지표·공장/제품·압축/합계를 CPP 공개 Battle 접두31사례/124행·집중2·Node22 1·관련59·분리2·lint/빌드로 마감했다. E1747에서 같은 Native Deck을 고정 stream의 기존 저장 부모에 연결하고 CPP31사례/124행 재사용·집중4·Node22 3·관련63·분리2·lint/빌드·정기 Electron973/973(370.7635703초)로 마감했다. E1748에서 현재 Player 기술 SID/Native cursor·Content Robust·재귀 내용물을 고정 stream에 연결하고 CPP 공개 Battle28사례/84행·집중3·Node22 2·관련66·분리2·lint/빌드·정기 웹 Node26 7,171/7,171(699.4123123초)로 마감했다. E1749에서 현재 Core 포인터/기술 bit·자기 다이스 count 하한을 CPP 공개 Battle23사례/138행·집중2·Node22 1·관련68·분리2·lint/빌드로 마감했다. E1750에서 같은 현재 모드/고정 Player·단일 난수/시각·seed/SP의 CoreData 저장을 CPP32사례(기존23 재사용+새 seed9/63행)의 전체276BYTE·집중4·Node22 3·관련72·분리2·lint/빌드·정기 Electron982/982(466.278988초)로 마감했다. E1751에서 현재 Pool/Hash·섬/청크·공유 직렬화 전역의 Objects/Territory를 CPP 공개 Battle50사례/1,350행·집중3·Node22 2·관련75·분리2·lint/빌드로 마감했다. E1752에서 같은 단일 난수·현재 Guide/Mission·장기 Badges의 후단을 CPP 공개 Fort24사례/144행·집중4·Node22 3·관련79·분리2·lint/빌드·정기 웹 Node26/22 각7,171/7,171(524.1535969/809.9418096초)로 마감했다. E1753에서 현재 State Notify/파일 이미지·해석된 저장 정책/숨김 표·보호 IPC 저장을 CPP 공개 통지35사례/385행·집중3·Node22 2·관련85·분리2·lint/빌드·정기 Electron992/992(467.8290226초)로 마감했다. E1754에서 전체 Fort/Battle/Current의 같은 동기 장치·독립 모드/owner 재조회·부분 실패/재시도를 CPP27사례/29호출/2,128행·집중3·Node22 2·기존 편집 포함 관련122·분리2·lint/빌드로 마감했다. NativeFortSnapshot.cpp는 port다. E1755에서 현재 이름/파일명·기본/원격 경로와 같은 Native Current/Notify/State를 CPP 실제 장치27사례/2,144행·집중3·Node22 2·관련108·분리2·lint/빌드로 마감했다. 실제 제품 Fort/사용자 이름/서버 선택·투영·메타 World 인계·제품 메뉴 진입·실제 두 창 재송신/만료·메타/로비와 EL-5a1b는 미완료다. 전체 목표는 미완료이며 단위마다 문서 갱신·로컬 커밋하고 push하지 않는다. E1756은 일반 Fort 목록0·같은80문자열/40입력·신규/기존 Fort의 실제 State6 설치와 공통 확정 뒤 loaded/옵션을 연결했다. 기본 Unnamed의 실제 이름 모달·Subscriber 파일/Notify·로컬 주소 설정/취소·실패 재시도도 연결했고 원본 HTML 생성20행·집중16·Node22 16·관련61·Chromium4 및 정기 전체를 통과했다. E1757은 Connect0의 실제 같은 큐·lastMultiplayerFort/모드0·pending/next6·다음 Poll의 일반 Fort 진입을 연결했다. 원문 script parser·release/FIFO/경로 실패·재예약과 집중5/Node22 5·관련39·lint/빌드를 검증했다. 실제 메인 버튼 노출과 Connect1 이후 LAN 선택/로비는 후속이다. E1758은 같은 CPP 지역 함수의 NRL1 포장/고정 BYTE·NUL·이름/포트·peer/광고 포트와 LanBattleRoutes의 불변 정렬/조회/fallback을 이식했다. 실제 CPP82입력의 전체 반환/예외 종류/변경 BYTE와 집중3/Node22 3·관련56·lint/빌드를 검증했다. LanBattleLobby는 이 선행만 partial이며 실제 TCP/MOD 합의·제품 로비는 후속이다. E1759에서 실제 TCP/MOD 대기실의 명단/광고 경로·고정 Zone/ACK/drain·한 번 인계·거부/끊김/timeout/비동기 반납을 연결했다. CPP 공개 대기실12사례/86상태/98행의 전체 Player/명단/요청/장부·집중17/Node22 17·관련71·lint/빌드와 정기 전체를 통과했다. 사용자 요청대로 이 단위 문서/커밋까지 마무리하고 목표를 일시 중지한다.

**재개 때 지킬 것(2026-12-03 goal 지시):** 실제 공격·포획·희생·승리의 자동 재현은 캠페인1-1~1-5·스커미시의 아군 AI로만 하고 다른 스테이지는 사용자 직접 확인으로 남긴다. 단순 진입·대기·생산·건설 검사는 진행한다. 물리 환경·모국어 사람 검수·DN 모딩 결과 대기는 새 근거 없이 완료로 바꾸지 않는다. 원본/CD·기존 분석 자료와 다른 세션의 dotnetpj 변경은 보존하고, 테스트/커밋 번호는 현재 로그에서 다시 확인하며 push하지 않는다.

**동시 작업 TCP(2026-12-04 사용자 추가 지시):** 다른 채팅에서 dotnetpj가 TCP 포트를 점유할 수 있다. 시험 실패 시 실제 OS 오류와 점유 상태를 확인하고 다른 채팅 프로세스는 종료하지 않는다. 포트 충돌 재시험은 새 임시 포트로 진행하고 근거를 기록한다.

**재개 전 확인:** 2026-12-03 정리 때 남긴 Git 제외 자료 확보와 정기 웹 차례 회복은 E1663·E1664에서 끝났다(원문은 [E1704 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704) 0.1). 2026-12-04 2차 정리 때 `webpj/extracted`·`elecpj/out`·`extracted/webpj-oracle/225553df/Netstorm.exe`·`extracted/refined`가 작업 트리에 있고 H: 여유가 약1.5TiB임을 확인했다(2026-12-03 디스크 부족 때의 정리 후보 표는 [E1662 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261203-through-wb04-e1662) 0.1). 재개 때는 Git 상태와 현재 커밋/테스트 번호만 다시 확인한다.

| 기간 | 진행·중지 | 단위 |
| --- | --- | --- |
| 2026-12-02~03 | 여러 차례 재개·일시 중지(디스크 여유 부족 긴급 중단 두 번 포함, 행별 원문은 [E1704 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704) 0.1) | E1604~E1662(첫 Edit 로딩창·편집 객체/섬/지형·Test Battle·시나리오·특별 복귀, 아크 스파이어 E1611, 로컬 서버 Root 앞부분) |
| 2026-12-04 | 재개 → E1704 마감 뒤 사용자 요청 일시 중지 | E1663~E1704(로컬 서버 완성·Client TCP/입장/hostname/bind) |
| 2026-12-04 | 재개 E1705 → E1721 마감 뒤 멈춤(2차 인계 정리, 사용자 확인) | E1705~E1721(UDP·미션/메타 인계·Root 접속·자연 Client·편집 수명·종료 진단·검색/서버 시작/36·38 접속) |

- **webpj 실행·플레이**
  - **화면·메뉴:** 브라우저 ‘클릭하여 시작’(첫 적재 뒤 최소 6초, E1308), 시작 title 그림, 메인 메뉴·캠페인/데모 목록·도움말·옵션·Credits와 개발용 지형 미리보기가 동작한다. 옵션에는 Reset All 게임 안 확인 창, 6개 언어 선택(E1504), 프레임 출력 기본·향상(잠김)(E1503), 모드 관리(E1483), 설정·진행 JSON 복사/불러오기(E1487)가 있다. 메인 메뉴 중앙 타이틀은 원래 비율로 화면 높이에 맞춰 가로 중앙에 그리고 클릭 시작 화면도 같은 배경을 쓴다(E1541, 네 판본 공통 사용자 요청, 버튼·입력·인트로 순서 유지, [근거](docs/main-menu-full-height-20261201.md)). E1603에서1278×960 RGB 자산과 불투명 UI 가림을 적용했고 시작 관문/스플래시를 각각 클릭하는 검사를 추가했다. Campaign ▸ Skirmish 구분선과 선택 아이콘은 원본 자료로 맞췄다(E1489, [근거](docs/webpj-skirmish-selection-icons-20261129.md)).
  - **미션:** 캠페인 목록 31개(Early Missions 6·세 캠페인 묶음 16·Priest Training 9)와 데모 3개가 시작되고, 장시간 진행과 몽키 시험에서 오류·먹통이 없다. 스커미시는 무작위 섬·간헐천 월드에서 AI와 진행되고 사제 사망 패배 안내까지 이어지며(E1262), Outpost 허용·금지와 실제 건설을 연결했다(E1447~E1448). 승패 안내 뒤 흐름(Continue·Replay Mission·Leave/Next Mission·진행 저장)과 미션 프레임의 원본 주 루프 순서(E1230~E1234·E1266)를 확인했다. 공식 Tutorial1~6은 다음 단계 조건을 우측 하단에 표시한다([0.8절](#tutorial-objective-port)).
  - **조작:** 사제 선택·이동, 가장자리·Alt·가운데 버튼 스크롤, 미니맵 클릭·끌기, 생산 격자 클릭·단축키(D 포함)·조각 회전(C·회전 방향 옵션)·다리 배치, 사제·워크샾·제단·신전·배터리·제네레이터·운반체 우클릭 메뉴(회수·기도·Cast/Drop·Carrying/Drop·폭탄 Detonate!), 객체 명령(Detonate·Meltdown·신전 명령), 주문 시전과 주문 보유 골렘의 적 사제 포획·Drop(E1318~E1319), 화면 위치 키(F4/H·F5·TAB·U·Shift+숫자 저장/숫자 복귀)와 방향키 카메라 이동(E1291), 미니맵·스톰 파워 표시·생산 창·채팅 도우미 단추의 우클릭 빠른 도움말이 동작한다.
  - **게임 메뉴:** ESC 또는 화면 우측 상단 버튼(웹 전용)으로 Game·View·Options·Players·About 메뉴막대를 열고, Leave/Restart Mission, F1·F2·F6·F7·F8·F9·Shift-F3·T, Pause, Shift-F7 화면 GIF 저장, Players 메뉴의 송금·동맹이 실행된다. 버전 창의 11.01 패치·`Copyright 2026 HJOW` 줄(E1289)과 한국어 메뉴 전수 점검(E1290)을 마쳤다.
  - **HUD 틀·채팅 창:** Uber 루트가 좌측 사이드바·하단 미니맵 칸·구분선을 원본 위치로 도킹하고 지도 영역이 `{85,0,W,H}`다. 논리 화면은 화면비별 최대 1280×720·800·960·1024이며 더 큰 창은 CSS/DPR 표시만 확대한다(E1488). F3 채팅 창의 로그·입력·점 명령·Tab 완성·붙여넣기/복사/잘라내기·도우미 메뉴가 동작한다(E1169~E1179·E1320).
  - **사용자 플레이 완주:** 캠페인1-1~1-6(2026-11-29), 1-3~1-6·2-1~2-3(2026-12-01), **2-4·2-5·3-1(2026-12-02 보고, E1550)**을 사용자가 webpj에서 직접 플레이해 완주했다. 합계 범위는 캠페인1-1~1-6·2-1~2-5·3-1이다. 사제 훈련은 마지막 ‘비밀’을 뺀8개를 완주했다. 1·2단계 완료 키는E1505 영어/한국어 Chromium5/5로 보완했다. [사용자 플레이 결과](docs/webpj-manual-play-results-20261201.md) · [완료 기록 수정](docs/webpj-priest-training-progress-20261201.md)
  - **미완성·범위 밖:** 캠페인3-2~3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 목표 수행·자연 완주는 사용자 직접 확인으로 남았다(3.1절 M4). 지식 NSInfo 패널·Players 하위 Ignore chat·Whisper To·정보 보기·의식 보상 선택 UI·인트로 영상은 웹 범위 밖이다(E1167·E1171·E1180·E1202). Edit·멀티플레이·종료·해상도/전체화면은 웹에서 제외하고 elecpj가 맡는다(7절).
- **webpj 원본과의 동일성**
  - **M1 메뉴(E1541 타이틀 확대 전 1:1 기준):** 영어 4:3 메뉴 8장면은 cpppj 오라클과 알려진 차이 영역(Campaign 창 크기·Options 팝업 위치) 밖에서 픽셀 차이 0이고 구름 배경도 같다(E1298).
  - **L2 시작 상태(E1283):** 고정 시각 모드(`?fixed=25`)에서 Tutorial1 Load/Start의 난수열·논리 화면·Session 덤프가 cpppj 기준선 오라클과 같다. 4:3·16:9(E1488부터 1280×720, CP1384 오라클)·16:10의 90프레임 화면 0픽셀이고 덤프는 환경 의존인 `sp 1`·`player:*` 행만 다르다. 한국어(E1323)는 첫 안내 창 밖 0픽셀이며 창 안 차이는 번역·글꼴 차이다([근거](docs/webpj-korean-m2-20261124.md)). 31개 미션의 시작 5·30·120프레임 덤프도 모두 같다(E1313).
  - **L3 입력 진행:** cpp `--ui-script` 입력 단계표로 Tutorial1~3의 완료 창·다음 미션 해제와 Tutorial4 단계 E1(E1335)·Tutorial5 단계 B(E1340)·ESC 메뉴(E1327)까지 체크포인트 화면 0픽셀·덤프 일치다. E1336 이후 Tutorial4 `a220` 생산 하위 메뉴 영역은 8,656픽셀 알려진 차이로 검사한다(영역 밖 0픽셀). 캠페인 16개는 브리핑·시작·대기1200프레임을 화면3곳 0픽셀·덤프 허용 밖 0으로 대조했다(E1350~E1365). 단계별 근거는 [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) L3 행에 있다.
  - **부품:** 월드·UI 부품은 원본 10.78 x86 fixture 또는 독립 계산으로 대조했다. 대응표 1,007단위 중 732행은 Tutorial1 실행에서 모듈 함수가 모두 실행된 `session`이다(E1283).
  - **한국어 글자:** 갈무리11 12px 격자, 제목 배율·보통체(사용자 결정)·한글 기준선은 cpppj와 다르게 둔다([0.7절](#korean-font-change)).
  - **미검증:** 세 캠페인 묶음의 목표 수행 L3·L4b 소리. 사용자 자연 완주는 L3·L4b 동일성 대조 완료로 세지 않는다. Tutorial4 E1~I1·Tutorial5 D 이후·Tutorial6 E 이후의 특정 적 공격·포획·희생·승리는 사용자 지시로 건너뛰고 사용자가 직접 확인한다.
- **elecpj 실행·플레이(7절)**
  - **실행:** `npm --prefix elecpj start`(Electron 45.5.0/Chromium156, Node `^22.13.0 || >=24.0.0`, webpj 의존성 선행)와 Windows x64 ZIP 압축 해제본의 `Netstorm.exe`에서 클릭→타이틀→메뉴→미션 진입·설정 저장·정상 종료가 동작한다(E1507·E1523·E1525). 게임 코어는 webpj와 같고 승리·완주 확인은 없다. [실행 셸](docs/elecpj-shell-verification-20261201.md) · [Windows ZIP](docs/elecpj-windows-distribution-20261201.md)
  - **데스크톱 기능(E1508~E1522):** 로컬 글꼴(갈무리11·일본어 TTF)·격리 모드·외부 요청0, 사용자 루트(Windows Saved Games, 리눅스·맥 `$HOME/.netstorm`)의 cpppj 호환 `Saves/options.cfg`·모드 `Saves/electron-user-state.json`·`Cache/!color.dat`·`logs/yyyyMMddHHmmss.log`, 읽기 전용 설치, Reset All 후 종료, Quit·창 닫기, 일반 7해상도 즉시 적용, 전체화면 시험 전환·확인/15초 복구·Alt+Enter·설정 저장/재실행 복원(E1521), 실제 Screen 비트·F12 원본 커서·레터박스 밖 모니터 끝 스크롤(E1522). [7.3·7.4절](#elecpj-board)
  - **배포(E1523~1525):** 고정 패키징·원본 PE/창 아이콘·favicon·외장 글꼴, Windows x64·ARM64 ZIP 생성(x64는 압축 해제 실제 실행, ARM64는 정적 검사). [패키지](docs/elecpj-packaging-20261201.md) · [아이콘](docs/elecpj-icons-20261201.md)
  - **Edit(E1526~E1631·E1717):**
    - 완료: 기존 폴더와 사용자 `CustomMaps`의 무제한 목록(50행 두 열 스크롤, 실제 배포 503개)과 첫 이관 로딩창·진행률(E1526~E1530·E1606), 기존 맵(TEST01)·새 이름 맵의 실제 편집 World(State1/4) 진입·Save as 저장/재열기·Game ▸ Main Menu 복귀·최근 저장 질문 No 삭제(E1585~E1596), 다리 품질·일반/Ctrl 좌클릭·SetOwner·Destroy·다른 TYPE 메뉴·F8 취득/이동(E1597~E1609), 섬 창/21개 후보·드롭·충돌 거부·추가 섬 저장·개별 지형 삭제(E1610~E1618), Test Battle 진입·편집 복귀(E1619·E1620), 시나리오 SP·기술·한글 AI·동맹·브리핑 편집/저장과 Test Battle 반영(E1621~E1625), 특별 복귀의 결과 음악·이어 설치·Guide 요청/제목42(E1626~E1631), 같은 앱 재초기화 때 편집 Client 소비자 반납(E1717). 저장본은 cpppj와 양방향으로 열리고(E1602·E1617) 시나리오 저장 바이트도 같다(E1624).
    - 남음: Yes 재접속·LAN 복구 정리(EL-9e 뒤), 새 맵 조작 확인(EL-8b4d), 편집 중 건설·생산 배치 확인(EL-8b3b2). [7.4절](#elecpj-board)
    - 제외: 섬 전체 이동/삭제는 원본에 없어 요구하지 않는다(2026-12-03 사용자 확인, E1618).
  - **로컬 서버(EL-9a, E1632~E1692 완료):** cpppj `root` 57단위(port45·adapt12)를 앱 안(메인 프로세스의 내부 Node worker)에 이식했다. 별도 R.exe는 만들지 않는다. 시계·설정·메인 반복·로그/진단·RootDirectory·연결 번호·주소·Node TCP/UDP·Select·Pump·패킷 관찰/기록/등록·Transceiver·라우팅/안내·로그인·서버 목록·CCh 대전 전체(배치·제어·이동·종료·준비/퇴장·전투 시작·로그인·관리자·채팅·명령)·관리 파일/길드·원격 명령·Root 제어를 실제 루프백 TCP/UDP와 CPP 관측으로 대조했다. 보호 preload로 서버 기동·reset·정상/실패/자체 종료 재실행·사용자 파일과 최종 x64 배포 창(TCP23BYTE·종료0)을 확인했다.
  - **LAN 클라이언트 전송(EL-9b, E1693~E1716 완료):** TCP 부분 frame·보호 MessagePort 소켓 세션·renderer IO·앱 포트 인계(E1693~E1696), Client TCP owner·실행 장부/지연·MOD 입장·hostname/bind(E1697~E1704), host UDP 세션·현재12 UDP owner·개발/배포 두 앱 UDP 탐색(E1705~E1708), MissionNetwork 참조/복합 조정자 인계(E1709~E1710), Root 주소/응답·서버 목록 저장·Runtime Root 접속(E1711~E1713), Client 연결 owner·패킷 기록·자연 Client 생성/반납(E1714~E1716). `LocalTcpTransport`·`LocalUdpTransport`는 port다.
  - **LAN 검색·접속(EL-9c 진행, E1719~E1721):** 검색 몸체/66h 수신(E1719)·내부 서버 시작 State37(E1720)·발견36/로컬38의 실제 TCP11 접속과 서버 선기동 UDP 공유 보정(E1721)을 개발/배포 두 앱에서 확인했다. 남음 — 검색34/35·공통 확정/프레임·메뉴/로비 UI(EL-9c3a2~c4), 메타·전투·재접속(EL-9d~e). 아직 게임 화면 메뉴에서 LAN 접속·로비·전투는 할 수 없다.
  - **미완성:** 다중 모니터 물리 확인(EL-5c3)·종료 지연 원인(EL-5a1b)·업스케일(EL-6)·MCP(EL-7)·편집 남은 확인(EL-8b3b2·b4d)·특별 복귀 Yes 재접속/LAN 복구 정리(EL-8b3a2b2c·c2)·LAN 검색/로비/메타/전투/재접속(EL-9c3a2~c4·d~g)·10차 버그(EL-10)·ARM64 실제 실행/리눅스·맥 배포(EL-11b3·c·d)·CSP 등 보안 검사(EL-12)·문서(EL-13).
- **elecpj 원본과의 동일성:** 게임 코어는 webpj의 L2·L3 판정을 공유한다(플랫폼 주입 뒤 웹 기본값 L2 세 화면비0픽셀 E1508, Electron 두 실행의 90/130프레임 화면·덤프 동일 E1516). cpppj와 직접 맞춘 것은 `options.cfg` 왕복(E1513)·해상도 표(E1520)·로그 규칙(E1517)·전체화면 설정 왕복(E1521)이고, Edit 부모 대부분은 원본 x86 관측 입력으로 대조했다(E1527·E1530~E1533·E1535·E1537~E1539). Fort 파일 cpppj 양방향 교차 열기는E1602에서 전체7,269자산/896다리로 확인했다(EL-8c2). 시나리오 저장 바이트(E1621~E1625)와 서버 부품(cpppj 관측 PacketObservers2,770·ParticipantState96·서버 목록 CRT270·CCh 상태162행 등, E1641~E1692)과 Client TCP 부품(wire·owner·실행 장부·지연·MOD 입장·hostname·bind, E1693~E1704)과 UDP owner·복합 조정자·Root 응답/서버 목록·연결 owner/패킷 기록·검색/서버 시작/36·38 접속(E1707~E1721)도 CPP 관측으로 대조했다. Electron 창의 cpppj 정지 시각 L2 픽셀 대조는 후속이다.
- **기준 값(2026-12-04 E1721 마감)**
  - **마지막 완료 단위:** E1759 실제 LAN TCP/MOD 대기실 제어 백엔드(EL-9c4a2)를 CPP 공개 API/실제 loopback과 대조했다. backend a1/a2는 완료했지만 실제 제품 선택/주소 복귀·로비 GUI·두 앱과 Native 전투 caller는 c4b/c3c4b~c·9d~e에 남았다. [근거](docs/elecpj-lan-battle-lobby-1759-20261205.md)
  - **최신 cpppj:** 제품1447(`798369eb4`)·최신 ZIP1431(제품1428, 이후 수정 미포함). 웹 고정 기준선 `225553df`(제품1313)·기존 오라클은 유지한다. E1731에서 CP1447 변경3행을 웹/Electron별 판정해 현재 판정 필요0행으로 갱신했다(3.6절). 메타 그림 삭제는 기존 Session 경로로 처리함을 확인했고 실제 메타 장면·교차 접속/종료는 EL-9d/f/g에 남는다.
  - **운영 번들·자료:** `www/dist/netstorm.bundle.js` 5,922,233바이트(E1756 재빌드·신선도 통과, 크기 관문9,900,000바이트), Electron 번들6,398,653바이트(E1759 재빌드, Git 제외), 공개 자산 매니페스트510파일(RGB BMP 추가), fixture manifest1,340항목.
  - **모딩 진행 범위:** WB가 공통 계약을 주도한다. WB 구현·자동 검증(E1470~E1484)과 cpppj CP-MOD-1~5(1396~1429, CPP–WB 대조 일치)는 끝났고 DN MOD-2~4 결과와의 적합성 대조만 남았다([3.7절](#modding-api)). elecpj는 webpj JS 모드 API를 그대로 쓴다(AGENTS 14차).
  - **재적용 금지:** CP 오류 문맥/Residence/epoch 초안은 E1390~E1392 제품에 반영했다. `webpj/extracted/cpp-post1381-plan-20261127.json`의 clock 판정은 E1392로 대체됐다.
- **전체 회귀**
  - **최신 전체 통과:** Electron E1757~E1759 **1,032/1,032**(365.4174203초), 웹 E1756 Node26 **v26.13.0 7,171/7,171**(570.0834898초), Node22 E1752 **v22.23.3 7,171/7,171**(809.9418096초)다. 모두 실패·취소·미실행·todo0이다. 다음 Electron 전체는 E1762, 웹 Node26/Node22는 E1760이다. Chromium 최신 E1756 고정 시각4/4·세 화면비0픽셀, 신선도·분리는 같은 단위 웹 전체에 포함된다. 웹 번들은5,922,233BYTE다.
  - **주기:** 정기 웹 전체는 HJOW-Athlon에서 완료 단위4회마다 Node26, 8회마다 Node22를 순차 실행한다(0.5절). E1544(7,093)부터 E1720(7,146)까지 모두 실패·취소·미실행0이다. 2026-12-04 차수는 Node26→Node22 E1664·E1672·E1680·E1688·E1696·E1704·E1712·E1720, Node26 E1668·E1676·E1684·E1692·E1700·E1708·E1716이다(앞 정리 목록에서 빠졌던 E1708 7,143을 2026-12-04 2차 정리 때 보충). Electron 전체는 완료 단위3회마다1회(E1694~1696 751부터 E1718~1720 877까지 모두 통과)이고 집중/연관 검사·lint는 단위마다 통과시킨다(2026-12-04 사용자 지시). 차수별 시간·통과 수는 [E1721 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) 0.1과 단위 문서에 있다. 실제 창 도구와 무거운 전체 검사는 병행하지 않는다(E1696: 병행 Root 창30초 종료 시간 초과1건, 원인 미확정; 직렬3회·배포 두 앱은 통과). 중단한 중간 전체는 통과 횟수에 포함하지 않는다. WWW/웹 번들 고정은 해제돼 있다.
  - **Chromium:** E1313 전 미션 시작 상태 옵트인 전체 32/32 통과. 기존 전체 e2e는 E1312 199건 중 186 통과·12 옵트인 미실행·한국어 브리핑 1건 부하 중 시간 초과(단독·3회 반복 통과)다. 고정 시각 L2·L3 e2e와 단위별 검사 목록은 [E1327 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1327)과 각 단위 문서를 따른다.

<a id="next"></a>

#### 다음 작업

**재개 진행(2026-12-05 사용자 goal):** E1726 뒤 중지를 해제하고 E1727 내장 Root 존재 IPC·E1728 실제 검색35 제공자·E1729 독립 프로필 공통 존재 경로와 개발/배포 각 두 창을 검사·문서로 마감했다. 사제 포획/희생·특정 적 공격·승리는 캠페인1-1~1-5/스커미시 아군 AI 범위만 자동 수행하고 나머지는 사용자 직접 확인으로 유지한다.

- **일시 중지·재개 다음 E1760 — LAN 선택/주소 복귀·제품 로비(c4b):** 2026-12-05 사용자가 현재 작업의 마무리/문서/커밋 뒤 목표 일시 중지를 요청했다. E1759의 제어 backend 마감 뒤 중지하며 다음 단위는 착수하지 않았다. 재개 때 Git 상태/최근 커밋·문서/로그부터 확인한다. 다음은 같은 실제 앱/Client 수명에 LanBattleLobby를 연결하고 OpenLanChoice·Server Address 확정/취소 후 복귀·host/join/Start/Cancel과 자기 창/소켓 반납을 구현해 실제 두 앱 개발/배포에서 확인한다. 이어 c3c4b~c의 메인 Multiplayer 노출/Connect·Cancel·검증 비활성/실패 안내·FortDescend/전체 snapshot·Native 인계를 마감한다. 메타19/28~33·투영/표시·전투/재접속 d~g와 실제 검색34/35 재송신/만료·두 창은 남았다. EL-5a1b·물리/언어/사용자 직접 플레이 대기와 원본/CD·다른 세션 DN 변경 보존 규칙을 유지한다. 다음 정기 웹 Node26/22는 E1760, Electron은 E1762다. 이후 EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13이다.
- **현재 구현/판정:** root57은 port45/adapt12/partial0/todo0이다. LocalTcpTransport/LocalUdpTransport·RawChallengeLoginReply·RawChallengeState는 port이며 ClientChallengeGlobals.cpp는 가변 배열까지 port이며 별도 ClientChallengeImages.cpp도 port다. NativeMetaProjection은 초기 물리만 partial이다. Runtime은 Run20~27/34~38·Root/Challenge 로그인을 구현했으나19/28~33·메타 장면 본문(EL-9d/e)이 남아 partial이다. 대응표211행(port100/adapt25/partial4/todo69/skip12/-1, `UberReconnect.inc` 분할 행 포함)·경계57파일/직접 throw29곳·15파일이다.
- **검사 주기:** Electron 전체는 완료 단위3회당1회(마지막 E1757~E1759 1,032/1,032·365.4174203초, 다음 E1762), 웹은 완료 단위4회당 Node26·8회당 Node22다. 마지막 웹 전체는 E1756 Node26 v26.13.0 7,171/7,171·570.0834898초와 E1752 Node22 v22.23.3 7,171/7,171·809.9418096초이며 다음 Node26/Node22는 E1760다. 중단/실패 재시험은 정기 통과 회차에 합산하지 않으며 무거운 전체와 실제 창 시험은 순차 실행한다.
- **경계/작업본:** 실제 OS 완료·소유권/종료를 유지하고 가짜 접속 성공이나 임의 flag로 통과시키지 않는다. 공유 웹 슬롯/번들 변경은 양쪽 lint/빌드·고정 시각·정기 전체로 검증했고 원본/CD·다른 세션의 DN 변경은 보존했다. 검사 종료 뒤 작업본 고정은 해제했다. 재개 뒤 현재 Git/테스트 로그에서 번호를 다시 확인하고 push하지 않는다. 사용자 직접 플레이·물리 환경/언어 검수·DN 결과 대기는 유지한다.

webpj의 고정 이식 대상 partial·todo는 0이다. 2026-12-01 결정에 따라 elecpj를 우선하며, 아래 순서로 본다. 끝낸 단위는 [완료 이력 요약](#e951-e1081)에 있다.

1. **elecpj 진행 지점(E1755·goal 재개).** EL-9a 서버·EL-9b 실제 Client 전송/수명·편집 Client 반납 E1717·종료 진단 E1718·검색/수신 E1719·내부 서버 시작 E1720·현재36/38 실제 접속/서버 UDP 공유 E1721·README E1722·검색34/35 비동기 몸체 E1723·Client 난수/포트 E1724·UDP/팔레트 E1725·Windows Root 창 조회 E1726·내장 worker 존재 IPC E1727·실제 검색35 제공자 E1728·독립 프로필 공통 존재 경로/개발·배포 각 두 창 E1729를 마감했다. E1730 비동기 공통 실행기와 E1731 CP1447 변경 판정/공유 삭제 진단도 끝났다. E1732 앱 slot2 비동기 프레임 경계·정기 EL917/웹 Node26 7,168·고정 시각4도 마쳤다. E1733 실제 자연 Client 상태·slot2/4·비동기 FIFO/수신·편집 합성/종료 대기도 마쳤다. E1734 Run20~27·별도 Challenge1Ch/실제 Chat·Core·언어·handle·1Dh 수신과 실제 worker 전체 접속/로그인 경계도 마쳤다. E1735 일반 Fort/Native3·다음4·World 없는 Guide7·버전12/실제 Tell 인계도 마쳤다. E1736 CS 생성/Reset·공통 좌표/장기 물리와 자연 Client 수명, CPP6/318·관련43·고정 시각4·웹 Node26/22 각7,171도 마쳤다. E1737 CS 스칼라/조회·투영 초기값과 CPP45/315·관련46·양쪽 Node·최종 실제 앱/뷰4도 마쳤다. E1738 독립 가변 배열/순차 해제·CPP25/200·집중11·Node22 6·정기 EL948도 마쳤다. E1739 CS 이미지/두 TYPE·CPP35/455·집중13·Node22 8·실제 앱 관련56·분리2·lint/빌드도 마쳤다. E1740 FortDescend 선행·CPP23/322·관련59·Node22 2·정기 웹 Node26 7,171도 마쳤다. E1741 LAN 옵션 창·CPP37/629·자연 Client2·Node22 1·대응표/경계6·정기 EL955·lint/빌드도 마쳤다. E1742 NoWorld 가상 조회·CPP54/162·자연 Client3·Node22 2·관련48·lint/빌드도 마쳤다. E1743 현재 stream/State·CPP18/54·집중4·Node22 3·관련52·분리2·lint/빌드도 마쳤다. E1744 순수 cursor·CPP28/28·집중2·Node22 1·정기 EL964/웹 양쪽7,171·lint/빌드도 마쳤다. E1745 TypeNames·CPP16/64·집중3·Node22 2·관련57·분리2·lint/빌드도 마쳤다. E1746 현재 Deck 메모리/갱신·CPP31/124·집중2·Node22 1·관련59·분리2·lint/빌드도 마쳤다. E1747 Deck 저장·CPP31/124 재사용·집중4·Node22 3·관련63·분리2·정기 EL973·lint/빌드도 마쳤다. E1748 기술/내용물·CPP28/84·집중3·Node22 2·관련66·분리2·정기 웹 Node26 7,171·lint/빌드도 마쳤다. E1749 현재 Core·CPP23/138·집중2·Node22 1·관련68·분리2·lint/빌드도 마쳤다. E1750 CoreData/seed/SP·CPP32사례 전체276BYTE·집중4·Node22 3·관련72·분리2·정기 EL982·lint/빌드도 마쳤다. E1751 객체/지형·CPP50/1,350·집중3·Node22 2·관련75·분리2·lint/빌드도 마쳤다. E1752 후단·CPP24/144·집중4·Node22 3·관련79·분리2·정기 웹 양쪽7,171·lint/빌드도 마쳤다. E1753 통지·CPP35/385·집중3·Node22 2·관련85·분리2·정기 EL992·lint/빌드도 마쳤다. E1754 전체 Native 부모·CPP27/29호출/2,128·집중3·Node22 2·관련/편집122·분리2·lint/빌드도 마쳤다. E1755 현재 이름 장치·CPP27/2,144·집중3·Node22 2·관련108·분리2·lint/빌드도 마쳤다. 다음은 Fort 선택/State6·사용자 이름/서버 입력·실제 두 창 재송신·만료다. 프레임·메뉴/로비 UI·EL-5a1b 원인 확정·편집 건설/새 맵 조작(EL-8b3b2·EL-8b4d)은 남았고 Yes 재접속/복구는 EL-9e 뒤다.
2. **M4 사용자 확인·제보 후속(3.1절).** 캠페인3-2~3-5·사제 훈련 ‘비밀’·튜토리얼 후반 목표 수행과 한국어 중간 안내·문장 검수, 신규3개 언어 문장 교정(3.9절)은 사용자 직접 확인으로 유지한다.
3. **물리 환경 대기 — M5(3.2절).** 실제 모니터의 기본 모드 표시·향상 잠금, 모니터 이동/OS 배율, 와이드 전투 육안·청취. headless·원격 결과로 대신하지 않는다.
4. **모딩 공통 적합성(3.7절14차).** DN MOD-2~4 결과가 나오면 같은 입력으로 대조한다.
5. **자료 대기 — 원본 알려진 버그14건(3.7절10차).** 새 재현 자료/제보가 있을 때 단위로 연다(멀티·Edit 관련분은 elecpj EL-10).

**완료 범위:** Tutorial1~6 자동 검사 허용 범위(E1346), 캠페인16개 브리핑/시작/대기(E1365), CP 변경16행 판정(E1348), 튜토리얼 조건 안내(E1389), 자동 허용 승리(1-1·1-2·1-5·스커미시: E1394·E1369·E1371·E1439), 스커미시 나머지(E1418·E1436·E1437), WB 모딩(E1483), 출력 프레임(E1503), 6개 언어(E1504), 사제 훈련 완료 기록(E1505), elecpj EL-0~EL-5b(E1506~E1520)·EL-5c1·c2·EL-11a·b1·b2·e·EL-8a·b1·b2a~b2d4·c1(E1521~E1540)·EL-8b2·c(E1542~E1602)·EL-EDLOAD·EL-8b3b1·b4b·b4c·d·e(E1604~E1625)·EL-8b3a2c1·d·e(E1626~E1631)·EL-9a(E1632~E1692)·EL-9b(E1693~E1716)·EL-8f(E1717)·EL-5a1a(E1718)·EL-9c1·c2·c3a1(E1719~E1721), 한국어 메인 메뉴 폭(E1518), 메인 메뉴 타이틀 높이 확대(E1541)·RGB 업스케일(E1603), 아크 스파이어0×0 예외(E1611). 조사 자료·오라클은 Git 제외 `extracted/`·`webpj/extracted/`에 그대로 두며 지우거나 커밋하지 않는다(2026-12-03 정리 직후 옛 위치에서 복사해 작업 트리에 다시 있음).
- **미션 식별.** 공통 fixture의 `thewarbegins.fort`는 캠페인 1-1이고, 실제 `tutorial1`이 선택하는 Fort는 `BridgeTheGap`이다(E753). [미션명 정정](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

단위별 완료 문장과 근거 표는 보관본에 있다: E951~E1380은 [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) 0.1절, E1382~E1504의 주제별 표(13행)는 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 0.1절, E1506~E1520의 단위별 완료 문단은 [E1520 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520) 0.1·7.4절, E1521~E1541의 단위별 완료 줄과 7.4 세부 체크는 [E1541 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1541) 0.1·7.4절, E1542~E1602의 단위별 완료 줄과 7.4 EL-8 선행 완료 문장은 [E1602 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602) 0.1·7.4절, E1603~E1662의 단위별 완료 문단·재개/중지 기록과 7.4 끝난 세부 체크 문장은 [E1662 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261203-through-wb04-e1662) 0.1·7.4절, E1663~E1704의 단위별 마감 문장과 7.4 EL-9a·b 끝난 세부 체크는 [E1704 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704) 0.1·7.4절, E1705~E1721의 단위별 마감 문장·E1542~E1602 단위별 완료 줄과 7.4의 끝난 EL-9b5d3·b6·b7·EL-9c1·c2·c3a1·EL-8f·EL-5a1a 세부 체크는 [E1721 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) 0.1·7.4절. 완료된 구현을 다시 만들지 않는다. 주제와 단위만 남긴다.

- HUD 생성·State 수명 E1382~E1385 · 튜토리얼 조건 안내 E1386~E1389 · CP 변경 반영 E1390~E1393·E1490~E1492·E1503·E1504·E1505
- 배포·브라우저·Linux E1395·E1397·E1402·E1446·E1468·E1484 · ESLint·빌드 관문 E1400·E1406
- 캠페인 실제 아군 AI E1394~E1427 · 1-3·1-4 조건 관찰 E1494~E1502 · 월드 수명·메모리 E1404~E1435
- 스커미시·간헐천·Outpost E1418~E1448 · Native GameAux·Form 경계 E1440~E1457 · 표시 성능·고DPI E1403~E1462
- 언어 E1410·E1412·E1430·E1485·E1504 · 잔여 재판정 E1455·E1465~E1467 · 모딩 API E1470~E1484
- 사용자 추가 요구 E1486~E1489 · 출력 프레임 E1503 · 사제 훈련 완료 기록 E1505 · elecpj 계획·구조 E1506(EL-0)
- elecpj EL-1 실행 셸 E1507 · EL-2a~c 플랫폼 선언·저장 어댑터·호스트 경계 E1508~E1510 · CPP 변경 판정 E1511 · EL-3a~d 사용자 루트·native 설정·Reset All 종료·색표 캐시 E1512~E1514·E1516 · EL-7 대안 확정 E1515 · EL-4 로그 E1517 · 한국어 메인 메뉴 폭 E1518 · EL-5a·b 종료·즉시 해상도 E1519~E1520
- elecpj 전체화면 E1521~E1522(EL-5c1·c2) · 패키징·favicon/창 아이콘·Windows x64/ARM64 ZIP E1523~E1525(EL-11a·e·b1·b2)
- elecpj Edit 목록 E1526~E1530(EL-8a1~a3b) · 편집 부모·파일/등록 장치 E1531~E1540(EL-8b1·b2a~b2d4·c1, 근거는 7.4절 링크)
- 네 판본 메인 메뉴 타이틀 높이 확대·웹 시작 배경 E1541(CP1435·DN1.415와 함께, [근거](docs/main-menu-full-height-20261201.md)) · RGB1278×960 업스케일/시작 클릭 검증 E1603([근거](docs/webpj-title-upscale-1603-20261202.md))
- 편집 Session·저장·제품 진입 E1542~E1602 — Session 접합(EL-8b2d5) E1542~E1560([checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md)) · 편집 State·저장 상태·파일 IPC E1561~E1566 · 전송·수신·준비 대여 E1567~E1579 · 실제 앱·제품 진입 E1580~E1588([제품 State](docs/elecpj-editor-native-state-20261202.md) · [신규](docs/elecpj-editor-new-name-product-20261202.md)) · 저장·복귀·시작 질문 E1589~E1596([복귀](docs/elecpj-editor-main-menu-exit-20261202.md) · [시작 질문](docs/elecpj-startup-question-product-20261202.md)) · 편집 조작·cpppj 교차 E1597~E1602([교차](docs/elecpj-fort-cpp-cross-20261202.md)). 단위별 줄은 [E1721 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) 0.1.
- webpj: 과거 메뉴 오라클 표시 조건 E1544([근거](docs/webpj-historical-menu-oracle-20261202.md)) · 사용자 캠페인2-4·2-5·3-1 직접 완주 기록 E1550(2026-12-02, 코드/회귀 주기 변경 없음, [근거](docs/webpj-manual-play-results-20261201.md))
- webpj 공유: 메뉴 작업용 로딩창 진입점 E1604(EL-EDLOAD-0, [근거](docs/webpj-menu-loading-entry-1604-20261202.md)) · 아크 스파이어0×0 예외 E1611(별도 제보, CP1444와 함께, [근거](docs/arc-spire-zero-footprint-20261202.md))
- 첫 Edit 이관 계측·로딩창 E1605·E1606(EL-EDLOAD-1·2) · 편집 객체 E1607~E1609 — 다리 외 TYPE 메뉴 E1607 · 공유 취득 부모 E1608 · F8 취득/이동 E1609
- 섬·지형 편집 E1610·E1612~E1618 — 배치·입력 부모 E1610 · 그림·Session E1612 · 드래그 부모 E1613 · 배치 판정 E1614 · 제품 창 E1615 · 드롭 E1616 · 추가 섬 저장/교차 E1617 · 지형 삭제·원본 범위 확정 E1618
- Test Battle·시나리오 E1619~E1625 — 진입 E1619 · 편집 복귀 E1620 · 모델 E1621 · 컨트롤러 E1622 · 입력 모달 E1623 · 앱 패널/저장 재열기 E1624 · Test Battle 반영 E1625
- 특별 복귀 E1626~E1631 — 결과 음악/잠금 E1626 · 비편집 Fort 준비 E1627 · 이어 설치/Player E1628 · Guide 요청 작성기 E1629 · Guide 소유권/State7 E1630 · 제목42 E1631
- 로컬 서버 Root E1632~E1692 — 시계·설정·반복·로그 E1632~E1635 · 연결 번호/주소/TCP/UDP·Select/Pump E1636~E1640 · 패킷 관찰/기록·Transceiver·등록 E1641~E1649 · 참가자 초기화/CCh 바이트/라우팅/안내/로그인 요청/서버 목록 E1650~E1656 · RootDirectory E1657 · CCh 상태/저장소/실행 부모/wire/참가자 E1658~E1662 · CCh 본문(주기·제어·이동·종료·준비·전투 시작·로그인·관리자·채팅) E1663~E1671 · 관리 파일/명령 페이지/길드 E1672~E1679 · 관리자 페이지/전체87h/고정 함수 표 E1680~E1682 · 원격 명령 E1683~E1685 · Root 인사/LAN·진단 E1686·E1687 · Lifecycle/OS 장치/Server owner/worker/앱 진입·배포 E1688~E1692
- LAN 클라이언트 전송 E1693~E1704 — TCP 부분 frame E1693 · MessagePort 세션 E1694 · renderer IO E1695 · 앱 포트 인계 E1696 · Client TCP owner E1697 · 실행 장부 E1698 · 지연 FIFO E1699 · MOD 구성 E1700 · 입장 codec E1701 · 입장 정책 E1702 · hostname E1703 · bind/backlog E1704
- LAN 클라이언트 UDP·인계·Root 접속·자연 Client E1705~E1716 — host UDP 세션 E1705 · 데이터그램 어댑터 E1706 · 현재12 UDP owner E1707 · 앱 UDP 탐색 E1708 · MissionNetwork 참조 E1709 · 복합 조정자 E1710 · Root 주소/응답 E1711 · 서버 목록 저장 E1712 · Runtime Root 접속 E1713 · Client 연결 owner E1714 · 패킷 기록 E1715 · 자연 Client 생성/반납 E1716
- 편집 Client 수명 E1717(EL-8f) · 종료 진단 기준선 E1718(EL-5a1a) · LAN 검색/66h 수신 E1719 · 내부 서버 시작 E1720 · 발견36/로컬38 접속·UDP 공유 E1721(EL-9c1·c2·c3a1)
- 재개 E1722~E1755 — 독립 문서 E1722 · 검색34/35/Client 장치 E1723~E1725 · Root 창/내장 IPC/공통 존재 경로 E1726~E1729 · 비동기 공통 상태 확정 E1730 · CP1447 변경3행 판정/공유 삭제 진단·기존 메타 삭제 경로 E1731([근거](docs/webpj-cpp1447-audit-1731-20261205.md)) · 같은 캡처의 비동기 프레임 재개/정기 회귀 E1732([근거](docs/elecpj-async-frame-boundary-1732-20261205.md)) · 자연 Client 상태/비동기 수신·프레임/종료 E1733([근거](docs/elecpj-native-frame-receive-1733-20261205.md)) · 메타 연결20~27/Challenge1Ch·1Dh E1734([근거](docs/elecpj-meta-login-1734-20261205.md)) · 실제 메뉴3/4·Guide7·버전12 인계 E1735([근거](docs/elecpj-meta-state-handoff-1735-20261205.md)) · CS 초기화/장기 물리 E1736([근거](docs/elecpj-client-cs-1736-20261205.md)) · CS 스칼라/조회 E1737([근거](docs/elecpj-cs-queries-1737-20261205.md)) · CS 가변 배열 E1738([근거](docs/elecpj-cs-arrays-1738-20261205.md)) · CS 이미지 E1739([근거](docs/elecpj-cs-images-1739-20261205.md)) · FortDescend E1740([근거](docs/elecpj-native-fort-preparation-1740-20261205.md)) · LAN 옵션 창 E1741([근거](docs/elecpj-multiplayer-options-1741-20261205.md)) · NoWorld 저장 가상 조회 E1742([근거](docs/elecpj-native-fort-save-virtual-1742-20261205.md)) · NoWorld 현재 stream/State E1743([근거](docs/elecpj-native-fort-state-stream-1743-20261205.md)) · NoWorld cursor/정기 전체 E1744([근거](docs/elecpj-native-fort-cursors-1744-20261205.md)) · NoWorld TypeNames E1745([근거](docs/elecpj-native-fort-type-names-1745-20261205.md)) · NoWorld 현재 Deck 메모리/갱신 E1746([근거](docs/elecpj-native-fort-deck-1746-20261205.md)) · NoWorld Deck 저장 E1747([근거](docs/elecpj-native-fort-deck-writer-1747-20261205.md)) · NoWorld 기술/내용물 E1748([근거](docs/elecpj-native-fort-contents-1748-20261205.md)) · NoWorld 현재 Core E1749([근거](docs/elecpj-native-fort-core-refresh-1749-20261205.md)) · NoWorld CoreData/seed/SP E1750([근거](docs/elecpj-native-fort-core-data-1750-20261205.md)) · NoWorld 객체/지형 E1751([근거](docs/elecpj-native-fort-objects-1751-20261205.md)) · NoWorld Money/Mission/Badges E1752([근거](docs/elecpj-native-fort-tail-1752-20261205.md)) · NoWorld State/파일 통지 E1753([근거](docs/elecpj-native-fort-notify-1753-20261205.md)) · 전체 NoWorld Native 저장 E1754([근거](docs/elecpj-native-fort-snapshot-1754-20261205.md)) · Native 현재 이름 장치 E1755([근거](docs/elecpj-native-fort-current-name-1755-20261205.md)) · 일반 Fort 선택/State6·이름/서버 입력 E1756([근거](docs/elecpj-multiplayer-fort-state-1756-20261205.md)) · Connect0 예약/마지막 Fort E1757([근거](docs/elecpj-multiplayer-connect-1757-20261205.md)) · LAN 제어 wire/광고 경로 E1758([근거](docs/elecpj-lan-lobby-wire-1758-20261205.md)) · 실제 TCP/MOD 대기실 E1759([근거](docs/elecpj-lan-battle-lobby-1759-20261205.md))
- 전체 회귀 E1397~E1504(이력은 위 보관본 표의 ‘전체 회귀’ 행)·E1508·E1510·E1512·E1514·E1518·E1520·E1522·E1526·E1528·E1530·E1534·E1536·E1538·E1544·E1552·E1556·E1565·E1576·E1580·E1585·E1588·E1592·E1596·E1600·E1604·E1608·E1612·E1616·E1620·E1624·E1628·E1632·E1636·E1640·E1644·E1648·E1656·E1664·E1668·E1672·E1676·E1680·E1684·E1688·E1692·E1696·E1700·E1704·E1708·E1712·E1716·E1720(0.1 전체 회귀)

### 0.2 webpj 단계 진행판

`n/m`은 상위 체크 수이며 보관한 완료 항목을 포함한다. 남은 단위·줄 수는 `PORT_MAP.tsv`의 partial·todo 기준이며 2026-12-04 2차 정리 재집계(`node webpj/tools/port-map.mjs`)도 **partial 0·todo 0, 0단위 / 0줄**이다. 이 수치는 고정한 이식 대상(기준선 `225553df`)의 집계다. 기준선 뒤 cpppj 변경은 3.6절에서 판정하며 **E1511에서20행·제외13행, E1541에서 CP1435 3행, E1603에서 CP1443 5행, E1611에서 CP1444 1행을 판정해 당시 판정 필요0행이었다.** E1731에서 CP1447의3행 판정을 마쳐 현재 판정 필요0행이다(3.6절). 튜토리얼 안내 WB-TUT-1~4·출력 프레임 WB-FR-1~3·모딩은 이식 대상 밖 추가 기능이다. elecpj 진행판은 [7.3절](#elecpj-board)에 따로 둔다.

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
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·11·12·15차와 13차6개 언어 구현·자동 검증 끝, 8·9차 웹 제외 → elecpj) | 0 / 0 | 4차 와이드 종합(=M5-c)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인·14차 DN 적합성 대조 |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

기준선 `225553df`의 이식 대상 1,007단위는 **port 이상 1,007(100%; `port` 275·`session` 732)·partial 0·todo 0**이다(2026-12-04 재집계). 제외 153단위(멀티 73·Edit 42·호스트 37·구판 1)를 합하면 대응표 1,160행이다. **제외 153단위는 cpppj 로컬 서버 57단위·LAN 분기 분할 단위 1개(`UberReconnect.inc`)와 함께 elecpj 대응표 211행으로 넘어갔다**(7.2절). `session`은 Tutorial1 4:3 130프레임 V8 함수 커버리지에서 행의 웹 모듈이 모두 실행됐을 때만 올리는 보수적 판정이고(E1283, [근거](docs/webpj-port-map-session-20261123.md)), 오라클 대조를 뜻하는 `oracle`은 0이다. 재판정 내역은 대응표 메모와 [E1166](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166)·[E1237](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1237)·[E1288](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288) 보관본에 있다.

| 범위 | port / 대상 | partial | todo |
| --- | --- | --- | --- |
| `o/` 월드·규칙 | 573 / 573 | 0 | 0 |
| `client/` 세션·UI·표시 | 433 / 433 | 0 | 0 |
| `zacket/` 내부 미션 전송 | 1 / 1 | 0 | 0 |

### 0.4 기준선과 자료

- **이식 기준선**은 cpppj 제품1313(11.01) `225553df`다. 이후 변경은3.6절에서 판정한다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은E1488에서 추가했다. 별도 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외; 옛 위치 복원 뒤2026-12-04 E1663에서 해시와 고정 시각 검사를 확인했다).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,340항목을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다.
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다.
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). E1757~E1759는1,032 전체로 검증했고 다음 Electron 전체는 E1762다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
6. `webpj/www` 소스를 바꾼 단위는 `npm --prefix webpj run lint`를 통과시킨 뒤 `npm --prefix webpj run build`로 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage한다(번들 Git 추적, `tests/bundle-fresh.test.mjs`). 공유 소스를 바꿨다면 `npm --prefix elecpj run build`도 성공해야 한다(elecpj 번들은 Git 제외). 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 실제 Chrome 탭의 원본 아이콘을 시각 확인했고 웹/공통 ICO 바이트 동일과 원본 PE 동일성(E894)을 유지한다. [웹 근거](docs/webpj-favicon-20261119.md). elecpj도 원본 ICO를 favicon·Windows 창에 연결했고 실제 응답 바이트·창16/32픽셀 차이0·제목 표시줄을 확인했다([EL-11e](docs/elecpj-icons-20261201.md)). 실행 파일 PE 아이콘은E1523 EL-11a다.

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다(E896, [구현·검증](docs/webpj-korean-galmuri11-20261117.md)). 12px 설계 격자, 숫자·영문·공백은 원본 비트맵 글리프, 한글 기준선 `max(원본, 배율×11)`, 굵은 글꼴에 없는 8,271자는 일반 갈무리11 대체, 게임 안 글자는 브라우저 글꼴 설정과 무관한 고정 크기다(E1244·E1254·E1259~E1261·E1288, [12px 격자](docs/webpj-korean-glyph-grid-20261123.md)). 전역 번역 누락 재점검은 E1485에서 했다(사람 문장 검수 완료를 뜻하지 않음, [근거](docs/webpj-global-korean-audit-20261128.md)).

- **사용자 결정:** 굵기는 보통체 유지(2026-11-23), 고해상도 글자 층 미도입(2026-11-24). cpppj와 다르게 둔 점은 근거 문서에 있다. elecpj는 같은 코드·같은 글꼴 파일을 쓰되 글꼴을 배포판 `fonts` 폴더에서 읽으며, 일본어도 웹의 Google Fonts 대신 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf`를 쓴다(E1508, AGENTS elecpj 항목과 `309ffd034` 공통 글꼴 줄, 7.5절 D-EL-4).

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**완료(WB-TUT-1~4, E1386~E1389).** 공식 Tutorial1~6/40단계의 다음 조건을 우측 하단에 표시하며 진행/승패를 바꾸지 않는다. 39키는 6개 언어 모두에 있다. 후반 목표 수행은 사용자 확인으로 남긴다. [공통 계약](docs/tutorial-objectives-porting-20261127.md) · [검증](docs/webpj-tutorial-objective-verification-20261127.md)

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**완료(E1503).** 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 바꿨다. 기본이 유일한 유효 모드이며 원본10.78 내부75 기준 일정을 유지하고, 향상은 잠금 문구와 비활성 행으로 표시한다(설정·백업·직접 Tell 우회 차단). 물리 주사율별 결과는 M5-a다. [공통 계약](LEFT_JOBS.md#output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md)

## 1. 범위와 유지되는 결정

- **범위.** webpj는 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, Edit·커스텀 맵·User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외하며, 그중 AGENTS가 정한 것은 elecpj가 맡는다(7절). 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다(EL-2c 확장 지점도 미등록이면 같은 오류라 웹 동작은 그대로). 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(번들 Git 추적, `www` 폴더를 그대로 배포). 번들 없는 디버그 페이지는 `www/debug.html`이다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다. **`webpj/www`는 elecpj를 import하지 않는다**(`webpj/tests/elecpj-separation.test.mjs`).
- **시간·입력·수명.** 시작 입력에서 오디오를 활성화한다. 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락은 영어로 대체하고(6개 언어) 미션 문구는 cpppj 확정본을 기본으로 삼는다.
- **외부 링크.** Tell/도움말의 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다(elecpj는 같은 세 프로토콜만 OS 기본 프로그램으로 연다). [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1과 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 캠페인3-2~3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 재개 goal에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다(elecpj 포함).

## 2. 완료 범위 요약

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c | 시작·메뉴·설정/진행·도움말·언어/제품 표기, 자산/TAFF/Fort 조회, SID·난수·Kernel·Form/Process 공통층. [기반과 단위 링크](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E1~E328 | 월드 규칙 부품, 자료·타입 표, Fort·지형·섬과 단독 미션 전송 앞단. [순서 3 및 4-A~4-C](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E329~E632 | 이동·비행·전투·의식 선행 부품, 렌더러·Gump·카메라/HUD, 제품 1313으로 재기준선, typed Session 생성자. [선행 부품과 재기준선](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E633~E801 | typed `Load()`·Login/Ready·Start, 출하 스크립트 32종의 Fort 로그인, 사제·골렘·벌룬 이동과 워크샾 완공, Session 카메라·입자·튜토리얼 게이트, World 입력. [typed Load](docs/webpj-session-load-20261118.md) · [Start](docs/webpj-session-mission-start-20261118.md) |
| E802~E950 | 입력 클릭·GameWorld 프레임·운반 유닛 도착·워크샾 완공, Session 덤프와 오라클 시나리오, 앱 Guide·State7·Gump 루트·팔레트·입력 큐·TextEntry/IME·갈무리11, Reset All, 하위 경로 배포. [E1081 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261120-through-wb04-e1081) |
| E951~E1339 | 미션 앱 프레임·브라우저 입력/카메라, 31개 미션·데모·스커미시, 생산·건설·객체/게임 메뉴·승패 흐름·도움말, 한국어, HUD 도킹·채팅 창, partial 34→0행(E1328), 고정 시각 L2·Tutorial1~3 L3, webpack 번들. [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) |
| E1340~E1505 | Tutorial5·6 허용 구간과 캠페인 16개 L3, WebMCP(E1372), 전투 7화면 0픽셀(E1385), 튜토리얼 조건 안내, 실제 아군 AI 승리, 메모리·SID·그래프 회복, 성능·고DPI, 6개 언어, Outpost, 모딩 API, 사용자 요구, 출력 프레임, 사제 훈련 완료 기록. [0.1 완료 이력 요약](#e951-e1081) |
| E1506~E1541 | elecpj EL-0~EL-5c2(계획·실행 셸·확장 지점·파일 저장·로그·종료·해상도·전체화면), EL-11a·b1·b2·e(패키징·아이콘·Windows ZIP), EL-8a·b1·b2a~b2d4·c1(Edit 목록과 편집 부모·장치), CPP 변경 판정(E1511), 한국어 메인 메뉴 폭(E1518), 메뉴 타이틀 높이 확대(E1541). [계획](docs/elecpj-plan-20261201.md) · [진행판](#elecpj-board) |
| E1542~E1602 | elecpj EL-8b2 편집 Session 접합·EL-8c 저장과 cpppj 양방향 교차 열기, 제품 기존/신규 진입·Save as·메인 메뉴 복귀·시작 질문 No·다리 품질/선택/owner/Destroy, 웹 과거 메뉴 오라클 조건(E1544)·사용자 완주 기록(E1550). [0.1 완료 이력 요약](#e951-e1081) |
| E1603~E1704 | webpj 타이틀 RGB 업스케일(E1603)·아크 스파이어0×0(E1611), elecpj 첫 Edit 로딩창(E1604~E1606)·편집 객체/섬/지형·Test Battle·시나리오·특별 복귀(E1607~E1631), 로컬 서버 EL-9a(E1632~E1692), LAN 클라이언트 전송 EL-9b1~b5d2(E1693~E1704). [0.1 완료 이력 요약](#e951-e1081) |
| E1705~E1721 | elecpj EL-9b 마감(UDP 세션/owner·앱 탐색·MissionNetwork/복합 조정자 인계·Root 접속·서버 목록·Client 연결 owner/패킷 기록·자연 Client, E1705~E1716), 편집 Client 수명 EL-8f(E1717)·종료 진단 EL-5a1a(E1718), LAN 검색·내부 서버 시작·발견/로컬 접속 EL-9c1·c2·c3a1(E1719~E1721). [0.1 완료 이력 요약](#e951-e1081) |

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

- [ ] **M4** — 일반 31 + 데모 3경로의 진입·진행·저장과 한국어 미션 문구를 확인한다. 자연 완주는 1절의 사용자 확인 범위다.
  - 완료: 31개 미션 연속 시작(E1121·E1157), 장시간 진행과 서비스 연결(E1122~E1124·E1158), 데모 진행·재시작(E1125), 시계 정지 누수(E1132~E1133), 몽키 시험(E1128·E1134·E1165), 승패 뒤 흐름과 진행 저장·다음 미션 해제(E1152·E1161), 한국어31미션 첫 안내 줄폭(E1430). [모든 미션 시작](docs/webpj-all-missions-start-20261120.md) · [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md)
  - [ ] 자연 승패 진행 저장·자연 완주
    - [x] 자동 승리·저장 — 1-1·1-2·1-5(E1394·E1369·E1371), 스커미시(E1439).
    - [x] 사용자 실제 완주 — 캠페인1-1~1-6(2026-11-29), 1-3~1-6·2-1~2-3(2026-12-01), **2-4·2-5·3-1(2026-12-02 사용자 보고, E1550)**. 이번 추가 보고에는 재실행 후 저장·오라클 대조 결과가 없다. 1-3/1-4 자동 미승리 관측은 보존한다. [보고](docs/webpj-manual-play-results-20261201.md) · [자동 관찰](docs/webpj-supported-autoplay-pause-20261129.md)
    - [ ] 튜토리얼 후반 — Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후의 공격·포획·희생·승리. 완료 기준: 세 미션의 완료 창·다음 미션 해제 기록.
    - [ ] 캠페인3-2~3-5 — 완료 기준: 남은 미션별 승패·저장·다음 미션 해제 기록.
    - [ ] 사제 훈련(Priest Training) — 완료 기준: 9개 미션의 진행·완료 기록.
      - [x] ‘비밀’을 뺀 8개 스테이지 자연 완주(2026-12-01 사용자 보고).
      - [x] 1·2단계 성공 기록 보완(E1505) — 첫 단계 일반 포획 분기의 기록 누락을 재현해 공식 완료 키를 명시했고, 두 번째 단계는 기존 대본 기록이 정상임을 확인했다. 영어/한국어 실제 판정·Tell·목록 재진입·새로고침 Chromium5/5. [근거](docs/webpj-priest-training-progress-20261201.md)
      - [ ] 마지막 ‘비밀’ 스테이지 — 완료 기준: 자연 완주·완료 기록 확인.
  - [ ] 한국어 전체 확인 — 사람 검수(3.7절 6차)와 미션 본문 줄 나눔. 완료 기준: 사용자 검수 결과가 기록되고 지적 사항이 반영된다.
    - [ ] 중간 안내 실제 화면 — 완료 기준: 안내별 화면 확인 기록.
    - [ ] 문장·용어 사람 검수 — 완료 기준: 지적 목록과 반영 단위가 기록된다(자동 점검 E1430·E1462·E1485는 완료).

### 3.2 실행 순서와 남은 마일스톤

M1 → 4-D L2 → M2 → M3 → M4 → M5 순으로 진행했다. 9단계(M5)는 원본 시계를 유지하며 [기본 출력·향상 잠금](#web-output-frame-quality), 성능·메모리, 브라우저/GUI Linux와 정적 배포를 검증한다. 숫자 60/120 선택 검증은 2026-11-29 사용자 결정으로 대체했다.

**M5 완료(자동 검증 범위):** 네 브라우저 하위 경로 배포·새로고침·캐시(E945·E1395·E1394), Linux GUI 세 화면비·저장·모드(E1397·E1402·E1468·E1484), 시계·메모리(E1403·E1404·E1435), 와이드 승리·화면비 복귀·성능 52.6~54.9FPS·고DPI·1280 논리 상한(E1443·E1449~E1462·E1488). 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.2절.

**M5 남음(물리 환경·사람 확인):**
- [ ] M5-a 물리 주사율별 기본 표시 — 실제 60/120Hz 등 모니터에서 기본 모드의 표시·게임/음향 속도를 측정하고 향상이 잠겨 있는지 확인한다. 완료 기준: 물리 표시 환경의 측정 기록(원격 32Hz·headless·Xvfb 결과로 대체하지 않음, E1460).
- [ ] M5-b 물리 모니터 이동·OS 배율 변경 — 완료 기준: 사용자 확인 기록(E1461·E1462는 브라우저 배율 변경까지).
- [ ] M5-c 와이드 전투 종합 확인 — 완료 기준: 아래 둘의 사용자 확인 기록.
  - [ ] M5-c1 와이드 전투 육안 — 모든 교전의 16:9 표시.
  - [ ] M5-c2 효과음·음악·위치음향 청취.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남긴다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs` 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 웹은 고정 시각 모드(`?fixed=25`, `stepFixedFrames`)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`, L3는 `e2e/l3-*.spec.js`와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다.

과거 M1 원래크기 비교에는 `screen-compare.mjs --historical-title-size`를 명시한다(E1544). 기본 headless/제품은 E1541 높이 확대를 유지하며 과거 그림의 일치를 현행 확대 메뉴 전체 동일성으로 세지 않는다. [사용법·검증](docs/webpj-historical-menu-oracle-20261202.md)

### 3.4 cpppj 현황과 기준선 관계

최신 cpppj는 제품1447·배포 ZIP1431(제품1428, 이후 수정 미포함)이며 웹 비교 기준선은 제품1313(`225553df`)이다. 전역 기준선/오라클은 올리지 않고 행별 base로 판정한다(3.6절). 단위별 반영 문단 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.4절에 있다. [공통 인계](LEFT_JOBS.md)

- **1436~1444(2026-12-02):** 1436·1437은 문서 정리, 1438~1440은 최초 Edit 이관 로딩창·4파일마다 진행률(CP-EDLOAD-1~3; 웹은 Edit 제외라 ①, `UberGump` 웹① base `d46d19343`, Electron은 E1604~E1606에서 ②), 1441~1443은 메뉴 타이틀 RGB1278×960 업스케일(E1603에서 표시5행②), 1444는 아크 스파이어0×0 Dude 빔 예외 수정(E1611에서 웹②, elecpj는 공유 코어, DN 미반영 — DN 인계에 등록)이다.
- **1434~1435(2026-12-01):** 1434는 문서 정리, 1435는 메인 메뉴 타이틀 화면 높이 확대(`GifImage`·`RawBackgroundGifControls`·`UberGump`)로 E1541에서 웹 재반영했다(②, base `44e79e4dc`).
- **1433(2026-12-01):** 사제 훈련 성공 안내의 공식 완료 키를 E1505에서 이식(`Mission.cpp` base `66cfb05a`).
- **1395~1431:** CP-MOD-1~5(1396~1429, LAN 구성/입장/복구 1411~1428 포함)·DN 모딩 계획1430·MOD 제작 안내1431. `cpppj/src` 변경 중 대응표20행·제외13행은 E1511에서 판정했다. **LAN 변경은 elecpj EL-9의 입력이다.**
- **1382~1394:** 사용자 요구(E1486~E1488)·생산 격자(E1491~E1492)·스커미시 아이콘(E1489)·출력 프레임(E1503)·6개 언어(E1504) 반영. 1389 FSR 자동 전환은 웹 제외이며 elecpj EL-6에서 같은 규칙을 쓴다.
- **1314~1372:** 반영·판정 끝. 1315의 한국어 `Type` 번역 교정본은 8단계 공식 한국어 자료에 적용하고, 시험만 바뀐 항목(1316~1319·1321·1324)은 해당 시험을 옮길 때 현행 기대값을 확인한다.

### 3.5 사용자 확인과 결정 대기

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4 ‘한국어 전체 확인’, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-a~c(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] 도움말·안내 마나 아이콘(E1336) 육안 대조 — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다.
- [ ] 시작 화면 안정화(E1300·E1308)의 배포본 처음 방문 — 완료 기준: 배포 주소 첫 방문의 확인 기록이 있다.

**유지되는 사용자 결정(끝남).** 2026-11-24 채팅 로그 앱 수명 유지·DestroyPatch 진단 표시 후 계속·16:10 1280×800·고해상도 글자 층 미도입과 보통체 유지, 2026-11-25 사제 포획/희생 L3 대조 건너뜀(사용자 확인), 2026-11-26 일반 프레임 예외는 기록 후 다음 프레임 진행(E1338)·검사 helper의 실제 Session AI 활성화(E1349), 2026-11-29 출력 프레임 기본/향상 잠금·6개 언어·1-3/1-4 자동 테스트 건너뜀·cpppj 모딩 적용, **2026-12-01 elecpj 신설(webpj 소스 공유, 7절)·WebMCP 미지원 시 electron-mcp-server(E1515)·해상도 재실행 없이 즉시 적용(E1520)·네 판본 메인 메뉴 타이틀 화면 높이 확대와 웹 시작 화면 같은 배경(E1541)**. 결정 문장 원문은 [E1339 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261126-through-wb04-e1339)·[E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.5절에 있다.

**결정 완료 — webpj 글꼴 문구는 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 공통 글꼴 줄이 ‘webpj, elecpj는 woff2 파일이 없는 글꼴은 Google Fonts CDN’에서 ‘webpj는 Google Fonts CDN을 대신 이용, elecpj는 fonts의 웹폰트’로 바뀌었다. 현재 webpj는 갈무리11 woff2(일반·굵은)를 공개 데이터 `www/data/fonts`에서 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 2026-12-02 사용자 결정으로 이 현행(갈무리11 woff2 직접 제공·일본어 CDN)을 유지하며 변경 단위를 열지 않는다.

<a id="cpp-delta"></a>

**CP1444 공유 수정(E1611 완료):** `RawSquidNeighbors.cpp`의 TYPE70 정상0×0 중심 허용을 웹②(재반영: `webpj/www/core/raw-squid-neighbors.js`·`tests/squid-neighbors.test.mjs`·`e2e/arc-spire-zero-footprint.spec.js`)로 반영했고, elecpj는 같은 공유 코어를 쓰므로 함께 반영됐다(elecpj 대응표에는 이 행이 없다). 웹 대응표 base는 대표 CPP 커밋 `7f35da31d`와 같다(2026-12-03 정리 port-map 재실행 확인). DN 미반영, DN 인계에 등록. [재현·전후 검사](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9f, Edit은 EL-8)의 단위 문서에 적는다.
- **현재 재검사(E1731, 2026-12-05):** 대응표1,160행/오류0·port275/session732·partial/todo0은 유지하며 판정 필요0행이다. CP1447 `798369eb4` 변경3행 판정: `ClientCampaignTransport` 웹①·EL②(E1713 strict compact 보정 선반영, 실제0Fh/지연 재검증), `RawCampaignLifetimeBindings` 웹①·EL②(E1215 commonOnly의 같은 VT50c9f0 공통 삭제 경로, 세 TYPE/SID 실제 반납 검증), `RawCampaignSession` 웹②·EL②(현재 effect/sid/type 상세 진단을 공유 Runtime/World에 반영). 세 행 base를 CP1447로 올렸다. 제외4행은① 자동 기록이며 실제 메타 장면/종료0은 EL-9d/g에 남는다. [E1731](docs/webpj-cpp1447-audit-1731-20261205.md)
- **이전 재집계(2026-12-04 2차 정리, `node webpj/tools/port-map.mjs`):** 대응표1,160행/오류0·port275/session732·partial/todo0, 당시 판정 필요0행이었다. ‘cpppj 변경’ 2행(`EditorMapCatalogFiles.cpp`·`SoloMapCatalog.cpp`, CP1438·1439)은 exclude-edit의 ① 자동 기록이다. 2026-12-03 정리 뒤 CP 커밋은 없다(2026-12-04 2차 정리까지). 그 전 판정: CP1443 표시5행②(E1603, base `329d2ac69`, [근거](docs/webpj-title-upscale-1603-20261202.md))·CP1438/1439 `UberGump` 웹①(base `d46d19343`)·CP1444 `RawSquidNeighbors` 1행②(E1611, base `7f35da31d`). 고정 기준선225553df/대상1,007단위/오라클은 올리지 않았다. 기존 판정은 [근거](docs/webpj-cpp-delta-20261201.md)를 따른다.
  - **E1511 판정 완료:** 대응표20행(CP1390 표시2·모드 단일 플레이/관리5·LAN/TCP/재접속10·다리 복구 관측3)과 제외13행. 웹은 모두①이며 Electron 후속은 EL-3(모드 파일/종료)·EL-5/6(표시)·EL-8·EL-9f(LAN②)다. 행별 체크 원문은 [E1520 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520) 3.6절.
- **E1606 Electron 후속 완료:** CP1438/1439 이관·필요 판정·진행률은 EL-EDLOAD-0~2에서② 처리했다. 웹 Edit 제외①는 유지하며 대응표 메모와 Electron `EditorMapCatalogFiles`·`SoloMapCatalog` base를 갱신했다. 한국어 독립 번역표의 Loading/Please Wait 두 키도 공통 확정본과 맞췄다([근거](docs/elecpj-editor-loading-1606-20261202.md)).
- **elecpj 재대조(2026-12-04 2차 정리):** `npm --prefix elecpj run port-map`은 210행 원천 일치다(port91/adapt25/partial4/todo77/skip12/-1). 이 도구는 base 신선도를 보지 않으므로 행별 base 뒤 대표 cpp 변경을 따로 세면(base 있는 150행·고유 base99개) 1행이다: `ChallengeRuntime.cpp`(base `43488d479`) 뒤 `27e5a762c`(2026-11-07, 웹 기준선 `225553df` 이전)가 Observe를 `PacketRegistration`으로 옮긴 변경이며, 그 관찰기는 base `27e5a762c`의 `PacketObservers`·`PacketRegistration` 행(E1641·E1649)에 이식돼 있어 base 표기 차이다. 같은 이름 `.h`까지 넣으면 9행(`EditorIslandDialog`·`FortSelection`·`RawEditorPlayers`·`AddressCodec`·`ChallengeRuntime`·`Clock`·`ConnectionState`·`MainLoop`·`SharedFiles`)이 base 뒤 헤더 변경으로 잡히지만 모두 웹 기준선 이전(2026-10-25~11-08) 커밋이라 이식 때 현행 헤더를 읽은 것이며, base를 대표 cpp 기준으로 적은 표기 차이다(2026-12-04 2차 정리 확인).
- **판정 끝 이력:** CP1435 메뉴 타이틀3행 ②(E1541, base `44e79e4dc`), CP1433 1행(E1505), CP1393 언어7행(E1504), CP1390 출력 값·두 메뉴(E1503), CP1386 생산 격자(E1492), CP1384 메뉴 주석(E1490), CP1382~1384(E1486~E1488), 정리1381 당시 9행/신규10파일(E1387~E1393), LAN 16행 ①11·②5(E1348), 그 앞(E1241~E1347). 행별 판정 문장은 [2026-11-30 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4) 3.6절에 있다.
- **대응표 밖 48파일:** 모드 단일 플레이/관리 10파일은 WB 기준 구현이 같은 계약을 제공하고, **LAN 확장 14파일(`ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`)은 웹 제외·elecpj EL-9 입력**(이 중 ModLanSnapshot은 E1700에서 구성과 함께, ModLanAdmission은 E1701에서 codec을 이식), 진단 8파일은 이식 대상이 아니다. 나머지 14파일은 기존 판정(E1393 감사 JSON·E1336·E1386~E1389·E1503·E1504)을 따른다. E1603의 새2파일 `MenuTitleColor.h/.cpp`는 공유 `render/menu-title-color.js`로 반영했다. 다음 재기준선 때 등록하며 현재 이식 완료율에 혼합하지 않는다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료. 와이드 전투 종합 확인은 M5-c. [해상도](docs/resolution-policy-1280-20261128.md) |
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
  - [ ] **공통 적합성 시험** — 같은 모드 스크립트를 webpj와 dotnetpj·cpppj에서 돌려 결과를 비교한다. 완료 기준: WB 시험 통과와 DN MOD-4·CP-MOD-4 대조 결과 일치.
    - [x] WB 쪽 — 공통 입력·순수 API(E1471), Chromium/Firefox 격리 5경계(E1478), 실제 Session 사건/장벽과 고정 JS 수학 285벡터(E1480). [적합성 입력](shared/modding/v0/conformance/README.md)
    - [x] CPP–WB 대조 — CP1397·1401·1407 일치, 계약 판정을 남길 차이 없음.
    - [ ] DN 결과 수집 — DN MOD-2~4 구현으로 같은 패키지·정규화 입력의 결과를 낸다(DN 인계 담당). 완료 기준: DN 결과가 공통 형식으로 남는다.
    - [ ] DN–WB 대조 — 완료 기준: 정규화 출력·RNG·수학 비트가 일치하고, 차이가 있으면 계약 문서에 판정을 남긴다.

### 3.8 원본 관측 연결 이월

완료: 입력·장치(E1269)·렌더러·음악(E1263)·채팅 허브(E1169~E1175)·점 명령/HTML(E1192, HTML `$Input=`은 웹 범위 밖). 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336). [원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**구현·자동 검증 완료.** 영어·한국어·일본어·독일어·프랑스어·스페인어 6개 언어를 지원하며, CP1392~1394의 원천 조사·공통 확정본을 `webpj/www` 공개 자산으로 썼다. 선택·자동 감지·저장, 메뉴/Tell·도움말·미션·11.01 UI·조건 안내39키, 악센트·합자 등 원본 비트맵 글리프를 확인했다. [웹 결과](docs/webpj-six-languages-20261129.md) · [공통 원천](docs/language-expansion-20261129.md)

- [ ] **신규3개 언어 사람 확인** — 모국어 문장 교정과 중간 안내·자연 플레이 화면. 영어 대체나 CP/DN 검증으로 대신하지 않는다. 완료 기준: 언어별 검수 결과와 지적 반영 단위가 기록된다.
  - [ ] 독일어
  - [ ] 프랑스어
  - [ ] 스페인어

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

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·IPC·권한/외부 링크 정책·문자열 파일 저장·사용자 루트·options.cfg·색표 캐시·오류 로그·종료 게이트·화면/전체화면 IPC·Edit 파일 장치와 목록 IPC, Electron 프로필을 사용자 데이터 루트의 `ElectronProfile`로), `elecpj/preload`(sandbox, `window.netstormHost`의 kind·info·quit·닫기 요청과 제한된 storage·colorCache·log·display·screenMode·editorCatalog·resetAll API만 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 211행:** mp74·edit42·host37·legacy1(이식 안 함)·root57(cpppj 로컬 서버). 원천은 webpj 제외 행, webpj에서는 port지만 LAN 분기가 남은 분할 단위(`elecpj/tools/port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, 출처 태그 `[web-split]`; 2026-12-04 사용자 결정으로 `UberReconnect.inc` 추가), cpppj root다. 2026-12-05 E1759 뒤 집계 port100·adapt25·partial4·todo69·skip12·-1이다(root57은 port45·adapt12, mp는 port19·adapt3·partial2·todo50, edit는 port36·adapt3·partial2·todo1, host는 adapt7·skip12·todo18). 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다.
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 단계마다 함께 확인하고 마지막에 닫는다. 상위 체크는 **5/14**(EL-0~EL-4 완료, EL-5·EL-8·EL-9·EL-11은 세부 일부 완료, EL-12·EL-13 일부, EL-7은 대안 확정만)이다.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 기본 완료 E1519~1522, a1a 진단 기준선 E1718; a1b 종료 지연 원인·c3 물리 확인 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 미착수 |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | 미착수·대안 확정(E1515) |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(목록·로딩창·편집 Session·저장/cpppj 교차·제품 진입/복귀·객체/섬/지형 편집·Test Battle 왕복·시나리오 UI E1526~E1625, 특별 복귀 E1626~E1631, 편집 Client 수명 E1717 완료; Yes 재접속·LAN 복구 정리(EL-9e 뒤)·새 맵 조작/편집 중 건설 확인 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(로컬 서버 EL-9a E1632~E1692, Client 전송·UDP·인계·Root 접속·자연 Client EL-9b E1693~E1716 완료; LAN UI EL-9c는 검색 몸체·내부 서버 시작·발견/로컬 접속 c1·c2·c3a1 E1719~E1721 완료, c3a2~c4와 EL-9d~g 남음) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 미착수 |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525 완료, b3 ARM64 실제 실행·c·d 남음) |
| EL-12 | 보안·CSP·외부 접속 문서 | 일부(EL-0 보안 기본값, E1703 LAN 이름 조회 접속 기록) |
| EL-13 | 문서·사용법 | 일부(README·계획) |

### 7.4 단계별 체크

끝난 세부 체크의 단위별 연결·검증 문장 원문은 [E1602 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602)·[E1662 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261203-through-wb04-e1662)·[E1704 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704)·[E1721 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) 7.4절에 있다. 끝난 묶음은 단위·근거 링크만 남긴다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후 현재57)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5 해상도·전체화면·종료.** 완료 기준: 아래 셋 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트, [근거](docs/elecpj-quit-20261201.md)) · EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6a3, [근거](docs/elecpj-resolution-20261201.md)).
  - [ ] **EL-5a1 창 반납 뒤 간헐 종료 지연.** E1715 첫 개발/E1717 첫 배포의30초 초과 원인은 미확정이다(E1718~E1721 실제 창에서는 재발 없음). 기한 연장·강제 종료를 성공으로 세지 않으며 다른 채팅 프로세스를 종료하지 않는다. [근거](docs/elecpj-quit-isolation-1718-20261204.md).
    - 세부 완료: EL-5a1a 진단 도구/비교 기준선(E1718) — 자기 자식 정체성 보호·실제 OS 표시 창 확인·CDP 분리 뒤 생존 관측 장치. 제품 코드/번들 변경 없음.
    - [ ] EL-5a1b 원인 확정 — 새 지연의 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 미재현만으로 완료하지 않는다. LAN 실물 검증 마감 전에 다시 감사한다.
  - [ ] EL-5c 전체화면 — 전환·재실행 유지·전체화면 가장자리 스크롤·다중 모니터. 남은 것은 c3다(현재 DISPLAY1 하나).
    - 완료: EL-5c1 전환·저장(E1521, 두 Options·Alt+Enter·15초 복구·cpppj 호환 왕복·전체화면 재실행, [근거](docs/elecpj-fullscreen-transition-20261201.md)) · EL-5c2 전체화면 입력(E1522, 실제 Screen 비트·F12 원본 커서·레터박스 밖 모니터 끝 스크롤, [근거](docs/elecpj-fullscreen-input-20261201.md)).
    - [ ] EL-5c3 다중 모니터·재실행 — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록.
- [ ] **EL-6 업스케일링(8차).**
  - [ ] EL-6a FSR 1.0 또는 준하는 방식 — WebGL2 표시 경로, EASU/RCAS 이식(MIT) 또는 대체, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경의 선택 차단. 완료 기준: 옵션·자동 전환·미지원 처리 검사와 화면 확인.
    - [ ] EL-6a1 표시 경로 — WebGL2 출력 단계와 EASU/RCAS 셰이더(MIT, cpppj `FsrConstants`·`GpuPresenter` 대응) 또는 대체. 완료 기준: 고정 화면 입력의 업스케일 출력 검사와 꺼짐 시 기존 화면 불변.
    - [ ] EL-6a2 옵션·미지원 처리 — 두 Options 메뉴의 사용 여부(기본 꺼짐)와 cpppj 호환 `fsr1` 저장(E1520은 0 고정), WebGL2 미지원 환경의 선택 차단. 완료 기준: 옵션 왕복·미지원 대역 검사.
    - [ ] EL-6a3 업스케일 해상도 — EL-5b가 잠근 1920/2560/3840폭 12항목을 열고 선택 시 실질 1280폭 논리 화면과 업스케일 자동 켜짐. 완료 기준: 실제 창 전환·저장 재실행 확인.
  - [ ] EL-6b 안티앨리어싱(후순위) — 완료 기준: 옵션(기본 꺼짐)과 화면 확인.
- [ ] **EL-7 4차 MCP(WebMCP 우선, 미지원 시 electron-mcp-server).** 수정 AGENTS.md 29286ba26와 2026-12-01 사용자 지시(E1515)를 따른다. [대안 확정 근거](docs/elecpj-webmcp-fallback-20261201.md)
  - [ ] EL-7a 지원 판정 — Electron45의 WebMCP Document API 지원/활성 가능 여부를 실제 앱에서 확인한다. 기본 실행의 modelContext 미존재 관측과 최종 지원 판정을 구분한다.
  - [ ] EL-7b 연결 — 지원하면 웹 방식을 재사용하고, 미지원이면 [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 고정 버전의 로컬 설치/동봉으로 연결한다. Netstorm 전용 대상·로컬 통신·Node 격리·실행 중 자동 다운로드 금지를 지킨다. 대안 선택을 다시 묻지 않는다.
  - [ ] EL-7c 실제 검증/문서 — 선택한 경로로 게임 조작·화면 캡처·소리 포함 녹화와 웹 도구 계약 대응을 확인하고 실행/종료/설정 사용법을 기록한다.
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀.
  - [x] EL-8a 맵 목록·파일(E1526~1530) — 기존 폴더와 사용자 `CustomMaps` 두 경로·무제한 목록·50행 두 열/작은 화면 스크롤, 실제 영어/한국어503개 목록 확인. 세부: EL-8a1 보호 파일 장치(E1526), EL-8a2 목록 모델(EL-8a2a 목록/메타 E1527·EL-8a2b 이관 장부 E1528), EL-8a3 메뉴·스크롤(EL-8a3a 목록 IPC E1529·EL-8a3b `LoadEditable` 두 열 스크롤 E1530). [a1](docs/elecpj-editor-files-20261201.md) · [a2a](docs/elecpj-solo-map-catalog-20261201.md) · [a2b](docs/elecpj-editor-workspace-20261201.md) · [a3a](docs/elecpj-editor-catalog-ipc-20261201.md) · [a3b](docs/elecpj-editor-list-ui-20261201.md)
  - [ ] EL-8b 편집 세션 — UberEditor·RawNewFort·NewFortManagerDevices·Editor island 단위·RawIslandAdd/Placement·RawBridgeEditor. 완료 기준: 새 맵 생성과 섬·다리 배치 조작 검사.
    - 완료(원본 x86 관측 또는 cpppj 시험·PE 정적 순서와 Electron 집중 검사로 대조한 부모·장치, 실제 Session 미연결): EL-8b1 선택·신규 자료 부모(FortSelection·RawNewFort, E1531)·EL-8b2a Subscriber ID(E1532)·EL-8b2b 스트림·등록(EL-8b2b1 RawFortSubscriberLoad/Write/Change E1533·EL-8b2b2 FortSubscriberClient 저장 연결 E1536)·EL-8b2c Fort 파일 장치(E1534)·EL-8b2d1 설치 외곽(E1537)·EL-8b2d2 Player(E1538)·EL-8b2d3 WorldFinish(E1539)·EL-8b2d4 checkpoint 후처리(E1540). [b1](docs/elecpj-editor-entry-parents-20261201.md) · [b2a](docs/elecpj-subscriber-id-20261201.md) · [b2b1](docs/elecpj-fort-subscriber-streams-20261201.md) · [b2b2](docs/elecpj-fort-subscriber-client-20261201.md) · [b2c](docs/elecpj-new-fort-manager-devices-20261201.md) · [b2d1](docs/elecpj-existing-editor-install-outer-20261201.md) · [b2d2](docs/elecpj-editor-players-20261201.md) · [b2d3](docs/elecpj-editor-world-finish-20261201.md) · [b2d4](docs/elecpj-existing-editor-after-checkpoint-20261201.md)
    - [x] EL-8b2 실제 파일·등록 장치(E1531~E1588) — Subscriber ID/읽기/쓰기/변경과 NewFortManagerDevices·EditorFortFileDevices·기존 Fort 설치 부모. 완료 기준: 같은 Template/현재 파일/난수 저장소를 통한 신규/기존 맵 준비 검사.
      - 세부 완료: EL-8b2d 기존 Fort 설치(d1~d4 부모를 같은 Template/Player/Session에 연결)·EL-8b2d5 실제 저장소 접합(호출 순서 대조 E1542 · 기존 맵 E1543~E1585: 실제 외곽 Session E1560·앱/보호 IPC E1582·제품 ReadFort 실제 창 E1585 · 신규 맵 E1555·E1560·E1588). 특별 복귀 분기(비영 SavedState의 Yes 재접속·Guide 미션 요청)는 EL-8b3a2로 넘겼다. [호출 대조](docs/elecpj-editor-session-call-map-20261202.md) · [checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md) · [앱 checkpoint](docs/elecpj-netstorm-editor-install-20261202.md) · [제품 State](docs/elecpj-editor-native-state-20261202.md) · [신규](docs/elecpj-editor-new-name-product-20261202.md)
    - [ ] EL-8b3 편집 Session·상태·입력 — UberEditor·State1/4·기존/신규 편집 월드 설치·편집 모드/팔레트/입력 연결. 완료 기준: 실제 기존 맵 열기·새 맵 진입/종료와 같은 Session 확인.
      - 선행 완료(제품 진입·복귀 기반): 편집 파일 IPC E1566 · 공용 접속 기반 E1567 · EditorLocalTransport E1568 · 같은 Session 전송 E1572 · 최종 수신 등록 E1574 · Client 기본 F E1575 · 이름 창 부모/위젯 E1586·E1587 · 제품 새 이름 UI E1588 · 편집 메뉴막대 E1590(Test Battle·섬 행동은 비활성) · Native 복귀 음악 상태 E1591. 연결 문장 원문은 [E1602 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602) 7.4절.
      - [ ] EL-8b3a 진입·종료 — Edit 목록 선택·새 맵에서 UberEditor·State1/4로 들어가고 나온다(ReadFort/CreateNewMap 제품 연결). 완료 기준: 실제 창의 기존 맵 열기·새 맵 진입/종료.
        - 완료: EL-8b3a1 보통 기존/신규 맵 진입·종료(E1585·E1588·E1592) · EL-8b3a2a 고정 checkpoint 삭제(E1593) · EL-8b3a2b1 제품 DelStateFile(E1594) · EL-8b3a2b2a 질문 UI 부품(E1595) · EL-8b3a2b2b 제품 자동 표시/창 수명(E1596). [복귀](docs/elecpj-editor-main-menu-exit-20261202.md) · [삭제](docs/elecpj-saved-state-delete-20261202.md) · [입력](docs/elecpj-del-state-file-command-20261202.md) · [질문 UI](docs/elecpj-startup-text-ui-20261202.md) · [자동 표시](docs/elecpj-startup-question-product-20261202.md)
        - [ ] EL-8b3a2 선택된 특별 복귀 — 최근 유효 SavedState 질문/재접속·결과 음악/잠금·LAN 복구 거래·Tell의 다른 Fort 이어 설치/EditorPlayers·Guide 요청·실제 인트로/제목42를 연결한다. 보통 복귀에서 이 분기를 성공값으로 대체하지 않는다.
          - [ ] EL-8b3a2b 최근 저장 질문/재접속 — 실제 사용자 reader/번역/서식/창과 명령을 연결한다. Yes 재접속은 LAN 복구 부모가 필요하다.
            - [ ] EL-8b3a2b2 질문 UI/Yes 재접속 — 실제 번역/서식/동일 Html 창을 붙이고 LAN 복구 부모를 연결한다.
              - [ ] EL-8b3a2b2c Yes 재접속 — 같은 실제 LAN 복구 부모와 다음 상태/전송을 연결한다. 완료 기준: 실제 Yes 선택 뒤 복구 상태·전송 진입 검사(EL-9e 선행).
          - [ ] EL-8b3a2c 결과 음악/잠금·결과별 저장 파일 삭제 — 원문 결과 분기의 음악·잠금과 결과별 저장 파일 삭제, cpppj 최신 삭제 함수의 LAN 복구 거래/별도 기록 삭제(EL-9e 뒤)를 연결한다. 완료 기준: 결과 분기별 음악·삭제 파일 관측이 cpppj와 같다.
            - [x] EL-8b3a2c1 결과 음악/잠금·기본 checkpoint 삭제(E1626 완료) — 같은 Client 감독의 승리/패배/출처 요청·cleanup 뒤 잠금 유지·기한 뒤 메뉴 복귀·새 전투 인계와 사용자 checkpoint 삭제를 연결한다. 관련24·State1·Electron397/397·고정 시각4/4·웹 신선도/분리3/3·양쪽 빌드/lint 통과. [근거](docs/elecpj-native-result-music-1626-20261203.md)
            - [ ] EL-8b3a2c2 LAN 복구 거래·별도 기록 삭제 — EL-9e 뒤 cpppj 최신 삭제 함수와 같은 복구 기록을 정리한다. 완료 기준: 복구 거래 파일별 삭제/보존 관측 일치.
          - [x] EL-8b3a2d Tell의 다른 Fort 이어 설치(E1628 완료) — 같은 실제 Client/Session의 Native 준비·비편집 Fort continuation·Player 재설치 guard를 연결했고 앞단/HUD 중복 없음과 실제 설치·완료 공개를 검사했다. 자연 UI의 희귀 Tell 분기 재현으로 세지 않는다.
            - 세부 완료: EL-8b3a2d1 비편집 Fort 준비 계약(E1627, [근거](docs/elecpj-prepared-main-menu-fort-1627-20261203.md)) · EL-8b3a2d2 제품 이어 설치·Player 재설치(E1628, [근거](docs/elecpj-editor-continuation-1628-20261203.md)).
          - [x] EL-8b3a2e Guide 미션 요청·제목42(E1629~E1631 완료) — 활성 Guide의 요청과 E1592가 남긴 실제 제목42를 연결한다. 영상 재생 자체는 D-EL-2 제외를 유지한다. 완료 기준: 분기별 다음 상태 관측이 cpppj와 같다.
            - 세부 완료: EL-8b3a2e1 요청 작성기/Session Subscriber(E1629, [근거](docs/elecpj-guide-fort-request-1629-20261203.md)) · EL-8b3a2e2 현재 Guide 소유권·State7(E1630, [근거](docs/elecpj-guide-product-1630-20261203.md)) · EL-8b3a2e3 실제 제목42(E1631, [근거](docs/elecpj-native-title-1631-20261203.md)).
      - [ ] EL-8b3b 편집 입력 — 편집 모드·팔레트·입력 큐 연결. 완료 기준: 같은 Session의 편집 입력 처리 검사.
        - 연결됨: 같은 World 입력/커서·팔레트 후처리(E1583)·메뉴막대 명령(E1590)·DelStateFile 같은 큐(E1594)·일반/Ctrl 좌클릭(E1598)·우클릭 객체 메뉴(E1599).
        - [x] EL-8b3b1 객체 취득·이동·배치 — E1598이 후속으로 남긴 편집 객체 취득/이동/배치 입력을 같은 Session에 연결한다. 완료 기준: 실제 창에서 옮기거나 놓은 객체가 Save as 재열기에서 보존된다.
          - 세부 완료: EL-8b3b1a 취득 부모·Session(E1608, 공유 `CursorObjectPickup` 재사용, [근거](docs/elecpj-editor-object-pickup-1608-20261202.md)) · EL-8b3b1b F8·취득/배치 입력(E1609, [근거](docs/elecpj-editor-object-input-1609-20261202.md)).
        - [ ] EL-8b3b2 편집 중 건설·생산 배치 — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’: 사제로 신전을 짓고 왼쪽 열 유닛·간헐천·주문을 배치)의 건설 입력이 같은 편집 Session에서 동작하고 Save as 재열기로 보존되는지 확인한다. 2026-12-03 정리 때 b1이 끝나 남은 하위가 없었지만 이 입력의 실제 창 근거는 찾지 못했다. 완료 기준: 실제 창 건설·배치와 저장 재열기 기록(이미 확인한 단위가 있으면 근거 문서를 지정해 닫는다). 2026-12-03 사용자 결정으로 유지한다.
    - [ ] EL-8b4 섬·다리 조작 — Editor island UI/bitmap/drag/layout·RawIslandAdd/Placement·RawBridgeEditor. 완료 기준: 실제 새 맵의 섬/다리 배치·이동·삭제 검사.
      - 완료: EL-8b4a 다리 품질 부모/전체 메뉴(E1597, 원본390관측·897다리3품질) · EL-8b4b1 일반/Ctrl 좌클릭(E1598) · EL-8b4b2a 다리 우클릭/품질(E1599) · EL-8b4b2b1 owner 선택/변경(E1600) · EL-8b4b2b2a 다리 Destroy(E1601). [품질](docs/elecpj-editor-bridge-quality-20261202.md) · [좌클릭](docs/elecpj-editor-primary-selection-20261202.md) · [우클릭](docs/elecpj-editor-single-bridge-menu-20261202.md) · [owner](docs/elecpj-editor-set-owner-20261202.md) · [Destroy](docs/elecpj-editor-destroy-20261202.md)
      - [x] EL-8b4b 개별 다리/편집 포인터 — 실제 객체 메뉴·Ctrl 좌클릭과 같은 owner/Core 선택·다리 순환을 연결한다.
        - 세부 완료: EL-8b4b2 개별 객체 메뉴 → EL-8b4b2b 다른 객체/명령 → EL-8b4b2b2 다른 명령/TYPE → EL-8b4b2b2b 다리 외 TYPE/명령(E1607: 실제 열두 TYPE 메뉴·운반 유닛 owner 변경·거주 구역 삭제·저장본 재열기, [근거](docs/elecpj-editor-object-menus-1607-20261202.md)).
      - [x] EL-8b4c 섬 배치/이동/삭제(E1610·E1612~E1618 완료, c3은 원본 범위 마감) — Editor island UI/bitmap/drag/layout·RawIslandAdd/Placement를 같은 실제 지도/Session에 연결한다.
        - 세부 완료: c1 섬 창·그림(`RawMenuEditorIsland.inc` ConstructIsland·RefreshIsland·`EditorIslandWindow.h`·`EditorIslandLayout`·`EditorIslandDialog`·`EditorIslandBitmap`·`RawCampaignEditorIsland.inc` BuildEditorIslandMap/Image; 배치·입력 부모 E1610 · 그림·Session E1612 · 제품 창 E1615) · c2 끌어 놓기(`EditorIslandDrag` HandleEditorIslandDrag·`RawIslandPlacement` CanPlaceIsland·`RawIslandAdd::TryDrop`; 드래그 부모 E1613 · 판정 E1614 · 실제 창 드롭 E1616) · c3 섬 편집·저장(추가 섬 저장 왕복 E1617 · 원문 개별 지형 삭제 E1618, 일반 F8는 지형을 선택하지 않고 MoveIsland는 LAN 메타 모드6 · 섬 전체 이동/삭제는 원본에 없어 요구하지 않음, 2026-12-03 사용자 확인). [배치](docs/elecpj-editor-island-layout-1610-20261202.md) · [그림](docs/elecpj-editor-island-bitmap-1612-20261203.md) · [창](docs/elecpj-editor-island-window-1615-20261203.md) · [드래그](docs/elecpj-editor-island-drag-1613-20261203.md) · [판정](docs/elecpj-editor-island-placement-1614-20261203.md) · [드롭](docs/elecpj-editor-island-drop-1616-20261203.md) · [저장](docs/elecpj-editor-island-save-1617-20261203.md) · [지형 삭제](docs/elecpj-editor-terrain-deletion-1618-20261203.md)
      - [ ] EL-8b4d 새 맵 조작 확인 — EL-8b4 완료 기준의 ‘실제 새 맵’ 부분이다. 섬 추가/저장(E1615~E1617)·다리 품질/Destroy·F8 이동(E1597~E1601·E1609)·지형 삭제(E1618)의 실제 창 검사는 TEST01(기존 맵)에서 했다. 완료 기준: 이름 창으로 만든 새 맵에서 섬 추가·객체 이동/삭제 뒤 Save as 재열기 보존. 2026-12-03 사용자 결정으로 유지한다.
  - [x] EL-8c 저장(E1602 양방향 CPP 교차) — NativeFortSnapshot·RawDataManagerFileSave·RawFortSubscriber*·RawDeckRestore, 신규 맵은 사용자 `CustomMaps`. 완료 기준: elecpj가 저장한 fort를 cpppj가 열고 cpppj fort를 elecpj가 연다.
    - 완료: EL-8c1 일반 파일 저장 선행 장치(E1535) · Save as 제품 부모(E1589) · EL-8c2 전체 편집 월드 snapshot·Save UI와 cpppj 양방향 교차 열기(E1589·E1592·E1601·E1602, 전체7,269자산/896다리; 다른 미구현 편집 조작 완료를 뜻하지 않음). elecpj 대응표는 2026-12-02 정리 후속에서 `RawCampaignNewFort.inc`를 port(세 함수 1:1, E1548·E1555·E1560·E1588), `NativeFortSnapshot.cpp`를 partial(Native 저장소 adapter 대신 공유 Session snapshot으로 대체; Test Battle snapshot 제품 연결·State 정리 saveBattle·Native descend(EL-9)·이름 경로의 004bfac0 두 독립 if·이 파일 단독 원본 대조가 남음)로 판정했다. [c1](docs/elecpj-template-file-save-20261201.md) · [Save as](docs/elecpj-editor-save-as-product-20261202.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md)
  - [x] EL-8d Test Battle·복귀(E1619·E1620 완료) — EditorTestBattle·EditorLocalTransport·EditorSaveGoMain, english 파일 없을 때 기본 내용 자동 생성(9차 버그). 완료 기준: english 없는 새 맵의 Test Battle 진입·복귀.
    - 선행 완료: 저장 후 복귀 부모 E1569(원본166관측) · Test Battle/편집 복귀 부모 E1570(원본174관측) · english 없는 맵의 기본 English 생성 E1573·E1585. [복귀 부모](docs/elecpj-editor-save-go-main-20261202.md) · [Test Battle 부모](docs/elecpj-editor-test-battle-20261202.md) · [시나리오 파일](docs/elecpj-editor-scenario-files-20261202.md)
    - 세부 완료: EL-8d1 제품 Test Battle 진입(E1619, TEST01·English 없는 신규 맵, [근거](docs/elecpj-editor-test-battle-product-1619-20261203.md)) · EL-8d2 편집 복귀(E1620, 두 맵 Save as/재열기·English 보존, [근거](docs/elecpj-editor-test-battle-return-1620-20261203.md)).
  - [x] EL-8e 시나리오 편집 UI(9차, E1625 완료) — UberScenario·ScenarioDocument·EditorScenario*(cpppj S1~S4). 완료 기준: 초기 자본·테크·적 구성·동맹 편집이 english 파일에 저장되고 Test Battle에 반영된다.
    - 선행 완료: 보존형 문서 E1571(원본32대본) · 시나리오 파일/부재 English 생성 E1573. [문서](docs/elecpj-scenario-document-20261202.md) · [파일](docs/elecpj-editor-scenario-files-20261202.md)
    - 세부 완료: EL-8e1 모델 `EditorScenarioModel.cpp`(E1621, [근거](docs/elecpj-editor-scenario-model-1621-20261203.md)) · EL-8e2 컨트롤러 `EditorScenarioController.cpp`(E1622, [근거](docs/elecpj-editor-scenario-controller-1622-20261203.md)) · EL-8e3 화면(`UberScenario.inc` OpenScenarioPage·OpenScenarioField·CloseScenarioUi·ScenarioEvent) — EL-8e3a 공통 입력 모달 `ShowScenarioInput`(E1623, [근거](docs/elecpj-scenario-input-dialog-1623-20261203.md)) · EL-8e3b 앱 패널·실제 저장 재열기(E1624, CPP 저장 바이트 동일, [근거](docs/elecpj-editor-scenario-product-1624-20261203.md)) · EL-8e4 Test Battle 반영(E1625, [근거](docs/elecpj-editor-scenario-test-1625-20261203.md)).
  - [x] <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창(E1604~E1606 완료, cpppj·dotnetpj·elecpj 공통, webpj는 공용 진입점만).** 처음 실행 뒤 Edit를 누를 때 기존 폴더 맵을 사용자 `CustomMaps`로 이관하는 동안(E1605 계측: 첫 요청 약9~10초·실제 복사433파일) 캠페인 진입 때의 미션 로딩창(공유 `webpj/www/ui/mission-loading-window.js`·`webpj/www/core/mission-loading-message.js`)을 띄운다. ‘목록 두 줄’은 원본 50행 두 열 배치이며 결함이 아니다(2026-12-02 사용자 확인). 공통 계약은 [LEFT_JOBS.md CP-EDLOAD](LEFT_JOBS.md#edit-first-load)를 따른다(순서 결정 D-EL-5).
    - 세부 완료: EL-EDLOAD-0 공유 로딩창 메뉴 중 표시(E1604, webpj 작업, [근거](docs/webpj-menu-loading-entry-1604-20261202.md)) · EL-EDLOAD-1 이관 소요 계측(E1605, [근거](docs/elecpj-editor-import-measure-1605-20261202.md)) · EL-EDLOAD-2 이관 중 로딩창(E1606, 첫0%+4파일/잔여109갱신·재진입/재시작 표시0, [근거](docs/elecpj-editor-loading-1606-20261202.md)).
  - [x] **EL-8f 같은 앱 재초기화의 편집 소비자 수명(E1717 완료).** 모드/연결표/편집 World·이름 모달·WeakMap을 같은 Client에서 반납하고 개발/새 x64 실제 앱의 Edit→메뉴→재초기화→Edit를 확인했다. [근거](docs/elecpj-editor-client-lifecycle-1717-20261204.md).
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - [x] EL-9a 로컬 서버(E1632~E1692 완료) — `cpppj/src/root` 57단위를 메인 프로세스/내부 Node worker로 이식(port45·adapt12). 완료 기준: 별도 실행 파일 없이 앱 안에서 서버 기동·종료와 cpppj root 시험 대응 검사. 실제 개발 앱·최종 x64 배포 창의 TCP23BYTE·reset·stop/restart·종료0·포트 반납까지 확인했다(E1692).
    - 세부 완료: EL-9a1 수명·설정 11단위(a~d 시계·설정·메인 반복·로그 E1632~E1635 · e1 RootDirectory E1657 · e2 RootDiagnostic E1687 · e3 Lifecycle/OS 장치/Server owner/worker/앱 진입 E1688~E1692) · EL-9a2 소켓·패킷 14단위(E1636~E1653) · EL-9a3 로그인·서버 목록·참가자 4단위(E1650·E1654~E1656) · EL-9a4 대전 Challenge 16단위(공통 바이트·상태·저장소·실행 부모·wire·참가자 E1651·E1658~E1662, 본문 d2 주기/제어/이동/종료/준비/전투 시작/로그인/관리자/채팅/관리자 페이지/명령 E1663~E1671·E1680·E1681, 고정 함수 표 E1682) · EL-9a5 길드·공유 파일·원격 명령 12단위(공유 파일·길드 E1672·E1674~E1678·E1682 · 명령 페이지/공통 E1673·E1679 · 원격 명령 E1683~E1685 · Root 제어 E1686·E1687). 파일별 대응은 [elecpj 대응표](elecpj/PORT_MAP.tsv) root 57행, 하위 체크와 단위별 근거 문장은 [E1662 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261203-through-wb04-e1662)·[E1704 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704) 보관본 7.4절에 있다.
    - 대표 근거: [시계](docs/elecpj-root-clock-1632-20261203.md) · [TCP](docs/elecpj-root-tcp-1638-20261203.md) · [Pump 접합](docs/elecpj-root-transceiver-pump-1648-20261203.md) · [CCh 주기](docs/elecpj-root-challenge-periodic-1663-20261204.md) · [고정 함수 표](docs/elecpj-root-server-components-1682-20261204.md) · [원격 서버](docs/elecpj-root-remote-server-1685-20261204.md) · [Lifecycle](docs/elecpj-root-lifecycle-1688-20261204.md) · [worker](docs/elecpj-root-worker-1691-20261204.md) · [앱/배포](docs/elecpj-local-root-app-1692-20261204.md)
  - [x] EL-9b TCP 전송(E1693~E1716 완료) — 메인 프로세스 `net`·`dgram` ↔ 렌더러 MessagePort, LocalTcpTransport·LocalUdpTransport(서버 탐색)·MissionNetwork·MetaConnectionRuntime. 완료 기준: 두 실행본 사이 연결·패킷 왕복과 렌더러 Node 비노출 유지. `LocalTcpTransport.cpp`·`LocalUdpTransport.cpp`·`MissionNetwork.h`는 port, `MetaConnectionRuntime.cpp`는 Run/ChallengeLogin·참가자·항해·존 하강 등 메타 장면 본문(EL-9d/e)이 남아 partial이다.
    - 세부 완료: EL-9b1 TCP 바이트 보관부(E1693, [근거](docs/elecpj-tcp-wire-buffer-1693-20261204.md)) · EL-9b2 host MessagePort 소켓 세션(E1694, [근거](docs/elecpj-lan-socket-session-1694-20261204.md)) · EL-9b3 renderer 부분 IO(E1695, [근거](docs/elecpj-lan-socket-port-1695-20261204.md)) · EL-9b4 실제 앱 포트 인계(E1696, 개발/최종 x64 두 앱, [근거](docs/elecpj-lan-app-port-1696-20261204.md)).
    - 세부 완료: EL-9b5 Client TCP owner — b5a 일반 owner(E1697, [근거](docs/elecpj-local-tcp-owner-1697-20261204.md)) · b5b 실행 계수·지연 FIFO(b1 E1698 · b2 E1699, `RawPacketDelay` port, [b1](docs/elecpj-packet-execution-1698-20261204.md) · [b2](docs/elecpj-packet-delay-1699-20261204.md)) · b5c MOD 입장(c1 구성/전투 사본 E1700 · c2 입장 합의 codec E1701 · c3 실제 TCP 정책 E1702, [c1](docs/elecpj-mod-lan-config-1700-20261204.md) · [c2](docs/elecpj-mod-lan-admission-1701-20261204.md) · [c3](docs/elecpj-local-tcp-admission-1702-20261204.md)) · b5d OS/제품 결합(d1 hostname 첫 IPv4 E1703, [근거](docs/elecpj-lan-name-1703-20261204.md) · [접속 기록](docs/elecpj-lan-name-external-access-1703-20261204.md) · d2 개별 bind/backlog31·Root 기본4 보존 E1704, [근거](docs/elecpj-tcp-listen-1704-20261204.md) · d3a Client 연결 owner/Source E1714, [근거](docs/elecpj-client-connection-owner-1714-20261204.md) · d3b1 패킷 기록 `ClientPacketRecord` E1715, [근거](docs/elecpj-client-packet-record-1715-20261204.md) · d3b2 자연 Client 생성/종료 E1716, [근거](docs/elecpj-natural-client-1716-20261204.md)).
    - 세부 완료: EL-9b6 UDP 탐색 전송(등록표 슬롯12, `LocalUdpTransport.cpp/.h`) — b6a host UDP 세션(E1705, [근거](docs/elecpj-lan-datagram-session-1705-20261204.md)) · b6b1 renderer 데이터그램 어댑터(E1706, [근거](docs/elecpj-lan-datagram-port-1706-20261204.md)) · b6b2 현재12 UDP owner(E1707, CPP13관측, [근거](docs/elecpj-local-udp-owner-1707-20261204.md)) · b6c 개발/배포 두 앱의 Root 공지 결합(E1708, [근거](docs/elecpj-lan-udp-app-1708-20261204.md)).
    - 세부 완료: EL-9b7 미션/메타 연결 소유권 — b7a1 `MissionNetwork.h` 참조 묶음(E1709, [근거](docs/elecpj-mission-network-1709-20261204.md)) · b7a2 복합 조정자(E1710, CPP15관측, [근거](docs/elecpj-composite-transport-1710-20261204.md)) · b7b1 `RootServerEndpoint`·`RawRootLoginReply`(E1711, CPP38관측, [근거](docs/elecpj-root-login-client-1711-20261204.md)) · b7b2 현재 서버 목록/사용자 Saves 저장(E1712, [근거](docs/elecpj-client-server-list-1712-20261204.md)) · b7b3 Runtime Connect(TCP10/11)·SendRootLogin(16h)·Pump·SharedNetwork/Root F·실제 앱 Root 로그인(E1713, [근거](docs/elecpj-meta-connection-1713-20261204.md)).
  - [ ] EL-9c LAN UI·로비 — UberLan·LanBattleLobby·MultiplayerOptionsWindow·RawMenuMultiplayer·NativeLocalServerLaunch·RawLocalServerDiscovery. 완료 기준: 서버 찾기·입장·로비 조작 검사.
    - 세부 완료: EL-9c1 검색 몸체/Client66h 수신(E1719, `RawLocalServerDiscovery` port·CPP51관측, [근거](docs/elecpj-local-server-discovery-1719-20261204.md)) · EL-9c2 내부 서버 시작(E1720, `NativeLocalServerLaunch` 원문 CPP18관측·`LocalServerProcess`는 보호 내부 `LocalRootService` adapt, [근거](docs/elecpj-local-server-launch-1720-20261204.md)). 메뉴/상태 부모와 State37 게임 UI는 c3에 남는다.
    - [ ] EL-9c3 원본 검색 UI/상태 — RawMenuMultiplayer·MultiplayerOptionsWindow·State34/35/36/37/38. ClientChallengeGlobals 등 실제 선행은 이식 때 세분화한다. 실제 UDP open 완료와 같은 CRT·현재 State를 연결하며 State36 이후 Meta UI는 EL-9d와 함께 마감한다. 완료 기준: 실제 메뉴 찾기·주소/포트 선택·실패 안내.
      - [ ] EL-9c3a 실제 검색/접속 상태 부모 — State34/35/36/38과 c2의37. 완료 기준: 같은 CRT/현재 State·실제 UDP open/검색·발견/현재 로컬 IPv4 접속·실패/수명 경계 검사.
        - 완료: EL-9c3a1 발견36/로컬38 접속(E1721) — 같은 Client의 TCP11·다음/즉시26 접속과 서버 선기동 UDP 공유 보정(LAN worker의 첫 bind부터 reuse, 기본 장치·C++ SocketDevice는 그대로), CPP11관측. [근거](docs/elecpj-local-connection-state-1721-20261204.md).
        - [ ] EL-9c3a2 검색34/35 — 같은 Client CRT·현재 NSInfo broadcast port/두 기한·실제 UDP open/broadcast·선택한 실제 서버 존재 조회/팔레트를 연결한다. 완료 기준: 실제 Root 찾기·재송신/만료와 실패/수명 경계. 임의 존재/성공값으로 대체하지 않는다.
          - [x] 비동기 검색 몸체(E1723) — 동기 C++ 관측51행 및 비동기 완료/소유권 경계를 같은 구현으로 대조했다. 실제 장치 결합은 남는다. [근거](docs/elecpj-local-search-async-1723-20261205.md)
          - [x] 실제 Client 난수·포트(E1724) — 같은 Client CRT 대여와 옵션 해석의 현재 NSInfo 포트 갱신·설정 누락 보존을 연결했다. UDP·서버 존재·팔레트 결합은 남는다. [근거](docs/elecpj-local-search-client-1724-20261205.md)
          - [x] 실제 UDP·팔레트(E1725) — 같은 Client 검색 상태에서 실제 Root 공지 수신과 `chalPal` 전환, 비동기 수명 경계를 확인했다. 서버 존재 제공자·재송신/만료와 실제 두 창은 남는다. [근거](docs/elecpj-local-search-runtime-1725-20261205.md)
          - [x] Windows Root 창 조회 장치(E1726) — 원문의 제목 부분 일치를 실제 숨김 시험 창으로 확인했다. 검색35·내장 서버 상태 및 다른 OS/인스턴스의 존재 판정 연결은 남는다. [근거](docs/elecpj-root-window-query-1726-20261205.md)
          - [x] 내장 Root 실제 worker 존재 IPC(E1727) — 같은 사용자 루트의 다른 실행본도 named pipe/Unix socket으로 실제 worker 존재를 조회한다. Windows 실제 worker 시작/reset/종료·독립 owner·오류/반납 포함43검사와 lint·빌드 통과. 보호 IPC/검색35는 E1728에서 연결했고 Unix 대상 OS 실행은 남는다. [근거](docs/elecpj-root-presence-1727-20261205.md)
          - [x] 실제 서버 존재 제공자 연결(E1728) — 보호 IPC/preload의 인수 없는 `localRoot.exists()`로 내장 worker와 Windows cpppj Root 창을 구별해 검색35에 연결했다. 실제 worker 시작/종료·불리언/오류·반납·별칭 경로 포함58검사, lint·빌드·정기 웹 Node26/22 각7,146 통과. 당시 같은 사용자 루트의 범위였고 독립 프로필 공통 경로는 E1729에서 완료했다. 검색 재송신/만료의 두 창·Unix 실물은 남는다. [근거](docs/elecpj-local-search-presence-1728-20261205.md)
          - [x] 독립 프로필의 OS 사용자 공통 존재 범위(E1729) — 게임 프로필과 공통 존재 IPC를 분리하고 개발/새 x64 배포 각각 실제 두 창의 시작·조회·독립 반납·재시작·종료0·포트 반납을 확인했다. 집중/관련32·정기 Electron916·lint·빌드 통과. 실제 검색34/35 재송신/만료·공통 확정과 Unix 실물은 남는다. [근거](docs/elecpj-root-presence-profiles-1729-20261205.md)
        - [ ] EL-9c3a3 공통 확정/프레임 — 같은 다섯144BYTE Request/Poll/Run의 순서와 비동기 부모 재개를 실제 화면/입력에 결합한다. 완료 기준: phase/old·즉시/다음 예약·재진입/종료/재시도 검사. 이어지는 메타 상태는 EL-9d의 실제 본문과 함께 연결한다.
          - [x] 비동기 공통 실행기(E1730) — 동기/비동기가 같은 접두·확정 generator를 공유하고 큰 부모 완료·필수 동기 owner/현재 물리·명령 검사 뒤에만 확정한다. 원본33행 양쪽 재생·실제34→35→66h36→TCP11·웹66/EL59·신선도/분리3·고정 시각4 통과. 정상 앱 프레임·입력/메타 Pump 호출자는 후속. [근거](docs/elecpj-native-state-async-1730-20261205.md)
          - [x] 앱 slot2의 비동기 프레임 재개 경계(E1732) — 같은 캡처/시각을 보유하고 Poll 완료 뒤 공통 꼬리를 재개한다. 짧은 Promise/rAF 예약·false World 교체·원래 오류·장기 물리/동기 접두의 교체·숨김/모드/종료·고정 프레임을 포함37검사, 양쪽 lint/빌드·정기 Electron917/웹 Node26 7,168·고정 시각4(세 화면비0픽셀) 통과. 자연 네트워크 어댑터/slot4 연결 완료 표식은 아니다. [근거](docs/elecpj-async-frame-boundary-1732-20261205.md)
          - [x] 같은 자연 Client의 실제 상태 어댑터(E1733) — activateState가 같은 다섯144BYTE/Raw Poll·Run과 구현된34~38 실제 부모를 연결한다. 실제 Electron 합성의 비활성 네트워크→편집 Poll·실제 수신 Run도 확인했다. 제품 메뉴 호출자/다른 큰 부모는 후속이다. [근거](docs/elecpj-native-frame-receive-1733-20261205.md)
          - [x] slot4 수신·프레임 재개(E1733) — 같은 FIFO 선두/주소/depth를 실제 Raw 완료까지 보유하고 TCP 뒤 UDP의 현재 Node/순회를 재개한다. slot2/4 뒤 Guide/입력/Kernel 꼬리를 구분해 Poll/소리/패킷을 반복하지 않는다. 실제 callback 복귀 뒤 종료 준비와 callback 밖 반납의 늦은 확정 거부도 확인했다. CPP8행 양쪽·웹58/EL115·최종Native14·신선도/분리3·고정 시각4 통과. World 수송 인계의 연결은 EL-9d/e/g에 남긴다. [근거](docs/elecpj-native-frame-receive-1733-20261205.md)
          - [x] 같은 다음 예약의 실제 메뉴/Guide 인계(E1735) —20→다음3은 기존 일반 Fort/Native 메뉴 부모가 소비하고 다음4도 같은 메뉴 owner가 확정한다. World 없는 실제 Guide7 요청의 공유 World 생성·같은 Script/Runtime, 버전 실패12 Raw 확정/수명 반납·실제 MetaVerDiff Tell도 연결했다. 실제 음향 준비 동안 next3 보존/한 번 실행·정기 Electron937/937·웹 관련10/10·lint/빌드를 통과했다. CS 표시 정리·직접 큰 부모/메타 World 인계는 EL-9d/e/g에 남긴다. [근거](docs/elecpj-meta-state-handoff-1735-20261205.md)
          - [ ] 실제 프레임·두 창 마감 — 정상 앱 검색34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포에서 확인한다.26 이후 메타 본문은 EL-9d와 함께 판정한다.
        - [x] EL-9c3a4 연결/로그인 부모(E1734) — 같은 Raw Run20~27·실제 TCP10/11·별도300BYTE Challenge1Ch/현재 Chat·Core·언어·handle과1Dh canonical/현재 subscriber·28/12를 연결했다. CPP 응답7관측·실제 worker21→23/0Fh→25→26/1Ch→27→1Dh/28 경계·웹65/EL90·lint/빌드 통과. CD는 E1510 비CD 정책, 일반 Fort·메뉴/World 인계·메타28 이후는 미완료다. [근거](docs/elecpj-meta-login-1734-20261205.md)
      - [x] EL-9c3b 메뉴 선행/현재 전역(E1735~1740) — 일반 Fort 공통 준비·장기 CS/배열/이미지와 FortDescend 준비-only를 같은 실제 Client에 연결했다. 원문 생성/정리·현재값 재조회·부분 상태/최종 반납을 대조했다. 실제 메뉴/메타 소비자와 전체 Native 저장 어댑터는 c3c/9d에서 잇는다.
        - [x] EL-9c3b1 일반 메뉴 준비 재사용(E1735) — prepareNativeFortState(false)의 같은 Client 정리·전송·Fort/Core/Renderer/Chunk/옵션 준비를 메타 실패 복귀에서도 사용한다. NativeFortPreparation.cpp는 별도 Descend/Territory 부모임을 감사했다. [근거](docs/elecpj-meta-state-handoff-1735-20261205.md)
        - [x] EL-9c3b2a CS 초기화/장기 물리(E1736) — RawChallengeState의 실제21328BYTE 생성/Reset·최초 공통 좌표와 같은 Client의 current/Prepare/할당·Battle/Participant를 연결했다. CPP6사례/318행의 전체 바이트/float 비트가 Node26/22에서 일치하고 실제 일반 메뉴 보존·최종 반납/ready 전 실패·새 세대도 확인했다. 관련43·고정 시각4·양쪽 lint/빌드·웹 Node26/22 각각7,171 통과. 나머지 조회·배열/이미지/투영은b2b다. [근거](docs/elecpj-client-cs-1736-20261205.md)
        - [x] EL-9c3b2b CS 조회/가변 물리(E1737~1739) — 스칼라/현재 Projection 초기 물리·조회·peer/버전·독립 배열·이미지와 두 TYPE를 같은 장기 owner에 연결했다. CPP 전체 바이트/순서·부분 쓰기·할당/반납·실제 메뉴 수명 검사 통과. 실제 투영/보정과 메타 표시 caller는 EL-9d다.
          - [x] EL-9c3b2b1 스칼라/조회(E1737) — geometryMode/TYPE·같은 Projection 초기값, 참가자 검색/이름 뷰·peer 주소·전투 빈칸/버전 집계 두 오버로드를 구현했다. CPP45사례/315행의 전체 기록/뷰/trace·float 비트가 양쪽 Node에서 일치하고 실제 일반 메뉴에서도 같은 장기 물리를 보존한다. 관련46·Node22 집중8·최종 앱/뷰4·분리2·lint/빌드 통과. 실제 투영/보정은 EL-9d에 남는다. [근거](docs/elecpj-cs-queries-1737-20261205.md)
          - [x] EL-9c3b2b2 가변 배열(E1738) — 독립 토큰/실제 bytes·ClearArray의 두 free 뒤 +0/+4/+c/+8 순서와 중복/둘째 실패의 선행 해제·원래 헤더/꼬리를 보존한다. CPP25사례/200행·집중11·Node22 6·분리2·lint/빌드·정기 Electron948/948 통과. 실제 일반 메뉴에서도 같은 배열을 유지하고 최종 Client 반납에서 닫힌다. [근거](docs/elecpj-cs-arrays-1738-20261205.md)
          - [x] EL-9c3b2b3 CS 이미지(E1739) — CopyImage/ConvertImage·두 현재 Animator TYPE를 같은 장기 배열/기존 RawImage crop/RLE에 연결했다. CPP35사례/455행의 전체 헤더/이미지·자기 복사·부분 실패/반납·진단/할당 순서가 양쪽 Node에서 일치한다. 집중13·Node22 8·실제 Client 관련56·분리2·lint/빌드 통과. 실제 일반 메뉴에서도 같은 shape/TYPE를 유지하고 최종 반납에서 닫힌다. [근거](docs/elecpj-cs-images-1739-20261205.md)
        - [x] EL-9c3b3 FortDescend(E1740) — 현재 Territory120BYTE/Template9·BattleTerritory·섬/Chunk·실제 생산 Route·일반 writer·최종 동기 snapshot callback 선행을 이식했다. CPP 실제 Client23사례/322행·집중/자연 Client3·관련59·Node22 2·lint/빌드·정기 웹 Node26 7,171 통과. World/loaded 관문을 추가하지 않으며 실제 일반 Fort에서도 같은 물리/State 보존·마지막 장치 누락/최종 반납을 확인했다. 전체 Native 저장·메뉴/메타 caller는 c3c/9d다. 후속에서 CPP 프로브의 수집 UTF-8/CRLF와 checkout 해시 일치를 확인하고 eol=crlf로 보정했다. [근거](docs/elecpj-native-fort-preparation-1740-20261205.md)
      - [ ] EL-9c3c 원본 옵션 메뉴 — RawMenuMultiplayer·MultiplayerOptionsWindow의 기존 Gump/정보/입력 선택을 실제 상태 부모에 연결한다. 완료 기준: 실제 메뉴 찾기·Fort/이름/서버 선택·입장/취소·실패 안내.
        - [x] EL-9c3c1 옵션 창(E1741) — 실제 공장/현재 번역·getter/설정/250×145·float 상대 배치/숨은 Entry·serial 입력/Push 갱신/모달/부분 생성·최종 반납을 같은 Client Gump에 연결했다. CPP37사례/629행 전체 선택 필드·float 비트·호출 순서·실패/재진입과 자연 Client의 World 없는 같은 HUD/실제 Route·현재 Fort·State 보존을 대조했다. 집중2·Node22 1·대응표/경계6·lint/빌드·정기 Electron955/955(535.8770884초) 통과. 실제 State6/선택/Connect 부모는 c3c3~4다. [근거](docs/elecpj-multiplayer-options-1741-20261205.md)
        - [x] EL-9c3c2 전체 Native 저장 선행(E1742~E1754) — 같은 실제 Client/Template·NoWorld 조회/저장 child·전체 부모/통지를 연결하고 공개 CPP/실제 Client·기존 편집 회귀를 대조했다. NativeFortSnapshot.cpp는 port다. 제품 Connect/State/이름 caller 인계는 c3c3~4이며 기존 편집 Session의 loaded/World 관문은 유지했다.
          - [x] EL-9c3c2a 저장소/가상 조회 — 같은 Client/Template·현재 stream/State Get·순수 cursor와 NativeFortSaveVirtual의 실제 가상 조회를 연결한다. 실제 저장 선행이 커 다음 세 단위로 나눈다.
            - [x] EL-9c3c2a1 가상 조회(E1742) — 현재 Pool/TYPE/Hash/frames·GameAux와 자연 Client 공장에 연결했다. CPP54사례/162행의 현재 분배·진단 재조회·좌표/프레임·재귀 반납·전체 슬롯을 대조하고 집중3·Node22 2·관련48·lint/빌드를 통과했다. 전체 SnapshotCall/State/stream/cursor는 해당 후속에 남으며 대응표 NativeFortSnapshot은 partial을 유지한다. [근거](docs/elecpj-native-fort-save-virtual-1742-20261205.md)
            - [x] EL-9c3c2a2 현재 stream/State(E1743) — 같은 Template9·고정 반환값 사본/생성 수명·일반/인라인 writer와 State Get/진단/할당 입력/최소 확장을 실제 Client에 연결했다. CPP 실제 Native Get/공개 Template18사례54행·집중4·Node22 3·관련52·분리2·lint/빌드 통과. 실제 빈 State만 미정 BYTE를 구별하며 current 전환의 압축 용량 실패/이전 수명 거부도 보존했다. [근거](docs/elecpj-native-fort-state-stream-1743-20261205.md)
            - [x] EL-9c3c2a3 순수 cursor(E1744) — 현재 종속 머리/Content TYPE·미리 읽은 next·권한/진단·독립 공간 cursor를 같은 실제 Client Pool/Hash에 연결했다. 실제 CPP 내부 정의28사례/28행·집중2·Node22 1·lint/빌드·정기 Electron964/964·웹 Node26/22 각7,171/7,171을 순차 통과했다. [근거](docs/elecpj-native-fort-cursors-1744-20261205.md)
          - [x] EL-9c3c2b 기본/덱/Core(E1745~E1750) — 현재 TypeNames/Deck·Player 기술·Core/SP 저장을 기존 순수 부모와 같은 장기 물리에 연결한다. 큰 단위를 다음 네 부분으로 나눈다.
            - [x] EL-9c3c2b1 TypeNames(E1745) — 현재 이름/owner·고정 count·State/반환 stream과 Native 진단을 실제 Client/facade에 연결했다. CPP 공개 Native 접두16사례/64행·집중3·Node22 2·관련57·분리2·lint/빌드 통과. 후단 Technology의 새 생성 수명으로 TypeNames 복귀만 구별하고 전체 저장 완료로 세지 않는다. [근거](docs/elecpj-native-fort-type-names-1745-20261205.md)
            - [x] EL-9c3c2b2 Deck 메모리/갱신(E1746) — 현재 Player+68·352BYTE 블록의 Get/Append/Activate·금지표·공장/제품·압축/합계를 실제 Client/facade와 연결했다. CPP 공개 Battle 접두31사례/124행·집중2·Node22 1·관련59·분리2·lint/빌드 통과. 같은 장기 블록을 반납하지 않고 전체 Native 저장 완료로 세지 않는다. [근거](docs/elecpj-native-fort-deck-1746-20261205.md)
            - [x] EL-9c3c2b3 Deck writer(E1747) — 기존 순수 저장 부모를 실제 Native Deck/같은 금지표 갱신·고정 stream에 연결했다. CPP31사례/124행 재사용·집중4·Node22 3·관련63·분리2·lint/빌드·정기 Electron973/973 통과. current 전환·진단 전 BYTE/진단 뒤 count와 자연 Client/최종 반납도 검증했다. [근거](docs/elecpj-native-fort-deck-writer-1747-20261205.md)
            - [x] EL-9c3c2b4 기술/Core·SP(E1748~E1750) — 현재 기술 부모·Core/기술/다이스 count/단일 난수/seed/SP writer를 같은 장기 물리에 연결한다.
              - [x] EL-9c3c2b4a 기술/내용물(E1748) — 현재 Player 기술 SID·Native cursor/Content Robust·TYPE 값형 조회/QA/목록 플래그/중첩·고정 stream을 연결했다. CPP 공개 Battle28사례/84행·집중3·Node22 2·관련66·분리2·lint/빌드·정기 웹 Node26 7,171/7,171 통과. Create 전 부모 캡처와 실제 Client/최종 반납도 검증했다. [근거](docs/elecpj-native-fort-contents-1748-20261205.md)
              - [x] EL-9c3c2b4b Core 갱신(E1749) — 현재 Core 포인터/기술 bit·같은 실제 Pool/자기 다이스 count 하한을 연결했다. CPP 공개 Battle23사례/138행·집중2·Node22 1·관련68·분리2·lint/빌드 통과. Player/캐시/current와 진단 중 포인터 변경·자연 Client 포인터/난수 무소비·최종 반납을 검증했다. seed/SP 본문은 b4c에 남긴다. [근거](docs/elecpj-native-fort-core-refresh-1749-20261205.md)
              - [x] EL-9c3c2b4c CoreData/seed/SP(E1750) — 현재 모드의 자연 반환·고정 Player/현재 Core·같은 게임/CRT 난수/시각·seed와 SP writer를 고정 stream에 연결했다. CPP32사례(기존23 재사용+새 seed9/63행)의 전체276BYTE/최종 난수·집중4·Node22 3·관련72·분리2·lint/빌드·정기 Electron982/982 통과. 실제 일반 Fort NoWorld 저장/최종 반납도 검증했다. [근거](docs/elecpj-native-fort-core-data-1750-20261205.md)
          - [x] EL-9c3c2c 객체/지형(E1751) — 현재 Pool/Hash·가상/내용물·섬/청크·공유 scope/version과 Objects/Territory를 연결했다. CPP 공개 Battle50사례/1,350행·집중3·Node22 2·관련75·분리2·lint/빌드 통과. 전체 대상 섹션/부분 Temp와 미작성 countWORD2BYTE 마스크·진단 뒤 현재 지도·실제 NoWorld Client 저장/최종 반납을 검증했다. [근거](docs/elecpj-native-fort-objects-1751-20261205.md)
          - [x] EL-9c3c2d 전체 부모/통지(E1752~E1754) — Money/Mission/Badges·현재 State/파일 Notify와 전체 Fort/Battle/Current의 독립 조건/부분 효과를 연결하고 전체 CPP/실제 Client 저장·실패/재진입·기존 편집 회귀를 통과했다.
            - [x] EL-9c3c2d1 Money/Mission/Badges(E1752) — 같은 단일 난수·현재 Guide/Mission과 실제 장기 Client 장부를 고정 stream에 연결했다. CPP 공개 Fort24사례/144행·집중4·Node22 3·관련79·분리2·lint/빌드·정기 웹 Node26/22 각7,171/7,171 통과. 실제 NoWorld Guide 수명·같은 장부/난수·최종 반납을 검증했다. [근거](docs/elecpj-native-fort-tail-1752-20261205.md)
            - [x] EL-9c3c2d2 State/파일 Notify(E1753) — 현재 헤더/이름/미션·해석된 저장 정책/숨김 표·보호 사용자 작업 파일을 실제 통지/이미지 저장에 연결했다. 공개 CPP35사례/385행·집중3·Node22 2·관련85·분리2·lint/빌드·정기 Electron992/992 통과. 진단 뒤 현재 정책·고정 manager/파일 전체/꼬리와 실제 NoWorld Client의 보호 IPC·최종 반납을 검증했다. [근거](docs/elecpj-native-fort-notify-1753-20261205.md)
            - [x] EL-9c3c2d3 전체 Fort/Battle/Current(E1754) — 같은 동기 호출의 stream/State·현재 장기 물리와 전체 자식 순서/독립 모드 if/현재 owner를 연결했다. CPP27사례/29호출/2,128행의 두 manager 모든35섹션/헤더/난수/생성 파일·부분 실패/재시도와 실제 NoWorld Client 저장/최종 반납을 대조했다. 집중3·Node22 2·기존 편집 포함 관련122·분리2·lint/빌드 통과. [근거](docs/elecpj-native-fort-snapshot-1754-20261205.md)
        - [x] EL-9c3c3 선택 장치/State6(E1755~E1756) — 실제 현재 Fort·이름·서버 선택/확정과 같은 Raw State6 프레임의 일반 Fort 설치·옵션을 연결했다. CPP caller와 실제 파일/입력/공통 확정·원본 관측 및 양쪽 회귀를 기록했다.
          - [x] EL-9c3c3a 현재 이름 장치(E1755) — FortCurrentNameDevices의 현재/기본/원격 이름·같은 Native 전체 저장/Notify/State와 실제 NoWorld Client의 제목/설정/장기 이름·dirty를 연결했다. 실제 CPP 장치27사례/2,144행의 전체 버퍼/모든 섹션/파일·경로/진단/부분 효과와 집중3·Node22 2·관련108·분리2·lint/빌드를 통과했다. [근거](docs/elecpj-native-fort-current-name-1755-20261205.md)
          - [x] EL-9c3c3b Fort 선택/State6(E1756) — 목록0/모드 전환 캐시·ReadFort/pending/next6과 실제 일반 Fort checkpoint/UI·같은 초기 MayPlace/공통 확정 뒤 loaded·옵션을 연결했다. 신규 이름과 목록은 같은80문자열/40입력을 공유하며 다음 Poll 전 World를 보존한다. [근거](docs/elecpj-multiplayer-fort-state-1756-20261205.md)
          - [x] EL-9c3c3c 사용자 이름/서버 입력(E1756) — 실제 HTML 입력 공장과 현재 Subscriber writer/Notify·파일/제목·로컬 주소 설정/옵션 갱신·취소/실패 재시도·현재 모달 종료를 연결했다. 원본 생성20행·집중16/Node22 16·관련61·양쪽 lint/빌드·Chromium4·정기 Electron1,007/웹7,171 통과. LAN 선택에서 열린 주소 입력의 복귀 caller는 c3c4/c4다. [근거](docs/elecpj-multiplayer-fort-state-1756-20261205.md)
        - [ ] EL-9c3c4 제품 메뉴/접속 인계 — c4a/b 선행 뒤 실제 메뉴·Connect/Cancel·검증/실패 안내와 FortDescend/전체 snapshot 인계를 개발/배포에서 확인한다. 메타19의 실제 장면 진입은 EL-9d와 함께 마감한다.
          - [x] EL-9c3c4a Connect0 예약/마지막 Fort(E1757) — 같은 원문 script parser·80문자열/40입력·모드0/현재 lastMultiplayerFort/다음6과 NoWorld/World 입력·release/FIFO/경로 실패/재예약을 연결했다. 집중5/Node22 5·관련39·lint/전체 빌드 통과. [근거](docs/elecpj-multiplayer-connect-1757-20261205.md)
          - [ ] EL-9c3c4b 실제 메뉴/Cancel·안내 — c4a/b 뒤 실제 메인 Multiplayer 버튼과 옵션 Connect1·Cancel·검증 비활성/실패 안내를 연결하고 개발/배포에서 확인한다.
          - [ ] EL-9c3c4c Native 접속 인계 — 실제 LAN 시작/메타 caller의 FortDescend/전체 snapshot과 개발/배포 두 앱 접속 인계를 확인한다. 메타19는 EL-9d와 함께 마감한다.
    - [ ] EL-9c4 일반 Fort 로컬 대기실 — UberLan·LanBattleLobby(제어 프로토콜·MOD 구성/경로 합의)와 기존 편집 메뉴의 OpenLanChoice/StartLanLobby를 연결한다. 완료 기준: 두 앱 입장·로비 조작·시작 합의와 뒤 State7 인계. 실제 전투/재접속은 EL-9e/g에 남긴다.
      - [ ] EL-9c4a 대기실 제어 — backend a1/a2는 E1758~E1759에서 완료했다. 상위 완료 기준인 실제 제품 두 앱 입장/준비/시작 합의 확인은 c4b GUI 검수 뒤 마감한다.
        - [x] EL-9c4a1 제어 wire/불변 광고 경로(E1758) — 실제 CPP 지역 포장/고정 필드·NUL·이름/포트·peer/광고 포트와 LanBattleRoutes를82입력의 전체 결과/예외 종류/변경 BYTE로 대조했다. 집중3/Node22 3·관련56·lint/전체 빌드·소유권/분리 통과. 제품 caller는 아직 연결하지 않았다. [근거](docs/elecpj-lan-lobby-wire-1758-20261205.md)
        - [x] EL-9c4a2 실제 TCP/MOD 합의(E1759) — 같은 Player/장기 owner/시계·별도 TCP/registry·Client 장부, 구성/전투 ID·명단/광고 포트·고정 Zone/ACK/drain·한 번 인계·거부/끊김/timeout/OS 반납을 연결했다. CPP 실제 loopback12사례/86상태의 전체 Player/요청/장부·집중17/Node22 17·관련71·lint/빌드·정기 Electron1,032 전체 통과. 제품 GUI caller는 c4b다. [근거](docs/elecpj-lan-battle-lobby-1759-20261205.md)
      - [ ] EL-9c4b 대기실 화면·진입 — `UberLan.inc`의 `OpenLanChoice`·`StartLanLobby`(host/join/주소 선택·Start 합의)와 편집 메뉴(`UberEditor.inc` connectLan) 진입. 완료 기준: 실제 두 창의 입장·로비 조작·시작 합의와 뒤 State7 인계.
  - [ ] EL-9d 메타 장면 — Native/ClientMeta* 단위. 완료 기준: 메타 장면 전환·표시 검사.
    - [ ] EL-9d1 메타 상태·화면 — `UberMeta.inc`·`NativeMetaScene`·`NativeMetaState`·`NativeMetaConnectedState`·`NativeMetaDisplay`·`NativeMetaGeometry`·`NativeMetaProjection`. 완료 기준: 메타 장면 진입·표시 검사.
    - [ ] EL-9d2 참가자·전투 목록 — `NativeMetaParticipant*`4·`NativeMetaBattle*`4·`ClientMetaBattle*`2·`ClientMetaPacketReceivers`. 완료 기준: 참가자/전투 생성·이동·삭제 수신 반영 검사.
    - [ ] EL-9d3 입력·그림·항해 — `ClientMetaObjectInput`·`ClientMetaPointerInput`·`ClientMetaSprite*`2·`ClientMetaPlayerMenu`·`NativeMetaObjectInput`·`NativeMetaPlayerMenu`·`NativeMetaSprite*`2·`NativeMetaSail`·`NativeMetaSailError`. 완료 기준: 메타 화면 입력·항해·오류 안내 검사.
    - d1~d3은 2026-12-04 정리 때 파일 이름으로 묶었다. 착수 때 호출 관계로 조정한다.
  - [ ] EL-9e 전투 시작·재접속·저장 — RawOrdinaryBattleStart·RawStateBattleStart·SavedState*(`SavedStateFiles`·`SavedStateFileWrite`)·RawSavedStateWrite·RawBattleReconnect·UberReconnect. 완료 기준: 전투 시작·재접속·상태 복구 검사.
    - [ ] EL-9e1 전투 시작 — `RawOrdinaryBattleStart`·`RawStateBattleStart`. 완료 기준: 대기실 시작 합의(EL-9c4) 뒤 일반/상태 전투 시작의 State·전송 관측이 cpppj와 같다.
    - [ ] EL-9e2 진행 상태 저장 — `SavedStateFiles`·`SavedStateFileWrite`·`RawSavedStateWrite`(읽기 `SavedStateFileRead`·`RawSavedStateRead`는 port). 완료 기준: 전투 중 저장 파일 바이트와 결과별 삭제/보존이 cpppj와 같다.
    - [ ] EL-9e3 재접속·LAN 복구 — `RawBattleReconnect`·`UberReconnect.inc`의 LAN 재접속 분기(단독 연결 감시는 webpj port; 2026-12-04 사용자 결정으로 elecpj 대응표 `[web-split]` 행을 두어 여기서 함수별로 판정)와 EL-9f2의 `LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`. 완료 기준: 끊긴 Client의 재접속·상태 복구 검사. 끝나면 EL-8b3a2b2c·c2를 잇는다.
  - [ ] EL-9f cpppj LAN 변경 반영 — 3.6절 LAN 10행 등의 elecpj 판정과 대응표 밖 LAN 신규 14파일. 완료 기준: 행별 elecpj 판정 기록.
    - [ ] EL-9f1 대응표 LAN 행 — E1511 LAN/TCP/재접속 10행(웹①)의 elecpj 판정을 해당 이식 단위 문서와 elecpj 대응표 note에 남긴다. 완료 기준: 10행 판정 기록.
    - [ ] EL-9f2 대응표 밖 LAN 신규 14파일 — 진행: `ModLanSnapshot`(E1700, `platform/ModLanConfig`와 함께)·`ModLanAdmission`(codec E1701·실제 TCP 정책 E1702). 남음: `ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`(EL-9e 복구와 함께). 완료 기준: 파일별 이식/판정 기록.
  - [ ] EL-9g 실물 검증 — 두 실행본 LAN 전투(사용자 확인)와 cpppj 교차 접속 결과.
    - [ ] EL-9g1 두 elecpj 실행본 LAN 전투 — 완료 기준: 사용자 확인 기록.
    - [ ] EL-9g2 cpppj 교차 접속 — E1721에서 elecpj LAN 호스트만 첫 bind부터 UDP reuse를 켰으므로(cpppj `SocketDevice`는 첫 bind 실패 뒤에만 설정) 서버/Client 선후 조합별로 확인한다. 완료 기준: 교차 접속 결과 기록(추가 확인).
      - **CP1446~1447 반영(2026-12-05):** cpppj 서버도 UDP 첫 bind부터 공유한다. CP1447은 실제 Native 발견·로그인 중 드러난 strict compact 지연 복제 문제도 E1713과 같은 제한으로 수정했다. CPP 교차 접속은 이 두 수정이 들어간 R.exe/Netstorm.exe를 기준으로 한다([CP1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)).
      - [x] **EL-CP1447-META 메타 그림 삭제 대조(E1731).** COMMON_PAIRS 대신 기존 E1215 `RawCampaignSessionDeletion.commonOnly`가 VT50c9f0의 가상 삭제/공통 Pre/Post를 처리한다. 실제108 생성자의 같은 VT에 TYPE108/109/161 고정 입력을 주어 원래 Pre/Post·같은 Pool/SID 반납·freeCount/깊이0을 확인했다. 기준의 ‘기존 다른 경로로 이미 처리함’으로 판정하고 중복 쌍 추가는 하지 않는다. 웹/EL 관련 검사 통과. 실제 메타 장면 접속·종료0은 EL-9d/g의 앱 수명 검사에 남긴다. [근거](docs/webpj-cpp1447-audit-1731-20261205.md)
      - 2026-12-04 Winsock 직접 관측(창 없음, Python 소켓): cpppj 서버 방식(첫 bind 무공유, 실패 뒤 공유)으로 먼저 연 UDP 포트에 cpppj Client 방식(처음부터 공유)으로 bind하면 10013, 재시도도 10048로 실패하고, 서버가 처음부터 공유하면 성공한다. Client가 먼저 열면 서버 방식은 첫 bind 실패 뒤 재시도로 성공한다. cpppj Client의 서버 찾기도 R.exe와 같은 `rootServerBroadcastPort`에 bind하므로(`MetaConnectionRuntime.cpp` 213행), 같은 PC에서 R.exe를 먼저 띄운 뒤 서버 찾기를 하면 cpppj도 Windows 10/11에서 실패한다. elecpj를 cpppj 방식으로 되돌리면 같은 실패가 생기므로 E1721 정책을 유지한다. 사용자 결정으로 cpppj도 UDP 첫 bind부터 공유하도록 고치며([D-EL-6](#el-decisions)·[CP-UDPREUSE-1~2](LEFT_JOBS.md#lan-udp-reuse)), 이 항목의 교차 접속 확인은 CP 수정 뒤 R.exe 선기동/elecpj 선기동 두 순서를 모두 본다.
  - 미배정 대응표 행(E1741): mp todo51행 중 위 c~e 목록에 이름이 없는14행 — `HtmlZsend`·`HudNsInfoMeta`·`HudPlayerButtonDraw`·`NativeBattleInfoInput`·`NativeBattleInfoMenus`·`NativeCameraRig`·`NativeIslandRig`·`NativeJoinTestBattle`·`NativeNsInfoInput`·`NativePlayerInfoInput`·`NativeSpring3d`·`RawNsInfoContext.h`·`RawBattleOptionMutation`·`RawBattleOptionText`. 착수 때 호출 관계로 c~e에 배정한다. 이전17행 중 ClientChallengeImages/RawChallengeLoginReply/RawChallengeState는 E1734·1736·1739에 완료·배정됐으므로 목록에서 뺐다. ClientChallengeGlobals/NativeFortPreparation도 c3b에서 port로 마감했다.
- [ ] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 완료 기준: 건별 판정·수정 기록.
  - [ ] EL-10a Edit·UCM 5건(EL-8 뒤) — NB07 새 맵 이름 중복·NB08 User Made Campaign 목록·NB14 MP fort를 Edit로 여는 필터·NB24 UCM 긴 제목·NB33 아이스 타워 섬 삭제. 완료 기준: 건별 재현/수정 검사.
    - [ ] EL-10a1 NB07 새 맵 이름 중복 — E1588이 중복 이름에 NameRequired Tell을 띄우고 같은 입력 창으로 돌린다. 완료 기준: 건별 판정 기록.
    - [ ] EL-10a2 NB08 User Made Campaign 목록 — 완료 기준: 목록 표시 재현/수정 검사.
    - [ ] EL-10a3 NB14 MP fort를 Edit로 여는 필터 — 완료 기준: 목록/열기 거부 검사.
    - [ ] EL-10a4 NB24 UCM 긴 제목 — 완료 기준: 긴 제목 표시 오류 없음 검사.
    - [ ] EL-10a5 NB33 아이스 타워 섬 삭제 — 선행 EL-8b4c3은 E1618에서 원본 범위(섬 전체 삭제 없음, 개별 지형 Ctrl 우클릭 삭제)로 마감됐으므로 재현 경로를 다시 정한다. 완료 기준: 섬 삭제 재현/수정 검사.
  - [ ] EL-10b 멀티 8건(EL-9 뒤) — NB09 길드 태그 메뉴·NB12 Battlemaster 시작 중 입력·NB15~17 원격 애시드 바리케이드/벌프 줍기·내려놓기·NB30 호스트 종료 시 fort 보존·NB31 존/해상도 재시작 로그인 잔류·NB34 원격 HP 표시. 완료 기준: 건별 재현/수정 검사. [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md)
    - [ ] EL-10b1 NB09 길드 태그 메뉴 — 완료 기준: 최대 길이를 넘는 태그 우클릭에도 오류 없음 검사.
    - [ ] EL-10b2 NB12 Battlemaster 시작 중 입력 — 완료 기준: 입력 중 시작돼도 게임에서 즉시 나가지 않음 검사.
    - [ ] EL-10b3 NB15 원격 애시드 바리케이드 회전 — 완료 기준: 원격 Client의 회전 반영 검사.
    - [ ] EL-10b4 NB16 원격 벌프 줍기 — 완료 기준: 원격 Client의 줍기 반영 검사.
    - [ ] EL-10b5 NB17 원격 벌프 내려놓기 — 완료 기준: 원격 Client의 내려놓기 반영 검사.
    - [ ] EL-10b6 NB30 호스트 종료 시 fort 보존 — 완료 기준: 모든 fort 적재 전 호스트가 끝나도 fort 자료·통계가 보존되는지 검사.
    - [ ] EL-10b7 NB31 해상도 재시작 뒤 로그인 잔류 — 공식 존은 폐기됐으므로 로컬 서버 기준으로 재현 경로를 정한다. 완료 기준: 재현/수정 검사 또는 해당 없음 판정 기록(2026-12-04 사용자 확인).
    - [ ] EL-10b8 NB34 원격 HP 표시 — 완료 기준: 원격 Client의 HP(특히 Whirlibase)가 전체로 되돌아 보이지 않음 검사.
- [ ] **EL-11 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - 완료: EL-11a 패키징 도구·배치(E1523, 고정 도구·`Netstorm.exe` 11.01·원본 PE 아이콘·자산509개·외장 fonts·Windows x64 실제 실행) · EL-11b1 Windows x64 bat(E1525, 입력/취소·한글/공백 경로 ZIP·압축 해제 실제 실행) · EL-11b2 Windows ARM64 bat(E1525, ZIP 생성·PE0xaa64 정적 검사) · EL-11e favicon·창 아이콘(E1524, 응답 바이트 동일·창16/32픽셀 차이0). [a](docs/elecpj-packaging-20261201.md) · [b1·b2](docs/elecpj-windows-distribution-20261201.md) · [e](docs/elecpj-icons-20261201.md)
  - [ ] EL-11b Windows x64·ARM64 bat — b1·b2 완료, ARM64 실제 실행 b3는 남음.
    - [ ] EL-11b3 Windows ARM64 실제 실행 — ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인.
  - [ ] EL-11c 리눅스 x64·ARM64 sh — ZIP의 `chrome-sandbox` 권한 손실·비특권 user namespace 제한 대응과 창 아이콘 실제 표시(EL-11e 후속) 포함.
    - [ ] EL-11c1 리눅스 x64 sh — 완료 기준: 매개변수·저장 위치 입력·빈 값 취소 규칙과 ZIP 생성, 압축 해제 후 실행 확인.
    - [ ] EL-11c2 리눅스 ARM64 sh — 완료 기준: ZIP 생성과 ARM64 장치 실행 확인.
    - [ ] EL-11c3 sandbox·아이콘 — ZIP의 `chrome-sandbox` 권한 손실·비특권 user namespace 제한 대응과 창 아이콘 실제 표시. 완료 기준: 압축 해제본 실행 오류 없음과 아이콘 확인.
  - [ ] EL-11d 맥 arm64 sh — macOS에서 실행, ad-hoc 서명, 앱 아이콘 실제 표시(EL-11e 후속).
- [ ] **EL-12 보안·외부 접속.** CSP(모드 iframe·Worker 호환), 창 이동/새 창 차단 검증, 권한 목록, 외부 접속 문서(AGENTS 외부 접속 규칙). 완료 기준: 검사와 문서.
  - [ ] EL-12a CSP — `elecpj/app/index.html`에 모드 iframe·Worker와 호환되는 정책. 완료 기준: 모드·게임 실행 중 CSP 위반0.
  - [ ] EL-12b 탐색·권한 — `will-navigate`·`setWindowOpenHandler` 차단과 권한4종(`fullscreen`·`pointerLock`·`clipboard-read`·`clipboard-sanitized-write`)의 출처별 검사. 완료 기준: 차단/허용 시험.
  - [ ] EL-12c 외부 접속 문서 — 로컬 서버 접속 외 외부 접속 기능(세 링크 프로토콜, EL-7 CDP/MCP 로컬 한정, E1703 LAN 이름 조회의 OS resolver 사용 — [기록](docs/elecpj-lan-name-external-access-1703-20261204.md))을 문서화. 완료 기준: 문서와 정적 감사.
- [ ] **EL-13 문서·기술 도움말.** Netstorm.exe 외 실행 파일 여부·사용법, README 공통 상태(일괄 갱신 때). host판정의 TechnicalHelp2는 임의 외부 실행기 대신 앱 내부 기술 정보/도움말로 대체한다. 완료 기준: 기능·사용법·문서 갱신.
  - [ ] EL-13a 실행 파일·도구 사용법 — Netstorm.exe 외 실행 파일 유무(로컬 서버는 내장)와 `elecpj/tools` 검사 도구 사용법. 완료 기준: 사용법 문서.
  - [x] EL-13b elecpj README 현행화(E1722, 2026-12-05) — 실제 `main/`·preload 제공 API·`src/editor`·`src/host`·`src/network`·`src/platform`·`src/root`·tools와 package 명령을 대조해 폴더 구조·빌드 명령·현재 기능 경계를 갱신했다. `npm --prefix elecpj run lint`와 `git diff --check` 통과. 코드와 실행 동작은 바꾸지 않았다. 현재 단계 줄은 이후에도 단위·README 최신화 때 갱신한다. [README](elecpj/README.md)
  - [ ] EL-13c 기술 도움말 — host 판정의 TechnicalHelp2를 앱 내부 기술 정보/도움말로 대체. 완료 기준: 기능과 검사.

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **D-EL-6 확정(2026-12-04 사용자 결정): LAN 서버 UDP는 첫 bind부터 공유한다.** 사용자가 "cpppj 방식(첫 bind 실패 뒤에만 공유)으로 elecpj 구현이 가능하면 elecpj를 고친다"고 했다. 직접 관측 결과 cpppj 방식은 같은 PC에서 서버를 먼저 연 뒤 Client가 서버 찾기를 하면 Windows 10/11에서 10013으로 실패하며, cpppj 자신도 같은 조합에서 실패한다(7.4 EL-9g2 하위 관측). 그래서 elecpj는 E1721 정책(LAN 서버만 첫 bind부터 공유)을 유지하고, 사용자 결정으로 cpppj `root/SocketDevice.cpp`도 UDP 첫 bind부터 공유하도록 고치는 일을 cpppj 다음 작업으로 등록했다([CP-UDPREUSE-1~2](LEFT_JOBS.md#lan-udp-reuse)). EL 코드 변경은 없고, CP 수정 뒤 교차 접속을 EL-9g2에서 확인한다.
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가한다.** webpj에서는 단독 연결 감시만 port라 원천에서 빠졌던 단위를 `port-map-seed.mjs`의 분할 단위 원천(`WEB_SPLIT_UNITS`, `[web-split]`)으로 더했다(211행, mp todo). LAN 재접속 분기는 EL-9e3에서 함수별로 판정한다.
- **EL-10b7 완료 기준 확정(2026-12-04 사용자 확인):** 공식 존 서버 대신 로컬 서버로 재현 경로를 정하고, "해당 없음" 판정 기록도 완료로 인정한다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정·AGENTS 반영(2026-12-01): webpj는 Google Fonts CDN, elecpj는 배포판 `fonts/`의 웹폰트만.** elecpj는 오프라인에서도 써야 하므로 사용하는 글꼴을 모두 배포판 `fonts/`에 두고 CDN을 쓰지 않는다. 사용자 결정 뒤 AGENTS `309ffd034`가 공통 글꼴 줄을 같은 내용으로 고쳐 문구 충돌이 해소됐다. E1508의 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf` FontFace 적재와 E1523 외장 fonts 배치가 이와 맞고, 다른 OS 배포(EL-11c·d)도 같은 글꼴을 동봉한다. webpj 쪽 문구 변화는 3.5절 결정 대기다.
- **D-EL-5 확정(2026-12-02 사용자 결정): 첫 Edit 로딩창을 elecpj 재개 첫 작업으로 한다.** 로딩창을 메뉴 처리 중에도 띄우는 공유 소스 부분은 webpj 작업(EL-EDLOAD-0)으로 먼저 하고, EL-EDLOAD-1~2 뒤 EL-8b4b2b2b로 재개한다. Edit 목록의 두 열 배치는 원본과 같다(사용자 확인). [7.4](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** `3d4fe4701`로 주석 규칙·작업 전 읽을 문서·진행 요약·디컴파일 불필요·favicon 대상에 elecpj가 들어갔다. ‘Netstorm.exe 외 실행 파일 사용법 문서화’ 대상이 cpppj·dotnetpj뿐인 것은 의도다: Electron에서는 R.exe 같은 별도 실행 파일을 만들 수 없어 로컬 서버를 본 게임에 내장하므로 elecpj는 `Netstorm.exe` 외 실행 파일을 만들지 않는다(EL-9a 로컬 서버도 게임 안). 버전 표기 줄의 `wepbj` 오타는 사용자가 고쳤다(`4b9eb5a34`). 배포 스크립트 규칙은 elecpj 항목이 cpppj·dotnetpj 규칙을 따른다고 적어 해결됐다.

## 8. 정리 기록

**2026-12-04 2차 정리(E1721 뒤, 작업 세션 정지 상태).** 정리 직전 전문을 [E1721 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721)에 바이트 수(139,122)·SHA-256과 함께 보관했다. 직전 정리 `5f6ade2e8` 뒤 74커밋(WB 17: E1705~E1721, DN 57, CP 0)을 반영했다. 형식 밖 커밋·Git에 들어간 산출물은 없었고(새 파일은 CPP 관측 도구·fixture와 `.gitattributes` 줄바꿈 고정) AGENTS 변경도 없으며 7.1 요약은 현행과 맞다. 대응표 재실행은 webpj 판정 필요0·대응표 밖48파일, elecpj 210행 원천 일치·base 뒤 대표 cpp1행/헤더9행(표기 차이, 3.6절)이고 웹 번들 신선도 시험도 통과했다.
- **옮긴 것:** 0.1 상태·재개 전 확인의 끝난 문장과 2026-12-02~03 재개·중지 행 상세·디스크 정리 후보 문단, 기준 값과 전체 회귀 주기의 차수 나열, 완료 이력의 E1542~E1602 단위별 줄, 7.4의 끝난 세부 체크(EL-5a1a·EL-8f·EL-9b5d3·b6·b7·EL-9c1·c2·c3a1)와 끝난 EL-8b2d·EL-8b4c·EL-EDLOAD 세부 문장 상세(→ 단위·근거 요약 줄), 8절 E1704 뒤 기록.
- **[x]로 바꾼 것:** 없음. 단계 머리글(webpj 8단계 8/9, elecpj 상위 5/14)은 그대로다.
- **정리 직후 사용자 결정(2026-12-04):** `UberReconnect.inc` 대응표 추가(D-EL-7, 211행)·EL-10b7 완료 기준 확정, UDP 포트 공유 시점은 cpppj도 Windows 10/11에서 같은 조합에 실패함을 관측해 elecpj를 유지하고, 사용자 결정으로 cpppj 수정을 다음 작업 CP-UDPREUSE-1~2로 등록(D-EL-6 확정).
- **바로잡은 것:** 정기 웹 Node26 차수에 빠진 E1708(7,143) 보충, 0.1 미완성의 끝난 EL-9b5d3 제거, 7.2 대응표 집계(E1716 → E1721 뒤), 7.3 EL-5·8·9 상태, EL-9 미배정 mp todo 20→17행, Electron 번들 크기(E1721), EL-13b README 기준 단위·`main/` 파일 수(37→39), 3.6 헤더 표기 차이 7→9행.
- **나눈 것:** EL-9c4 → a·b, EL-9e → e1~e3, EL-9g → g1·g2, EL-10b → b1~b8, EL-11c → c1~c3.

**이전 정리.** 2026-12-04 E1704 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1704), `5f6ade2e8`)·2026-12-03 E1662 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261203-through-wb04-e1662), `5889beb5c`·`d72d55207`)·2026-12-02 E1602 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602), `90c4ea270`·`adaed26a4`)·E1541 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1541), `9f763bd07`)·2026-12-01 E1520 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520))·E1505 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj))·2026-11-30([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4))·2026-11-29 E1504 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504))·E1488 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488))·2026-11-27 정리1381([E1380 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380), [정리/검증 근거](docs/handoff-cleanup-1381-20261127.md))와 그 앞의 기록은 보관본의 날짜별 원문 7·8절에서 확인한다. AGENTS.md 기준은 `faecb9cb`(15차)·`2c8ca3bf`(글꼴)·`d047bf9a`(실행 파일 아이콘)·`11b16b77`(favicon)·`1fc63cb1`(정리 규칙)·`33aae129`(4차 와이드·8차 FSR)·`5920ad91b`(elecpj 신설)·`3d4fe4701`(elecpj 보완)·`29286ba26`(elecpj 4차 MCP)·`4b9eb5a34`(버전 줄 오타)·`309ffd034`(글꼴 문구)까지 반영했다. 그 뒤 `407527a9a`·`e831e3a09`·`b597a149e`는 dotnetpj 16차라 WB 변화가 없다. 2026-12-04 2차 정리 시점까지 AGENTS.md 변경은 없다(마지막 `309ffd034`).
