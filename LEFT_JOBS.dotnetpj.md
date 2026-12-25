# LEFT_JOBS.dotnetpj — 현행 상태와 남은 작업

**현재(제품 2.473·정기 전체 회귀 2.471, 2026-12-25).** 싱글플레이는 메뉴에서 시작해 건설·생산·전투까지 진행되지만 **완성된 상태로 보지 않는다.** 2026-12-20 사용자 제보(배포판 옵션 메뉴 번역 누락·다리 건설 단축키 불능, [0.14](#user-reports-20261220))는 2.354에서 고쳤고, 새 배포 ZIP을 cpppj 1546과 나란히 실행해 메뉴 번역(2.370·2.387, 다섯 언어)·다리 키와 C/Tab/U(2.377·2.388, 실제 OS 입력)·게임 중 키·마우스(2.389, 여섯 결함 수정)까지 확인했다. 한글 입력 상태의 글자 단축키도 2.451에서 고쳤다. 남은 몫은 [DN-ZIP](#user-reports-20261220)의 나머지 배포판 확인이다. 2026-12-20~22 추가 요청([0.15](#next-user-requests-20261220))은 2.355~2.371에서 끝났다(적 AI 생산 자금 조사 DN-AIPROD-1은 지시 전 보류). 자연 승리·완주는 한 번도 확인하지 않았다. **로컬 멀티플레이**는 한 PC 두 프로세스·일반 실행에서 11.01 LAN 대기실 → 전투 → 건설·생산·송금·동맹·무승부 → 서버 인수·저장 전투 재접속·신전 상승까지 되고(2.384~2.403), cpppj(2.399)·elecpj(WB E2952~E2983·2.404)와도 같은 LAN 전투에 들어간다. 별도 PC 두 대의 통신은 확인하지 않았다. 이 문서의 "구현"·"확인"은 대부분 개발 빌드·자동화 입력에서 본 것이다([확인 범위 표](#verify-scope)). 미션 시작 뒤 90프레임까지의 상태와 화면은 34경로에서 cpppj와 같다([2.468](docs/dotnet-canon-2468-20261225.md)). 그 뒤의 진행은 시계를 맞춘 임시 빌드로 비교하며 결함 여덟 개를 고쳤다([2.469](docs/dotnet-canon-2469-20261225.md)·[2.470](docs/dotnet-canon-2470-20261225.md), 결과는 2.470 문서).

**2026-12-24 진행(2.405~2.412).** cpppj 목표 마감(CP1557)의 종료 전달을 [4절](#cpp-end-1557)에 등록했다. 자기 서버 루프백(2.405)·검색 진행창 판정(2.406)과 시험 전용 `test-local-server-search,local` 진입으로 실제 34→…→33·발견·Cancel 확인(2.412), master 부재 방어(2.407), 스커미시 시작 6언어·게임 ZIP 개인 fort 제외(2.408), 포트 점유 종료 판정(2.409), 대응표 보완 DN-PMAP-4(2.410), 로그인 안내를 cpppj처럼 기록만 해 `… is present` 지속을 없앰(2.411, elecpj 교차로 확인). DN-CP1528-1-02는 기존 재접속 근거로 닫았다. **이어서(2.413~2.419):** 정기 회귀 2.413(11,310)·2.417(11,316) 확정, 거주 구역 주민 생성(2.414, R6-04 닫음)·벌룬 낙하(2.415, R6-03 닫음), elecpj·단독 Node 서버와의 교차에서 찾은 DN 종료 넷을 고침 — 메타 항해/객체/참가자 메뉴의 controlled 스택·팝업(2.416, H-1f3a3c2), 메타 Session 지면 충돌 본체(2.417, H-1 닫음), LAN 전투 session-dump(2.418, DN-CP1529-1 닫음), 전투·개인 Fort 운반체 이동 장치(2.419, DN-CP1526-1 닫음).

<a id="dn-ai20"></a>

**2026-12-24 20차 개선 AI 이식(2.447, CPP1571 `97c6c61ef`).** cpppj의 개선 AI(전략 판본 `Improved20`: 교전 중 전진 거점·실제 피해율 기준 중복 투자 감점·워크샾/신전/사제 가산·전력 열세/손실 자제·자기 사제 구출·정체 재계획)를 옮겼다. 기존 AI는 그대로이고 어려움/아주 어려움의 적 AI와 `--test-ally-ai`의 로컬·동맹 AI만 개선 전략을 쓴다(데모·편집·LAN/메타는 기존). 순수 모듈 `AiImprovedStrategy.cs`·`AiImprovedDirector.cs`와 세션 결선 `HostSession.AiImproved.cs`, 기존 AI hook 3곳, `--test-ally-policy`/`--test-enemy-policy`, 덤프 `aiplan` 행이다. 집중 Core 385·Client 213 통과, 전체 회귀·게임 실행은 하지 않았다. **함께 고친 기존 결함:** `HostSession.AiDrops.cs`의 블로커 품목 genus가 `0x400000`(다이스)이던 것을 cpppj와 같은 `0x4000000`으로 고쳐 기존 전략 AI의 방어벽 우선 순환도 달라진다. [단위 문서](docs/dotnet-canon-2447-20261224.md)·[CPP 1571](docs/exe/cpp-ai-improved-1571-20261224.md)

- [x] **DN-AI20-01 개선 AI 이식(2.447).** cpppj 시험 17건+hook 2건을 같은 기대값으로 옮기고 DN 스냅샷·옵션·덤프·분배 시험을 더했다. 대응표 새 5행과 hook 6행의 base는 `97c6c61ef`다.
- [x] **DN-AI20-05 CPP1572 후속 이식(2.448).** 다리 우회 경유점(`AiRouteField`·`WayX`/`WayY`/`Detour`)과 우세 시 적 섬 연결 마무리(`Link`, 스냅샷의 연결 표적)를 옮겼다. Core 387·Client 170 집중 통과, 대응표 다섯 행 base `7b1b9bed1`. 스냅샷의 연결 표적 채우기를 직접 겨냥한 세션 시험은 없다. 3-1의 희생 의식 금지(`!SACRIFICE_ENEMY_PRIEST`)는 원본 사제 행동 관문이 그대로 읽으므로 개선 AI에서도 유지된다(CPP 1572 4절, DN도 사제·운반체 행동을 바꾸지 않았다). [2.448](docs/dotnet-canon-2448-20261224.md)
- [ ] **DN-AI20-02 [사용자] 어려움·아주 어려움 직접 플레이.** 일반 실행(실제 시계)과 배포 ZIP에서 개선 AI를 적으로 두고 싸워 보는 확인만 남았다. 자동으로 볼 수 있는 것은 [2.473](docs/dotnet-canon-2473-20261225.md)에서 끝냈다: 고정 시각으로 1-1~1-5(어려움)와 1-1(아주 어려움)의 객체와 `ai`·`aiplan` 행이 cpppj와 같고, 정책 인자와 스커미시의 개선 AI 전개도 두 판본에서 확인했다.
- [ ] **DN-AI20-03 cpppj 후속 조정 반영.** CP-AI20-T1(우회·연결)은 2.448에서 옮겼다. CPP에는 방어·초반 경제 후속(CP-AI20-T2, 미착수)이 남아 있다. CPP 전략이 바뀌면 같은 diff를 `AiImprovedStrategy.cs`(같은 이름 함수)·`HostSession.AiImproved.cs`(스냅샷)·`AiImprovedStrategyTests.cs`에 반영한다.
- [ ] **DN-AI20-04 대응표 잔여.** 덤프의 `ai` 행과 `CampaignTestPlay.cpp/.h` 행은 [2.463](docs/dotnet-canon-2463-20261225.md)에서 끝났다. `RawCampaignSession.cpp`의 `HostSession.AiBrains`·`AiDrops`·`AiDropEvaluation`·`ClientHostGame` 행은 다른 차이가 있어 base를 올리지 않았다(전체 대조는 R11).

**다음 재개 지점(2026-12-24).** CPP1560~1568 3차 마감 전달을 [4절](#cpp-stage3-1568)에 등록했다(DN-CP1562-1·1563-1·1564-1·1565-1·1566-1). 2.473까지 커밋했고(14차 모딩 완료) 다음 제품 단위 번호는 **2.474**이다(정기 전체 회귀 **2.471 11,664**, 다음은 2.475 뒤). **2026-12-24 사용자 지시: dotnetpj 플레이 시험은 다음으로 미룬다(1-1 플레이는 사용자가 직접). 캠페인 완주가 필요한 항목(자연 승리·M3·DN-ZIP-03 미션 조작·1-1~1-5 승리 재현·최종 엔딩)은 모두 연기한다.** **2026-12-23 사용자 지시: 이 뒤로는 webpj·elecpj 작업을 DN보다 먼저 진행한다**([WB 인계](LEFT_JOBS.webpj.md#next)). **2026-12-24 사용자 지시: 단 멀티플레이어 관련 작업은 DN과 함께 진행한다** — elecpj 멀티 항목의 DN 짝(예: 2.405 DN-CP1547-1-01 ↔ EL E2986)은 WB 순서 안에서 같이 처리한다. DN을 이어 갈 때는 [자율 진행 순서](#autonomous-order) 3번 R11 마감(1·2번 정기 회귀·대응표 보완은 2.410·2.413·2.417에서 끝남; 남은 R11 실측은 두 대 PC가 필요한 DN-MP-03-02 중앙섬 안내 하나)(CPP1547·1548의 자기 서버 루프백·검색 진행창 [DN-CP1547-1·DN-CP1548-1](#dn-cp1547-1)과 `… is present` 안내 지속 [DN-MP-03-01](#now)부터)이다. 2.381~2.404의 단위는 [0.1 표](#now) 마지막 행과 단위 문서에 있다(마지막 2.404는 [LAN 전투 워크샾 생산 요청(채널 9) 연결](docs/dotnet-canon-2404-20261223.md)). 17·18차는 배포 ZIP 확인까지 끝났다(2.452·[2.453](docs/dotnet-canon-2453-20261225.md)). CPP 비교 기준은 제품 1555/11.01·최신 ZIP 1557이다(2026-12-24 cpppj 목표 마감, 종료 전달 항목은 [4절](#cpp-end-1557)). 사용자가 정하거나 직접 봐야 하는 것은 [목록](#user-needed)에 둔다.

현행 인계는 이 문서가 기준이다. 정리 직전 원문은 [2.404 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261223-through-2404)(2026-12-23)·[2.380·CP1546 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261222-through-2380-cp1546)(2026-12-22)에 있고 더 앞은 [old 문서 머리 색인](LEFT_JOBS.dotnetpj.old.md)에서 날짜/범위별로 찾는다. 이번 정리 판정은 [6절](#dotnet-archive-log)을 본다. 단위 근거는 `docs/dotnet-canon-NNNN-*.md`다(1.215는 [사용자 후속](docs/game-user-followups-20261128.md), 1.216은 [해상도 계획](docs/dotnet-resolution-1280-plan-20261128.md), 1.415는 [메뉴 높이](docs/main-menu-full-height-20261201.md), 2.318~2.319는 [2.320 문서](docs/dotnet-canon-2320-20261219.md), 2.358~2.360은 `docs/dotnet-audit-23NN-*`, 2.361은 [그래픽 조사](docs/dotnet-gfx-2361-20261222.md), 2.367은 [Vulkan 진행 기록](docs/dotnet-gfx-2367-wip-20261222.md)). cpppj·공통은 [LEFT_JOBS.md](LEFT_JOBS.md), 웹·Electron은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)가 기준이다.

<a id="dotnet-overview"></a>

## 0. 현재 상태와 다음 작업

실행 경로는 `Netstorm.Game`(`Netstorm.exe`) + 내부 `Netstorm.Client` 하나다.

| 영역 | 지금까지 본 것과 근거 | 결함·확인하지 않은 것 |
| --- | --- | --- |
| 캠페인·튜토리얼·훈련(31미션)·데모 3 | 영어·한국어 실제 클릭 진입 600프레임 62/62 종료0(2.286). 창 없는 장시간 실행은 1-1~1-5 아군 AI 48,000프레임·나머지 26미션 적 AI 32,000프레임 종료 없음(2.312), 제품 경로 창은 1-1~1-5 아군 AI 각 15,000프레임 종료0·ERROR0(2.331·2.335). 다리·유닛 생산과 배치, 사제 건설·워크샾 연구, 좌클릭 선택·이동, 채집 수입, 재시작·이탈·재진입이 이어져 있다(2.297~2.309·2.327) | 다리 건설 단축키 불능(배포판 사용자 제보)은 2.354에서 고쳐 1-1 배포 ZIP의 실제 키 입력으로 cpppj와 같음을 확인했고(2.377), 스커미시·LAN 전투와 C·Tab·U도 확인했고(2.388), 한글 입력 상태에서는 cpppj처럼 글자 단축키가 듣지 않는다([DN-BRKEY-1-03](#user-reports-20261220), 결정 대기). 자연 승리·완주는 한 번도 확인하지 않았다. 승리 창·Next Mission·최종 엔딩은 동맹을 바꾼 대본으로만 확인했다(2.284·2.291). 적 사제 포획→제단 희생은 1-1 아군 AI의 창 없는 시험에서 끝까지 돌았다(2.310). 좌클릭 채집 지시·포획·희생의 사람 조작은 미확인이다([R6-02](#r6-preports)) |
| 대본 전체·사용자 제작 | `originals/d` 대본 437개를 창 없이 600프레임씩 돌려 423개 통과(2.320). 나머지 10개는 안내 화면 파일이다 | 원본에 fort가 없는 `Temple`·`Strike`·`Sun`·`george1`은 고르면 안내 창이 뜬다([R7-03](#r7-detail), 2.451) |
| 스커미시 | 설정 화면·월드 생성·적 AI 다리 건설·내 신전 건설과 다리 지급(2.318~2.320, 실제 창) | 전투·승패(사용자 확인) |
| Edit | 맵·시나리오 편집, Add Island, Save as, Test Battle 왕복(2.296·2.323·2.326·2.327, 실제 창) | 화면의 원본 대조, AI 항목·한글 이름 입력의 실제 창 |
| 설정·표시 | 6개 언어 선택·저장과 주요 화면(2.316), 해상도 7 + FSR 12(Windows, 2.321), 안티앨리어싱·출력 프레임 기본/향상(2.317·2.322), Reset All(2.289), 치명 종료 로그(2.324), 시작 로딩(2.325), 5단계 난이도(2.356·2.371), 그래픽 모드 Vulkan(기본)·DirectX 12와 OpenGL 복구(2.368, 배포 ZIP 실제 클릭 2.369), 메인 메뉴 자동 데모(2.391) | 옵션 메뉴 번역 누락(배포판 사용자 제보)은 고쳐 다섯 언어 배포 ZIP으로 메인 메뉴 옵션·도움말·하위 메뉴·게임 중 옵션·월드 객체 메뉴를 cpppj와 대조했다(2.370·2.387, 2.387은 내부 자동 입력). 남은 것은 전체 글자([DN-ZIP-01](#user-reports-20261220))·물리 모니터·4K·Windows 11/ARM이다. Linux·Mac은 실행하지 않았다(R10) |
| 로컬 멀티플레이 | 한 PC 두 프로세스·로컬 `R.exe lan`: 접속 → 메타맵 → 전투 방 → 전투 월드 → 건설·송금·이탈·인수(2.340~2.353, 고정 시각). 일반 실행(실제 시계·`--ui-follow` 자동 입력): 검색 → 전투 시작(2.380·2.384), 전투 방 메뉴와 결과 창 Continue(2.392·2.393), 종료 판정·동맹·무승부·접속 끊김(2.394), 11.01 LAN 대기실(2.396·2.397), 저장 전투 재접속과 SP·거주 구역 복구(2.398·2.403), 신전 상승(2.400), cpppj ↔ DN 대기실·전투(2.399), elecpj ↔ DN 대기실·건설·생산·송금·인수·재접속·채팅(WB E2952~E2983·2.404). 배포판에 서버 동봉(2.350, [사용법](docs/dotnet-server-usage.md)) | 한 PC 두 참가자 시험은 검사 전용 `--test-peer-port`로 한다(2.384). 별도 PC 두 대는 미확인이다. 전투 시작 직후 DN만 `… is present` 안내가 오래 남는다([DN-MP-03-01](#now)). CPP1547·1548의 자기 서버 루프백 접속·검색 진행창([DN-CP1547-1](#dn-cp1547-1))을 포함해 남은 R11 항목은 [0.1 목록](#now) |

- <a id="verify-scope"></a>**확인 범위(중요).** 실제 창 검사는 거의 모두 **개발 빌드**(`bin/Release`)에 `--ui-script` 자동화 입력과 `--fixed-frame-ms` 고정 시각을 쓴 것이다. 자동화 키는 입력 큐에 사건을 바로 넣으므로(2.177) 실제 키보드가 지나는 경로를 확인하지 못한다. 배포 ZIP 실행은 아래 표의 범위뿐이다.

| 실행 형태 | 확인한 것 |
| --- | --- |
| 배포 ZIP, 실제 OS 입력(에이전트의 Win32 `mouse_event`·`keybd_event`)·실제 시계 | cpppj 1546과 나란히: 그래픽 모드 전환·설정 초기화·한국어 옵션 메뉴(2.369), 메인 메뉴 옵션·도움말·해상도 하위 메뉴의 5개 언어와 메뉴·미션 ESC(2.370), 난이도 표시·저장·초기화(2.371), 1-1 객체 메뉴·바깥 클릭·사제/신전 메뉴 한국어·다리/직전 키·T·Pause·방향키(2.377), 스커미시·LAN 전투의 다리 키·C·Tab·U·한글 입력 상태(2.388), 게임 중 키·마우스 대조와 채팅·미니맵·F12 등 여섯 결함 수정·길게 누르기(2.389) |
| 배포 ZIP, 자동화 입력(시계 기록이 있는 것은 고정 시각) | 한국어 메인 메뉴와 3개 미션 각 600프레임 무오류(2.294), 영어 스커미시·1-1 진입(2.320), 새 맵·Add Island·다리 배치·1-1 진입·전체화면 메뉴 커서(2.326), Connect!→메타맵(2.350), 생산 비용 경계(2.365). 실제 시계로는 한일 일반 굵기 창/전체화면(2.357)과 해상도 19종·옵션/화면 10조합(2.363), 두 참가자 전투 시작과 로그인 안내(2.384), 다섯 언어의 하위 메뉴·게임 중 옵션·워크샾 메뉴(2.387), 새 사용자 폴더에서 영어/한국어 1-1 아군 AI 2,400프레임과 3개 미션 1,800프레임(2.472, 종료 0)을 봤다. 5개 언어는 2.316 문서가 "배포본의 실제 창"이라고 적지만 화면별 기록은 개발 빌드 것만 있다. 2.281(DN-TUT-4c)은 ZIP을 풀지 않고 파일 목록만 봤다 |
| 배포 ZIP, 사람 입력 | 사용자 시험뿐이다. 결함 제보: 편집 덱 다리·전체화면 커서(2.326에서 처리), 옵션 메뉴 번역·다리 단축키([0.14](#user-reports-20261220)) |
| 개발 빌드, 일반 실행(실제 시계)·자동화 입력 | 타이틀(2.295), 1-1 진입 750~900프레임(2.317·2.322), 해상도/FSR 전환과 재실행(2.321), 영어 스커미시 장시간(2.320), 1-1 단축키 입력(2.354), 두 그래픽 API의 `thewarbegins` 900프레임(2.368), 두 참가자 LAN 전투 시작(2.380, 확인 접속 포트를 바꾼 임시 빌드), 자동 데모 15분(2.391), LAN 전투 방·종료 판정·대기실·재접속·신전 상승과 cpppj·elecpj 교차(2.392~2.404, `--ui-follow`·`--ui-script`) |
| 개발 빌드, 자동화 입력·고정 시각(시계를 적지 않은 단위도 여기에 둔다) | 그 밖의 실제 창 확인 전부(메뉴·단축키·한국어·6개 언어·튜토리얼 48조합·Edit·Test Battle·엔딩·취소 복귀·멀티플레이). 단축키 확인(2.094~2.184)은 영어 화면이다 |
| 창 없는 세션·단위 시험만 | 길게 누르기의 UI 대상(1.895~1.898), 전체화면 가장자리 스크롤(1.778), AI 에너지 검사(2.293), 알려진 버그 10건(2.324, 코드 대조), 난이도의 AI 적용, 회수·기도·대피·낙하(2.302~2.304), 장시간 미션 실행(2.312) |

- **원본과의 동일성.** 메인 메뉴 12장면의 논리 BMP는 cpppj와 바이트 일치(0.381~0.388). 34경로의 90프레임 상태와 화면을 cpppj와 맞췄고([2.468](docs/dotnet-canon-2468-20261225.md)), 입력 없이 AI만 움직이는 진행은 미션 경로 전부가 4,000프레임까지 같다([2.471](docs/dotnet-canon-2471-20261225.md), AI 자금 결정 2.450의 의도된 차이 제외). 사람이 건설·생산·다리를 놓는 진행도 비교한 지점에서 같다([2.472](docs/dotnet-canon-2472-20261225.md)). 개선 AI끼리 싸우는 1-1~1-5도 같다([2.473](docs/dotnet-canon-2473-20261225.md)). 데모 셋은 시계가 25/75ms 어긋나 바이트로 비교하지 못했고, 소리(L5)는 비교하지 않았다.
- **검사 기준선.** 마지막 정기 전체 회귀는 2.471(합계 11,664, 실패 1건은 낡은 시험이라 고침, [5절](#regression-next))이고 다음은 2.475 뒤다. 정기 실패 규명 DN-REG-1(1.807)·DN-REG-2(1.903)는 완료다.

<a id="now"></a><a id="09-바로-다음-작업"></a><a id="r4-board"></a>

### 0.1 재개 순서와 최근 완료 요약

<a id="dotnet-pause-1274-20261129"></a><a id="resume-1394-1395"></a>

<a id="autonomous-order"></a>**자율 진행 순서(사용자 개입 없이 진행 가능한 작업, 착수 순서, 2026-12-23 정리).** 각 단위 착수 전에 마지막 단위 문서의 "남은 범위"와 새 사용자 지시를 확인하고, 사용자가 목표를 따로 주면 그것을 먼저 한다. 실제 게임 구동·별도 창이 필요한 검증은 AGENTS.md 예외 호스트(10.0.0.15 vm-debian-codex·10.0.0.17 VM-W11-Codex·192.168.0.94 HJOW-Athlon)에서는 자율로 하고, 그 밖의 호스트에서는 실행 전에 사용자 확인을 받는다. 검증 성격의 일은 [검증 묶음](#verify-bundles) 단위로 한 번에 실행한다.

**CPP 대조.** CPP1546까지의 변경 판정은 2.379에서 마감했다([4절](#cpp-recent-1546)). 남은 것은 DN-CP1546-2-02·3-02와 아래 R11 목록의 각 -02 실제 확인이다. 적 AI 생산 자금 조사([DN-AIPROD-1](#ai-production-funds))는 2.450에서 끝냈다. 2026-12-20~22 추가 요청([0.15](#next-user-requests-20261220))은 모두 끝났다.

1. ~~**정기 전체 회귀([DN-V1](#verify-bundles)) — 지금 차례.**~~ **2.413 확정(11,310 실패0).** 2.395 확정, 2.399 실행의 1건 간헐 실패 뒤 2.400~2.404 다섯 단위가 지났고 공통 한국어 번역(E2961, `assets/lang/korean/xlat.korean`)도 바뀌었다. DN 재개 첫 작업으로 하고 시작 전에 사용자에게 시점을 묻는다. 2.399의 `ViciousArcSpireNaturallyDestroysFactories(86, 86)` 실패가 다시 나오면 원인을 판정한다. 완료 기준: [5절](#regression-next) 한 줄 갱신(실패0 확정 또는 실패 원인 등록).
2. ~~[DN-PMAP-4](#dn-pmap-4) 대응표 보완~~ — 2.410 완료. 할 일: 2.391~2.401에서 행 없이 들어간 C# 파일의 행 또는 DN 전용 사유, `ModLanAdmission.h` 행 base 교정. 완료 기준: 항목의 완료 기준.
3. **로컬 멀티플레이 마감(R11).** 할 일: [DN-CP1547-1·DN-CP1548-1](#dn-cp1547-1)(자기 서버 루프백 접속·검색 진행창 수명, CPP1547·1548; -01은 2.405·2.406 완료, -02 실제 확인 남음) → [DN-CP1549-1](#cpp-end-1557)(master 상실 -1 방어, CPP1549; -01은 2.407 완료, DN-CP1551-1은 2.393·2.397로 이미 완료) → ~~DN-MP-03-01~~(2.411 완료) → ~~DN-MP-14~~(2.409 판정: cpppj와 같음) → 나머지 [R11 목록](#now)을 [DN-V4](#verify-bundles) 한 실행으로. 완료 기준: 각 항목(별도 PC 간 통신은 사용자 확인).
4. **[DN-ZIP](#user-reports-20261220) 배포 ZIP 확인([DN-V7](#verify-bundles)).** 할 일: ([DN-CP1552-1·DN-CP1553/1554-1](#cpp-end-1557)은 2.408 완료) DN-ZIP-01·03~06의 남은 범위(2.401 NetstormHQ 삭제의 다른 언어 화면 포함)를 돌려 자동화·개발 빌드에서 가려진 결함을 더 찾는다. 완료 기준: 각 항목과 새 결함의 등록.
5. **17·18차(AGENTS `d8598ed8a`) — 끝.** 도구(DN-UPTOOL-1~5)와 묶음·표시·옵션·배포(DN-ENH-1~5)를 마쳤다. 도구는 게임 배포 ZIP에 넣지 않는다. 완료 기준: [3.6](#dotnet-asset-upscaling) 각 항목. [계획](docs/enhanced-assets-plan-20261222.md)
6. ~~**[SL-9-01](#sl9-mission-fort-login) 단일 미션의 자연 로그인과 9단계 적재.**~~ **의도된 구조 차이로 닫았다([2.472](docs/dotnet-canon-2472-20261225.md)).** 원래 완료 기준(`NativeLoaded`가 참)은 충족하지 않았고, AI와 사람의 요청 결과가 cpppj와 바이트까지 같아 구조를 바꾸지 않기로 했다. 함께 닫은 것: R4-5a·R4-5·R4-6·R6-G6.
7. **R6·R7 잔여.** 할 일: [R6-01~05](#r6-preports)(DN-START-LOAD-1은 2.465 완료). 완료 기준: 각 항목.
8. **원본 상태·화면 일치(R4·R5 마감) — 끝남.** 34경로 재수집으로 R4-8 M1·R5 D2를 닫았다([2.468](docs/dotnet-canon-2468-20261225.md)). R4에서 남은 것은 소리 출력 확인(R4-4 남음 2b)이다. **진행 비교:** 2.469에서 남긴 `bc7sun_bars76`은 빠져 있던 전투 자원 프레임 때문이라 옮겼고, `bc6mows76`은 2.450의 AI 자금 결정에 따른 의도된 차이다([2.470](docs/dotnet-canon-2470-20261225.md)). 2.471에서 미션 경로 전부를 4,000프레임까지 비교해 차이 0을 확인했다([2.471](docs/dotnet-canon-2471-20261225.md)). 2.472에서 사람이 건설·생산·배치·이동·회수하는 입력을 네 미션에서 비교해 차이 0을 확인했다([2.472](docs/dotnet-canon-2472-20261225.md)). `guardmyback` 데모는 브리핑을 닫은 뒤 100프레임까지 같고, 그 뒤는 비교 도구가 만드는 한 프레임 위상 때문에 갈린다. 다리 이어 놓기도 같다. 나머지 데모 둘은 800프레임까지 정상으로 돌지만 시계가 어긋나 바이트로 비교하지 못했다. **비교하지 않은 것:** 아이스 타워 파괴 뒤 재생성.
9. ~~4차 로컬 MCP와 7차 시작 실패 로그.~~ 완료([DN-MCP-01~04](#dotnet-r8-requirements), 7차는 [2.463](docs/dotnet-canon-2463-20261225.md)).
10. **R10 Linux.** 할 일: 예외 호스트 vm-debian-codex에서 Vulkan 출력 경로·빌드·실행·저장 경로·권한 확인. Linux·Mac 제품 지원의 후순위는 유지한다. 완료 기준: 1절 R10 행(Apple Silicon Mac은 장비가 필요하다).

**끝난 순서 항목(2026-12-22 순서 기준).** 1번 DN-MP-05-01·DN-MP-13(2.384), 3번의 DN-UPTOOL-1~3·5(2.382~2.386), 4번 사용자 제보 잔여(DN-OPTTR-1 2.387·DN-BRKEY-1-01·02 2.388, 1-03은 D-IME-1 결정 대기), 6번 DN-CP1546-2-03·DN-PMAP-3(2.390)과 DN-SRCPKG-1(2.395), 7번 R11의 DN-CP1500-1-02·DN-MP-02·05·08·11(2.393~2.404).

<a id="user-decisions-20261224"></a>**2026-12-24 밤 사용자 결정(새 /goal 착수 때 받은 답).** 아래는 이제 자율로 진행한다. 고르지 않은 것은 현행 유지·보류다.

- **착수:** 14차 모딩([MOD-1-CP~MOD-5c](#dotnet-modding), [DN-MODSP-1](#user-reports-20261210) 포함)과 17·18차 향상된 에셋([DN-UPTOOL-4 → DN-ENH-1~5](#dotnet-asset-upscaling), elecpj [EL-14](LEFT_JOBS.webpj.md#el-14)).
- **D-ENH-1 확대 방식:** 유닛·건물·GIF는 AI(`realesrgan-x4plus`), **지형은 MMPX**(AI는 규칙 무늬가 생김), 색 띠가 보이는 정보창 초상 셰이프도 MMPX. **D-ENH-2** 기본값은 꺼짐. **D-ENH-3**은 묻지 않았으므로 현행(타이틀 RGB 항상 사용) 유지.
- **R7-03:** fort가 없는 캠페인 4개를 고르면 종료 대신 안내 창을 띄운다(2.451 완료).
- **D-IME-1:** 글자 입력칸이 없을 때는 한글 입력 상태여도 글자 단축키가 듣게 한다(cpppj와의 의도적 차이, 2.451 완료).
- **D-EL-10(elecpj):** 단독 Node 서버는 배포 ZIP과 소스 배포판에 스크립트·bat/sh 실행기로 넣고 사용자가 설치한 Node.js로 실행한다.
- **고르지 않음(보류 유지):** 16차 DLSS 4.5·FSR 3.1(DN-DLSS-1~3·DN-FSR31-1~2), dotnetpj 조각 회전 버튼(DN-LPRC-4), `TEST02.fort` 교체.

<a id="user-needed"></a>**사용자 개입이 필요한 항목(자율 순서에 넣지 않음).**

- **결정이 필요한 것.**
  1. 정기 전체 회귀를 언제 돌릴지(4단위마다, 약 20분 + 빌드). 2.413에서 확정했다(2026-12-24 /goal 진행 중 실행). 다음은 4단위 뒤다([5절](#regression-next)).
  2. 원본에 fort 파일이 없는 사용자 캠페인 4개(`Temple`·`Strike`·`Sun`·`george1`)를 고르면 게임이 종료됐다. **결정됨(2026-12-24): 안내 창으로 바꿨다(2.451)**([R7-03](#r7-detail)).
  3. 일본어 글꼴: DN은 비트맵 글꼴만 읽어 갈무리11을 쓴다. cpppj·webpj의 Noto Sans JP(윤곽선)까지 지원할지([DN-LANG-3](#dotnet-language-expansion)).
  4. `assets/game-data/d/TEST02.fort`가 `originals/d`보다 낡았다(2,121바이트 대 5,282바이트, 개발용 시험 맵·공통 자료). 바꿀지([2.327](docs/dotnet-canon-2327-20261220.md)). 2026-12-24에 물었으나 고르지 않아 현행 유지.
  5. D11 조각 회전 대체 → [DN-LPRC-4](#long-press-right-click). D8 한국어 글자 선명도 → [0.3](#korean-font-change)(DN 전체화면의 정수 1배 배율과 cpppj 화면비 맞춤 차이도 이 결정에서 정한다, [2.389](docs/dotnet-canon-2389-20261223.md)). D4 알려진 버그 12건의 재현 조건·올바른 동작([LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)).
  6. **D-IME-1** 한글 입력 상태에서 글자 단축키가 듣지 않는 것(cpppj도 같음, [2.388](docs/dotnet-canon-2388-20261223.md))을 DN에서 고칠지. **결정됨(2026-12-24): 고쳤다(2.451).** 글자 입력칸이 없을 때 게임 창의 IME를 떼며 cpppj와 달라진다([DN-BRKEY-1-03](#user-reports-20261220)).
  7. **D-ENH-1·2는 결정됨(2026-12-24, [위 기록](#user-decisions-20261224)), 3은 현행 유지로 결정, 4는 묶음이 57 MB라 보통 파일로 커밋해 끝남.** 17·18차([계획 6절](docs/enhanced-assets-plan-20261222.md#decisions), elecpj도 같은 결정을 따른다): **D-ENH-1** 범주별 업스케일 방식 채택(DN-UPTOOL-4 비교 시트를 본 뒤), **D-ENH-2** 「향상된 에셋 사용」 기본값(권장 꺼짐), **D-ENH-3** 기존 타이틀 RGB(CP1442 `titleMenu2x.bmp`)를 이 옵션에 묶을지(결정 전 현행 유지), **D-ENH-4** 묶음 크기가 저장소 예산을 넘을 때의 보관 방식(측정 뒤 필요할 때만).
- **착수 시점을 사용자가 정하는 것.** (14차 모딩은 2026-12-24 착수 지시를 받아 빠졌다.) 16차 [DN-DLSS-1~3·DN-FSR31-1~2](#dotnet-dlss)(착수 대기는 2026-12-01 결정 유지, 범위는 2026-12-22 AGENTS 변경 반영), (적 AI 생산 자금 [DN-AIPROD-1](#ai-production-funds)은 2026-12-24 진행 지시로 이 목록에서 빠졌다.)
- **사용자 환경에서 확인할 것.** 배포판 전체화면에서 커서가 보이지 않던 제보는 개발 PC에서 재현하지 못해 게임이 직접 그리도록 바꿨다. 제보한 환경의 확인이 필요하다([2.326](docs/dotnet-canon-2326-20261220.md)).
- **사람이 직접 봐야 하는 확인 → [DN-V5](#verify-bundles).** 자연 승리·완주와 최종 엔딩([DN-END-03](#final-campaign-ending)), 튜토리얼 전체화면·후반([DN-TUT-4b](#tutorial-objective-port)), 스커미시 전투·승패, 전체화면 전환·재실행, 물리 키보드(타이틀 넘기기·F2~F9·방향키·ESC)·마우스(가장자리 스크롤·미니맵)·터치 길게 누르기, 소리 청취, 자동 데모 중 Esc 메뉴·나가기([2.391](docs/dotnet-canon-2391-20261223.md)), 탐색기 아이콘([0.4](#exe-icon)), 번역 문장 검수([DN-LANG-4](#dotnet-language-expansion)), 다른 DPI·모니터·4K, 향상된 에셋 켜짐 화면의 육안 판단([DN-ENH-5](#dotnet-asset-upscaling) 뒤).
- **다른 PC·OS → [DN-V6](#verify-bundles).** PC 두 대의 LAN, Apple Silicon Mac, Windows 11/ARM, 음향 실장치 2건·`DSERR_NODRIVER`, DLSS GPU.

<a id="verify-bundles"></a>**검증 묶음.** 한 번의 실행·세션에서 함께 확인할 수 있는 남은 검증이다. 체크와 완료 기준은 원래 위치(링크)에 있고, 묶음을 실행하면 결과를 단위 문서에 항목 ID별로 적고 해당 체크를 갱신한다.

| 묶음 | 포함 항목 | 한 번에 할 절차 | 완료 기준 | 선행 조건 |
| --- | --- | --- | --- | --- |
| **DN-V1** 정기 전체 회귀 | 5절 [정기 단일 기준](#regression-next) | 5절 명령을 백그라운드로 1회 실행하고 세 결과 줄과 TRX `<Counters`를 확인한 뒤 5절 한 줄만 갱신 | Assets·Core·Client 실패0(음향 실장치 2건 미실행은 구분)·`%USERPROFILE%\Saved Games\Netstorm` 전후 불변([DN-ISO-1](#dn-iso-1)) | 사용자에게 시점 확인 |
| **DN-V2** 34경로 상태·화면 재수집(자율) | [R4-2c·2d·3a·4 남음 1·5e2·8](#r4-detail)·[R5-4c3c1·4c4c3·5b3b](#r5-detail)·[DN-CP1546-3-02](#cpp-recent-1546) | 같은 시드·고정 시각·빈 사용자 루트로 cpppj 제품 1546 Release와 DN Release의 34경로 덤프(`dotnetpj/tools/l2_compare.py --capture`)와 화면(`dotnetpj/tools/l4a_mission_batch.py`)을 모은다. 2.335부터 `--mission`도 메뉴와 같은 제품 경로다 | 끝남([2.468](docs/dotnet-canon-2468-20261225.md)) | — |
| **DN-V3** 메뉴 경로 진행 실제 창(자율) | [R6-02](#r6-preports) 조작(Tutorial3 D1 그림·연속 미션은 [2.465](docs/dotnet-canon-2465-20261225.md) 완료) | 격리 사용자 루트로 미션·Edit를 한 세션에서 진행하며 캡처. `--test-ally-ai`(2.311)로 자동 진행할 수 있다 | 각 항목의 완료 기준 | — |
| **DN-V7** 배포 ZIP 확인(자율) | [DN-ZIP-01~06](#user-reports-20261220) | `package-dotnetpj.ps1`로 만든 ZIP을 새 폴더에 풀고 격리 사용자 루트로 `--fixed-frame-ms`·`--ui-script` 없이 띄운다. 조작은 운영체제의 실제 키·마우스 입력(2.370·2.377의 Win32 입력, 방향키는 확장 키 표시를 붙인다)으로 하고 언어마다 cpppj 1546과 나란히 화면을 캡처 | 각 항목의 완료 기준 | —(DN-OPTTR-1·DN-BRKEY-1-01·02는 끝남, 1-03은 D-IME-1 결정 뒤) |
| **DN-V4** 로컬 두 참가자(자율: 한 PC 두 프로세스) | [R11 목록](#now) 전부·[DN-LPRC-3c](#long-press-right-click)·[DN-DECK-VISUAL-2b](#dn-deck-visual)·[DN-GMENU-1b](#r6-flow)·[R4-3b](#r4-detail)·[DN-CP1529-1-02](#now)·[DN-CP1522-1-02](#now)·[DN-CP1526-1-02](#now)·[DN-CP1528-1-02](#now) | 격리 사용자 루트 둘·Options의 Connect → LAN 대기실(2.397부터. 메타맵·전투 방 옵션은 제품 메뉴에서 갈 수 없어 시험 진입이 필요) → 전투(덱 도킹·생산/건설·게임 메뉴 LAN 행·동맹·무승부) → 역할 교환·재접속 → 종료를 **일반 실행**으로 돌린다 | 각 항목의 완료 기준과 양쪽 종료0 | —(DN-MP-05-01·DN-MP-13은 2.384에서 끝남) |
| **DN-V5** 사람 확인(사용자) | [사용자 개입 목록](#user-needed)의 사람 확인 전부 | 배포 ZIP 압축 해제본 하나로 체크리스트를 확인 | 사용자 확인 기록 | 배포본은 `package-dotnetpj.ps1`로 만든다(최근 확인본 2.377) |
| **DN-V6** 다른 OS·하드웨어 | R10 Linux·Mac, Windows 11/ARM·4K([DN-RES-4](#dotnet-resolution-1280)), [DN-GFX-8](#dotnet-graphics-api)·[DN-DLSS-3·DN-FSR31-2](#dotnet-dlss)·[DN-ENH-5](#dotnet-asset-upscaling)의 다른 GPU·4K, 음향 실장치, 별도 PC 간 LAN | 장치별로 같은 배포본·같은 체크리스트 | 장치별 확인 기록 | 해당 장치(Linux는 예외 호스트에서 자율) |

**재개 시 지킬 경계.** 현재 프레임/TYPE·권한/MissionPost·레벨·공간·피해·Runtime pin과 공유 Player/Core·Surface·Source·Registry는 실제 장치를 쓴다. 장치 결선 위치는 단일 미션 `ClientHostGame.BuildMissionSession`·`LoadOwnedNativeMissionWorld`, LAN 전투 `LoadOwnedNativeBattleWorld`(`ClientHostGame.NativeBattleWorld`)다. 미연결 후크를 무동작이나 임시 표로 통과시키지 않는다(사슬에 없는 가상 표는 조용히 지연값을 돌려주므로 2.337처럼 동작이 빠져도 오류가 나지 않는다). 다른 채팅의 CPP/WB 변경은 DN 커밋에 넣지 않고 보호 원본을 유지하며 push하지 않는다. 단위 스냅샷을 복사할 때는 독립 새 산출물로 이전 DLL 재사용을 막는다([1.642](docs/dotnet-canon-1642-20261204.md)). 보호 원본/CD 1,817파일의 기준은 `extracted/dotnet-1493-protected-baseline.json`이다.

<a id="user-test-scope"></a>**사용자 검사 범위(2026-11-22·2026-12-19 지시).** 포획/희생·특정 적 공격·시나리오 승리는 캠페인 1-1~1-5와 스커미시의 아군 AI(`--test-ally-ai`)로만 재현하고 나머지는 사용자 확인으로 둔다. 완주 시험은 하지 않고 진입을 막는 결함과 진입 뒤 600프레임 무오류만 확인한다(플레이는 사용자). `--test-ally-ai`·`--ui-script` 등 검사 옵션은 일반 실행·메뉴에 노출하지 않는다.

**R11 로컬 멀티플레이 열린 항목.** [공통 근거](docs/dotnet-cpp-lan-followup-20261126.md). 새 ID 중도 참가는 추가하지 않는다(CP1380 사용자 결정). CP 재현을 DN 재현으로 세지 않는다. 서버는 동봉한 11.01 `R.exe`이며 LAN 서버 UDP 공유 정책([LEFT_JOBS.md 0.12](LEFT_JOBS.md#lan-udp-reuse))을 따른다.

- [x] <a id="dn-cp1547-1"></a>**DN-CP1547-1 자기 서버 접속 주소(CPP1547, 2026-12-23 CP 등록).** CPP1547에서 State38의 자기 서버 접속을 127.0.0.1로 바꿔, hostname의 첫 가상 IPv4와 `R.exe`의 LAN IPv4가 달라 자기 로그인 요청이 무응답이 되던 문제를 고쳤다. [근거](docs/testing/cpp-local-self-connect-1547-20261223.md)
  - [x] **DN-CP1547-1-01 루프백 접속(2.405).** `ClientMetaSearchState` 38분기가 조회 실패·즉시26/zone1 순서를 유지한 채 `127.0.0.1`로 접속한다(elecpj E2986과 같음). 제품의 11.01 LAN 대기실은 이미 `127.0.0.1` 기본이다. [2.405](docs/dotnet-canon-2405-20261224.md)
  - [x] **DN-CP1547-1-02 실제 37/38→33·발견36(DN-V4). 완료(2.412): 시험 전용 `test-local-server-search,local`로 자기 서버 실행·루프백 로그인 → 메타, 서버 선실행 발견 → 메타 확인([2.412](docs/dotnet-canon-2412-20261224.md)).** 메타 검색은 2.397 뒤 제품 메뉴에서 닿지 않아 시험 진입이 필요하다. 완료 기준: 실제 34→35→37→38→26…33과 서버 선실행 발견36→33, Client 종료0.
- [x] **DN-CP1548-1 메타 검색 진행창의 수명(CPP1548, [CPP 종료 전달 목록](LEFT_JOBS.md#cpp-end-handoff)에서 옮겨 등록).** CPP1548은 검색 중(State34/35) `Searching for local … server.` 진행창이 팔레트/컨트롤 재합성에서 바로 반납되던 것을 고쳐, 메타 전송 중 확정 Native 상태가 20~38이면 창을 보존한다. 완료 기준: DN 경로에서 검색 진행 표시·Cancel 뒤 State3/4 복귀·정상 로그인 뒤 안내 정리를 확인하고, CPP `UberGump::Compose` 수정이 DN에도 필요한지 판정한다(CPP 실행으로 대신하지 않는다). [근거](docs/testing/cpp-search-progress-1548-20261223.md)
  - [x] **DN-CP1548-1-01 진행창 유지와 수정 필요 판정(2.406).** DN은 팔레트 교체 때 컨트롤을 다시 합성하지 않아 CPP의 즉시 반납 경로가 없다(수정 불필요). 실제 분배 19→34→35 뒤 진행창이 35 대기 다섯 프레임 동안 열려 있음을 게임 시험으로 고정했다. [2.406](docs/dotnet-canon-2406-20261224.md)
  - [x] **DN-CP1548-1-02 실제 Cancel·정상 로그인 뒤 정리(DN-V4, DN-CP1547-1-02와 같은 실행). 완료(2.412): 검색 중 Cancel → 메인 메뉴, 로그인 뒤 검색 안내 정리([2.412](docs/dotnet-canon-2412-20261224.md)).** 완료 기준: 검색 중 Cancel → State3/4와 창 정리, 만료 → 37/38 → 33 뒤 검색 안내 정리.
- [x] **DN-CP1522-1 내용물 Drop 삭제의 지급 억제 전파.** 11.01 통신 의미 확장이며 구형 10.78은 보장하지 않는다. [CPP 근거·계약](docs/testing/cpp-lan-carrier-1522-20261221.md)
  - [x] **DN-CP1522-1-01 전달·복원과 두 풀 검사(2.376).** 억제 내용물의 삭제에 `0x40000000`을 싣고 수신 직전에 +22를 복원한다. [2.376](docs/dotnet-canon-2376-20261222.md)
  - [x] **DN-CP1522-1-02 실제 TCP Drop/Pickup 왕복(DN-V4와 같은 실행). 완료(2.427): elecpj 서버·DN 참가자 로컬 TCP에서 호스트 소유(elecpj 입력)·DN 소유(DN 실제 입력) 벌프의 Drop→Pickup→Drop마다 두 끝의 내용물·바닥 결정·SP(6500) 일치, 정상 종료. 함께 찾은 DN 결함 둘(결정 실은 벌프 우클릭 시 미연결 훅 종료, 메뉴의 Drop/Cast 명령 값 뒤바뀜)을 고쳤다.** [2.427](docs/dotnet-canon-2427-20261224.md)
  - [x] **DN-CP1522-1-03 DN 서버 방향. 완료(2.428): DN 방장·elecpj 참가자에서 elecpj 소유(elecpj 입력)·DN 소유(DN 입력) 벌프의 Drop→Pickup→Drop마다 두 끝 일치·SP 보존·정상 종료. 시험 준비는 검사 전용 ui-script `test-carrier`.** [2.428](docs/dotnet-canon-2428-20261224.md)
- [x] **DN-CP1526-1 부분 적재 복구 게시/조회/반영.** 저장/통신 형식은 유지한다. [최신 CPP](docs/testing/cpp-native-begin-1528-20261221.md)
  - [x] **DN-CP1526-1-01 조회·반영 구분과 게시 시점(2.378).** 안내 조회는 현재 Fort를 바꾸지 않고, 통신 전투는 시작 완료 뒤에만 복구 파일을 쓴다. 단일 미션은 로그인하지 않는 구조라 복구 파일을 쓰지 않는다([SL-9-01](#sl9-mission-fort-login)). [2.378](docs/dotnet-canon-2378-20261222.md)
  - [x] **DN-CP1526-1-02 실제 두 참가자 시작·저장·재읽기와 시작 전 상실(DN-V4).** 완료 기준: 양쪽 정상 시작·checkpoint·기존 파일과 현재 Fort 보존. **완료(2.419): 정상 시작·저장·재읽기는 2.398·2.403, 시작 전 방장 상실 뒤 DN 복구 파일 미게시·개인 Fort 통계(13·5·2) 보존은 elecpj 교차로 확인. 함께 찾은 전투·개인 Fort의 운반체 이동 장치 미설치(종료)도 고쳤다.** [2.419](docs/dotnet-canon-2419-20261224.md)
- [x] **DN-CP1528-1 현재 연결 표의 로그인/활동 방송 확인.** [CPP 근거](docs/testing/cpp-native-begin-1528-20261221.md)
  - [x] **DN-CP1528-1-01 코드 경로 대조(2.378).** 로그인·타이머·64h 방송이 현재 연결 표를 쓴다. 수정 없음. [2.378](docs/dotnet-canon-2378-20261222.md)
  - [x] **DN-CP1528-1-02 두 끝의 시작 타이머 완료·상호 heartbeat·저장/재읽기(DN-V4). 완료(2026-12-24 근거 대조): 2.398 DN↔DN 일반 실행에서 전투 시작·채팅 뒤 주최자 강제 종료 → 인수 → `startupStateCheck=1` 재실행 → 저장 전투 재접속·양쪽 채팅, 2.403 재접속 쪽 SP·거주 구역 복구, WB [E2954](docs/elecpj-dn-lan-cross-2952-20261223.md) DN↔elecpj 두 방향 인수·재접속(DN 재실행 뒤 20초 생존·상대 Ready)에서 시작 타이머 완료·상호 연결 감시·저장/재읽기가 모두 실행됐다.** phase14만으로 시작 완료를 판정하지 않는다. 2.380에서 수신 시각 기준 결함을 고쳐 방장·손님의 연결 감시 오판이 없어진 것까지 확인했다. 저장/재읽기는 미확인. [2.380](docs/dotnet-canon-2380-20261222.md)
- [x] **DN-CP1529-1 BYTE HP 수신의 상위 바이트 잔존.** 11.01 의도적 차이(cpppj 1529와 같음, 송신·패킷 형식 불변). [CPP 근거](docs/testing/cpp-lan-hp-1529-20261221.md)
  - [x] **DN-CP1529-1-01 수정·왕복 검사(2.372).** BYTE 복사 뒤 상위 바이트를 0으로 쓴다. 부분 0/255·WORD 256·최대값 생략·signed WORD의 송신→복원→수신→표시 왕복(최대 200·5000, 두 형식). [2.372](docs/dotnet-canon-2372-20261222.md)
  - [x] **DN-CP1529-1-02 로컬 TCP 건설·HP 확인(DN-V4와 같은 실행).** 완료 기준: 두 참가자의 건설·생산 중 같은 객체의 HP 일치와 자체 교전 범위 기록. CPP의 최대 200 훨리베이스 건설 통과를 DN의 실제 피해/회복 완료로 세지 않는다. **완료(2.418): elecpj 서버 아래 DN이 지은 신전 5000·워크샾 3000·생산 유닛 700의 HP가 양쪽에서 같고 건설 중 표본도 같은 흐름(교전 없음, 사용자 제한). LAN 전투 `session-dump` 결선 포함.** [2.418](docs/dotnet-canon-2418-20261224.md)
- [ ] **DN-MP-03 로그인·입장 안내 구별.** 진행 창 연결(1.756·1.786·1.809)과 실제 전투 로그인 표시(2.345~2.346)는 확인했다. 아래 둘이 닫히면 체크한다.
  - [x] **DN-MP-03-01 전투 시작 직후 `… is present` 안내 지속(DN-MP-02-03에서 옮김). 완료(2.411): 로그인 `playerNotice(3,참가자,1)`을 cpppj·웹/elecpj는 기록만 하는데 DN만 10초 안내로 띄웠다 → cpppj처럼 기록만. elecpj 주최 교차의 전투 시작 8초 뒤 DN 화면에 `Game started!`만 남음을 확인([2.411](docs/dotnet-canon-2411-20261224.md)).** elecpj·cpppj와의 교차 화면에서 전투 시작 8초 뒤 DN만 두 참가자의 `… is present`를 계속 보이고 elecpj·cpppj는 `Game started!`만 보였다(WB [E2952](docs/elecpj-dn-lan-cross-2952-20261223.md), [2.404](docs/dotnet-canon-2404-20261223.md)의 남은 것). 표시 시간 차이일 수 있다. 완료 기준: cpppj와 같은 입력·시각에서 안내의 표시·지우기 시점을 대조해 원인을 판정하고, 다르면 고친다. **2026-12-24 코드 대조(실행 없음):** `… is present`(종류 3)는 `MessageGump`에서 10초 시한 메시지다. cpppj는 로그인 수신의 `playerNotice`를 기록·무효화만 하고(`CampaignClientServices.cpp` 337행 `Player UI k o v`), 웹·elecpj도 같다(`netstorm.js` 1672행). DN은 같은 훅을 `SetNativeParticipantStatus`로 화면 안내에 잇지만(2.381, 원본 `004d3090` 근거) 로그인 패킷은 종류 3을 지우는(0) 호출만 한다(`RawMissionClientPackets.cs` 251~253행). 그래서 DN이 종류 3을 켜는 다른 경로가 있는지와 8초 관측이 10초 시한 안이었는지를 두 참가자 실행에서 `Player UI`·안내 생성 기록으로 가려야 한다(DN-V4).
  - [ ] **DN-MP-03-02 접속 형태별 안내.** 완료 기준: 일반 접속·저장 재접속·즉시8·중앙섬 유/무의 안내를 실제 UI로 구별해 본다. **2.421: 일반 시작(State7/즉시8: Connected to server. Transferring → Starting Game)과 저장 재접속(Attempt to reconnect? → Reconnecting to Game Server)을 실제 화면으로 구별 확인. 남은 중앙섬 유/무는 메타 전투 방 옵션에서만 고를 수 있어 두 대 PC 필요(EL-9-88과 같음, UV-5).** [2.421](docs/dotnet-canon-2421-20261224.md)
- [x] **DN-MP-04 Source/수신·공유 Fort 모드·17/18.** 정적 결선(1.781·1.788·1.789)과 DN-MP-04a(2.047)는 완료다.
  - [x] **DN-MP-04b 인수/재접속 때의 보존.** 완료 기준: 실제 두 참가자에서 비인계 Fort 두끝 Source 반납·17/18 결과·공통 144BYTE 보존과 예외를 확인한다. **2026-12-24 실측(2.429 빌드, `elecpj/tools/smoke-lan-cross.mjs` `CROSS_TAKEOVER=1 CROSS_DN_TRACE=1`, DN 표준 출력 기록): elecpj 방장 강제 종료 → 재실행 인수에서 DN 참가자가 상태 15→16→17 "Reconnection accepted"→14로 복귀(`extracted/dn2430-takeover4`, ok), DN 방장 종료 → elecpj 인수 → DN 재실행 저장 재접속은 "Server down, reconnecting to new server" 뒤 14 복귀(`dn2430-takeover3`, ok, 이 경로는 17/18을 지나지 않음).** **2026-12-25 완료: 임시 관측 빌드의 실제 인수 실행에서 이전 Fort 연결 9·리스너의 반납과 모든 상태 확정의 144BYTE 보존을 직접 확인했다. 거절 18은 정상 진행에서 나오지 않는다(근거와 함께 [2.472](docs/dotnet-canon-2472-20261225.md)에 기록).**
- [x] **DN-CP1447-1 Root compact 지연 복제.** 수신 관찰기(`ClientRootLoginReply.ObserveCompatible`)는 1.800에서 반영했고 실제 로그인은 2.340부터 통과한다(고정 시각). 완료 기준: 실제 지연 FIFO 복제/배송·잘못된 길이 거부·넓은 송신 scratch 회귀. [1.800](docs/dotnet-canon-1800-20261205.md) · [CP 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md) **완료(2.436): cpppj `RootLoginReplyDelayTests` 4사례(완성 compact 보존·넓은 송신 scratch·잘못된 길이·실제 지연 FIFO 배송)를 DN 실제 본체로 이식해 4/4 통과.** [2.436](docs/dotnet-canon-2436-20261224.md)
- [x] **DN-MP-12 알려진 멀티 버그 대조(10차, cpppj 선행).** cpppj [CP-MPBUG-1~5](LEFT_JOBS.md#mp-bugs)(NB12·15·16·17·30·34)의 원인 판정이 끝난 항목부터 DN의 같은 경로를 확인한다. 완료 기준: 항목별 반영 또는 같은 결함 없음의 근거. [NB 현황](docs/exe/cpp-known-bugs-status-20261111.md) **2026-12-24 대조(DN↔elecpj 로컬 TCP 실측): NB12 대기실 채팅 입력 중 시작 → DN 전투 진입·정상 종료(`extracted/dn2435-nb12`, `CROSS_DN_TYPE_AT_START=1`), NB16·17 벌프 줍기/내려놓기 두 방향 일치(2.427·2.428), NB30 시작 전 방장 상실 뒤 Fort 보존(2.419), NB34 원격 HP 일치(2.418)는 같은 결함 없음. NB15는 elecpj 방장의 실제 Rain 생산으로 DN 쪽 원격 회전 없음을 재현했고, 원인(LAN 전투에 애시드 포획 장치 미설치 — 다리 붕괴 장치도 같이)을 고쳐 DN 원격 회전을 확인했다([2.435](docs/dotnet-canon-2435-20261224.md)). 여섯 증상 모두 근거가 있어 닫는다.**
- [x] **DN-MP-14 게임 포트가 이미 쓰일 때 전투 설치 종료(2.398 관찰). 판정 완료(2.409): cpppj도 `LocalTcpTransport::Listen`의 bind 실패를 잡지 않고 최상위에서 치명 로그·종료 1로 끝나 DN과 같은 처리라 의도된 동작으로 기록([2.409](docs/dotnet-canon-2409-20261224.md)).** 한 PC 시험에서 게임 포트를 다른 프로세스가 쓰고 있으면 전투 설치가 `LAN listen 실패`로 게임을 끝냈다([2.398](docs/dotnet-canon-2398-20261223.md) "확인하지 않은 것"). 병행 세션의 포트 충돌은 제품 결함으로 단정하지 않는다(LEFT_JOBS.md 2026-12-23 사용자 지시). 완료 기준: cpppj의 같은 상황 처리와 대조해 같으면 의도된 동작으로 기록하고, 다르면 cpppj처럼 처리하게 고친다.
- 완료: DN-MP-01·06·09(1.077·1.777·1.782), DN-MP-02 멀티 옵션 창(2.334)·11.01 LAN 대기실(2.396·2.397)·cpppj 호환(2.399)·elecpj 교차(WB E2952~E2983, 2.404에서 LAN 생산 요청 채널 9 연결), DN-MP-05 두 참가자 TCP(2.340~2.352, 한 PC 시험 옵션 2.384, 역할 교환과 인수 뒤 접속 H-1f3a3b3e3 2.352·2.393·2.398. 한 PC 두 번째 프로세스는 `gameServerPort`를 6799·6800이 아닌 값으로, 빈 도전 링에는 `passedDiags=1`이 필요하다, [사용법](docs/dotnet-server-usage.md)), DN-MP-07 복구 저장(2.264), <a id="dn-mp-08-03"></a>DN-MP-08 기존 ID 재시작·저장 복구(1.783·2.345·2.353, `Yes` 뒤 접속 2.398, SP·Residence 복구와 재접속 쪽 거주 구역 종료 수정 2.403), DN-MP-11 신전 상승(2.400, 안내 페이지·저장 요새가 있는 편집 지도·Descend 뒤는 미확인), DN-MP-13 로그인 안내 표시 여부(2.381·2.384), DN-CP1500-1 메타 정보창 좌우 태그와 재부착(2.374·2.393), DN-CP1447-2 메타 그림 삭제(2.265), <a id="dn-cp1456-meta-name"></a>DN-CP1456-1 메타 객체 기본 이름(1.899·1.907), <a id="dn-cp1448-territory"></a>DN-CP1448-1 Surrounded 중앙섬 reader(2.046), 하트비트·무응답 감시 `RawConnectionHealth`(2.349), DN-CP1512-1 메타맵 번개 부모 조회(2.375), DN-MP-10 일반 실행의 서버 검색(2.380: 따로 띄운 `R.exe lan`이 참가자 없이 약 15초 뒤 끝난 것이었고, 연결 활동 수신 시각을 게임 벽시각으로 고쳤다). 별도 PC 두 대는 [DN-V6](#verify-bundles), Outpost 전체 수명의 LAN 확인은 DN-V4에서 함께 본다.

**H — State7/정리/결과의 실제 호출자.** H-2(1.801)·H-3(1.873~1.876)와 H-1의 H-1a~e·H-1f1·f2·f4·H-1g·H-1f3b·c와 H-1f3a3b3e3(2.352·2.393·2.398)은 완료다(세부는 [2.353·CP1479 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261220-through-2353-cp1479) 0.1). 중간 상위 H-1f·H-1f3·H-1f3a·H-1f3a3·H-1f3a3c는 아래 둘이 닫히면 함께 닫힌다. 2.340~2.343의 실제 LAN에서 메타맵 진입·섬 이동·좌석 참가·참가자/전투 패킷 표시(`BuildMetaEventHooks`·`ClientHostGame.CampaignTransport`)가 종료 없이 돌았으므로 남은 것은 아래 판정이다.

- [x] **H-1 cleanup/UI/저장 장치와 옵션 부모 호출.** 아래 두 세부가 닫히면 체크한다. **(2.416·2.417로 두 세부 완료)**
  - [x] **H-1f3a2 수송을 거친 메타 패킷.** 완료 기준: 실제 수송 호출자를 거친 참가자·전투·항해 오류 패킷이 현재 표시·Rig 장치로 명시 실패 없이 처리된다. **2.416: 참가자 제거/재추가는 단독 서버·elecpj 교차 실측으로 확인(DN 목록·지도에서 빠졌다 다시 표시, 종료0).** 남음: 항해 오류(25h) 갈래 확인([2.416](docs/dotnet-canon-2416-20261224.md)). **완료(2.417): elecpj 방장의 추방 → 좌석 폭발(메타 Session 지면 충돌 본체 미설치로 종료하던 것을 수정) → DN 재착석에 25h "You have been kicked off!" 안내까지 실제 교차로 확인.** [2.417](docs/dotnet-canon-2417-20261224.md)
  - [x] **H-1f3a3c2 참가자 섬·구역 표식 선택.** 완료 기준: 실제 LAN 패킷으로 받은 참가자 이미지 위에서 `PickNativeMetaWorldObject`가 원본 후보 순서·픽셀 판정으로 고르고 메타 객체 메뉴가 열린다([1.820](docs/dotnet-canon-1820-20261207.md)). **완료(2.416): 객체 입력 `PlayerMenu`를 cpppj처럼 참가자 메뉴에 결선하고 메타 메뉴의 controlled 스택 반납·팝업 기록을 고쳐, 실제 elecpj 참가자 섬 오른쪽 클릭으로 "Player ElecPick" 메뉴가 열리고 ESC로 닫힘을 확인했다. 함께 찾은 항해 메뉴 ESC 종료(스택 잔류)도 고쳤다.** [2.416](docs/dotnet-canon-2416-20261224.md)

**이식 묶음 요약.** 단위별 문장·수치는 위 보관본과 단위 문서에 있다. 이 표는 코드로 옮긴 범위이며 배포판에서의 확인이나 R4·R5 체크를 뜻하지 않는다([확인 범위](#verify-scope)).

| 범위 | 옮긴 것(검색 단서) | 남은 일의 위치 |
| --- | --- | --- |
| 0.639~1.061 | AI 하위 행동 본체·월드·패킷/파일, 경로·화면·커서·카메라·시작/수명(WP·DI·SL), 사용자 데이터 루트 | 없음([SL-9-01](#sl9-mission-fort-login)은 2.472에서 닫음) |
| 1.062~1.251 | 월드 수집/정렬/Submit·미니맵·내용물 Form·생산 HUD·객체/효과 표시·장기 음향·State UI·타이틀/인트로 영상 | [R5](#r5-detail) 화면 일치 |
| 1.252~1.576 | Editor 파일/Fort·World/Session·Devastation·피해/빔/비행·커서/배치/입력·메타 표시 선행·아크 스파이어 0×0 | — |
| 1.577~1.908 | 메타 수신/수송·메타 World/State·LAN TCP/UDP·로그인 State7~18·메타 입력/메뉴·Guide·메뉴→미션→메뉴 왕복·Edit 왕복·길게 누르기(`HostLongPressPump`) | H-1·[DN-MP](#now) |
| 1.909~2.045 | R4 현행 대조, SL-9(`LoadLocalConnection`·`BuildMissionFortLoadHooks`), AI live 틱 배치·다리·수집·운반·사제(`HostSession.Ai*.cs`), Dais 실제 장치 | [R4](#r4-detail) |
| 2.046~2.152 | AI 세션 진입점·tick 부착, 상단 Game 메뉴·ESC·선택 단축키(F4·F5·F2·F7·F8·방향키 등)·지식/도움말·메뉴 명령, 미션 승패·튜토리얼 1~2, 요새 적재 DN-FORTPOP-1 | [DN-BRKEY-1·DN-ZIP-02](#user-reports-20261220) |
| 2.153~2.212 | 튜토리얼 목표 표시/수명·튜토리얼 3~6·월드 객체 메뉴·갈무리11 출력과 한국어 본문·시험 격리·생산 덱 최소2열·회수/이동 수신 | [DN-ZIP](#user-reports-20261220) |
| 2.213~2.224 | Edit 장부 이동(CP1472), 운반체 집기/투하·사제 기도·동맹·간헐천·Devastation 수신 결선, Dais 소리·기술, AcidZap, 아크 스파이어 정기 | — |
| 2.225~2.266 | 다이스·제단·룬·사제 604의 본체와 제품 결선(`RawDaisDeletion`·`RawAltarSacrifice`), 사제 포획 안내, 크랩(`RawCarrierSteal`·0x492), 커서 복구 저장, 메타 그림 삭제 | 청취만([R4-4](#r4-detail)) |
| 2.267~2.283 | Gun 서버 관문·발사·전투 장치(`RawCampaignArcherBindings`), AI 시작 규칙·시작 기술·데모 AI, 펜스 이웃·표식 교정, 배포 ZIP 확인 | R4-2c·2d |
| 2.284~2.296 | 최종 엔딩, 승리 뒤 메뉴 복귀 종료 결함, 31미션 진입 점검, 단일 미션 요청 배송(`HostSession.MissionRequests.cs`), Reset All, 대본 `GetTechnology`, AI 에너지 검사, 비행장 홈 통지, Test Battle | 없음(SL-9-01은 2.472에서 닫음) |
| 2.297~2.312 | **사람 플레이 경로 복구**: 생산 덱·다리 모양·커서 미리보기·사제 건설 완공·워크샾 지식/업그레이드·회수/기도/투하 메뉴·좌클릭 선택/이동·채집 수입·재충전·AI 포획/희생(DN-AI-ALLY-1), `--test-ally-ai`, 장시간 실행 종료 결함 | [R6-01~05](#r6-preports) |
| 2.313~2.327 | 메뉴 치명 종료 3건, 6개 언어, 화면 갱신·출력 프레임, 스커미시, 와이드·FSR·AA, 시나리오 편집, 치명 로그, 시작 로딩, Add Island·Save as·전체화면 커서 | [R7](#r7-detail)·[DN-OPTTR-1](#user-reports-20261220) |
| 2.328~2.339 | 미션 `[Init]`·`ViewSpot`, aiNoTemple 섬 소유, 표시 프레임 기준점, 창 밖 마우스, 튜토리얼 48조합, Multiplayer Options/Cancel, **메뉴 경로의 서버 객체 누락 수정(대포가 쏘지 않던 결함, 2.335)**, 마나 아이콘, 정기 분배 누락(마나 볼트·너겟·회오리·애시드 장벽·비 벌룬) | [R4-8](#r4-detail) |
| 2.340~2.353 | 로컬 서버 접속 → 메타맵 → 전투 방 → 전투 월드 → 건설·송금·이탈·인수, 하트비트, 서버 동봉, 재접속 안내 버튼(모두 고정 시각) | [DN-MP](#now) |
| 2.354~2.380 | 사용자 제보 수정(옵션·도움말 번역·다리/직전 키·T·Pause·사제 메뉴 위치·ESC·객체 팝업 바깥 클릭)과 배포 ZIP 실제 입력 대조, 5단계 난이도(`DifficultyRules`), 한일 일반 굵기, 전체 감사(`audit_dn_inventory.py`), DirectX 12·Vulkan 출력과 「그래픽 모드」(`Dx12ScreenPresenter`·`VulkanScreenPresenter`·`GraphicsApiOption`), 생산 비용 TYPE, CPP1500~1529 반영(메타 태그·번개 부모·Drop 지급 억제·복구 게시·BYTE HP·건설 실패 정리), LAN 연결 활동 수신 시각 | [0.14](#user-reports-20261220)·[4절](#cpp-recent-1546) |
| 2.381~2.404 | 로그인 안내 표시 여부, 17차 도구(`nsupscale`·EPX·MMPX·Real-ESRGAN 어댑터·비교 시트), 한 PC 두 참가자 `--test-peer-port`, 배포 ZIP 대조(다섯 언어 메뉴·다리/C/Tab/U 키·게임 중 키·마우스 여섯 결함), 자동 데모(`MainMenuDemoTimer`), 전투 방 메뉴(`NativeMetaPlayerMenu`·`NativeBattleTypeAliases`), 네트워크 전투 종료 판정(`HostSession.BattleCompletion.cs`), 소스 배포 스크립트, 11.01 LAN 대기실(`LanBattleLobby`·`LanBattleRoutes`·`ClientHostGame.LanLobby.cs`), cpppj 입장 확인 응답(`LanModAdmission`), 저장 전투 재접속, 신전 상승(`RawVortexAscend`), NetstormHQ 삭제(`RetiredSiteText`), 재접속 쪽 저장 게임 값 연결, LAN 생산 요청(채널 9)과 `--ui-follow`의 `#row:N` | [R11](#now)·[3.6](#dotnet-asset-upscaling)·[DN-ZIP](#user-reports-20261220) |

<a id="first-run"></a>

### 0.2 최초 실행 상태 — 완료(2.050)

Welcome→Welcome2→Tips 분기와 저장, `Saves/options.cfg` 쓰기, Struggle For Freedom의 최초 잠금/체크, 최초 Options 기본값을 빈 사용자 루트의 실제 Game에서 확인했다(1.041·2.050). 시작 잠금은 `Done*` 하나뿐이고 DN만의 추가 잠금은 없다(2.286). 실제 승리 뒤 `Done*` 저장은 2.284의 성공 대본으로 확인했고 자연 승리는 사용자 확인이다. [원본 관찰](docs/exe/original-first-run-20261116.md) · [cpppj 1314](docs/exe/cpp-first-run-1314-20261116.md) · [2.050](docs/dotnet-canon-2050-20261213.md)

<a id="korean-font-change"></a>

### 0.3 한국어 글꼴 — 출력·임무 화면 연결, 배포판 전체 화면 확인과 D8 남음

갈무리11 판독기(`EmbeddedBitmapFont`·`KoreanFontFamily`, 1.794), 8비트 출력(`FontStore.SetExtendedFace`·`BitmapFont`, 2.154), 외부 `fonts/` 배포(0.807), 한국어 임무 본문 배포와 화면(DN-KO-1a·1b, 2.189~2.190)을 이었다. 화면은 개발 빌드·고정 시각에서 ESC/Game·About·브리핑·튜토리얼 목표·SP를 본 것이며, 메뉴 전체의 번역 확인은 [DN-OPTTR-1·DN-ZIP-01](#user-reports-20261220)이다. 원본 1252 글자는 `.chfnt`, 확장 글자만 갈무리11로 그린다. [공통 기준](LEFT_JOBS.md#korean-font-change) · [cpppj 1322](docs/exe/cpp-korean-galmuri-1322-20261117.md)

- [x] **WB E1288 점검에서 얻은 적용 조건의 나머지([2.465](docs/dotnet-canon-2465-20261225.md)).** Tutorial3 D1의 그림 세 개가 실제 창에서 한 줄에 놓이고 cpppj와 같다. 확인한 것: SP 표시가 영어와 같음·Tutorial1 목표 한 줄·`가`/`에` 잉크·슬롯 1·6 윗줄(2.154·2.190). 완료 기준: Tutorial3 D1의 제네레이터 그림 세 개가 메뉴 경로 실제 화면에서 한 줄에 놓인다([DN-V3](#verify-bundles)). 큰 슬롯 배율과 고해상도 글자 층은 cpppj D8 결정을 따른다. 굵기는 2026-12-20 사용자 요청으로 한국어·일본어 모두 일반으로 바꿨다([DN-FONT-1](#next-user-requests-20261220), 2.357). [근거](docs/webpj-korean-glyph-grid-20261123.md)

<a id="exe-icon"></a>

### 0.4 실행 파일 아이콘 — 완료, 탐색기 사람 확인 남음

공통 [assets/Netstorm.ico](assets/Netstorm.ico)를 EXE·ZIP에 적용하고 원본 32×32·16×16과 바이트 일치를 두 번 확인했다(0.807·2.327). 창·작업 표시줄 아이콘은 `WindowsWindowIcon.cs`(2.050)다. [공통 기준](LEFT_JOBS.md#exe-icon)

<a id="dotnet-stage-board"></a><a id="stage-criteria"></a>

<a id="tutorial-objective-port"></a>

### 0.5 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내(배포판·전체화면·후반 확인 남음)

DN-TUT-1 문구표(1.791)·DN-TUT-2 표시(2.153~2.159)·DN-TUT-3 진행·수명·크기 변경(2.191~2.193)·DN-TUT-4a 튜토리얼 1~6×영어·한국어×4해상도 48조합(2.332)·DN-TUT-4c 배포 자산(2.281)까지 했다. 48조합은 개발 빌드에서 `MissionBegin` 명령으로 시작해 자동화로 F4·F8을 보낸 것이고, 배포 자산은 ZIP의 파일 목록만 봤다. 코드는 `TutorialObjectiveCatalog`·`TutorialObjectiveGates`·`TutorialObjectiveGump`다. [적용 계약](docs/tutorial-objectives-porting-20261127.md)

- [ ] **DN-TUT-4 검증·배포.** 아래 둘이 닫히면 체크한다.
  - [x] **DN-TUT-4-01 배포 ZIP·일반 실행 확인([DN-ZIP-04](#user-reports-20261220)).** 완료 기준: ZIP 실행본에서 메뉴로 튜토리얼 1~6에 들어가 영어·한국어 안내와 실제 F4·F8이 맞게 동작한다. 나머지 네 언어는 안내 문구가 영어로 남지 않는지 본다. **완료(2.437): 새 배포 ZIP 실행본(일반 실행·내부 자동 입력)에서 메뉴로 튜토리얼 1~6에 들어가 영어·한국어 안내·목표 줄과 F4·F8 동작 확인, 나머지 네 언어는 튜토리얼 1 안내가 번역됨.** [2.437](docs/dotnet-canon-2437-20261224.md)
  - [ ] **DN-TUT-4b 전체화면·후반 완주(사용자, [DN-V5](#verify-bundles)).** 완료 기준: 실제 전체화면에서 같은 표시를 확인하고, 튜토리얼 후반 포획/희생·특정 적 공격·승리와 승리 뒤 다음 미션 전환의 사용자 확인 기록을 남긴다.

<a id="edit-first-load"></a>

### 0.6 사용자 추가 요구 — 최초 Edit 목록 로딩창(완료)

DN-EDLOAD-1 로딩창 본체(1.651~1.653)와 DN-EDLOAD-2 첫 Edit 이관 중 표시(1.792~1.796, 빈 사용자 홈에서 433파일 이관·재실행 무표시)를 마쳤다. [CP1440 계약](docs/exe/cpp-edit-loading-1440-20261202.md) · [1.796](docs/dotnet-canon-1796-20261205.md)

<a id="arc-spire-zero-footprint"></a>

### 0.7 공통 결함 수정 — 아크 스파이어 빔의 0×0 Dude 중심(완료)

DN-ARC0-1 이웃 발자국 하한 0(1.565)·DN-ARC0-2 대응표와 빔 중심(1.576)·DN-ARC0-3 실제 세션 회귀(2.223, Vicious 세 조합 각 150초)를 마쳤다. 실제 화면은 사용자 확인 범위다. [근거](docs/arc-spire-zero-footprint-20261202.md) · [2.223](docs/dotnet-canon-2223-20261217.md)

<a id="long-press-right-click"></a>

### 0.8 사용자 추가 요구 — 길게 눌러 오른쪽 클릭(조각 회전 남음)

DN-LPRC-1 설정·Options(1.898), DN-LPRC-2 입력 변환·UI 대상(1.895~1.897), DN-LPRC-3a 월드·편집 조회(2.166)·3b 메타 조회(2.049), 3c의 월드·편집 몫(2.167)은 옮겼다. DN-LPRC-1·2의 근거는 단위·통합 시험이고 실제 창은 월드 대상 한 번(2.166)뿐이라 배포판 확인은 [DN-ZIP-02](#user-reports-20261220)에 둔다. 판정기는 `LongPressRightClick.cs`, 펌프는 `HostLongPressPump`(`ClientHostGame.LongPress.cs`)다. 터치 실물은 사용자 확인이다. [공통 계약](docs/long-press-right-click-20261206.md)

- [x] **DN-LPRC-3 월드·메타 대상.** [2.467](docs/dotnet-canon-2467-20261225.md)에서 닫았다.
  - [x] **DN-LPRC-3c 메타맵 결과 확인.** 연결되지 않았던 메타맵 판정을 잇고, 채팅 줄 때문에 막히던 LAN 전투도 고쳤다. 바다·섬·링·사제에서 오른쪽 클릭과 결과가 같다. [2.467](docs/dotnet-canon-2467-20261225.md)
- [ ] **DN-LPRC-4 조각 회전 대체(D11 보류 — 사용자 결정 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)과 같다.

<a id="user-reports-20261210"></a>

### 0.9 사용자 제보 — 전체 보내기·AI 에너지(완료)·MOD SP 사본(모딩과 함께)

DN-SENDALL-1 전체 보내기(2.292, 사람 상대 송금은 2.351에서 All까지 확인)·DN-AIPOW-1a·1b AI 배치 에너지 검사(1.962~1.966·2.293)·DN-AIPOW-2 AI 수송 유닛의 본섬 배치 검사(2.293, 원본에 없는 승인된 차이)는 완료다(에너지 검사의 근거는 창 없는 실제 세션 시험이다). [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)

- [x] **DN-MODSP-1 MOD 공개 SP 사본 정규화([2.455](docs/dotnet-canon-2455-20261225.md) 완료, CP1462 후속, [MOD-4a](#dotnet-modding)와 함께).** 실제 float 지갑은 유지하고 공개 `stormPower`만 [공통 7절](docs/user-reports-sendall-ai-energy-20261210.md#mod-sp-copy)의 유한 값 제한/절삭을 적용한다. 완료 기준: 음수→0·소수 절삭·UINT32_MAX 상한·비유한 명시 오류, 조회 전후 실제 SP/게임 난수 불변. [CP1462](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md)

<a id="dn-deck-columns"></a>

### 0.10 공통 사용자 결정 — 생산 덱 최소2열(장기 플레이 확인만 남음)

실제 표시 유닛 항목이 24개를 넘으면 최소2열로 한다(원본과의 승인된 차이). DN-DECKCOL-1a 원본 fixture 196행·1b 정책(`InventoryGump.AttachGrid`·`InventoryGridNode.MinimumTwoColumns`·유닛 `TeleportGrid`, 2.196·2.199)은 완료다. [공통 규칙](docs/production-deck-columns-20261212.md)

- [x] **DN-DECKCOL-1 최소2열 개선.** 1a~1c 완료.
  - [x] **DN-DECKCOL-1c 24개를 넘는 미션 덱([2.465](docs/dotnet-canon-2465-20261225.md)).** 편집 화면 2열 덱이 cpppj와 0픽셀이고 미션 덱은 같은 부품과 규칙을 쓴다. 게임 중 해상도 변경은 두 판본 모두 그 자리에서 재배치하지 않는다. 24개를 넘는 미션 덱을 실제로 만들어 본 것은 아니다. 편집 화면의 2열·두 열 취득·반납·3개 해상도 배치는 2.333에서 확인했고 cpppj와 같다. 완료 기준: 24개를 넘는 미션 생산 덱이 2열이고 그 상태의 크기 변경 재배치가 맞다(장기 플레이 또는 사용자). [2.333](docs/dotnet-canon-2333-20261220.md)

<a id="dn-deck-visual"></a>

### 0.11 사용자 제보 — 미션 왼쪽 덱 도킹(LAN 화면 대조만 남음)

DN-DECK-VISUAL-1 최초 도킹(`045e96249`)·2a 다음 미션 전환과 크기 변경(2.194·2.291)·3 창 제목(2.194)은 완료다.

- [x] **DN-DECK-VISUAL-2 다른 진입·전환의 덱 도킹.** 2b가 닫히면 체크한다. [2.466](docs/dotnet-canon-2466-20261225.md)에서 닫았다.
  - [x] **DN-DECK-VISUAL-2b LAN 전투 World.** 800×600의 같은 LAN 전투에서 SP 칸·덱·구분선 영역이 cpppj와 0픽셀 차이다. [2.466](docs/dotnet-canon-2466-20261225.md)

<a id="final-campaign-ending"></a>

### 0.12 최종 미션 승리 후 엔딩(자연 완주 확인 남음)

**사용자 결정(2026-12-18):** 원본 10.78과 달라도 최종 승리 메시지 확인 → 전체 화면 엔딩 → 메인 메뉴로 간다. DN-END-01·02는 2.284에서 개발 빌드로 확인했다(동맹을 바꾼 성공 대본, 영어/한국어×세 화면비 6/6, 기대 화면 불일치 0픽셀, `Donefinalconfrontation` 저장·재실행). [공통 결정](docs/final-campaign-ending-1473-20261218.md) · [2.284](docs/dotnet-canon-2284-20261219.md)

- [ ] **DN-END-03 자연 완주·엔딩 확인(사용자, [DN-V5](#verify-bundles)).** 완료 기준: 실제 최종 승리 뒤 같은 순서로 엔딩과 메뉴 이동·완료 저장을 확인한다.

<a id="multiplayer-cancel-return"></a>

### 0.13 멀티플레이어 선택 화면 취소 시 메인 메뉴 복귀(개발 빌드 확인)

DN-MPCANCEL-01·02를 2.334에서 마쳤다(영어·한국어 3회 왕복 뒤 Campaign·Options 입력과 1-1 시작 확인). 2.313의 임시 안내 창은 없앴다. [공통 요구](LEFT_JOBS.md#multiplayer-cancel-return) · [2.334](docs/dotnet-canon-2334-20261220.md)

<a id="user-reports-20261220"></a>

### 0.14 사용자 제보 — 배포판 옵션 메뉴 번역 누락·다리 건설 단축키 (2026-12-20)

**사용자 원문.** "dotnetpj 쪽은 더 자세히 봐야 해. dotnetpj 으로 배포판 생성해 테스트 시 메인 메뉴에서 옵션을 선택하면 뜨는 옵션 메뉴도 번역이 안된 사항도 존재하고, 게임 진입 시 다리 건설 단축키도 동작하지 않고 있어." 두 결함과 같은 종류의 차이([조사](docs/dotnet-user-report-20261220.md))는 2.354에서 코드를 고쳤고, 새 배포 ZIP·실제 시계·실제 OS 입력으로 cpppj 1546과 나란히 확인한 범위([2.370](docs/dotnet-canon-2370-20261222.md)·[2.377](docs/dotnet-canon-2377-20261222.md))만 닫았다. 남은 몫은 결정 대기인 DN-BRKEY-1-03과 아래 DN-ZIP([자율 진행 순서](#autonomous-order) 4번)이다. [2.354](docs/dotnet-canon-2354-20261222.md)

- [x] **DN-OPTTR-1 메인 메뉴 Options와 하위 메뉴의 번역 누락(6개 언어)(2.370·2.387).** 원인은 `HostPopupMenu`의 행 대부분이 영어 글자를 그대로 넣은 것이다(번역표에는 값이 있었다). 메인 메뉴 옵션·도움말 팝업과 Edit 목록의 이전/다음 행(2.370, 실제 OS 입력), 하위 메뉴·게임 중 옵션의 안티앨리어싱 행·워크샾/썬 디스크 발사기/다리 우클릭 메뉴(2.387, 내부 `--ui-script`)가 다섯 언어 배포 ZIP에서 cpppj 1546과 같다. 번역표에 없던 해상도 11행은 공통 `assets/lang`에 더했다. [DN-LANG-2](#dotnet-language-expansion)는 DN-ZIP-01과 함께 닫는다. [2.370](docs/dotnet-canon-2370-20261222.md) · [2.387](docs/dotnet-canon-2387-20261223.md)
- [x] **DN-BRKEY-1 미션 안 다리 건설 단축키 불능.** 원인: 키를 명령으로 바꾸는 `ProductionShortcuts.Queue`가 LAN 대기 지도 입력에서만 불리고 미션·전투 입력(`HostMenuInput.Dispatch`)에는 없었다(2.354에서 연결). 완료 기준: 배포 ZIP 일반 실행·실제 키 입력으로 튜토리얼·캠페인·스커미시·전투에서 원본·cpppj와 같은 다리 건설 단축키가 조각을 집고(회전·취소 포함) 섬 가장자리에 놓이며, 영어·한국어 입력 상태에서 같고 회귀 시험이 있다.
  - [x] **DN-BRKEY-1-01 다리·직전 항목 키(2.354 수정, 2.377·2.388 확인).** 1-1·스커미시의 Q·W·A·S·Z·X·E·D가 배포 ZIP 실제 입력에서 cpppj와 같고, LAN 전투 참가자 창에서도 같은 칸을 집으며 Esc 취소와 섬 가장자리 배치가 된다. [2.388](docs/dotnet-canon-2388-20261223.md)
  - [x] **DN-BRKEY-1-02 다른 키(2.354 수정, 2.377·2.388 확인).** T·Pause·C의 회전 방향·Tab이 cpppj와 같다. U는 회수 뒤에는 두 빌드 모두 움직이지 않고, DN 전투에서 객체를 잃은 뒤에는 그 지역으로 옮겨진다(cpppj의 전투 상황은 코드 확인). [2.388](docs/dotnet-canon-2388-20261223.md)
  - [x] **DN-BRKEY-1-03 한글 입력 상태(2.451 완료).** 글자 입력칸이 보일 때만 창에 IME를 붙인다(cpppj와 의도적으로 다름). 한글 상태로 채팅을 닫은 뒤와 창을 떠났다 돌아온 뒤 Q를 실제 입력으로 확인했다. IME로 친 한글·일본어가 입력칸에 들어가지 않던 결함도 함께 고쳤다. [2.451](docs/dotnet-canon-2451-20261225.md)
- 완료: DN-OBJPOS-1 사제 우클릭 메뉴 위치(`Project` 정수 좌표 계약, 2.354·2.377), DN-ESC-1 메인 메뉴 창·Multiplayer Options·미션의 ESC(2.370, 2.354~2.369의 미션 ESC 회귀 수정 포함), DN-POPUP-1 객체 팝업 바깥 클릭·상단 메뉴 중 객체 메뉴(2.377). 모두 새 배포 ZIP·실제 입력으로 cpppj와 같다. [2.370](docs/dotnet-canon-2370-20261222.md) · [2.377](docs/dotnet-canon-2377-20261222.md)

**같은 종류의 결함을 찾기 위한 배포 ZIP 확인.** 두 결함은 개발 빌드·자동화 입력·고정 시각 확인에서 드러나지 않았다([확인 범위](#verify-scope)). [DN-V7](#verify-bundles) 절차로 아래를 확인하고 찾은 결함은 이 절에 등록한다.

- [ ] **DN-ZIP 배포 ZIP 확인.** 아래 여섯 항목이 닫히면 체크한다.
  - [x] **DN-ZIP-01 글자(6·13차). 완료(2.446): 여섯 언어 Campaign·Skirmish·Credits·브리핑 마감 점검까지 끝났다([2.446](docs/dotnet-canon-2446-20261224.md)).** 완료 기준: 여섯 언어에서 메인 메뉴·Campaign·Skirmish·Edit·Multiplayer Options·Help·Credits·브리핑·게임 중 상단 메뉴·확인 창을 열어 번역되지 않은 글, 깨진 글자, 잘린 글을 목록으로 만든다(옵션 메뉴는 DN-OPTTR-1). 진행: 메인 메뉴·옵션/도움말 팝업·해상도 하위 메뉴(5개 언어)와 Edit 목록(한·일)은 2.370, 1-1 사제·신전 메뉴(한국어)는 2.377, 다섯 언어의 하위 메뉴·게임 중 옵션·워크샾 메뉴는 2.387(내부 자동 입력)에서 cpppj와 같았다. 2026-12-24 2.440: 한국어 메타 화면의 `Players in Zone 1`이 `?? 1? ????`이던 결함을 고쳤다(NSInfo 번역 글꼴 바이트, [2.440](docs/dotnet-canon-2440-20261224.md)). 2026-12-24 배포 ZIP: 일본어·프랑스어·스페인어 시작 팁 0번에 새 주소 표시(독일어는 화면 전환 중 캡처), 네 언어 help·tell 전체의 NetstormHQ 제거·새 주소·마지막 팁 명령은 `RetiredSiteTextTests`가 고정. 이 확인에서 독·불·서 팁 단추·마지막 팁의 "Tips"→사례금 오역을 찾아 공통 자산에서 고쳤다([LEFT_JOBS.md 2.2a](LEFT_JOBS.md)). 2026-12-24 2.440 뒤 개발 빌드: 마지막 팁(tip39) 창을 일본어·독일어·프랑스어·스페인어로 확인(고친 "Tips" 번역 `Plus de conseils`·`No más consejos`·`Keine Tipps mehr`가 단추와 본문에 나옴, `--set tipNumber=39;tellTips=1`). 진단 경고 창(`WarnFailedDiags`)은 `passedDiags=0`으로 단독 Node 서버 메타에 직접 접속해 링 좌석(800×600 기준 295,102)을 눌러 독일어·일본어·프랑스어·스페인어·한국어로 확인했다(사라진 사이트 링크는 글만 남음, scratchpad `mpip/d1`·`d-*`). E2961 메타 문구는 2.445에서 DN 한국어 메타 화면으로 확인했고 전투 옵션 메뉴 제목·제외 유닛 이름의 `??`를 고쳤다([2.445](docs/dotnet-canon-2445-20261224.md)). DN-ZIP-01-DE는 2.441 완료. 마감 점검은 2.446.
    - [x] <a id="dn-zip-01-de"></a>**DN-ZIP-01-DE 독일어 LAN 선택 창 머리글 깨짐(2026-12-24 발견). 완료(2.441): cpppj는 같은 독일어에서 정상이며 이 창을 폭 440으로 연다. DN은 폭 0(자동)이었다. LAN 창을 폭 440으로 열어 고쳤다. [2.441](docs/dotnet-canon-2441-20261224.md)** 독일어에서 Multiplayer Options → Connect의 `Local TCP/IP Battle` 창 머리글 `Lokales TCP/IP-Gefecht`가 `Lol`/`TC` 두 줄, `Server: 127.0.0.1`이 `Ser`/`127.`로 잘린다(재현 2회). 영어·프랑스어·스페인어·한국어는 정상이고, 영어와 같은 글자인 `Server`도 독일어에서만 깨지므로 문자열이 아니라 언어 번호 3(독일어)에 따른 배치 차이로 보인다. 배제: 가장 긴 메뉴 행을 빌드 사본에서 `Server verbinden`으로 줄여도 같다(사본은 되돌림). 같은 독일어의 팁 창(`Wussten Sie schon?`)은 정상. 다음: cpppj 1561의 독일어 같은 창과 대조, DN HTML 본문 배치(`ShowLanLobbyWindow`→Tell 공장)의 언어 의존 경로 추적. 근거 scratchpad `mpip/c-german*`.
  - [x] **DN-ZIP-02 키·마우스(R6).** 2.389에서 완료했다. [결과표](docs/dotnet-canon-2389-20261223.md). 채팅 전송·미니맵 클릭·F12의 게임 종료, Shift+숫자 화면 저장, 메뉴 중 선택 키, Alt+Enter를 고쳤다. 남은 차이인 전체화면 배율(DN 정수 1배, cpppj 화면비 맞춤)은 [D8](LEFT_JOBS.md#decisions) 결정에서 함께 정한다.
  - [ ] **DN-ZIP-03 미션 조작. (2026-12-24 사용자 지시로 연기: 1-1 플레이는 사용자가 직접 확인)** 완료 기준: 1-1을 일반 실행해 사제 건설·워크샾 연구·생산·다리·유닛 선택/이동·채집·회수를 실제 입력으로 한 번씩 하고 멈춤·무반응·오류 로그가 없는지 적는다([R6-02](#r6-preports)와 함께).
  - [x] **DN-ZIP-04 튜토리얼.** 완료 기준: [DN-TUT-4-01](#tutorial-objective-port)과 같다. **완료(2.437, DN-TUT-4-01과 같은 실행).**
  - [x] **DN-ZIP-05 화면 흐름.** 완료 기준: 데모·스커미시 시작/취소·Edit 새 맵/저장/Test Battle·Restart/Leave·멀티플레이 취소 복귀를 일반 실행으로 한 번씩 왕복한다. **완료(2.438): 새 ZIP 실행본에서 데모 선택·재생, 스커미시 취소·시작, 1-1 Restart/Leave→메인 메뉴, Edit 새 맵·Save as·Test Battle·Return to Editing·Leave Edit Mode→메인 메뉴, 멀티플레이 이름 창 취소 복귀를 왕복(종료 0·치명 없음).** [2.438](docs/dotnet-canon-2438-20261224.md)
  - [x] **DN-ZIP-06 설정·저장.** 완료 기준: 언어·해상도·FSR·안티앨리어싱·출력 프레임·음량·난이도·길게 누르기를 바꾸고 재실행해 유지되는지, Reset All 뒤 최초 상태인지, 모든 파일이 `%USERPROFILE%\Saved Games\Netstorm\` 아래에만 생기는지 확인한다. 난이도는 실제 미션에서 적 AI의 건설 간격 차이까지 본다. 진행: 그래픽 모드 전환·설정 초기화(2.369), 해상도 19종(2.363·2.369), 난이도 표시·저장·초기화(2.371). **완료(2.438): 새 ZIP 실행본에서 언어·안티앨리어싱·길게 누르기(켜기/시간)·출력 프레임·음량 변경의 재실행 유지, Reset All 뒤 최초 상태, 설치 폴더 새 파일 없음·사용자 루트에만 생성, 1-1 난이도별 적 AI 증가 속도(쉬움 +33·보통 +66·어려움 +76/4,000프레임) 확인.** [2.438](docs/dotnet-canon-2438-20261224.md)

<a id="next-user-requests-20261220"></a>

### 0.15 2026-12-20 추가 요청 — 난이도·일반 굵기·전체 재점검·그래픽 API·생산 비용(완료, AI 생산 자금 조사 보류)

2026-12-20~22 요청 다섯 가지는 2.355~2.371에서 끝났다(경과와 완료 기준 원문은 [2.380·CP1546 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261222-through-2380-cp1546) 0.15). 난이도·생산 비용은 네 판본 공통, 글꼴 굵기는 cpppj·dotnetpj 공통, 재점검·그래픽 API는 dotnetpj 전용이다. 남은 사람 확인(실제 결과로의 난이도 해금 저장·난이도별 건설 속도의 눈 비교·다른 GPU/OS)은 [DN-V5·V6](#verify-bundles)에 있다.

**1. 난이도(DN-DIFF).** [공통 수치·해금 조건](LEFT_JOBS.md#difficulty-system-change)(2026-12-21 `a5ddcd7b7` 포함)·[CPP1493 계약](docs/difficulty-contract-20261221.md). 기존 `difficulty` 1/2/3을 보존하고 아주 쉬움/아주 어려움은 4/5, 해금 키는 `difficultyVeryEasyUnlocked`·`difficultyVeryHardUnlocked`다.

- [x] **DN-DIFF-1 수치·UI·제품 연결(2.356·2.371).** Options·스커미시 AI별 선택, 실제 `StartMission`의 다섯 난이도로 적 AI brain·간헐천 적용을 확인(개발 빌드 시험). [2.356](docs/dotnet-canon-2356-20261222.md) · [2.371](docs/dotnet-canon-2371-20261222.md) **2.473에서 바로잡음:** 메뉴로 시작한 미션에서는 간헐천 자원량이 난이도와 상관없이 3,000이었다. 그때 시험이 개발용 진입만 봐서 놓쳤다. [2.473](docs/dotnet-canon-2473-20261225.md).
- [x] **DN-DIFF-2 해금·호환·배포 확인(2.371).** 배포 ZIP·실제 시계·실제 클릭으로 잠금 3행/해금 5행·재실행 유지·설정 초기화. [2.371](docs/dotnet-canon-2371-20261222.md)

**2. 한국어·일본어 일반 굵기(DN-FONT).** [공통 요구](LEFT_JOBS.md#font-weight-normal) · [CPP1495 근거](docs/exe/cpp-cjk-regular-latin-1495-20261221.md)

- [x] **DN-FONT-1 일반 굵기 적용·확인(2.357).** 별도 `!1101-regular-` 캐시·weight 400, 배포 ZIP의 한일 창/전체화면(실제 시계·자동화 입력)과 영어 픽셀 차이 0. 일본어 글꼴 종류(DN-LANG-3)·D8은 별도다. [2.357](docs/dotnet-canon-2357-20261222.md)

**3. 소스·기능 전면 재점검(DN-AUDIT).** 도구는 `dotnetpj/tools/audit_dn_inventory.py`·`classify_dn_*.py`다.

- [x] **DN-AUDIT-1~3과 후속 DN-AUDIT-3-01~03(2.358~2.360·2.364).** 전체 소스·대응 관계 인벤토리, 22개 영역 기능 대조, 결과 반영·후속 분할, 대응표 25행·DN-PMAP-2, `미연결(Rn)` 247줄 분류(즉시 치명 결함 0), NotSupported 56줄 검토(비의도적 미지원 0). [2.358](docs/dotnet-audit-2358-20261222.md) · [2.359](docs/dotnet-audit-2359-20261222.md) · [2.360](docs/dotnet-audit-2360-20261222.md) · [2.364](docs/dotnet-canon-2364-20261222.md)

<a id="dotnet-graphics-api"></a>

**4. 그래픽 API(DN-GFX, dotnetpj 전용).** AGENTS `8737b7835`·`fd46f9e00`에 따라 Vulkan을 우선하고 DirectX 12도 지원한다. 2026-12-22 사용자 요청으로 메인 메뉴 Options에 「그래픽 모드」(Vulkan/DirectX 12)를 두었다. `options.cfg`의 `graphicsApi`(기본 Vulkan)에 저장하고 바꾸면 다시 실행하며, 초기화에 실패하면 Vulkan → DirectX 12 → OpenGL 순서로 복구하고 안내한다. [현행 계획](docs/dotnet-graphics-plan-20261222.md)(2.361의 DX12 우선 선정을 대체) · [출력 경계 설계](docs/dotnet-gfx4-output-boundary-20261222.md)

- [x] **DN-GFX-1~7(2.361~2.368).** 현행 경로 조사(2.361, 변경 전 요구), DirectX 12 출력 전환과 회귀·배포(2.362·2.363), 공통 출력 경계·지원 조사(2.366), Vulkan 우선 구현·DirectX 12 통합·메인 메뉴 옵션/저장/재시작/복구(2.368). [2.361](docs/dotnet-gfx-2361-20261222.md) · [2.362](docs/dotnet-canon-2362-20261222.md) · [2.363](docs/dotnet-canon-2363-20261222.md) · [2.366](docs/dotnet-canon-2366-20261222.md) · [2.368](docs/dotnet-canon-2368-20261222.md) · [2.367 진행 기록](docs/dotnet-gfx-2367-wip-20261222.md)
- [x] **DN-GFX-8 양 API 회귀·배포(2.369).** 배포 ZIP·실제 시계·실제 클릭으로 API 전환·설정 초기화·해상도 19종, 배포 `Netstorm.exe`를 `WinExe`로 바꿔 콘솔 창 제거. 미확인([DN-V6](#verify-bundles)): ARM64·다른 GPU·`vulkan-1.dll`이 없는 PC(강제 실패로만 확인)·실행 중 장치 손실·다른 모니터/DPI. [2.369](docs/dotnet-canon-2369-20261222.md)

**5. 생산 비용(DN-COST).** [네 판본 공통 요구](LEFT_JOBS.md#unit-production-cost-change)·[공통 계약](docs/unit-production-cost-contract-20261221.md): Sun disc Thrower **300 → 200 SP**, Stone Tower **400 → 300 SP**. 원천은 공통 `assets/game-data/d/sunArcher.type`·`sunBlocker.type`의 cost다([CPP1525](docs/testing/cpp-unit-cost-resources-1525-20261221.md)).

- [x] **DN-COST-1 비용 적용·검증(2.355·2.365).** 개발 빌드와 배포 ZIP의 경계 6경우(자동화 입력·고정 시각·시험 전용 `--test-start-sp`)와 다른 TYPE 비용 보존. AI 비용 실증은 DN-AIPROD-1과 함께 보류다. [2.355](docs/dotnet-canon-2355-20261222.md) · [2.365](docs/dotnet-canon-2365-20261222.md)

<a id="ai-production-funds"></a>

**6. 적 AI 생산 자금 조사(DN-AIPROD, 2026-12-21 사용자 요청).** [네 판본 공통 요구](LEFT_JOBS.md#ai-production-funds)에 따라 스톰파워 부족 상태에서 적 AI가 유닛을 생산할 수 있는 경로를 조사하고 발견하면 차단한다. **2026-12-24 사용자 지시("AI도 스톰파워가 부족하면 생산하지 못하게 막는다, 네 판본 모두")로 보류를 해제했다.** 대상은 모든 AI(테스트 아군·동맹 포함)의 배치와 시설 업그레이드다. 근거는 cpppj 1-5의 업그레이드 완료 때 지갑 −1300([발생 내역](docs/exe/cpp-ai-negative-sp-evidence-1573-20261224.md): 관문이 비용 아닌 고정 1199, 완료 통지의 잔액 확인 없는 재청구)이다. **2.450에서 고쳤다.** 기존 AI 건물 배치 에너지 검사와는 별도다.

- [x] **DN-AIPROD-1 조사·수정·검증(2.450 완료, cpppj는 아직 차단 미구현).** 적 AI의 비용 조회·생산 요청·실제 차감과 대기 중 잔액 변경 및 소유자별 자금을 CPP와 대조한다. 부족 시 생산/차감 금지, 충분할 때 정상 생산과 정확한 차감의 경계를 확인하고 실제 제품 경로·허용된 게임 생산 검증 및 새 배포판 확인을 기록한다. 문제가 없으면 조사 근거와 검증을 남긴다. 아래 둘이 닫히면 체크한다.
  - [x] **DN-AIPROD-1-01 생산 경로·자금 조사(2.450).** 배치 직전 재확인 없음·고정 1199 관문·완료 재청구·세션 보상의 AI 지갑 미연결·로컬 AI의 SP 맞춤 이중 차감을 찾았다. [2.450](docs/dotnet-canon-2450-20261225.md) 적 AI의 생산 결정·비용 조회·생산 요청·실제 차감과 대기 중 잔액 변경·소유자별 자금을 CPP와 대조한다. webpj·elecpj가 같은 조사에서 찾은 최종 배치 진입점의 비용 관문 부재([E2844](docs/webpj-elecpj-ai-funds-audit-2844-20261221.md)·[E2845](docs/webpj-elecpj-ai-budget-2845-20261221.md))와 워크샾 업그레이드 완료의 중복 청구([E2849](docs/webpj-elecpj-ai-upgrade-2849-20261221.md))의 DN 대응 경로를 먼저 본다. 완료 기준: 재현 여부와 근거 기록.
  - [x] **DN-AIPROD-1-02 차단·검증(2.450).** 비용 −1/0/+1 경계와 창 없는 1-5 16,000·1-3 6,000프레임(아군 AI)에서 모든 AI 지갑 최저 0. 새 배포본 확인은 다음 ZIP에서 함께 한다. 완료 기준: 문제가 있으면 부족/정확히 일치/충분의 생산·차감 경계 검사와 실제 제품 경로·새 배포판 확인을, 없으면 조사 근거와 검증을 남긴다.

<a id="mp-server-ip"></a>
### 0.16 AGENTS 3차 변경 — 멀티플레이어 서버 IP 주소·포트 입력(2026-12-24 AGENTS `3ab4e9c36`·`6d57c7d72`, cpppj 뒤)

AGENTS cpppj 3차가 "로컬 네트워크가 아닌 멀티플레이어 서버 접속 시에도 IP 주소(포트 포함)를 입력받는다"로 바뀌었고, 이어 `6d57c7d72`에서 dotnetpj의 후순위 요구가 "cpppj의 4~15차"에서 **"3~15차"**로 넓어져 이 3차 요구가 DN에도 적용된다. 공통 등록·현재 상태는 [LEFT_JOBS.md 0.23](LEFT_JOBS.md#mp-server-ip). DN도 메타 서버를 UDP 브로드캐스트 검색으로만 찾으며(로컬 TCP 대기실의 `lanServerAddress` 옵션은 별도 경로) 주소 입력 창이 없다.

- [x] **DN-MPIP-1 cpppj 방식 반영. 완료(2.439):** LAN 선택 창(세로 `$Menu` 여섯 줄)에 `Connect to Multiplayer Server`(IPv4[:포트], 포트 생략 시 `rootServerBasePort`, `options.cfg` `multiplayerServerAddress`)·`Find Multiplayer Server`(기존 UDP 검색)를 cpppj CP1561과 같게 넣었다. 실행: elecpj 단독 Node 서버·cpppj `R.exe` 직접 접속 메타 진입, UDP 검색 회귀 없음, 거부·15초 무응답 → 메인 메뉴 실패 안내, 잘못된 포트 안내 뒤 입력 유지, 저장·재시작, cpppj가 쓴 `options.cfg` 읽기. 같이 고친 결함: 한국어·일본어에서 Multiplayer 이름·LAN 주소·직접 주소 입력창의 제목/OK/Cancel이 `????`(번역문을 글꼴 바이트로 안 바꿈). 남음: 실물 WAN·원격 P2P 전투(환경), DN이 쓴 `options.cfg`를 cpppj가 읽는 실행(형식·키 동일까지). [2.439](docs/dotnet-canon-2439-20261224.md)

## 1. 단계별 작업과 완료 기준

| 단계 | 현행 상태와 완료 기준 |
| --- | --- |
| R0 기준선·동기화 | 완료. cpppj 기준선·PORT_MAP·`cpp_sync.py`. |
| R1 화면 호스트·입력 큐 | 완료. 8비트 호스트·입력 큐·비교 도구. |
| R2 그리기·팔레트·글꼴 | 본체와 제품 결선 완료. 구름 파일 대체 등 잔여는 [1.3](#r3-r2-detail). |
| R3 Gump UI·메뉴 → D1 | 메뉴 12장면 일치(0.381~0.388), 메인·게임 메뉴의 행을 개발 빌드에서 눌러 종료가 없음을 확인했다(2.314~2.315, 글자의 번역은 대조하지 않음). 번역은 2.370·2.387에서 다섯 언어 배포 ZIP으로 cpppj와 대조했다. 잔여는 [1.3](#r3-r2-detail)이다. |
| **R4 월드 세션 조립 → M1** | **7/8 완료, M1 충족.** 34경로의 90프레임 상태가 cpppj와 같다([2.468](docs/dotnet-canon-2468-20261225.md)). 단일 미션 자연 로그인은 [의도된 구조 차이](#sl9-mission-fort-login)로 닫았다. 남은 것은 소리 출력 확인이다. [R4 체크](#r4-detail) |
| R5 월드 화면·카메라·HUD → D2 | **완료.** 34경로의 40·90프레임 화면과 배포 ZIP 실행을 cpppj와 비교했다([2.468](docs/dotnet-canon-2468-20261225.md)). [R5 체크](#r5-detail) |
| R6 플레이·규칙·AI·음향 → M2/M3 | 입력·건설·생산·전투·의식·승패·AI를 제품 경로에 이었다(2.297~2.339, 개발 빌드·자동화 입력 확인). 다리 건설 단축키 결함은 2.354에서 고쳐 1-1 배포 ZIP 실제 입력으로 확인했다(2.377). 게임 중 키·마우스는 2.388·2.389에서 배포 ZIP 실제 입력으로 대조해 여섯 결함을 고쳤다. 남은 것은 [DN-ZIP-03](#user-reports-20261220)의 미션 조작 확인, [R6-01~05](#r6-preports)와 M2(고정 입력열 L3·대표 캡처), M3(1-1·1-2 승리까지 진행, 2026-12-24 사용자 지시로 연기·사용자 직접 플레이)다. 1-1은 아군 AI로 희생 완료까지 확인했고 승리 창은 미확인이다(2.310). |
| R7 미션 전체·Edit·설정·배포 → M4 | 34경로 진입, Retry/Next/Leave/재진입, 데모 3종과 메인 메뉴 자동 데모(R7-01, 2.391), Edit 왕복·Save as·Test Battle, `options.cfg` 재실행 보존, 아이콘·배포 ZIP 전수 대조, 서버 사용법 문서까지 했다(2.286·2.291·2.296·2.327·2.350). ZIP 대조는 파일 비교이고 흐름 점검은 개발 빌드다. 남은 것은 [DN-ZIP-05·06](#user-reports-20261220)·[R7-03](#r7-detail)이다(시작 로딩 화면은 2.465 완료). |
| R8 AGENTS 3~18차 | 5·6·8·9·11·12·13·15차와 10차의 cpppj 수정 10건, NetstormHQ 삭제(DN-HQ-1, 2.401)·소스 배포 스크립트(DN-SRCPKG-1, 2.395)는 코드에 들어갔고, 메뉴 번역은 다섯 언어 배포 ZIP으로 확인했다(2.370·2.387). 배포판의 나머지 확인은 [DN-ZIP](#user-reports-20261220)이다. 17차 도구(2.382~2.386)와 18차 향상된 에셋(2.452·2.453)은 배포판까지 확인했다. 4차 로컬 MCP(2.424~2.426)와 14차 모딩([2.459](docs/dotnet-canon-2459-20261225.md)까지)도 끝났다. 아직 없는 것은 16차 DLSS 4.5/FSR 3.1(보류)뿐이다. 그래픽 API 양쪽 지원·선택은 완료([DN-GFX-4~8](#dotnet-graphics-api), 2.366~2.369). [요구사항](#dotnet-r8-requirements) |
| R9 출력 프레임 기본/향상 | 구현했고 개발 빌드의 일반 실행에서 확인했다(2.317·2.322). 배포 ZIP은 [DN-ZIP-06](#user-reports-20261220), 물리 주사율·육안/청취는 사용자 확인이다. [3.3](#dotnet-output-frame-quality) |
| R10 Linux·Mac | 미착수·후순위 유지. Linux x86-64와 Apple Silicon Mac의 Vulkan 출력·창/입력·배포 의존성과 기존 Windows 전용 장치를 검토하고, 파일 장치의 경로·권한·원자 저장을 확인한다. Mac의 Vulkan 호환 계층은 도입 가능성·재배포 조건 조사 전이다. 두 OS 모두 `$HOME/.netstorm/` 아래 `Saves/`·`CustomMaps/`·`logs/`를 쓴다. FSR·시작 로딩 글자·Smacker 디코더는 지금 Windows 전용이다. |
| R11 로컬 멀티플레이·Outpost | 진행 중. 한 PC 두 프로세스·일반 실행에서 11.01 LAN 대기실 → 전투 → 종료 판정 → 인수·재접속까지 동작하고 cpppj·elecpj와 교차 접속된다(2.384~2.404, 검사 전용 `--test-peer-port`). 별도 PC 두 대는 사용자 확인이다. [열린 항목](#now) |

<a id="r4-detail"></a>

### 1.1 R4 세션 조립 체크 (5/8 완료)

완료 문장과 단위 연쇄는 [2.353·CP1479 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261220-through-2353-cp1479) 1.1절과 단위 문서에 있다. 2.335부터 `--mission`이 메뉴와 같은 제품 경로이므로 앞으로의 L2 수치는 제품 경로를 잰다(2.334까지의 직접 진입 수치와 바로 비교하지 않는다). 직접 진입과 cpppj의 AI 시작 시점 차이가 잔차에 섞여 있었다([2.331](docs/dotnet-canon-2331-20261220.md)).

- [x] **R4-1 객체 수명 공통층(0.546~0.600).** [마감 감사](docs/dotnet-r4-1-close-20261117.md)
- [x] **R4-2 적재 Pop 전체 상태 일치.** 완료: 섬·지형·요새·농지·지역 소유권 본체(0.601~0.642), Pop 순서 34/34(1.915), <a id="dn-fortpop-1"></a>DN-FORTPOP-1 요새 적재(2.152), R4-2a 미배치 0(2.267), R4-2b Gun 서버 관문과 발사 부모(2.271), aiNoTemple 섬 소유(2.329).
  - [x] **R4-2c 생성 개수와 SID 순서.** 33/34 경로에서 객체 수·타입·SID·프레임이 cpp와 같다. `dissolvedalliance` 데모만 2프레임 앞선다. [2.468](docs/dotnet-canon-2468-20261225.md)
  - [x] **R4-2d 농지 위상·그래프·장부.** `graph`·`totals`·`totalmade`가 34/34 같다. [2.468](docs/dotnet-canon-2468-20261225.md)
- [x] **R4-3 신전·소용돌이 → Player 첫 지역.** 신전 Pop·소유자·첫 지역과 R4-3c 거주 구역(2.051)은 완료다.
  - [x] **R4-3a AI 뇌 경로 6행.** `bc1menu76`의 AI·Player 행이 cpp와 같다(실행마다 다른 주소 4바이트 제외). [2.468](docs/dotnet-canon-2468-20261225.md)
  - [x] **R4-3b 농지 가장자리 432칸.** 34경로의 모든 객체 소유자가 cpp와 같다. [2.468](docs/dotnet-canon-2468-20261225.md)
- [ ] **R4-4 정기 처리·프로세스 초기 등록.** 틱·펜스·Dais·Dude·Disc·의식 본체와 제품 결선은 완료다(0.629~2.229·2.337~2.339). 2.339에서 cpppj의 정기 분배를 가상 표별로 대조해 남았던 신전 소용돌이 사건 0·3은 2.400에서 결선했다.
  - [x] **남음 1 — 틱 난수 소비 순서.** 33/34 경로에서 난수 상태가 cpp와 같다. [2.468](docs/dotnet-canon-2468-20261225.md)
  - [x] <a id="dn-clock-1"></a>**DN-CLOCK-1 같은 진입의 시계 비교.** cpp 시계가 시작 화면에서 9.075초 더 흐르는 것 외에는 같다. 비교 도구가 두 프로그램의 진입 절차를 한 곳에서 만든다. [2.468](docs/dotnet-canon-2468-20261225.md)
  - [ ] **남음 2b — Dais·신전 소리의 실제 출력.** 지연 소리 사슬·기술·비로컬 보상의 제품 종단(2.219~2.220)과 창 없는 1-1의 의식 완주(2.310)는 확인했다. 완료 기준: 실제 장치로 의식 소리를 듣는다(사용자, [DN-V5](#verify-bundles)).
- [x] **R4-5 AI 초기화.** 생성·행동 20조각·세션 호출자(5b)·신전 삭제(5c)·명령(5d)·프레임 부착(5e1, `RunMissionFrame`→`RunAiFrame`, 2.055)은 완료다.
  - [x] **R4-5a AI 요청의 실제 전송.** AI 요청은 DN 대체 큐(`HostSession.MissionRequests.cs`)를 지나 다음 프레임에 같은 수신 본체에 닿는다. 전 미션 4,000프레임에서 결과가 cpppj와 같아 [SL-9-01](#sl9-mission-fort-login)과 함께 의도된 구조 차이로 닫았다. [2.472](docs/dotnet-canon-2472-20261225.md)
  - [x] **R4-5e2 brain·SP·Player 행 대조.** 34경로에서 같다. 남는 것은 실행마다 다른 주소와 cpp의 초기화하지 않은 `sp` 0번 값이다. [2.468](docs/dotnet-canon-2468-20261225.md)
- [x] **R4-6 내부 로그인·전송·Client 전역.** WP-1~5·DI-1~4·SL-1~9(`LoadMissionFortWorld`·`BuildMissionFortLoadHooks`)·RU-1·2·3a(전투 방 메뉴·명령과 NSInfo 태그 명령값, 2.374·2.392)·3c·3d·4~6·26F 고정 수신과 메타 수신은 완료다.
  - [x] **RU-3b 네 공장·바깥 UI 설치의 마감 판정.** 미션 진입 Root가 생산·채팅 패널을 소유함을 `RealMissionEntryOwnsUberRootPanels`로 고정했다. [2.466](docs/dotnet-canon-2466-20261225.md)
  - [x] **R4-6-01 수송 팩토리 잔여 재판정.** 네 갈래 중 하나는 진단 전용, 하나는 DN `BindCampaignTransport`가 같은 일을 하며, 메타 둘은 DN 구조가 다르다(의도적). 닫기/반납 두 곳의 `미연결` 예외도 없앴다. [2.466](docs/dotnet-canon-2466-20261225.md)
  - [x] **R4-6-02 Root Source·순수 observer 잔여 대조.** `ClientPacketDispatch.cs`의 미연결 대체 처리는 제품이 모두 실제 처리로 채운다. 26F 수신도 구현돼 있다. [2.466](docs/dotnet-canon-2466-20261225.md)
  - [x] <a id="sl9-mission-fort-login"></a>**SL-9-01 단일 미션의 자연 로그인 8→14와 9단계 적재 — 의도된 구조 차이로 닫음(2.472).** cpppj는 단일 미션도 내부 연결로 로그인하고 그 연결로 게임 요청을 보낸다. DN은 로그인 8단계에서 멈추고, 요청을 대체 큐로 다음 프레임의 같은 수신 처리에 넘긴다. `NativeLoaded`는 거짓으로 남으므로 원래 완료 기준은 충족하지 않았다. AI 요청(전 미션 4,000프레임)과 사람의 건설·연구·생산·업그레이드·이동·회수 요청이 cpppj와 바이트까지 같아 바꾸지 않는다. 제품 호출자가 없는 `ConnectMissionFortLogin` 계열과 `BuildMissionFort*Devices`는 남겨 둔다. 단일 미션에서 다른 동작이 발견되면 다시 연다. [2.472](docs/dotnet-canon-2472-20261225.md) · [분석](docs/dotnet-session-login-gap-20261125.md) · [2.287](docs/dotnet-canon-2287-20261219.md) · [2.335](docs/dotnet-canon-2335-20261220.md)
- [x] **R4-7 데모와 보류 검사(0.998~1.003).**
- [x] **R4-8 M1 판정.** 상태 일치 33/34. 남은 차이(시계 위상·데모 2프레임)는 원인을 확인해 받아들였다. [2.468](docs/dotnet-canon-2468-20261225.md)

<a id="r6-preports"></a>

### 1.2 후속 단계에서 이미 이식한 범위와 R6 잔여

완료: 사제 훈련 완료 기록(1.784)·음향 창 핸들(1.209)·인트로/타이틀 영상(1.247~1.251)·배치·펜스·업그레이드·플레어/건설·간헐천/벌룬·Outpost 전처리 본체와 미션 정기 분배(2.337~2.339). 아래가 R6의 남은 작업이다.

- [x] **R6-01 아이스 캐논의 냉각 김.** 지금은 빈 동작이다(2.312). cpppj `RawSmokeEffect`·`SmokeVisualSystem`(0x004a8770 `AddCooling`)을 옮긴다. 완료 기준: 발사 뒤 김이 cpppj와 같은 위치에 그려진다. **완료(2.423): cpppj RawSmokeEffect·SmokeVisualSystem을 이식해 실제 PE 관측 893행 비트 일치, 미션 조립에 설치, iceCooling 결선. 실제 교전 화면의 김은 사용자 확인.** [2.423](docs/dotnet-canon-2423-20261224.md)
- [ ] **R6-02 이어 놓았지만 실제 창에서 조작하지 않은 명령.** 운반체 Cast/Drop(2.302)·워크샾 업그레이드(2.301)·골렘 좌클릭 채집 지시와 SP 증가(2.305·2.307)·운반체로 제단 클릭(2.306)·비 벌룬 생산(2.339)·놓을 수 있는 위치의 미리보기 색(2.298)·사람이 전개한 덱 항목의 재충전(2.309)·아이스 타워의 성장과 파괴 뒤 재생성(정기 분배는 2.337에서 이음). 완료 기준: 각 조작을 실제 창에서 한 번씩 하고 오류가 없음을 기록한다([DN-V3](#verify-bundles)). 포획·희생·승리는 [사용자 검사 범위](#user-test-scope)를 따른다. **2026-12-24(2.420) LAN 실측: DN 워크샾 업그레이드 행 → SP 부족 안내(원본과 같음), 회수 → 경고 확인 → 워크샾 제거·SP +200. 2.422: 방장 송금으로 SP 900을 만든 뒤 "Upgrade costs 800" → 워크샾 2단계·SP 900→100(서버 쪽도 같음) 확인.** [2.422](docs/dotnet-canon-2422-20261224.md) **2.427~2.428: 운반체 Drop(벌프 Drop→Pickup→Drop)을 DN 실제 창 입력으로 LAN 두 방향에서 확인(그 과정에서 메뉴 종료·Drop/Cast 명령 뒤바뀜 수정). 배치 미리보기 색은 교차 도구가 DN 화면의 빨간 테두리 화소 수로 불가/가능 자리를 가려 신전·워크샾·유닛을 놓는 데 쓰여(2.418~2.422) 불가=빨강·가능=무빨강이 실제 창에서 맞음. 사제 주문 Cast도 확인: elecpj 서버가 DN 사제에 시험용 치유 주문(TYPE 116)을 붙이고 DN 실제 우클릭 메뉴 Cast 행(0x0300011a, 2.427에서 바로잡은 값)을 누르자 서버·DN 모두 SP 6500→6300(비용 200), elecpj 자기 사제 시전과 같은 결과(`CROSS_DN_SPELL=1`, `extracted/dn2430-spell2`). 덱 재충전도 확인(2.430: 생산 유닛 배치 뒤 30초 안에 같은 아이콘으로 두 번째 배치, SP 900→500). 2.431: 비 벌룬(146)·성장형 아이스 타워(150)를 검사 전용 `test-object`로 DN 서버에 만들어 각 60초 종료 없음(성장·이동은 관찰 안 됨), 1-1~1-5·스커미시 12,000프레임 6/6 치명 없음([2.431](docs/dotnet-canon-2431-20261224.md)). 골렘 채집 지시(2026-12-24, `dotnetpj/tools/dn_mcp_golem_check.py`): 1-1 아군 AI 5,000프레임 뒤 MCP 사람 입력으로 내 골렘(sunWalker 133) 좌클릭 → 화면 안 간헐천(122) 클릭이 오류 없이 받아들여지고, 골렘들의 결정 운반·반납으로 SP 수입(1000→1800 등)이 생기며 종료·치명 없음(`extracted/dn2432-golem2`). 아군 AI가 같은 골렘을 다시 지휘해 사람 지시만의 효과(목표 간헐천으로 이동)는 분리하지 못했다 — 1-1 시작에는 골렘이 없어 AI 없이 재현하려면 생산부터 필요. 2.432 LAN(AI 없음): DN 실제 클릭 지시로 골렘이 지정 간헐천 자리까지 이동 확인(시험 간헐천은 자원 0이라 채집 없음, [2.432](docs/dotnet-canon-2432-20261224.md)). 2.433: 시험 간헐천에 스톰 파워 3000을 넣자 사람 지시 직후 골렘이 결정(154)을 실음 — 골렘 채집 지시 확인 완료(반납 수입은 2.307·1-1 아군 AI)·운반체로 제단 클릭·비 벌룬의 워크샾 실제 생산·아이스 타워 자연 성장/파괴 뒤 재생성(사용자 확인). 비 벌룬 이동은 2.434에서 DN 실제 클릭 지시로 (120,202)→(121,209) 이동 확인.** **2.472: 단일 미션 실제 창에서 건설(워크샾·제단)·지식 투입·업그레이드·생산 유닛 배치·채집 지시·회수, 다리 이어 놓기와 회전, 맨 오 워 풀과 아이스 타워의 워크샾 생산, 클라우드 플로터 이동을 cpppj와 같은 입력으로 비교해 차이 0([2.472](docs/dotnet-canon-2472-20261225.md)). 아이스 타워의 회수와 파괴 뒤 재생성도 cpppj와 같다([2.473](docs/dotnet-canon-2473-20261225.md)). 남음: 적 사제를 든 운반체로 제단 클릭(적 사제 포획이 필요해 사용자 확인).**
- [x] **R6-03 낙하의 나머지 갈래.** 운반체 낙하는 2.304에서 이었다. 2.415(2026-12-24)에 벌룬·클라우드 플로터를 cpppj `RawCampaignSession.cpp` 1235행처럼 운반체 낙하 시작에 이었고, 잡힌 사제 해방은 2.304부터 제품 갈고리까지 이어져 있음을, 그 밖의 walker는 cpppj도 바탕 낙하를 설치하지 않아 같은 예외로 끝남을 확인해 닫았다([2.415](docs/dotnet-canon-2415-20261224.md)).
- [x] **R6-04 의식·거주 구역의 미연결 갈고리.** **완료(2.414): `ResidenceEvent2`(주민 생성)를 cpppj `RunResidenceDudeSpawn`대로 이음(단위 4/4). 이탈 알림 `PlayerLeavingNotice`는 2.400에서 이어짐. `RegionNumber`·`RemoveAnimation`은 cpppj `RawAssetRegular.cpp` 260행 주석처럼 독립 fixture 경계용이고 실제 Client는 `Descend`(DN `QueueVortexDescend`)를 써 제품에서 닿지 않는다. 거주 구역이 있는 Fort에서 주민이 생기는 화면은 DN-V3에서 덧붙여 본다([2.414](docs/dotnet-canon-2414-20261224.md)).** `ResidenceEvent2`(주민 생성)·이탈 알림 등이 예외로 남아 있고 2.310의 의식 흐름에서는 불리지 않았다(`AscendTick`은 2.400에서 결선). 완료 기준: cpppj의 호출 조건을 확인해 잇거나 DN에서 닿지 않는 근거를 남긴다.
- [x] <a id="r6-05"></a>**R6-05 제품에서 닿는 명시 실패 재점검.** 소스의 `미연결(R4~R11)` 예외는 236줄이고(2026-12-20 집계, 대부분 기본 장치의 안전 거부), 2.283 뒤에도 장시간 실행에서 이런 종료가 여러 번 나왔다. 완료 기준: 2.045 방식으로 제품 미션·스커미시·Edit·LAN에서 닿는 것을 가려 잇고 나머지는 도달 불가로 분류한다. `HostSession`의 공개 `Build*`·`Bind*`·`Install*`·`Connect*` 중 제품 호출자가 없는 27개(대부분 [SL-9-01](#sl9-mission-fort-login) 몫)도 함께 본다. **2026-12-24 진행: 미션 조립과 LAN 전투·개인 Fort 조립의 설치 목록을 비교해 경로별 누락을 고쳤다 — 메타 지면 충돌(2.417)·운반체 이동(2.419)·시설 업그레이드 요청·회수(2.420). 남은 것은 `미연결(R4~R11)` 예외 분류다.** [2.420](docs/dotnet-canon-2420-20261224.md) **2.429: 실제 교차(2.427)에서 벌프 메뉴 미연결 훅을 찾은 뒤 Game 프로젝트의 `미연결(R…)` 20곳을 cpp 결선과 대조해 제단 받침 선택 종료·받침→제단 판정(받침 자신을 고름)·신전 brain 판정 오류와 AI 디버그 메뉴를 고쳤고 나머지는 도달 불가/같은 계약으로 분류했다. 1-1~1-5 아군 AI 6,000프레임 5/5 치명 없음. Client 계층 187곳(Core 0)도 2.430에서 분류했다 — cpp 결선이 있는데 DN만 던지던 거주 구역 주민 생성·펜스 이웃 새로고침·중복 공장 삭제를 고쳤고, 네 판본 공통인 LAN 희생 Dais 훅 둘은 [공통 0.22](LEFT_JOBS.md) cpppj 선행으로 넘겼다. 이 항목은 그 공통 항목과 실제 창 확인만 남는다.** [2.430](docs/dotnet-canon-2430-20261224.md) [2.429](docs/dotnet-canon-2429-20261224.md) **2026-12-24 추가 실측(2.429 빌드): 스커미시(AI 1, 기본 설정) 아군 AI 7,900프레임 — 신전·다리 건설·SP 사용까지 진행, 치명 없음(`extracted/dn2430-skirm4`).** **2.460: 대전 희생(기한 판정·보상 창·보상 명령)과 입력창 클립보드의 도달 가능한 예외를 이었다. 2.461: 서버 길드·관리자 메뉴의 `$Input`·`$Zsend`·`RequestMenu`·`RefreshPlayers`를 잇고 배포 ZIP에 서버 페이지를 넣었다. 2.462: 사용자 제작 미션의 대본 명령(원소 기술 지급·객체 배치·삭제·다리 품질·연기 등)과 편집기 다리 품질 메뉴를 이었고, 남은 미연결 명령은 단위 문서에 분류했다. 2.467: 제품이 부르지 않는 연결 함수 27개를 분류하고 닫았다(17개는 SL-9-01 몫).** [2.467](docs/dotnet-canon-2467-20261225.md)·[2.460](docs/dotnet-canon-2460-20261225.md)·[2.461](docs/dotnet-canon-2461-20261225.md)·[2.462](docs/dotnet-canon-2462-20261225.md)

<a id="r3-r2-detail"></a><a id="carried-limits"></a>

### 1.3 앞 단계에서 이월한 작업

- [x] **R3 UI 잔여.** 2.463에서 닫았다. Console은 cpp도 플랫폼 콘솔이라 원본 화면에서 닿지 않고, 도움말 주제 `0x02000017`의 예외도 제품에서 닿지 않는다(2.460 판정). 대화창 명령 분리 시험은 [2.463](docs/dotnet-canon-2463-20261225.md)에서 옮겼다.
- [x] **R2 화면 통합 잔여.** 1-1의 구름 배경이 시간 경과와 화면 이동 중에 cpppj와 0픽셀 차이다([2.467](docs/dotnet-canon-2467-20261225.md)). 구름 파일이 없을 때는 [의도적 차이](#dn-intended-diff)다(2.465).
- [x] **파일·호스트 경계([2.465](docs/dotnet-canon-2465-20261225.md)).** Windows 몫을 닫았다: 한글·공백·`é` 폴더 정상, 너무 긴 폴더는 안내 창, `--set` 중복은 의도적 차이. Linux·Mac의 저장·읽기 전용·이름 정규화는 R10에서 본다. 원 기준: `--set` 중복 처리, `MatchDisk` 절대/긴 경로, Linux·Mac `WriteAtomic`·`ReadOnly`, 이름 정규화·옛 인코딩. 완료 기준: 해당 소비자에서 대조(Linux·Mac은 R10).

<a id="r5-detail"></a>

### 1.4 R5 월드 화면 (5/5 완료)

완료 기준: 미션 진입 직후와 N프레임 뒤 34경로의 L4a 논리 화면 차이가 0이고 압축 해제 실행과 일치한다. 제품 화면은 34경로 모두 90프레임에서 눈으로 대조했고 찾은 결함은 고쳤다(2.328 runforit 시작 화면·2.329 섬 소유·2.330 표시 프레임 기준점·2.336 마나 아이콘). 남는 차이는 왼쪽 위 시계 숫자와 데모 한 편의 2프레임 차이다([2.468](docs/dotnet-canon-2468-20261225.md)).

- [x] **R5-1 카메라 프레임 적용(1.062·1.064).**
- [x] **R5-2 월드 그리기(1.063~1.068).**
- [x] **R5-3 타입별 Draw와 효과(1.069~1.073·1.119·1.886~1.888).**
- [x] **R5-4 HUD·덱·미니맵·인벤토리.** 완료: 4a·4b 도크, 4c1 메뉴 배경 숨김, 4c2 덱 틀, 4c3a·b·c2·c3 미니맵 수명/입력, 4c4a·b 생산 사건·Idle, 4c4c1·c2 귀속, 4d UberRoot(1.074~2.200), 메뉴 미션의 덱·다리 모양·클릭(2.297).
  - [x] **R5-4c3c1 미니맵 픽셀.** 34경로 40·90프레임에서 0픽셀. [2.468](docs/dotnet-canon-2468-20261225.md)
  - [x] **R5-4c4c3 패널 영역 0픽셀(옛 R6-G6b).** 시계 숫자를 빼면 33/34 경로가 0픽셀이다(`dissolvedalliance` 데모 제외). [2.468](docs/dotnet-canon-2468-20261225.md)
- [x] **R5-5 가장자리 스크롤·전체 대조(D2).** 5a 전체화면 가장자리 스크롤(1.778), 5b1·5b2 34경로 기준선(1.889~1.893), 5b3a runforit 귀속(1.910)은 완료다.
  - [x] **R5-5b3b 34경로 0픽셀·압축 해제 실행 일치.** 34경로의 40·90프레임을 개발 빌드와 배포 ZIP에서 cpp와 비교했다. 32경로는 왼쪽 위 시계 숫자를 빼고 0픽셀이다. `thunderingpower`는 브리핑 그림 반짝임 147픽셀, `dissolvedalliance` 데모는 2프레임 차이가 남는다. [2.468](docs/dotnet-canon-2468-20261225.md)

<a id="r6-flow"></a>

### 1.5 R6 게임 플로우 착수 단위

R6-G1 AI 세션 진입점(2.052)·G2 Dais·룬 진입점(2.053)·G3 배치 건설 선행(2.054)·G4 AI live tick(2.055)·G5 상단 메뉴·튜토리얼·월드 객체 메뉴(G5a~c, 2.059~2.193)는 옮겼다. G5의 메뉴·단축키·우클릭 확인은 개발 빌드·자동화 입력·고정 시각이고 대부분 영어 화면이다(한국어는 2.190의 표본). 다리 건설 단축키는 이 묶음에서 확인하지 않았다([DN-BRKEY-1](#user-reports-20261220)).

- [x] **R6-G6 Load9 제품 경로와 생산 덱 내용물.** 생산 Idle·계산 경로와 덱 내용물(2.198~2.200·2.297), 패널 0픽셀([R5-4c4c3](#r5-detail)), 최소 2열([DN-DECKCOL-1c](#dn-deck-columns))은 완료다. 9단계 적재의 실제 실행은 [SL-9-01](#sl9-mission-fort-login)에서 의도된 구조 차이로 닫았다.
- [ ] **DN-GMENU-1 단일 미션 밖 게임 메뉴 행.** 1a 미션 문맥(Review/Restart/Leave/Main Menu·Test Battle)은 2.296에서 완료했다.
  - [ ] **DN-GMENU-1b LAN 문맥 행([DN-V4](#verify-bundles)).** Leave Battle In Shame→Battle Over와 송금은 2.351에서 확인했다. `Battle Over` 뒤 `Continue`의 로비 복귀는 2.393에서 고쳐 확인했다. 2.394에서 [동맹 요청·수락, 무승부 거절·성립, 접속 끊김 표시](docs/dotnet-canon-2394-20261223.md)를 두 참가자로 확인했다. [2.466](docs/dotnet-canon-2466-20261225.md)에서 cpppj와 같은 LAN 전투에 나란히 넣어 메뉴 줄·하위 메뉴·상대 메뉴·퇴각 확인·Battle Over·Continue·동맹 승리 창을 비교하고 다른 곳을 고쳤다. `Quit Fort`는 두 판본 모두 개인 Fort의 `Quit Game` 하나이고, `Alliances Breakable`은 LAN 대기실에 고르는 곳이 없어 해당 없다. 메타맵(`Challenge`)의 메뉴 줄·Game·Options도 같다([2.467](docs/dotnet-canon-2467-20261225.md)). 세 명 전투의 제3자 동맹 안내와 전원 동맹 승리도 같다([2.472](docs/dotnet-canon-2472-20261225.md), `tools/cpp_dn_lan_three.py`). 남음: 싸워서 이기고 지는 결과(사용자 플레이).

<a id="r7-detail"></a>

### 1.6 R7 잔여

- [x] **R7-01 메인 메뉴의 자동 데모(2.391).** cpppj `IdleMainMenuActivity`를 옮겨 `Auto-Demo`가 켜져 있으면 메인 메뉴 45초 무조작 뒤 `DemoStormRages`가 시작되고 360초 뒤 같은 임무를 다시 적재한다. 실제 시계 15분 실행으로 확인했고 그때 찾은 약 2분 뒤 종료(성장형 바리케이드의 저장소 Pop)를 고쳤다. 데모 중 Esc 메뉴·나가기는 [DN-V5](#verify-bundles)다. [2.391](docs/dotnet-canon-2391-20261223.md)
- [x] **R7-02 화면·저장 대조(2026-12-25 [2.464](docs/dotnet-canon-2464-20261225.md)).** 편집 화면·저장 파일·완료 저장과 잠금 해제가 cpppj와 같다. AI 쪽 표시·Add Island 배경과 안내문·가져오기 장부 위치를 고쳤다. 원 기준: Add Island 창·Save as·시나리오 패널(2.323·2.326·2.327)을 cpppj 화면과 나란히 대조하고, 시나리오의 AI 항목 편집과 한글 이름 입력을 실제 창에서 확인하며, 미션 완료 저장(`Done*`)과 잠금 해제가 cpppj와 같음을 확인한다.
- [x] **R7-03 fort가 없는 사용자 캠페인 4개(2.451 완료).** `Temple`·`Strike`·`Sun`·`george1`은 원본에도 fort가 없다. 고르면 여섯 언어 안내 창을 띄우고 메뉴로 돌아간다. 함께, 영어 외 다섯 언어에서 영어 대본만 있는 사용자 캠페인이 목록에 나오지 않거나 종료되던 결함(cpppj의 영어 대체 규칙 누락)을 고쳤다. [2.451](docs/dotnet-canon-2451-20261225.md)

<a id="dotnet-current-plan-20261028"></a><a id="05-실행-순서-r0r8"></a><a id="04-기존-dotnetpj-소스의-재수정-판정"></a><a id="decisions"></a><a id="08-사용자-확인이-필요한-것-확인-전까지-에이전트-기본값으로-진행"></a><a id="dotnet-user-decisions"></a>

## 2. 계속 유효한 결정

- **원본 10.78 경계 보존.** 화면은 8비트 인덱스 버퍼·256색 팔레트, MonoGame은 창·입력·오디오 장치·최종 출력이다. cpppj의 파일/클래스·호출 순서·부작용·정수 폭·float32 저장·목록·난수·PATCH 50바이트 슬롯 배치를 보존한다. 플랫폼 장치는 .NET/MonoGame으로 대체하고 OS 전용 동작은 호스트에 둔다. cpppj 미복원·보류 경계는 명시 진단으로 드러낸다. CD 10.72 제품 복원은 cpppj 범위다.
- **D1(사용자 결정).** cpppj HEAD의 요구사항 코드가 공통 파일에 섞여 있으면 함께 옮긴다. 기본 영어·보통·원본 기준 출력(내부 상한 기본75)·4:3 창 모드에서 원본 동작을 먼저 대조하고 후순위 기능은 R8에서 검증한다. 2026-11-29 출력 선택은 [기본/향상](#dotnet-output-frame-quality)으로 확정했으며 숫자 FPS를 고르는 목표는 폐기한다. 파일 장치는 사용자 루트 정책을 초기 이식부터 적용한다.
- **D2(사용자 결정,0.807 적용 완료).** 2026-11-22 사용자가 즉시 전환을 지시해 구 실행기를 제거하고 직역 호스트가 Game/Netstorm.exe를 승계했다. 기존 settings.json은 가져오지 않으며 홈의 기존 저장값을 삭제하지 않았다. 전용 자동 실행 검사16개는 은퇴시켰고 공통 부품/L1 검사는 유지한다. R5 전환/R6 삭제라는 이전 에이전트 해석은 폐기한다.
- **D3~D5(사용자 결정).** R8에서 로컬 MCP와 한국어·일본어 화면을 검증한다. 2026-11-29 언어 확장 결정에 따라 독일어·프랑스어·스페인어도13차에 포함하며, CD판 번역 조사·재사용 확정(CP1392~1393)의 공통 자료를 적용한다([DN-LANG](#dotnet-language-expansion)). Linux·Mac은 `$HOME/.netstorm/` 아래에 저장한다(AGENTS `a654bcc82`). Template 판독·433 Fort 왕복 검사의 기존 결정은 [Template 계획](docs/dotnet-template-storage-plan-20261101.md)에 있다.
- **사용자 지시.** 정기 전체 회귀는 4단위당 1회만 수행하고(2026-11-19) 시작 전에 시점을 묻는다(2026-12-18). 포획/희생·특정 적 공격·승리 재현은 캠페인 1-1~1-5·스커미시에서만 아군 AI로 하고 나머지는 사용자 확인이다(2026-11-22). 완주 시험은 하지 않고 진입과 600프레임 무오류만 본다(2026-12-19).

<a id="original-parity-plan"></a>

<a id="dn-intended-diff"></a>
### 2.1 원본과의 의도적 차이(9-1 결정)

같은 입력의 원본 근거로 동작 차이를 판정하고, 현 구조로 원본 경험을 재현할 수 있으면 유지한다. [2026-10-10 결정과 A~F 상세](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)

| 항목 | 완료 범위와 다음 작업 |
| --- | --- |
| A 시계·고정 틱 | 갱신 1번에 그리기 1번으로 맞췄다(`MaxElapsedTime`, 2.317). 논리 프레임은 75다. 난수·시각 대조는 [R4-4](#r4-detail). |
| B 입력 큐 / E 부분 다시 그리기 | 입력 큐의 제품 소비 완료. 창 밖에서 시작한 누름은 받지 않는다(2.331). |
| C 설정 / D 프레임 대기 / F 실행 환경 | `options.cfg` 저장·재실행 보존(2.327), 수직 동기 끔(2.317), 전체화면 재실행 2회(2.321) 확인. |
| 승인된 추가 차이 | 최종 엔딩([0.12](#final-campaign-ending)), 생산 덱 최소2열([0.10](#dn-deck-columns)), AI 수송 유닛 에너지 검사([0.9](#user-reports-20261210)), Reset All 표식(`resetAllApplied`, 2.289), Add Island 창 높이·끌기 표시(2.326), 전체화면 커서 직접 그리기(2.326), 구름 파일이 없으면 단색 하늘로 계속(cpppj는 종료)·`--set`을 여러 번 주면 합침(cpppj는 교체)(2.465). |
| Esc로 닫는 창 | 미션 결과 창은 Esc로 닫지 않고, LAN 창의 Esc는 Cancel과 같다(cpppj는 둘 다 창만 닫는다, [2.466](docs/dotnet-canon-2466-20261225.md)). |

<a id="dotnet-r8-requirements"></a><a id="agents-reflection"></a>

## 3. AGENTS 3~18차 — R8 반영 범위

AGENTS.md의 현행 3~18차(2026-12-24 `6d57c7d72`로 3차 추가)와 이후 사용자 결정을 따른다. **2026-12-23 AGENTS 변경은 모두 등록했다:** `6ba6b1d58` 4차 MCP의 둘째 이유(AI 작업·덱에서 고른 다리/유닛의 커서 주변 배치 가능 좌표 조회 도구) → [DN-MCP-04](#dotnet-r8-requirements)(2.400 등록, 미착수), `d606a6e16` dotnetpj 소스코드 배포 스크립트 → [DN-SRCPKG-1](#dist-scripts-20261223)(2.395 완료), `be500b44d`·`5d55114df` NetstormHQ 삭제·기술지원 주소 → [DN-HQ-1](#dn-hq-text)(2.401 완료). `4d40ffaef`(elecpj 19차 Node.js 서버)와 webpj 배포 ZIP 요구는 DN과 관계없다. 앞선 변경: 17·18차(`d8598ed8a`) → [3.6](#dotnet-asset-upscaling), 난이도(`e1ddf5a36`·`e8294ff49`·`db28a249e`·`a5ddcd7b7`) → [DN-DIFF-1~2](#next-user-requests-20261220)(2.356·2.371), 그래픽 API·16차 문구(`8737b7835`·`fd46f9e00`) → [DN-GFX-4~8](#dotnet-graphics-api)(2.366~2.369)과 [3.5](#dotnet-dlss). 2026-12-01 요구의 구현 기록과 새 요구의 완료 여부를 구별한다.

"구현"은 코드가 제품 경로에 있다는 뜻이고 "확인한 형태"는 실제로 본 실행이다. 형태의 뜻은 [확인 범위 표](#verify-scope)를 따르며, 배포 ZIP·실제 입력으로 본 것이 없으면 [DN-ZIP](#user-reports-20261220)에서 확인한다.

| 차수 | 구현과 확인한 형태 | 남은 일 |
| --- | --- | --- |
| 3 멀티플레이(IP·포트 입력) | LAN 대기실·메타·인수/재접속·cpppj·elecpj 교차는 DN-MP 묶음에서 구현·실측. 원격 서버 IP·포트 직접 접속은 2.439 완료(DN-MPIP-1, R·Node 서버 실측) | 실물 WAN 확인(환경) |
| 4 로컬 MCP·와이드 | 와이드 해상도 구현(2.321, 개발 빌드·일반 실행·영어). 로컬 MCP 서버(2.424)·배치 가능 좌표 조회(2.425)·녹화 소리(2.426) 구현, 실제 MCP 점검 통과. [cpppj MCP](docs/exe/cpp-mcp-server-20261106.md) | [DN-ZIP-06](#user-reports-20261220) |
| 5 사용자 데이터 | `%USERPROFILE%\Saved Games\Netstorm\` 아래 `Saves/`·`CustomMaps/`·`logs/`에만 쓴다(1.041~1.044, 시험). ZIP 실행 한 번에서 설치 폴더 새 파일 없음(2.350, Connect!까지). [사용자 루트](docs/exe/cpp-user-data-root-20261105.md) | 편집·저장·로그까지 포함한 ZIP 확인(DN-ZIP-06) |
| 6 한국어 | 구현(2.154~2.190·2.316). 개발 빌드·고정 시각에서 ESC/Game·About·브리핑·튜토리얼 목표·SP를 봤고, 배포 ZIP은 메인 메뉴와 3개 미션 600프레임 무오류(2.294), 실제 OS 입력으로 옵션 메뉴 전체 행(2.369)·1-1 사제/신전 메뉴(2.377), 하위 메뉴·게임 중 옵션·워크샾 메뉴(2.387, 내부 자동 입력)까지다. 일반 굵기(2.357) | DN-ZIP-01 전체 글자, 문장 검수와 D8(사용자) |
| 7 오류·로그 | `logs/yyyyMMddHHmmss.log`에 환경·직전 활동·예외, 치명 종료에는 호출 사슬(1.779·2.324, 개발 빌드에서 `Strike`로 한 번 확인). 미연결 입력 명령은 로그만 남긴다(2.288). [cpppj 로그](docs/exe/cpp-error-log-20261111.md) 처리기를 거치지 않는 종료의 로그와 창 생성 전 실패 안내 창은 [2.463](docs/dotnet-canon-2463-20261225.md) | DN-ZIP-06 |
| 8 AA·FSR 1.0 | 구현(2.321·2.322, 실제 GPU 시험과 개발 빌드 일반 실행, 1920×1080 모니터). AA는 기본 꺼짐, FSR은 1280 초과에서 자동. Windows 전용. 2.362·2.368부터 선택한 그래픽 API(Vulkan/DirectX 12)의 셰이더로 그리며 새 배포 ZIP에서 실제 시계로 확인했다(2.363·2.369). [CP1389 계약](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md) | DN-ZIP-06, 4K·다른 GPU(사용자) |
| 9 시나리오 Edit | 구현(2.323·2.326·2.327: `ScenarioDocument`·`EditorScenarioModel`·`EditorScenarioFiles`, 새 맵 `.english` 자동 생성, Test Battle 전 자동 저장). 영어 개발 빌드에서 시작 SP 저장과 Test Battle을 봤고, ZIP은 새 맵·Add Island·다리 배치까지다. [cpppj 편집](docs/exe/cpp-scenario-s3-ui-20261111.md) | cpppj 대조는 [2.464](docs/dotnet-canon-2464-20261225.md)에서 끝났다. DN-ZIP-05 |
| 10 알려진 버그 | cpppj가 고친 10건(NB02·04·08·09·10·18·20·23·24·29)이 코드에 있음을 대조했다(2.324, 실행 확인 아님). [판정표](docs/exe/cpp-known-bugs-status-20261111.md) | 자료가 필요한 12건(D4), 멀티 버그 [DN-MP-12](#now) |
| 11 난이도 | 5단계 난이도·숨김/해금·스커미시 AI별 선택을 적용했다(2.356·2.371). 실제 1-1 미션의 적 AI 설정·간헐천 적용 시험과 배포 ZIP의 표시·저장·초기화를 확인했다. [cpppj 기존 난이도](docs/exe/cpp-difficulty-d-20261111.md) | 실제 결과로의 해금 저장 화면 확인·건설 속도 차이의 눈 확인(사용자) |
| 12 스커미시 | 설정 화면·시작·월드 생성 구현(2.318~2.320). 개발 빌드 일반 실행에서 적 AI 다리 건설과 내 신전, ZIP에서 진입을 영어로 봤다. 사제가 지면 밖에 놓이는 시작 섬 후보 2건은 DN에서 뺐다. [cpppj 스커미시](docs/exe/cpp-skirmish-sk-20261111.md) | DN-ZIP-05, 전투·승패(사용자) |
| 13 기타 언어 | 여섯 언어의 선택·저장·재실행과 자료 배포 구현(2.316). 개발 빌드·고정 시각에서 메인 메뉴·Campaign·브리핑·Credits·도움말을 봤고, 배포 ZIP 실제 입력으로 다섯 언어의 메인 메뉴·옵션·도움말·해상도 메뉴(2.370)와 하위 메뉴·게임 중 옵션·객체 메뉴(2.387)를 cpppj와 대조했다 | DN-ZIP-01, [DN-LANG-2~4](#dotnet-language-expansion) |
| 14 QuickJS | 완료(2.454~2.459). 단일 플레이·관리 화면·LAN·배포 | [3.1](#dotnet-modding) |
| 15 Reset All | 구현(2.289). 실제 창 두 해상도에서 취소 보존·확정 초기화·재실행 최초 상태를 봤다(문서에 언어·시계 기록 없음). 배포 ZIP 실제 클릭으로 그래픽 모드·난이도 저장의 초기화를 봤다(2.369·2.371, 한국어) | DN-ZIP-06, 확인 창 여섯 언어 |
| 16 DLSS 4.5·FSR 3.1(DN 전용) | AGENTS는 "도입 검토 및 가능 시 적용"(`d8598ed8a`). 검토·적용 미착수, 별도 착수 지시 대기(2026-12-01 결정) | [3.5](#dotnet-dlss) · [NVIDIA DLSS](https://github.com/NVIDIA/DLSS) · [FidelityFX SDK](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK) |
| 17 이미지 업스케일링 도구(DN 전용, 게임 콘텐츠 아님) | 설계(2.382), `dotnetpj/tools/nsupscale` 골격·1배 왕복(2.385), EPX·MMPX·Real-ESRGAN 어댑터와 비교 시트·[사용법](docs/dotnet-upscale-usage.md)(2.386). 새 배포 ZIP에 도구·AI 모델이 없음을 확인했다. 선례는 CP1442 메뉴 타이틀 RGB(로컬 Real-ESRGAN, [자산 기록](assets/enhanced/README.md)) | 없음(채택은 [2026-12-24 결정](#user-decisions-20261224), 묶음은 2.453) |
| 18 향상된 에셋(DN·elecpj, webpj 제외) | 묶음 형식·설정 키 설계(2.382), 유닛·지형·효과의 두 배 표시층(2.452), 묶음·그림·구름·커서·「향상된 에셋 사용」 옵션(2.453) | 없음(승리 그림 대조는 완주 확인 때), elecpj는 [EL-14](LEFT_JOBS.webpj.md#el-14) |
| DN 그래픽 API(차수 밖 dotnetpj 요구, `8737b7835`) | Vulkan 기본·DirectX 12 선택·OpenGL 복구 구현(2.366~2.369). 개발 빌드와 새 배포 ZIP에서 실제 시계·실제 클릭으로 확인 | ARM64·다른 GPU·실행 중 장치 손실([DN-V6](#verify-bundles)), Linux·Mac은 R10 |

- [x] **DN-MCP 4차 로컬 MCP.** 근거는 cpppj `app/McpServer`·`platform/FrameRecorder`·`platform/AudioLoopback`이며 기존 `--ui-script` 자동화(`UiScript`)를 입력 실행에 재사용한다. 아래 넷이 닫히면 체크한다. **(2.424~2.426 네 세부 완료)**
  - [x] **DN-MCP-01 서버와 조작·상태.** 완료 기준: 검사 전용 옵션으로 켠 stdio JSON-RPC가 cpppj와 같은 도구 이름으로 모든 조작과 상태 조회를 처리하고 일반 실행에는 노출되지 않는다. **완료(2.424): `--mcp` stdio JSON-RPC, cpppj와 같은 도구 이름(입력·상태·보고·화면·대기·녹화·종료), 실제 세션 점검 통과.** [2.424](docs/dotnet-canon-2424-20261224.md)
  - [x] **DN-MCP-02 캡처·녹화.** 완료 기준: 화면 캡처와 소리를 포함한 녹화가 된다. **2.424: 화면 캡처·영상 녹화(PNG 순번·manifest·ffconcat)는 됨. 남음: 게임 소리 캡처와 ffmpeg 합성.** **완료(2.426): 게임 소리(프로세스 루프백 WAV, 유음 프레임 확인)와 ffmpeg 합성(PATH에 있을 때).** [2.426](docs/dotnet-canon-2426-20261224.md)
  - [x] **DN-MCP-03 검사·문서.** 완료 기준: 프로토콜 검사와 실제 세션 1회, 사용법 문서. **2.424: 프로토콜 단위 시험·실제 세션 1회(`dotnetpj/tools/dn_mcp_smoke.py`)·사용법 문서([docs/exe](docs/exe/dn-mcp-server-2424-20261224.md)) 완료 — 02·04 보강 뒤 같은 점검을 다시 돌려 닫는다.** **완료(2.426): 보강 뒤 같은 점검 재통과.**
  - [x] **DN-MCP-04 배치 가능 좌표 조회(AGENTS `6ba6b1d58`, 2.400 등록).** 완료 기준: 덱에서 다리·유닛을 선택한 상태에서 현재 마우스 커서의 지도 위치 주변에 배치할 수 있는 좌표를 돌려주는 도구가 있고, 돌려준 좌표에 실제로 놓을 수 있다. AI 작업·AI 기반 인공지능의 가능성 확인에도 쓰므로 조작 도구는 DN-MCP-01에서 빠짐없이 둔다. 참고: 같은 도구가 webpj·elecpj에 먼저 구현됐고(`netstorm_placement_candidates`, WB/EL-MCP-1 [E2949](docs/webpj-elecpj-mcp-placement-2949-20261223.md)) cpppj에는 아직 없다. **완료(2.425): `netstorm_placement_candidates`(webpj와 같은 칸 순서·좌표식, 상태 되돌림 순수 판정), 1-1에서 덱 다리의 후보 좌표 클릭으로 실제 배치 확인.** [2.425](docs/dotnet-canon-2425-20261224.md)

- [x] <a id="dn-hq-text"></a>**DN-HQ-1 NetstormHQ 내용 삭제와 기술지원 주소(2.401).** 도움말·팁·안내를 읽을 때 NetstormHQ 내용을 빼고 새 GitHub 주소를 넣는다. 영어 도움말·기술 지원·팁과 한국어 팁을 화면에서 확인했고 다른 네 언어·마지막 팁·진단 경고 창의 화면은 [DN-ZIP-01](#user-reports-20261220)에서 함께 본다. 원본·공통 번역 파일은 바꾸지 않고 읽을 때 바꾼다(`RetiredSiteText`). [2.401](docs/dotnet-canon-2401-20261223.md)

**공통으로 들어간 것.** `Netstorm.exe` 이름·아이콘·배포 스크립트, 11.01·Credits 3항목·HJOW/AI 크레딧과 카피라이트(0.150·0.342), 폐기된 클라이언트 유효성 검사 비활성과 외부 접속 문서화(0.151), 도움말의 웹 링크는 브라우저를 열지 않음(2.314), `R.exe` 사용법(2.350). 새 소비자가 생기면 외부 접속 목록을 갱신한다. [배포 스크립트](dotnetpj/package-dotnetpj.ps1) · [서버 사용법](docs/dotnet-server-usage.md) · [외부 접속](docs/dotnet-external-endpoints-20261103.md)

<a id="dist-scripts-20261223"></a>

**소스코드 배포판 생성 스크립트(2026-12-23 AGENTS `d606a6e16`).**

- [x] **DN-SRCPKG-1 dotnetpj 소스코드 배포 bat/sh(2.395).** `dotnetpj/package-source-dotnetpj.bat`·`.sh`가 dotnetpj 빌드에 필요한 소스·에셋·문서만 담고 바이너리·빌드 산출물·기존 게임 파일·cpppj/webpj/elecpj 전용 파일은 넣지 않는다. 저장 위치는 인수 또는 입력, 빈 값은 취소. 새 빌드 입력이 생기면 `dotnetpj/source-package.list`에 더한다. 네 판본을 함께 담는 루트 `package-source.bat`와는 별개다. [2.395](docs/dotnet-canon-2395-20261223.md)

<a id="dotnet-modding"></a>

### 3.1 14차 모딩 — QuickJS + webpj 이름 체계의 공통 모드 API (2026-11-23 사용자 결정)

**결정.**
- dotnetpj에 QuickJS(quickjs-ng, cpppj와 같은 v0.18.0 소스·provenance `cpppj/third_party/quickjs-ng`)를 탑재해 다른 사용자가 기능을 더하는 모딩을 지원한다.
- 모드 API는 webpj의 함수·클래스 이름 체계를 따른다. webpj 내부 모듈(`Raw*`·원문 주소식 이름 등)을 그대로 노출하지 않고, 이름·형태를 webpj에 맞춘 얇은 공개 계약을 정한다. webpj가 기준 구현이고(브라우저 JS라 엔진 불필요) dotnetpj는 같은 계약을 QuickJS 바인딩으로 제공한다. 계약 설계 뒤 webpj도 맞춰 바뀔 수 있다([WB 모딩 API](LEFT_JOBS.webpj.md#modding-api)).
- 게임 로직은 C#을 유지한다(로직을 JS로 옮겨 webpj 코드를 재사용하는 안은 채택하지 않음). cpppj에도 2026-11-29 사용자 결정으로 같은 계약의 CP-MOD-1~5를 적용한다(제품1428·배포1429에서1~5 전체 완료이며 D7의 추가 연동 보류를 대체, [LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)·[계획](docs/exe/cpp-modding-plan-20261129.md)). CP 진행을 DN MOD-2~5 완료로 세지 않는다.
- **2026-12-24 사용자 착수 지시로 DN 구현을 재개한다**([결정 기록](#user-decisions-20261224)). 아래 2026-11-28 중지는 그때까지의 경과다.
- **2026-11-28 사용자 변경:** DN 구현은 중지한다. WB가 공통 명세를 먼저 설계해 [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)으로 확정했다(E1470). MOD-1은 이 산출물로 완료이며 WB가 기준 구현을 계속한다. DN 재개 후 MOD-2/3 → R6 해당 기능 결선 → MOD-4/5 순서로 적용한다. 이 문서 반영을 DN 엔진/게임 구현 완료로 세지 않는다.

**CPP→DN 계획은 확정, DN 구현은 미완료다.** 공통1430의 [최종 대응/선행 조건/완료 기준](docs/dotnet-modding-port-plan-20261130.md)과1431의 제작자 안내([한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md))를 사용한다. DN 이식 기준1323/오라클1322와 기존 복원 순서를 유지한다. 계획에 적힌 과거 제품 번호·다음 작업은 현행0.1을 대체하지 않는다.

- [x] **MOD-PLAN-CP 최종 CPP 단계/검증 근거 동기화(공통1430).** CP1396~1429의 최종 단계를 아래 DN 단위와 [상세 대응표](docs/dotnet-modding-port-plan-20261130.md)에 연결했다. DN MOD-1만 완료이며 아래 구현은 미완료다.

**검토 근거.** QuickJS-ng0.18의 기존 임시 측정과 수학 비트 차이는 [보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261205-through-1775) 3.1에 있다. 공통 계약의 이벤트/명령 단위 호출과 MOD-3c 고정 JS 수학을 유지하며 매 프레임/매 유닛 반복을 모드에 맡기지 않는다.

**세부 단위(각각 완료 기준).** 재개 지시 뒤에도 기존 R4/R5 복원 순서를 유지하며 MOD-1-CP → MOD-2/3 → R6 실제 소비자 → MOD-4/5a → R11 실제 TCP/복구 → MOD-5b/5c 순서로 진행한다. 하위 단위(1430)의 소스·검사·완료 기준 전문은 [상세 계획](docs/dotnet-modding-port-plan-20261130.md#단계-대응과-완료-기준)에 있고 아래는 한 줄 요약이다. 기존 엔진 탑재·CPP 통과 수를 새 DN 성공으로 세지 않는다.
- [x] **MOD-1 공통 모드 API 계약 v0 — WB E1470.** [확정 명세](docs/netstorm-common-mod-api-v0-20261128.md)·[API 이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[공통 예제](shared/modding/v0/examples/session-observer.nsmod.json). 브라우저의 hardMemoryLimit/hardStackLimit=false와 DN의 16MiB/256KiB 강제 한도를 구분한다.
- [x] **MOD-1-CP 계약 재대조([2.454](docs/dotnet-canon-2454-20261225.md) 완료).** 최종 공통 계약/CPP 대응표(`shared/modding/v0/cpp-bindings.json`)와 DN 실제 소유자를 대응시킨다(기존 MOD-1 완료 유지). 완료 기준: 공개 root10/명령7/사건4·키/오류·격리 프로필이 공통 JSON/스키마와 자동 대조되고 CP 전용 주소/객체를 DN API로 새로 노출하지 않는다.
- [x] **MOD-2 QuickJS 엔진 탑재([2.454](docs/dotnet-canon-2454-20261225.md) 완료, ARM64·Linux DLL은 후순위).** quickjs-ng 0.18.0을 win-x64 네이티브 DLL로 빌드해(ARM64·Linux·Mac은 후순위) 얇은 C ABI + P/Invoke로 감싼다(quickjs-libc 제외, 한도는 cpppj `ScriptEngineLimits`). 완료 기준: cpppj `--quickjs-selftest` 6항목 대응 자체 검사, 배포 ZIP에 라이브러리·MIT 고지. 아래 둘이 닫히면 체크한다.
  - [x] **MOD-2a 네이티브 경계.** 완료 기준: 핸들/UTF8 문자열/JSValue 소유·예외 변환·콜백 rooting·반복 생성·네이티브 오류 뒤 생존 검사.
  - [x] **MOD-2b 모드별 VM/한도.** 완료 기준: 모드별 메모리 16MiB·스택 256KiB·등록/사건 1,000ms를 실제로 강제하고 그 모드만 멈춘다.
- [x] **MOD-3 모듈 로더·호스트 shim([2.454](docs/dotnet-canon-2454-20261225.md) 완료).** 모드 폴더 안 ES 모듈만 불러오고 `console`/`print`를 7차 로그로 보내며 공통 `stdlib-fdlibm-js-v0` 고정 JS 수학(E1480 교정)을 먼저 적재한다. 완료 기준: 공통 29+256 수학 벡터가 WB와 비트 일치하고 폴더 밖/동적/URL import를 거부한다. 아래 셋이 닫히면 체크한다.
  - [x] **MOD-3a 패키지/파일/로더.** 완료 기준: WB 정규화 원문·고정 Acorn 8.19.0 AST·크기/개수 한도·금지 import·경로 탈출 거부와 공통 정상/거부 fixture 대조.
  - [x] **MOD-3b 최소 전역/격리.** 완료 기준: 시간·난수·eval/Function·Wasm·비동기 handler 차단(이름 삭제만으로 판정하지 않음)과 호스트 권한 없음.
  - [x] **MOD-3c 고정 수학/RNG.** 완료 기준: sin/cos/atan2/pow 29+256벡터의 binary64 비트 일치, 게임 최초 seed+modId의 FNV-1a/xorshift32·게임 RNG 소비 0.
- [x] **MOD-4 API 바인딩([2.455](docs/dotnet-canon-2455-20261225.md) 완료).** E1471 [적합성 자료](shared/modding/v0/conformance/README.md)와 E1477 보강을 포함한 이벤트·조회·명령을 DN Client/Core에 잇는다(명령은 원본 입력 큐 경유, R6 실제 소비자 선행). 완료 기준: 공통 적합성 시험 모드가 DN과 webpj에서 같은 결과를 낸다. 아래 셋이 닫히면 체크한다.
  - [x] **MOD-4a 조회/사건/세션([2.455](docs/dotnet-canon-2455-20261225.md) 완료).** 완료 기준: 실제 World/Player/Brain/선택/시계의 사본 조회와 sessionStart→결과→tick·종료 순서, 수명 확인. [DN-MODSP-1](#user-reports-20261210)을 함께 닫는다.
  - [x] **MOD-4b 실제 입력 장벽([2.455](docs/dotnet-canon-2455-20261225.md) 완료).** 완료 기준: 공통 7명령을 원래 FIFO로 예약하고 직접 SP/HP/기술/생산 호출 0, 늦은 입력 폐기.
  - [x] **MOD-4c 양쪽 적합성/off([2.455](docs/dotnet-canon-2455-20261225.md) 완료).** 완료 기준: 같은 패키지의 WB/DN 값·순서·로그·RNG/수학 대조와 모드 꺼짐의 덤프/화면·원래 FIFO 불변.
- [x] **MOD-5 모드 관리·멀티플레이([2.459](docs/dotnet-canon-2459-20261225.md) 완료).** Options의 모드 목록·켜기/끄기(기본 꺼짐), 오류 시 그 모드만 끔, LAN 참가자 모드 목록·해시 일치. 기준은 WB E1483 [관리 화면/저장 경계](docs/webpj-mod-options-20261128.md)와 CP1408~1429다. 완료 기준: 실제 GUI의 켜기·끄기·오류 격리·교체 경합·초기화와 해시 불일치 접속 거부. 아래 열 세부가 닫히면 체크한다.
  - [x] **MOD-5a1 저장/원문 동일성([2.455](docs/dotnet-canon-2455-20261225.md) 완료).** 완료 기준: 사용자 루트 Mods/Saves에만 원자 쓰기, 설치/교체는 꺼짐·다음 세션 적용.
  - [x] **MOD-5a2 관리 UI/초기화([2.456](docs/dotnet-canon-2456-20261225.md) 완료).** 완료 기준: 메인/게임 Options의 목록·가져오기·켜기/끄기·교체·삭제·마지막 오류를 지원 언어로 잇고 Reset All에 포함.
  - [x] **MOD-5a3 실제 GUI 관문([2.457](docs/dotnet-canon-2457-20261225.md) 완료).** 완료 기준: DN 배포 사본에서 실제 파일 선택기·한글 경로·오류 격리·초기화와 설치 자산 불변 해시.
  - [x] **MOD-5b1 LAN 구성([2.457](docs/dotnet-canon-2457-20261225.md) 완료).** 완료 기준: 활성 ID·정확 버전·패키지/신뢰 런타임 SHA256의 정규 wire와 네 불일치(list/version/content/runtime) 검사.
  - [x] **MOD-5b2 입장/로비([2.457](docs/dotnet-canon-2457-20261225.md) 완료).** 완료 기준: 최초 Native 프레임 앞의 별도 preface 합의와 불일치 때 Native receiver/guest 0.
  - [x] **MOD-5b3 실제 전투 실행([2.457](docs/dotnet-canon-2457-20261225.md) 완료).** 완료 기준: 참가자별 로컬 입력 VM·게임 RNG 추가 소비 0, 실제 입력으로 공유 월드/SP 비교.
  - [x] **MOD-5b4a 복구 자료([2.458](docs/dotnet-canon-2458-20261225.md) 완료).** 완료 기준: Native 976B 저장과 별도 자료의 세대·digest 결합과 손상/외래 구성 거부.
  - [x] **MOD-5b4b 거래/실제 복구([2.458](docs/dotnet-canon-2458-20261225.md) 완료).** 완료 기준: 실제 Native 열기 전 guard·늦은 저장/부분 실패 처리와 새 프로세스 기존 ID 복구·손상 부팅 거부.
  - [x] **MOD-5b5 최종 실제 TCP([2.459](docs/dotnet-canon-2459-20261225.md) 완료, cpppj·elecpj 두 상대).** 완료 기준: DN 실제 상대 봇으로 MOD/off·기존 ID 복구/서버 인수·네 불일치·관리 교체/삭제 검증. 새 ID 중도 참가는 추가하지 않는다.
  - [x] **MOD-5c 배포/인계([2.459](docs/dotnet-canon-2459-20261225.md) 완료).** 완료 기준: DN ZIP에 네이티브 DLL·신뢰 API/수학/Acorn·전체 고지(172상류)·예제·한/영 안내를 넣고 한글 경로 압축 해제본으로 확인. CPP ZIP 성공을 DN 배포 성공으로 세지 않는다.

초기 native Math 교체 제안은 최종 CP1401과 같은 `stdlib-fdlibm-js-v0` 신뢰 JS 번들 주입으로 구체화한다. float32/오차 허용으로 binary64 대조를 대신하지 않는다. INFO는 경고/오류 전까지 메모리 보관이다. 제작자 안내와 DN 배포에 이 정책을 명시한다. CP-MOD-5 최종 [배포1429](docs/exe/cpp-mod-distribution-1429-20261130.md)는 CPP 검증이며 DN은 위 관문을 별도로 수행한다.

<a id="dotnet-resolution-1280"></a>

### 3.2 4·8차 해상도 — 1280 기본 상한과 FSR 출력(구현, 배포판 확인 남음)

DN-RES-1 표시/논리 크기 분리·DN-RES-2 실제 FSR 장치(`OpenGlFsrPresenter`, AMD EASU→RCAS)·DN-RES-3 메뉴와 실제 변경(`SETSIZE`)은 2.321, DN-RES-4 조합 검증은 2.322에서 닫았다(개발 빌드). 2.362·2.368부터 FSR·AA는 선택한 그래픽 API(Vulkan/DirectX 12, 복구 시 OpenGL)의 셰이더로 그리며, 새 배포 ZIP의 해상도 19종을 실제 시계로 확인했다(2.363 DirectX 12·2.369 Vulkan). 기본 7행, 장치 준비에 성공하면 FSR 12행(1920·2560·3840 폭 × 네 화면비, 입력은 같은 화면비의 1280)을 더한다. 준비에 실패하거나 `NETSTORM_NO_GPU=1`이면 7행만 보이고 큰 저장값은 1280으로 복구한다. 논리 크기가 달라지는 변경은 메인 메뉴에서 저장 뒤 다시 실행하고 미션 중에는 안내만 한다. 배포 ZIP은 [DN-ZIP-06](#user-reports-20261220), 물리 모니터·4K·Windows 11/ARM은 [DN-V5·V6](#verify-bundles)다. [공통 정책](docs/resolution-policy-1280-20261128.md) · [2.321](docs/dotnet-canon-2321-20261219.md) · [2.322](docs/dotnet-canon-2322-20261219.md)

<a id="dotnet-output-frame-quality"></a>

### 3.3 R9 출력 프레임 — 기본/향상(구현, 배포판 확인 남음)

DN-FR-1 설정(`frameQuality`)·DN-FR-2 논리/표시 분리(같은 입력의 1-1 600프레임 상태·논리 화면 일치)는 2.317, DN-FR-3 영상/장면 이력·즉시 출력과 DN-FR-4 조합 검증은 2.322에서 닫았다. 논리 프레임은 75로 고정이고 향상은 완성 화면의 중간 그림을 만들어 두 번 표시한다(`FrameInterpolation`·`ClientHostGame.FrameOutput.cs`). 하드웨어 커서는 보간 그림에 합성하지 않는다(cpppj는 합성). 큰 화면의 빠른 이동에서는 향상의 표시 주기가 늦어질 수 있다(2.322 측정표). [공통 계약](LEFT_JOBS.md#output-frame-quality) · [2.317](docs/dotnet-canon-2317-20261219.md)

<a id="dotnet-language-expansion"></a>

### 3.4 R8 13차 언어 확장 — 배포판 전체 글자·일본어 글꼴 선택·문장 검수 남음

DN-LANG-1 자료 대응은 완료다. 공통 자료 `assets/lang/`를 그대로 쓰고 별도 번역을 만들지 않는다. 2.316에서 6개 언어의 선택·저장·재실행·전환과 메인 메뉴·Campaign·브리핑·도움말·튜토리얼 안내(독일어·일본어)를 이었고, 개발 빌드·고정 시각에서 세 화면비로 봤다. 행별 번역 대조는 하지 않아 배포판에서 옵션 메뉴의 누락이 나왔다(2.354에서 고쳐 2.370·2.387에서 다섯 언어를 대조했다). [공통 계획](LEFT_JOBS.md#language-expansion) · [2.316](docs/dotnet-canon-2316-20261219.md)

공통1506 독일어 종료 2건·1507 한국어 LAN 27문구·1508 사제·신전 우클릭 `View Netstorm Knowledge`의 다섯 언어는 공통 표로 빌드/배포에 들어간다(별도 번역 사본 없음). 2.379에서 배포 ZIP의 언어 파일 220개가 `assets/lang`과 바이트 일치했고, 2.377에서 1-1 사제·신전 메뉴의 한국어가 cpppj와 같았다. 나머지 언어와 LAN 문구의 화면 소비는 DN-LANG-2·DN-ZIP-01에서 본다. [후속 목록](docs/cpp-recent-changes-handoff-20261221.md#runtime) · [1508 근거](docs/language-knowledge-menu-1508-20261221.md)

- [x] **DN-LANG-2 공통 번역 자산 적용(2.316에서 닫았다가 2026-12-20 제보로 다시 엶, DN-ZIP-01이 닫혀 2026-12-25 체크).** 완료 기준: 11.01 추가 UI를 포함해 메뉴/Tell·미션·도움말에 영어가 남지 않거나 영어 대체의 이유가 기록된다. DN-OPTTR-1은 2.387에서 닫혔고 [DN-ZIP-01](#user-reports-20261220)이 닫히면 체크한다.
- [ ] **DN-LANG-3 일본어 글꼴 선택(사용자 결정).** DN은 비트맵 글꼴만 읽어 갈무리11로 일본어를 표시한다. 완료 기준: 갈무리11 유지로 확정하거나, Noto Sans JP를 쓰기로 하면 윤곽선 판독기를 더하고 외부 `fonts/`에 배치한다.
- [ ] **DN-LANG-4 사람 문장 검수(사용자).** 완료 기준: 5개 번역 언어의 검수 결과를 반영한다. LAN 전용 문구 27개의 4개 언어 번역(E2807)은 공통 자료에 있다.

<a id="dotnet-dlss"></a>

### 3.5 16차 DLSS 4.5·FSR 3.1 도입 검토 및 가능 시 적용 — DN-DLSS-1~3·DN-FSR31-1~2(2026-12-22 AGENTS 반영)

**기준.** AGENTS.md dotnetpj 16차의 최신 문구(`8737b7835`·`fd46f9e00`·`d8598ed8a`)에 따라 **DLSS 4.5와 FSR 3.1을 각각 도입 검토하고 가능하면 적용**한다. 참고 자료는 [NVIDIA DLSS](https://github.com/NVIDIA/DLSS)와 [AMD FidelityFX SDK](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK)다. 도입이 가능하면 메인 메뉴 Options에 "업스케일링 방법"(FSR/DLSS, 기본 FSR)을 추가하고 업스케일링이 동작하는 1280 초과 해상도에서 선택한 방식을 적용한다. DLSS 프레임 보간은 쓰지 않으며 DLSS를 쓸 수 없는 환경에서는 항목 자체를 숨기고 FSR을 기본 선택한다. **그래픽 모드(Vulkan/DirectX 12) 선택과는 별도**이며, 선택한 API의 실제 지원 여부로 업스케일러 지원도 재판정한다. 8차 FSR 1.0 구현을 FSR 3.1 완료로 세지 않는다. dotnetpj 전용·후순위 요구이고 2026-12-01의 별도 착수 지시 대기를 유지한다. 검토·구현은 아직 하지 않았다([계획](docs/dotnet-graphics-plan-20261222.md)). 선행인 DN-GFX-4~8(Vulkan·DirectX 12 출력)은 2.369에서 끝났다.

- [ ] **DN-DLSS-1 도입 가능성 검토.** [DN-GFX-4~8](#dotnet-graphics-api)의 Vulkan 우선·DX12 통합 결과와 DLSS 4.5 SDK의 API별 GPU/드라이버 요구·라이선스/재배포 조건, 현재 8비트 합성 화면이 필요한 입력 자료를 제공할 수 있는지 대조한다. 완료 기준: API별 도입 가능/불가와 근거를 기록하고 불가면 보고 후 DLSS 구현을 진행하지 않는다. DLSS 판정이 FSR 3.1의 별도 판정을 대신하지 않는다.
- [ ] **DN-FSR31-1 FSR 3.1 도입 가능성 검토.** FidelityFX SDK의 Vulkan/DX12별 지원 조건·라이선스/재배포·모션 벡터/깊이/시간 정보 등 필요한 입력과 현재 렌더러의 제공 가능성을 조사한다. 완료 기준: API별 가능/불가·자료 확보 방안·FSR 1.0 호환/대체 정책을 기록함. 프레임 생성은 이번 계획에 포함하지 않는다.
- [ ] **DN-FSR31-2 FSR 3.1 적용·검증·배포.** 가능 판정 뒤 실제 업스케일링 출력을 연결한다. 완료 기준: API/GPU별 출력·해상도/화면비·FSR 기본 선택·저장/재실행·기존 FSR 1.0 경로와의 관계·배포 파일/고지를 확인함. 불가 판정이면 근거와 FSR 1.0 유지 범위를 기록하고 구현 완료로 세지 않는다.
- [ ] **DN-DLSS-2 업스케일링 방법 선택.** 도입 가능한 FSR 출력과 같은 경계에 DLSS를 붙이고 Options "업스케일링 방법"(FSR 기본)·저장/재실행·1280 초과에서만 동작·DLSS 프레임 보간 미사용·DLSS 미지원 환경 항목 전체 숨김·FSR 기본 선택을 연결한다. 완료 기준: 선택한 그래픽 API별 지원/미지원 환경에서 노출·선택·저장 복구가 계약대로 동작하고 그래픽 모드 선택과 독립적으로 유지됨.
- [ ] **DN-DLSS-3 검증·배포.** 완료 기준: 실제 GPU의 API별 출력·레터박스·입력 역변환·resize/수명 확인, 배포 ZIP의 DLSS 런타임/라이선스 고지, 인계·로컬 커밋. FSR 3.1 결과는 DN-FSR31-2에 별도로 기록하며 물리 GPU 확인은 사용자 확인으로 남긴다.

<a id="dotnet-asset-upscaling"></a>

### 3.6 17차 이미지 업스케일링 도구·18차 향상된 에셋 — DN-UPTOOL-1~5·DN-ENH-1~5(2026-12-22 AGENTS 반영)

**기준.** AGENTS.md `d8598ed8a`. 17차는 18차를 위한 **도구**이고 게임 콘텐츠가 아니므로 게임 배포 ZIP에 넣지 않으며, `Netstorm.exe` 외 실행 파일이라 사용법을 따로 문서화한다. 18차는 실행 중 확대가 아니라 **에셋 자체를 업스케일링한 묶음**을 만들고, 원본 에셋과 함께 배포해 메인 메뉴 → Options **「향상된 에셋 사용」**으로 고른다. **18차는 elecpj에도 포함되고 webpj에는 포함되지 않는다.** elecpj는 DN이 만든 같은 묶음을 쓰므로 묶음 형식과 `options.cfg` 키를 DN·EL 공용으로 정한다(Windows에서 세 판본이 같은 `Saves\options.cfg`를 쓴다). 설계 선택지·위험·완료 기준 전문은 [계획](docs/enhanced-assets-plan-20261222.md)에 있다. 도구는 2.382~2.386에서 만들었고(DN-UPTOOL-1~3·5, 4는 비교 시트까지) 향상 자산 묶음·제품 코드는 D-ENH-1 결정 뒤에 만든다.

**출발점.** 그리기는 원본처럼 8비트 색 번호 논리 화면(최대 1280 폭)이므로 향상 에셋의 차이는 표시가 논리보다 클 때(FSR 1920/2560/3840·전체화면 확대·고DPI)만 보인다. 대상은 `_shapes.shp`(유닛·건물·효과, 소유자/생산/미리보기 색·그림자·hotspot), 지형·섬 무늬, GIF 34개·COL 32개, 커서, 리소스·메타 그림이며 글꼴은 기본 제외다. CP1442 타이틀 RGB(`MenuTitleColor`, 8비트 재양자화는 색 띠로 기각)가 RGB 층과 UI 가림 마스크의 선례다. 방식은 (가) 색 번호 보존 픽셀아트 확대, (나) 로컬 AI 확대 후 RGB, (다) AI 결과의 색 번호 범위 제한 재양자화를 비교하며 기준 배율은 2배다. HJOW-Athlon의 `extracted/title-upscale-1442/realesrgan/`(Git 제외)을 재사용하고, 새 도구·모델 내려받기는 사용자 확인 뒤에 한다. 16차 DLSS/FSR 3.1과는 별도이며 FSR 1.0 출력과의 결합은 DN-ENH-2에서 정한다.

- [x] **DN-UPTOOL-1 자산 인벤토리·방식/형식 설계(2.382).** 셰이프 블록 116·그림 프레임 3,692(서로 다른 3,241)·특수 91·GIF 34·커서 18, 묶음 `assets/enhanced/pack-2x/`·키 `enhancedAssets`를 정했다. [설계](docs/enhanced-assets-design-20261222.md) · [2.382](docs/dotnet-canon-2382-20261222.md)
- [x] **DN-UPTOOL-2 도구 골격·1배 왕복(2.385).** `dotnetpj/tools/nsupscale`가 셰이프 3,692·GIF 34·커서 18을 `pack`·`verify`로 1배 묶음에 옮긴다. 원본 해독과 픽셀 동일, 두 번 생성 비트 동일, manifest SHA 검사. 게임·배포 ZIP은 참조하지 않는다. [2.385](docs/dotnet-canon-2385-20261222.md)
- [x] **DN-UPTOOL-3 업스케일 방식 구현(2.386).** 결정적 `nearest`·`epx`·`mmpx`(MIT 고지)와 로컬 Real-ESRGAN 어댑터(셰이프는 모양 MMPX·색은 원본 둘레 색 번호). 단위 검사·두 번 생성 비트 동일·좌표 2배·색 출처 검사, AI는 도구·모델 SHA 기록. [2.386](docs/dotnet-canon-2386-20261223.md)
- [x] **DN-UPTOOL-4 비교 시트·채택 결정. 완료(2026-12-24 [채택 기록](#user-decisions-20261224): 유닛·건물·GIF는 AI, 지형·정보창 초상은 MMPX).** 비교 시트는 만들었다(2.386, [실제 표시 크기](docs/dn-uptool-evidence/sheet.png)·[3배 확대](docs/dn-uptool-evidence/sheet-zoom.png), 열: 지금 화면·EPX·MMPX·AI).
- [x] **DN-UPTOOL-5 사용법 문서·검사(2.386).** [사용법](docs/dotnet-upscale-usage.md), 도구 검사 13/13, 새 배포 ZIP 1,629항목에 도구·AI 모델 없음.
- [x] **DN-ENH-1 향상 자산 묶음 생성·검수(2.453 완료).** `assets/enhanced/pack-2x` 57 MB, 누락 0, 수작업 보정 없음, 보통 파일로 커밋. [기록](docs/dotnet-canon-2453-20261225.md). 원 기준: 채택 방식의 전체 묶음과 manifest 전 항목 SHA, 대상 목록 대비 누락 0, 수작업 보정 목록, 크기 기록과 보관 방식 확정(D-ENH-4), `assets/enhanced/README.md` 출처 갱신. 묶음이 나오면 EL-14-02에 알린다.
- [x] **DN-ENH-2 월드 표시 합성층(2.452 완료).** 논리 화면과 나란히 두 배 색 번호 층을 두고, 논리 색이 달라진 칸만 원본을 키워 쓴다. 1-1 전투·화면 이동에서 어긋남·잔상 없음, Vulkan·DX12+AA·OpenGL+출력 프레임 향상 동작, 합성 중앙값 5~6ms(GPU 합성은 필요 없음). 건설 중·연소는 그동안 원본 크기다(DN-ENH-3에서 판단). [기록](docs/dotnet-canon-2452-20261225.md). 원 기준: 논리 8비트 화면(입력·판정·캡처 기준)은 그대로 두고 표시용 N배 층에 셰이프·지형·효과·그림자·소유자 색을 그린다. 완료 기준: 꺼짐 픽셀 동일, 켜짐의 대표 미션 누락·어긋남 0(1배 화면 N배 확대와 위치 대조), 부분 갱신·출력 프레임 향상·FSR/AA·Vulkan/DX12 조합 동작, 성능 측정(p50/p95)과 GPU 합성 필요 판정.
- [x] **DN-ENH-3 UI·GIF·커서·메타 그림(2.453 완료).** 메인 메뉴·Options·브리핑·미션 화면은 대조했다. 메타맵·전체화면 커서·승리 그림의 실제 창 대조는 DN-ENH-5로 넘긴다. 원 기준: 메인 메뉴·Options·브리핑·미션 HUD·메타맵의 켜짐/꺼짐 캡처 대조와 Gump 가림 처리.
- [x] **DN-ENH-4 「향상된 에셋 사용」 옵션(2.453 완료).** 6개 언어 문구(공통 `assets/lang/`)·공용 키 저장·기본값(D-ENH-2)·적용 시점·묶음 없음/손상 시 원본 복구와 7차 로그·Reset All. 완료 기준: 집중 검사와 실제 창의 켜기/끄기·재실행 유지·초기화, cpppj 실행 뒤 키 보존.
- [x] **DN-ENH-5 회귀·배포(2026-12-25 완료, [기록](docs/dotnet-canon-2453-20261225.md#distribution)).** 배포 ZIP 254 MB, 압축 해제본의 끔/켬·메타맵·전체화면 커서 확인. 정기 전체 회귀는 [정기 기준](#regression-next)대로 2.455 뒤에 돈다. 승리 그림의 실제 창 대조는 최종 미션 완주가 필요해 사용자 확인으로 남긴다. 원 기준: 꺼짐의 L2/L4a 기존 기준 불변, 34경로 켜짐 진입 무오류, 배포 ZIP에 원본·향상 묶음·출처/고지 포함(도구·AI 모델 미포함), 압축 해제본의 두 상태 확인과 크기 기록. 다른 GPU·4K 육안은 [DN-V5·V6](#verify-bundles)에 둔다.

<a id="resync-scope"></a><a id="cpppj-requests"></a><a id="dotnet-inventory"></a>

## 4. cpppj 동기화와 이식 목록

<a id="cpp-recent-1546"></a>

**2026-12-21 CPP1483~1546 후속 반영(다음 착수 기준).** [공통 변경표/해시/검사 계약](docs/cpp-recent-changes-handoff-20261221.md)을 읽고 최신 CPP1546 실행 기준과 기존 PORT_MAP 행 base/과거 L2 자료를 구분한다. CPP 5,494/5,494 성공을 DN 결과로 합산하지 않는다. 다음 항목은 계획 등록이며 기존 작업과 같은 단위에서 함께 마감한다.

- [x] **DN-CP1546-1 최근 변경 인벤토리·제품 반영(2.379).** 난이도1493·한일 굵기1495·TYPE 단가1525·공통 번역1506~1508·시작 후보1504·건설1514·메타1512/1519·Drop1522·복구/방송1526~1528·HP1529를 묶음별로 판정했다([판정 표](docs/dotnet-canon-2379-20261222.md)). 아래 CP1518 수정 불필요 판정과 DN2.320 후보 제외는 보존한다. 실제 화면·두 참가자 확인은 각 판정의 -02 ID에 남는다.
- [x] **DN-CP1546-2 검사/수명 계약 재대조(셋 모두 완료, 2.465).** [CPP1530~1544](docs/cpp-recent-changes-handoff-20261221.md#tests)를 Core/Client/Assets의 대응 검사와 실제 결선에 대조한다. C++ 전용 주소/오류 문구를 복사하지 않고 DN의 부분 효과/거부 위치·기존 fixture를 유지하며, DN2.338 마나 등 이미 있는 기능은 중복 구현하지 않는다. 아래 셋이 닫히면 체크한다.
  - [x] **DN-CP1546-2-01 CPP1530~1544 정적 대조(2.379).** 제품 코드 차이 없음. 마나 그림 별칭의 제품 전용 적용 검사(`HostTextPictureTests`)를 보강했다. [2.379](docs/dotnet-canon-2379-20261222.md)
  - [x] **DN-CP1546-2-02 1531 연속 미션의 이전 서버 종료 통지([2.465](docs/dotnet-canon-2465-20261225.md)).** 1-1→1-2→1-3을 한 세션에서 이어 cpppj와 같은 화면을 확인했다. 이전 통지로 멈추지 않는다. 앞 미션의 안내 창이 남아 다음 미션을 막던 것은 고쳤다. 원 기준: 정적 대조로 정하지 못했다(2.379). 완료 기준: 실제 연속 미션 진행([DN-V3](#verify-bundles))에서 이전 서버 종료 통지가 다음 로그인 전에 소비되는지 관찰해 기록하고, cpppj와 다르면 고친다.
  - [x] **DN-CP1546-2-03 1534 Dais 저장 레코드·윈드 타워 우클릭 검사.** 2.390에서 더했다. 윈드 타워는 확정 배치의 방향·면·네 방향 방어를 잇고, 우클릭 회전과 완공은 기존 검사가 맡는다. [2.390](docs/dotnet-canon-2390-20261223.md)
- [x] **DN-CP1546-3 새 배포본·서버·비교 기준 검증.** 메뉴/언어의 화면 소비는 [DN-OPTTR-1·DN-ZIP-01](#user-reports-20261220), 정기 전체는 [DN-V1](#verify-bundles)에서 본다.
  - [x] **DN-CP1546-3-01 배포본 동봉 자료·서버·통신 의미.** 동봉 `R.exe`의 SHA-256이 CPP1546의 `351afa8e…`와 같고 외장 `fonts/`로 한일이 표시됐다(2.357 ZIP). 일반 TYPE 두 파일의 포함·바이트 일치와 압축 해제본의 생산 자금 경계 6경우·정확 차감(2.365, 자동화 입력·고정 시각), 언어 파일 220개의 `assets/lang` 바이트 일치(2.379)를 봤다. 0x2e 지급 억제 전달과 BYTE HP는 별도 검사로 확인했다(2.376·2.372). [2.357](docs/dotnet-canon-2357-20261222.md) · [2.365](docs/dotnet-canon-2365-20261222.md) · [2.379](docs/dotnet-canon-2379-20261222.md)
  - [x] **DN-CP1546-3-02 새 L2/화면 비교.** cpp 제품·시드·시계·옵션을 기록하고 34경로를 새로 수집했다. [2.468](docs/dotnet-canon-2468-20261225.md)

<a id="cpp-stage3-1568"></a>

**2026-12-24 CPP1560~1568 3차 목표 마감 전달(사용자 요청으로 등록).** CPP 제품 1566/11.01, 최신 ZIP 1568(2,138항목, `R.exe` SHA-256 `dfec0d4a…`), 기본 전체 회귀 1567 5,531/5,531. [3차 최종 감사](docs/testing/cpp-stage3-audit-1568-20261224.md). 1560·1561(직접 서버 IP·포트)은 DN 2.439 [DN-MPIP-1](#mp-server-ip)로 끝났다. 나머지:

- [x] **DN-CP1562-1 R 원격 참가자 수락(`rootAllowRemoteConnections`). 완료(2026-12-24): [서버 사용법](docs/dotnet-server-usage.md)에 운영자 설정·직접 접속·선택 창을 적었고, `package-dotnetpj.ps1`이 기본으로 쓰는 `cpppj/build/bin/Release/R.exe`의 SHA-256이 CPP1568 `dfec0d4a…`와 같다(다음 DN ZIP에 그대로 들어간다).** 서버 쪽 설정이며 DN은 cpppj `R.exe`를 동봉하므로 코드 이식은 없다. 할 일: 다음 DN 배포 ZIP에 CPP1568 `R.exe`(SHA-256 `dfec0d4a…`)가 들어가는지 확인하고, DN 사용법·외부 접속 문서에 서버 운영자용 설정(`d/user.cfg` `rootAllowRemoteConnections=1`, 기본 0)을 [CPP 실행법](docs/exe/cpp-remote-root-server-1562-20261224.md)과 같게 적는다. 클라이언트의 직접 접속 원격 허용은 2.439에서 끝났다.
- [x] **DN-CP1563-1 메타→전투 초기 Login 경합. 완료(2.443, 단위 시험): 27h 비서버 접두·TCP 수신 장벽·배정 상대 판정을 옮겼다. 실제 두 클라이언트 시작 교차는 두 PC로 남김. [2.443](docs/dotnet-canon-2443-20261224.md)** CPP는 (1) 27h 수신(원문 `004a7800`)의 첫 분기 "server0이면 보낸 연결을 닫고 반환"을 Login 조회 앞에 복원했고, (2) 11.01 전송 수정으로 좌석에 배정된 상대의 완성 27h 프레임을 실제 State7 설치까지 같은 TCP 입력 버퍼에 최대 5초 보관한다(미배정·다른 패킷·다른 모드는 보관 안 함, 기한 뒤 원래 판단). 메타 33에 Login 객체가 없을 때 "고정 Login 수신의 실제 현재 Login 미연결"로 끝나던 것과, 1Ah/1Bh 전환 통지보다 상대 27h가 먼저 와 상대가 메인으로 돌아가던 것을 막는다. 할 일: DN `ClientNativeBattleStarting`·고정 Login 수신·`LocalTcpTransport`에 같은 두 가지가 있는지 대조해 옮기고, DN↔elecpj·DN↔cpp 메타 전투 시작 교차로 양끝 시작 완료(타이머 0·복구 저장 허용·64h 수신)를 확인한다. [1563](docs/testing/cpp-meta-login-race-1563-20261224.md)
- [x] **(2.444 결선, [2.460](docs/dotnet-canon-2460-20261225.md)에서 cpppj 상대 실제 LAN 희생 확인 — 의식·기술 획득·상대 사망 안내. rank·`NewRank`는 단위 시험만) DN-CP1564-1 LAN 희생 Dais 훅(공통 [CM-DAIS-MP-2](LEFT_JOBS.md)의 DN 몫, [R6-05](#r6-05)).** DN `HostSession.cs`의 `MultiplayerStatus`·`LocalSpecial`은 아직 던지는 기본값이다. CPP 값: `multiplayerStatus` = `BattleGate.TeamFinished()` 0/1(원문 `00448fd0`), 사망 안내는 로컬 `MultiplayerPriestDead(현재 owner 색, 현재 이름, TeamFinished)`·제삼자 `MultiplayerOtherPriestDead(원래 색, 원래 이름, 현재 색, 현재 이름)`(색 `~` 코드는 Player 번호 하위 BYTE), `localSpecial(0)` = 원문 `0044fa00` 전체(Core+4 rank 증가·최대값 제한 → Chat 랭크 접두 → 기술 부모 flags14 내용물 제거와 기본 기술 4개(133/71/128 + subscriber%3의 75/76/77) 생성 → `NewRank(rank+1)` Tell → snapshot → 복구 저장, 비영 인수는 rank/접두까지). 완료 기준: 단위 시험과, 가능하면 DN↔cpp/elecpj LAN에서 준비한 희생(CPP `test-prepare-lan-sacrifice` 방식)으로 주최 rank·NewRank·상대 사망 Warning·Fort/복구 Core 일치. [1564](docs/exe/cpp-dais-multiplayer-1564-20261224.md)·[1565](docs/testing/cpp-lan-sacrifice-1565-20261224.md)
- [x] **DN-CP1565-1 경고 공장의 종류 허용 목록. 완료(2.442, 이식 없음): `HostWarningMessages`는 생성자에 바로 넘긴다.** CPP는 Warning 공장의 오래된 별도 허용 목록이 게임 완료 안내 kind10을 막아 양쪽 종료1이 났고, 공장이 생성자의 지원 종류 검사에 위임하도록 고쳤다. DN `MessageGump`는 6/8/10을 지원하며 별도 공장 목록은 찾지 못했다(2026-12-24 grep). 할 일: `HostWarningMessages`·`MessageBoard` 경로에 6/8/10을 막는 다른 관문이 없는지 확인하는 시험 한 건.
- [x] **DN-CP1566-1 전투 메시지 kind 12~15. 완료(2.442): [2.442](docs/dotnet-canon-2442-20261224.md).** DN `MessageGump`는 1~11·16~18만 만든다(12~15는 "다른 원본 메시지 종류의 생성 분기 미복원" 예외). CPP 원문: 12 `~E~rYour island is under attack!`·13 `~E~rYour units are under attack!`·14 `~E~rA Spell was collected `(끝 공백 포함) 각 10초·Idle, 15 Cheated(경고음 뒤 현재 Player 색 `brwumylo`·번역 뒤 현재 이름, 기한 0·Idle 없음). CD10.72는 1~11 유지. [1566](docs/testing/cpp-message-kinds-1566-20261224.md)
- 1567(대기실 시험의 예약 포트 회피)·1568(최종 감사·ZIP)은 DN 코드 이식 대상이 아니다. 1568 감사표의 "사용자 확인" 범위(실물 두 PC LAN·공인 WAN·자연 포획/희생/승리)는 DN도 같다.

<a id="cpp-end-1557"></a>

**2026-12-24 CPP1549~1557 종료 전달(cpppj 목표 마감, [CPP 종료 전달 목록](LEFT_JOBS.md#cpp-end-handoff)에서 옮겨 등록).** CPP 최종 제품은 1555/11.01, 최신 ZIP은 1557(2,138항목, 개인 fort 제외)·기본 CTest 1556 5,503/5,503이다. CPP 실행·검사를 DN 결과로 세지 않는다. CP1547·1548은 위 [DN-CP1547-1·DN-CP1548-1](#dn-cp1547-1)(2.405·2.406), CP1555 NetstormHQ 안내 삭제는 DN 2.401이 먼저 같은 정책으로 끝냈다(추가 작업 없음).

- [x] <a id="dn-cp1549-1"></a>**DN-CP1549-1 메타 master 상실(-1)의 참가자 주소 읽기(R11).** CPP1549는 State33이 `FindMetaBattleMaster`에서 -1을 받은 뒤 캐시 변경 분기의 `ConnectMaster`가 `Participant(UINT32_MAX)`를 읽어 종료하던 것을, 읽기와 접속만 생략하고 네 캐시/통지 갱신·pending/게임 연결1~9 정리·다음33 예약은 유지하도록 고쳤다(11.01 의도적 차이). DN `ClientMetaPeerState.cs`도 master=-1을 연결 변경 분기에서 참조한다. 완료 기준: 같은 방어와 집중 검사(master 없음 반복 대기·새 master 복구·자기 master 전환), 실제 두 참가자 master 이탈에서 종료0([DN-V4](#verify-bundles)). [CPP 근거](docs/testing/cpp-meta-master-loss-1549-20261223.md)
  - [x] **DN-CP1549-1-01 -1 방어와 집중 검사(2.407).** `master >= 0`일 때만 접속하고 정리·캐시·다음33은 유지한다. 부재 대기·반복 대기·새 master 복구를 6/6으로 고정했다. [2.407](docs/dotnet-canon-2407-20261224.md)
  - [x] **DN-CP1549-1-02 실제 master 이탈.** 두 참가자 링에서 방장이 나가면 남은 참가자가 다음 방장이 되고 둘 다 종료 코드 0이다. [2.467](docs/dotnet-canon-2467-20261225.md)
- [x] **DN-CP1550-1 메뉴 서식 끝 단독 %(CPP1550).** DN 2.392에 같은 교정이 있다(CPP 종료 전달 확인). 실제 전투 옵션 메뉴 열기는 DN-V4에서 함께 본다. [CPP 근거](docs/testing/cpp-menu-percent-1550-20261223.md)
- [x] <a id="dn-cp1551-1"></a>**DN-CP1551-1 전투 결과 Continue(`GoMultiplayer,1`) 결선(R11). 이미 완료(2026-12-24 판정): DN은 2.393에서 `DialogScriptCommands`에 `gomultiplayer`·`connect` → `0x020000c4`를 넣었고(CPP1551보다 먼저), 2.397부터 y1~6이 LAN 선택·대기실로 가며 실제 두 참가자 실행에서 무승부 → Continue → 선택 창 → 두 번째 전투를 확인했다([2.393](docs/dotnet-canon-2393-20261223.md)·[2.397](docs/dotnet-canon-2397-20261223.md)).** CPP1551은 `BattleOver1`~`6`의 `GoMultiplayer,1`이 이름 조회기에 없어 Continue가 창만 닫던 것을, 별칭을 Options Connect와 같은 `0x020000c4`(인자 1 → 11.01 Local TCP/IP Battle 선택)로 이었다(원본 PE 전역 VA 0x542a04 = 0x020000c4). 완료 기준: DN 명령 이름 표의 `GoMultiplayer` 유무를 판정하고 없으면 같은 별칭을 잇고, 실제 퇴각 결과 Continue → LAN 선택 화면을 확인한다(DN-V4). [CPP 근거](docs/testing/cpp-result-continue-1551-20261223.md)
- [x] <a id="dn-cp1552-1"></a>**DN-CP1552-1 배포 ZIP의 개인 프로필 fort 제외([DN-ZIP](#user-reports-20261220)). 완료(2.408): 게임 ZIP 제외 목록에 넣고 새 ZIP 1,628항목에 없음·빈 사용자 루트 Multiplayer → `Player Name?`·`Unnamed` 확인. [2.408](docs/dotnet-canon-2408-20261224.md)** CPP1552는 `d/MyOnlineGame.fort`(원본 개발자 개인 이름/ID)를 배포에서 뺐다. DN 소스 배포(`package-source-dotnetpj.ps1`)는 이미 제외하지만 게임 ZIP(`package-dotnetpj.ps1`)은 `game-data/d`를 통째로 담는다. 완료 기준: 게임 ZIP에서 제외·검증 목록 금지, 빈 사용자 루트로 압축 해제본 Multiplayer → `Player Name?` 입력과 이름/ID 생성 확인(원본 자료는 보존). [CPP 근거](docs/testing/cpp-profile-package-1552-20261223.md)
- [x] <a id="dn-cp1553-1"></a>**DN-CP1553-1·DN-CP1554-1 공통 번역 변경의 DN 소비 확인([DN-V7](#verify-bundles)). 완료(2.408): 스커미시 시작 브리핑 언어화·비영어 BOM(`EncodeScript`)을 넣고, 배포 ZIP 한국어 실행에서 캠페인 안내 두 줄·브리핑 `스커미시`/`인공지능 수: 1`/`시작`·시작 뒤 진행, `xlat.french`의 `Volume 1~5`를 확인했다. 한일 `×`는 2.387에서 이미 정상. 다른 네 언어 브리핑 화면은 단위 시험(바이트·되읽기)만. [2.408](docs/dotnet-canon-2408-20261224.md)** CPP1553은 프랑스어 음량 `Tome 1~5`를 `Volume 1~5`로(`assets/lang/french/*`·`european-overrides.json`), CPP1554는 한국어 캠페인 안내를 `플레이할 부분을<br>선택하세요.` 두 줄로(`assets/lang/korean/d/tell.korean`·`offical6.korean`), 스커미시 시작의 제목/AI 수/Go!를 6언어 번역 대상으로(공통 설정 화면 title/countLine/start 재사용·선택 언어를 대본 생성기에 전달·비영어 대본 UTF-8 BOM 판독), 한일 해상도 `×`를 외장 글꼴 U+00D7로 바꿨다. 완료 기준: DN 최신 빌드/배포 ZIP이 새 공통 자산을 읽어 프랑스어 음량·한국어 캠페인 안내 두 줄을 표시하고, DN 스커미시 시작 화면이 6언어로 같은 문구·BOM 판독·명령 보존을 따르며(대본 생성기 언어 전달 판정), 한일 해상도 `×`가 물음표가 아님을 본다. [CPP1553](docs/testing/cpp-volume-1553-20261224.md) · [CPP1554](docs/testing/cpp-language-display-1554-20261224.md)

- **CP1518 메타→전투 Core 대여 판정.** `HostSession.PlayerRecords.cs`의 AdoptCurrent는 같은 Player를 빌리며 Core를 재선택하지 않고 `HostSession.GeneralBattle.cs`에도 Player1 고정 검사가 없어 CPP1518의 잘못된 검사와 같은 수정 대상은 없다. NULL Core는 실제 Login 복원까지 보존한다. CPP 실제 두 Client 통과를 DN 실행 검증으로 세지 않으며 기존 R11 잔여·PORT_MAP 기준선을 유지한다. [CPP 근거](docs/testing/cpp-native-core-1518-20261221.md)

- [x] **DN-CP1514-1 건설 표시의 Form 생성 전 실패 정리.** **완료(2.373): Form 생성 전 실패 객체는 `SquidProcessHost.DiscardUnattached`로 Kernel 소유권만 반납해 원래 예외를 돌려주고 다음 생성이 같은 표시 칸을 쓴다.** 재현 검사(수정 전 실패)와 관련 243/243 통과. [2.373](docs/dotnet-canon-2373-20261222.md) · [원인·CPP 검증](docs/testing/cpp-construction-cleanup-1514-20261221.md)

- **현행 기준.** CPP 제품 1548/11.01(2026-12-23 1547 자기 서버 루프백 접속·1548 검색 진행창 수명, [DN-CP1547-1·DN-CP1548-1](#dn-cp1547-1))·최신 CPP ZIP1546(2,139항목, EXE·`R.exe`·ZIP의 SHA-256은 [최근 변경 인계](docs/cpp-recent-changes-handoff-20261221.md) 머리). DN 이식 기준1323/오라클1322를 임의로 올리지 않는다. 커밋된 CPP 소스와 해당 fixture/검사를 실제 소비자 단위로 대조한 뒤에만 PORT_MAP base를 올린다. 새 base는 대조한 CPP 파일의 마지막 변경 커밋(40자)이다.
- **재집계(2026-12-23, 제품 2.404).** PORT_MAP 3,344줄(주석 17)/자료 3,327행(port 2,278·L1 670·session 379, 지난 정리보다 +16행·제거 0)·고유 base 877개 모두 commit이다. 인벤토리(`python -X utf8 tools/port_inventory.py`)는 CPP 1,278단위/175,995줄 중 DN 대응 1,067단위/158,618줄, 미대응 211단위/17,377줄이다(미대응의 큰 몫은 루트 서버 56단위·호스트/플랫폼 25단위·모딩·MCP). 대응 행이 있으면 파일 전체를 대응으로 세므로 완료 수가 아니다. 2.381~2.404의 새 C# 14파일 가운데 9파일은 행이 있고 5파일은 행도 단위 문서의 DN 전용 사유도 없다([DN-PMAP-4](#dn-pmap-4)).
- **CPP 변경 재대조 대기.** 고유 base별 일괄 diff에서 **769행/CPP 177파일**에 차이가 남는다(2026-12-22 755행/175파일, 2026-12-20 630행/164파일). 2026-12-22 뒤 늘어난 몫은 CPP1547의 `MetaConnectionRuntime.cpp`(DN 11행, [DN-CP1547-1](#dn-cp1547-1))·CPP1548의 `UberGump.cpp`(DN 2행, [DN-CP1548-1](#dn-cp1547-1))와 2.399의 `ModLanAdmission.h` 행 base([DN-PMAP-4](#dn-pmap-4))다. CP1483~1529 변경 가운데 DN에 필요한 반영은 DN-CP1546-1(2.379)에서 판정했다. 큰 파일은 `RawCampaignSession.cpp` 181행·`ClientMain.cpp` 70행·`UberGump.cpp` 45행·`RawSurfaceStorage.cpp` 33행·`RawMenuControls.cpp` 30행·`RawCampaignSession.h` 28행·`ClientMain.h` 26행·`ClientCampaignTransport.cpp` 20행이다. 등록과 기능 반영 완료는 다른 판정이다. 해당 소비자를 옮길 때 대조하고 base를 올린다.
- [x] <a id="dn-pmap-1"></a>**DN-PMAP-2 대응표 등록 누락 7파일(2.364, DN-PMAP-1은 2.182 완료).** DN 고유 2파일(`HostSession.MissionRequests.cs`·`HostRestartArguments.cs`)을 뺀 5계열을 등록하고 `CppPortMapTests` 3/3을 통과했다. [2.364](docs/dotnet-canon-2364-20261222.md)
- [x] <a id="dn-pmap-3"></a>**DN-PMAP-3 새 그래픽 출력 파일의 대응표 판정.** 두 파일은 `GpuPresenter.cpp`의 출력 순서와 상수를 옮긴 것이라 `PORT_MAP.tsv`에 `port` 행을 등록했다. [2.390](docs/dotnet-canon-2390-20261223.md)
- [x] <a id="dn-pmap-4"></a>**DN-PMAP-4 2.381~2.404 대응표 보완(2026-12-23 정리에서 발견). 완료(2.410): 누락 4파일 행 6개·`ModLanAdmission.h` base `eabbe0df2`·`RetiredSiteText` 두 행(CP1555가 같은 정책을 뒤에 추가), `CppPortMapTests` 3/3([2.410](docs/dotnet-canon-2410-20261224.md)).** [행 등록 규칙](#port-map-registration)에 어긋난 것: ① cpppj를 옮겼다고 주석에 적었는데 행이 없는 4파일 — `Netstorm.Client/Gump/NativeBattleTypeAliases.cs`(2.392, `client/RawCampaignSession.cpp`의 `MetaMenuType`), `Netstorm.Client/Host/HostSession.BattleCompletion.cs`·`Netstorm.Game/ClientHostGame.BattleCompletion.cs`(2.394, `client/UberGump.cpp`의 `PollBattleCompletion`·`RawCampaignSession.cpp`의 `RejectDraw`), `Netstorm.Game/ClientHostGame.AutoDemo.cs`(2.391, `client/MainMenuActivity.cpp`의 큐 인자). ② `ModLanAdmission.h` 행의 base `681b10719`가 그 파일의 마지막 변경 `eabbe0df2`가 아니다(2.399). ③ cpppj에 대응 코드가 없는 `Netstorm.Assets/RetiredSiteText.cs`(2.401)의 DN 전용 사유가 단위 문서에 없다. 완료 기준: ①은 옮긴 cpp마다 행을 더하거나 옮긴 코드가 없으면 사유를 적고, ②는 실제 대조 뒤 base를 고치고, ③은 사유를 다음 단위 문서에 적으며, `CppPortMapTests`를 통과한다.
- [x] <a id="dn-pmap-5"></a>**DN-PMAP-5 대응표에 없는 cpppj 파일 대조(2.470에서 발견, 2.471 완료).** 대응표에 83행을 더했고, `root/`(R.exe)를 뺀 나머지는 옮기지 않은 이유를 [2.471 문서](docs/dotnet-canon-2471-20261225.md)의 표에 적었다. 찾은 누락(창 닫기 저장 -01, 10초 주기 저장 -03, 받는 곳이 없는 명령 -04, 화면 전환·언어 변경 -05, 잠긴 옵션 파일 -06)은 모두 고쳤다.
  - [ ] **DN-PMAP-5-02 [보류] 제작자용 명령.** `MakeAi`(0x020000b7), 객체·프로세스 덤프, 화면 연속 저장, `TakeScreenShot`·`URL`·`CreateHelpList`·`JoinTestBattle` 등은 DN에 받는 본체가 없다. 출하 자료와 정상 플레이에서 쓰지 않으므로 필요해질 때 옮긴다.

| CPP 변경/요구 | DN 판정과 다음 소비자 |
| --- | --- |
| 1328~1330·1363~1375·1380·1382~1386·1389~1394·1435~1449 | 추가 요구·도움말·가격·해상도/FSR·출력 프레임·언어·메뉴 타이틀·Edit 이관·아크 스파이어·Surrounded reader 모두 반영. LAN 몫은 [0.1 R11 목록](#now) |
| 1345 확장 AI 이름31BYTE | 30자 이름의 NUL 처리는 2.320에서 고쳤다. 그 밖의 소비자는 언어 무관 후속 |
| 1396~1431 모딩/LAN·제작 안내 | [MOD](#dotnet-modding) 완료(2.454~2.459) |
| 1428 MP Players 네 장치·메뉴 보고 UTF-8 | `RawCampaignSession.cpp` rank/level/rankPicture/format·`RawMenuControls.cpp` MenuReportText를 재반영 후보로 유지([DN-V4](#verify-bundles)에서 확인) |
| 1446~1447·1456 UDP 공유·compact 지연 복제·메타 | [DN-CP1447-1](#now) 남음. 서버는 cpppj Release `R.exe`를 동봉한다(2.350) |
| 1450~1456 길게 누르기 | [DN-LPRC-4](#long-press-right-click) 남음 |
| 1458~1462 제보 후속·1464~1465 생산 덱 | 완료([DN-DECKCOL-1c](#dn-deck-columns) 2.465) |
| <a id="dn-cp1467-1468"></a>1467~1471 현재 권한·모드 | 2.197 완료(`RawMotionCurrentAuthorityTests`, DN에 같은 결함 없음) |
| 1472 시작 화면·로딩 그림·Edit 장부 이동 | 장부 이동(`EditorCatalogLedger`, DN-CP1472-1a·1b)과 로딩 화면 판정(DN-CP1472-2)은 2.213~2.214 완료, 로딩 화면 대조(DN-START-LOAD-1)는 2.465 완료 |
| 1473~1479 최종 엔딩·멀티 취소 복귀 | 2.284·2.334 완료(`FinalCampaignEnding.cs`·`ClientHostGame.FinalEnding.cs`) |
| 다음 확인 | `sh3_n_2`·`tnron51` 시작 섬 후보(2.320, cpppj 재현 미확인)는 cpppj에도 있는 공통 문제다 |

- [x] <a id="dn-cp1472"></a><a id="dn-start-load-1"></a>**DN-START-LOAD-1 시작 로딩 화면의 대조([2.465](docs/dotnet-canon-2465-20261225.md)).** 창이 늦게 떠서 로딩 화면이 보이지 않던 것을 고쳤다. 그림은 cpppj와 0픽셀, 글자는 획 다듬기만 다르고 전체화면에서도 나온다. 2.325에서 구현했다(검정 바탕 가운데 RT_BITMAP147 두루마리, 우하단 `Loading`/`Please Wait`, 1024×768 한국어 확인). 완료 기준: 원본·cpppj 캡처와 픽셀 대조, 전체화면 표시 확인, `Program`이 창을 만들기 전 자료를 읽는 구간의 판정. 글자는 Windows GDI로 그려 다른 OS에서는 그림만 나온다(R10). [2.325](docs/dotnet-canon-2325-20261219.md)
- **재집계 방법.** 신규 C#의 행 누락은 `git diff --name-only --diff-filter=A <지난 정리 커밋> HEAD -- 'dotnetpj/src/*.cs'`를 PORT_MAP csharp 열과 대조한다. base 종류는 `git cat-file --batch-check`, 미갱신 행은 고유 base마다 `git diff --name-only <base> HEAD -- cpppj`를 한 번씩 돌려 맞춘다(행별 merge-base보다 빠르다).
- **자료/전달.** CPP 자동 플레이의 관전/실행 경계는 [검사 안내](docs/testing/cpp-autoplay-test-guide.md)를 따른다.

<a id="verify-levels"></a><a id="user-checks"></a><a id="dotnet-constraints"></a><a id="07-계속-유효한-결정제약"></a><a id="dotnet-commands"></a><a id="dotnet-ops"></a>

## 5. 검증과 작업 규칙

- **L1** 원본 x86 fixture, **L2** 시작 상태 덤프, **L3** 고정 시계·입력열 뒤 상태 해시, **L4a** 논리 화면 픽셀, **L4b** 소리 시점·곡 선택, **L5** 자연 완주·저장·재실행. 파일 이식·집중 검사·실제 세션 결선·전체 일치를 각각 기록하고 실행 근거에 SHA·시드·고정 시각·프레임·스크립트·옵션을 남긴다.
- **고정 시각과 일반 실행을 구별해 적는다(2026-12-20).** `--fixed-frame-ms`만으로 확인하고 "동작한다"고 쓰지 않는다. 시각·시간 초과·네트워크가 걸린 경로는 옵션 없는 일반 실행으로도 한 번 확인하고, 단위 문서와 보고에 어느 쪽으로 확인했는지 적는다. **"완료"라고 쓰려면 빌드(개발/배포 ZIP)·언어·입력(자동화/실제)·시계를 함께 적고**, 보지 않은 형태는 남은 일로 둔다. 자동화 키는 입력 큐에 바로 들어가 실제 키보드 경로를 확인하지 못한다(2026-12-20 배포판 단축키 제보, [확인 범위](#verify-scope)). (2.340~2.352를 고정 시각으로만 확인해 일반 실행의 서버 검색 결함을 2.353에서야 찾았다.)
- **결선은 제품 호출자로 확인한다.** 본체와 시험이 있어도 제품에서 부르는 곳이 없거나 개발용 경로만 확인한 전례가 많다(2.285·2.297·2.335·2.337·2.341). 결선 단위는 `git grep`으로 제품 호출자를 확인하고 메뉴로 시작한 실제 미션에서 본다.
- **사용자 확인.** L5와 전체 화면/청취·다른 PC·별도 PC 간 LAN은 사용자 확인 범위다. 검사 범위는 [0.1 사용자 검사 범위](#user-test-scope), 창 실행은 AGENTS.md의 명시 확인·예외 PC 규칙을 따른다. [공통 실행 범위](LEFT_JOBS.md#rules-verify)
- **공통 기능 경계.** CHEAT 메뉴는 Edit에서만 표시한다. 연녹색 직사각형 분석은 보류다. 폐기된 인터넷 master/root·검증·ping/진단은 비활성 상태를 유지한다. [공통 계약](LEFT_JOBS.md#rules-verify)
- **오라클과 자료.** `cpppj/build/bin/Release/Netstorm.exe`를 PowerShell에서 빌드한다. 실행은 `extracted/dotnet-oracle-data/` 사본과 분리한 사용자 루트로 하고 `originals/` 해시를 전후 확인한다. `l2_compare.py`는 `--capture` 없이 실행하면 출력 폴더의 옛 덤프를 비교하므로 주의한다(2.328).
- **검사 명령.** `dotnet build dotnetpj/Netstorm.sln -c Release`, `dotnet test dotnetpj/Netstorm.sln -c Release`, `python -X utf8 dotnetpj/tools/cpp_sync.py`를 쓴다. fixture는 사본 없이 한 소비자 프로젝트에 링크하고 `cpp_sync.py --update --add`로 매니페스트에 등록한다. 정기 전체(약 16분 + 빌드)는 도구 포그라운드 제한(600초)을 넘으므로 Git Bash에서 `dotnet test dotnetpj/Netstorm.sln -c Release --artifacts-path extracted/dotnet-NNNN-full-artifacts -m:1 -p:UseSharedCompilation=false --logger "trx;LogFilePrefix=dotnet-NNNN-full" > extracted/dotnet-NNNN-full.log 2>&1`을 백그라운드로 실행하고 Assets·Core·Client 세 결과 줄을 확인한다. 실행 중에는 소스를 바꾸지 않는다(2.242 실패 전례). [L2 도구](docs/dotnet-l2-batch-20261114.md) · [L4a 도구](dotnetpj/tools/l4a_compare.ps1) · [덤프 형식](docs/exe/cpp-session-state-dump-20261109.md)
- **검사 전용 실행 옵션.** `--fixed-frame-ms`·`--fixed-unix-seconds`·`--frames`·`--ui-script`(`script-command` 포함, 2.284)·`--ui-report`·`--mute-audio`·`--test-ally-ai`(2.311)·`--test-start-sp`(2.365)·`--test-peer-port`(2.384)·`--ui-follow`(2.393, 실행 중 계속 읽는 자동 입력, 2.404부터 객체 메뉴 행 `#row:N`)·`--log-crash-test`. 그래픽 진단 환경 변수는 `NETSTORM_GFX_DIAG=1`·`NETSTORM_GFX_FAIL=vulkan,directx12`(2.368)다. 한 PC에서 두 클라이언트를 띄우는 제약은 [서버 사용법](docs/dotnet-server-usage.md)에 있다.
- <a id="regression-next"></a>**정기 회귀 단일 기준(이 줄만 갱신).** 마지막 실행은 **2.471**(`98d31bd07`, 2026-12-25 HJOW-Athlon, Assets 400·Upscale 15·Core 4,970·Client 6,279, 합계 **11,664·실패 1**. 낡은 시험 `CommonPostDestroyRoutesViaEmit`이라 고치고 그 클래스만 재실행해 통과. 음향 하드웨어 2건 미실행, [2.472](docs/dotnet-canon-2472-20261225.md)). 그 앞은 2.467(`f95a8db28`, 2026-12-25 HJOW-Athlon, Assets 400·Upscale 15·Core 4,934·Client 6,257, 합계 **11,606·실패 1**. 새 fixture `move-dialog-x86.tsv`의 목록 등록 누락이라 등록하고 그 시험만 재실행해 통과. 음향 하드웨어 2건 미실행). 2.465 집중 시험에서 이름을 모르던 간헐 실패는 다시 나오지 않았다. 정기 주기는 4단위이며 다음 예정은 **2.475** 뒤다. 그 앞은 2.463(2026-12-25 HJOW-Athlon, Assets 400·Upscale 15·Core 4,934·Client 6,252, 합계 **11,601·실패 0**, 음향 하드웨어 2건 미실행), 2.459( Assets 400·Upscale 15·Core 4,930·Client 6,225, 합계 11,570·실패 2, 두 건은 대응표 기준값과 시험 쪽 문제라 고쳐 그 시험만 재실행해 통과, 음향 하드웨어 2건 미실행, [기록](docs/dotnet-canon-2460-20261225.md)). 2.455(11,550, [기록](docs/dotnet-canon-2456-20261225.md))와 2.451(11,444·실패 0, [기록](docs/dotnet-canon-2452-20261225.md))이다. 아래 2.448의 실패 4건(HJOW-X3D)은 이 PC에서 재현되지 않았다. 앞선 기록: 사용자 요청으로 제품2.448 직후(원래 예정된 2.448~2.451 정기 묶음보다 일찍)2026-12-24 HJOW-X3D에서 실행했다. Release `dotnet build` 종료0·경고139. 전체 `dotnet test` TRX: Assets400/400·Upscale13/13·Core4918/4921(3실패)·Client6085/6086(1실패, 음향 하드웨어 사례2건 미실행), 합계 등록11422·실행11420·통과11416·실패4. Core UDP3사례와 Client 메타 전송1사례는 분리 재실행에서도 모두 재현(exit1); 원인은 확정하지 않았다. Git Bash 백그라운드 래퍼에서 전체 dotnet 프로세스 종료 코드는 회수되지 않았지만 프로젝트별 TRX는 보존되어 실패4를 확인했다. 소스 변경은 없다. [2.449 회귀 결과](docs/dotnet-regression-2449-20261224.md)·[JSON](docs/dotnet-regression-2449-20261224-results.json). 마지막 전체 성공은 **2.447**(11,418·실패0). 그 앞 확정은 **2.443**(`d10627dff`, 11,379)·**2.439**(11,372). 그 전: **2.435**(`42510ae06`, 11,336·636초). 2.432~2.435(test-object 오프셋·+12 WORD, LAN 애시드 포획·다리 붕괴 설치) 뒤 실행했다. 그 앞 확정은 2.431(11,336)·2.429(11,335)이다.
- <a id="dn-iso-1"></a>**시험의 사용자 폴더 격리(DN-ISO-1, 2.195 완료).** Client 시험은 `TestUserDataDefaults`가 `NETSTORM_USER_DATA`가 비었을 때만 임시 폴더로 고정하고, 사용자 데이터를 쓰는 하네스는 `EditorTempRoot(isolateUserData: true)`를 쓴다. 새 시험도 실제 `%USERPROFILE%\Saved Games\Netstorm`에 쓰지 않게 하고 정기 회귀마다 전후 불변을 확인한다. [2.195](docs/dotnet-canon-2195-20261216.md)
- <a id="port-map-registration"></a>**새 C# 파일의 PORT_MAP 행 등록(2026-12-08 사용자 결정).** cpppj 코드를 옮긴 새 C# 파일을 만들면 같은 단위에서 그 파일이 옮긴 cpppj 원본(.cpp/.h)마다 `dotnetpj/PORT_MAP.tsv`에 `cpp`·`C#`·`base`·`상태` 행을 반드시 등록한다. 같은 cpp가 다른 C# 파일 행으로 이미 있어도 "기존 행 공유"로 대신하지 않는다. `cpp_sync.py --ports`는 cpppj가 바뀐 뒤 다시 대조할 대상을 C# 파일 단위로 알려 주므로, 행이 없는 파일은 cpppj 수정이 있어도 그 경고에서 빠진다(예: `ClientHostGame.MetaPick.cs`가 옮긴 `ClientMetaPointerInput.cpp`의 `Pick`). base는 실제로 대조한 cpp의 마지막 변경 커밋 40자(`git log -1 --format=%H -- <cpp>`)로 하고 floor나 그보다 앞선 커밋을 쓰지 않는다. 표가 정렬돼 있지 않아 `--ports-add`(표 전체 재정렬)는 쓰지 않고 파일 끝에 LF로 덧붙인다. 커밋 전 `dotnet test dotnetpj/tests/Netstorm.Core.Tests -c Release --filter FullyQualifiedName~CppPortMapTests`를 통과시키고, 단위 문서의 PORT_MAP 항목에 추가한 행을 적는다. cpppj 코드를 옮기지 않은 순수 DN 기반 파일은 행이 필요 없으며 그 이유를 단위 문서에 적는다.
- **착수·보호·커밋.** AGENTS.md·해당 인계·git status/log를 확인하고 자기 파일만 `YYYYMMDD-NN DN 요약`으로 로컬 커밋한다(번호는 그날 전체 최대+1). push하지 않는다. AGENTS·원본/CD·README 개요·기존 fixture와 다른 채팅 변경을 보호한다. 새 코드/문서는 UTF-8, 코드 주석은 AGENTS 범위의 설명/사용법을 한국어로 쓴다.
- **이 문서를 갱신하는 법.** 재개 지점·표·남은 체크·검증 단일 기준만 고친다. **단위가 끝날 때마다 본문에 문단을 덧붙이지 말고** 해당 항목의 완료/남음을 고치고 0.1 완료 묶음 표의 마지막 행 범위를 넓힌다(2026-12-17 뒤 148커밋, 2026-12-20 뒤 27단위, 2026-12-22 뒤 머리 둘째 문단에 2.384~2.404 연쇄가 쌓였다). 다른 판본(CP 등)이 DN 항목을 더할 때도 문서 머리가 아니라 해당 절의 체크 목록에 평면 ID로 넣는다(2026-12-23 CP1547 항목은 머리에 붙었다). 체크 목록은 상위 → 작업 항목 두 단계와 설명 한 단계까지, 새 항목은 `<상위 ID>-NN`으로 적고 이미 쓴 ID인지 먼저 찾는다. 일부 하위 완료를 R4/R5 전체 마감으로 세지 않는다. 정리 시 원문 전문을 old에 보관하고 `git ls-files --eol`로 줄바꿈을 실측한다(2026-12-23: 본문 저장소·작업 트리 LF, old 저장소 LF·작업 트리 CRLF).

<a id="regression-audit-0640"></a>

### 5.1 0.640 회귀 지연과 실패 점검

0.640의 데이터 경로와 검사 기록 누적 병목은 해소했다. 과거 기록은 [0.732 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732) 5.1절이며 현행 결과는 [단일 기준](#regression-next)만 따른다.

<a id="dotnet-done-index"></a><a id="dotnet-unit-records"></a><a id="dotnet-archive-log"></a>

## 6. 완료 기록과 보관

**2026-12-23 문서 정리(제품 2.404·CP1547 기준, 사용자 요청).** 정리 직전 전문을 [2.404 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261223-through-2404)에 보존했다. 지난 정리(`a0ce7407a`) 뒤 커밋 89건(DN 26: 2.381~2.404 단위 24·정기 회귀 기록 2, CM 9, CP 2(1547·1548), WB 46, 형식 밖 6: AGENTS 5·프롬프트 1)이 있었다. AGENTS.md는 5번 바뀌었다(MCP 둘째 이유·소스 배포 스크립트·NetstormHQ 2·elecpj 19차). 문서만 고쳤고 제품 변경·빌드·게임 실행·회귀는 없다.

- **줄인 것.** 머리 둘째 문단의 2.384~2.404 연쇄, 0.1 R11 목록의 끝난 항목(DN-CP1500-1·DN-MP-02·05·08·11·13, "완료:" 줄로), 0.14의 [x] 세부(DN-OPTTR-1-01~04·DN-OBJPOS-1·DN-ESC-1·DN-POPUP-1), 0.15의 DN-AUDIT·DN-GFX-1~7 줄, 1.1의 RU-3a 두 줄, [x] 항목의 완료 기준 원문(R7-01·DN-SRCPKG-1). 원문은 보관본에 있다.
- **맞춘 것.** 머리·0절 표(설정·표시, 로컬 멀티플레이)·확인 범위 표, 1절 R3·R6·R7·R8·R11 행과 3절 4·6·13·17·18행의 끝난 DN-OPTTR-1·DN-ZIP-02·17차 도구, 다음 제품 단위 번호(2.404 → 2.405), CPP 비교 기준(1546 → 1548), 0.1 CPP 대조의 끝난 DN-CP1546-2-03, DN-V4·V7의 선행 조건, 3.4 머리글, 3.6의 "도구 없음", 4절 재집계, 5절 검사 전용 옵션(`--ui-follow`)과 정기 회귀 차례, 3절 머리의 2026-12-23 AGENTS 반영 표시, DN-HQ-1의 남은 화면(→ DN-ZIP-01).
- **[x]로 바꾼 것.** DN-MP-02-03(elecpj 교차: WB EL-9-87 [x]·2.404, 남은 안내 판정은 DN-MP-03-01로 옮김), DN-MP-05(세부 -01·H-1f3a3b3e3 모두 [x]), DN-CP1500-1(세부 -01·-02 모두 [x]).
- **나눈 것·새 항목.** DN-MP-03을 -01(`… is present` 지속)·-02(접속 형태별 안내)로 나눴고, DN-MP-14(게임 포트 사용 중 종료, 2.398 관찰)·DN-PMAP-4(대응표 보완)를 등록했다. CP1547 커밋이 문서 머리에 붙인 DN-CP1547-1은 0.1 R11 목록으로 옮겼고, CP1548이 [CPP 종료 전달 목록](LEFT_JOBS.md#cpp-end-handoff)에만 적은 DN 확인을 DN-CP1548-1로 등록했다. 자율 순서를 1~10번으로 다시 매겼다(정기 회귀 → 대응표 → R11 → DN-ZIP → 17·18차 → …).

| 범위 | 판정/찾을 곳 |
| --- | --- |
| 1.034~1.953 | [1.775](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261205-through-1775)·[1.806](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261206-through-1806)·[1.811](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261206-through-1811)·[1.858](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261207-through-1858)·[1.902](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261208-through-1902)·[1.951](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261208-through-1951)·[1.953](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261209-through-1953) 보관본 |
| 1.954~2.194 | [2.003](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261211-through-2003)·[2.003·CP1465](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261212-through-2003-cp1465)·[2.045](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261213-through-2045)·[2.152](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261214-through-2152)·[2.181](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261215-through-2181)·[2.194](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261215-through-2194)·[2.194·CP1471](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261216-through-2194-cp1471) 보관본 |
| 2.195~2.212 | [2.212·CP1472 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261217-through-2212-cp1472) |
| 2.213~2.353 | [2.353·CP1479 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261220-through-2353-cp1479) 머리·0.1 표와 `docs/dotnet-canon-2213~2353-*`(2.242는 2.243·2.247에, 2.318~2.319는 2.320에 적혀 있다) |
| 2.354~2.380 | [2.380·CP1546 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261222-through-2380-cp1546) 머리·0.14·0.15와 `docs/dotnet-canon-2354~2380-*`(2.358~2.360은 `docs/dotnet-audit-*`, 2.361·2.367은 `docs/dotnet-gfx-*`) |
| 2.381~2.404 | [2.404 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261223-through-2404) 머리·0.1과 `docs/dotnet-canon-2381~2404-*`(2.395의 정기 회귀 확정은 단위 문서 없이 인계 기록 `5c9fa092f`뿐) |
| 정기 회귀 | 2.214~2.282는 4단위마다(2.242만 실패 뒤 2.246에서 확정), 그 뒤 2.322·2.383·2.390·2.395(확정)와 2.399(1건 실패). 2.323~2.382 사이에는 없었다. 실행별 수치는 단위 문서, 다음 시점은 [5절](#regression-next)만 갱신한다 |

**이전 이관 색인.** 전체 보관본은 [old 문서 머리](LEFT_JOBS.dotnetpj.old.md)에 날짜/범위별로 연결돼 있다. 아래는 외부 문서의 기존 링크를 보존하는 앵커이며 같은 이름의 상세는 보관본에서 찾는다.
<a id="018-단위-기록--r0-4-네-번째-묶음-사제-panic기도와-회복-허용-2026-10-28-hjow-athlon"></a><a id="dotnet-current-plan-20261022"></a><a id="legacy-dotnet-031"></a><a id="legacy-dotnet-032"></a><a id="legacy-dotnet-033"></a><a id="legacy-dotnet-038"></a><a id="legacy-dotnet-039"></a><a id="legacy-dotnet-040"></a><a id="legacy-dotnet-041"></a><a id="legacy-dotnet-042"></a><a id="legacy-dotnet-043"></a><a id="legacy-dotnet-044"></a><a id="legacy-dotnet-045"></a><a id="legacy-dotnet-046"></a><a id="legacy-dotnet-047"></a><a id="legacy-dotnet-048"></a><a id="legacy-dotnet-049"></a><a id="legacy-dotnet-050"></a><a id="legacy-dotnet-052"></a><a id="legacy-dotnet-053"></a><a id="legacy-dotnet-055"></a><a id="legacy-dotnet-056"></a><a id="legacy-dotnet-057"></a><a id="legacy-dotnet-058"></a><a id="legacy-dotnet-059"></a><a id="legacy-dotnet-064"></a><a id="legacy-dotnet-065"></a><a id="legacy-dotnet-066"></a><a id="legacy-dotnet-067"></a><a id="legacy-dotnet-068"></a><a id="legacy-dotnet-069"></a><a id="legacy-dotnet-070"></a><a id="legacy-dotnet-071"></a><a id="legacy-dotnet-072"></a><a id="legacy-dotnet-073"></a><a id="legacy-dotnet-074"></a><a id="legacy-dotnet-075"></a><a id="legacy-dotnet-077"></a><a id="legacy-dotnet-078"></a><a id="legacy-dotnet-079"></a><a id="legacy-dotnet-080"></a><a id="legacy-dotnet-082"></a><a id="legacy-dotnet-083"></a><a id="legacy-dotnet-084"></a><a id="legacy-dotnet-088"></a><a id="legacy-dotnet-092"></a><a id="legacy-dotnet-093"></a><a id="legacy-dotnet-094"></a><a id="legacy-dotnet-096"></a><a id="legacy-dotnet-097"></a><a id="legacy-dotnet-098"></a><a id="legacy-dotnet-099"></a><a id="legacy-dotnet-100"></a><a id="legacy-dotnet-101"></a><a id="legacy-dotnet-102"></a><a id="legacy-dotnet-103"></a><a id="legacy-dotnet-104"></a><a id="legacy-dotnet-105"></a><a id="legacy-dotnet-106"></a><a id="legacy-dotnet-107"></a><a id="legacy-dotnet-history"></a><a id="sid-session-plan"></a>
