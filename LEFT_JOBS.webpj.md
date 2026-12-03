# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

webpj(웹 판)와 elecpj(Electron 판, 2026-12-01 신설)의 진행 상황·남은 단계·유효한 결정을 기록한다. AGENTS.md에 따라 두 프로젝트는 이 문서를 함께 쓰고 커밋 코드는 둘 다 WB다. 단위별 구현과 검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`, [webpj 대응표](webpj/PORT_MAP.tsv)·[elecpj 대응표](elecpj/PORT_MAP.tsv)에 있다. 지난 인계 원문은 보관 문서 끝의 최신 [2026-12-02 E1602 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602)과 그 앞의 [E1541 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1541)·[E1520 뒤](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520)·[E1505 뒤 elecpj 신설](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj)·[2026-11-30](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4)·[E1504](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504)·[E1488](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488)·[E1380](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) 정리 전 전문, 보관 문서 머리의 [E1339 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261126-through-wb04-e1339)부터 이어지는 날짜별 보관본을 참조한다. 공통 사항과 cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)를 따른다.

**읽는 순서:** 0.1(현재 값·다음 작업) → 0.2(webpj 단계 진행판) → [7절 elecpj](#elecpj) → 3.1(webpj 단계별 항목) → 0.5(단위 착수·종료 절차) → 필요할 때 나머지 절. 진행 요약을 요청받으면 webpj·elecpj 각각 0.1의 **실행·플레이**와 **원본과의 동일성** 두 항목으로 답한다(AGENTS.md).

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-03 E1662 마감·사용자 요청 일시 정지)

**이번 재개 작업 기록(2026-12-03 사용자 goal):** E1638 뒤의 일시 중지를 해제하고 E1639 UDP/Select/이전부터 남은 작업을 단위별 구현·검증·문서 갱신·로컬 커밋한다. HJOW-Athlon·H: 여유 약15.5GiB를 확인했다. 다른 세션의 dotnetpj 변경과 E1640용 NetworkPump 초안은 보존한다. 실제 공격/포획/희생/승리는 캠페인1-1~1-5·스커미시의 아군 AI만 허용하며 다른 스테이지는 사용자 확인으로 남긴다. 단순 진입·대기·생산·건설 검사는 진행한다. 물리 환경·모국어 사람 검수·DN 모딩 결과 대기도 새 근거 없이 완료로 바꾸지 않는다.

**일시 정지 지시(2026-12-03):** 사용자 요청에 따라 진행 중이던 E1658~E1662를 검증·문서·각 로컬 커밋으로 마쳤다. 실행 중이던 전체 검사도 모두 종료했다. 이 인수인계 커밋 뒤 목표를 paused로 전환하며 신규 이식/검사는 시작하지 않는다. 전체 잔여 목표가 완료된 것은 아니다.

**최신 완료(E1662):** CCh 참가자 생성 후속·전투 버전/master·삭제와 실제 Root17h/종료 부모를 연결했다. 집중6/통합16·Electron582/582·lint 통과([근거](docs/elecpj-root-challenge-participants-1662-20261203.md)). E1658~E1662는 각각 `553fe0e7d`·`45f050086`·`5cf6701a1`·`9ed3e480d`·`5ac0ab28d`로 커밋했다. 정기 웹 E1656 Node26도7,143/7,143(1375.518초) 통과했다. 실제 Runtime 전체/최종 OS/앱 서버·로비/LAN 전투는 후속이다. 검증 중 WWW/웹 번들 고정은 해제했으며 이번 단위에서 웹 소스/번들은 수정하지 않았다.

**단위별 마감(E1640~E1643):** E1641 `2995b46eb`·E1642 `7e322ae24`·E1643 `9340fb5d8`를 각 문서/대응표 갱신 뒤 별도 커밋했다. Node22가 끝나 E1640 NetworkPump도 마감한다. 정기 웹 Node26 7,143/7,143→Node22 7,143/7,143, Electron은 단위별472/475/484로 모두 실패·취소·미실행0이다. 실제 Root 서버/로비/앱 기동은 후속이다.

**이번 마감(2026-12-03 E1639 EL-9a2c2):** 실제 UDP·세64칸 Select·동일 native/토큰 소유권 이전·CCh 플래그/peer·Native close를 연결했다. 실제 루프백17/17·Electron464/464(485.275초)·lint·대응표/경계 통과([근거](docs/elecpj-root-udp-select-1639-20261203.md)). SocketDevice는 Node OS 경계의 adapt이며 실제 Root 서버/로비/앱 기동은 후속이다. E1640 NetworkPump 초안 대조에서 슬롯0의 JS -0을 정수0으로 고쳤고 집중8/8·lint까지 확인했다. 해당 초안/검사는 다음 단위에서 따로 마감하며 정기 웹 Node26 전체 회귀를 시작했다.

**직전 일시 중지(2026-12-03 사용자 요청, 현재는 재개):** 당시 진행 중인 E1638까지만 마감하고 문서 반영·로컬 커밋 후 목표를 일시 중지했다. 현재 goal에서 재개해 E1639와 NetworkPump 초안 대조/검증을 마쳤다. 다른 세션의 dotnetpj 변경은 그대로 둔다.

**직전 중단(2026-12-03 사용자 요청, 현재는 재개):** 디스크 여유 부족으로 사용자가 긴급 중단하고 webpj·elecpj의 불필요한 폴더 목록을 요청했다. goal은 일시 중지했으며 기능 작업·빌드·게임 실행을 재개하지 않는다. 조사 시 H: 여유는7.42GiB이고 관련 실행 프로세스는 없었다. 파일 삭제는 하지 않았다. 마지막 완료 단위/커밋은 E1627 `beaa38324`다. E1628의 제품 이어 설치·Player callback·Fort 메뉴 음악 변경4파일, 새 집중 검사와 작업 문서는 미완료 상태로 보존한다. 집중2/2(73.221초) 뒤 전투 음악 시작 금지 assertion을 추가했고, 최종 renderer/host 빌드는 각각72.861/9.816초에 성공했다. 추가 assertion 이후 집중 재검사·lint·Electron 전체·실제 창·정기 웹 Node26 전체·마감 문서/대응표/커밋은 아직 수행하지 않았다. 재개 시 이 범위부터 확인한다.

**디스크 정리 후보 실측(2026-12-03, 파일 논리 크기·정션 대상 제외):** `elecpj/out`은17.95GiB이며 아래 첫4묶음만 합계11.953GiB다. 모두 Git 미추적 패키지/임시 복사본이고 패키징 도구로 재생성할 수 있다. 전체 `out`에는 검증 증거·시험용 저장 자료도 있으므로 일괄 삭제 대상으로 잡지 않는다.

| 후보 경로 | 용량 | 용도 |
| --- | ---: | --- |
| `elecpj/out/packages` | 5.874GiB | 이전 패키지 빌드11개 |
| `elecpj/out/package-*` | 2.311GiB | 패키징 임시 준비 폴더16개 |
| `elecpj/out/e1605-package`, `e1606-package`, `e1606-package-final`, `e1606-product-package`, `e1606-verified-package` | 2.702GiB | 첫 Edit 로딩 검사용 패키지 복사본5개 |
| `elecpj/out/e1525-unzip-x64`, `e1525-unzip-arm64` | 1.065GiB | 배포 ZIP 압축 해제 시험2개 |
| `webpj/test-results-e1074`, `test-results-e1079`, `test-results-e1079c`, `test-results`, `playwright-report` | 61.4MiB | 이전 Playwright 보고서/산출물 |
| `elecpj/node_modules`, `webpj/node_modules` | 466.9MiB | 선택 후보. 삭제 후 각 프로젝트에서 `npm ci`로 다시 설치해야 함 |

`webpj/extracted`(2.162GiB)는 검증 기준/오라클 자료이므로 보존을 권한다. `webpj/www`와 추적 번들·소스·시험·미완료 E1628 파일도 보존한다. `elecpj/out/e1626-live-return`과 `elecpj/out/e1625-live-scenario-test/UserData/ElectronProfile`은 C: 임시 경로를 향한 정션이며 위 H: 용량에서 제외했다. 이번 조사는 목록 작성만 수행했다.

**작업 재개(2026-12-03 사용자 goal 재설정):** 디스크 공간 긴급 중단/goal 해제 뒤 사용자가 전체 목표를 다시 활성화했다. H: 여유 약7.33GB를 확인하고 E1627 미완료 변경부터 재개한다. 재개 당시 마지막 완료 커밋은 E1626 `cea5c2b5e`이며, E1627에서 비편집 Fort의 준비 대여/State1·2·6/HUD·최종 공개/실제 수신 계약을 마쳤다. 중단 때의 지형 삭제 바인더 오류는 실제 편집 모드에서만 해당 전용 바인더를 설치하도록 고쳐 해소했다. 원본/CD·기존 분석 자료와 다른 세션의 dotnetpj 파일을 변경하지 않는다.

**작업 재개(2026-12-03 사용자 goal):** E1624 뒤 일시 중지를 해제하고 E1625 EL-8e4부터 잔여 작업을 단위별 구현·검증·문서 갱신·로컬 커밋으로 이어 간다. 공격/포획/희생/승리의 자동 재현 범위는 캠페인1-1~1-5·스커미시의 아군 AI로 제한하며, 그 밖의 단순 진입·대기·생산·건설 검사는 진행한다.

**직전 마감(2026-12-03 E1629 EL-8b3a2e1):** 현재 Guide의 한 슬롯 Fort 요청 작성기와 실제 Session Subscriber의 Config/NUL·현재 Template/handle/ID·저장/Notify를 연결했다. 원본 요청144+기존 Subscriber54관측·집중6·실제 작업본 저장/원본 보존·Electron404/404·lint/빌드/경계가 통과했다([근거](docs/elecpj-guide-fort-request-1629-20261203.md)). 현재 Guide 소유권/요청 교체·부분 Fort의 State7 인계(E1630)와 제목42(E1631)는 다음이다. E1628은 `d9d4e10b8`로 마감했고 정기 웹 Node26 7,137/7,137을 통과했다.

**직전 마감(2026-12-03 E1626 EL-8b3a2c1):** 결과 음악/잠금·cleanup 뒤 메뉴 감독 유지·새 전투 인계·늦은 해독 보호와 기본 사용자 checkpoint 삭제를 연결했다. 관련24·State1·Electron397/397·Chromium 고정 시각4/4·웹 번들 신선도/분리3/3·양쪽 lint/빌드/경계를 통과했다([근거](docs/elecpj-native-result-music-1626-20261203.md)). LAN 복구 기록 삭제는c2/EL-9e 뒤이며 다음은E1627 특별 복귀의 Tell/다른 Fort·Guide/제목42다.

**직전 마감(2026-12-03 E1625 EL-8e4):** 같은 Scenario owner의 보류 변경을 snapshot 뒤/Guide 생성 전에 저장하고 충돌 시 기존 Editor에서 재시도한다. 실제 창에서 SP9876·기술·한글 AI/자본3210/행동 간격99·동맹14·브리핑 편집/저장/재열기·CPP 저장 바이트 일치와 Test Battle 시작·자연90프레임을 확인했다. 집중4·Electron394/394·lint/빌드/대응표/경계를 통과했다([근거](docs/elecpj-editor-scenario-test-1625-20261203.md)). 다음은 특별 복귀이며 LAN 의존분은 EL-9 뒤에 연결한다.

**직전 마감(2026-12-03 E1624):** 실제 Edit ▸ Scenario에서 초기 SP·기술·한글 AI 이름·동맹·브리핑을 편집/저장/재열기했다. 같은 입력의 CPP 저장 파일과 전체 바이트가 일치하고 입력/IME 복원·영문 로컬 갈무리·스크롤 손잡이 클립도 확인했다. 집중 앱2·위젯9·Electron392/392·정기 웹 Node26/22 각각7,135/7,135·lint/빌드/경계가 통과했다([근거](docs/elecpj-editor-scenario-product-1624-20261203.md)). 다음 EL-8e4는 이번 goal에서 재개했다.

**전체 작업 재개(2026-12-03 사용자 goal):** E1614까지의 일시 중지를 해제하고 남은 작업을 단위별 구현·검증·문서 갱신·로컬 커밋으로 이어 간다. E1615 창·E1616 실제 드롭·E1617 추가 섬 저장·E1618 개별 지형 삭제/재생성 범위는 완료했다. 섬 편집은 사용자 확인에 따라 원본 동작 범위로 마감했고 Test Battle 진입/편집 복귀(E1619·E1620)도 완료했다. 시나리오 모델(E1621)·컨트롤러(E1622)·입력 모달(E1623)·앱 편집/저장 재열기(E1624)를 마쳤고 이번 goal에서 Test Battle 편집 값 반영을 재개했다. 정기 웹 Node26→Node22는 각각7,135건 통과했다. 캠페인1-1~1-5·스커미시의 공격/포획/희생/승리는 아군 AI 방식으로 검사할 수 있고 그 밖의 스테이지는 사용자 직접 확인으로 남긴다. 단순 진입·대기·생산·건설은 진행한다. 물리 환경·사람 검수·자료 대기를 완료로 바꾸지 않는다.

**별도 제보 수정 E1611(2026-12-02 완료):** 캠페인3-3 아크 스파이어가 워크샾 파괴 뒤 생성된 TYPE70의0×0 중심을 읽을 때 나는 예외를 cpppj와 webpj 양쪽 실제 Session에서 재현·수정했다. 자연150초·집중82·실제 브라우저 Dude 빔/정기 연속 진행1·고정 시각4·Electron357 통과, 양쪽 번들 재생성. [원인/전후 검사/CPP1444](docs/arc-spire-zero-footprint-20261202.md). 당시 재개 지점이던 E1612 섬 그림·Session은 이번 마감에서 완료했다.

**이전 전체 작업 요청(2026-12-02):** 잔여 작업을 단위별로 구현·검증·문서화·커밋한다. E1604~E1606 첫 Edit 로딩창·E1607 다리 외 TYPE 메뉴·E1608 공유 취득 부모·E1609 실제 F8 취득/이동/저장·E1610 섬 창 배치/입력 부모를 마쳤다([최근 근거](docs/elecpj-editor-island-layout-1610-20261202.md)). 다음은 E1612 EL-8b4c1b 실제 지형 그림·Session이다. 2026-12-02 사용자가 현재 단위 마무리 뒤 일시 중지를 요청했으며 E1610 배치·입력 부모의 검사/문서/로컬 커밋까지 완료한 뒤 중지한다. 캠페인1-1~1-5·스커미시에서만 아군 AI 공격/포획/희생/승리를 자동 검사하며 나머지는 사용자 확인으로 남긴다. 단순 진입·대기·생산·건설은 진행한다. E1608 Node26→Node22 각7,132건을 마쳤고 E1612 Node26 7,135/7,135를 마쳤으며 E1616 정기 Node26→Node22는 각각7,135/7,135 통과했다. 원본/AGENTS/README 개요 불변·push 없음.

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
  - **Edit(E1526~E1624):** 메인 메뉴 Edit가 기존 폴더와 사용자 `CustomMaps`의 무제한 맵 목록을 50행 두 열 스크롤로 보여 준다(실제 배포 503개). 목록에서 기존 맵(TEST01)과 새 이름 맵을 실제 편집 World(State1/4)로 열고(E1585·E1588), Edit ▸ Save as 저장/재열기(E1589·E1590)·Game ▸ Main Menu 복귀(E1592)·최근 저장 질문의 No 삭제(E1593~E1596)·다리 전체/개별 품질·일반/Ctrl 좌클릭·SetOwner·Destroy(E1597~E1601)가 실제 마우스로 동작한다. 저장본은 cpppj와 양방향으로 열린다(E1602). E1606은 첫 이관 중 기존 로딩창/4파일 진행률·오류/재시작 정리를 연결했다. E1607은 다른 TYPE 메뉴·우클릭 선택/owner 전처리·소유자 변경/삭제와 저장본 보존을 확인했다. E1608은 기존 공유 취득 부모를 같은 설치 Session 커서에 연결했다. E1609는 실제 F8 취득/이동/배치·저장을 확인했고 E1612~E1614는 섬 그림·Session과 입력/판정 부모를 마쳤다. E1615는 실제 섬 창/21개 후보·Done/재열기를 연결했다. E1616은 실제 드롭·지형/Population·Graph·Territory 저장과 충돌 거부를 확인했다. E1618은 개별 지형 삭제 오류를 수정하고 저장 시 원문 지형 재생성을 확인했다. 전체 섬 이동/삭제 신규 확장은 사용자 확인으로 요구하지 않는다. E1619는 TEST01/신규 맵의 Test Battle 진입·시작을 확인했다. E1620은 두 맵의 편집 복귀·저장 재열기까지 확인했다. E1624는 실제 Scenario의 SP/기술·한글 AI/동맹·브리핑 편집·저장 재열기/CPP 바이트 동일을 확인했다. E1625에서 Test Battle 편집 값 반영도 확인했다. 특별 복귀·Yes 재접속은 후속이다([7.4절](#elecpj-board)).
  - **미완성:** 다중 모니터 물리 확인(EL-5c3)·업스케일(EL-6)·MCP(EL-7)·특별 복귀(EL-8b3)·LAN/로컬 서버(EL-9)·10차 버그(EL-10)·ARM64 실제 실행/리눅스·맥 배포(EL-11b3·c·d)·CSP 등 보안 검사(EL-12)·문서(EL-13).
- **elecpj 원본과의 동일성:** 게임 코어는 webpj의 L2·L3 판정을 공유한다(플랫폼 주입 뒤 웹 기본값 L2 세 화면비0픽셀 E1508, Electron 두 실행의 90/130프레임 화면·덤프 동일 E1516). cpppj와 직접 맞춘 것은 `options.cfg` 왕복(E1513)·해상도 표(E1520)·로그 규칙(E1517)·전체화면 설정 왕복(E1521)이고, Edit 부모 대부분은 원본 x86 관측 입력으로 대조했다(E1527·E1530~E1533·E1535·E1537~E1539). Fort 파일 cpppj 양방향 교차 열기는E1602에서 전체7,269자산/896다리로 확인했다(EL-8c2). Electron 창의 cpppj 정지 시각 L2 픽셀 대조는 후속이다.
- **기준 값(2026-12-03 E1662 마감·사용자 요청 일시 중지)**
  - **마지막 완료 단위:** E1662 CCh 참가자/master/삭제. 집중6/통합16·Electron582·lint·대응표/경계 통과([근거](docs/elecpj-root-challenge-participants-1662-20261203.md)). 재개 후 E1663 ChallengePeriodic 등 남은 CCh 본문부터 진행한다.
  - **최신 cpppj:** 제품1444·최신 ZIP1431(제품1428, 이후 수정 미포함). 웹 고정 기준선 `225553df`(제품1313)·기존 오라클은 유지한다. E1603은 CP1443 표시5행②(base `329d2ac69`), CP1438/1439 UberGump Edit 계측/로딩은 웹①·Electron EL-EDLOAD③(base `d46d19343`)로 판정했다. CP1444의0×0 수정은 E1611에 반영했다. 웹 추가 판정 필요0이며 LAN은 EL-9f에 남는다([3.6](#cpp-delta)).
  - **운영 번들·자료:** `www/dist/netstorm.bundle.js` 5,917,430바이트(E1631 재빌드, 크기 관문9,900,000바이트), Electron 번들6,198,725바이트(E1632 재빌드, Git 제외), 공개 자산 매니페스트510파일(RGB BMP 추가), fixture manifest1,340항목.
  - **작업 지시(2026-12-03 일시 중지 요청):** 진행 중이던 E1658~E1662의 검사·문서·각 커밋과 최종 인수인계를 마친 뒤 목표를 일시 중지한다. 재개 시 이 문서의 잔여 작업을 단위별로 진행한다. 포획/희생·특정 적 공격·승리는 캠페인1-1~1-5·스커미시의 아군 AI만 허용하고 나머지는 사용자 직접 확인으로 남긴다. 단순 진입·대기·생산·건설은 진행할 수 있다. 사람/물리/외부 자료 대기는 새 근거 없이 완료로 바꾸지 않는다.
  - **모딩 진행 범위:** WB가 공통 계약을 주도한다. WB 구현·자동 검증(E1470~E1484)과 cpppj CP-MOD-1~5(1396~1429, CPP–WB 대조 일치)는 끝났고 DN MOD-2~4 결과와의 적합성 대조만 남았다([3.7절](#modding-api)). elecpj는 webpj JS 모드 API를 그대로 쓴다(AGENTS 14차).
  - **재적용 금지:** CP 오류 문맥/Residence/epoch 초안은 E1390~E1392 제품에 반영했다. `webpj/extracted/cpp-post1381-plan-20261127.json`의 clock 판정은 E1392로 대체됐다.
- **전체 회귀**
  - **최신 전체 통과:** E1660~E1662 고정 작업본 Electron **582/582**(672.335초), 실패·취소·미실행0. 정기 웹 최신E1656 Node26 **7,143/7,143**(1375.518초), Node22 최신E1648 **7,143/7,143**(1448.495초)다. E1648 Node26→Node22는 순차 완료했다. E1656 Node26은 E1660~E1662 기간 같은 WWW/번들 고정본으로 한 번 실행했으며 중복 횟수로 세지 않는다. 다음 정기는 E1664 Node26→Node22다. Chromium 최신E1631 고정 시각4/4·화면0픽셀/웹 신선도·분리3/3을 유지한다. Windows 숫자85관측과 이번 실제 TCP/UDP 루프백은 Electron 전용 검사다.
  - **이전 전체:** E1600 Node26.13.0 **7,122/7,122**(720.732초)와 Node22.23.5 **7,122/7,122**(878.699초)를 순차 완료했다([근거](docs/elecpj-editor-set-owner-20261202.md)). 실패/취소/미실행0이며 WWW/웹 번들 고정을 해제했다. E1603 Electron 전체는337/337(348.420초)이다([근거](docs/webpj-title-upscale-1603-20261202.md)). E1603 웹은 집중63·자료/번들10 통과이며 정기 전체 재실행으로 세지 않는다.
  - **주기:** 정기 웹 전체는 E1544(Node26/22 각7,093)·E1552 Node22와 E1556 Node26(각7,098)·E1565 Node26(7,101)·E1576·E1585 Node26→Node22(각7,118)·E1580·E1588 Node26(7,118)·E1592 Node26→Node22(각7,121)·E1596 Node26(7,121)·E1600 Node26→Node22(각7,122)를 마쳤다. E1588 첫 전체의 빌드 전 번들 읽기 경합1건은 최종 빌드 뒤 재검사로 해소했다. WWW/웹 번들 고정은 해제돼 있다. E1604 Node26(7,131)·E1608 Node26/22(각7,132)를 마쳤으며 E1612 Node26 7,135/7,135를 마쳤으며 E1616 정기 Node26→Node22는 각각7,135/7,135 통과했다. E1620 Node26 7,135/7,135와 E1624 Node26→Node22 각각7,135/7,135를 마쳤다. E1628 Node26 7,137/7,137도 마쳤다. E1632 Node26→Node22 각각7,143/7,143을 마쳤다. E1636 Node26 7,143/7,143도 마쳤다. E1640 Node26→Node22 각7,143/7,143도 완료했다. E1644 Node26 7,143/7,143도 완료했다. E1648 Node26→Node22도 각7,143/7,143으로 순차 완료했다. E1656 Node26도7,143/7,143으로 완료했다(동일 WWW 고정 작업본 E1660~E1662 기간, 별도 실행 횟수 합산 없음). 다음 정기는E1664 Node26→Node22다. elecpj 전체/lint는 단위마다 통과시킨다.
  - **Chromium:** E1313 전 미션 시작 상태 옵트인 전체 32/32 통과. 기존 전체 e2e는 E1312 199건 중 186 통과·12 옵트인 미실행·한국어 브리핑 1건 부하 중 시간 초과(단독·3회 반복 통과)다. 고정 시각 L2·L3 e2e와 단위별 검사 목록은 [E1327 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1327)과 각 단위 문서를 따른다.

<a id="next"></a>

#### 다음 작업

**일시 정지 인수인계(2026-12-03 사용자 요청·E1662 마감):** E1658/1659 상태/저장소는 전체566, E1660 실행 부모/등록/종료 API·E1661 wire 작성·E1662 참가자/master/삭제는 집중16·lint·전체582를 마쳐 각각 문서/커밋했다. 정기 웹 E1648 Node26→Node22 각7,143과 최신E1656 Node26 7,143도 모두 실패·취소·미실행0이다. 대응표210행(현재 todo115/partial4/port60/adapt18/skip12/-1)과 경계57파일/throw29곳·15파일도 통과했다. 신규 단위에 진입하지 않았으며 재개 지점은 E1663이다. 앱 안 서버/로비·전체 LAN 전투는 미완료다.

- **재개 순서:** E1663 이후 EL-9a4의 ChallengePeriodic(난수/배치/Tick) → 남은 ChallengeBattleControl/Move/Ready/BattleLaunch·Login/Chat/Admin/Commands → a5 공유 파일/명령 → a1e 최종 OS/서버 owner다. RootRuntime 전체는 partial이며 개별 부모 API 완료를 전체 CCh/앱 서버 완료로 바꾸지 않는다.
- **실제 본문 조립:** `RootChallengeRuntime` 생성자의 `operations`는 생성 시 고정한다. 현재 실제 Send/Participants 표만 연결할 수 있으며 누락 receiveChat/receiveBattleControl/login/tick 등은 선택 시 명시 오류다. 새 포트는 같은 runtime/state/store/5000BYTE scratch를 빌리는 함수 표로 추가하고 최종 owner가 한 번 조립한다. sync packet 결과와 async IO Promise를 혼동하지 않는다.
- **await/host 경계:** E1653은 메인 조건부 두 Tick·예약 안내/차단 await를 연결했다. 후속 CCh/명령/예약 hook도 실제 완료를 기다려야 한다. 실제 host allocator·MSVC CRT clock 대응·OS 로컬 주소/DNS·SharedFileStorage/로그 장치는 최종 owner 후속이다. 테스트 주입 값을 실제 장치 구현으로 세거나 빈 handler/임의0 시계·할당 입력으로 성공시키지 않는다.
- **검사/작업본:** 새 코드는 `elecpj/` 안에만 두었고 WWW/웹 번들은 수정하지 않았다. 전체 검증 종료 뒤 검증용 고정은 해제했다. 실제 원본/클론 GUI를 새로 실행하지 않았으며 이번 실소켓 검사는 Node 루프백이다. 다른 세션의 DN 변경은 보존한다. 재개 뒤 테스트/커밋 번호는 현재 로그에서 다시 확인하고 push하지 않는다.

webpj의 고정 이식 대상 partial·todo는 0이다. 2026-12-01 결정에 따라 elecpj를 우선하며, 아래 순서로 본다. 끝낸 단위는 [완료 이력 요약](#e951-e1081)에 있다.

1. **elecpj 진행 지점(E1657).** 수명/설정/시계·실제 전송/패킷·로그인 앞단/목록/RootDirectory API를 마쳤다. 다음은 CCh 상태/저장소·runtime과 공유 파일/명령, 최종 OS/서버 owner다. 이후EL-9b~g→EL-6→EL-7→EL-10→EL-11c·d→EL-13이며 사용자/물리 대기는 유지한다. 영상은D-EL-2 제외, Yes 재접속/복구는EL-9e 뒤다.
2. **M4 사용자 확인·제보 후속(3.1절).** 캠페인3-2~3-5·사제 훈련 ‘비밀’·튜토리얼 후반 목표 수행과 한국어 중간 안내·문장 검수, 신규3개 언어 문장 교정(3.9절)은 사용자 직접 확인으로 유지한다.
3. **물리 환경 대기 — M5(3.2절).** 실제 모니터의 기본 모드 표시·향상 잠금, 모니터 이동/OS 배율, 와이드 전투 육안·청취. headless·원격 결과로 대신하지 않는다.
4. **모딩 공통 적합성(3.7절14차).** DN MOD-2~4 결과가 나오면 같은 입력으로 대조한다.
5. **자료 대기 — 원본 알려진 버그14건(3.7절10차).** 새 재현 자료/제보가 있을 때 단위로 연다(멀티·Edit 관련분은 elecpj EL-10).

**완료 범위:** Tutorial1~6 자동 검사 허용 범위(E1346), 캠페인16개 브리핑/시작/대기(E1365), CP 변경16행 판정(E1348), 튜토리얼 조건 안내(E1389), 자동 허용 승리(1-1·1-2·1-5·스커미시: E1394·E1369·E1371·E1439), 스커미시 나머지(E1418·E1436·E1437), WB 모딩(E1483), 출력 프레임(E1503), 6개 언어(E1504), 사제 훈련 완료 기록(E1505), elecpj EL-0~EL-5b(E1506~E1520)·EL-5c1·c2·EL-11a·b1·b2·e·EL-8a·b1·b2a~b2d4·c1(E1521~E1540)·EL-8b2·c(E1542~E1602), 한국어 메인 메뉴 폭(E1518), 메인 메뉴 타이틀 높이 확대(E1541). 조사 자료·오라클은 Git 제외 `extracted/`·`webpj/extracted/`에 그대로 두며 지우거나 커밋하지 않는다.
- **미션 식별.** 공통 fixture의 `thewarbegins.fort`는 캠페인 1-1이고, 실제 `tutorial1`이 선택하는 Fort는 `BridgeTheGap`이다(E753). [미션명 정정](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

단위별 완료 문장과 근거 표는 보관본에 있다: E951~E1380은 [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) 0.1절, E1382~E1504의 주제별 표(13행)는 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 0.1절, E1506~E1520의 단위별 완료 문단은 [E1520 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520) 0.1·7.4절, E1521~E1541의 단위별 완료 줄과 7.4 세부 체크는 [E1541 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1541) 0.1·7.4절, E1542~E1602의 단위별 완료 줄과 7.4 EL-8 선행 완료 문장은 [E1602 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602) 0.1·7.4절. 완료된 구현을 다시 만들지 않는다. 주제와 단위만 남긴다.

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
- 편집 Session 접합(EL-8b2d5) E1542~E1560 — 호출 대조 E1542 · 덱 복원/읽기/owner 덱 E1543·E1545·E1546 · Territory E1547 · Subscriber E1548 · CoreData E1549 · Fort World 하위 E1551 · 공유 World 설치 확장 E1552(웹) · 편집 World 조립/적재 E1553·E1554 · 신규 Fort 자료 E1555 · EditorPlayers/WorldFinish E1556 · 설치 snapshot 범위 E1557(웹) · State 통지 파일 저장 E1558 · 시작 상태 검사 E1559 · 실제 checkpoint E1560([근거](docs/elecpj-session-editor-checkpoint-20261202.md))
- 편집 State·저장 상태·파일 IPC E1561~E1566 — UI/State 확정 E1561 · 저장 상태 읽기/파일/Client reader E1562·E1563·E1565 · 이름/Guide E1564 · 편집 파일 IPC E1566
- 전송·수신·준비 대여 E1567~E1579 — 공용 접속 복제/고정 F E1567(웹) · EditorLocalTransport E1568 · 저장 후 복귀/Test Battle 부모 E1569·E1570 · 시나리오 문서/파일 E1571·E1573 · 같은 Session 전송 E1572(웹) · 최종 수신 등록 E1574 · Client 기본 F E1575(웹) · 준비 대여 E1576 · Native Fort 준비 E1577 · packet-source 장부 E1578 · 준비 서비스/최종 UI E1579
- 실제 앱·제품 진입 E1580~E1588 — GameWorld 지연 설치 E1580 · 앱 Client 어댑터 E1581 · 앱 checkpoint E1582 · 앱 UI/입력/커서/HUD E1583 · 파일 전 HUD E1584 · 제품 ReadFort·State1/4 E1585([근거](docs/elecpj-editor-native-state-20261202.md)) · 이름 창 부모/위젯/제품 새 이름 E1586~E1588([근거](docs/elecpj-editor-new-name-product-20261202.md))
- 저장·복귀·시작 질문 E1589~E1596 — Save as E1589 · 메뉴막대 E1590 · Client 최초 메뉴/음악 상태 E1591(웹) · 메인 메뉴 복귀 E1592([근거](docs/elecpj-editor-main-menu-exit-20261202.md)) · 고정 checkpoint 삭제 E1593 · DelStateFile 입력 E1594 · 시작 질문 UI 부품/제품 E1595·E1596([근거](docs/elecpj-startup-question-product-20261202.md))
- 편집 조작·cpppj 교차 E1597~E1602 — 다리 전체 품질 E1597 · 일반/Ctrl 좌클릭 E1598 · 다리 우클릭 품질 E1599 · SetOwner E1600 · Hard 다리 Destroy E1601 · 양방향 교차 열기 E1602([근거](docs/elecpj-fort-cpp-cross-20261202.md))
- webpj: 과거 메뉴 오라클 표시 조건 E1544([근거](docs/webpj-historical-menu-oracle-20261202.md)) · 사용자 캠페인2-4·2-5·3-1 직접 완주 기록 E1550(2026-12-02, 코드/회귀 주기 변경 없음, [근거](docs/webpj-manual-play-results-20261201.md))
- 전체 회귀 E1397~E1504(이력은 위 보관본 표의 ‘전체 회귀’ 행)·E1508·E1510·E1512·E1514·E1518·E1520·E1522·E1526·E1528·E1530·E1534·E1536·E1538·E1544·E1552·E1556·E1565·E1576·E1580·E1585·E1588·E1592·E1596·E1600(0.1 전체 회귀)

### 0.2 webpj 단계 진행판

`n/m`은 상위 체크 수이며 보관한 완료 항목을 포함한다. 남은 단위·줄 수는 `PORT_MAP.tsv`의 partial·todo 기준이며 2026-12-02 두 정리 재집계(`node webpj/tools/port-map.mjs`)도 **partial 0·todo 0, 0단위 / 0줄**이다. 이 수치는 고정한 이식 대상(기준선 `225553df`)의 집계다. 기준선 뒤 cpppj 변경은 3.6절에서 판정하며 **E1511에서20행·제외13행, E1541에서 CP1435 3행을 판정해 판정 필요0행이다.** 튜토리얼 안내 WB-TUT-1~4·출력 프레임 WB-FR-1~3·모딩은 이식 대상 밖 추가 기능이다. elecpj 진행판은 [7.3절](#elecpj-board)에 따로 둔다.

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

기준선 `225553df`의 이식 대상 1,007단위는 **port 이상 1,007(100%; `port` 275·`session` 732)·partial 0·todo 0**이다(2026-12-02 재집계). 제외 153단위(멀티 73·Edit 42·호스트 37·구판 1)를 합하면 대응표 1,160행이다. **제외 153단위는 cpppj 로컬 서버 57단위와 함께 elecpj 대응표 210행으로 넘어갔다**(7.2절). `session`은 Tutorial1 4:3 130프레임 V8 함수 커버리지에서 행의 웹 모듈이 모두 실행됐을 때만 올리는 보수적 판정이고(E1283, [근거](docs/webpj-port-map-session-20261123.md)), 오라클 대조를 뜻하는 `oracle`은 0이다. 재판정 내역은 대응표 메모와 [E1166](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166)·[E1237](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1237)·[E1288](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288) 보관본에 있다.

| 범위 | port / 대상 | partial | todo |
| --- | --- | --- | --- |
| `o/` 월드·규칙 | 573 / 573 | 0 | 0 |
| `client/` 세션·UI·표시 | 433 / 433 | 0 | 0 |
| `zacket/` 내부 미션 전송 | 1 / 1 | 0 | 0 |

### 0.4 기준선과 자료

- **이식 기준선**은 cpppj 제품 1313(11.01) `225553df`다. 이후 변경 판정은 3.6절을 따른다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은 E1488에서 따로 추가했다. 별도 오라클 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,340항목을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다.
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다.
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. **elecpj를 바꾸거나 공유 소스(`webpj/www`)를 바꾼 단위는 `npm --prefix elecpj test`·`lint`도 통과시킨다.** HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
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

최신 cpppj는 제품1435·배포 ZIP1431(제품1428)이며 웹 비교 기준선은 제품1313(`225553df`)이다. 전역 기준선/오라클은 올리지 않고 행별 base로 판정한다(3.6절). 단위별 반영 문단 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.4절에 있다. [공통 인계](LEFT_JOBS.md)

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

**CP1444 공유 수정(E1611 완료):** `RawSquidNeighbors.cpp`의 TYPE70 정상0×0 중심 허용은 웹①·Electron①로 양쪽에 반영했다. 대표 CPP 커밋 `7f35da31d`와 대응표 base를 일치시켰으며 새 웹 판정 대기는0이다. [재현·전후 검사](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9f, Edit은 EL-8)의 단위 문서에 적는다.
- **현재 재집계(2026-12-02 E1603):** 대응표1,160행/오류0·port275/session732·partial/todo0, 추가 변경 판정 필요0행이다. CP1443 표시5행②·CP1438/1439 Edit 웹①/EL③를 기록했다([E1603](docs/webpj-title-upscale-1603-20261202.md)). 고정 기준선225553df/대상1,007단위/오라클은 올리지 않았다. 기존 판정은 [근거](docs/webpj-cpp-delta-20261201.md)를 따른다.
  - **E1511 판정 완료:** 대응표20행(CP1390 표시2·모드 단일 플레이/관리5·LAN/TCP/재접속10·다리 복구 관측3)과 제외13행. 웹은 모두①이며 Electron 후속은 EL-3(모드 파일/종료)·EL-5/6(표시)·EL-8·EL-9f(LAN②)다. 행별 체크 원문은 [E1520 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520) 3.6절.
- **E1606 Electron 후속 완료:** CP1438/1439 이관·필요 판정·진행률은 EL-EDLOAD-0~2에서② 처리했다. 웹 Edit 제외①는 유지하며 대응표 메모와 Electron `EditorMapCatalogFiles`·`SoloMapCatalog` base를 갱신했다. 한국어 독립 번역표의 Loading/Please Wait 두 키도 공통 확정본과 맞췄다([근거](docs/elecpj-editor-loading-1606-20261202.md)).
- **판정 끝 이력:** CP1435 메뉴 타이틀3행 ②(E1541, base `44e79e4dc`), CP1433 1행(E1505), CP1393 언어7행(E1504), CP1390 출력 값·두 메뉴(E1503), CP1386 생산 격자(E1492), CP1384 메뉴 주석(E1490), CP1382~1384(E1486~E1488), 정리1381 당시 9행/신규10파일(E1387~E1393), LAN 16행 ①11·②5(E1348), 그 앞(E1241~E1347). 행별 판정 문장은 [2026-11-30 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4) 3.6절에 있다.
- **대응표 밖 48파일:** 모드 단일 플레이/관리 10파일은 WB 기준 구현이 같은 계약을 제공하고, **LAN 확장 14파일(`ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`)은 웹 제외·elecpj EL-9 입력**, 진단 8파일은 이식 대상이 아니다. 나머지 14파일은 기존 판정(E1393 감사 JSON·E1336·E1386~E1389·E1503·E1504)을 따른다. E1603의 새2파일 `MenuTitleColor.h/.cpp`는 공유 `render/menu-title-color.js`로 반영했다. 다음 재기준선 때 등록하며 현재 이식 완료율에 혼합하지 않는다.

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
- **elecpj 이식 대응표 210행:** mp 73·edit 42·host 37·legacy 1(이식 안 함)·root 57(cpppj `cpppj/src/root` 로컬 서버, 82파일·약 3,700줄). E1662 현재 상태는 todo115·partial4·port60·skip12·adapt18·-1이다. 원천과의 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다.
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 단계마다 함께 확인하고 마지막에 닫는다. 상위 체크는 **5/14**(EL-0~EL-4 완료, EL-5·EL-8·EL-11은 세부 일부 완료, EL-12·EL-13 일부, EL-7은 대안 확정만)이다.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 완료 E1519~1522, c3 물리 확인 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 미착수 |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | 미착수·대안 확정(E1515) |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(목록·편집 Session·저장/cpppj 교차·제품 진입/복귀·입력/다리/다른 TYPE·원본 범위 섬 편집·Test Battle 왕복·시나리오 모델/컨트롤러/입력/앱 화면 E1526~E1624 완료; 시나리오 Test Battle 반영 E1625 완료; 특별 복귀 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(기반/주소 API E1632~E1637·실제 TCP/UDP·Select·이전 E1638~E1639; 실제 서버/로비 후속) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 미착수 |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525 완료, b3 ARM64 실제 실행·c·d 남음) |
| EL-12 | 보안·CSP·외부 접속 문서 | 일부(EL-0 보안 기본값) |
| EL-13 | 문서·사용법 | 일부(README·계획) |

### 7.4 단계별 체크

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후 현재57)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5 해상도·전체화면·종료.** 완료 기준: 아래 셋 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트, [근거](docs/elecpj-quit-20261201.md)) · EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6a3, [근거](docs/elecpj-resolution-20261201.md)).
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
      - [x] EL-8b2d 기존 Fort 설치(d1~d5)·EL-8b2d5 실제 저장소 접합 — d1~d4 부모를 같은 Template/Player/Session에 연결했다. EL-8b2d5a 호출 순서 대조(E1542), EL-8b2d5b 기존 맵 접합(E1543~E1585: 실제 외곽 Session의 기존 전체TEST01·부재/손상·실패/반납 E1560, 실제 앱/보호 IPC의 손상 거부·늦은 실패 E1582, 제품 ReadFort의 기존 TEST01 실제 창 E1585), EL-8b2d5c 신규 맵 접합(E1555·E1560·E1588). 특별 복귀 분기(비영 SavedState의 Yes 재접속·Guide 미션 요청)는 EL-8b3a2로 넘겼다. 단위별 연결 문장은 [E1602 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602) 7.4절. [호출 대조](docs/elecpj-editor-session-call-map-20261202.md) · [checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md) · [앱 checkpoint](docs/elecpj-netstorm-editor-install-20261202.md) · [제품 State](docs/elecpj-editor-native-state-20261202.md) · [신규](docs/elecpj-editor-new-name-product-20261202.md)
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
            - [x] EL-8b3a2d1 비편집 Fort 준비 계약(E1627 완료) — 실제 Native prefix의 Editor0/missionPost0과 State1/2/6·파일 전 HUD·공통 확정 뒤 loaded/50+3 수신 대여를 연결한다. 같은 Client/Session의 세 상태 설치·다음4/4/0·SP 보존·53수신을 확인했고 집중1·Electron398/398·lint/빌드/경계가 통과했다. [근거](docs/elecpj-prepared-main-menu-fort-1627-20261203.md)
            - [x] EL-8b3a2d2 제품 이어 설치·Player 재설치(E1628 완료) — 같은 State3 current1/2·실제 World/UI 확정·다음4와 실행 중 checkpoint/동일 Player 경계를 연결했다. 집중2·실제 창·Electron400/400·웹 Node26 7,137/7,137·lint/빌드/경계 통과. [근거](docs/elecpj-editor-continuation-1628-20261203.md)
          - [ ] EL-8b3a2e Guide 미션 요청·제목42 — 활성 Guide의 요청과 E1592가 남긴 실제 제목42를 연결한다. 영상 재생 자체는 D-EL-2 제외를 유지한다. 완료 기준: 분기별 다음 상태 관측이 cpppj와 같다.
            - [x] EL-8b3a2e1 요청 작성기/Session Subscriber(E1629 완료) — 현재 handle 한 슬롯 요청과 같은 실제 Session의 Config/NUL·파일/Notify를 연결했다. 원본 요청144+기존 Subscriber54·집중6·Electron404/404·lint/빌드/경계 통과. 제품 Guide 소유권/State7은e2다. [근거](docs/elecpj-guide-fort-request-1629-20261203.md)
            - [x] EL-8b3a2e2 현재 Guide 소유권·State7(E1630 완료) — 같은 실제 Guide/부분 Fort checkpoint의 파일 뒤 phase/old 보존·next7·새 미션 World/State8과 실제 소비된 이전 요청 교체를 연결했다. 파일만 적재된 비편집 Fort는 한정 Template 저장으로 전체 바이트를 보존하고 공개 snapshot guard를 유지한다. 웹27/제품2·GUI 회귀·Chromium4·신선도3·Electron406/406·양쪽 lint/빌드/대응표/경계 통과. [근거](docs/elecpj-guide-product-1630-20261203.md)
            - [x] EL-8b3a2e3 실제 제목42(E1631 완료) — 실제 세 장/자연9초·키 건너뛰기·같은 전체 상태/캡처/난수 보존·완료 뒤41/3/다음4·직접 팔레트와 양쪽 커서 복구를 연결했다. 관련23·Raw5·GUI 오류/외부0·Chromium4·신선도3·Electron409/409·양쪽 lint/빌드/대응표/경계 통과. [근거](docs/elecpj-native-title-1631-20261203.md)
      - [ ] EL-8b3b 편집 입력 — 편집 모드·팔레트·입력 큐 연결. 완료 기준: 같은 Session의 편집 입력 처리 검사.
        - 연결됨: 같은 World 입력/커서·팔레트 후처리(E1583)·메뉴막대 명령(E1590)·DelStateFile 같은 큐(E1594)·일반/Ctrl 좌클릭(E1598)·우클릭 객체 메뉴(E1599).
        - [x] EL-8b3b1 객체 취득·이동·배치 — E1598이 후속으로 남긴 편집 객체 취득/이동/배치 입력을 같은 Session에 연결한다. 완료 기준: 실제 창에서 옮기거나 놓은 객체가 Save as 재열기에서 보존된다.
          - [x] EL-8b3b1a 취득 부모·Session(E1608 완료) — 기존 공유 `CursorObjectPickup` 부모의 Unpop→현재 TYPE/WORD→Form→Take를 재사용하고 원본96관측·실제 설치 Session 커서/미리보기와 파일/State 보존을 검사한다. [근거](docs/elecpj-editor-object-pickup-1608-20261202.md)
          - [x] EL-8b3b1b F8·취득/배치 입력(E1609 완료) — 실제 F8/모드1·빈 위치·뗌·다리 이동·무효 위치 거부·저장본 전체897다리 보존과 웹 기본값/모드6을 확인했다. [근거](docs/elecpj-editor-object-input-1609-20261202.md)
    - [ ] EL-8b4 섬·다리 조작 — Editor island UI/bitmap/drag/layout·RawIslandAdd/Placement·RawBridgeEditor. 완료 기준: 실제 새 맵의 섬/다리 배치·이동·삭제 검사.
      - 완료: EL-8b4a 다리 품질 부모/전체 메뉴(E1597, 원본390관측·897다리3품질) · EL-8b4b1 일반/Ctrl 좌클릭(E1598) · EL-8b4b2a 다리 우클릭/품질(E1599) · EL-8b4b2b1 owner 선택/변경(E1600) · EL-8b4b2b2a 다리 Destroy(E1601). [품질](docs/elecpj-editor-bridge-quality-20261202.md) · [좌클릭](docs/elecpj-editor-primary-selection-20261202.md) · [우클릭](docs/elecpj-editor-single-bridge-menu-20261202.md) · [owner](docs/elecpj-editor-set-owner-20261202.md) · [Destroy](docs/elecpj-editor-destroy-20261202.md)
      - [x] EL-8b4b 개별 다리/편집 포인터 — 실제 객체 메뉴·Ctrl 좌클릭과 같은 owner/Core 선택·다리 순환을 연결한다.
        - [x] EL-8b4b2 개별 객체 메뉴 — 실제 편집 우클릭과 다리3품질 등 각 명령을 같은 Session에 연결한다.
          - [x] EL-8b4b2b 다른 객체/명령 — owner 선택/변경·Destroy 등 아직 선택하지 않은 편집 명령과 다른 TYPE 메뉴를 연결한다.
            - [x] EL-8b4b2b2 다른 명령/TYPE — 아직 실제 선택하지 않은 편집 명령과 다른 TYPE 우클릭을 확인/연결한다.
              - [x] EL-8b4b2b2b 다른 TYPE/명령 — 다리 외 편집 객체 메뉴와 해당 명령을 실제 Session에 연결한다. 완료 기준: 다리 외 TYPE의 실제 우클릭 메뉴 명령이 같은 Session에서 동작하고 Save as 재열기로 보존된다. E1607 완료: 실제 열두 TYPE 메뉴·운반 유닛 owner 변경·거주 구역 삭제·저장본 재열기를 확인했다([근거](docs/elecpj-editor-object-menus-1607-20261202.md)).
      - [ ] EL-8b4c 섬 배치/이동/삭제 — Editor island UI/bitmap/drag/layout·RawIslandAdd/Placement를 같은 실제 지도/Session에 연결한다.
        - [x] EL-8b4c1 섬 창·그림(E1615 완료) — `RawMenuEditorIsland.inc`(ConstructIsland·RefreshIsland)·`EditorIslandWindow.h`·`EditorIslandLayout`·`EditorIslandDialog`·`EditorIslandBitmap`·`RawCampaignEditorIsland.inc`(BuildEditorIslandMap/Image). 완료 기준: 실제 편집 창에서 섬 창을 열고 섬 그림 목록을 표시한다.
          - [x] EL-8b4c1a 배치·입력 부모(E1610 완료) — 원본184관측의 전체252BYTE·record·색/깊이·trace·두 x87 제어값과 가상 효과/부분 실패를 대조했다. [근거](docs/elecpj-editor-island-layout-1610-20261202.md)
          - [x] EL-8b4c1b 그림·Session(E1612 완료) — 실제 SHP0·독립14×14 지도·공유 Client 분류 캐시와 같은 설치 Session을 연결했다. 원본40행 전체 픽셀·집중4/4·웹7,135/7,135·Electron361/361 통과. [근거](docs/elecpj-editor-island-bitmap-1612-20261203.md)
          - [x] EL-8b4c1c 제품 창(E1615 완료) — 실제 창/일곱 자식·21개 후보 목록·수명과 Add Island factory를 접합했다. 집중2/2·Electron371/371·실제 두 번 열기/Done·동일 World/파일·오류0, lint/build·대응표/경계 통과. [근거](docs/elecpj-editor-island-window-1615-20261203.md)
        - [x] EL-8b4c2 섬 끌어 놓기(E1616 완료) — `EditorIslandDrag`(HandleEditorIslandDrag)·`RawIslandPlacement`(CanPlaceIsland)·`RawIslandAdd::TryDrop`. 완료 기준: 실제 지도에 섬을 추가하고 놓을 수 없는 위치를 거부한다.
          - [x] EL-8b4c2a 드래그 입력 부모(E1613 완료) — 실제 섬 창의 HandleIsland가 호출할 닫기·선택/생성·취소·드롭 부모다. 원본40관측 전체 상태/좌표 비트/trace·집중6/6·Electron370/370 통과. 실제 창/World 접합은2c다. [근거](docs/elecpj-editor-island-drag-1613-20261203.md)
          - [x] EL-8b4c2b 배치 가능 여부 판정(E1614 완료) — 원문10.78 CanPlaceIsland의 읽기 전용 검사다. 실제 창의 Motion도 이 판정을 호출하므로 제품 창 전에 이식했다. 원본2,448행 반환/진단·지도/state 불변·집중3/3·Electron370/370 통과. [근거](docs/elecpj-editor-island-placement-1614-20261203.md)
          - [x] EL-8b4c2c 실제 창·Session 드롭(E1616 완료) — 같은 지도/목록/이미지와 RawIslandAdd의 지형·Population·Graph·Territory 저장을 연결했다. 집중3/3·Electron374/374·실제 합법 추가/충돌 거부·같은 World/파일·오류0. [근거](docs/elecpj-editor-island-drop-1616-20261203.md)
        - [x] EL-8b4c3 섬 편집·저장(E1617·E1618 완료) — 2026-12-03 사용자 확인에 따라 원본 동작 범위로 마감한다. 일반 객체 F8 이동·개별 지형 삭제/재생성·추가 섬의 Save as 재열기·cpppj 교차 배치 일치를 확인했다. 원본에 없는 섬 전체 이동/삭제는 요구하지 않는다.
          - [x] EL-8b4c3a 추가한 섬 저장 왕복(E1617 완료) — 실제 추가 뒤 Save as·재열기(섬5/저장 자산8,796/다리897)·cpppj 양방향 교차(전체8,799자산·897다리)와 Electron374/374·원본/입력 불변을 확인했다. 원문 상태 비트 제외/F32 좌표 절삭은 독립 reader 교차와 구별한다. [근거](docs/elecpj-editor-island-save-1617-20261203.md)
          - [x] EL-8b4c3b 이동·삭제 범위와 수정 왕복(E1618 완료)
            - [x] EL-8b4c3b1 원문 개별 지형 삭제(E1618 완료) — Ctrl 우클릭 TYPE97 가상 삭제 누락을 연결했다. 실제4,710→4,709·Save as/재열기4,710 재생성과 cpppj 교차7,270자산/897다리·Electron375/375를 확인했다. 일반 F8는 지형을 선택하지 않고 MoveIsland는 LAN 메타 모드6이다. [근거](docs/elecpj-editor-terrain-deletion-1618-20261203.md)
            - [x] EL-8b4c3b2 원본 범위 확정(2026-12-03 사용자 확인) — 사용자가 “원본 동작 범위로 마무리”를 선택했다. 원문 후보 창/입력과 동봉 안내가 제공하지 않는 섬 전체 이동/삭제 확장은 추가하지 않는다. 일반 객체 이동(E1609)·개별 지형 삭제(E1618)·섬 저장 교차(E1617)로 c3를 마감한다.
  - [x] EL-8c 저장(E1602 양방향 CPP 교차) — NativeFortSnapshot·RawDataManagerFileSave·RawFortSubscriber*·RawDeckRestore, 신규 맵은 사용자 `CustomMaps`. 완료 기준: elecpj가 저장한 fort를 cpppj가 열고 cpppj fort를 elecpj가 연다.
    - 완료: EL-8c1 일반 파일 저장 선행 장치(E1535) · Save as 제품 부모(E1589) · EL-8c2 전체 편집 월드 snapshot·Save UI와 cpppj 양방향 교차 열기(E1589·E1592·E1601·E1602, 전체7,269자산/896다리; 다른 미구현 편집 조작 완료를 뜻하지 않음). elecpj 대응표는 2026-12-02 정리 후속에서 `RawCampaignNewFort.inc`를 port(세 함수 1:1, E1548·E1555·E1560·E1588), `NativeFortSnapshot.cpp`를 partial(Native 저장소 adapter 대신 공유 Session snapshot으로 대체; Test Battle snapshot 제품 연결·State 정리 saveBattle·Native descend(EL-9)·이름 경로의 004bfac0 두 독립 if·이 파일 단독 원본 대조가 남음)로 판정했다. [c1](docs/elecpj-template-file-save-20261201.md) · [Save as](docs/elecpj-editor-save-as-product-20261202.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md)
  - [x] EL-8d Test Battle·복귀(E1619·E1620 완료) — EditorTestBattle·EditorLocalTransport·EditorSaveGoMain, english 파일 없을 때 기본 내용 자동 생성(9차 버그). 완료 기준: english 없는 새 맵의 Test Battle 진입·복귀.
    - 선행 완료: 저장 후 복귀 부모 E1569(원본166관측) · Test Battle/편집 복귀 부모 E1570(원본174관측) · english 없는 맵의 기본 English 생성 E1573·E1585. [복귀 부모](docs/elecpj-editor-save-go-main-20261202.md) · [Test Battle 부모](docs/elecpj-editor-test-battle-20261202.md) · [시나리오 파일](docs/elecpj-editor-scenario-files-20261202.md)
    - [x] EL-8d1 제품 Test Battle 진입(E1619 완료) — 실제 메뉴의 snapshot/Guide/사용자 sidecar·First/Init 입력 보류·State7/8 연결과 TEST01/English 없는 신규 맵의 Go!/자연90프레임·SP50,000/5,000·오류0·Electron376/376을 확인했다. [근거](docs/elecpj-editor-test-battle-product-1619-20261203.md)
    - [x] EL-8d2 편집 복귀(E1620 완료) — 실제 Return to Editing·현재 Fort 재읽기/원문 State·다음1/4로 복귀하고 두 맵 Save as/재열기의 저장 표현7,267/1,485자산·English 보존·오류0·Electron377/377을 확인했다. 소유 섬0 Notify는 같은 실제 저장 부모에 연결했으며 이 분기의 실제 플레이 재현은 두 창 검사에 포함하지 않는다. [근거](docs/elecpj-editor-test-battle-return-1620-20261203.md)
  - [x] EL-8e 시나리오 편집 UI(9차, E1625 완료) — UberScenario·ScenarioDocument·EditorScenario*(cpppj S1~S4). 완료 기준: 초기 자본·테크·적 구성·동맹 편집이 english 파일에 저장되고 Test Battle에 반영된다.
    - 선행 완료: 보존형 문서 E1571(원본32대본) · 시나리오 파일/부재 English 생성 E1573. [문서](docs/elecpj-scenario-document-20261202.md) · [파일](docs/elecpj-editor-scenario-files-20261202.md)
    - [x] EL-8e1 모델(E1621 완료) — cpppj `EditorScenarioModel.cpp`의 일반12/AI15필드·원문/실효/동적 출처·공통/owner/가산 상속·새 입력 검증을 이식했다. 실제 CPP 원본32+경계56사례/12,551행·600바이트·저장 바이트가 일치하고 집중5·CPP3·Electron382/382를 통과했다. [근거](docs/elecpj-editor-scenario-model-1621-20261203.md)
    - [x] EL-8e2 컨트롤러(E1622 완료) — `EditorScenarioController.cpp`의 Page/Edit/Apply/Inherit/Save·고정 ID·raw/표시BYTE·dirty/identity를 이식했다. 실제 CPP16흐름/11,236행의 페이지·입력·저장 바이트가 일치하며 집중3·Electron385/385·lint/빌드/경계가 통과했다. [근거](docs/elecpj-editor-scenario-controller-1622-20261203.md)
    - [x] EL-8e3 화면(E1623·E1624 완료) — `UberScenario.inc`(OpenScenarioPage·OpenScenarioField·CloseScenarioUi·ScenarioEvent). 완료 기준: 실제 창에서 초기 자본·테크·적 구성·동맹을 편집·저장하고 다시 연다.
      - [x] EL-8e3a 공통 입력 모달(E1623 완료) — `ShowScenarioInput`의 단일/다중 줄 기하·표시BYTE·클립보드·전체 버퍼·확정/거부·Enter 개행·Cancel·반납을 같은 실제 Gump에 연결했다. 기존 이름 창 포함 집중9·Electron390/390·lint/빌드/경계가 통과했다. [근거](docs/elecpj-scenario-input-dialog-1623-20261203.md)
      - [x] EL-8e3b 앱 패널·실제 저장 재열기(E1624 완료) — 동일 맵/World/controller·입력/ESC·지연 콜백/반납·IME 복원·영문 갈무리·손잡이 클립을 연결했다. 실제 SP/기술·한글 AI/동맹·브리핑 저장 재열기와 CPP 저장 바이트 동일, 앱2·위젯9·Electron392/392·웹 Node26/22 각각7,135/7,135를 확인했다. [근거](docs/elecpj-editor-scenario-product-1624-20261203.md)
    - [x] EL-8e4 Test Battle 반영(E1625 완료) — 같은 Scenario owner의 dirty 보류 문서 저장·파일 충돌 거부/재시도와 실제 창의 SP9876·기술·한글 AI/자본3210/간격99·동맹14·브리핑·자연90프레임을 확인했다. CPP 저장 바이트 동일·집중4·Electron394/394·lint/빌드/경계 통과. [근거](docs/elecpj-editor-scenario-test-1625-20261203.md)
  - [x] <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창(E1604~E1606 완료, cpppj·dotnetpj·elecpj 공통, webpj는 공용 진입점만).** 처음 실행 뒤 메인 메뉴 Edit를 누르면 오래 멈추는데, 이 동안 기존 폴더의 맵 파일을 사용자 `CustomMaps`로 이관하는 것으로 보인다(E1605 계측: 동기 목록 IPC가 최초 복사·파일 검증·목록 분류를 모두 수행, 첫 요청 개발10.002초·패키지9.013초; 실제 복사433파일·1,808,534바이트, 현재 기본 목록432행). 이 동안 캠페인 진입 때의 미션 로딩창(공유 `webpj/www/ui/mission-loading-window.js`·`webpj/www/core/mission-loading-message.js`)을 띄운다. 사용자가 본 ‘목록 두 줄’은 원본 50행 두 열 배치이며 결함이 아니다(2026-12-02 사용자 확인). 공통 계약은 [LEFT_JOBS.md CP-EDLOAD](LEFT_JOBS.md#edit-first-load)를 따른다. **순서(D-EL-5):** 공유 로딩창 부분을 webpj 작업(EL-EDLOAD-0)으로 먼저 한 뒤 EL-EDLOAD-1~2, 그다음 EL-8b4b2b2b로 재개한다.
    - [x] EL-EDLOAD-0 공유 로딩창 메뉴 중 표시(E1604 완료, [근거](docs/webpj-menu-loading-entry-1604-20261202.md)) — 공유 `mission-loading-window.js`·`mission-loading-message.js`에 미션 진입 밖(메뉴 처리 중)에서도 같은 창을 열고 닫는 일반 진입점을 둔다. elecpj 전용 코드는 넣지 않는다. 완료 기준: 새 진입점 집중 검사, webpj 기본 동작·화면·오라클·번들 신선도 불변, webpj·elecpj 양쪽 검사 통과.
    - [x] EL-EDLOAD-1 이관 소요 계측(E1605 완료, [근거](docs/elecpj-editor-import-measure-1605-20261202.md)) — 빈 사용자 루트와 Windows 패키지에서 첫 Edit 목록 `enumerate`의 이관 파일 수·소요 시간을 잰다. 완료 기준: 측정 기록과 원인 확정.
    - [x] EL-EDLOAD-2 이관 중 로딩창(E1606 완료, [근거](docs/elecpj-editor-loading-1606-20261202.md)) — 실제 영어/한국어/Windows 패키지 첫0%+4파일/잔여109갱신·100% 뒤 목록·오류 정리·재진입/실제 재시작 표시0, 이전 파일/장부/목록 보존을 확인했다.  이관이 필요할 때만 이관 IPC 전에 공유 미션 로딩창을 실제 화면에 그린 뒤 이관하고, 끝나면 닫고 목록을 표시한다. 완료 기준: 목록 내용·순서와 이관 결과 파일/장부 바이트 불변, 두 번째 이후 클릭은 표시 없음, webpj 번들·동작 불변, elecpj 전용 코드는 `elecpj/`에만 두고 실제 창에서 확인.
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - [ ] EL-9a 로컬 서버 — `cpppj/src/root` 57단위를 메인 프로세스(별도 utility 프로세스 포함 검토)로 이식. 완료 기준: 별도 실행 파일 없이 앱 안에서 서버 기동·종료와 cpppj root 시험 대응 검사.
    - [ ] EL-9a1 수명·설정(11단위) — `main.cpp`·`Server`·`Lifecycle`·`MainLoop`·`MainSchedule`·`Clock`·`Random.h`·`Configuration`·`RootDirectory`·`RootDiagnostic`·`ProcessTrace`. 완료 기준: 앱 안 서버 기동·종료와 설정/진단 시험 대응.
      - [x] EL-9a1a 서버 시계·난수 API(E1632 완료) — 현재 FullTime/history·중첩 정지/진단·Tick/FPS·초 경계/우선순위 장치와 독립 초기1 난수. 집중8·Electron417/417·정기Node26/22 각7,143/7,143·lint/빌드/대응표/경계 통과. 실제 OS/서버 owner는a1e 후속이다. [근거](docs/elecpj-root-clock-1632-20261203.md)
      - [x] EL-9a1b 설정 API(E1633 완료) — 전용 Config/사용자 우선 파일·여섯 탐색·최초/재해석/NULL·UTF-8 폭·LAN 모드. 원본 암호 setup 포함 집중6·공유 Root32/Electron441·lint/대응표/경계 통과. 실제 OS 장치는a1e 후속. [근거](docs/elecpj-root-configuration-1633-20261203.md)
      - [x] EL-9a1c 메인 반복·예약 API(E1634 완료) — 같은 owner cycle/Step·조건부 두번째 Tick·현재 파일/예약 순서·Node Pump/양보 경계. 집중6·공유 Root32/Electron441·lint/대응표/경계 통과. 실제 transport/Lifecycle는후속. [근거](docs/elecpj-root-main-loop-1634-20261203.md)
      - [x] EL-9a1d 프로세스 로그·진단 API(E1635 완료) —1024BYTE/현재 모드·옵션·공유버퍼/바이트 소유·보고/스택/동기 경고·부분 실패/guard. 집중6·공유 Root32/Electron441·lint/대응표/경계 통과. 실제 OS 장치는a1e후속. [근거](docs/elecpj-root-process-trace-1635-20261203.md)
      - [ ] EL-9a1e 최종 owner·Lifecycle/main·RootDirectory/Diagnostic — a2~a5의 실제 모듈과 접합 후 앱 안 서버 기동/정상 종료·reset/실패 반납·실제 OS/사용자 파일을 검사한다. 별도 R.exe를 만들지 않는다.
        - [x] EL-9a1e1 RootDirectory API(E1657 완료) — 실제 CCh view·16h/0Fh 추천/친구·현재 옵션/표/응답 guard를 연결했다. 실제 TCP23BYTE/EOF·집중5·Electron558·lint 통과. 최종 서버 owner는후속. [근거](docs/elecpj-root-directory-1657-20261203.md)
    - [ ] EL-9a2 소켓·패킷(14단위) — `SocketDevice`·`LocalAddressDevice`·`AddressCodec`·`NetworkPump`·`Transceiver*`4·`PacketRecord`·`PacketRegistration`·`PacketObservers`·`ConnectionState`·`Routing`·`RootBroadcast`. 완료 기준: 루프백 접속·패킷 왕복 시험 대응.
      - [x] EL-9a2a 연결 번호·반납 API(E1636 완료) — 일반256/대기32/Challenge51표·원문 negative 관문·현재 sender/승격/close/종료/진단·부분 실패. 집중6·공유 Root32/Electron441·정기Node26 7,143/7,143·lint/대응표/경계 통과. 실제 소켓/전송은 후속이다. [근거](docs/elecpj-root-connection-state-1636-20261203.md)
      - [x] EL-9a2b 주소/로컬 조회 API(E1637 완료) —20BYTE/80BYTE 문법·5x30BYTE 고리·동기 이름/Up LAN 장치 경계. 실제 Windows 숫자85행·집중6·Electron447/lint/대응표/경계 통과. 실제 OS 조회는후속. [근거](docs/elecpj-root-address-1637-20261203.md)
      - [x] EL-9a2c1 Node TCP 소켓(E1638 완료) — 실제 비동기 listen/connect·수락/준비·BYTE/EOF·backpressure·주소·독립 자식/닫기·취소/재사용. 실제 루프백 집중8·Electron455/lint/대응표/경계 통과. UDP/Select/이전은c2, 실제 서버/앱 기동은후속. [근거](docs/elecpj-root-tcp-1638-20261203.md)
      - [x] EL-9a2c2 UDP/Select/이전(E1639 완료) — 실제 데이터그램·세64칸 현재 집합/대기/오류·같은 native/토큰 소유권 이전·CCh/peer·Native close를 연결했다. 실제 루프백17·Electron464·lint/대응표/경계 통과. Node OS 경계 adapt이며 실제 서버/앱 기동은 후속이다. [근거](docs/elecpj-root-udp-select-1639-20261203.md)
      - [x] EL-9a2d NetworkPump(E1640 완료) — 현재256/32/51×40·64칸·timeout/유휴 종료·callback 뒤 현재 슬롯을 이식했고 JS -0을 원문 정수0으로 고쳤다. 실제 Select/UDP 포함 집중8·Electron472·정기 웹 Node26/22 각7,143·lint·대응표/경계 통과. [근거](docs/elecpj-root-network-pump-1640-20261203.md)
      - [x] EL-9a2e PacketObservers(E1641 완료) — 32종 동적 길이/진단·signed BYTE·하위WORD·현재 필드 재조회를 이식했다. 실제 CPP2,770관측의 전체 BYTE/진단/오류 일치·집중3·Electron475·lint 통과. 최종 등록은 후속이다. [근거](docs/elecpj-root-packet-observers-1641-20261203.md)
      - [x] EL-9a2f PacketRecord(E1642 완료) — 사용자 Diagnostics의 실제21BYTE 접두/선언 본문·여섯 쓰기/현재 시계·열기 실패/부분 파일과 Bind owner를 연결했다. 집중4·Electron484·lint 통과. 실제 서버 owner 접합은 후속이다. [근거](docs/elecpj-root-packet-record-1642-20261203.md)
      - [x] EL-9a2g Transceiver 내부·owner·수신·송신/Pump(E1643~E1648 완료) — 같은 현재 Node/Socket/표의 공개 API 접합을 마쳤다. 실제 앱 서버 owner는후속이다.
        - [x] EL-9a2g1 내부 Node/guard/헤더/폐기(E1643 완료) — 독립 현재 Node·실제 owner의 최외곽 대여·헤더 폭/후행 보존·단일/집합 폐기7f/80·손상/중첩 거부를 이식했다. 집중5·Electron484·lint 통과. 실제 owner/수신/송신은 후속이다. [근거](docs/elecpj-root-transceiver-internals-1643-20261203.md)
        - [x] EL-9a2g2 실제 owner·생성/반납(E1644 완료) — 실제 생성·두 시각/ff 물리·번호 공개/실패·CCh socket 이전·2번 종료/깊이와 기본 반납을 연결했다. 실제 집중6·Electron490·정기 웹 Node26 7,143·lint 통과. E1644 시점 후속이던 buffered 소멸·수신/송신/Pump는 g3~g5에서 완료했다. [근거](docs/elecpj-root-transceiver-owner-1644-20261203.md)
        - [x] EL-9a2g3 수신/수락(E1645~E1646 완료) — async 분배와 실제 owner/Node/Socket의 부분 입력·현재 callback·pending 수락을 연결했다. 후속 Send/Flush/Pump는 g4~g5에서 완료했다.
          - [x] EL-9a2g3a Root 비동기 분배 입구(E1645 완료) — 단일/집합/직접 호출의 await 동안 같은 핀·깊이·현재 등록/소멸과 원문 순서를 보존한다. 집중5·Electron495·lint 통과. 고정 대응표 밖 Node host 확장이며 실제 Receive/Send 접합은 후속이다. 웹 동기 분배기는 변경하지 않았다. [근거](docs/elecpj-root-async-dispatch-1645-20261203.md)
          - [x] EL-9a2g3b 실제 수신/수락(E1646 완료) — 공개 ReceiveOne·같은 private Adopt/pending·부분 헤더/본문·현재 observer/async 분배와 수명/반납을 연결했다. 집중9·통합20·실제 루프백3·Electron512·lint 통과. 앱 서버 기동은 후속이다. [근거](docs/elecpj-root-transceiver-receive-1646-20261203.md)
        - [x] EL-9a2g4 직접/집합 송신·flush(E1647 완료) — 공개 송신/부분 쓰기·재할당·현재 기록·실제 buffered 소멸을 같은 Node에 연결했다. 집중9/통합29·Electron518·lint 통과. [근거](docs/elecpj-root-transceiver-send-1647-20261203.md)
        - [x] EL-9a2g5 최종 Pump 접합(E1648 완료) — 실제 Node/Select·수신/flush·현재 표와 await 재진입/수명 관문을 공개 API에 연결했다. 실제 UDP/두 owner TCP·집중6·Electron558·웹 Node26/22 각7,143·lint 통과. [근거](docs/elecpj-root-transceiver-pump-1648-20261203.md)
      - [x] EL-9a2h 전역 패킷 등록 API(E1649 완료) — 실제 표의 reset/Install 순서·104표/102등록·9NULL·현재 진단·await guard를 연결했다. 집중4·Electron527·lint 통과. 구체 수신 모듈/앱 서버 owner는후속. [근거](docs/elecpj-root-packet-registration-1649-20261203.md)
      - [x] EL-9a2i Root 라우팅 API(E1652 완료) — 현재 일반1번 송신/NULL 직접 호출·17h 원격188BYTE mirror·현재 표/진단을 연결했다. 집중4·Electron544·lint 통과. 최종 CCh/서버 owner는후속. [근거](docs/elecpj-root-routing-1652-20261203.md)
      - [x] EL-9a2j Root 안내/차단·메인 접합(E1653 완료) — 실제 local CCh/NULL·41h 일반/확장·차단값·현재51표와 메인/예약 await를 연결했다. 집중4/통합12·Electron558·lint 통과. [근거](docs/elecpj-root-broadcast-1653-20261203.md)
    - [ ] EL-9a3 로그인·서버 목록·참가자(4단위) — `LoginRequest`·`ParticipantState`·`ServerList`·`ServerListFile`. 완료 기준: 로그인·목록 시험 대응.
      - [x] EL-9a3a Root 로그인 요청 API(E1654 완료) — 현재20BYTE 주소/signed존·요청 사본/await와 실제 pending 소켓 이전·단일 Claim·미소비 반납을 연결했다. 실제 TCP2·집중4·Electron558·lint 통과. CCh 본체/OS 조회/최종 owner는후속. [근거](docs/elecpj-root-login-request-1654-20261203.md)
      - [x] EL-9a3b 참가자 초기화 API(E1650 완료) — 실제188BYTE 지정 쓰기·이름/flags·현재 clock과 미작성 필드를 보존한다. 실제 CPP96관측 전체BYTE·집중4·Electron527·lint 통과. 실제 OS/서버 owner는후속. [근거](docs/elecpj-root-participant-state-1650-20261203.md)
      - [x] EL-9a3c 서버 목록 문자열 표(E1655 완료) — 현재 raw 문자열·capacity/중복·case 비대칭·checksum/행 캡처를 연결했다. 실제 CRT270관측·집중5·Electron558·lint 통과. [근거](docs/elecpj-root-server-list-1655-20261203.md)
      - [x] EL-9a3d 실제 서버 목록 파일(E1656 완료) — 실제 binary/EOF/CRLF·긴 줄과 사용자 Saves 쓰기·설치 원본/부분 실패를 보존한다. 집중4/통합9·Electron558·lint 통과. 최종 SharedFileStorage/서버 owner는후속. [근거](docs/elecpj-root-server-list-file-1656-20261203.md)
    - [ ] EL-9a4 대전 Challenge(16단위) — `Challenge*`. 완료 기준: 대전 생성·준비·시작 시험 대응.
      - [x] EL-9a4a CCh 공통 바이트 경계(E1651 완료) — 실제 폭/겹침·첫NUL·CCh 헤더/ff·선택된 host 할당 입력을 연결했다. 집중3·Electron544·lint 통과. OS allocator/최종 owner는후속. [근거](docs/elecpj-root-challenge-detail-1651-20261203.md)
      - [x] EL-9a4b CCh 상태/최초 좌표(E1658 완료) — 실제2b80BYTE/미작성 tail·현재 geometry 최초 관문/float32를 이식했다. 실제 CPP3사례/162행·집중3·Electron566·lint 통과. [근거](docs/elecpj-root-challenge-state-1658-20261203.md)
      - [x] EL-9a4c CCh 물리/배치/통신 소유자(E1659 완료) — 독립 현재 물리/token·Root 배치·실제40token 수신/flush/반납을 연결했다. 실제 UDP/집중5·Electron566·lint 통과. OS allocator/최종 owner는후속. [근거](docs/elecpj-root-challenge-store-1659-20261203.md)
      - [x] EL-9a4d1 실행 부모/등록/종료 API(E1660 완료) — 현재 view/scratch·송신·실제 등록/대여·종료 순서를 연결했다. 집중5/통합16·Electron582·lint 통과. 전체 Runtime은partial. [근거](docs/elecpj-root-challenge-runtime-1660-20261203.md)
      - [ ] EL-9a4d2 전체 CCh 본문 조립 — 아래 wire/참가자 표 외 남은 Chat/제어/Login/Tick 등의 실제 함수를 포트한 뒤 생성 시 고정 함수 표와 최종 서버 owner에 연결한다. 누락 body의 오류 경로를 성공으로 바꾸지 않는다.
      - [x] EL-9a4e CCh wire 작성(E1661 완료) — 공유/지역 packet의 실제 지정 필드·현재 subscriber/미작성 입력·송신을 연결했다. 실제 TCP13/22BYTE·집중5/통합16·Electron582·lint 통과. [근거](docs/elecpj-root-challenge-send-1661-20261203.md)
      - [x] EL-9a4f CCh 참가자/master/삭제(E1662 완료) — 실제 생성 후속·전투 집계/master/ready·현재 삭제/로그·Root17h 종료를 연결했다. 집중6/통합16·Electron582·lint 통과. [근거](docs/elecpj-root-challenge-participants-1662-20261203.md)
    - [ ] EL-9a5 길드·공유 파일·원격 명령(12단위) — `GuildManagement`·`Shared*`5·`RemoteCommand*`3·`RootControl`·`CommandPages`·`CommandDetail.h`. 완료 기준: 해당 시험 대응.
  - [ ] EL-9b TCP 전송 — 메인 프로세스 `net` ↔ 렌더러 MessagePort, LocalTcpTransport·LocalUdpTransport(서버 탐색)·MissionNetwork·MetaConnectionRuntime. 완료 기준: 두 실행본 사이 연결·패킷 왕복과 렌더러 Node 비노출 유지.
  - [ ] EL-9c LAN UI·로비 — UberLan·LanBattleLobby·MultiplayerOptionsWindow·RawMenuMultiplayer·NativeLocalServerLaunch·RawLocalServerDiscovery. 완료 기준: 서버 찾기·입장·로비 조작 검사.
  - [ ] EL-9d 메타 장면 — Native/ClientMeta* 단위. 완료 기준: 메타 장면 전환·표시 검사.
  - [ ] EL-9e 전투 시작·재접속·저장 — RawOrdinaryBattleStart·RawStateBattleStart·SavedState*·RawBattleReconnect·UberReconnect. 완료 기준: 전투 시작·재접속·상태 복구 검사.
  - [ ] EL-9f cpppj LAN 변경 반영 — 3.6절 LAN 10행 등의 elecpj 판정과 대응표 밖 LAN 신규 14파일. 완료 기준: 행별 elecpj 판정 기록.
  - [ ] EL-9g 실물 검증 — 두 실행본 LAN 전투(사용자 확인)와 cpppj 교차 접속 결과.
- [ ] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 완료 기준: 건별 판정·수정 기록.
  - [ ] EL-10a Edit·UCM 5건(EL-8 뒤) — NB07 새 맵 이름 중복·NB08 User Made Campaign 목록·NB14 MP fort를 Edit로 여는 필터·NB24 UCM 긴 제목·NB33 아이스 타워 섬 삭제. 완료 기준: 건별 재현/수정 검사.
    - [ ] EL-10a1 NB07 새 맵 이름 중복 — E1588이 중복 이름에 NameRequired Tell을 띄우고 같은 입력 창으로 돌린다. 완료 기준: 건별 판정 기록.
    - [ ] EL-10a2 NB08 User Made Campaign 목록 — 완료 기준: 목록 표시 재현/수정 검사.
    - [ ] EL-10a3 NB14 MP fort를 Edit로 여는 필터 — 완료 기준: 목록/열기 거부 검사.
    - [ ] EL-10a4 NB24 UCM 긴 제목 — 완료 기준: 긴 제목 표시 오류 없음 검사.
    - [ ] EL-10a5 NB33 아이스 타워 섬 삭제 — EL-8b4c3 뒤. 완료 기준: 섬 삭제 재현/수정 검사.
  - [ ] EL-10b 멀티 8건(EL-9 뒤) — NB09 길드 태그 메뉴·NB12 Battlemaster 시작 중 입력·NB15~17 원격 애시드 바리케이드/벌프 줍기·내려놓기·NB30 호스트 종료 시 fort 보존·NB31 존/해상도 재시작 로그인 잔류·NB34 원격 HP 표시. 완료 기준: 건별 재현/수정 검사. [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md)
- [ ] **EL-11 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - 완료: EL-11a 패키징 도구·배치(E1523, 고정 도구·`Netstorm.exe` 11.01·원본 PE 아이콘·자산509개·외장 fonts·Windows x64 실제 실행) · EL-11b1 Windows x64 bat(E1525, 입력/취소·한글/공백 경로 ZIP·압축 해제 실제 실행) · EL-11b2 Windows ARM64 bat(E1525, ZIP 생성·PE0xaa64 정적 검사) · EL-11e favicon·창 아이콘(E1524, 응답 바이트 동일·창16/32픽셀 차이0). [a](docs/elecpj-packaging-20261201.md) · [b1·b2](docs/elecpj-windows-distribution-20261201.md) · [e](docs/elecpj-icons-20261201.md)
  - [ ] EL-11b Windows x64·ARM64 bat — b1·b2 완료, ARM64 실제 실행 b3는 남음.
    - [ ] EL-11b3 Windows ARM64 실제 실행 — ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인.
  - [ ] EL-11c 리눅스 x64·ARM64 sh — ZIP의 `chrome-sandbox` 권한 손실·비특권 user namespace 제한 대응과 창 아이콘 실제 표시(EL-11e 후속) 포함.
  - [ ] EL-11d 맥 arm64 sh — macOS에서 실행, ad-hoc 서명, 앱 아이콘 실제 표시(EL-11e 후속).
- [ ] **EL-12 보안·외부 접속.** CSP(모드 iframe·Worker 호환), 창 이동/새 창 차단 검증, 권한 목록, 외부 접속 문서(AGENTS 외부 접속 규칙). 완료 기준: 검사와 문서.
  - [ ] EL-12a CSP — `elecpj/app/index.html`에 모드 iframe·Worker와 호환되는 정책. 완료 기준: 모드·게임 실행 중 CSP 위반0.
  - [ ] EL-12b 탐색·권한 — `will-navigate`·`setWindowOpenHandler` 차단과 권한4종(`fullscreen`·`pointerLock`·`clipboard-read`·`clipboard-sanitized-write`)의 출처별 검사. 완료 기준: 차단/허용 시험.
  - [ ] EL-12c 외부 접속 문서 — 로컬 서버 접속 외 외부 접속 기능(세 링크 프로토콜, EL-7 CDP/MCP 로컬 한정)을 문서화. 완료 기준: 문서와 정적 감사.
- [ ] **EL-13 문서·기술 도움말.** Netstorm.exe 외 실행 파일 여부·사용법, README 공통 상태(일괄 갱신 때). host판정의 TechnicalHelp2는 임의 외부 실행기 대신 앱 내부 기술 정보/도움말로 대체한다. 완료 기준: 기능·사용법·문서 갱신.
  - [ ] EL-13a 실행 파일·도구 사용법 — Netstorm.exe 외 실행 파일 유무(로컬 서버는 내장)와 `elecpj/tools` 검사 도구 사용법. 완료 기준: 사용법 문서.
  - [ ] EL-13b elecpj README 현행화 — `elecpj/README.md`의 ‘현재 단계’ 줄은 단위·README 최신화 때 따라 고친다. 폴더 구조는 EL-0 당시(main 2파일·preload kind/info/quit)에 머물러 `main/` 18파일·`src/editor`·`src/host`·`src/platform`·`tools` 도구가 빠졌다. 완료 기준: 구조·명령 설명 갱신.
  - [ ] EL-13c 기술 도움말 — host 판정의 TechnicalHelp2를 앱 내부 기술 정보/도움말로 대체. 완료 기준: 기능과 검사.

### 7.5 사용자 결정과 남은 대기

- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정·AGENTS 반영(2026-12-01): webpj는 Google Fonts CDN, elecpj는 배포판 `fonts/`의 웹폰트만.** elecpj는 오프라인에서도 써야 하므로 사용하는 글꼴을 모두 배포판 `fonts/`에 두고 CDN을 쓰지 않는다. 사용자 결정 뒤 AGENTS `309ffd034`가 공통 글꼴 줄을 같은 내용으로 고쳐 문구 충돌이 해소됐다. E1508의 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf` FontFace 적재와 E1523 외장 fonts 배치가 이와 맞고, 다른 OS 배포(EL-11c·d)도 같은 글꼴을 동봉한다. webpj 쪽 문구 변화는 3.5절 결정 대기다.
- **D-EL-5 확정(2026-12-02 사용자 결정): 첫 Edit 로딩창을 elecpj 재개 첫 작업으로 한다.** 로딩창을 메뉴 처리 중에도 띄우는 공유 소스 부분은 webpj 작업(EL-EDLOAD-0)으로 먼저 하고, EL-EDLOAD-1~2 뒤 EL-8b4b2b2b로 재개한다. Edit 목록의 두 열 배치는 원본과 같다(사용자 확인). [7.4](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** `3d4fe4701`로 주석 규칙·작업 전 읽을 문서·진행 요약·디컴파일 불필요·favicon 대상에 elecpj가 들어갔다. ‘Netstorm.exe 외 실행 파일 사용법 문서화’ 대상이 cpppj·dotnetpj뿐인 것은 의도다: Electron에서는 R.exe 같은 별도 실행 파일을 만들 수 없어 로컬 서버를 본 게임에 내장하므로 elecpj는 `Netstorm.exe` 외 실행 파일을 만들지 않는다(EL-9a 로컬 서버도 게임 안). 버전 표기 줄의 `wepbj` 오타는 사용자가 고쳤다(`4b9eb5a34`). 배포 스크립트 규칙은 elecpj 항목이 cpppj·dotnetpj 규칙을 따른다고 적어 해결됐다.

## 8. 정리 기록

**2026-12-02 두 번째 정리(E1602 뒤, 사용자 요청 일시 중지 상태).** 정리 직전 전문을 [E1602 뒤 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1602)에 바이트 수(127,866)·SHA-256과 함께 보관했다. 직전 정리 `9f763bd07`·`cd27b63fd` 뒤 WB 커밋 69개(E1542~E1602)를 반영했고 CP·AGENTS 변경은 없었다. 대응표 재실행은 webpj 판정 필요0·대응표 밖46파일, elecpj 210행(todo159) 그대로다.
- **옮긴 것:** 0.1의 E1542~E1602 단위별 문장(마지막 완료 단위·주기·재개 상태·E1567 공용 기반)과 완료 이력 줄44개, 7.4 EL-8의 단위별 ‘완료’ 문장과 끝난 세부 [x] 상세(→ 단계별 요약 줄), 8절 E1541 뒤 기록.
- **[x]로 바꾼 것:** EL-8b2·b2d·b2d5·b2d5b(근거 E1560 실제 checkpoint의 기존 전체/손상/실패·반납, E1582 앱 checkpoint, E1585 제품 기존 맵 실제 창). 바로잡은 것: 경계 표지 58→57파일(E1598).
- **나눈 것:** EL-8b3a2 → c~e, EL-8b3b → b1, EL-8b4c → c1~c3, EL-8d → d1·d2, EL-8e → e1~e4, EL-9a → a1~a5, EL-10a → a1~a5.
- **정리 중 사용자 요청:** 첫 Edit 목록 로딩창 EL-EDLOAD-1~2 등록(7.4 EL-8 아래, 공통 계약 LEFT_JOBS.md CP-EDLOAD).
- **정리 직후 사용자 결정·후속:** D-EL-5(EL-EDLOAD를 재개 첫 작업으로, 공유 로딩창은 webpj 작업 EL-EDLOAD-0으로 먼저; 목록 두 열 배치 확인), elecpj 대응표 `NativeFortSnapshot.cpp`·`RawCampaignNewFort.inc` 행 판정(7.4 EL-8c·6절 집계), `docs/elecpj-saved-state-delete-20261202.md`의 LAN 복구 거래 담당 단계 오기 EL-7→EL-9 교정.

**이전 정리.** 2026-12-02 E1541 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261202-through-wb04-e1541), `9f763bd07`)·2026-12-01 E1520 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1520))·E1505 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj))·2026-11-30([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261130-through-wb04-e1504-m4))·2026-11-29 E1504 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1504))·E1488 뒤([보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261129-through-wb04-e1488))·2026-11-27 정리1381([E1380 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380), [정리/검증 근거](docs/handoff-cleanup-1381-20261127.md))와 그 앞의 기록은 보관본의 날짜별 원문 7·8절에서 확인한다. AGENTS.md 기준은 `faecb9cb`(15차)·`2c8ca3bf`(글꼴)·`d047bf9a`(실행 파일 아이콘)·`11b16b77`(favicon)·`1fc63cb1`(정리 규칙)·`33aae129`(4차 와이드·8차 FSR)·`5920ad91b`(elecpj 신설)·`3d4fe4701`(elecpj 보완)·`29286ba26`(elecpj 4차 MCP)·`4b9eb5a34`(버전 줄 오타)·`309ffd034`(글꼴 문구)까지 반영했다. 그 뒤 `407527a9a`·`e831e3a09`·`b597a149e`는 dotnetpj 16차라 WB 변화가 없다.
