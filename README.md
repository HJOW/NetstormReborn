Netstorm - Reborn
-------------------------------------------------------------------------

**한국어** | [English](README.en.md)

# 개요
Activision 사에서 1997년도에 개발 후 한참 전에 손 놓은    
Netstorm - Islands at war 게임을    
AI 를 이용해 되살리는 프로젝트입니다.
    
    
최우선 목표는 일단 게임이 윈도우 10, 11 에서도 버그 없이, 기존 게임과 거의 동일한 경험을 제공하도록 합니다.
    
     
게임 부활 작업은 4가지 서브프로젝트로 나뉘어 진행됩니다.
- cpppj - C++ 기반으로 개발, 기존 게임 또한 C++ 개발이 추정되는 만큼 최대한 기존 게임 참조, Windows 전용
- dotnetpj - C# Mono 기반으로 개발, cpppj 진행으로 얻은 소스코드를 참고하여 닷넷 플랫폼으로 포팅, 다양한 플랫폼 지원
- webpj - HTML/JavaScript 기반으로 개발, 웹에서 캠페인을 편리하게 경험할 수 있도록 개발, 웹 브라우저가 지원되는 모든 플랫폼을 지원하나, 일부 기능은 구현하지 않을 예정
- elecpj - electron 기반으로 개발. webpj 의 소스를 사용합니다.
    
webpj 는 바로 즐길 수 있습니다. [https://shuttingstars.pages.dev/etc/netstorm/](https://shuttingstars.pages.dev/etc/netstorm/)

# 현재 개발 진행상황

**2026-12-06 기준:** 주력 `cpppj`는 제품1448/표시11.01이며 최신 배포 ZIP은1431(제품1428)입니다. 2026-11-29 사용자 결정의 출력 프레임 기본/향상(1390)·6개 언어(1392~1394)·14차 QuickJS 모딩(CP-MOD-1~5, 1396~1429)과 MOD 제작자용 안내(1431)를 마쳤고, 1433 사제 훈련 완료 표시, 1435 메인 메뉴 타이틀 화면 높이 확대, 1438~1440 최초 Edit 이관 로딩창·4파일마다 진행률, 1441~1443 타이틀 로컬 AI 2배 업스케일(RGB 표시), 1446~1447 로컬 서버 UDP 첫 bind 공유(CP-UDPREUSE-1~2), elecpj 대조에서 찾은 1448 LAN 일반 전투 로그인의 Surrounded 중앙섬 영역 읽기 교정을 반영했습니다. 2026-12-02 사용자 제보의 캠페인3-3 아크 스파이어 빔 예외는 cpppj1444와 webpj·elecpj E1611에서 고쳤고 dotnetpj도 1.565~1.576에서 반영했습니다(실제 장면 회귀는 아크 스파이어 본체 이식 뒤). `dotnetpj`는 이어 1.577~1.736에서 로딩 UI 앞 단계(H-1f3a)로 멀티플레이 메타맵(대기 지도)의 객체 안내·참가자·전투·수송, 메타맵 화면(State19)과 접속·로그인·진행 창, LAN 전용 TCP·UDP 연결과 Game 결선, 메타 State 분배(접속·로그인·전투방·서버 발견·로컬 서버 실행/검색), Native 전투 시작(State7) 앞부분을 이식했고, 1.737~1.811에서 준비된 일반 전투 Session·Zone·Login 장치(자기/원격 Fort·중앙섬·참가자 섬·간헐천 배치)와 로그인 상태 분배·자연 State7 소비와 즉시8·재접속 정리·LAN client→host 승격(State15), 최초 Edit 이관 로딩의 실제 GUI·Edit 저장 뒤 메뉴 왕복, 실제 전체 로그인·로딩 창 반납·자연 State7→8 실패/재진입 반납(1.808~1.811)을 이었으나 메뉴에서 시작하는 메타 접속·동기 월드 진입과 HUD·입력·규칙이 남아 아직 플레이할 수 없습니다. `webpj`는 고정 이식 대상을 모두 옮긴 상태에서 사용자 확인을 기다립니다(사용자가 캠페인1-1~3-1을 직접 완주). 2026-12-01에 신설한 Electron 판 `elecpj`는 Edit의 섬·Test Battle·시나리오 편집(E1604~E1631)에 이어 앱 안 로컬 서버(cpppj `R.exe`에 해당) 이식과 보호된 서버 기동/종료(E1632~E1692)를 마쳤으며, 게임 쪽 LAN 접속은 E1693~E1721에서 TCP·UDP 전송, 앱 내장 서버 공지 수신과 Root 접속·로그인, 로컬 서버 검색·내부 서버 시작, 발견한 주소로의 실제 Challenge 접속까지 옮겼고, E1722~E1762에서 메인 Multiplayer 메뉴·LAN 선택/주소·대기실 화면과 개발/배포 두 앱의 실제 입장/취소를, E1763~E1816에서 일반 전투 시작 앞단(완료 규칙·상태 시작 수신·State7 캡처/World·Login·자기/원격 Fort·참가자 섬·Surrounded 중앙섬), 제품 대기실 Start/Ready·Cancel 복귀, Native 장기 송신·공통 삭제 장치를 이은 뒤 사용자 요청으로 일시 중지했습니다(두 Ready·두 앱 Start 뒤 실제 LAN 전투·메타맵 장면·재접속은 남음). 메인 메뉴 타이틀 확대와 업스케일은 네 판본 모두 반영했습니다.

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 범위 |
| --- | --- | --- |
| **cpppj — C++ 복원판** | **플레이 가능.** 일반31미션·데모3개, Edit/시나리오 편집·스커미시·TCP/IP 로컬 멀티플레이·Outpost, 영어/한국어/일본어/독일어/프랑스어/스페인어, 와이드(화면비별 최대1280 폭)·AA·해상도별 자동 FSR·출력 프레임 기본/향상·난이도·Reset All·로컬 MCP와 QuickJS 모드(단일 플레이 API·모드 관리·LAN 구성 일치)를 구현했습니다. 초기6미션은 다음 단계의 실제 조건을 우측 하단에 배경 없는 글자로 표시하고, 메인 메뉴 타이틀은 화면 높이에 맞춰 확대하고 로컬 AI 2배 업스케일 RGB 그림으로 표시합니다(1435·1443). | 최신 전체34경로 관문은1327(제품1326), 일본어 관문은1362, 최신 ZIP은1431(제품1428·2,136항목, 압축 해제본에서 모드 꺼짐/켜짐·오류 복구와 동봉 예제 실행 확인)입니다. 실제 TCP의 생산/건설·호스트 인수·기존 ID 복구와 모드 구성 불일치 거부를 확인했고 실물 LAN·자연 완주·전체 화면/음향 동일성·모국어 문장 교정과 물리 환경은 사용자 확인입니다. 최초 Edit 이관 로딩창·4파일마다 진행률(1438~1440), 아크 스파이어 빔 예외 수정(1444), 로컬 서버 UDP 첫 bind 공유(1446~1447)와 LAN 로그인의 Surrounded 중앙섬 영역 읽기 교정(1448)을 마쳤으며, CD10.72 실행 복원과 한국어 선명도(D8)는 보류입니다. |
| **dotnetpj — C# + MonoGame** | 실행 경로는 `Netstorm.Game`/`Netstorm.exe` 하나이며 타이틀·인트로 영상·메뉴·Edit 목록·세션 적재·월드 수집/타일·일반 객체 그림·HUD/미니맵/생산 덱 일부를 연결했습니다. 1.275~1.414에서 실제 게임 장치 준비(파일 선택/저장·주문·피해 분배·Devastation·Kernel 등록·CarrierDrop/PriestPrayer·Builder·건설/운반물 고정 수신·운반체 회피·비용 표시)를, 2026-12-02 재개 뒤 1.416~1.439에서 그 장치들의 Game 자동 설치·호출과 자동 Fort State·Fort Poll 게이트(H-1f1·H-1f2)를 이었고, 1.440에서 타이틀 업스케일을 적용했으며, 1.442~1.564에서 로딩 UI 앞 단계(H-1f3a: 메타맵 전투/참가자 장치·채팅 기록·항해 오류 안내·위치 음향·객체 안내 UI 소유 등)를 진행했습니다. 2026-12-04에는 1.565~1.576에서 아크 스파이어 수정을 반영하고, 1.577~1.736에서 객체 안내 Game 결선, 메타맵 참가자·전투 패킷 수신과 게임 내부 수송, 메타맵 State19 본체·화면 표시, 메타 접속·로그인 상태와 진행(로딩) 창, LAN 전용 TCP·UDP 연결과 메타 State19~38의 Game 분배, 전투 시작 Source와 Native State7 앞부분을 이식했습니다. 2026-12-05~06의 1.737~1.811에서는 준비된 일반 전투 Session·Zone·Login 장치(자기/원격 Fort·중앙섬·참가자 섬·간헐천 배치·파일/타이머)와 일반 전투 수송, 로그인 상태 분배·자연 State7 소비와 즉시8(호스트·LanClient 실제 TCP)·재접속(63h) 정리·LAN client→host 승격(State15 서버 인수), 최초 Edit 이관 로딩의 실제 GUI 확인·Edit Fort 월드 표시·저장 뒤 메뉴 왕복, 전체화면 가장자리 스크롤(R5-5a), 실제 전체 로그인·로딩 창 반납·신규 LAN 물리/Editor Composite·자연 State7→8 실패/재진입 반납(1.808~1.811)을 이었습니다. 동기 월드 진입·메뉴의 메타 접속·나머지 표시·입력·규칙 연결이 남아 **아직 플레이할 수 없습니다.** | 메뉴12장면은 cpppj와 일치했고 1.415의 확대 타이틀 영역도 네 화면 크기에서 차이0입니다. 시작 상태 일치는0/34입니다(1.175, 34경로 진입/대기 모두 정상 종료). 정기 전체 회귀는 4단위마다 수행하며 최근1.811에서9,646건이 통과했습니다(실패0, DN-REG-1은1.807 해결, Windows 음향 선택 검사2건 미실행, 숨긴 SDL 창 간헐 실패는 1.716 격리 뒤 재발 없음·원인 미확정). CP1444 아크 스파이어 0×0 수정은 1.565~1.576에서 반영했고(DN-ARC0-1~2), 실제 장면 회귀(DN-ARC0-3)는 아크 스파이어 본체를 이식한 뒤에 합니다. CP1448 Surrounded 영역 읽기 결함은 DN에 없고(1.753부터 정적 영역 읽기) 대응표 base 갱신만 DN-CP1448-1로 남았습니다. R4 2/8·R5 2/5이며 튜토리얼 안내 표시 DN-TUT-2~4(목표 카탈로그 DN-TUT-1은1.791)·해상도/FSR 자동 전환 DN-RES-1~4(1.804에서 수동 FSR 토글만 제거)·출력 프레임 DN-FR-1~4·6개 언어 DN-LANG-1~4·모딩 MOD-2~5·16차 DLSS 4.5 검토(DN-DLSS-1~3)가 남았고, 최초 Edit 이관 로딩창(DN-EDLOAD-1·2)은1.651~1.653·1.792~1.796에서 실제 GUI까지 확인했습니다. 생산 격자 정렬 DN-GRID-1~2는1.230에서 마쳤습니다. |
| **webpj — HTML + JavaScript** | **브라우저에서 플레이 가능.**31미션·데모·스커미시(Outpost 포함), 영어/한국어/일본어/독일어/프랑스어/스페인어, 게임 메뉴/채팅·생산/건설·전투/AI·진행 저장·설정/진행 JSON 복사·WebMCP·모드 관리와 공식 튜토리얼6개의 다음 단계 조건 안내를 제공합니다. 출력 프레임은 원본 기준 ‘기본’만 쓰고 ‘향상’은 잠금 표시합니다(E1503). 메인 메뉴와 ‘클릭하여 시작’ 화면의 타이틀은 화면 높이에 맞춰 확대합니다(E1541). 사용자가 캠페인1-1~1-6·2-1~2-5·3-1과 사제 훈련8개(‘비밀’ 제외)를 실제로 완주했습니다(2-4·2-5·3-1은 E1550 기록). | 기준 판 이식1,007단위를 마쳤고 그 뒤 cpppj 변경도 판정을 마쳐 판정 대기는0행입니다(CP1444 아크 스파이어 수정은 E1611, CP1448 Surrounded 영역 읽기 교정은 E1774에서 반영, 대응표 밖 새 cpppj 파일48개는 재기준선 때 등록). 메뉴8장면(타이틀 확대 전 원본 크기 기준)·Tutorial1 시작3화면비·Tutorial1~3 완주 L3와 허용 구간·캠페인16개 체크포인트를 cpppj와 0픽셀로 대조했습니다. 최신 정기 전체 회귀는 E1816의 Node26·Node22 각 7,185/7,185입니다. 캠페인3-2~3-5·‘비밀’·튜토리얼 후반 등 M4 사용자 확인, M5 물리 표시/청취, DN 구현 뒤 모드 적합성 대조, 재현 자료가 필요한 버그14건이 남습니다. |
| **elecpj — Electron** | **개발 중(2026-12-01 신설, 2026-12-06 E1816까지, 사용자 요청으로 일시 중지).** webpj 게임 소스를 그대로 쓰는 실제 창에서 클릭하여 시작 → 타이틀 → 메뉴 → 미션 진입까지 동작합니다. 로컬 글꼴(외부 요청0), cpppj와 같은 형식의 `Saves/options.cfg`·색표 캐시·`logs/yyyyMMddHHmmss.log`, 읽기 전용 설치, Reset All 뒤 종료, 게임 종료, 7개 해상도 즉시 적용, 전체화면 전환/확인 복구와 모니터 끝 가장자리 스크롤을 연결했고, Windows x64 배포 ZIP을 풀면 원본 아이콘의 `Netstorm.exe`로 실행됩니다. Edit는 맵 목록(두 열 스크롤)에서 기존/새 맵을 실제 편집 화면으로 열고, Save as 저장·재열기·메인 메뉴 복귀와 다리 품질·소유자(SetOwner) 변경·Hard 다리 삭제(E1542~E1602), 첫 이관 로딩창·다른 객체 메뉴·F8 이동·섬 추가/드롭/저장·지형 삭제·Test Battle 진입/복귀·시나리오 편집/저장(E1604~E1631)까지 실제 마우스로 동작합니다. 앱 안 로컬 서버는 cpppj `root` 57단위를 모두 옮겨(port45·adapt12) 실제 루프백 TCP/UDP로 검사했고, 보호된 경로로만 기동·종료하며 게임 종료·창 닫기 때 서버 종료를 기다립니다(E1632~E1692). 게임 쪽 LAN 접속은 TCP 프레임·연결 수명·입장 정책·호스트 이름 조회·bind(E1693~E1704)에 이어 UDP 탐색 세션·앱 내장 서버 공지 수신, Root 접속·로그인과 서버 목록 저장, 실제 게임 Client의 생성·최종 반납(E1705~E1716), 로컬 서버 검색·내부 서버 시작·발견한 주소로의 실제 Challenge 접속(E1719~E1721), 검색·로그인·Native 전체 저장·Fort/서버 선택과 대기실 합의(E1723~E1759), 메인 Multiplayer의 LAN 선택/주소·대기실 화면과 개발/배포 두 앱의 실제 입장/취소(E1760~E1762), 일반 전투 시작 앞단(E1763~E1774), 제품 대기실 Start/Ready·Cancel 복귀(E1787), Native 로그인/게임플레이 수신과 장기 송신·공통 삭제 장치(E1788~E1816)까지 옮겼습니다. 두 Ready·두 앱 Start 뒤 실제 LAN 전투·메타맵 장면·재접속·검색 두 앱 마감과 FSR·리눅스/맥 배포는 아직입니다. | 게임 코어는 webpj의 L2·L3 판정을 공유합니다(웹 기본값 화면 0픽셀). cpppj와 직접 맞춘 것은 options.cfg 왕복·해상도 표·로그 규칙, Edit 목록/메타 분류와 편집 부모 장치의 원본 관측·cpppj 대조, Electron이 저장한 Fort를 cpppj가 열어 저장하고 다시 Electron이 여는 양방향 교차 열기(7,269자산·896다리 일치, E1602), 시나리오 저장 바이트(E1621~E1625)와 로컬 서버 부품·LAN 패킷/저장 장치·일반 전투 시작 앞단 모듈의 cpppj 관측 대조, 창 아이콘16/32픽셀 차이0이며, Electron 창의 cpppj 오라클 대조와 승리·완주 확인은 아직입니다. 단계 진행은5/14(EL-0~4 완료, EL-5·8·9·11 일부)입니다. |

원본에 없던 **튜토리얼 진행 조건 안내는 공통 요구**입니다. cpppj(1371~1372)와 webpj(E1386~E1389, elecpj는 같은 소스 공유)는 구현·허용 범위 검증을 마쳤고, dotnetpj는 조건/문구 데이터(DN-TUT-1)를 1.791에서 마쳤고 표시·진행 수명·검증/배포(DN-TUT-2~4)가 남았습니다. [공통 적용 계약](docs/tutorial-objectives-porting-20261127.md)·[cpppj 인계](LEFT_JOBS.md)·[dotnetpj 인계](LEFT_JOBS.dotnetpj.md)·[webpj·elecpj 인계](LEFT_JOBS.webpj.md).

2026-11-28 이후 공통 후속도 같은 방식으로 나눠 기록합니다. Tutorial6 크로스보우 가격 변수·미션 중 난이도 변경 차단·정지한 건설 커서 재판정은 세 프로젝트 모두 반영했고(CP1382~1383·DN1.215·WB E1486~E1487), dotnetpj·webpj는 F3 채팅 닫기·작성 문장 보존도 맞췄습니다. AGENTS 4·8차 해상도 변경(화면비별 최대1280 폭, FSR은1920·2560·3840 폭 출력)은 cpppj1384·webpj E1488(웹은 FSR 제외)에 반영했고, cpppj는1389에서 FSR을 선택한 해상도에 따라 자동으로 켜고 끄도록 바꿨습니다. dotnetpj는 정책 일부(1.229)와 Options 수동 FSR 토글 제거(1.804)만 들어가 DN-RES-1~4가 남았습니다. CP1386 생산 격자 보완은 dotnetpj1.230·webpj E1491~E1492에서 맞췄고, 스커미시 선택 아이콘(CP1387)은 webpj E1489에 반영했으며 dotnetpj는12차 작업 때 반영합니다. 2026-12-01 사용자 요청의 메인 메뉴 타이틀 화면 높이 확대(원래 비율·가로 중앙, 메뉴 단추 크기·입력 유지)는 네 판본 모두 반영했고(CP1435·DN1.415·WB/EL E1541), 2026-12-02 요청의 타이틀 로컬 AI 2배 업스케일(1278×960 RGB)도 네 판본에 적용했으며(CP1442~1443·DN1.440·WB/EL E1603), webpj·elecpj는 ‘클릭하여 시작’ 화면에도 같은 배경을 씁니다. [해상도 정책](docs/resolution-policy-1280-20261128.md)·[사용자 후속](docs/game-user-followups-20261128.md)·[CP1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[메뉴 타이틀](docs/main-menu-full-height-20261201.md).

2026-11-29 사용자 결정 세 가지도 공통 요구입니다. ① **출력 프레임:** 숫자 FPS 상한 선택을 없애고 기본(원본10.78의 대상별 출력, 기본값)/향상(보간으로 모든 동적 출력의 프레임 수를2배) 두 선택지로 바꿉니다. cpppj1390·배포1391과 webpj E1503(기본만 사용, 향상 잠금)을 마쳤고 dotnetpj DN-FR-1~4가 남았습니다. ② **6개 언어:** 영어·한국어·일본어에 독일어·프랑스어·스페인어를 더합니다. 원본의 독일어 번역은 재사용했고, 프랑스어·스페인어는 원본 자료가 시험용이어서 새로 번역했습니다(기계 번역 뒤 용어 교정, 모국어 문장 교정은 사용자 확인). cpppj1392~1394·webpj E1504를 마쳤고 dotnetpj DN-LANG-1~4가 남았습니다. ③ **모딩:** webpj가 기준 구현한 공통 모드 API v0.1.0을 dotnetpj에 이어 cpppj도 QuickJS로 제공하기로 했습니다. cpppj는 CP-MOD-1~5(1396~1429)와 MOD 제작자용 안내(1431)를 마쳤고 dotnetpj MOD-2~5가 남았습니다. [출력 프레임 계약](LEFT_JOBS.md#output-frame-quality)·[6개 언어](docs/language-expansion-20261129.md)·[cpppj 모딩 계획](docs/exe/cpp-modding-plan-20261129.md).

**2026-12-02 사용자 요청 — cpppj 완료1438~1440:** 최초 Edit 목록의 이관 중 캠페인과 같은 로딩창을 표시하고, 실제 복사 대상 파일 4개 완료마다 진행률 %를 갱신합니다. 433개 파일의 109회 갱신·재진입/재시작 표시 생략·한국어·오류 정리와 이관/장부 바이트 불변을 확인했습니다(집중49/49·172/172). dotnetpj는 미션 로딩창 본체(`cf570`, DN-EDLOAD-1)를 1.651~1.653에서 이식하고 첫 Edit 이관 표시(DN-EDLOAD-2)를 1.792~1.796에서 실제 GUI까지 확인했으며, elecpj는 공유 메뉴 로딩창 진입점(webpj 작업, 웹 동작 불변)과 EL-EDLOAD-1~2를 E1604~E1606에서 마쳤습니다(실제 배포 503개 목록). webpj에는 Edit가 없고 목록 두 열 배치는 원본과 같습니다. [최종 검증·공통 계약](docs/exe/cpp-edit-loading-1440-20261202.md).

**2026-12-02 사용자 제보 — 아크 스파이어 빔 예외(공통 복원 오류):** 캠페인3-3 ‘잔혹’에서 두 아크 스파이어 사이의 적 워크샾이 파괴되면 그 자리에 생긴 작은 이동 유닛(Dude, TYPE70)이 빔 대상이 되는데, 이 유닛의 정상 0×0 발자국을 이웃 중심 조회가 거부해 게임이 멈추고 오류가 반복됐습니다. 원본 동작이 아니라 복원 코드의 검증 조건 오류였으며, cpppj1444(`RawSquidNeighbors.cpp`)와 webpj·elecpj E1611(`raw-squid-neighbors.js`)에서 하한을 0으로 고치고 실제 Vicious 장면의 150초 자연 파괴·빔 회귀와 브라우저 실제 캠페인 검사를 통과했습니다. **dotnetpj도 1.565에서 같은 하한(`RawNeighbor.cs`)을 고치고 1.567에서 빔·맨 오 워 소환의 중심 계산을 실제 이웃 중심 장치로 연결했으며, 1.566~1.576에서 관련 대응표를 다시 대조했습니다([DN-ARC0-1~2](LEFT_JOBS.dotnetpj.md#arc-spire-zero-footprint)).** 실제 Vicious 장면 회귀(DN-ARC0-3)는 아크 스파이어 본체를 이식하는 R6 단계에서 합니다. [원인·전후 검사](docs/arc-spire-zero-footprint-20261202.md).

## C++ 복원판(cpppj)의 최신 상태

- **미션·조작:** Early Missions6·Priest Training9·캠페인16·데모3, Edit·시나리오 편집과 스커미시를 지원합니다. 원본 방식의 건설·생산·채취/운반·전투/의식·AI, HUD·메뉴·채팅·우클릭·가장자리 스크롤에 방향키 카메라 이동을 더했습니다.
- **튜토리얼 안내1371~1372:** 공식6미션/40단계/39키를 영어·한국어·일본어로 제공하고 실제 gate를 읽기만 합니다. 배경 없는 우측 하단 글자는 창/메뉴에서 가려졌다 복원되고 재시작·전환·이탈 때 정리됩니다. 집중22/22·실제 GUI19경로 종료0입니다. [조건표](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[구현/화면](docs/exe/cpp-tutorial-objective-display-1372-20261127.md).
- **언어:** Options에서 영어·한국어·일본어·독일어·프랑스어·스페인어를 고르고 저장합니다. 한국어는 외부 갈무리11, 일본어는 외부 Noto Sans JP를 사용하고 독일어·프랑스어·스페인어는 원본 비트맵 글꼴의 악센트 글리프를 그대로 씁니다. 일본어 UI·공식43본문·도움말128주제(관문1362)와 유럽3개 언어의 공식129본문(1393)을 번역했으며 번역표는 언어별579키입니다. 독일어는 원본 번역을 재사용했고 프랑스어·스페인어는 새로 번역했습니다. 사람 문장·물리 IME/클립보드 검수는 남습니다. [6개 언어 근거](docs/language-expansion-20261129.md).
- **LAN1364~1380·1446~1448:** 실제 두 프로세스의 로비·전투 시작·시계·서버 인수·신전/골렘·워크샾/다리·기존 ID 재시작 복구를 검증했습니다. 최신1380은 공유 객체7,305/로컬 파생 표면51·SP 일치·세 프로세스 종료0입니다. **사용자 결정대로 전투 중 새 ID 참가 기능은 추가하지 않습니다.** 모드를 켠 LAN은 구성 해시로 모든 참가자의 모드 일치를 확인하고 로비·게임 진입과 기존 ID 복구에서 불일치를 거부합니다(1411~1428). 1446~1447에서는 같은 PC에서 `R.exe`를 먼저 띄운 뒤 서버 찾기가 Windows 10/11에서 막히던 문제를, 서버 UDP 소켓이 첫 bind부터 포트를 공유(`SO_REUSEADDR`, 원본과의 의도적 차이)하도록 고쳤습니다. 실제 R 선실행·서버 없는 상태의 로컬 서버 실행·기존 직접 TCP 대기실을 다시 확인했고(새 검사13/13), 실제 두 PC의 발견은 사용자 확인입니다. 1448에서는 elecpj의 실제 cpppj 대조로 찾은, LAN 일반 전투 로그인의 Surrounded 중앙섬(`SURROUNDED.FORT`) 영역 읽기가 전체 Fort 검사에 걸려 섬 배치 전에 끝나던 복원 오류를 고쳤습니다(창 없는 집중 검사·실제 로그인16사례 대조). 공식 서버·폐기 클라이언트 검증은 비활성 상태입니다. [봇 사용법](docs/testing/cpp-lan-opponent-guide.md)·[최신 검증](docs/exe/cpp-original-lan-scope-1380-20261127.md)·[UDP 공유1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)·[Surrounded1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md).
- **사용자 데이터·설정:** 설정·진행·커스텀 맵·로그는 `%USERPROFILE%\Saved Games\Netstorm\` 아래에 저장합니다. Edit 목록 스크롤·새 맵의 `.english` 생성·시나리오 편집, 확인 후 설정/진행만 초기화하는 Reset All을 제공합니다.
- **화면·장치:**1384부터 기본 최대 해상도는 화면비별1280×720·800·960·1024이며, FSR1.0 사용 가능 시1920·2560·3840 폭 네 화면비 출력을 같은 화면비의1280 폭 입력에서 확대합니다.1389부터 FSR은 지원 해상도를 고르면 자동으로 켜지고1280 이하로 돌아오면 꺼지며 별도 FSR 토글은 없습니다(옛1366/1600·미지원FSR 저장값은 자동 복구). 선택 AA, MCP 조작/PNG/소리 포함 녹화를 제공합니다. 난이도·스커미시도 완료했습니다. [FSR 자동 전환](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md).
- **출력 프레임1390:** Frame Rate60/75/120 선택을 없애고 **기본**(원본10.78의 대상별 출력·기본값)과 **향상**(완성 화면을 보간해 모든 동적 출력의 프레임 수를2배) 두 선택지를 제공합니다. 향상에서도 논리 갱신·난수·공격 판정·재생 속도는 기본과 같습니다. 관련439검사와 기준 상태/화면 대조를 통과했고 물리 화면의 육안/청취 확인은 남습니다. [1390](docs/exe/cpp-frame-output-1390-20261129.md).
- **제품·로그:**11.01 Patch Credits/HJOW·AI 사용·Copyright2026 HJOW를 표시합니다. 사용자 로그의 표시 상세와 Regular SID/TYPE/frame/event 문맥을1377에서 보완했고18/18검사를 통과했습니다. [로그 근거](docs/exe/cpp-error-context-1377-20261127.md).
- **사용자 요청1382~1387:** 정지한 건설 커서의 에너지·공간 재판정(1382), Tutorial6의 `global.crossbowCost`에 실제 windArcher 비용(현 자료550) 공개와 미션 중 Difficulty 변경 차단(1383, 메인 Options는 유지), 1280 해상도 정책(1384), 생산 격자 부모가 삭제된 뒤 패널을 닫을 때 이미 반납된 Form 번호를 다시 지우던 결함 보완(1386, 원본과의 의도적 차이), 스커미시의 AI 수·난이도·동맹·금지 유닛 선택을 Options와 같은 선택 아이콘으로 통일(1387)을 반영했습니다. [1382](docs/exe/cpp-stationary-placement-1382-20261128.md)·[1383](docs/game-user-followups-20261128.md)·[1384](docs/resolution-policy-1280-20261128.md)·[1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[1387](docs/exe/cpp-skirmish-selection-icon-1387-20261129.md).
- **사용자 제보·요청1433·1435:** 사제 훈련 첫 두 단계를 일반 방법으로 통과해도 완료 표시가 남지 않던 문제를, 성공 안내 본문에 공식 완료 키 기록을 덧붙여 보완했습니다(1433, 집중41/41·실제 GUI3회 종료0). 1435에서는 사용자 요청으로 메인 메뉴 중앙 타이틀(`titleMenu.gif`)을 원래 비율대로 화면 높이에 맞춰 가로 중앙에 확대했습니다(메뉴 단추 크기·입력 유지, 관련8/8·네 화면비 실제 실행 종료0). [1433](docs/exe/cpp-priest-training-progress-1433-20261201.md)·[1435](docs/main-menu-full-height-20261201.md).

- **사용자 요청·제보1441~1444:** 메인 메뉴 타이틀(원본639×480)을 무료 로컬 Real-ESRGAN으로 2배(1278×960) 업스케일한 RGB 그림으로 표시하고 가림·캡처·녹화·배포에 포함했습니다(1441 조사·1442 자산·1443 적용, 네 화면비/향상/FSR 실제 실행 종료0). 1444에서는 캠페인3-3 아크 스파이어가 0×0 발자국 유닛을 빔 대상으로 삼을 때의 예외를 고쳤습니다(창 없는 실제 Session/Kernel 장기 검사, 위 공통 제보 문단 참조). [1443](docs/exe/cpp-title-upscale-1443-20261202.md)·[1444](docs/arc-spire-zero-footprint-20261202.md).
- **QuickJS 모딩1396~1431:** webpj와 같은 공통 모드 API v0.1.0(조회 root10·명령7·사건4)을 모드별 QuickJS 런타임(16MiB·JS 스택256KiB·1000ms 한도)에서 실행합니다. 검증을 통과한 정적 ES 모듈만 적재하고 파일/네트워크/OS 기능·임의 평가는 노출하지 않으며 모드 난수는 게임 난수와 분리합니다. 메인/게임 중 Options에서 모드 목록·가져오기·켜기/끄기·교체·삭제(기본 꺼짐)를 하고, 사용자 자료는 `%USERPROFILE%\Saved Games\Netstorm\` 아래 `Mods/`·`Saves/mods.json`에 둡니다. MOD 제작자용 [한국어](docs/modding/mod-development.ko.md)/[영어](docs/modding/mod-development.en.md) 안내와 예제를 배포판에 넣었습니다. [단위별 근거](LEFT_JOBS.md#cpp-modding).
- **최신 배포1431:** 제품1428·2,136항목입니다. 전수 크기/SHA-256 검사와, 한글 경로 압축 해제본에서 모드 꺼짐/켜짐·고정/삭제·오류 복구9프로세스(1429)와 동봉 hello 예제의 실제 모드 실행·tick 로그·종료0(1431), 실행 뒤 설치 파일과 보호 원본 불변을 확인했습니다. 6개 언어 배포의 언어별 메뉴/도움말·저장/재실행 검증은1394입니다. 제품1433 이후의 사제 훈련 보완·메뉴 타이틀 확대/업스케일·최초 Edit 로딩창·아크 스파이어 수정·로컬 서버 UDP 공유·Surrounded 영역 읽기 교정(1433~1448)은 아직 배포 ZIP에 넣지 않았습니다. [최신 배포](docs/exe/cpp-mod-author-guides-1431-20261130.md)·[1429](docs/exe/cpp-mod-distribution-1429-20261130.md).

2026-11-29 사용자 결정의 출력 프레임·6개 언어·모딩까지 마쳤고, 최초 Edit 로딩창·4파일마다 진행률(1438~1440)과 2026-12-04 사용자 결정의 로컬 서버 UDP 첫 bind 공유(CP-UDPREUSE-1~2, 1446~1447), elecpj 대조에서 찾은 Surrounded 영역 읽기 교정(1448)까지 마쳐 현재 cpppj 필수 구현 잔여는 없습니다. 남은 것은 명시 사용자 확인·미결 재현 자료와 보류 사항입니다. 알려진 버그34건의 판정과 사용자 확인 범위, CD10.72 메뉴 이후 보류(재개 시 CD-R1~R4), D8 한국어 선명도는 [cpppj 인계](LEFT_JOBS.md)를 따릅니다. 기존 관문·집중 검사·실제 실행·사람 확인을 구분하며 전체 원본 동일성을 완료로 선언하지 않습니다.

## C# + MonoGame 클론(dotnetpj)의 최신 상태

직역 호스트 `Netstorm.Game`이8비트 논리 버퍼·Gump UI·월드 세션을 제공하는 `Netstorm.Client`를 사용하고 MonoGame이 창·입력·오디오·출력을 맡습니다. R4 세션 조립은2/8, R5 월드 화면은2/5입니다.1.080~1.274에서 미니맵·GumpForm/생산 HUD·일반 객체/효과 그림·객체 정보 메뉴·State UI/Uber·음향/음악/옵션·타이틀과 영어·독일어 인트로 영상·Editor/Fort 파일 설치·적재 경로를 연결했고, 사용자 후속(가격/난이도/F3/정지 커서,1.215)·1280 해상도 정책 일부(1.229)·CP1386 생산 격자 정렬(1.230)을 반영했습니다.1.275~1.395에서는 R4 H-1의 실제 장치 준비로 파일 선택/저장·이름/owner 공유·Fort 자료·checkpoint(H-1a~e), 주문 본체·Native 공통 장치·피해 분배·상태/힐(1.286~1.310), Devastation 후단(1.311~1.335)·Kernel 초기 등록(1.336), CarrierDrop 운반물·PriestPrayer(1.337~1.367·1.390~1.394)와 Builder 준비(1.368~1.389, 1.395에서 남은 Teleport 생성자·비Native 마나 도착을 도달 불가로 판정해 마감)를 원본 입력 대조와 함께 이었습니다. 1.396~1.414에서는 checkpoint 뒤 Game 준비 API, 고정0x3e 건설 명령·비용/환불, Native gameplay 고정 수신26개 기준표와 원본 순서50행 Session 등록 본체, 0x37/0x58·폭발/붕괴·의식 선택0x6b·크랩 내용물0x60·동맹 요청/파기 수신, 현재 선택 수명, 운반체 회피 본체(원본1,807행)·일반 미션 설치, 운반물 비용 표시 본체·공통 Gump 결선을 이었습니다. 1.415에서 메인 메뉴 타이틀을 화면 높이에 맞춰 확대했고(네 판본 공통 요청), 2026-12-01 사용자 요청으로 멈췄다가 2026-12-02에 재개했습니다. 1.416~1.439에서는 이 장치들을 Game이 실제로 자동 설치·호출하도록 이어(동맹 장치·무승부0x6f, 나머지 고정 수신6개, UI 준비·Session50행 등록 자동 호출, 실제 선택 객체·비용/마나/사거리 표시·자연 투하/회피, 재생 객체·PriestPrayer 후단, Placement·Cursor·Builder 실제 설치, UI tail·State 공통 확정·유일 NativeLoaded 공개) H-1f1을 닫았고, State1/2/3/6 진입점·준비 설치·Fort 식별자/144BYTE 읽기·checkpoint 결선·Fort Poll 게이트로 H-1f2를 닫았습니다. 1.440에서 타이틀 로컬 AI 2배 업스케일을, 1.441에서 메인 메뉴 Options·Help 표시 순서를 고쳤고, 1.442~1.564에서 H-1f3a(메타맵 전투/참가자 장치·채팅 기록·항해 오류 안내·위치 음향·객체 안내 UI 소유 등)를 이어 가다 2026-12-03 사용자 요청으로 일시 정지했습니다. 2026-12-04 재개 뒤 1.565~1.576에서 아크 스파이어 0×0 수정(DN-ARC0-1~2)과 타이틀 RGB 대응표 73행 대조를 마쳤고, 1.577~1.679에서 객체 안내 Game 결선(H-1f3a1), 메타맵 참가자의 이름/카메라/섬 미리보기/이름표/입장 Rig와 전투 생성·제거·이동 패킷 수신, 실제 Game 복합 수송과 세션 등록(H-1f3a2), 메타맵 State19 본체와 메타 World 표시, 메타 접속 상태20~38·로그인·진행 안내 HTML 창(미션 로딩창 본체 DN-EDLOAD-1 포함), Root/Challenge 로그인 요청, LAN 전용 TCP 주소·집합 프레임·수신 버퍼·연결 닫기/반납과 공통 연결표 공개(H-1f3a3 일부)를 이식했습니다. 1.680~1.736에서는 공통 연결표의 TCP 송수신·현재 슬롯·재배치·수락 상한·지연 수신·상대 종료와 Game 결선으로 H-1f3a3a를 닫았고(1.680~1.707·1.713), 메타 State19~38의 Game 분배(접속·프레임 송수신·게임 로그인·전투방·로그인 결과/거부·서버 발견·재빌드 `R.exe`를 식별하는 로컬 서버 실행37·로컬 주소38·검색34~35·Challenge 로그인 응답, 1.699~1.732), LAN UDP 수신·제한 브로드캐스트·Game UDP 결선과 발견 주소 교정(1.719~1.724), 전투 시작 Source의 실패 반납·구역 예약·소비 수명과 Native 전투 State7 앞부분(`UberLan.inc` 일반 전투 월드 적재 몸체 중 정리 전 캡처·월드 정리·CD·명령·전투 모드·음악 순서, 1.733~1.736)을 이식한 뒤 사용자 요청으로 1.736 뒤 다시 일시 정지했습니다. 2026-12-05 재개 뒤 1.737~1.775에서는 메타 Session Deck·Native State7의 카메라 정리/CD/명령/음향·전투 World 인계(H-1f3a3b1~b2)와 준비된 일반 전투 Session·Zone·Login(옵션 TYPE 범위·중앙섬과 참가자 특수 섬·자기 Fort의 Player/CoreData/기술/Deck·원격 Fort 이미지 병합·세계/로컬 간헐천 배치·Native 파일 읽기·타이머·로그인 대기 창·서버 Ready, b3a~b3b)을 잇고 PORT_MAP 비커밋 base 20행 교정과 새 C# 파일 대응 행 등록을 마쳤습니다. 1.776~1.806에서는 재접속63h 정리·환급(b3c), 로그인 상태 분배기와 연결/송신/진행/Fort/주소 갈래·Login 타이머 자연 호출자, 자연 State7 소비와 호스트/LanClient 즉시8(H-2), LAN client→host 승격과 State15 서버 인수, Edit 선택 State.Next·Edit Fort 월드 표시·SaveGoMain 메뉴 왕복과 최초 Edit 이관 로딩 실제 GUI(DN-EDLOAD-2), 네트워크 시계 역행 허용(DN-MP-06)·simulconnect(DN-MP-09)·로컬 상태17/18, 전체화면 가장자리 스크롤(R5-5a)·7차 표시 진단·사제 훈련 공식 완료 기록·AI/간헐천 명령 자연 입력(R4-5d)·튜토리얼 목표 카탈로그(DN-TUT-1)·갈무리11 판독기/혼합 글리프 측정(제품 연결 전)·Root 0x0f compact 지연 관찰기(CP1447 반영)·Options 수동 FSR 토글 제거를 이었습니다.

DN-REG-1은1.807에서 현재 시전 비용과 최초 삭제 비용을 구분하도록 기존 검사를 교정해 해결했습니다([근거](docs/dotnet-canon-1807-20261206.md)). 1.808~1.811에서 실제 2b/67/28/27h 전체 로그인·State3/6 복귀(d1), 로딩 UI·로그인 진행 창 자연 반납(d2·H-1f3c), 신규 LAN 물리·Editor Composite(e1~e2), 자연 State7→8 실패·중단·재진입 반납(f1~f2)으로 H-1f3a3b3을 닫았습니다(두 참가자 역할 교환 e3는 R11 DN-MP-05로 이관). 재개 순서는 H-1f3a3b4(1b 동기 월드 진입) → b5(자연 메뉴 진입·로그인 뒤 수송, H-1f3a2의 남은 자연 호출자 포함) → H-1f3a3c(메타맵 표시 프레임·입력·파괴/반납·카메라 이동) → H-1f3a4a~c(Devastation 선행·호스트 팝업·커서 효과) → H-1f3a5(합동 복귀) → H-1f3b(Guide 소비·Begin/Init/Start) → H-1f4a~b → H-1g1~3 → H-3 직접 진입 교체 → R5-4c3c → R5-4c4 → R5-4d → R5-3 → R5-5 → R6 규칙/입력(아크 스파이어 본체와 DN-ARC0-3 실제 Vicious 회귀 포함)입니다. 정기 전체 회귀는4단위마다 수행하며 1.680~1.811의 차례를 모두 지켰고(35회), 최근1.811에서9,646통과·실패0(음향 실장치2 미실행, 다음1.815)이며 다음 정기 시점은 [인계5절](LEFT_JOBS.dotnetpj.md#regression-next)을 따릅니다. PORT_MAP은 2,859행이며 1.582~1.611의 비커밋 base 20행은 1.737~1.775에서 교정했고 새 C# 파일의 대응 행 누락은 0입니다(base 뒤 cpppj가 바뀐 미갱신 520행은 재대조 대상). CP1448 Surrounded 영역 읽기 결함은 DN에 없고(1.753부터 정적 영역 읽기) 대응3행 base 갱신과 진단 보고 방식 대조를 DN-CP1448-1로 등록했습니다. 미션 시작 상태0/34와 플레이 불가 상태는 그대로이며 CP 검증을 DN 완료로 세지 않습니다.

## HTML + JavaScript 웹 클론(webpj)의 최신 상태

‘클릭하여 시작’ 뒤31미션·데모·스커미시를 진행할 수 있고 메뉴·채팅·영어/한국어/일본어/독일어/프랑스어/스페인어 대본·갈무리11·Reset All·localStorage 진행 저장과 설정/진행 JSON 복사·불러오기가 동작합니다. 논리 화면은 화면비별 최대1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 표시만 확대합니다(E1488). Options의 출력 프레임은 원본 기준 ‘기본’만 선택되고 ‘향상’은 잠겨 있습니다(E1503). WebMCP는 지원 Chromium에서 실제 입력·PNG·소리 포함 WebM/다운로드를 확인했고 미지원 브라우저의 일반 실행도 확인했습니다. 웹에서는 Edit·User Made Campaigns·멀티플레이·CD 인트로·해상도/전체화면 설정·FSR·게임 종료를 제공하지 않으며, 이 가운데 Edit·멀티플레이·해상도/전체화면·FSR·게임 종료는 같은 소스를 쓰는 elecpj가 맡습니다.

E1381~E1504의 HUD·State 수명, 튜토리얼 안내, 표시 성능·고DPI, 일본어·Outpost·공통 모드 API/관리·사용자 후속, 스커미시 선택 아이콘, 생산 격자, 출력 프레임 기본/향상 잠금, 독일어·프랑스어·스페인어에 이어, E1505에서 사제 훈련1·2단계의 완료 기록을 보완했고 E1511에서 cpppj 변경33행의 웹 판정을 마쳤으며 E1518에서 한국어 메인 메뉴 버튼 폭을 cpppj와 같은84×20(영어75×20)으로 맞췄으며, E1541에서 메인 메뉴·‘클릭하여 시작’ 화면의 타이틀을 원래 비율대로 화면 높이에 맞춰 확대했습니다(버튼 크기·입력·인트로 순서 유지). E1506 이후의 elecpj 단위는 공유 소스에 확장 지점만 더해 웹 기본 동작과 화면을 유지했습니다. E1542~E1602에서도 elecpj 편집에 필요한 World 설치·설치 snapshot 범위·접속/전송·Client 기본 수신·메뉴/음악 상태·편집 포인터 훅을 같은 방식으로 공유 소스에 더했고(웹 기본 동작 불변), 과거 메뉴 오라클 조건을 보완했습니다(E1544). E1603에서 타이틀 로컬 AI 2배 업스케일을, E1611에서 cpppj와 함께 캠페인3-3 아크 스파이어 빔 예외를 고쳤고, E1604~E1771의 elecpj 단위(첫 Edit 로딩창 진입점·편집·로컬 서버·LAN 접속·일반 전투 시작)도 웹 기본 동작을 바꾸지 않았습니다(공유 웹 소스 변경은 웹 기본값에서 효과가 없는 Electron용 확장 지점입니다). E1772는 공유 `RawSurfaceWorld`의 자산 소유자 분배가 생산 변경 카운터를 읽기만 하던 연결 오류를 읽기/쓰기 참조로 고쳤고, 웹 전체 회귀7,173건과 고정 시각 세 화면비 0픽셀 대조를 그대로 통과했습니다. E1773~E1816의 공유 코어 변경도 elecpj LAN 단위이며 웹 정기 전체 회귀를 그대로 통과했습니다(웹 소스 마지막 변경 E1816). 최신 정기 전체 회귀는 E1816의 Node26·Node22 각 7,185/7,185이며, 다음은 Node26 E1820·Node22 E1824입니다.

E1499 테스트 전용 도구는 아군100만SP·어려움/행동 주기0.1배, 적 쉬움/행동 주기10배를 지원하며 배포 게임의 기본 자금·규칙은 바꾸지 않습니다. 사용자가 실제 플레이로 캠페인1-1~1-6(2026-11-29)과1-3~1-6·2-1~2-3(2026-12-01 보고)·2-4·2-5·3-1(2026-12-02, E1550), 사제 훈련 가운데 ‘비밀’을 뺀8개 스테이지를 완주했고 캠페인 진행에 문제가 없었습니다. 남은 것은 캠페인3-2~3-5·사제 훈련 ‘비밀’·튜토리얼 후반 목표 수행과 한국어·신규3개 언어 문장 사용자 확인(M4), 물리60/120Hz의 기본 표시·모니터 이동·OS 배율·와이드 전투/청취(M5), DN 구현 뒤의 모드 적합성 대조, 대응표 밖 새 cpppj 파일48개의 재기준선 등록, 재현 자료가 필요한 버그14건입니다. [WB 인계](LEFT_JOBS.webpj.md)·[사용자 플레이 결과](docs/webpj-manual-play-results-20261201.md)·[WebMCP](docs/webpj-webmcp-20261126.md)·[공통 모드 API](docs/netstorm-common-mod-api-v0-20261128.md)·[6개 언어](docs/webpj-six-languages-20261129.md)·[출력 프레임](docs/webpj-frame-output-basic-20261129.md).

## Electron 판(elecpj)의 최신 상태

2026-12-01 신설 뒤 E1506~E1520에서 구조·실제 창 실행 셸(EL-0~1), 공유 소스의 플랫폼 확장 지점과 로컬 일본어 글꼴(EL-2), 사용자 저장 루트·cpppj 형식 `Saves/options.cfg` 왕복·읽기 전용 설치·확인 뒤 Reset All 후 종료(EL-3), 상세 로그 파일(EL-4), 게임 종료와 7개 해상도 즉시 적용(EL-5a·b)을 마쳤습니다. E1521~E1540에서는 두 Options와 Alt+Enter의 전체화면 전환·확인/15초 복구·설정 저장과 재실행 복원, 레터박스 밖 모니터 끝 가장자리 스크롤·F12 원본 커서(EL-5c1·c2), 고정 도구의 패키징·원본 PE 아이콘·외장 fonts(EL-11a), 원본 favicon과 Windows 창 아이콘16/32픽셀 차이0(EL-11e), Windows x64·ARM64 배포 ZIP 스크립트(EL-11b1·b2, x64는 압축 해제 뒤 실제 실행)를 마쳤습니다. Edit은 보호 파일 장치·원자 저장·맵 목록/메타·이관 장부·목록 IPC·50행 두 열 스크롤(EL-8a)과 선택/신규 부모·Subscriber·Fort 파일 장치·Template/Client 등록 Fort 저장·기존 설치 외곽·Player·WorldFinish·checkpoint 후처리 부모(EL-8b1~b2d4·c1)를 원본 x86 관측 또는 cpppj 시험·PE 정적 순서로 대조했습니다. E1542~E1602에서는 이 부모들을 실제 편집 Session·World에 접합해(EL-8b2) 제품 Edit 목록에서 기존 맵(TEST01)과 새 이름 맵을 열고, Edit ▸ Save as 저장·재열기, Game ▸ Main Menu 복귀와 최근 저장 질문, 다리 전체/개별 품질·일반/Ctrl 좌클릭 순환·SetOwner·Hard 다리 Destroy를 실제 창과 마우스로 연결했습니다. Electron이 저장한 Fort를 cpppj가 열어 저장하고 다시 Electron이 여는 양방향 교차 열기에서 7,269자산·896다리가 일치해 저장(EL-8c)을 마쳤습니다. 렌더러에는 sandbox preload의 `window.netstormHost`만 공개하고 Node.js API는 노출하지 않으며, 웹 판 기본값의 화면·덤프는 기존 오라클과 같습니다. E1604~E1631에서는 최초 Edit 목록 이관 로딩창(EL-EDLOAD-0~2, 공유 메뉴 로딩창 진입점은 webpj 작업), 다른 TYPE 객체 메뉴·F8 취득/이동, 섬 창·후보 그림·드래그/드롭·충돌 거부·추가 섬 저장, 개별 지형 삭제, Test Battle 진입·편집 복귀, 시나리오 SP·기술·AI·동맹·브리핑 편집과 저장(cpppj 저장 바이트 대조)·Test Battle 반영, Guide 미션 요청·제목42를 실제 창에 연결했습니다. 섬 전체 이동/삭제는 원본에 없어 요구하지 않기로 했습니다(2026-12-03 사용자 확인). E1632~E1692에서는 cpppj `R.exe`에 해당하는 로컬 서버를 별도 실행 파일 없이 앱 안에 옮겼습니다. 시계·설정·메인 반복·로그·연결/주소·Node TCP/UDP·패킷 등록/라우팅·로그인/서버 목록·CCh(대기실) 참가자/채팅/관리자 명령·길드/관리 파일·원격 관리 세션·Root 인사/LAN 공지·시작/종료 수명을 이식해 `root`57단위가 모두 port45·adapt12가 됐고, 실제 루프백 TCP/UDP와 cpppj 관측으로 검사했습니다. 메인 프로세스가 앱 내부 worker로 서버를 소유하고 렌더러에는 보호된 상태/시작/초기화/종료만 공개하며, 게임 종료와 창 닫기는 서버 종료를 기다립니다(E1692, 최종 x64 배포본에서도 확인). E1693~E1704에서는 게임 쪽 LAN 접속 장치로 TCP 부분 프레임·송신 잔량, 렌더러용 MessagePort TCP 세션, Client TCP 연결 수명·지연 FIFO, MOD LAN 구성 일치와 입장 합의 코덱, 실제 TCP 입장 정책, 호스트 이름의 첫 IPv4 조회, 개별 LAN bind/backlog를 옮겼습니다(Electron 전체 회귀 789/789). E1705~E1716에서는 UDP 탐색용 보호 MessagePort 세션과 renderer 폴링, 현재 슬롯12 UDP owner, 앱 내장 Root의 UDP 공지 수신(개발·배포 두 창 확인), MissionNetwork 참조와 복합 통신 조정자 인계, Root 접속 주소·응답과 서버 목록 저장, 메타 Runtime의 Root 접속, Client 연결 소유자·메타 출처 장부·패킷 기록, 자연 Client 전송 생성과 최종 반납을 옮겨 Client 전송 단계(EL-9b)를 마쳤습니다. E1717·E1718에서 편집 Client 소비자의 최종 반납(EL-8f)과 종료 지연 진단 기준선(EL-5a1a)을 더했고, E1719~E1721에서 LAN 검색과 같은 Client의 발견 수신, 내부 서버 시작(State37, 외부 R.exe 없이 앱 내장 서버 준비를 기다림), 발견/로컬 주소로의 실제 Challenge 접속(EL-9c1·c2·c3a1)을 옮겼습니다(Electron 정기 전체 E1718~E1720 877/877). E1722~E1759에서는 실제 UDP 비동기 검색과 내장 Root 존재 조회, 메타 연결20~27과 실제 Challenge 로그인 응답, 같은 Client의 장기 CS 수명, 현재 Fort·Deck·Player·Core·Pool/섬/지형·Guide의 Native 전체 저장, 일반 Fort/이름/서버 선택과 State6·Connect0 예약, LAN 제어 패킷·광고 경로, 실제 TCP·MOD 대기실과 시작 합의를 옮겼습니다. E1760~E1762에서 LAN 선택/주소 확정·취소 복귀, 대기실 화면·owner·한 번 next7/Zone 예약을 연결하고 메인 Multiplayer와 개발/배포 두 앱의 실제 입장/명단·취소·실패/재참가·포트 재사용을 확인했으며, E1763~E1772에서 일반 전투 시작 앞단(완료 규칙·상태 시작 수신/소유 복제, State7 캡처/Native 저장·World/owner, Login 후반·공통 Begin/비동기 State7, 자기/원격 Fort 수신·참가자 섬)을 cpppj 사례와 대조했습니다(Electron 정기 전체 E1771 1,322/1,322). E1773~E1816에서는 일반 중앙섬·Surrounded 섬(이 대조로 찾은 cpppj 영역 읽기 결함은 CP1448에서 교정)·FortDescend/전체 저장·직접 Join API, 제품 대기실 Start/Ready·Cancel 복귀(E1787)·두 Client 비동기 접속 재시도(E1788), Native 로그인/게임플레이 수신(~E1796)과 장기 mutable 송신·ProcessForm·공통 삭제 장치(E1797~E1816)를 이었습니다(Electron 정기 전체 E1816 1,621/1,621). E1816 뒤 사용자 요청으로 일시 중지했고, 재개는 E1817 장기 VirtualDestroy getter → 장기 송신 나머지 → Native Session 결선 → 두 Ready·제품 입력 caller → MOD 전투 → 개발/배포 두 앱 Start(EL-9e1e) → 메타맵 장면(EL-9d)·저장/재접속(EL-9e2~3)·실물 검증(EL-9g), 이어 FSR(EL-6), MCP(EL-7), 알려진 버그(EL-10), 리눅스·맥 배포(EL-11c·d), 문서(EL-13) 순이며 보안(EL-12)은 단계마다 함께 보고 마지막에 닫습니다. E1721은 같은 PC에서 서버를 먼저 열어도 Client가 같은 UDP 포트를 쓰도록 첫 bind부터 UDP 공유를 켰고, cpppj도 2026-12-04 사용자 결정(D-EL-6)에 따라 1446~1447에서 같은 정책을 반영했습니다(cpppj↔elecpj 교차 접속 확인은 EL-9g2). 편집에서는 새 맵 조작(EL-8b4d)·편집 중 건설 배치(EL-8b3b2) 확인이 남았습니다. 다중 모니터(EL-5c3)와 ARM64 실기(EL-11b3)는 물리 환경 확인으로 남습니다. 글꼴은 오프라인에서도 쓸 수 있도록 모두 배포판 `fonts/`에 내장하고(2026-12-01 사용자 결정, AGENTS `309ffd034`도 같음, Google Fonts CDN 대체는 webpj만), 인트로 영상은 당분간 넣지 않으며, 로컬 서버를 게임에 내장하므로 `Netstorm.exe` 외 실행 파일은 만들지 않습니다. [elecpj 계획](docs/elecpj-plan-20261201.md)·[WB 인계 7절](LEFT_JOBS.webpj.md#elecpj).

# 프로젝트 구성과 개발 목표

`cpppj`는 **① 10.78 싱글플레이 복원 → ② Windows 10/11 안정 구동(DirectDraw 오류 수정 포함) → ③ TCP/IP 로컬 네트워크 멀티플레이·Outpost → ④~⑮ 추가 요구사항** 순서로 진행합니다. 추가 요구사항은 다음과 같습니다.

- **4차:** 로컬 MCP(dotnetpj 분석을 위한 모든 게임 조작·화면 캡처·소리 포함 녹화)와 와이드(16:9) 해상도 지원. 최대 1280×720이며 세로는 화면비에 따라 800·960·1024까지(그래픽 크기 스케일 조정은 불필요)
- **5차:** 설정·캠페인 진행 저장을 사용자 홈의 `Saved Games\Netstorm\Saves\`로 옮기고, 게임이 자동으로 만드는 모든 파일·폴더를 `Saved Games\Netstorm\` 아래로 옮겨 관리자 권한 없이 쓸 수 없는 위치에 설치해도 동작하게 합니다. 커스텀 맵은 기존 폴더와 `Saved Games\Netstorm\CustomMaps\` 양쪽에서 불러오고(Edit에서 새로 만든 맵은 후자에 저장), Edit 맵 목록에 스크롤을 넣고 표시 개수 제한을 없앱니다.
- **6차:** 한국어 지원
- **7차:** 오류/예외 처리와 로깅 공통 구조. 비정상 종료 직전의 상세 로그를 `Saved Games\Netstorm\logs\yyyyMMddHHmmss.log`에 남깁니다.
- **8차:** 메인 메뉴 Options의 안티앨리어싱과 FSR 1.0 선택(기본 꺼짐). FSR 지원 환경에서는 1920×1080·2560×1440·3840×2160을 고를 수 있고, 이때 FSR을 자동으로 켜서 실질 1280×720 화면을 목표 해상도로 업스케일합니다.
- **9차:** Edit에서 맵·구성요소 배치뿐 아니라 시나리오 자체(플레이어 초기 자본·테크, 적 구성·동맹 등)를 화면에서 편집하는 전용 UI, 새 맵을 만들 때 기본 `.english` 파일 자동 생성(`.english` 없이 Test Battle에 들어가면 종료되는 문제 수정)
- **10차:** 원본 10.78에 알려져 있던 버그의 확인과 수정
- **11차:** 난이도(쉬움·보통·어려움). 쉬움은 적 AI의 다리 건설·유닛 생성 주기가 4배로 늘고 자원채취 유닛 수가 절반이 되며, 어려움은 주기가 2배 빨라집니다.
- **12차:** 스커미시 모드. 멀티플레이처럼 무작위로 배치된 섬에서 원하는 수의 AI와 난이도·동맹·금지 유닛을 정해 플레이합니다.
- **13차:** 기타 언어 지원(일본어)
- **14차:** QuickJS 엔진 탑재(연동 범위는 추후 결정 — 2026-11-29 사용자 결정으로 공통 모드 API 기반 모딩까지 진행)
- **15차:** 설정 초기화. Options 맨 아래 Reset All을 다시 한번 확인받은 뒤 `options.cfg`를 비롯한 설정과 게임 진행을 모두 초기화하고 게임을 종료합니다.

`cpppj`는10.78 대상1~15차 구현을 마감했습니다(14차는 엔진 탑재에 더해 2026-11-29 사용자 결정의 모딩 CP-MOD-1~5까지1396~1429에서 마쳤습니다).13차는 일본어 UI·공식43본문·도움말128주제(1362)에 이어 사용자 결정으로 독일어·프랑스어·스페인어(1392~1394)까지 넓혔고, 60/120프레임 목표는 출력 프레임 기본/향상(1390)으로 대체했습니다. 2026-11-28 AGENTS 해상도 변경에 맞춰4·8차를1384에서 다시 반영했습니다. 자연 완주·전체 동일성·실물 LAN/다른 환경은 사용자 확인입니다. Windows 전용(x86-64 대상, Windows11 ARM 고려)이며 공식 서버 접속은 복원하지 않습니다. CD10.72는 메뉴 이후 보류를 유지합니다.

`dotnetpj`는 C# + MonoGame 기반입니다. 처음에는 이미 구현된 클론에 `cpppj`가 검증한 부분을 조각별로 옮기는 방식(2026-10-16 이식 계획)이었으나, 기존 구현이 원본과 다른 곳이 많아 2026-10-28에 계획을 다시 세웠습니다. 기존 근사 구현은 2026-11-22에 제거했고, 유일한 실행 경로 `Netstorm.Game`이 cpppj 구조(8비트 화면·Gump UI·월드 세션)를 그대로 옮긴 `Netstorm.Client`를 사용하며, cpppj 실행 파일을 같은 입력의 비교 기준으로 씁니다. 2026-11-15에 cpppj 소스 전체와 대조해 남은 작업을 R4~R11 단계의 체크 목록으로 다시 정리했습니다. 원본과 완전히 같은 동작을 먼저 구현한 뒤 cpppj의 4~15차 목표를 후순위 요구사항으로 반영합니다. 14차는 사용자 결정(2026-11-23)에 따라 QuickJS 위에 webpj와 같은 공통 모드 API를 제공하며, 현재는 계약 확정(MOD-1)까지입니다. Windows 실행 파일 이름은 `Netstorm.exe`입니다. GUI 리눅스(x86-64)·맥(애플실리콘) 지원(저장 위치는 `$HOME/.netstorm/`)과 멀티플레이는 후순위입니다. dotnetpj에만 있는 16차는 DLSS 4.5 도입 검토입니다. 가능하면 Options에 FSR(기본)/DLSS를 고르는 ‘업스케일링 방법’을 두어 1280 초과 해상도에서 적용하고, DLSS 프레임 보간은 쓰지 않으며, DLSS를 쓸 수 없는 환경에서는 이 항목을 숨깁니다. 최종 요구사항에는 전체화면·16:9/16:10/4:3 화면비·전체화면 가장자리 스크롤과 영어·한국어를 비롯한 6개 언어 지원이 포함됩니다. 애니메이션은 원본 수준을 먼저 복원한 뒤 사용자 결정(2026-11-29)에 따른 출력 프레임 기본/향상을 반영합니다.

`webpj`는 HTML + JavaScript 기반입니다. 원본과 같은 동작을 목표로 `cpppj`의 싱글플레이 범위를 파일 단위로 옮기며, 고정한 cpppj 기준 판을 옮긴 뒤 이후 변경은 따로 판정해 재반영합니다. 커스텀 맵(Edit)·User Made Campaigns·멀티플레이, 웹 환경에 맞지 않는 기능(게임 종료, 해상도·전체화면 설정 등)은 제외하며, 필요한 에셋은 `webpj/www/` 안으로 복사해 사용합니다(웹에서 뺀 기능은 같은 소스를 쓰는 `elecpj`가 맡습니다). cpppj의 4~15차 목표 가운데 웹에 해당하는 것(4차는 WebMCP, 5차는 localStorage, 7차는 브라우저 console 출력, 15차는 게임 종료 대신 다시 로딩, 12차 스커미시 포함)이 후순위 요구사항이며 8차·9차는 제외합니다. 14차는 브라우저가 JS를 지원하므로 QuickJS를 탑재하지 않고, 사용자 결정(2026-11-23)에 따라 dotnetpj·cpppj와 공유할 공통 모드 API의 기준 구현을 맡습니다. 출력 프레임은 원본 기준 ‘기본’만 쓰고 ‘향상’은 잠급니다.

`elecpj`는 Electron 기반이며 2026-12-01에 신설했습니다. webpj의 게임 소스(`webpj/www`)를 그대로 공유하고, 웹에서 뺀 커스텀 맵(Edit)·LAN 멀티플레이(로컬 서버 내장)·게임 종료·해상도/전체화면·파일 저장/로그·업스케일링을 `elecpj/` 전용 코드로 더합니다. `webpj/www`에는 elecpj 전용 코드를 두지 않으며, 공유 소스를 고치면 두 프로젝트의 검사를 모두 통과해야 합니다. Edit·멀티플레이는 cpppj를 분석해 만들고(디컴파일 분석 불필요) 설정·진행·커스텀 맵·로그는 cpppj 방식의 파일로 저장합니다(Windows는 cpppj와 같은 `%USERPROFILE%\Saved Games\Netstorm\`·같은 형식, 리눅스·맥은 `$HOME/.netstorm/`). 멀티플레이는 TCP/IP 로컬 네트워크만 구현하며, TCP가 어려우면 외부 서버 없이 로컬 네트워크에서만 동작하는 대체 통신으로 elecpj끼리의 대전을 목표로 합니다. Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)용 배포 스크립트를 만들고(맥은 ad-hoc 서명), 렌더러와 모드 실행 환경에는 Node.js API를 노출하지 않으며 자동 업데이트·충돌 보고 업로드 같은 외부 접속 기능은 쓰지 않습니다. 인계 문서는 webpj와 같은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)이고 커밋 코드는 WB입니다.

| 경로 | 용도 |
| --- | --- |
| `cpppj/` | C++20·Win32 기반 복원판과 검사 (주력) |
| `dotnetpj/` | C#·MonoGame DesktopGL 클론과 검사 |
| `webpj/` | HTML + JavaScript 웹 클론(`www/`), 정적 웹 서버, 검사·자산 준비 도구 |
| `elecpj/` | Electron 판(webpj 게임 소스 공유, 메인 프로세스·preload·렌더러 진입·패키징/Windows 배포 스크립트·검사·이식 대응표) |
| `assets/game-data/` | 클론용 그래픽·지도·미션·음악·효과음 데이터 |
| `assets/lang/` | 공통 번역 자료(한국어·일본어·독일어·프랑스어·스페인어 번역표와 미션/도움말 본문). cpppj·webpj·elecpj가 사용하며 dotnetpj 적용은 후속 작업이다. |
| `fonts/` | 한국어 표시용 갈무리11(Galmuri11), 일본어·기타 언어용 Noto Sans 계열 글꼴. dotnetpj도 갈무리11을 외부 배포하며 화면 결선은 후속 작업이다. |
| `docs/` | 분석·복원 근거, 빌드·플레이·검증 문서 |
| `tools/`, `analyzeManager/` | 정적 분석·원본 관찰·검증 도구 |
| `originals/`, `originalCD/` | 분석용 원본 10.78 및 CD판 10.72 자료 |
| `originalPatches/` | 10.37 → 10.62 패치(NSP1062). 비교용 원본 10.37 자료(`original1037/`)는 2026-12-03 저장소에서 제거했으며 분석 결과 문서만 남아 있습니다 |
| `extracted/` | 정밀 디컴파일 결과와 빌드·검사 원시 로그. Git에 포함하지 않아 작업한 PC에만 있습니다. |
| `screenShots/`, `playingVideos/`, `originalFanGame/` | 스크린샷·녹화·팬게임 참고 자료. 대용량 영상과 팬게임 코드는 Git에 포함하지 않아 PC마다 없을 수 있습니다. |

한국어 건물·유닛 이름은 [공통 명칭 규칙](docs/korean-unit-names.md)을 따릅니다. 사제·신전·다리·발사기·간헐천·제단·거주 구역(Residence)·고갈된(Empty)은 번역할 수 있으며, 나머지는 워크샾·제네레이터처럼 영어 발음을 한글로 표기합니다. cpppj의 번역표(`xlat.korean` 579항목)와 dotnetpj의 메뉴·유닛 제목(공유 이름표 55개)이 같은 명칭을 씁니다. cpppj와 webpj는 메뉴·도움말과 미션 대본까지 한국어로 옮겼고(전체 문장 검수는 사용자 확인 대상), dotnetpj 새 경로의 한국어 화면은 R8 6차에서 연결합니다.

작업 전 [AGENTS.md](AGENTS.md)와 각 프로젝트의 인수인계([cpppj·공통](LEFT_JOBS.md), [dotnetpj](LEFT_JOBS.dotnetpj.md), [webpj·elecpj](LEFT_JOBS.webpj.md))를 확인합니다. 원본·별도 창 실행 조건은 [실행 확인 규칙](docs/execution-confirmation.md)을 따릅니다. 분석용 원본 파일은 보호하며, 클론 데이터의 변경은 `assets/game-data/`에서 관리합니다.

# 개발 환경 준비

루트의 준비 스크립트에서 필요한 도구를 선택해 설치하거나 현재 환경을 점검할 수 있습니다. 점검만 하려면 다음 명령을 사용합니다.

```powershell
powershell -ExecutionPolicy Bypass -File .\PREPARE.ps1 -CheckOnly
```

```sh
bash ./PREPARE.sh --check-only
```

설치·선택 화면은 각각 `-CheckOnly` 또는 `--check-only`를 생략해 엽니다. REA는 기본 선택되지 않는 선택 항목이며 기존 Node.js·npm을 사용합니다. Ghidra와 REA를 함께 준비하면 `GHIDRA_INSTALL_DIR`를 연결합니다. 세 프로젝트의 빌드에 원본 게임 실행이나 REA 설치는 필요하지 않습니다.

# C++ 복원판 빌드와 실행 (cpppj, 주력)

Windows 10/11, CMake 3.21 이상, C++20 컴파일러(Visual Studio 2022 이상 또는 Build Tools의 C++ 도구)가 필요합니다. Win32 API를 직접 사용하는 Windows 전용 빌드입니다. 프로젝트 루트에서 실행합니다.

다음 스크립트를 실행하면 **게임 / 통합 테스트 / 전체** 선택 메뉴가 나옵니다. 빈 입력은 취소합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1
```

| 선택 | 명령 뒤에 붙이는 인자 | 컴파일 범위 |
| --- | --- | --- |
| 게임 (권장) | `-Mode Game` | 게임 실행 파일과 필요한 공용 코드. 테스트 소스 제외 |
| 통합 테스트 | `-Mode Tests` | `netstorm_tests`와 필요한 공용 코드·도우미. 별도 집중 테스트의 중복 컴파일 제외 |
| 전체 | `-Mode All` | 기존처럼 게임·통합 테스트·모든 집중 테스트·도우미 전체 |

예를 들어 게임만 빌드하거나 집중 테스트 하나만 빌드하려면 다음처럼 실행합니다. 빌드는 증분 방식이며, 스크립트가 게임이나 테스트를 실행하지는 않습니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode Game
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode Tests -TestTarget netstorm_editor_file_ring_tests
```

기본 구성은 Release, 병렬 작업 수는 4입니다. `-Configuration Debug`, `-Jobs 2`, `-BuildDirectory cpppj/build-other`로 바꿀 수 있고, `-DryRun`은 실행할 명령만 표시합니다. 선택 메뉴 없이 통합 테스트는 `-Mode Tests`, 기존 전체 빌드는 `-Mode All`을 사용합니다.

CMake를 직접 사용할 때의 동일한 명령은 다음과 같습니다. **새 빌드 폴더의 기본값은 테스트 OFF**이며, 기존 캐시의 ON 값은 자동으로 바뀌지 않습니다.

```powershell
# 게임만
cmake -S cpppj -B cpppj/build -DCMAKE_BUILD_TYPE=Release -DNETSTORM_BUILD_TESTS=OFF
cmake --build cpppj/build --config Release --target NetstormCpp --parallel 4
# 통합 테스트만 (필요한 공용 코드도 컴파일)
cmake -S cpppj -B cpppj/build -DCMAKE_BUILD_TYPE=Release -DNETSTORM_BUILD_TESTS=ON
cmake --build cpppj/build --config Release --target netstorm_tests --parallel 4
# 기존 전체 빌드 (테스트 ON 구성 후 대상 생략)
cmake -S cpppj -B cpppj/build -DCMAKE_BUILD_TYPE=Release -DNETSTORM_BUILD_TESTS=ON
cmake --build cpppj/build --config Release --parallel 4
# 통합 테스트 실행은 컴파일과 별개로 선택
ctest --test-dir cpppj/build --build-config Release --output-on-failure
```

CTest 실행은 통합 테스트 빌드 후에 사용합니다. 각 단위의 집중 검사와 전체 검사 결과는 [인수인계](LEFT_JOBS.md)에서 구분해 확인할 수 있습니다. Visual Studio 생성기 기준 게임 실행 파일은 `cpppj/build/bin/Release/Netstorm.exe`입니다. 다음 명령은 창 모드로 C++ 복원판의 메인 메뉴를 엽니다. 메인 메뉴의 Campaign에서 캠페인 1장의 첫 미션 **The War Begins**를 선택하면 캠페인 1-1을 시작합니다.

```powershell
.\cpppj\build\bin\Release\Netstorm.exe --run originals --window
```

`--run <게임 데이터 폴더>`는 C++ 복원판을 실행합니다(원본 게임을 실행하지 않습니다). `--mission <미션 키>`를 붙이면 메뉴를 거치지 않고 해당 미션의 브리핑으로 들어갑니다(예: `--mission Tutorial1`, 캠페인 1-1은 `--mission TheWarBegins`). `--view fonts`, `--view types`, `--view TEST01`은 글꼴·타입·미션 검사 장면입니다. 인자 없이 실행하면 GUI 메인 메뉴를 표시하며, `--help`는 빌드 정보와 사용할 수 있는 옵션을 표시합니다. 언어는 Options > Language에서 고르거나 `--set currentLanguage=korean`(또는 `japanese`·`german`·`french`·`spanish`)을 붙여 시작합니다. `--mcp`를 붙이면 게임이 로컬 MCP 서버(stdio)로 실행되며, 등록 방법과 도구 목록은 [MCP 기록](docs/exe/cpp-mcp-server-20261106.md)을 봅니다. 건설·생산·다리·채취/운반·전투와 공통 전략 AI의 자동 실행이 연결돼 있으며, 모든 미션의 자연 완주와 원본 동일성의 전체 검증은 사용자 확인 대상입니다. 빌드 절차는 [C++ 빌드](docs/cpp-build.md), 실제 최신 연결 상태는 [인수인계](LEFT_JOBS.md)를 참고하세요.

## 배포판 압축파일 만들기와 실행

배포용 압축파일은 아래 스크립트로 만듭니다. 실행 파일·Visual C++ 런타임·게임 데이터·한국어/일본어/독일어/프랑스어/스페인어 번역·외부 글꼴/라이선스·QuickJS/FSR 라이선스·실행 배치 파일을 포함합니다. 저장 위치를 생략하면 입력받고 빈 값이면 취소합니다. 구성과 옵션은 [C++ 빌드7절](docs/cpp-build.md)을 따릅니다.

받는 PC에서는 압축을 풀고 `Netstorm.exe` 또는 `Netstorm-SavedMode.bat`(저장된 화면 모드), `Netstorm.bat`(창 모드 강제)을 실행합니다. 설정·진행·캡처 등은 `%USERPROFILE%\Saved Games\Netstorm\`에 저장되므로 설치 폴더가 읽기 전용이어도 됩니다. 설정/진행 초기화는 Options의 Reset All을 사용합니다.

최신 ZIP1431은 제품1428/2,136항목입니다. 전수 크기/SHA-256 검사와 한글 경로 압축 해제본의 모드 관리·오류 복구(1429)와 동봉 MOD 예제 실행(1431), 실행 뒤 배포 파일 불변을 확인했습니다. 6개 언어의 메뉴/도움말·저장/재실행 확인은 ZIP1394, 전체34경로 관문1327은 당시 제품1326의 기록으로 유지하며 Windows11/다른 물리 환경은 사용자 확인입니다. [최신 배포 근거](docs/exe/cpp-mod-author-guides-1431-20261130.md).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 D:\dist\NetstormReborn-cpppj.zip
```

# C# + MonoGame 클론 빌드와 실행 (dotnetpj, 개발 중)

아래 명령은 프로젝트 루트(`NetstormReborn`)에서 실행합니다. 게임 본체는 C# / MonoGame DesktopGL이며 대상 프레임워크는 `net10.0`입니다. 실행 프로젝트는 `Netstorm.Game`(출력 `Netstorm.exe`)이며 현재는 메뉴·개발용 미션 적재까지 동작하고 월드 플레이는 아직입니다.

Windows 빌드에는 .NET 10 SDK와 함께 CMake 3.21 이상, Visual Studio 2022 또는 Build Tools의 C++ 도구가 필요합니다. Smacker 영상 디코더는 기존 상류 C 소스에서 별도 `NetstormSmacker.dll`로 자동 빌드하며, 게시 출력에는 대응 소스·LGPL 라이선스도 포함합니다. 게임 실행 사용자에게 CMake/컴파일러는 필요하지 않습니다. 수동 디코더 빌드와 검증 범위는 [DN 1.247 기록](docs/dotnet-canon-1247-20261129.md)을 참고합니다.

영어·독일어 인트로도 빌드/게시/ZIP에 포함합니다. `englishintro2x.smk`·`germanintro2x.smk`는 기본적으로 `assets/game-data/MOVIE` 또는 보호 CD의 `originalCD/MOVIE`에서 읽습니다. 다른 원천은 `dotnet build ... -p:MovieSourceDirectory="D:\NetstormMedia"` 또는 배포 스크립트의 `-MovieSourceDirectory "D:\NetstormMedia"`로 지정합니다. 완성된 `-PublishDir`에는 두 영상과 디코더의 대응 소스·라이선스가 있어야 합니다.

## 준비

- **.NET 10 SDK**를 설치하고 `dotnet --version`으로 확인합니다. `dotnetpj/global.json`은 10.0.100 이상인 .NET 10 SDK의 최신 기능 버전을 허용합니다.
- 첫 빌드·배포 시 NuGet 패키지와 대상 OS의 런타임을 내려받을 인터넷 연결이 필요합니다.
- 저장소의 `assets/game-data/`와 외부 갈무리11의 일반/굵은 TTF와 `fonts/Galmuri11-LICENSE.txt`를 함께 체크아웃합니다. 데이터·글꼴은 빌드·배포 출력에 자동으로 복사됩니다.
- 현재 실행/검증 대상은 **Windows 10/11 x64**이며 리눅스·맥 GUI 지원은 후순위입니다. OpenGL을 지원하는 그래픽 드라이버가 필요합니다.

dotnetpj의 빌드·테스트·실행은 독립된 `assets/game-data/`를 사용하며 원본 실행 파일이 필요하지 않습니다. `originals/`는 분석용 보호 자료로 별도 보존합니다. 자산의 구성과 이관 기록은 [클론 게임 데이터](assets/README.md)를 참고합니다.

## 개발용 빌드와 실행

```sh
dotnet restore dotnetpj/Netstorm.sln
dotnet build dotnetpj/Netstorm.sln -c Release --no-restore
dotnet test dotnetpj/Netstorm.sln -c Release --no-build
dotnet run --project dotnetpj/src/Netstorm.Game -c Release --no-build -- --window --set "currentLanguage=english"
```

현재 영어 경로는 `--set "currentLanguage=english"`를 사용합니다. 1.228부터 설정 전에 OS 언어를 감지하지만 한국어 화면 결선은 후속 작업이며 갈무리11 파일은 외부에 배치합니다. 설정·진행은1.041부터 사용자 루트의 `Saves/options.cfg`(Windows `%USERPROFILE%\Saved Games\Netstorm\Saves\`, Linux `$HOME/.netstorm/Saves/`)에 쓰며 설치 경로는 읽기만 합니다. 빌드 결과는 `dotnetpj/src/Netstorm.Game/bin/Release/net10.0/`에 생성됩니다. 일반 빌드는 빌드한 OS용 실행 파일을 만들며, 다른 OS용 바이너리는 아래의 `-r` 옵션으로 만듭니다.

## 런타임을 포함한 배포용 바이너리

게임 프로젝트에 `dotnet publish`를 실행합니다. 다음 명령은 Windows PowerShell과 Linux 셸에서 모두 사용할 수 있으며, Linux에서도 Windows exe를 만들 수 있습니다.

```sh
dotnet publish dotnetpj/src/Netstorm.Game/Netstorm.Game.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64
```

| 대상 | 출력 폴더 | 실행 파일 |
| --- | --- | --- |
| Windows 10/11 x64 | `dist/win-x64/` | `Netstorm.exe` |

`--self-contained true`는 .NET 런타임까지 포함하므로 실행할 PC에 .NET SDK나 런타임을 따로 설치할 필요가 없습니다. SDL2·OpenAL 네이티브 라이브러리, `fonts/`, `game-data/`도 출력에 포함됩니다. 실행 파일은 함께 생성된 DLL·런타임 파일·글꼴·게임 데이터를 사용하므로 **출력 폴더 전체를 복사해 배포**합니다. 그래픽 드라이버와 Linux GUI 환경 등 OS의 실행 환경은 별도로 필요합니다.

실행할 PC에 .NET 10 런타임이 이미 설치되어 있다면 더 작은 배포물을 만들 수 있습니다. 위 명령의 `--self-contained true`를 `--self-contained false`로 바꾸고, 출력 폴더도 `dist/win-x64-fdd` 또는 `dist/linux-x64-fdd`처럼 구분합니다.

배포용 압축파일(zip)은 다음 스크립트로 만듭니다. 저장 위치를 생략하면 실행 중에 입력받고, 빈 값을 입력하면 취소합니다. 기본은 받는 PC에 .NET 10 런타임을 미리 설치하는 방식이며, `-SelfContained`를 붙이면 런타임까지 포함합니다. 임시 폴더에 게시하므로 저장소에 `dist/`를 남기지 않습니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\package-dotnetpj.ps1 D:\dist\NetstormReborn-dotnetpj.zip
```

## 포함된 게임 데이터와 바이너리 실행

빌드·배포 시 `assets/game-data/`의 내용이 출력의 **`game-data/`에 자동으로 복사**됩니다. 현재 Windows 배포 폴더의 구조는 다음과 같습니다.

```text
dist/win-x64/
  Netstorm.exe
  Netstorm.dll
  ... (함께 생성된 DLL·런타임·설정 파일)
  fonts/
    Galmuri11Bitmap-Regular-2.40.4.ttf
    Galmuri11Bitmap-Bold-2.40.4.ttf
    Galmuri11-LICENSE.txt
  game-data/
    netstorm.tarc
    d/
    music/
    sound/
```

Windows PowerShell에서 실행:

```powershell
.\dist\win-x64\Netstorm.exe --window --set "currentLanguage=english"
```

Linux에서 실행(R10 Linux 단계 전이라 검증하지 않았습니다):

```sh
chmod +x dist/linux-x64/Netstorm
./dist/linux-x64/Netstorm --window --set "currentLanguage=english"
```

일반 실행은 함께 배포된 데이터를 자동으로 찾습니다. 개발·검증용 데이터를 다른 위치에서 사용하려면 `NETSTORM_DATA`에 **`netstorm.tarc`가 들어 있는 폴더의 절대 경로**를 지정합니다. 탐색 순서는 유효한 `NETSTORM_DATA` → 실행 파일·작업 폴더 및 그 상위의 `game-data/` 또는 `assets/game-data/`입니다.

```powershell
$env:NETSTORM_DATA = "D:\Games\NetstormReborn\game-data"
.\dist\win-x64\Netstorm.exe --window --set "currentLanguage=english"
```

```sh
NETSTORM_DATA="/절대/경로/game-data" ./dist/linux-x64/Netstorm --window --set "currentLanguage=english"
```

# 웹 클론 실행 (HTML + JavaScript)

Node.js 22.13 이상(22.x 계열) 또는 24 이상이 필요합니다. 빌드·검사 도구는 `npm --prefix webpj ci`로 설치합니다. 필요한 에셋은 `webpj/www/data/`에 커밋돼 있습니다. 프로젝트 루트에서 다음 명령으로 정적 웹 서버를 시작한 뒤 브라우저에서 `http://localhost:9803/`을 엽니다.

```sh
npm --prefix webpj start
```

ESLint 검사는 `npm --prefix webpj run lint`, 운영 번들은 `npm --prefix webpj run build`, 개발 번들은 `npm --prefix webpj run build:dev`로 만듭니다. webpack은 생성 전에 전체 ESLint 검사를 기다리며 오류나 경고가 있으면 기존 번들을 보존하고 실패합니다. 자동 갱신과 직접 webpack 호출에도 같은 검사가 적용됩니다. [설정·기존 코드 예외 관리](docs/webpj-eslint-20261127.md)를 참조합니다.

웹 언어는 Options ▸ Language에서 English/Korean/Japanese/German/French/Spanish를 고르고 저장할 수 있습니다. 일본어 글꼴은 Google Fonts CDN을 사용하며 적재에 실패하면 영어로 계속합니다. 독일어·프랑스어·스페인어는 원본 비트맵 글리프를 써서 추가 글꼴이나 외부 접속이 없습니다([6개 언어](docs/webpj-six-languages-20261129.md)). [일본어 지원/검증](docs/webpj-japanese-browser-support-20261127.md)·[외부 접속 경계](docs/webpj-external-access-20261105.md#9-일본어-google-fonts-경계-2026-11-27-wb04-e1412). Options에는 모드 관리(공통 모드 API v0.1.0, 기본 꺼짐)와 설정/진행 JSON 복사·불러오기 행이 있습니다([모드 사용법](docs/webpj-mod-options-20261128.md)·[JSON](docs/game-user-followups-20261128.md)).

자동 검사는 `npm --prefix webpj test`로 실행합니다. `assets/game-data/`의 원본 자료가 바뀌면 `npm --prefix webpj run prepare-assets`로 `webpj/www/data/`를 다시 만들고, `npm --prefix webpj run check-assets`로 복사본을 점검합니다. 개발용 주소 인자로 `?lang=ko`(한국어)·`?lang=ja`(일본어)·`?lang=de`·`?lang=fr`·`?lang=es`, `?mute`(소리 끄기), `?aspect=16:9`(화면비)를 조합할 수 있고, `?map=savetheisland`는 게임 규칙 없이 지형만 보여 주는 개발용 화면입니다.

# Electron 판 실행 (elecpj, 개발 중)

webpj와 같은 Node.js(22.13 이상 22.x 또는 24 이상)가 필요하며, webpj의 webpack·ESLint를 빌려 쓰므로 webpj 의존성을 먼저 설치합니다. Electron 창 실행은 AGENTS.md의 별도 창 실행 확인 규칙을 따릅니다.

```powershell
npm --prefix webpj ci
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj start
```

창 없이 도는 검사는 `npm --prefix elecpj test`·`run lint`·`run port-map`·`run boundaries`이고, 실제 창을 띄우는 `run test:shell`·`test:quit`·`test:display`는 같은 실행 확인 규칙을 따릅니다. 설정·진행·로그는 Windows `%USERPROFILE%\Saved Games\Netstorm\`, 리눅스·맥 `$HOME/.netstorm/` 아래에 저장하고 Electron 자체 프로필도 그 아래 `ElectronProfile`에 둡니다. Electron은45.5.0입니다. Windows 배포 ZIP은 `elecpj\package-windows-x64.bat`·`elecpj\package-windows-arm64.bat`에 파일명까지 포함한 저장 경로를 인수로 주거나 입력해 만들며(빈 값은 취소, 같은 이름의 파일은 보존하고 실패), 압축을 풀면 Node.js 설치 없이 `Netstorm.exe`로 바로 실행됩니다. x64는 압축 해제 뒤 실제 실행을, ARM64는 정적 검사만 마쳤고 리눅스·맥 배포 스크립트는 아직입니다(EL-11). [elecpj 사용법](elecpj/README.md)

# 주요 문서

- [cpppj·공통 인수인계](LEFT_JOBS.md) / [dotnetpj 인수인계](LEFT_JOBS.dotnetpj.md) / [webpj·elecpj 인수인계](LEFT_JOBS.webpj.md): 최신 상태와 앞으로 할 작업. 지난 단위의 상세 이력은 [LEFT_JOBS.old.md](LEFT_JOBS.old.md)(cpppj·공통), [LEFT_JOBS.dotnetpj.old.md](LEFT_JOBS.dotnetpj.old.md)(dotnetpj), [LEFT_JOBS.webpj.old.md](LEFT_JOBS.webpj.old.md)(webpj·elecpj)에 있습니다.
- [cpppj M8 최종 배포 관문 보고](docs/exe/cpp-m8-final-gate-1327-20261122.md): 제품 1326 기준 빌드·ZIP·배포본 실행·외부 접속 감사 결과(이전 제품 1310 기준은 [1311 보고](docs/exe/cpp-m8-final-gate-1310-20261114.md))
- [해상도 정책](docs/resolution-policy-1280-20261128.md): AGENTS 4·8차 변경(화면비별 1280 폭 상한·FSR 출력)의 세 프로젝트 공통 기준과 cpppj 1384 근거
- [공통 모드 API v0](docs/netstorm-common-mod-api-v0-20261128.md): webpj가 기준 구현하고 cpppj(1396~1429 완료)·dotnetpj가 QuickJS로 따르는 14차 모딩 계약([cpppj 계획](docs/exe/cpp-modding-plan-20261129.md)). MOD 제작 안내는 [한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md)
- [elecpj 계획](docs/elecpj-plan-20261201.md): Electron 판의 AGENTS 요구 정리·폴더 구조·EL 단계와 결정 대기. 명령과 실행 구조는 [elecpj/README.md](elecpj/README.md)
- [6개 언어 확장](docs/language-expansion-20261129.md): 원본 CD/10.78 번역 조사 결과와 독일어·프랑스어·스페인어 공통 번역 자료, cpppj 1392~1394 근거
- `tools/port_inventory.py`: cpppj 소스 대비 dotnetpj·webpj의 남은 이식량을 영역별로 집계하는 도구(`python -X utf8 tools/port_inventory.py`). 두 인수인계의 단계별 남은 양 표를 다시 만들 때 씁니다.
- [TODO.md](TODO.md): cpppj·dotnetpj·webpj/elecpj의 목표 프롬프트(각 인수인계의 작업을 끝까지 진행하는 지시와 건너뛸 검사)
- [C++ 복원 로드맵](docs/cpp-roadmap.md) / [실제 플레이 복원 계획](docs/cpp-playable-plan.md): 개발 단계와 복원 계획
- [cpppj → dotnetpj 이식 계획](docs/dotnet-cpp-port-plan-20261016.md): 이식 단위(W 번호)와 근거 목록. 현행 순서(R0~R11)와 단계별 체크 목록은 [dotnetpj 인수인계](LEFT_JOBS.dotnetpj.md) 1절이 우선합니다.
- [클론 게임 데이터](assets/README.md): 자산 구성·출처·빌드 포함 방식
- [원본 실행·별도 창 확인 규칙](docs/execution-confirmation.md): AI 작업의 실행 조건

# License

MIT License
Copyright (c) 2026 HJOW
