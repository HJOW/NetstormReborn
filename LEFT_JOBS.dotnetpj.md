# LEFT_JOBS.dotnetpj — 현행 상태와 남은 작업

**2026-11-30 사용자 goal 진행 · 제품1.305 · R4 2/8 · R5 2/5 · 아직 플레이 불가 · 다음 순서: [0.1](#now) 1번 H-1f1~g → H-2 → H-3 → R5-4c3c → R5-4c4 → R5-4d → R5-3 → R5-5 → R6 · 정기1.304(8,357통과·실패0·음향2미실행), 정기 이후1/4·다음1.308 · L2 1.175 0/34 · fixture572/PORT_MAP2,227행 · cpppj 제품1428·ZIP1431(DN 이식 기준1323 유지; MOD 계획 동기화1430) · DN 미구현 후속: 튜토리얼 안내 DN-TUT-1~4·해상도/FSR DN-RES-1~4·출력 프레임 DN-FR-1~4·6개 언어 DN-LANG-1~4·모딩 MOD-2~5**

현행 인계는 이 문서가 기준이다. 정리 직전 전문과 1.230~1.274에 쌓인 문장(0절 검사 기준선 이력·단위별 bullet 5개, 0.1의 H-1 완료 연쇄·재개 이력, 요약표의 큰 셀)은 [1.274 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)에, 1.080~1.229의 단위·중지 기록 문단은 [1.229 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229)에, 1.079까지는 [1.079/중단 기록 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)에 보존했다. 단위 근거는 `docs/dotnet-canon-0NNN-*.md`·`docs/dotnet-canon-1NNN-*.md`(1.215는 [사용자 후속](docs/game-user-followups-20261128.md), 1.216은 [해상도 계획](docs/dotnet-resolution-1280-plan-20261128.md)), 이전 보관본은 [6절](#dotnet-archive-log)을 따른다. cpppj·공통은 [LEFT_JOBS.md](LEFT_JOBS.md), 웹은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)가 기준이다.

<a id="dotnet-overview"></a>

## 0. 현재 상태와 다음 작업

| 경로 | 실행·플레이 | 원본과의 동일성 |
| --- | --- | --- |
| 유일한 실행 경로 `Netstorm.Game` (`Netstorm.exe`) + 내부 `Netstorm.Client` | 0.807에서 구 근사 실행기를 제거하고 직역 호스트가 이름을 승계했다. 기본 실행은 타이틀 그림 뒤 메인 메뉴로 부팅하고(1.250), 인트로 영상을 감지하면 생기는 메뉴 Intro 단추가 배포에 든 영어·독일어 SMK를 재생한다(1.251). 타이틀·메뉴·도움말·Options·Credits·캠페인 선택·Edit 목록과 이름 창이 동작한다. 개발용 `--mission <키> --handle <이름>`으로 일반31미션의 시작 상태 일부를 조립한다. 미션 화면은 카메라·타일·HUD 일부를 연결했고 일반 객체 kind 0(1.147)·타일 묶음(1.150)·건설 표시 kind 3(1.152)을 공통 출력기에 제출한다. 다리/메타 전용 그림·상태 효과·나머지 HUD·입력·규칙과 메뉴↔미션의 원문 State 부모([H](#now))는 미완료여서 아직 플레이 불가다. | 1024×768 메뉴 **12장면**의 논리 BMP가 cpppj와 바이트 일치했다(0.381~0.388). L2는 **0/34**(데모 3경로 DN 진입은 0.998에서 연결해 34경로 모두 대조)이다. 미션 진입 L4a는 `thewarbegins` 100프레임 89.0096% 불일치(1.076)이며, 1.148의 다른 75프레임 비교는 CPP와 32,836/786,432픽셀 차이다. 1.177의 별도 40프레임은 31,214픽셀 차이다. 두 조건은 별도 관측이고 L3·L4b·L5는 미착수다. 마지막1.305까지 대표3경로 f90 덤프(1.173 기준)와 1-1 여섯 논리 화면(1.189 기준)은 바뀌지 않았다(1.238 이후 단위 문서의 반복 확인). |

- **검사 기준선.** 마지막 정기1.304의 최초 전체는 Assets383·Core4,318·Client3,656 합계8,357통과·실패0이다. Client 결과 행 NotExecuted2는 Windows 음향 opt-in이며 통과로 세지 않는다. 정기 이후1/4·다음1.308이다. 실제 일반/Editor 신규·기존 네 checkpoint의 현재 피해 전역/사제 피격 준비·정상 복귀/반납도1.305에서 통과했고 NativeLoaded는 false다. 대표3미션 각120프레임 종료0/FATAL0·f90은1.173·여섯 화면은1.189와 바이트 일치, 최종 공유 DLL 일치·originals1,392파일/CD 영상2파일 불변이다. 최초 Release 오류0·집중 Core38/Client32건이 통과했다([근거](docs/dotnet-canon-1304-20261130.md)). 정기 뒤1.305는 최초 Release 오류0·Core27통과, Client 최초11통과/준비 입력5실패→교정16통과이며 대표3경로/최종 보호 해시·DLL이 통과했다([근거](docs/dotnet-canon-1305-20261130.md)). 이전 정기1.300의 최초8,314통과·등록1실패와 목록 재배치 뒤 관련12재검증 통과는 [당시 근거](docs/dotnet-canon-1300-20261130.md)에 유지하며 무실패로 바꾸지 않는다.
- **L2 기준선.** 1.175의 현행 34경로(31미션·3데모) 68회 진입/대기는 모두 종료0·오류0, 원본 1,392파일은 전후 불변이다. 전체 행 일치 0/34이며 일반31경로는 cpp_only997·dn_only21, 공통 SID 101,731개 중 소유자 일치 97,413개·전체 슬롯 일치 76,643개다. 이전 0.998의 소유자 일치 90,434개·슬롯 일치 72,783개보다 늘었으나 CPP 실행본도 달라 단일 변경의 효과로 단정하지 않는다. 34경로 모두 같은 90프레임의 게임 시각은 서로 다르며, 이 수집은 동일 게임 시각의 L2 동등성을 검증하지 않는다. 1.176은 1-1 한 시점의 게임 시각만 정렬했으며 양쪽 시작·진행 상태 정렬과 전체 M1은 여전히 미완료다. [1.175](docs/dotnet-canon-1175-20261128.md) · [시각 경로](docs/dotnet-canon-1173-20261128.md) · [0.998](docs/dotnet-canon-0998-20261125.md) · [격차 분석](docs/dotnet-l2-0606-20261117.md)

<a id="now"></a><a id="09-바로-다음-작업"></a><a id="r4-board"></a>

### 0.1 재개 순서와 최근 완료 요약

<a id="dotnet-pause-1274-20261129"></a>

**현재 작업(2026-11-30).** H-1f1b의 실제 여섯 게임 장치가 다음 순서다. 현재83VT 피격 분배와 실제 피해 전역/Player AI 통지·사제 피격은1.303~1.305에서 준비했다. 다음은 실제 일반 피격의 가상 방어·삭제/연소·섬 경고 UI와 건설 Form 끝 시각/표시를 같은 Session 분배기에 합성하고, 같은 Devastation owner의 플레어/대상 검색/효과 수신을 Native 정기에 연결하는 일이다. 현재 프레임은 기존 RiftFrameCodeTables로 빌리며 MissionPost/레벨 getter를 초기 사본으로 고정하지 않는다. Native 장기 Bomb 권한/정기·약한 Runtime/검색 배열·방송은1.301, 공통 장치/자원 분배는1.300에 있고 buried의 실제 Game 보상 선택/정기도 남는다. 이어 CarrierDrop→PriestPrayer→Builder→실제 게임 Placement→Cursor를 잇는다. 자동 State/후반 UI·전체 적재는 미완료이며 R4 2/8·R5 2/5·L2 0/34·아직 플레이 불가·DN 기준1323을 유지한다. 이전 재개 이력은 [보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-1296-resume-history), 구현/최초 실패는 아래 근거 문서를 따른다.

- **진단 기준.** 1.274의 `extracted/dotnet-1274-live-world/Program.cs`와 결과 JSON(`extracted/dotnet-1274-live-world-result.json`)이 제품 factory/정상 World·Deck·Player·Game 반납의 기준이다. 고정 시계 타이틀은 실제 입력 큐의 키로 끝내고 시각/RNG/NativeLoaded·미니맵 픽셀을 강제로 쓰지 않는다. 실제 Game 진단기는 입력 큐를 쓰고 정상 Dispose한다. Computer Use는1.272에서 캡처0x80070057/입력0x80070005로 실패해 쓰지 않는다.
- **범위 유지.** 미완료 Scene/State/전체 플레이를 완료로 바꾸지 않는다. 다른 채팅의 CPP/WB 변경은 DN 커밋에 넣지 않고 보호 원본을 유지하며 원격 push하지 않는다. 포획/희생·특정 적 공격·승리는1-1~1-5/스커미시 아군 AI만 허용하고 나머지는 사용자 확인으로 남긴다.
- **이력과 계획.** 이전 중지·재개(1.120·1.190·1.214·1.255·1.265)와 단위 문단은 [1.274](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)·[1.229](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229) 보관본에 있다. 관련 계획: [Scene 후속 A–H](docs/dotnet-scene-followup-plan-1211-20261128.md)(7·9절과1.222~1.229절) · [State 1.199](docs/dotnet-state-followup-plan-1199-20261128.md) · [State 1.204](docs/dotnet-state-followup-plan-1204-20261128.md) · [장기 음향1.206](docs/dotnet-audio-owner-followup-1206-20261128.md) · [미체크 점검1.120](docs/dotnet-handoff-audit-1120-20261127.md).

**다음 재개 선행 점검(2026-11-26 사용자 요청).** cpppj TCP/IP 상대 봇 검사에서 드러난 공통 결함/조립 누락을 DN에도 반영한다. DN-MP-01 도움말 setter·기존 검사 기대값은 1.077에서 교정했고 기존 R5 순서를 계속한다. 나머지는 해당 UI/로그인·수송을 연결하는 R6 SL-9/R11의 필수 선행 항목이다. DN-MP-08 기존 ID 복구도 필수 후속이다. 새 ID 전투 중 참가는1380 사용자 결정에 따라 추가하지 않는다. CP 재현을 DN 재현으로 세지 않는다. [건별 근거·대응 위치·완료 기준](docs/dotnet-cpp-lan-followup-20261126.md).

- [x] **DN-MP-01 공통 도움말 setter.** `GumpButtonTree.Ownership.cs`의 LOOK1000/HELP200·빈값/첫NUL·소유 문자열 해제를 CP1363과 맞췄고 `HostGumpOwnershipTests`의 빈 문자열 소유 기대도 교정했다(1.077, 집중 5건 통과·Release 오류0·신규경고0·`cpp_sync.py` 종료0). 생산 HUD 연결 뒤 숫자 칸/생산창 우클릭 실제 확인은 R5-4c2에서 수행했다(1.079, 예산·생산창 HELP 우클릭 메뉴 표시·주제·제목·부착·소리 확인).
- [ ] **DN-MP-02 일반 MP 옵션 수명/스타일.** CP1364의 루트 Push/Attach·자식 Move·스타일 파서 교정을 참고해 이름/서버 반복 갱신·형제 순환·닫기를 검사한다. DN 일반 옵션 창의 실제 연결은 별도 확인한다.
- [ ] **DN-MP-03 일반 로그인 안내 두 경계.** Client 장기 State7/즉시8의 Progress와 공통72h CreatingIslands를 실제 UI에 연결한다. 미션 전용 설정만으로 일반 LAN 완료를 판정하지 않는다(CP1365 안내 연결 완료, 전체 로그인은1367 확인).
- [ ] **DN-MP-04 Source/수신·공유 Fort 모드·17/18.** CP1366/1367의 비인계Fort 두끝·누락6수신/채널 해제·객체Chaff/장기후처리3모드를 대조한다. DN RawLocalMissionState.cs:127~131에도17/18이 없다. CP1369의 레벨1d 결과 로그·즉시14/출처0+next3·전체144BYTE 보존/예외를 복원한다. CP는 집중14/14·실제 호스트 종료 뒤 상대15→16→17→14/서버 권한1/1·수락 로그·상대 정상 종료를 확인했다. DN도 실제 인수/재접속을 검증하며 임의 성공/전역 표 삭제로 우회하지 않는다.
- [ ] **DN-MP-05 실제 두 참가자 TCP 검증.** R11에서 격리 사용자/새 Fort·실시간 상대 봇으로 명단→시작ACK→로그인14/PlayerKnown→월드·단순 생산/건설→이탈/종료를 확인한다. CP 봇은 DN 지원으로 세지 않으며 사용자 직접 확인 범위는 유지한다.
- [ ] **DN-MP-06 네트워크 시계/프레임 경과.** DN `RawCampaignArcherBindings.cs:135`의 Delta<0와 `RawSurfaceWorld.cs:783`(1.269 뒤 줄 번호)의 Game<이전Game 거부를 원문00460e90/00467c80에 맞춰 교정한다. CP1368은 두 조건 교정·집중21/21·실제60초 이상 두 참가자 반복2회/정상 종료를 확인했다. 유한성 거부·상태 보존은 유지하고 공유 현재 시각·보정 증가/감소·정지/재개·인수 경계를 검증한다. DN은 정적 확인만 했으며 실제 수정/검증은 다음 작업이다.
- [ ] **DN-MP-07 배치 비용 차감 뒤 복구 저장.** CP1370 LAN 신전 배치에서 누락된 역사적 battleRefresh의 실제004b54e0은 UI 갱신이 아닌 복구 상태 저장이다. R6 Drop/건설·R11 일반 LAN에서 비용 차감/표시 뒤 같은 SP/Player·공통 작성자를 연결하고 사용자 저장 파일을 검증한다. DN은 CursorDropState 데이터만 정적으로 확인했으며 실제 본체 결함 확인/교정으로 세지 않는다. [건별 근거](docs/dotnet-cpp-lan-followup-20261126.md). CP1370은 집중12/12·실제 신전 객체/양쪽 SP1500·저장owner1/SP1500·두 정상 종료를 확인했다. DN의 기존 HostSession.SavedState/RawSavedState와 실제 장치를 공유한다.

- [ ] **DN-MP-08 기존 ID 재시작·저장 복구.** CP1375의 epoch/DWORD 시계·State13 로컬 SP·Residence 실제 SavedGame 교정을 R11의 같은 Client/Player/Surface에 대응시킨다. 완료 기준: 같은 기존 ID의 실제 재시작·복구와 양쪽 월드/SP/정상 종료를 확인한다. 새 ID 중도 참가를 추가하지 않으며 CP 재현을 DN 결함/완료로 세지 않는다. [계약/CP1380 결정](docs/dotnet-cpp-lan-followup-20261126.md).

1. **다음 — H(State7/정리/결과의 실제 호출자) → R5-4c3c → R5-4c4 → R5-4d → R5-3 → R5-5 → R6.** Scene 후속 A–G(1.213~1.223)와 H 선행(1.224 `MissionFortRequestGlobals` next144BYTE·ZonePending/State7 부모·1.225 Guide 요청·1.226 CD/설정 전 시작·1.227 값 옵션·1.228 언어/감지·1.229 `ClientOptionsInterpreter` 옵션 부모/창)은 끝났다. 남은 H를 아래 세 단위로 닫은 뒤 R5 순서([1.4](#r5-detail))로 돌아간다. 개발용 직접 진입은 아직 바꾸지 않았고 전체 Native Load9단계·로그인/AI 프레임·플레이 완료는 R6 의존이다. 튜토리얼 안내는 [0.5 DN-TUT-1~4](#tutorial-objective-port)를 R5 표시/R6 진행 소비자에 맞춰 구현한다.
   - [ ] **H-1 cleanup/UI/저장 장치와 옵션 부모 호출.** 완료 기준: 두 cleanup이 원문 위치에서 실행되어1.180~1.181의 SP 쓰기(소유자1~8 각 두 번)가 같은 경로에서 생기고, 명시 실패 없이 집중 검사·대표3경로 정상 종료를 확인한다(덤프 변화는 CPP 근거로 설명). 일회성 진단의 실제 정리 네 경로 성공은 원문 부모 연결/GUI 왕복 완료가 아니다. 아래 일곱 세부가 닫히면 체크한다.
     - 완료(1.231~1.281): 실제 정리/저장 장치, State1/3 진입·Source, State3 Tick·UI, 타이틀·인트로, Editor 파일·Fort 읽기, Editor World·Game Session factory·실제 파일/이름/목록 owner를 조립하고 실제 API 경로로 검증했다.1.282에서 실제 사제 후반,1.283에서 checkpoint 부모·삭제 장치,1.284에서 실제 공통 색표/다리 캡처와 전체 checkpoint를 연결했다. 주제별 범위와 식별자는 아래 요약표의 `H-1` 여섯 행, 수치는 각 단위 문서(`docs/dotnet-canon-1231`~`1281`)에 있다. 자동 State 부모는 아직 이 장치들을 부르지 않는다.
     - [x] **H-1a 파일·Subscriber·저장 장치(1.275).** 같은 Game Session/Workspace에 기존·부재·한글 손상 파일 재선택을 연결했다. 실제 세 경로 종료0·정상 반납·Subscriber/사용자 파일을 확인했다. [근거](docs/dotnet-canon-1275-20261130.md)
     - [x] **H-1b 이름 변경과 저장 writer 순서(1.275).** factory에서 writer를 먼저 연결하고 전체 `FortCurrentNameDevices.Set`을 같은 Snapshot/Notify/Workspace에 연결했다. 실제 기존 World/Deck/Player 뒤 한글 이름 변경·새 파일 저장·이전 파일 삭제·설정/dirty를 확인했다. [근거](docs/dotnet-canon-1275-20261130.md)
     - [x] **H-1c 이름/목록/경로 owner 공유(1.276).** 실제 선택기와 Game 목록의 dirty/9BYTE FileSpec을 `ClientFortGlobals`와 공유하도록 교정했다. 캐시 무효화·키 양방향 전파와 실제 세 파일 경로가 통과했다. [근거](docs/dotnet-canon-1276-20261130.md)
     - [x] **H-1d 신규 Fort 자료와 population(1.281).** 실제 부재 파일/새 자료에서 Editor 빈 지형과 일반 Fort 섬1개 population·World/Deck/EditorPlayers·정상 반납을 확인했다. 기존 캠페인 지형 재사용1.273과 구별한다. [완료 근거](docs/dotnet-canon-1281-20261130.md)
       - [x] **H-1d1 신규 Editor 빈 지형·적재 전 가상 삭제(1.277).** 실제 새 manager/자료/alternate1→섬0의 원문 자연 population 생략→World/Deck/EditorPlayers·정상 반납을 확인했다. 일반 Fort 임시 객체 삭제에 필요한 전체 가상 분배도 factory에 연결했고 수신기 없는 실제 Form 삭제를 검사했다.
       - [x] **H-1d2 장기 Damageable/일반 신규 Fort population(1.281).** Dude 생성/task1.278·두 배출/출입구1.279·폭발 anim/Native 프레임1.280에 이어, 실제 finder/허용 genus와 현재 Runtime pin을 통한 Collapse·Explosion·사제 해방·Dude/Island 호출자를 설치했다. 일반 신규 Territory/섬1개→World/Deck/EditorPlayers·반납이 정상이다. 최초1.277의 장기 finder 미연결은 해결됐다. 실제 큰 효과는 기존 모듈을 호출하며 주변 Dude 반응의 제품 소비자는 R6에 남는다. [근거/최초 실패/검증](docs/dotnet-canon-1281-20261130.md)
     - [x] **H-1e 원문 checkpoint 묶기(1.284).** 같은 Game/Session의 World/Deck·사제·카메라 즉시 Commit/생산·Core/Snapshot/State/Notify·StartupStateCheck·EditorPlayers를 원문 부모에 연결했다. Editor/post 자연 반환을 유지하며 일반·Editor 신규/기존 네 경로의 정상 복귀·반납과 정기 전체8,225통과를 확인했다. [완료 근거](docs/dotnet-canon-1284-20261130.md)
       - [x] **H-1e1 실제 사제 후반(1.282).** 현재 모드/소유자 재조회·실제 기술·Territory/지역/소유자·초기 population·번역/서식을 Game API에 연결했다. 일반 신규 Fort의 State+17=0·사제1명·기술4종, Editor/post 자연 반환과 두 경로 정상 반납을 확인했다. [근거](docs/dotnet-canon-1282-20261130.md)
       - [x] **H-1e2 checkpoint 부모(1.283).** 원문 전체 순서·실제 카메라 즉시 Commit·저장/State/Notify/Startup/EditorPlayers를 묶었다. 신전 장기 전처리/현재 Player·다리 파편/소리·적재 전 현재 view를 연결했고 Editor 신규/기존·일반 신규의 정상 복귀/반납, 집중63건을 확인했다. [근거/부분 실패](docs/dotnet-canon-1283-20261130.md)
       - [x] **H-1e3 일반 기존 Fort의 실제 파편 캡처(1.284).** 실제 공통 소유자 색표의 현재 토큰/배열과 다리+36 프레임/추가 그림을 연결했다. 일반 기존을 포함한 네 checkpoint, 집중89건·정기8,225통과/실패0·음향2미실행을 확인했다. 1.283의 색표 실패는 해결됐다. Guide/State7 미션 요청은 H-3이며 현재 선택 시 명시 실패를 유지한다. [근거](docs/dotnet-canon-1284-20261130.md)
     - [ ] **H-1f 자동 State 부모·Guide·적재.** 후반 UI/최종 공개, 자동 State3의 Fort changedState/EditorPlayers 호출, 전체 Guide Begin/Init/Start·선택된 로딩 UI, Fort namespace/적재 선행 부모를 잇는다. 짧은 State의 TypeNames 단독 호출 실패와 실제 Fort 선행 State/적재 부모도 확인한다(1.234 첫 진단의 Battle 분기 교정과 구별). 완료 기준: 실제 Game의 State 분배기가 이 부모들을 원문 순서로 부르고 명시 실패가 남지 않는다.
       - [ ] **H-1f1 후반 UI 장치·꼬리·최종 공개.** 우선 같은 checkpoint/State 수명의 준비·실패/재진입 관문을 고정한다. 이어 실제 Devastation→CarrierDrop→PriestPrayer→Builder→Placement→Cursor 준비, 실제 HUD/크기/팔레트와 기존 AfterCheckpoint tail을 연결한다. 공통 State 확정 뒤에만 실제 Editor 수신 등록/최종 NativeLoaded를 공개한다. Player/Deck/World 재적재나 빈 UI callback·강제 loaded 쓰기로 대체하지 않는다. 실제 Game API의 정상 복귀/반납과 부분 실패 접두를 확인한다.
         - [x] **H-1f1a 실제 scope/State 관문(1.285).** checkpoint 없이 빈 콜백으로 tail 완료를 만들던 구 API를 제거하고, 같은 실제 State/현재1·2·명시 일반6/즉시 요청0·checkpoint/World 완료·한 번 설치를 요구한다. 전체144BYTE 요청/phase를 준비 전에 보관하고 여섯 준비→UI→기존 AfterCheckpoint 실제 본체 정상 복귀만 tail 완료다. 집중25건과 실제 Game 네 checkpoint 이후의 다른 State/즉시 요청/선택된 첫 준비 중단·재진입 거부/정상 반납을 확인했다. 실제 게임 장치/최종 공개 완료를 의미하지 않는다. [근거](docs/dotnet-canon-1285-20261130.md)
         - [ ] **H-1f1b 실제 게임 장치 준비.** `RawCampaignDevastation.inc`→CarrierDrop→PriestPrayer→Builder→Placement→Cursor를 같은 실제 모듈/장기 owner에 연결한다. 완료 범위1.286~1.305는 아래 세부의 공통 주문/16계열·Meltdown·Pop 접두·타이머/패킷·선택 조회와 Native 두 숫자 배열/실제 초기 정의·예약과 최초 공통 장치/자원 분배·장기 Native 주문 정기/Runtime 대여·방어/특수 피해·현재83VT 피격 분배·실제 현재 피해 전역/Player AI 통지·사제 HP/Frame/회복 취소·감시/연소 선행이다. 남은 순서는 실제 장기 Devastation 후단 연결→CarrierDrop/Builder 본체와 여섯 실제 준비다. 기존 기도/에너지/경로·농지 모듈은 재사용하되 농지 전용 배치를 실제 게임 배치로 대신하지 않는다. 송신 observer는 기존 Client를 쓰며 기록용 callback을 실제 생성자의 완료로 세지 않는다.
           - [x] **H-1f1b1 RawBombRegular 본체/관측(1.286).** count0 통지/프레임·현재 권한·signed count×payload의 float 저장/시간 비교·실제 대상100DWORD/가변210BYTE 패킷·배포 뒤 현재 owner 수신·상태 캡처 뒤 해제를 직역했다. 원본741입력의 두 x87 정밀도를 독립/현재 TYPE reader 모두에서 대조했고 집중9건이 통과했다. 실제 Devastation/Native 정기 연결은 아직 남는다. [근거](docs/dotnet-canon-1286-20261130.md)
           - [x] **H-1f1b2 RawBombActivation 본체/관측(1.287).** dead/free의 자연 생략·현재 전체 owner 비교·원격 signed 비용의32비트 음수화·차감 뒤 현재 TYPE/genus 재조회·40BYTE 확보 성공 때만 Regular 예약을 직역했다. 원본434입력의 효과/전체 raw와 두 x87 정밀도, 현재 owner·확보 실패/진단 예외 접두를 집중12건으로 확인했다. 실제 장기 Devastation 결합은 남는다. [근거](docs/dotnet-canon-1287-20261130.md)
           - [x] **H-1f1b3 RawBombTargets 본체/관측(1.288).** 실제 네 단계 finder·원문 스냅/float 저장·현재 후보/포함 거리·자격 뒤 현재 signed 헤더/실제 메모리를 직역했다. 두 x87 정밀도의300관측을 독립/현재 TYPE 모드에서 대조했고 최종 집중15건·정기8,244건 통과/실패0·음향2미실행이다. 최초 fixture 등록 누락/교정은 근거에 구분했다. 실제 장기 모듈 결합은 남는다. [근거](docs/dotnet-canon-1288-20261130.md)
           - [x] **H-1f1b4 RawBombEffect 수신 본체/관측(1.289).** 시전 종료 뒤 현재 TYPE/공유 자원 DWORD의 감김 가산·최초 용량/현재 count 분리·중복/0번/효과 뒤 dead 보존·new40 전 선택/확보 뒤 지연·현재 Kernel/음향/삭제와 예외 해제를 직역했다. 두 x87 정밀도의1,676관측과 추가3검사 포함 집중19건, 대표3경로·최종 보호 해시/DLL 일치를 확인했다. 실제 대상 효과/지연 Host·장기 결합은 남는다. [근거](docs/dotnet-canon-1289-20261130.md)
           - [x] **H-1f1b5 실제 상태 타이머/패킷·선택 조회(1.290).** 기본/초기화 생성·현재 목록/시각/상태 만료·Kernel57 Process와 누적 reader/writer/부모/신규 수신을 직역했다. 원문4416/생성12/패킷602행·Core25건과 실제 Host.Attach/기한 후 Form/Kernel 반납이 통과했다. 실제 선택 표시의 상태57 미연결을 현재 단일 목록/기한/flags 조회로 교정해 Client3건·최종 대응표6건을 확인했다(중복 합산 제외). Game 장기 생성/수신 등록은 남는다. [근거](docs/dotnet-canon-1290-20261130.md)
           - [x] **H-1f1b6 폭발·은신·마비 본체(1.291).** 현재 보호 프레임·HP 보유/추상·QA/동맹·반경 전 기하/이후 현재 표·권한, 원문 피해/상태/플레어 순서를 직역했다. 폭발2146관측의 두 정밀도·상태612관측과 집중29건, 대표3경로/최종 보호 해시·DLL 일치가 통과했다. Wind의 별도 자격을 공통 적용과 혼용하지 않으며 실제 피해/플레어·장기 모듈 결합은 남는다. [근거](docs/dotnet-canon-1291-20261130.md)
           - [x] **H-1f1b7 힐/하드너·후속 Regular(1.292).** HP의32비트 감김 평균/조회 전 캡처·현재 상태/펜스/재배치·생성 뒤 중심, 강화256후보/난수와 현재 프레임·진행/역방향을 직역했다. 기존 HP setter/Frame/게임 난수/Host를 공유하며 종료 때 실제 Regular2 부착 뒤 삭제 요청을 확인했다. 독립21/122행·HP 경계7개 포함 집중36건·정기8,266통과/실패0·음향2미실행과 대표3경로가 통과했다. Game 시전/장기 분배는 남는다. [근거](docs/dotnet-canon-1292-20261130.md)
           - [x] **H-1f1b8 네 직접 피해 본체(1.293).** 그라비테이션/라이트닝/썬더스톰/미티어의 자격·QA/죽음 관문 차이·생성 뒤 현재 TYPE/권한·원문 피해 전 HP 캡처/난수·음향/빔/기둥 순서를 직역했다. 기존1420입력의 두 정밀도와 현재 전역 조회를 대조했다. 최초38통과/입력 파서1실패 후 파서만 교정해 관련3건 통과(고유39건), 대표3경로·최종 보호 해시/DLL 일치다. Game 시전/장기 분배는 남는다. [근거](docs/dotnet-canon-1293-20261130.md)
           - [x] **H-1f1b9 트리즌 본체(1.294).** 같은 실제 풀/해시·현재TYPE/프레임과 공통 finder/방향/이웃 ROM으로 소유권/현재 표 갱신·펜스·지지면/칸 위 대상·다리 이웃과 현재 플레어를 직역했다. 기존157입력과 표시 누락 접두/현재 역할·선저장 next/변환 경계 포함 집중48건이 처음 통과했다. 대표3경로·최종 보호 해시/DLL 일치이며 Game 시전/실제 외부 장기 장치는 남는다. [근거](docs/dotnet-canon-1294-20261130.md)
           - [x] **H-1f1b10 Wind 세 소환 본체(1.295).** 최초 선택TYPE와 현재 signed spawns·확보 뒤 서버/시각·현재 QA/프로세스 역할·flags8 부착을 직역했다. 기존300입력의 전체80BYTE와 실제 Wind Process 두 개의 Host/Kernel 진행·로컬 반납을 확인했다. 최초 검사 using 빌드1오류/집중24통과·Host 서버 삭제 장치 누락1실패 후 검사만 교정해 새4건 통과(고유25건), 대표3경로·최종 보호 해시/DLL 일치다. Game 시전/장기 분배·실제 기존 프로세스 조회는 남는다. [근거](docs/dotnet-canon-1295-20261130.md)
           - [x] **H-1f1b11 맨 오 워 세 소환 본체(1.296).** 최초 서버/QA·선택TYPE 고정과 현재 signed spawns·매 생성 역할/owner·프레임0/현재 표·signed SHP/중심/원주를 직역했다. 새6건과 집중31건·정기8,284통과/실패0·음향2미실행, 대표3경로·최종 보호 해시/DLL 일치다. 자체 새 PE 관측은 없고 원주232관측을 자격 전체 대조로 세지 않으며 PORT_MAP은 port다. Game 시전/장기 장치는 남는다. [근거](docs/dotnet-canon-1296-20261130.md)
           - [x] **H-1f1b12 Meltdown 본체(1.297).** 요청/수신·현재 패킷/전역·동맹/다리 적용과 같은 실제 해시의 엄격 거리/출력 헤더를 직역했다. 원문442입력의 두 정밀도·전체50/220BYTE와 검색 경계/선택 실패 접두 포함 Core22건·기존 Client 송신 observer1건이 처음 통과했다. 대표3경로·최종 보호 해시/DLL 일치이며 Game 장기 수신/실제 외부 장치는 남는다. [근거](docs/dotnet-canon-1297-20261130.md)
           - [x] **H-1f1b13 Native 두 숫자 배열/실제 정의(1.298).** 실제 HostAssetTables.Definitions와 최초 숫자 capability·block+70/signed 변환·별개 최초 읽기·동일188DWORD와 fresh/prepared 수명을 연결했다. Core43건/Client11건·대표3경로/최종 보호 해시·DLL 일치다. RawSurfaceBomb.cpp의 숫자 getter 두 개만 완료이며 나머지 장기 정기/Runtime/시전은 남는다. [근거](docs/dotnet-canon-1298-20261130.md)
           - [x] **H-1f1b14 주문 Pop 접두/Native 예약(1.299).** 원문 최초/중복/확보·공유 난수/float 지연·VT 캡처와 공통 깊이를 이식했다. 독립432행·Native Factory/Host 세 예약/중복 억제와 현재 시각 포함 Core40건·대표3경로/최종 보호 해시·DLL 일치다. Native 검사는 공통 기본 장치를 명시 설치했으며 Game 전체 경로와 나머지 자원 분배는 남는다. [근거](docs/dotnet-canon-1299-20261130.md)
           - [x] **H-1f1b15 최초 Native 공통 장치/자원 분배(1.300).** 최초 보관 장치를 지연 실행기에 전달하고 실제 Native 전용 분기·장기 공장/Dude/보호막과 buried 최초 몸체를 연결했다. 원문580행/전체50BYTE, 실제 첫 Client 설치→Host 예약·실제 Game 네 checkpoint·대표3경로가 통과했다. Core56/Client13 집중·정기 최초8,314통과/등록1실패→목록 재배치 후 관련12통과를 구분한다. buried의 실제 Game 보상 선택/정기·장기 주문 Runtime과 최종 NativeLoaded 공개는 후속이다. [근거](docs/dotnet-canon-1300-20261130.md)
           - [x] **H-1f1b16 장기 Native 주문 정기/Runtime 대여(1.301).** 현재 권한/전체 owner·실제 Run/시전 시간·16VT와 같은 검색 배열/가변 방송·약한 후단/선택 pin을 연결했다. 새 Native7건과 원문741입력을 포함한 최종 Core26/Client13건·대표3경로/보호 해시/DLL이 통과했다. 최초23통과/입력3실패는 별도 보존한다. 실제 Game Devastation의 후단 결합과 여섯 준비는 남는다. [근거](docs/dotnet-canon-1301-20261130.md)
           - [x] **H-1f1b17 피해 후단의 방어/특수 피격 선행(1.302).** 기본 방어의 검증된 현재 표/false 몸체, 불워크 비행 관문/전체 반환, 건설 신전의 현재 Form/지연·윈드 타워0슬롯/제외 전후 조회를 이식했다. 원문48/492/432/216행·새13건 포함 최종 Core36/Client13건·대표3경로/보호 해시/DLL 통과다. CD 관리50/관측36 비교 오류 교정은 근거에 구분한다. 실제83VT 분배/Session 피해 조립과 Devastation 결합은 남는다. [근거](docs/dotnet-canon-1302-20261130.md)
           - [x] **H-1f1b18 현재 피해 분배/실제 전역·사제(1.303~1.305).** 원본 PE83VT/166DWORD 정적 대조와 통지 TYPE158/반환형 VT·source owner 순서 및 제단/다이스의 다른 주소를 유지한다. 실제 Game factory에 같은 NoDamage/MissionPost/권한·Player 주 섬/AI 통지와 사제 HP·현재 Frame·전체 회복 취소/감시/연소를 연결했다. 실제 네 checkpoint/대표3경로·보호/DLL이 통과했다. 일반 피격·건설/UI 전체 합성은 남는다. [분배](docs/dotnet-canon-1303-20261130.md)·[현재 전역/통지](docs/dotnet-canon-1304-20261130.md)·[실제 사제/최초 입력 실패](docs/dotnet-canon-1305-20261130.md)
         - [ ] **H-1f1c 실제 UI/tail와 최종 공개.** 실제 HUD/크기/팔레트·Cursor 효과/고리, 현재 State 전체 공통 확정, 실제 Editor 수신 등록/반납 뒤의 유일한 NativeLoaded 공개를 연결한다. 장치 참조/State/등록 실패 접두와 실제 Game 정상 복귀/반납을 확인한다.
       - [ ] **H-1f2 자동 Fort State.** 실제 State1/2/6 부모와 State3의 changedState/EditorPlayers continuation이 위 장치를 부르게 한다. pending/현재 이름·Source 파일 키·전체144BYTE 공통 확정과 실제 메뉴 왕복을 확인한다.
       - [ ] **H-1f3 Guide/로딩 UI.** 전체 Guide Begin/Init/Start·선택된 실제 로딩 UI의 생성/반납을 연결하고 자연 관문·실패 접두를 확인한다.
       - [ ] **H-1f4 Fort 선행 부모.** Fort namespace/적재 선행과 짧은 State의 TypeNames 단독 호출 실패를 확인한다. 1.234 진단의 Battle 분기 교정과 구별한다.
     - [ ] **H-1g cleanup(reason1)과 선택 저장.** cleanup(reason1)을 원문 위치에 두고 선택된 Game 파일 저장을 연결·검증한다. 완료 기준: 위 H-1 완료 기준을 여기서 닫는다.
   - [ ] **H-2 State7 시작 몸체.** 1.224 부모 아래 CD 결과(현재 CdPresent) 대입 → 명령창 → 시각/출처 복원 → 현재 battle/Scene Start(`RawLocalMissionState.StopMusic` hook = `StartScene(true)`) → Zone/새 세션 설치 → 즉시8 접속을 원문 순서로 잇는다. 완료 기준: 실제 Game의 State7 경로가 이 순서로 돌고, 실패 시 선행 쓰기를 되돌리거나7/8을 합성하지 않음을 집중 검사한다.
   - [ ] **H-3 직접 진입 교체와 결과 공유.** 기존 직접 `StartMission`을 원문 부모 아래로 옮기고 cleanup Start의 현재 battle 읽기·SongEnd 쓰기·메뉴 fanfare/defeat의 같은 결과 상자를 검증한다. 완료 기준: 메뉴→미션→메뉴 왕복에서 같은 결과 상자를 쓰고 이전 Session 참조가 남지 않는다. 전체 State UI 교체·미션 적재/반납 부모가 이어지기 전에는 GUI 왕복 완료로 세지 않는다.
   - 선행 완료: AI 프레임·신전 삭제1.031~1.033, WP·DI·SL1.034~1.061, 사용자 데이터1.041~1.044, R5 수집/타일/프레임·HUD 일부1.062~1.079를 다시 만들지 않는다. 상세 완료 식별자와 옛 소견은 [정리 전 보관본0.1](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)에 있다.
   - State1/3에 필요한 Editor Source 공개·노드 수명은1.239~1.240에서 H-1 선행으로 이었다. 나머지 Root Source 공개/제출·수송은 R6 세션 수명/R11 backend, AI Drops·Bridges와 호출자 내부 live 틱은 사용자 결정대로 R6이다. 기존83VT·현재 Runtime pin·공유 지도/색표·실제 분배를 유지하며 미설치 후크를 no-op이나 임시 표로 통과시키지 않는다. PORT_MAP 행 누락 보충은 [4절](#dotnet-inventory)을 따른다.

2. **R4 마감.** [1.1절](#r4-detail)의 R4-6 나머지(RU-3a·RU-3b·전송·수신 부모와 Root Source·SL-9)와 R4-2~R4-5의 일치 대조를 닫고 R4-8(M1)로 넘어간다(R4-7은 1.003, R4-6 WP-1~WP-4는 1.040, DI는 1.050, SL-1~SL-8은 1.061에 마감). R5와 병행하며 이어서 R6~R11과 후순위 요구사항(3절)을 진행한다. R4-6 전송·수신의 R11·R6 의존 갈래는 해당 단계에서 잇는다.
3. **사용자 검사 범위(2026-11-22).** 캠페인1-1~1-5·스커미시에 한해 아군 AI 활성화로 포획/희생·특정 적 공격·시나리오 승리를 재현할 수 있다. 그 밖의 스테이지 해당 검사는 사용자 수동 확인으로 남긴다. 단순 진입/대기/생산/건설 검사는 진행한다. DN 자동 플레이의 실제 연결은 아직 없다. originals1,392파일은 마지막 대표 실제 실행(1.305) 전후에 불변이다.
4. **사용자 추가 요구(2026-11-23, 기록만).** 세 프로젝트 공통 규칙은 cpppj가 1328~1330에서 정했다([공통](LEFT_JOBS.md#user-requests-20261123)). DN은 해당 소비자를 연결할 때 그 규칙을 따른다(2026-11-29 재확인: 셋 다 DN 코드에 아직 없다).
   - [ ] 방향키 카메라 이동 — 게임 중 ↑↓←→로 카메라를 옮긴다. 원본 ←/→ 조각 회전(`RawCampaignCursor.cpp:179~180`)과 TextEntry 커서 이동을 먼저 처리한다. 완료 기준: R5 카메라·R6 입력 연결 때 cpppj 규칙대로 구현하고 네 방향 이동·회전·입력 보존을 확인한다. 규칙: [cpppj1328](docs/exe/cpp-arrow-camera-1328-20261123.md)(`UserInput.cpp`·`UberGump.cpp`, 사건당 32픽셀, 입력 UI·조각 회전 우선).
   - [ ] ESC 게임 메뉴 한국어 — webpj에서 번역 누락 행과 "플레이어"(Players) 메뉴 글자 깨짐이 재현됐다. 완료 기준: DN 게임 메뉴 연결 때 Game·View·Options·Players·About 하위의 한국어 라벨과 Player 이름 표시를 화면으로 확인한다. 규칙: [cpppj1329](docs/exe/cpp-esc-menu-korean-1329-20261123.md)(공통 `assets/lang/korean/xlat.korean` 23키 보완·`RawGameMenus.cpp`). cpppj에서는 Players 글자 깨짐이 재현되지 않았다. DN 배포(`assets/game-data`)에는 아직 이 공통 번역 자산이 없다.
   - [ ] 정보(About) ▸ 버전 창 Copyright — 원본 Tell `[About]`에 11.01 패치와 `Copyright 2026 HJOW`(AGENTS.md)가 없다. 완료 기준: cpppj에서 정한 문구로 영어·한국어 창에 원본 저작권 줄·10.78 패치 줄·11.01 패치(HJOW)·`Copyright 2026 HJOW`를 표시한다. 문구: [cpppj1330](docs/exe/cpp-about-copyright-1330-20261123.md)(`ProductPresentation.cpp`의 About 확장, 원본 Tell 파일 불변). DN `ProductPresentation.cs`는 Credits 3항목·HJOW 카피라이트(0.342)만 반영했다.
   - 14차 모딩(QuickJS + webpj 이름 체계 공통 모드 API, 2026-11-23 사용자 결정)은 [3.1](#dotnet-modding)의 MOD-1~5다. 착수는 사용자 지시를 따른다.
5. **사용자 추가 요구(2026-11-28, FSR 후속2026-11-29).** CP1382/1383의 DN 몫(크로스보우 가격 `global.crossbowCost` 공개·난이도는 메인 메뉴에서만 선택·F3 채팅 여닫기/작성문 보존·정지 커서의 매 입력 프레임 재판정)은1.215에서 완료했다(Release Client 전체3,153통과). 물리 키 F3 확인과 R6 자연 건설 플레이는 기존 잔여다([범위·검증](docs/game-user-followups-20261128.md)). 해상도 정책 변경(AGENTS `33aae129b`·CP1384)과 CP1389의 해상도별 FSR 자동ON/OFF·미지원 고해상도 선택 차단·FSR 토글 제거를 [3.2 DN-RES-1~4](#dotnet-resolution-1280)에 인계했다. **이번 후속은 문서 반영이며 DN 구현은 미완료**다. 착수 시점은 기존 복원 순서를 유지한다.
6. **사용자 지시 후속(2026-11-29) — CP1386 생산 격자 부모 소실 정렬: 1.230 완료.** 생산 격자의 부모가 삭제된 뒤 패널 Close가 이미 반납된 Form 번호를 다시 지우는 결함을 CP1386 방식(부모 소실 `bind(token,0)` 경계에서 `0x40`·Form 번호만 지우고 `+0x24` Object는 유지, Form은 원래 종속 삭제)으로 `HostProductionWindows.Children.cs`의 `UnbindLostGridParent`에 정렬했다. 10.78 원본 실행 대조는 하지 않았다. 판정은 [R5-4c4a](#r5-detail), 근거는 [CP1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)이다.
   - [x] **DN-GRID-1 Idle 재연결 위험 확인(1.230).** Native TYPE80/152 부모 삭제 뒤 전투·오래된 Player 부모 번호를 명시한 검사에서, 수정 전 Idle 한 번에 Form 연결이2→4회로 늘어남을 재현했다. 자연 플레이의 발생 빈도까지 판정하지 않는다. [근거·검사 입력 범위](docs/dotnet-canon-1230-20261129.md)
   - [x] **DN-GRID-2 CP1386 방식 정렬(1.230).** 부모 소실에서`0x40`·Form만 지우고 Object를 유지하며 Form은 원래 종속 삭제에 맡긴다. TYPE80/152의 Idle·새 부모 교체·재사용 번호 보존 포함 집중33/33 통과다. [검증 결과](docs/dotnet-canon-1230-20261129.md)

7. **지원 언어 확장(2026-11-29) — CP1392~1394·WB E1504 완료, DN 미구현.** 영어·한국어·일본어에 독일어·프랑스어·스페인어를 더해 총6개 언어를 지원한다. 선행 조건이던 `originalCD`10.72 번역 조사와 재사용 확정은 CP1392~1393에서 끝났고 공통 자료가 `assets/lang/`에 있다. DN은 이 자료를 [R8 13차 DN-LANG-1~4](#dotnet-language-expansion)에서 적용하며 언어 확장은 기존 복원 순서를 바꾸지 않는다. [공통 계획](LEFT_JOBS.md#language-expansion)

**완료 묶음 요약.** 0.639~1.079 주제별 세부는 [1.079 보관본0.1](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080), 1.080~1.229 단위 문단은 [1.229 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229), 1.230~1.274의 단위별 문장은 [1.274 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)과 각 단위 문서에 있다. 표의 범위는 완료 수(R4 2/8·R5 2/5)에 더하지 않는다. 남은 일의 기준은1.1·1.2·1.4·3.2다.

| 묶음 | 완료 범위 | 남은 연결 |
| --- | --- | --- |
| AI·월드·네트워크 본체(0.639~1.033) | AI 하위 동작·정기·건설/전투/의식·로그인/수신·Root/HUD/생산·파일 본체, 세션 호출자·AI 프레임·신전 삭제 | R4 나머지, R6 live 입력/규칙·R11 수송 |
| 월드/입력/수명(1.034~1.061) | WP-1~4·DI-1/3/4·SL-1~8, 5차 사용자 데이터 | SL-9와 단계별 소비자(WP-5는 1.192 완료) |
| 월드 표시(1.062~1.076) | 카메라·수집/타일·Submit·프레임, HUD 도크와 입장 카메라 | R5-3·R5-4·R5-5 |
| 공통 도움말·메뉴·생산 틀(1.077~1.079) | DN-MP-01·메뉴 배경/입력 숨김·생산 덱 틀/우클릭 확인 | 격자 내용물·유지/입력은 R6/R11 |
| 미니맵 R5-4c3(1.080a/b~1.089·1.118~1.123·1.169·1.191/1.191a) | 진입 검증 복구·채팅 최초 도킹/숨김·카메라 좌표/프레임 갱신·종료 반납·Pop/Unpop 알림·세션/그래프 재결선 대여, 미니맵 입력·다리 VT·드래그 뒤960픽셀 교정, State 정리 뒤 재생성/crop. 차이6,000→1픽셀 | 50프레임 이후1픽셀·전환 수명·물리 입력([R5-4c3c](#r5-detail)) |
| Form·내용물·생산 HUD(1.090~1.117·1.124·1.154~1.156·1.183·1.230) | GumpForm 통지·TYPE/공장·삭제 분배, 내용물 수명 장치·원격 수입 송신·Native 부모 통지, 생산 Form 생성/부착/동기화·구분선 입력·변경 알림·유지·커서 취득/취소·SP 표시 재부착·CP1386 부모 소실/Idle 정렬 | 완전 적재 생산·인벤토리/공통 HUD([R5-4c4](#r5-detail)) |
| 일반 객체·효과 표시(1.125~1.150·1.152) | `SpriteAssetViews`·SHP 조회·가상표83행·가상 프레임·+a4 전체 분배·화면색 합성·체력 막대·공통 색표/세션 상태·출력기, 제품 kind 0(1.147)·화면 모드/구름(1.148)·타일 공통 출력·kind 3 효과 | 다리/메타 전용 그림·상태 효과·전환 수명·L4a([R5-3d·3e](#r5-detail)) |
| 객체 정보 메뉴(1.157·1.159~1.165·1.167) | 정보 본체1,434행·소유자 이름·세션 장치·공통 서식·도움말 캐시·부착 메뉴 수명·메뉴 Form·생산 항목 정보 메뉴 | 제품 완전 적재·Help/회수 명령 종단(R6) |
| 진입 상태·난수 추적(1.168·1.170~1.177·1.179~1.182·1.187) | 실제 창 키 관측, 에지 팜 소유자 교정, 게임 시각 비교 조건·L2 시각 표시·34경로 재수집, HUD 구분선 질감, 장식 난수2,245회 차이 = SP 쓰기14회(State 정리 reason0·1)+바람4·음악1 | DN 전체 State 전환([0.1 H-1](#now))·[R4-4 남음 1](#r4-detail) |
| State UI·Uber·HUD(1.185·1.188~1.189·1.193·1.196~1.197·1.200) | 지연 삭제·정리/메뉴 별칭 반납·NSInfo TYPE/색, 실제 Uber 장치·생산/NSInfo 재생성·Root Runtime 반납 입구·Clock/UI Pause·HUD 자식/도킹 재사용 | State 부모 호출·미션 UI kind2([R5-4d](#r5-detail)) |
| 음향·음악·옵션(1.195·1.198·1.201~1.203·1.205·1.207~1.209·1.211) | 공통 음소거·곡 선택·채널/파일/열기·Fill/COM·두 채널 worker·실제 HWND·장기 음향 owner(`HostMissionAudio`), 사용자 옵션 덮어읽기/저장 | 메뉴 음향/옵션 UI·전체 State 왕복·원본 청취 대조 |
| Scene 후속 A–G(1.213~1.214·1.217~1.223) | 공유 값·월드 조회/VT·FILE 팔레트·소비자 갱신·TYPE55 Thunder·`SceneMusic` 감독/최초 시작·MonitorTime·다리 대피/붕괴(`ClientBridgeDecay.Run`)·SceneFrame | SoftwareMouse/메타맵·활성 번개 GUI 전환·일반 HostSession/FortLoad의 Count 소비자(B 잔여)·자연 붕괴 플레이 |
| H 선행(1.224~1.229) | 미션 요청/State7 부모·Guide 요청·CD/설정 전 시작·값 옵션/BYTE·언어/감지·옵션 부모/창/1280 정책 | [0.1 H-1~3](#now) |
| H-1 State 정리·저장(1.231~1.238) | 실제 cleanup 장치(UI/음향/옵션·Runtime/메타 반납)·메타맵 이탈·메뉴 미니맵 프레임, `NativeFortSnapshot` 저장 자식(`NativeFortSaveVirtual`·`NativeFortContentSave`·TypeNames/Deck·Objects/Territory·CoreData/Money·Mission/Badges·Notify/파일)과 전체 Fort/Battle 저장 부모(`NativeFortSnapshotDevices`), Game의 현재 미션 자료·대본/초기 Runtime·저장 콜백 | reason1 원문 위치·선택 저장([H-1g](#now)) |
| H-1 State1/3 진입·Source(1.239~1.243) | 로그인 없는 `EditorLocalTransport`, `MissionNetwork.Editor`·`NativeBattleSource`/`WeakNativeBattleSource`·`ClientPacketSources` 공개와 노드·배송 수명, 실제 Game 공통 Fort 진입 준비(reason0 정리→Chat 숨김→listener 반납→Editor 생성/공개/Open→Fort/서버/Core/Renderer/Chunk/옵션), State3의 HTML BYTE 배경·현재 Battle/Editor 모드·두 Fort 이름·음악 결과 상자, Guide 데이터/Tutorial 전역/일반 AI/Config 반납 | 자동 State 부모·전체 Guide([H-1f](#now)) |
| H-1 State3 Tick·UI(1.244~1.246) | 실제 저장 reader(부분 DWORD/Player/Core/pending)와 재접속 질문 HTML·Editor 공통 후반 helper, 전체 HUD의 배경 GIF(`HostBackgroundGifs`)/입력·구름 Native File·메시지 팔레트 부모, 정상 State3 Tick(`RequestNativeMainMenu`)·원문144BYTE 확정·창 제목·메뉴 복원·Welcome/Tips 대화창 | 부팅/미션 흐름의 자동 호출([H-1f](#now)) |
| H-1 타이틀·인트로(1.247~1.251) | `NativeIntroState`(39~42)·`MovieTimer`/`MoviePlayback`/`MovieLifecycle`·`WindowsSmackerDecoder`, `HostMovieControls` 영상 Gump/PCM/정지·복원, `HostTitleBitmaps`와 기본 부팅42, 영어·독일어 SMK 빌드/게시/ZIP과 메뉴 Intro 단추·메뉴 가족 깊이 −83/−82 | 원본 화면·청취 대조, 전체 MainMenu 부모(command62) |
| H-1 Editor 파일·Fort 읽기(1.252~1.268) | `RawEditorPlayers`·`RawEditorWorldFinish`(`HostSession.FinishEditorMap`)·`RawExistingEditorInstallOuter`·파일/Subscriber(`RawSubscriberIdGenerate`)·신규 Fort 자료/Notify 미션 관문·Client CRT·부재/손상 재선택 설치, `FortCoreDataLoad`·TypeNames/`FortTypeConversion`·`RawDeckRestore`·Contents/Objects stream과 Native Form 수명·Money/Badges/Technology 자식과 Game UI·Territory/State 회복·섬/청크/해시/거주 목록 공유·섬 모드/Kencloud 다시 그리기·`FortSerializationGlobals` 공유·`BuildEditorFortObjects`와 Native Pop 송신 | Game Session 결선([H-1a~e](#now)) |
| H-1 Editor World·Session factory(1.269~1.284) | `RawWorldLoadLifecycle` 공통 World 수명, `HostEditorFortObjects`/`HostExistingFortChildren`의 기존 Fort World factory와 Game Player/CoreData/회복 입구, 새 Fort population·현재 권한/역할·생산 통지, `InstallExistingEditorPlayers` 기술 생성과 번역·서식, 공통 Native Pop의 섬·표면 접두/Graph, Game 소유 `PrepareNativeExistingEditorSession`·현재 파일/Subscriber·writer 선행/전체 이름 변경·목록/파일 키 owner 공유·신규 Editor 빈 지형/적재 전 전체 가상 삭제·실제 Dude 생성/task/배출·anim 생성/Native 프레임/삭제·장기 Damageable/일반 신규 population·실제 사제/카메라/저장 checkpoint와 공통 색표/다리 캡처 | 후반 UI·자동 State·저장([H-1f/g](#now)) |
| H-1 후반 UI 선행(1.285~1.305) | 같은 실제 State/checkpoint의144BYTE 요청/phase·한 번 설치·부분 실패 접두와 여섯 준비→UI→tail 관문, 주문 Regular/활성화/대상 검색/효과 수신과 타이머/패킷·폭발/은신/마비·힐/하드너/버스트·네 직접 피해/트리즌/Wind·맨 오 워 소환/Meltdown 본체·실제 Kernel57/선택 조회·Native 시전시간/생성개수·실제 초기 정의/Pop 예약·최초 공통 장치 전달/Native 자원 분배·buried 최초 몸체·장기 주문 정기/Runtime 대여·방어/특수 피해·현재83VT 피격 분배·실제 현재 피해 전역/Player AI 통지·사제 HP/Frame/회복 취소·감시/연소 선행 | 실제 게임 장치·후반 UI·최종 공개([H-1f1](#now)) |
| WP-5·사용자 후속·해상도(1.192·1.215·1.216/1.229) | 보호 사정선48행(`[x]`)·가격/난이도/F3/정지 커서·1280 정책 일부 | [3.2 DN-RES](#dotnet-resolution-1280) |
| 정기 회귀(1.092~1.304) | 1.092~1.212의17회는 [1.274 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274) 요약표,1.220~1.304는4단위마다22회. Client 전체1.190·1.215 별도 | 마지막1.304 최초8,357통과·실패0·음향2미실행. 정기 이후1/4·다음1.308. 최초 실패는 단위 근거 |

<a id="first-run"></a>

### 0.2 최초 실행 상태 — DN 적용 대기

원본 관찰과 cpppj 1314 구현이 완료됐다. DN은 빈 사용자 루트·무옵션 데이터 사본에서 아래 네 항목을 메뉴/설정 결선과 함께 확인한다. 2026-11-29 재확인: DN은 1.054(SL-5)부터 `NativeMainMenuState`가 `WelcomeGiven`을 읽어 Welcome/Tips로 나눈다. 1.246에서 실제 State3 Tick이 `WelcomeGiven=0`이면 Welcome, `tellTips=1`이면 Tips 대화창을 실제 HTML로 여는 것(각 DialogCount1, intro=1을 명시한 격리 사용자 루트)을 확인했고 1.250부터 기본 실행이 타이틀→메인 메뉴로 부팅한다. Welcome2가 열릴 때 `welcomeGiven=1`이 사용자 루트에 저장되는지와 첫 실행→재실행 흐름, 셋째·넷째 항목은 아직 확인하지 않았다. `HostStartupScene.SaveOptions`는 1.041부터 사용자 루트 `Saves/options.cfg`에 쓴다(아래 둘째 항목). [원본 관찰](docs/exe/original-first-run-20261116.md) · [cpppj 1314](docs/exe/cpp-first-run-1314-20261116.md) · [1.246](docs/dotnet-canon-1246-20261129.md)

- [ ] Welcome(OK) → Welcome2(Play Early Missions / Main Menu) → 메뉴 버튼. 완료 기준: Welcome2가 열릴 때 `welcomeGiven=1`이 사용자 루트에 저장되고 재실행하면 Tips 분기로 간다.
- [x] `HostStartupScene.SaveOptions`의 설치 데이터 쓰기를 사용자 루트로 옮긴다. 완료 기준: 설치 경로가 읽기 전용이어도 옵션·진행 저장이 사용자 루트에만 생긴다. — 1.041에서 `Saves/options.cfg` 읽기·쓰기로 옮겼고(`Done*` 진행 키도 같은 파일, 사용자 루트를 정할 수 없을 때만 종전 설치 경로) 1.044 읽기 전용 설치 시뮬레이션으로 설치 파일 불변을 확인했다. [1.041](docs/dotnet-canon-1041-20261126.md) · [1.044](docs/dotnet-canon-1044-20261126.md)
- [ ] Struggle For Freedom 최초 상태는 1번만 선택 가능하고 1~6번 모두 체크가 없다. 자기 `Done*`는 체크, 직전 `Done*`는 해금에 쓰고 저장·재실행을 확인한다. 실제 미션 결과 연결은 R6/R7에서 검증한다.
- [ ] 최초 Options는 소리·음악·바람·가장자리 스크롤·Auto-Demo·팁 ON, 스피커 교환 OFF, 효과음·음악 각각 5, 800×600·전체화면 요청이다. 기존 사용자 값과 진행을 보존하고 전체화면 재실행을 확인한다. 메뉴 일치 시험의 1024×768 창 모드는 시험 조건이다.

<a id="korean-font-change"></a>

### 0.3 한국어 글꼴 — DN 적용 대기

AGENTS.md의 현행 지정은 갈무리11이다.0.807에서 새 Game 빌드/게시/ZIP에 일반·굵은 TTF와 라이선스를 외부 fonts로 배치했고 D2Coding 배포 의존을 제거했다. 한국어 화면 연결은 R8 6차다. 2026-11-29 재확인(`git grep -i`): `KoreanFontFamily` 상수와 Game 화면의 갈무리11 글리프 출력은 DN 코드에 아직 없다(배포 복사만 있음). [공통 기준](LEFT_JOBS.md#korean-font-change) · [cpppj 1322](docs/exe/cpp-korean-galmuri-1322-20261117.md)

- [ ] `KoreanFontFamily` 공통 상수와 글꼴 파일·라이선스 설정을 마련해 로딩·측정·그리기·한글 대체·개발 표시가 같이 사용하도록 한다.
- [ ] 유일한 Game 경로의8비트 출력에 갈무리11의 비트맵 글리프를 적용한다. 구 실행기는 제거했으며 TTC 판독기 검사는 실제 TTC로 유지한다.
- [x] 0.807에서 Game.csproj/배포 스크립트의 복사·필수 파일·고지·안내를 맞추고 두 TTF/라이선스의 ZIP 전체 바이트를 검증했다.
- [ ] 작은 메뉴·도움말·브리핑과 영한 혼합 제목에서 일반/굵은 획·폭·기준선·줄 높이·잘림을 확인한다. 영어 `.chfnt`와 일본어 Noto Sans JP를 함께 대조한다.
- [ ] **WB E1288 점검에서 얻은 적용 조건(2026-11-23 기록).** 사용자 지시로 문서에만 반영하고 지금 작업하지 않는다. 위 둘째·넷째 항목을 구현할 때 지킨다. 근거: [WB E1288](docs/webpj-korean-glyph-grid-20261123.md)
  - 글리프: cpppj처럼 비트맵 TTF strike를 픽셀 그대로 정수배 복제하는 것을 우선한다(`EmbeddedBitmapFont`, 한글 칸 전진 폭 12·기준선 위 12줄). 외곽선을 래스터화한다면 설계 격자 1em = 12px로 그린다(11px이면 가로획이 빠져 `가`→`기`). 안티앨리어싱 결과를 문턱으로 자르면 ㅔ의 1px 간격이 메워지므로 4배로 그려 칸 평균을 쓰거나 비트맵을 쓴다.
  - 원본 글리프 혼합: Windows-1252로 나타낼 수 있는 글자(숫자·영문·공백·문장 부호)는 원본 `.chfnt`로, 확장 글자만 갈무리11로 그린다(cpppj `EncodeBytes`·`GumpTextDraw`). 모두 갈무리로 그리면 사이드바 SP 숫자(슬롯 3)가 커지고 공백 폭(5px 대 원본 3px) 차이로 Tutorial3 D1의 제네레이터 그림 세 개가 두 줄로 갈린다(webpj에서 실제로 난 결함).
  - 기준선·큰 슬롯: 확장 글자 기준선을 `max(원본 기준선, 배율×11)`(cpppj는 칸 기준 12) 이상으로 두어 슬롯 1·6(원본 기준선 9)에서 한글 윗줄이 잘리지 않게 한다. 큰 슬롯 배율·굵기는 cpppj(제목 1배·굵게)와 webpj(2배·보통체)가 다르며 cpppj D8 결정을 따른다.
  - 확인 기준: SP 표시가 영어 화면과 같다. Tutorial3 D1 그림 세 개가 한 줄에 놓인다. `가`의 잉크가 11줄이고 `에`의 ㅔ가 떨어져 있다. 슬롯 1·6 한글 윗줄이 잘리지 않는다.
  - 표시 확대: 현행 `ClientHostGame.Draw`는 `HostPresentation.IntegerFitRect`·`PointClamp`의 정수 배율이라 cpppj 전체화면 같은 획 불균일은 없다. 1080p에서 1024×768이 1배로 작게 보이는 문제의 고해상도 글자 층 제안은 [공통 0.7](LEFT_JOBS.md#korean-font-change)·cpppj D8 결정을 따른다.

<a id="exe-icon"></a>

### 0.4 실행 파일 아이콘 — EXE/ZIP 적용 완료, 창 표시 확인 남음

AGENTS.md 지정에 따라0.807에서 공통 [assets/Netstorm.ico](assets/Netstorm.ico)(1,078바이트, SHA-256 `bd4c18c5…f01e4f068`)를 Game.csproj ApplicationIcon으로 지정했다. 원본32×32/16×16의 두 원시 이미지가 개발/게시/ZIP EXE와 전수 일치한다. 빌드는 원본 EXE를 읽지 않는다. [0.807](docs/dotnet-canon-0807-20261122.md) · [공통 기준](LEFT_JOBS.md#exe-icon)

- [x] 0.807에서 공통 ICO를 재사용하고 Game.csproj ApplicationIcon과 실제 EXE의 두 원시 이미지/그룹을 전수 대조했다. 해시는0.807 보고서에 기록했다.
- [x] 0.807에서 개발/게시 EXE와 최종 ZIP의 EXE가 전체 바이트 같고 동일 아이콘/11.01 버전임을 검증했다.
- [ ] DesktopGL 창·작업 표시줄의 추가 아이콘 설정 필요 여부를 확인한다. 탐색기 사람 확인은 사용자에게 남긴다. 2026-11-29 재확인: Game은 csproj `ApplicationIcon`만 지정하고 창 아이콘을 코드에서 따로 설정하지 않는다.

<a id="dotnet-stage-board"></a><a id="stage-criteria"></a>

<a id="tutorial-objective-port"></a>

### 0.5 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**2026-11-27 필수 반영, 아직 미구현(2026-11-29 재확인: DN 코드에 조건 안내 없음).** 공식 초기6미션의40단계에서 다음 알림창/미션 종료창의 실제 조건을 지도 우측 하단에 배경 없이 계속 표시한다. 현재 gate는 읽기만 하고 예약/타이머 대기를 구분하며 원래 진행 판정을 바꾸지 않는다. 공통39키·입력 투과·가림/복원·수명·검증 범위는 [세 프로젝트 적용 계약](docs/tutorial-objectives-porting-20261127.md)을 따른다. CP1372 완료를 DN 완료로 세지 않는다.

- [ ] **DN-TUT-1 조건·문구.** 실제 세션40단계/39키와 영어·한국어 자산을 대응시킨다. 완료 기준: 누락·중복0, 일본어39키의 R8 13차 이월 명시.
- [ ] **DN-TUT-2 우측 하단 표시.** R5 HUD/지도 영역과 외부 갈무리11에 입력 투과 글자를 연결한다. 완료 기준: 배경/상자 없음·줄바꿈/여백·HUD 비겹침·입력 보존.
- [ ] **DN-TUT-3 진행·수명.** R6 실제 미션 진행에 연결한다. 완료 기준: 단계 변경·예약/타이머 대기·알림/도움말/메뉴 가림과 복원·종료/재시작/전환/이탈·크기 변경에서 이전 문구가 남지 않음.
- [ ] **DN-TUT-4 검증·배포.** 완료 기준: 조건 대응 집중 검사·허용 범위 실제 F4/F8/수명·영어/한국어·창/전체화면·4:3/16:9/16:10 확인, 배포 자산/인계 갱신. 튜토리얼 후반 포획/희생·특정 적 공격/승리는 사용자 확인으로 남김.

## 1. 단계별 작업과 완료 기준

| 단계 | 현행 상태와 완료 기준 |
| --- | --- |
| R0 기준선·동기화 | 완료. cpppj 기준선·PORT_MAP·`cpp_sync.py`. |
| R1 화면 호스트·입력 큐 | 완료. 8비트 호스트·입력 큐·비교 도구. 실제 월드 입력 소비는 R6. |
| R2 그리기·팔레트·글꼴 | 원시 본체 완료. 실자산 어댑터·수집/정렬·종류별 분배·`SpriteDraw`/그림자 공유와 `owner-capture` C행은 R4/R5에서 연결. |
| R3 Gump UI·메뉴 → D1 | 메뉴 L4a 12장면 일치. 메뉴 상위 소유자·모달·등록·대화창·텍스트 입력과 하위 화면 연결 잔여. 미룬 장면은 Language 자식 CJK(R8), Multiplayer 섬(R5/R11), Edit 이동행(R7). [UI 잔여](#r3-r2-detail) |
| **R4 월드 세션 조립 → M1** | **R4-2·R4-3·R4-4·R4-5·R4-6·R4-8 미마감(2/8)**(0.689~0.997·1.034~1.061은 주로 R4-6, 1.004~1.033은 R4-5, 1.062부터는 R5와 병행). 34경로(Early 6·Training 9·캠페인 16·데모 3)의 같은 시드 Load/Start `session-dump`가 cpppj와 일치해야 한다(L2). [R4 체크](#r4-detail) |
| R5 월드 화면·카메라·HUD → D2 | 렌더러 수집·정렬·dirty/팔레트, 타입별 Draw와 효과, 카메라·전체화면 가장자리 스크롤, HUD·덱·미니맵·인벤토리. 진입 직후와 N프레임 뒤34경로 L4a 차이0 및 압축 해제 실행을 대조한다. 1.062부터 진행 중(R5-1·R5-2 완료, 2/5, [R5 체크](#r5-detail)). |
| R6 플레이·규칙·AI·음향 → M2/M3 | Tutorial1 → Early Missions → 1-1·1-2 순서로 입력·커서·선택·메뉴, 사제/경로/운반/수확, 건설/생산/경제/다리, 전투, 의식/승패, AI, 소리/음악/동영상, 채팅/경고를 연결한다. M2는 고정 입력열 L3와 대표 캡처 일치, M3는 1-1·1-2가 기존 경로 수준 이상으로 진행되는 것. [선행 완료와 잔여](#r6-preports) |
| R7 미션 전체·Edit·설정·배포 → M4 | 34경로 진입·진행·저장, Retry/Next/Abort, 데모 2주기, Edit 왕복 저장·Save as·Test Battle/복귀, `options.cfg` 시점·전체화면 재실행, A~F 중 C·D·F 판정. ZIP 전수 대조와 압축 해제 실행, `Netstorm.exe` 외 실행 파일 사용법 문서화. 배포본 `Netstorm.exe`의 아이콘이 원본 실행 파일 아이콘과 같은지 확인한다(AGENTS 2026-11-19 추가, [0.4](#exe-icon)). |
| R8 AGENTS 4~15차 | 아래 차수별 요구에 도달할 때마다 기능을 검증한다. 공통 파일을 옮기는 과정에서 이미 들어온 부분도 실제 경로에서 확인한다. [요구사항](#dotnet-r8-requirements) |
| R9 출력 프레임 기본/향상 | **2026-11-29 사용자 결정으로 숫자 FPS 선택 목표를 대체한다.** 기본은 원본 10.78 기준·기본값, 향상은 모든 동적 출력의 프레임 수 2배·보간이다. [DN-FR-1~4](#dotnet-output-frame-quality) 미구현. |
| R10 Linux | DesktopGL와 파일 장치의 경로·권한·원자 저장을 확인한다. `$HOME/.netstorm/` 아래 `Saves/`·`CustomMaps/`·`logs/`를 사용한다. |
| R11 로컬 멀티플레이·Outpost | TCP/IP 로컬만 지원한다. `Netstorm.Net` 일부 사전 구현. 루트 서버 독립 모듈은 로컬 실행에 필요한 범위를 먼저 판정하고 실동작은 사용자 확인으로 둔다. |

<a id="r4-detail"></a>

### 1.1 R4 세션 조립 체크 (2/8 완료)

단위별 완료 문장은 [1.274 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)·[1.229 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229)·[1.079 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)·[1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)·[1.030 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)·[0.983 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0983)·[0.950 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0950)·[0.900 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0900)·[0.797 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0797)·[0.732 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732)·[0.635 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261119-through-0635)과 각 단위 문서에 있다. 1.080 이후 Scene/State 선행은 [0.1 요약표](#now)에 있다. 아래에는 하위 단계별 완료 범위와 남은 일만 둔다. 통합 조각을 마칠 때 같은 조건의 일괄 덤프로 M1 진척을 확인한다.

- [x] **R4-1 객체 수명 공통층(0.546~0.600).** 미션에서 `HostSession` 별도 풀을 제거했다. 풀·공장·공간·건물 저장소 공유는 live 슬롯 바이트 대조로 확인했다. Dais·Player·Aviary 개별 몸체, 장기 Unpop·Pop·Display·Graph·Host 실행기, 실제 전송·파생 Runtime pin은 R6 장치 결선에서 잇는다. [마감 감사](docs/dotnet-r4-1-close-20261117.md)
- [ ] **R4-2 적재 Pop 전체 상태 일치.** cpp 근거는 `RawNormalTerrainWorldBinding`·`RawRegionPaint`·`RawRegionOwnership`·`Islandbuilder`·`SquidPostPop`이다.
  - 완료(0.601~0.642): 섬·지형의 3×3 스탬프·섬 `Prefix` 발화·적재 깊이·그래프 per-Pop(0.601~0.605), 지원 타입 요새 일반 Pop과 농지 어댑터·Generate 실결선(0.607·0.612~0.614, 대표3 농지 선택 집합·타입·소유자 100% 일치), 지역 칠하기·소유권과 신전 가상 Owner·사원 Pop 파생(0.618~0.622), 공장 후처리·정기 트리거/본체/분배·Fort 경로 L2 대조·초기 레벨 적재(0.624~0.630), 장식 정기 본체와 세션 분배(0.642, 가상98 전체 몸체·world.Destroy 송신은 R6). [섬 후처리](docs/dotnet-session-island-postpop-20261117.md) · [그래프](docs/dotnet-session-terrain-graph-20261117.md) · [요새 Pop](docs/dotnet-fort-general-pop-20261118.md) · [Generate](docs/dotnet-canon-0614-20261118.md) · [0.622](docs/dotnet-canon-0622-20261119.md) · [0.630](docs/dotnet-canon-0630-20261119.md) · [0.642](docs/dotnet-canon-0642-20261119.md)
  - 남음(일치 대조): 농지 프레임/소유자를 맞춘다(0.728 프레임 일치 thewarbegins 107/152·tutorial1 56/69·surrounded 334/500, 소유자 일치는 합계 68/721). 그래프는 surrounded 255/255지만 thewarbegins 253/255 등 일반 31경로 중 26경로에 차이가 남는다. 표시 등록·스탬프·장부 `totals`/`totalmade`도 덤프와 대조한다.
  - 남음(요새·공장): 비용이 있는 전용 요새 8종(71·75·78·89·122·123·124·158)은 R6 파생 본체에 의존하고, 지원표 밖 처리도 남았다. 공장 뒤 4건의 sid 재사용 순서와 업그레이드 그림 의존 고리도 맞춘다.
- [ ] **R4-3 신전·소용돌이 → Player 첫 지역.**
  - 완료: 신전 Pop → 소용돌이 → 섬 소유자 → Player `+0x78` 경로값이 일치했다(0.622, `thewarbegins`·`tutorial1`). `surrounded` 혼합 경로에서도 첫 지역 9행이 일치했다(0.623).
  - 남음: AI 뇌 경로(`bc1menu76` 사원 없는 6행)는 R4-5 뒤에 닫는다. 농지 가장자리 432칸은 R6·R11 투표 입력이다. 거주 구역 5칸 전파는 0.623 기준이며, 0.635 거주 구역 연결 뒤 `surrounded`는 다시 재지 않았다.
- [ ] **R4-4 정기 처리·프로세스 초기 등록.** 입력은 `RawAssetRegular`과 Player·Dais·Dude·Disc·장식 정기 처리다. 정기 분배와 Kernel/Process 초기 등록은 0.894~0.895로 마감했고 아래 남음 두 단위가 닫히면 체크한다.
  - 완료(틱·정기 본체): 미션 틱 `AdvanceMissionFrame`(0.629), 고정 시각 1프레임 1틱과 덤프 시계(0.631), 매 프레임 `UpdateAmbientWind`(0.632)·주변음(0.633), 간헐천(0.634)·거주 구역(0.635)·펜스(0.636) Pop과 정기, 장식(0.642)·Player(0.643)·스프라이트(0.651)·매몰(0.659) 정기 본체와 세션 분배. [0.631 격차 분해](docs/dotnet-canon-0631-20261119.md)
  - 완료(펜스 생성·삭제): 표식·포스 필드 생성 본체 연결과 연결선·표식 삭제의 전체 파괴 결선(0.644). [0.644](docs/dotnet-canon-0644-20261119.md)
  - 완료(Dais·Dude·Disc·의식, 0.875~0.895): 디스크 정기(0.875·0.877), Dude 정기 본체(0.883), Rune 후처리·PostPop 전수대조(0.885·0.887), 사제 의식(0.886), TempleRitual(0.889), DaisRegular 본체와 공유 분기 RawRitualRegular(0.890), Dude·Disc·Dais 세션 typed 정기 분배(0.891·0.893·0.895), Kernel/Process 초기 등록 계약(0.894). [0.890](docs/dotnet-canon-0890-20261123.md) · [0.894](docs/dotnet-canon-0894-20261123.md)
  - [ ] **남음 1 — 정기 부착 시점과 나머지 틱 난수원.** 0.631에서 분해한 RNG 25,611 격차의 틱 구간, AI 전체 행동의 실제 매 프레임 호출, 장식 재생·연소 등 남은 난수원을 잇는다. 완료 기준: 대표 경로의 틱별 난수 소비가 cpp 덤프와 같아 0.631 분해의 격차가 0이 된다. [0.631](docs/dotnet-canon-0631-20261119.md)
     - 원인 추적(1.179~1.188): 1-1 첫 장식 선택 전 CPP가 동일 LCG 전이2,245회 앞선다. 그중2,240회는 SP 쓰기14회 차이(CPP는 State 정리 reason0·1이 소유자1~8에 0을 두 번씩 기록, 1.180~1.181)이고 나머지5회는 주변 바람4회·장면 음악1회다(1.187). 상태를 맞추면 장식168/168이 같다(1.182 통제 실험, 제품 미반영). SP 표시 재부착(1.183)·State UI 지연 삭제(1.185)·정리/메뉴 별칭 반납 입구(1.188)를 준비했다. [1.187](docs/dotnet-canon-1187-20261128.md)
     - 남음: DN 전체 State 전환([0.1 H-1](#now))과 실제 프레임/음악 순서 결선. 보정용 호출 추가·seed 조작은 하지 않는다.
     - 진행(0.996): 주변 바람(0.632)은 매 프레임 소비한다. 0.996에서 틱 소비를 바꾸지 않았음을 전체 34경로 DN 덤프 불변으로 확인했다. 남음: AI 매 프레임 호출(R4-5e)·장식·재생·연소(R6)·공장 사건 부착 시점과 미션 시작 Pop 정렬(R4-6 시작 흐름).
  - [ ] **남음 2 — Dais 실제 장치.** MakeDaisRegularHooks(실제 Frame/Host/Damageable/로컬 SP 결선)·실제0x307 Host 부착. 제단 분기 RunAltarRegular 본문·후크·저항 상태는 0.939에서 이식했다(후크 합성은 세션 설치에서 잇는다). 완료 기준: 세션 Dais 정기가 실제 hooks로 돌고 제단·0x307 분기에 미연결 진단이 남지 않는다.
     - 진행(0.996): 세션 가용분 완료 — `AddLocalSp` 실제 보상 가산(`reward.AddSp`)·신전 0x307 공유 예약·부착의 실제 Host 연결(`processes.AddSharedRegular`). 남음(R6): `Damageable` 전체 몸체(`RawAssetRegular` 이식)·음향·경로·의식 Runtime·제단 전체 후크 합성. [0.996](docs/dotnet-canon-0996-20261125.md)
  - 다른 단계로 넘긴 것: 거주 구역 사건 2(주민 생성), 펜스 이웃 새로고침(이벤트 1), 장식 가상98 전체 몸체·삭제 송신, Player 화면 로그·DataManager 통지는 R6이다. 펜스 표식·연결선 삭제의 송신·통지 일치는 R4-6에서 대조한다.
- [ ] **R4-5 AI 초기화.**
  - 완료(생성·본체): 생성·초기 갱신·해제·동맹 난이도(0.639~0.641), 준비·전략·전체 프레임·통지·월드 등록 본체와 장치 조립·세션 결선(0.645~0.650), 지역 경계·분산 SP·자금·지도 상한(0.653~0.654), 그래프 조회·경제 본체·신전 생산 TYPE(0.657~0.658), 경제 세션 연결(0.662). [최근 경제 결선](docs/dotnet-canon-0662-20261120.md)
  - 완료(하위 행동 본체): 수집자(0.655)·배치 선행(0.661)·시설 생산(0.663, 세션 0.665) 본체, 업그레이드 요청·수신·사건3 완료(0.666~0.667), 실제 업그레이드/연구·생산 Deck·내용물 통지의 세션 연결(0.682~0.686), 공유 분배기·58h 등록·연구 운반(0.687), 1.004~1.025의 20조각(부족 좌표·피해 반응·건설 선택·배치 탐색/표적/평가/스캔/선택/행동·가짜 좌표 탐색/가짜 부족 좌표·사제/운반 행동·자원 선택·다리 경로/후보/계획/검색/전략·이동). 20조각의 파일·대조 수는 [0.1 요약표](#now)의 AI 하위 행동 본체 행에 있다.
  - 남음 — 아래 다섯 세부가 닫히면 체크한다.
    - [ ] **R4-5a 제품 요청 양끝 전송.** AI 업그레이드·연구·생산 요청의 제품 요청/응답 양끝. 완료 기준: AI 요청이 실제 전송·Poll을 거쳐 기존 수신 본체(58h 등, 0.666~0.687)에 닿는다.
    - [x] **R4-5b 하위 행동 세션 호출자.** 수집자·시설과 나머지 하위 행동의 세션 호출자. 완료 기준: 각 본체(0.655·0.661·0.663 등)가 세션 AI 프레임의 실제 호출자에서 원문 순서로 불린다.
      - 완료(1.027~1.030, 호출자 b1~b4): `BuildAiRuntimeDevices`의 `AiRuntimeHooks`에 수집자(`Collectors`)·부족 좌표(`DryScan`·`DryNotice`)·운반(`Carriers`)·사제(`Priest`, 원문 SID 범위 검사 포함) 호출자를 실제 장치로 결선했다(`HostSession.AiCollectors`·`AiDrySpots`·`AiCarriers`·`AiPriests`). 호출자 안의 미연결 하위 갈고리(구매·참여·배치·생산·음향, 에너지 승인, 이동·자원 선택·하역, 탐색·건설 선택·제단·발자국·회수 명령 등)는 원문 순서 도달 시 명시 거부하며 단위 문서가 R6으로 적었다.
      - R6로 넘긴 것(2026-11-25 사용자 결정, 옛 R4-5b5·R4-5b6): 배치 호출자 `AiRuntimeHooks.Drops`(cpp `frameHooks.drops` → `RawAiDropActions.Run`(1.015), 하위 갈고리의 제품 조회·`RawAiDropSelection` 선택 등)와 다리 호출자 `AiRuntimeHooks.Bridges`(cpp `frameHooks.bridges` → `RawAiBridgeStrategies.Update`(1.024)), b1~b4 호출자 안의 미연결 하위 갈고리. 코드의 명시 실패 문구도 "(R6)"이다(`HostSession.cs`). R6 완료 기준: 장치 결선 단언과 미연결 하위의 명시 거부를 집중 검사하고 대표 3경로 L2 덤프가 불변이다.
    - [x] **R4-5c 신전 삭제.** 완료 기준: AI 신전 삭제가 세션에서 원문 순서·통지로 처리된다.
      - 완료(1.032): `BuildAiTempleDestroy()`가 원문 범위 검사(SID 범위, cpp `out_of_range`와 같은 순서) 뒤 전략 `setup.destroy`와 같은 실제 세션 파괴에 전달하고(`HostSession.AiBrains.cs`), 시작한 미션 흐름(`ClientHostGame`)에서 넘긴다. 원문 NoTemple 분기(첫 지역→섬 신전 조회→신전 제거→brain 없이 0 반환)의 순서·통지는 세션 파괴 분배를 그대로 쓴다. 기존 NoTemple 기록 관례(`AiBrains` 0 기록, `MissionPlayersLoadTests.CreatesAiBrainsNoTemplePathWithoutConstruct` 고정)는 유지한다. 근거: [1.032](docs/dotnet-canon-1032-20261125.md).
    - [ ] **R4-5d `SetAiParameter`·`CrankAiMoney` 실제 호출자.** cpp는 `UberGump.cpp`의 aiCommands(`crankMoney`·`parameter`)가 `RawCampaignSession`의 두 메서드를 부른다. 완료 기준: 두 명령이 세션 AI 메모리에 닿는다.
      - 진행(1.026): 명령 분기(`AiUtilityCommandInput` 상수·분류·분배)와 세션 조립(`DispatchAiUtilityCommand`→`CrankAiMoney`·`SetAiParameter`)을 이었다. 남음: 입력 꼬리 결선(UberGump 상당)·초기 간헐천 생성(`GenerateWorldGeysers`).
    - [ ] **R4-5e 매 프레임 실행과 L2 대조.** 완료 기준: AI 매 프레임 실행이 세션에 붙고 258 완료·brain·SP·Player 덤프 행이 cpp와 같다.
      - [x] **R4-5e1 프레임 부착(세션 결선 완료, live 틱 결선은 R6).** cpp `RawCampaignSession::PrepareFrame`은 일시정지가 아니면 `aiRuntime->Frame()`을 부른다. DN 세션에는 `RunAiFrame(bool paused)`을 두어 같은 조건·순서·설치 검사를 세션 API로 수행한다(1.031, `HostSession.PlayerWorld.cs`). 준비 완료 brain은 준비·목표·수집자·시설·부족·사제를 지나 배치에서 원문 순서 명시 실패(`AI 배치 행동 미연결(R6)`)한다. live 틱 결선(매 프레임 호출)은 Drops·Bridges와 함께 R6에서 잇는다 — `RunMissionFrame`에 넣으면 `thewarbegins` 90프레임 덤프가 종료 1로 끝나 L2 수집이 깨짐을 1.031에서 실측했다. DN `RawAiRuntime.Actions`는 사제 다음에 `Drops`·`Bridges`를 조건 없이 부르므로(`RawAiRuntime.cs:140~141`, cpp도 같은 순서) 그때까지 명시 실패한다. 근거: [1.031](docs/dotnet-canon-1031-20261125.md).
      - [ ] **R4-5e2 L2 대조.** 완료 기준: 대표 3경로 뒤 34경로 덤프에서 258 완료·brain·SP·Player 행이 cpp와 같다. R4-4 남음 1의 틱 난수 격차 중 AI 몫도 함께 확인한다.
      - 진행(1.033): 새 도구 `ai_frame_gap.py`로 0998 수집 34경로를 측정한 결과 brain 생성 parity 29/34(나머지 11 owner는 데모 진입 경로·tutorial5/6 적재 사제 결손으로 귀속 규명), SP는 owner 1만 34/34 drift(AI owner 일치), Player 947셀은 로그인·SID 체계, 난수는 34/34 divergence다. 258은 덤프에 행이 없어 양쪽 대조 불가다. 34/34 판정·258·틱 난수 AI 몫 분리·live 틱 결선은 R6에서 잇는다. 근거: [1.033](docs/dotnet-canon-1033-20261125.md).
- [ ] **R4-6 내부 로그인·전송·Client 전역.** 메뉴 핸들 출처와 이름 꼬리 16~19바이트, 로컬 Login→Ready→Start 실제 패킷, 요새 이미지·`Bind*`·State 수명을 연결한다. 실제 handshake 검사와 메뉴/`--mission`의 진입 덤프를 대조한다.
  - 완료(0.689~0.997·1.034~1.061): 묶음별 범위·핵심은 [0.1 요약표](#now)에, 단위별 완료 문장은 [0.797](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0797)·[0.837](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0837)·[0.900](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0900)·[0.950](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0950)·[0.983](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0983)·[1.030](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)·[1.076](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076) 보관본과 단위 문서에 있다.
  - 남음(Root 장치·UI): RU-1·RU-2·RU-3c·RU-3d·RU-4·RU-5·RU-6은 끝났고 RU-3a·RU-3b가 남았다. 둘 다 미션 진입 Root 결선은 0.987에서 이었고 남은 장치는 R5 표시·메뉴·카메라와 R11 수송에 달려 있다. 각 단위는 집중 검사와 대표3 덤프/지표 불변으로 닫는다.
    - 완료(0.901~0.997, 항목별 원문 `[x]` 7개는 [1.030 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)): RU-1 Root 첫 장치(PostPop 선택 재검사·Resource·Reward·Deletion·PlayerRecords·현재 Menu 데모 getter, `CreateAiWallet` 실제 공급, 0.901)·RU-2 공급값·State와 `StartMission`의 `BindSquidPacketDevices` 생산 결선(0.902·0.903)·RU-3c NativeRoot/HUD 창 생성·Enter(0.989)·RU-3d HUD 작성자(`GumpButtonTree.RegisterChatAlert`의 같은 `ChatAlertId` 칸)·Root reply Tell(`HostMenuInput.TryShowTell`, 0.990)·RU-4 미니맵 설치·HUD 도킹 작성자·선택 수명(같은 `MapRevision`, 전체 viewport 대체 없음, 0.991·0.993·0.994)·RU-5 Chat 점 명령 효과(0.995)·RU-6 Load/Editor 세 설치 값 공개(0.997). 넘긴 것: Flare/Mana/AttackSound/DaisFinish·Gun/Flyer/Aviary 큰 본체·장면음악·색표7·zone 완전 결선(R5/R6), 인게임 HUD 등록·버튼 점멸 확인과 Run(R5·세션 State 부모), Chat 번쩍임(R6)·일반 송신(R11), Load 하위 본체·최종 공개(R5/R6/R9).
    - [ ] **RU-3 Root 공장·창.** 실제 게임 Root의 네 자식·Root/생산 공장·채팅/메시지 공장과 바깥 UI 장치, NativeRoot/HUD 창 생성·Enter, 알림 등록 ID의 실제 HUD 작성자, NSInfo HUD/메타 UI/Root reply 저장. 완료 기준: 미션 진입 Root가 이 공장·창을 소유하고 세 번째 NSInfo와 F6 RawKnowledgeMenu를 구별한다.
      - 완료(0.905~0.931, 묶음 핵심은 [0.1 요약표](#now)의 NSInfo 메타 UI 행): 메시지 공장 팔레트 프로브와 NSInfo 메타 UI 본체(명부·본문·패널·옵션 표·원문 입력·메뉴·입력 분배)의 `HostNsInfoWindows` 생산 결선, 메타맵 관문·특수 그림·입력 후크 분배 검증. 단위 문서는 `docs/dotnet-canon-0905`~`0931`이다.
      - [ ] **RU-3a NSInfo 외부 장치 실제 공급.** 송신·음향·메뉴·카메라·입력·배치 15종 묶음 공장(`HostNsInfoRootDevices`)은 0.986에서, 미션 진입 Root 결선(`ClientHostGame.EnsureRootFactories`)은 0.987에서 이었다. 남음: 참가자·전투 옵션/제외/선택값/제거 메뉴와 중앙 카메라(R5, 지금 명시 실패), 12BYTE 상태·87BYTE 옵션 송신 outbox 비우기(R11 수송). 완료 기준: 미션 진입 경로의 NSInfo가 장치 미연결 명시 실패 없이 동작한다.
      - [ ] **RU-3b 네 공장·바깥 UI 설치.** Root·메시지 공장 집합과 진입 결선은 0.987에서 이식했다(생산은 세션 장치, 채팅은 메뉴 경로 소유를 런타임 장치로 묶음). `HostNsInfoWindows`는 이제 미션 진입 Root도 소유한다(2026-11-25 grep). 진행: 실제 네 공장·현재 전역/입력/도킹 adapter를 제품에 설치하고 생산/NSInfo 재생성을 검사했고(1.193, 집중61/61, [1.193](docs/dotnet-canon-1193-20261128.md)), 메시지 공장의 실제 배경 GIF(`HostBackgroundGifs`)·현재 파일·전체 팔레트와 원시 입력·반납을 실제 전체 공장에 연결했다(1.245, 집중83·실제 네 경로, [1.245](docs/dotnet-canon-1245-20261129.md)). 남음: 생산·채팅 공장 객체 생성과 사건의 전체 State/Replace 자동 호출(H·R5 표시), 메뉴 왕복 정리(SL-7), 전체 메뉴/미션 왕복. 완료 기준: 위 RU-3 완료 기준을 미션 진입 Root에서 집중 검사로 확인한다.
    - 이 묶음 밖 후속: 실제 F7의 상위 일반 입력, Dais의 실제 current records 하위. NSInfo의 메타 배치/입력/특수 그림 조립은 RU-3(0.907~0.931)에서 끝났다.
  - 남음(전송·수신, 근거 `cpppj/src/client/ClientCampaignTransport.cpp`). `InstallClientPacketDefaults`(270행)의 R4 범위 수신기 설치는 0.979로 끝났다. 남은 것은 Root 생성 부모·Root Source 공개/제출과 수송 세션 갈래이며, 대부분 수송 backend(R11)·세션 수명(R6)이 필요하다. 단위별 완료 문장은 [0.983](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0983)·[1.030](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030) 보관본과 단위 문서에 있다. 종료·닫기·반납과 연결 활성 정리는 R11 수송에서 잇는다.
    - [ ] 전체 InstallClientPacketDefaults(270행)와 MakeClientCampaignTransport 부모. 아래 완료분은 재사용하고, 남은 설치는 2026-11-24 DN 코드 grep 기준이다.
      - [x] **고정 26F·메타 수신 본체·Build 연결(0.882~0.982).** `NativeGameplay26F` 26항목의 `BindSquidPacketDevices`·`ReceiveFixedGameplayPacket`, `ClientPacketDispatch.Build`/`InstallDefaults`의 41h(`Root.ReceiveNativePacketChat`·`ClientChatPacketReceiver`)·`NativeLoginPacketReceivers`·설정/버전/기술/변수·`NativeGameplayPacketReceivers` 6종·기본 18행, 메타 수신 본체·설치(0.937~0.963, 1a/1b `InstallClientStateBattleStartReceivers`·0x0f `InstallClientMetaGlobalReceivers`·2번 `InstallClientConnectionEndedReceiver`와 본체 `Netstorm.Net/ConnectionEnded.cs` 포함)와 Build 연결(0.964~0.979: Carrier 15행·건설/연구 8행 고정 F `NativeCarrierPacketReceivers`·`NativeConstructionPacketReceivers`, `PacketDelayGlobals` 지연FIFO·`PacketDispatchHooks.Delay` 자리, 0x7b `ClientChallengePacketDefaults`·0x7c `ClientMetaGameLogin`, 2번·1a/1b·0x66·0x26·0x1d·0x0f·0x71·0x21·0x88·0x67·0x20·0x22·0x23·0x24·0x25), 0x0f 서버 값·목록·저장의 NSInfo·Saves 결선(0.981)·0x20 검증(0.982). 후속 갈래(표시·NSInfo·Chat·음향·메뉴 Run 등)는 명시 실패로 남기고 Carrier/Construction 수신 본체는 RU-5/R5 후속에서 잇는다. 수송 팩토리(`ClientCampaignTransport.Make`)는 같은 표를 공유한다. 메타 참가자(0x20·0x21·0x22·0x88)는 남은 설치가 없다. 원래 세 `[x]` 항목의 수신기별 세부는 [1.030 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)에 있다.
      - [ ] **MakeClientCampaignTransport 수송 팩토리.** 완료 기준: 호출자의 BindSession보다 먼저 같은 기본 표를 채우는 원문 순서로 전체 설치를 한 부모에서 호출하고, 임대 반납 뒤 C3/관찰기/metadata가 복구된다. 진행: 0.964~0.967에서 Carrier/Construction 설치 순서·복구, 지연FIFO, 0x7b·0x7c, 수송 생성·재결합·Publish와 `MissionNetwork`·`TransportGlobals`·`SharesNetwork`·`RebindWorld`·팩토리 후크 조립·기본표 설치 공유를 이었다. 남음: 세션 `RecordConnectionPacket` 갈래·`BindConnectionTransport` 부모, R11의 `BindMetaSource`·`MetaConnectionRuntime`·종료/닫기/반납과 연결 활성 정리.
    - [ ] Root의 실제 Source/Record/Sent·송신/제출과 HostSession 실제 송신 부모(구 `Mission.RawCampaignSession`의 sendChatMutable 입구로 대신하지 않음). 진행(1.239~1.240): State1/3 선행인 로그인 없는 `EditorLocalTransport`와 `MissionNetwork.Editor`·`NativeBattleSource`/`WeakNativeBattleSource`·`ClientPacketSources`의 Editor 공개·노드/배송 수명을 이었다(실제 Game은 아직 이 Source를 만드는 State3 부모를 부르지 않는다, [1.240](docs/dotnet-canon-1240-20261129.md)). 나머지 Root Source 공개·제출 갈래는 수송 backend(R11)·세션 수명(R6)이 필요하다(0.979~0.983 단위 문서의 다음).
    - [x] 전체 435220 옵션 부모의 Requested만 0으로 재설정하는 호출(0.933, FILE/enabled를 닫지 않음). 재설정 호출을 받는 옵션 재해석 부모(전체 435220 재실행)는 R7 옵션 저장 시점에서 잇는다. 현재 복원된 CPP 순서의 옵션 부모 자체는 1.229에서 실제 소유자·창·Graph trace에 연결했고 원문 미복원 부분과 루프/명령 소비자는 남는다([1.229](docs/dotnet-canon-1229-20261129.md)).
    - [ ] 나머지 순수 observer/장기 수신, 장기 CS/7bh의 나머지 Meta/UI/투영/배열 소비자와 Root 생성 부모. 26F 검토 행·누락 하위 모듈·독립 Path writer 자료는 extracted/dotnet-0788/next-0789.md다.
  - 월드·경로(WP-1~WP-5 모두 완료, WP-5는 1.192). 순수 observer나 구 Mission 세션·일반 삭제 Pre/Post로 결선을 대신하지 않는다.
    - 완료(1.034~1.040, 원문 `[x]` WP-1~WP-4와 WP-4a~4d 8개는 [1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)): WP-1 Cleanup 상위 설치(`BuildPathCleanupRootHooks`: 예약·의식 실제 본체·가상 삭제 분배, AfterSpatial 네 분기)·WP-2 제품 Root Path/Start/Motion(`BuildMotionRootEffects`·`BuildMotionRootDevices`를 `ClientHostGame` 진입 경로에)·WP-3 전체 Native World 가상 삭제 분배(`BuildWorldDeletionRootDevices`, 원문 83 가상표, 미복원 표 명시 거부)·WP-4a 파생 수신·원격 삭제의 `VirtualDestroy` 배선·WP-4b `RawDudePostPop`·WP-4c 사제 삭제·지면 소유자의 같은 Host 결선·WP-4d `RunPinnedWorldFrame`. 넘긴 것: 의식 Rune 하위·0x6c 송신 backend(R6/R11), WP-2 효과 묶음의 Cd*·PlayAt·Robust(FillMissing 상당)와 입력·음향·포획·회피 명시 거부(R6), Gump·내용물 Form(R3), 자산 삭제의 Damageable·사제 전처리(R5/R6), 외부 Walker·안내·행동·측정·보충(R6). 근거: [1.034](docs/dotnet-canon-1034-20261125.md)~[1.040](docs/dotnet-canon-1040-20261126.md).
    - [x] **WP-5 RawGunTarget 보호 자산 검사(1.192).** 실제 보호 자산 `cannon-asset-ray48` 검사(0.878 후속)를 제품 TYPE/SHP 변환 경로에서 완료했다. 최초 실패의 SHP 포구 좌표 누락을 교정해 원본48행 비트 전수와 집중7/7이 통과했다. [근거](docs/dotnet-canon-1192-20261128.md). 1.041~1.044 단위 문서 제목의 `WP-5a~d`(사용자 데이터 경로)와는 다른 항목이며 2026-11-26의 검사 부재는 해소했다. 특정 적 공격/자연 전투의 사용자 실행 범위는 유지한다.
  - 표시·입력(DI-1~DI-4 모두 완료). 0.838의 같은 현재 지도 getter를 재사용하고 실제 HUD 도킹이 그 저장소를 작성한다.
    - 완료(0.993·0.994·1.045~1.050, 원문 `[x]` DI-1~DI-4와 DI-4a~4d 8개는 [1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)): DI-1 미션 Root UI(생산·채팅·HUD)의 매 프레임 수집·그리기(메뉴 경로 불변)·DI-2 같은 지도 owner HUD 작성자(RU-4)·DI-3 커서 호출자(`BuildCursorDevices`: `TakeCursor`·`CancelCursor`·`QueryCursor`·`PrepareCursor`·`TryCancelCursor`, 제품 포인터·Esc 결선)·DI-4 카메라(4a `RawCameraCommit`의 `CommitCameraTarget`·4b `RawCameraPresent`의 `PresentCameraTarget`·4c 저장 카메라·4d Pan 본체와 세션 조립·메뉴 진입 결선). 넘긴 것: 전체 화면 대조(R5 D2), 커서 UI·음향·프로세스 하위(R6), 화면 이동·뒤집기·실제 지도 영역·소리·중심(R5·R6). 근거: [1.045](docs/dotnet-canon-1045-20261126.md)~[1.050](docs/dotnet-canon-1050-20261126.md).
  - 시작·수명(SL-1~SL-8 완료, SL-9 남음). 각 세부는 실제 제품 Root·세션 경로에서 원문 순서로 돌고 미연결 진단이 남지 않으면 닫는다.
    - 완료(1.051~1.061, 원문 `[x]` SL-1~SL-8과 하위 18개는 [1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)): SL-1 로그인·Root 등록·Clock 제품 순서·SL-2 intro 감지(`DetectIntroMovie`)·PlayIntro 분배(`DispatchPlayIntroInput`)·SL-3 EnergySupply 본체(`EnergySupplyState`·`RawEnergySupply`)와 세션 조립(`BuildEnergyDevices`)·주변음 실재생·SL-4 non-mine Notify 저장 부모(`BuildTemplateSaveDevices`)·SL-5 큰 메뉴 부모와 Source 재인계(`InstallNativeMainMenuState`, parent 3행)·SL-6 WorldRuntime 공유 소유자 행렬 고정·SL-7 영화 갱신 잠금(`PauseMovieUpdates`)·SL-8 RawFileName/RawStaticStrings(0.983·0.985)와 저장 쓰기·읽기 세션 조립(`BuildSavedStateDevices`). 넘긴 것(완료 기준 일부를 뒤 단계로 넘기고 닫음): 장면음악 구동·Guide 진입·메뉴 주변음·화면 번쩍임(R6), 큰 메뉴 부모의 제품 호출(R6 상태 분배), 앞선 Native 초기화 주소 세대(R4-8·M1), 나머지 루프 단계(연결 감시·SceneFrame·미니맵·전투 후처리)·전체 State/자산 재시작·메뉴↔미션 왕복(R5/R6/R7), 편집기 저장(1.057 문서의 R9 표기, 단계 확인 필요), SavedState 꼬리 3전역·파일 장치·폴링·소비자 경로(R6), 에너지 요구 문자열 원천·배치/AI 호출자(R6). 근거: [1.051](docs/dotnet-canon-1051-20261126.md)~[1.061](docs/dotnet-canon-1061-20261126.md).
    - [ ] **SL-9 미룬 세션 로그인 본체(R4-7c3c에서 이관, C안 확정).** 미션 Fort 경로 서버 설치·로그인 객체 전송·미션 재적재·미션 객체 stream·새 Fort 검사와 세션 `LoadLocalConnection`·`Load`·새 Fort 설치 본체. 수송 연결 갈래는 R11에서 함께 잇는다. 근거: [분석](docs/dotnet-session-login-gap-20261125.md). 관련 진행: 기존/신규 Editor Fort 설치 선행(`RawExistingEditorInstallOuter`·`PrepareNativeExistingEditorSession`)은 [0.1 H-1](#now)의1.252~1.274에서 이었고 checkpoint 결선(H-1e)은1.284 완료했고 후반 UI/자동 State·Guide/State7·전체 적재가 남았다. 분석 문서의 `InstallExistingEditorCheckpoint`·`LoadLocalConnection` 상당 표면은 DN 제품 코드에 아직 없다(2026-11-29 `git grep -i` 0건). 완료 기준: 13검사가 실제 세션 경로에서 통과한다.
- [x] **R4-7 데모와 보류 검사(0.998~1.003).** `StartDemo` 3경로 DN 진입(R4-7a, 0.998), `player-world-x86.tsv` 중 originals 840행을 DN `RawPlayerWorld` 실제 장면으로 대조(R4-7b, 0.999, CD 840행은 cpppj 몫), F3 보류 검사의 패치 장면(`FortWorldLoadBindingTests`·`NormalTerrainWorldBindingTests`, R4-7c1, 1.000)·CD 장면과 CD 조립(R4-7c2, 1.001)·Template 진단 전체 Client(R4-7c3a, 1.002)·미션 Fort 경로 읽기(`CampaignMissionFortPath`, R4-7c3b, 1.003)를 마쳤다. 미룬 세션 로그인 본체(R4-7c3c)는 C안 확정(2026-11-25 사용자 결정)으로 SL-9·R11 수송에 이관했고 Tell 메타 1종은 대화 본체(R3k-11)로 넘겼다. 하위 체크 6개(`[x]` 5·이관한 `[ ]` R4-7c3c)의 원문은 [1.030 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)에 있다.
- [ ] **R4-8 M1 판정.** 같은 시드·고정 프레임·빈 사용자 루트로 34/34 상태 일치. 로드 뒤 프레임 진행에서만 생기는 차이는 cpp 후속 프레임 덤프로 입증한 뒤 R6으로 넘긴다.
  - 진행(2026-11-25): DN 프레임 1 덤프 3경로 + cpp 프레임 61·150 덤프(thewarbegins)로 분해했다.
    DN은 프레임 1→90에 슬롯을 하나도 만들거나 지우지 않으며, M1 슬롯 수 차이는 DN 프레임 1 시점에 이미
    전부 존재한다. 지형 bounds 34/34·정적 타입 개수는 DN-1과 cpp-90이 일치해 로드 구조물 패리티가 있다.
    cpp에만 있는 슬롯은 전부 생산·건설·채집·플레이어 계열이고 cpp 90→150에 type-6이 1개 더 생긴다.
    owner 불일치(농지 owner 2 대 0 등)는 프레임 61→90에 변하지 않아 로드 매핑·초기 AI 배치 문제다.
    근거: [분해](docs/dotnet-m1-load-vs-frame-20261125.md). 남은 일은 R4-5 AI 호출자·매 프레임 실행과
    R4-4 틱 RNG·장식·공장 사건 부착, R6 런타임·세션 수명이며 M1 재측정은 1.008·1.020·1.024와 1.032 이후 정기 회귀마다 대표 3경로로 이어 1.076까지 DN 3경로 0998 일치·M1 0/34 유지·기준선 0998 유지다.

<a id="r6-preports"></a>

### 1.2 후속 단계에서 이미 이식한 범위

- [x] **R6 음향 Windows 창 핸들(1.209).** 최종 DesktopGL 창의 생존 SDL 포인터에서 같은 SDL2 SysWM으로 HWND를 조회하고 실제 DirectSound 초기화에 전달한다. 실제 숨긴 SDL 창 포함 집중17/17·별도 Explicit 실제 장치의 적재/복제/재초기화1/1·효과음 켠 제품 진입과 최종 제품 Main의 SDL/HWND/초기화 성공 진단을 확인했다. 기본 전체 회귀의 Explicit 미실행과 구별한다. 전체 음악/장기 owner·옵션/Scene·State 조립과 소리의 원본 청취 대조는 남는다. [발견](docs/dotnet-canon-1168-20261127.md) · [교정/검증](docs/dotnet-canon-1209-20261128.md)
- [x] **R6 인트로·타이틀 영상(1.247~1.251).** `NativeIntroState`(State39~42)·`MovieTimer`/`MoviePlayback`/`MovieLifecycle`과 64비트 `WindowsSmackerDecoder`(`NetstormSmacker.dll`), `HostMovieControls`의 실제 Gump·PCM·정지/복원, `HostTitleBitmaps` 타이틀과 기본 부팅, 영어·독일어 SMK의 빌드/게시/ZIP과 메뉴 Intro 단추를 연결했다. 원문149관측·전체1,890프레임/PCM 일치(1.247)와 한글 설치 경로의 영어 자연 전체1,889표시 프레임 재생(1.251)을 확인했다. 원본과의 화면·청취 대조(L4b)와 전체 MainMenu 부모(command62) 이식은 남는다. [1.247](docs/dotnet-canon-1247-20261129.md) · [1.250](docs/dotnet-canon-1250-20261129.md) · [1.251](docs/dotnet-canon-1251-20261129.md)

- [x] **R6-3 배치 본체(0.609~0.611).** 권한·관계, 지형 메이커 2종, Player 앵커·서라운딩·파이프라인을 이식했고 MayPlace 3건 전수 일치를 확인했다. 실제 농지 호출은 R4-2(0.614)에서 결선했다. 사용자 건설 입력 통합은 R6-3에서 검증한다. [0.611](docs/dotnet-canon-0611-20261118.md)
- [x] **펜스 본체 8종(0.587~0.592).** `RawFenceLifetime`·`Neighbors`·`Line`·`MarkerClear`·`Rebuild`·`Create`·`PostPop`·`Regular`과 해당 저장소 갈고리를 이식했다. 세션 Pop·정기 결선은 0.636에서 마감했다. 표식·포스 필드 생성은 0.644에서 연결했다([0.644](docs/dotnet-canon-0644-20261119.md)). R6의 타깃·타입 부모·Damageable 정기 라우팅과 연결선 생성·이웃 새로고침은 열려 있다. [펜스 후처리와 정기 처리](docs/dotnet-surface-fence-postpop-20261117.md)
- [x] **시설 업그레이드 본체(0.666~0.667).** 요청·수신·공통58h writer와 사건3 그림/완료·실제 Host 정리·현재 AI 통지 본체를 이식했다. 가상/건설/표시/음향과 요청 API는0.682~0.683, 연구 내용물/Deck·부모 통지는0.686에서 실제 세션에 연결했다. 공유 분배기·58h 등록·연구 운반은 0.687에서 연결했다([0.687](docs/dotnet-canon-0687-20261120.md)). 제품 요청 전송과 UI, 세 비행장 홈 통지·게임 내 HUD 메시지(0.682)는 후속이다. [요청](docs/dotnet-canon-0666-20261120.md) · [그림/완료](docs/dotnet-canon-0667-20261120.md)
- [x] **플레어·건설 본체와 실제 장치(0.669~0.681).** 플레어 생성/정기, 건설 진행/완료/실제Host 수명, 밀어내기/실패 섬 정리(0.669~0.671), 건설 표시 생성/동기화/입자 선택1,776행·프레임/Draw1,317행과 실제10.78 Kernel/Form/공통 목록 수명12건(0.673~0.675), 공장 가상 그림·실제 SHP 캡처(0.677), 같은 WorldRendering/Host/Kernel·COL 팔레트·현재 카메라/dirty/8비트 출력의 제품 건설 표시 장치(0.678), 플레어의 실제 장치·정기·음향(0.679), 건설 진행/완료 장치(0.681)를 연결했다. private 효과의 DropIsland 낙하/전송, 실제 건설 요청, Carrier 플레이 효과, 나머지 캡처·전용 색표·R5 월드 뷰는 후속이다. [플레어](docs/dotnet-canon-0669-20261120.md) · [건설 진행](docs/dotnet-canon-0670-20261120.md) · [표시 프레임](docs/dotnet-canon-0674-20261120.md) · [0.678](docs/dotnet-canon-0678-20261120.md) · [0.681](docs/dotnet-canon-0681-20261120.md)
- [x] **간헐천 수명과 벌룬 본체(0.583~0.584).** 세션 Pop·사건 0 정기는 0.634에서 결선했다. 채굴 `RawGeyserMined`은0.803에서독립2312관측/Host5bh를연결했다. Root의전체음향/가상삭제와운반상위는남았다. `RawBalloonFrame`은0.795의Path본체에포함되며제품Root설치가남았다. AI 등록은 R4-5에서 잇는다. [간헐천](docs/dotnet-surface-geyser-20261117.md) · [벌룬](docs/dotnet-surface-balloon-20261117.md)
- [x] **Outpost 전처리 본체(0.582).** 장기 삭제 분배·목록 압축·부모 호출을 집중 검사했다. 전체 Outpost 수명과 LAN 통합은 R11에서 이어간다. [Outpost](docs/dotnet-surface-outpost-20261117.md)
- [ ] **공통 장치의 실제 미션 연결.** `RawSurfaceAssetDeletion/Notice`·`Content/Reward`·`Lifetime/Deletion`·`PriestDeletion`·`Damageable/Fence/Balloon`은 대응 본체 또는 분배 장치가 있다. 큰 파일의 미이식 분기와 호출자 장치는 R4-2~R6에서 확인한다. `RawIceTower`의 성장 정기·완성형 파괴·재생성/삭제와 Native 설치도 남아 있다. [R4-1 감사](docs/dotnet-r4-1-close-20261117.md)

<a id="r3-r2-detail"></a><a id="carried-limits"></a>

### 1.3 앞 단계에서 이월한 작업

- [ ] **R3 UI.** `ParseDialogPage`·`ConfigOverwriteAndQueueLifetime` 잔여와 MessageGump, 맵/파일/기술 목록·Guide·모달·명령 소유자, QuickHelp TYPE/AST, Console/클립보드/Save as/숫자 창, ChatWindow 하위 화면(상태·기하·전체 부모·공장은 0.767~0.774, NativeRoot 창 생성·Enter는 RU-3c 0.989에서 완료), 배경 GIF 노드·창(실제 노드 `HostBackgroundGifs`/`BackgroundGifGumpNode`는1.245에 전체 공장으로 연결, 자동 State 호출은 [H](#now)), 하위 화면 라벨과 실제 명령 소비. HTML/스타일 그림의 실제 자산/본문·메뉴 출력은0.773 완료이며 Native 색표7/옵션 변경 부모는 후속이다.
- [ ] **R2 화면 통합.** 실자산·그리기 결선과 구름 카메라·시간 이동·dirty 갱신·구름 파일 fallback(R5). 빠른 물리 입력 이력과 옵션 변경 중 소리 수명은 R6.
- [ ] **파일·호스트 경계.** `--set` 중복 처리 차이, `MatchDisk` 절대/긴 경로, Linux `WriteAtomic`·`ReadOnly`, 이름 정규화·옛 인코딩, Fort 이름/Template 소유자·Save as는 해당 소비자를 옮길 때 대조한다. CD 슬롯 폭·경계의 하네스와 기존 단위의 예외·할당·복사 경계는 보관본 2.6과 단위 문서를 참조한다.

<a id="r5-detail"></a>

### 1.4 R5 월드 화면 (2/5 완료)

렌더러 수집·정렬·dirty/팔레트, 타입별 Draw와 효과, 카메라·전체화면 가장자리 스크롤, HUD·덱·미니맵·인벤토리. 완료 기준: 미션 진입 직후와 N프레임 뒤 34경로의 L4a 논리 화면 차이가 0이고 압축 해제 실행과 일치한다. R6와 겹치는 입력·음향·포획·회피·건설 도착·live Path 틱은 해당 단계에서 잇는다.

- [x] **R5-1 카메라 프레임 적용(1.062, 1.064 프레임 전용 교정).** 제품 루프에 `BindMissionCameraDevices`·`ApplyMissionCameraFrame`을 이어 매 프레임 실제 지도 영역으로 목표·현재값을 적용한다(전역·순서·노출·정지 3건 대조, 대표 3경로 덤프 불변). 1.064에서 Pan·저장 조립을 뺀 `BuildCameraFrameDevices`로 교정했다(매 프레임 포인터 폴링의 Pan 명시 실패 회귀, 미조립 통과 1건 대조). 뒤집기는 매 프레임 출력에 맡긴다. 근거: [1.062](docs/dotnet-canon-1062-20261126.md) · [1.064](docs/dotnet-canon-1064-20261126.md).
- [x] **R5-2 월드 그리기(수집 결선까지, 1.063~1.068).** viewport 환산·타일 묶음·객체 수집·분배·구름·배경·앞단·세션 수집 결선을 이었다(2a 5건·2b 6건·2c 11건·2d1 5건·2d2 5건·2d3 4건 대조, 정기 전체 회귀 2회 7,326·7,351, 대표 3경로 덤프 불변). L4a 타일 일치는 Submit·프레임 구동이 이는 R5-3에서 닫는다.
  - 완료 조각(원문 `[x]` 7개는 [1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)): 2a 수집 viewport 환산 `RawRendererViewport`(1.063)·2b 타일 묶음 `RawTileGroupCollection`(1.064, 정기 7,326)·2c 객체 수집·분배 `RawObjectCollection`·`RawDrawSubmission`(1.065)·2d1 구름·배경 `RawRendererClouds`(1.066)·2d2 앞단 `RawRendererPrelude`(1.067)·2d3 세션 수집 결선 `BuildWorldDrawingDevices`·`CollectWorldDrawing`(1.068, 정기 7,351). 근거: [1.063](docs/dotnet-canon-1063-20261126.md)~[1.068](docs/dotnet-canon-1068-20261126.md).
- [ ] **R5-3 타입별 Draw와 효과.** 타일 출력·Submit·프레임 구동과 일반 자산·건설 그리기. 완료 기준: 아래 남은 세 조각이 닫혀 Submit의 kind 0·1·3이 건너뜀·명시 실패 없이 그려지고 미션 진입 직후 월드 픽셀이 L4a와 일치한다(34경로 전체 대조는 R5-5). UI(kind 2)는 R5-4d, 미리보기(kind 4)는 R6이다.
  - 진행(1.119): 다리 VT 가상 타일과 공통 소유자 색표를 연결했다. 실제 드래그는 정상 종료하나 다른 가상표와 전체 종류별 출력은 남는다. [1.119](docs/dotnet-canon-1119-20261127.md)
  - 완료(1.069~1.073, 원문 `[x]` 5개는 [1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)): 3a 미션 진입 L4a 기준선(`thewarbegins` 100프레임 95.1090%)·3b 일반 타일 직접 합성(`RawTileSprites`)·3c1 소유자·그림자·죽음·추상 분기·3c2 세션 Submit(`SubmitWorldDrawing`, 수집·정렬·분배·타일 제출, 정기 7,360)·3c3 프레임 구동(`RenderMissionWorldFrame`, 수집 0건 원인 규명: 지도 영역 0 → 1.075, 메뉴 덮음 → 1.076·R5-4c1). 근거: [1.069](docs/dotnet-canon-1069-20261126.md)~[1.073](docs/dotnet-canon-1073-20261126.md).
  - [ ] **R5-3c4 메뉴 전환 뒤 L4a 타일 재측정.** 1.073에서 이름만 남긴 조각이다. R5-4c1 메뉴 배경 숨김 뒤 `thewarbegins` 100프레임을 다시 재어 타일 영역 차이를 분해한다(1.076 재측정 89.0096%). 완료 기준: 미션 진입 직후 타일 픽셀이 cpp L4a와 일치한다.
  - [ ] **R5-3d 일반 자산 그림(kind 0).** 1.147에서 `SubmitWorldDrawing`의 kind 0을 같은 SHP·공통 색표·카메라·세션 규칙의 `SpriteWorldRenderer`로 연결했다. 1-1·튜토리얼1·surrounded의 진입/대기는 정상 종료했으나 다리·메타 전용 추가 그림과 상태 효과 타이머·실제 비행 기한·미션 전환 수명은 남는다. 완료 기준: 모든 선택 분기의 실제 장치를 잇고 진입 직후 객체 픽셀이 L4a와 일치한다. [1.147](docs/dotnet-canon-1147-20261127.md)
  - [ ] **R5-3e 건설 표시(kind 3).** 1.152에서 공통 건설·연소·파편 표시 목록을 같은 월드 출력기에 연결했다. 실제 게임 건설 조작과 CPP 효과 픽셀 대조가 남는다. 완료 기준: 건설 항목이 명시 실패 없이 그려지고 집중 대조가 통과한다.
- [ ] **R5-4 HUD·덱·미니맵·인벤토리.** 도크 배치·지도 영역·메뉴 전환과 생산 덱·미니맵·인벤토리·공통 HUD의 제품 경로. 완료 기준: 패널·미니맵·인벤토리 표시와 미션 진입 직후 타일이 L4a와 일치한다.
  - 완료(1.074·1.075, 원문 `[x]` 2개는 [1.076 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)): 4a UberRoot 조립 진입점(`HostUberRoot`: 네 공장·메시지·전역, 제품 미결선)·4b HUD 구분선 셋과 도크 배치로 `MapView`를 실제 HUD 배치로 둠(`EnsureMissionHudDividers`, 실측 map=(85,0,1024,672)·수집 2건). 근거: [1.074](docs/dotnet-canon-1074-20261126.md) · [1.075](docs/dotnet-canon-1075-20261126.md).
  - [ ] **R5-4c 메뉴 전환·생산 덱·미니맵·인벤토리.** 메뉴↔미션 전환과 생산 덱·미니맵·인벤토리·공통 HUD의 제품 경로. 완료 기준: 패널·미니맵·인벤토리 표시와 미션 진입 직후 타일이 L4a와 일치한다.
    - 완료(1.076): 입장 카메라 고향(`RawCameraHome`·`ResetMissionCamera`·제품 `ResetCamera` 결선, 12+2건)·특수 셰이프 타일 조용한 건너뜀(1건)·미션 중 시작 화면 다시 그리기 차단(L4a 89.0096% 재측정·L2 3경로 덤프 불변·정기 전체 회귀 7,379). 근거: [1.076](docs/dotnet-canon-1076-20261126.md).
    - [x] **R5-4c1 메뉴 배경 숨김.** 메뉴↔미션 전환에서 메뉴 배경이 월드를 덮지 않게 했다(1.073은 R6 상태 분배·SL-5 잔여로 적었고 1.076이 R5-4c로 당겼다). 완료 기준: 미션 진입 화면에 메뉴 배경 픽셀이 남지 않는다.
      - 완료(1.078): 미션 중 메인 메뉴 돌 버튼·배경을 그리지 않고 입력도 소비하지 않는다(`HostMainMenu.IsMissionActive`·`HidesMainMenuForMission`, `HostGumpDrawing.IsMissionActive`, 제품 `ClientHostGame` 결선, 집중 2건·관련 3건 통과·Game 오류0·경고0·`cpp_sync.py` 종료0). 근거: [1.078](docs/dotnet-canon-1078-20261126.md). 미션 임무 UI는 같은 트리의 다른 토큰이라 그대로 둔다.
    - [x] **R5-4c2 생산 덱 틀.** 생산 패널 본체(0.825~0.837)의 틀을 미션 HUD에 부착해 그린다. 완료 기준: 진입 직후 틀 영역의 표시·우클릭 도움말이 일치한다. 격자 내용물·입력/유지는 R6/R11이다.
      - 완료(1.079 틀 부착): 생산 덱 틀 8노드·예산/`BridgeGrid`·배경 HELP와 `GumpHelp` 우클릭 1 반환·주제·제목·부착·소리를 확인하고(집중 2건·관련 6건 통과·Game 오류0·경고0·`cpp_sync.py` 종료0) 미션 진입에 왼쪽 틀을 부착해 그린다. 근거: [1.079](docs/dotnet-canon-1079-20261126.md). 격자 내용물·유지·입력·동기화 본체와 About 본문 표시는 R6/R11에서 잇는다.
    - [ ] **R5-4c3 미니맵.** RU-4 미니맵(0.991·0.993)의 부착 코드는1015ca4a6에 보존했지만 검증 미완료다. 아래 세 조각을 모두 통과해야 완료한다.
      - [x] R5-4c3a Game 재빌드·관련 검사 — 루트 Idle 차단 뒤 Release와 미니맵/생산 틀 관련 검사가 통과한다.
      - [x] R5-4c3b 대표 L2 재수집 — thewarbegins/tutorial1/surrounded 세 종료0·0998 기준선/M1 0/34 유지. 실패 원인과 첫 실행을 보존한다.
      - [ ] R5-4c3c 실제 픽셀 — 미니맵 영역이 cpp L4a와 일치하며 진입/정리의 장치 수명을 확인한다. 아래 세 세부가 닫히면 체크한다.
        - 경과(1.080c~1.191a): 미니맵 HUD 부착 `EnsureMissionMinimap`(1015ca4a6, 1.080a/b 재검증) 뒤 최초6,000/6,000 불일치 → 채팅 가림 교정901(1.081) → 카메라 좌표·프레임 갱신388(1.082) → 최초 채팅 숨김 뒤1픽셀(1.088). 종료 반납(1.083)·공통 저장소/세션 Pop·Unpop 알림(1.084·1.086)·추가 실행기 대여(1.085)·그래프 재결선(1.087)·채팅 재열기 단위 검사(1.089), 미니맵 클릭 종료1(1.118)→다리 VT·공통 색표로 복구(1.119), 드래그 놓기 뒤 추가960픽셀 교정(1.121), 두 세션 대여 검사(1.123), HUD 구분선 차이0(1.177), State 정리 뒤 재생성·crop(1.191·1.191a). [최초 관측](docs/dotnet-canon-1080c-observation-20261127.md) · [1.081](docs/dotnet-canon-1081-20261127.md) · [1.082](docs/dotnet-canon-1082-20261127.md) · [1.083](docs/dotnet-canon-1083-20261127.md) · [1.084](docs/dotnet-canon-1084-20261127.md) · [1.085](docs/dotnet-canon-1085-20261127.md) · [1.086](docs/dotnet-canon-1086-20261127.md) · [1.087](docs/dotnet-canon-1087-20261127.md) · [1.088](docs/dotnet-canon-1088-20261127.md) · [1.089](docs/dotnet-canon-1089-20261127.md) · [1.118](docs/dotnet-canon-1118-20261127.md) · [1.119](docs/dotnet-canon-1119-20261127.md) · [1.121](docs/dotnet-canon-1121-20261127.md) · [1.191](docs/dotnet-canon-1191-20261128.md) · [1.191a](docs/dotnet-canon-1191a-20261128.md)
        - [ ] **R5-4c3c1 잔여1픽셀.** CPP 다리 네 칸과 연결 객체가45→50프레임 사이에 생기며45프레임까지 미니맵 차이0, 50·60·70프레임은1픽셀이다([1.122](docs/dotnet-canon-1122-20261127.md)·[1.169](docs/dotnet-canon-1169-20261127.md)). 생성 호출을 특정해 잇는다. 완료 기준: 같은 게임 시각(1.173~1.176 조건)에서50프레임 이후 미니맵 차이0.
        - [ ] **R5-4c3c2 미션 전환 수명.** 다른 실행기 재생성·메뉴↔미션·다음 미션 전환에서 이전 세션의 미니맵 대여가 남지 않는다. 진행(1.231): Runtime 반납 뒤에도 메뉴 HUD의 미니맵 프레임 갱신을 돌려 State 정리 뒤 그리기의 bitmap 범위 밖 읽기(1-1 종료1)를 교정했다([1.231](docs/dotnet-canon-1231-20261129.md)). 완료 기준: 전환 왕복 집중 검사와 실제 전환의 정상 종료(H-3 왕복과 함께 확인).
        - [ ] **R5-4c3c3 물리 입력.** 1.168에서 스캔 코드 Enter의 채팅 재열기는 확인했으나 가상 키 입력은 MonoGame에 닿지 않았고 물리 키·닫기·Esc 원본 대조는 미확인이다([1.168](docs/dotnet-canon-1168-20261127.md)). 완료 기준: 실제 창 입력으로 채팅 여닫기와 미니맵 클릭/드래그 놓기 뒤 화면 일치를 확인한다(사람 확인이 필요한 범위는 사용자 확인으로 구분).
    - [ ] **R5-4c4 인벤토리·공통 HUD.** 인벤토리와 공통 HUD(0.817~0.819)의 제품 경로. 완료 기준: 해당 패널 영역이 L4a와 일치한다. 아래 세 세부가 닫히면 체크한다.
      - 기반 완료(1.090~1.117·1.124·1.154~1.156·1.167·1.183): GumpForm·내용물·생산 Form 수명과 생산 HUD 결선([0.1 요약표](#now)). 생산 루트 유지 Idle은1.080부터 `EnsureMissionProductionDeck`에서 꺼 둔다(R6 `UpdateContents`·`Maintenance` 본체 의존, 예산 Idle은 유지).
      - [x] **R5-4c4a 1.116 수정의 원본 대조(1.230).** CP1386의 원본004644e0/종속 삭제 판정을 바탕으로 같은 보완에 정렬했다. Object 유지로 소멸 부모 재연결을 막고, Form은 통지 뒤 원래 종속 삭제가 반납한다. TYPE80/152·새 부모·재사용 슬롯 검증과 원본 대비 의도적 차이는 [1.230](docs/dotnet-canon-1230-20261129.md)에 있다. 원본 실행은 하지 않았다. [1.116](docs/dotnet-canon-1116-20261127.md) · [1.117](docs/dotnet-canon-1117-20261127.md)
      - [ ] **R5-4c4b 완전 적재 생산 사건과 내용물 정렬.** 완료 기준: 완전 적재 미션의 생산 사건과 내용물 정렬 본체가 명시 실패 없이 돌고 루트 유지 Idle을 다시 켤 수 있다(R6 Load9 의존 부분은 R6에서 확인).
      - [ ] **R5-4c4c 인벤토리·공통 HUD 패널 표시.** 완료 기준: 인벤토리·공통 HUD 패널 영역이 미션 진입 직후 L4a와 일치한다.
  - [ ] **R5-4d UberRoot·패널 결선.** 1.074 조립 진입점을 제품 진입 경로에 잇고 네 자식·메시지 공장으로 패널을 만든다(RU-3b 남음과 같은 대상). 월드 UI 그리기(kind 2)의 `월드 UI 그리기 미연결(R5-4)` 명시 실패도 여기서 닫는다. 완료 기준: 미션 진입 Root가 UberRoot 패널을 소유하고 UI kind가 명시 실패 없이 그려진다.
    - 진행: 채팅·구분선 사건 라우터(1.089), 실제 네 공장·현재 전역/입력/도킹 adapter의 제품 설치와 생산/NSInfo 재생성(1.193, 집중61/61), Root Runtime 반납 입구(1.196, 집중40/40), HUD 자식/도킹 재사용(1.200), H-1 선행인 실제 배경 GIF/구름 File·전체 메시지/팔레트 부모와 입력·소멸(1.245, 집중83·실제 네 경로). [1.193](docs/dotnet-canon-1193-20261128.md) · [1.200](docs/dotnet-canon-1200-20261128.md) · [1.245](docs/dotnet-canon-1245-20261129.md)
    - 남음: 전체 State/Replace 자동 호출(`ReplaceNativeUberRoot` 입구, [H-1f](#now))·자동 미션 Root 진입·kind 2 출력.
- [ ] **R5-5 가장자리 스크롤·전체 대조(D2).** 전체화면 가장자리 스크롤과 34경로 진입·N프레임 뒤 L4a 차이 0. 완료 기준: D2 판정을 닫는다.
  - [ ] **R5-5a 전체화면 가장자리 스크롤.** AGENTS 요구대로 전체화면에서 커서가 화면 끝에 닿으면 카메라를 옮긴다(옵션 끔 존중, Pan 본체는 1.050). 완료 기준: 네 방향·옵션 끔·창 모드를 집중 검사한다.
  - [ ] **R5-5b 34경로 L4a 대조.** 진입 직후와 N프레임 뒤 34경로 논리 화면을 cpp와 비교한다. 완료 기준: 차이 0이고 압축 해제 실행과 일치한다(D2 판정).

<a id="dotnet-current-plan-20261028"></a><a id="05-실행-순서-r0r8"></a><a id="04-기존-dotnetpj-소스의-재수정-판정"></a><a id="decisions"></a><a id="08-사용자-확인이-필요한-것-확인-전까지-에이전트-기본값으로-진행"></a><a id="dotnet-user-decisions"></a>

## 2. 계속 유효한 결정

- **원본 10.78 경계 보존.** 화면은 8비트 인덱스 버퍼·256색 팔레트, MonoGame은 창·입력·오디오 장치·최종 출력이다. cpppj의 파일/클래스·호출 순서·부작용·정수 폭·float32 저장·목록·난수·PATCH 50바이트 슬롯 배치를 보존한다. 플랫폼 장치는 .NET/MonoGame으로 대체하고 OS 전용 동작은 호스트에 둔다. cpppj 미복원·보류 경계는 명시 진단으로 드러낸다. CD 10.72 제품 복원은 cpppj 범위다.
- **D1(사용자 결정).** cpppj HEAD의 요구사항 코드가 공통 파일에 섞여 있으면 함께 옮긴다. 기본 영어·보통·원본 기준 출력(내부 상한 기본75)·4:3 창 모드에서 원본 동작을 먼저 대조하고 후순위 기능은 R8에서 검증한다. 2026-11-29 출력 선택은 [기본/향상](#dotnet-output-frame-quality)으로 확정했으며 숫자 FPS를 고르는 목표는 폐기한다. 파일 장치는 사용자 루트 정책을 초기 이식부터 적용한다.
- **D2(사용자 결정,0.807 적용 완료).** 2026-11-22 사용자가 즉시 전환을 지시해 구 실행기를 제거하고 직역 호스트가 Game/Netstorm.exe를 승계했다. 기존 settings.json은 가져오지 않으며 홈의 기존 저장값을 삭제하지 않았다. 전용 자동 실행 검사16개는 은퇴시켰고 공통 부품/L1 검사는 유지한다. R5 전환/R6 삭제라는 이전 에이전트 해석은 폐기한다.
- **D3~D5(사용자 결정).** R8에서 로컬 MCP와 한국어·일본어 화면을 검증한다. 2026-11-29 언어 확장 결정에 따라 독일어·프랑스어·스페인어도13차에 포함하며, CD판 번역 조사·재사용 확정(CP1392~1393)의 공통 자료를 적용한다([DN-LANG](#dotnet-language-expansion)). Linux는 `$HOME/.netstorm/` 아래에 저장한다. Template 판독·433 Fort 왕복 검사의 기존 결정은 [Template 계획](docs/dotnet-template-storage-plan-20261101.md)에 있다.
- **사용자 지시.** 정기 전체 회귀는 4단위당 1회만 수행한다(2026-11-19). 포획/희생·특정 적 공격·승리 재현은2026-11-22 지시로캠페인1-1~1-5·스커미시에서만아군AI 활성화로허용하며나머지는사용자수동확인으로둔다.

<a id="original-parity-plan"></a>

### 2.1 원본과의 의도적 차이(9-1 결정)

같은 입력의 원본 근거를 확보해 동작 차이를 판정한다. 현 구조로 원본 경험을 재현할 수 있으면 유지하고 필요하면 구조를 바꾼다. [2026-10-10 결정과 A~F 상세](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)

| 항목 | 완료 범위와 다음 작업 |
| --- | --- |
| A 시계·고정 틱 | 프레임 명령·붕괴 스캔·정지 시각 첫 단계 완료. 나머지 정수 틱·보간·대본/브리핑 지연·틱 기반 검사 이전은 R4/R6. [첫 단계](docs/dotnet-frame-parity-20261011.md) |
| B 입력 큐 / E 부분 다시 그리기 | 40칸 입력 큐 본체는 R1 완료, 실제 사건 소비는 R6. dirty 영역 표시 경로는 R5. |
| C 설정 / D 프레임 대기 / F 실행 환경 | 사용자 루트 `options.cfg` 저장 시점과 전체화면 재실행, 양보 대기 프레임 시간, 중복 실행·창 크기 등 관측 동작은 R7에서 판정한다. |

<a id="dotnet-r8-requirements"></a><a id="agents-reflection"></a>

## 3. AGENTS 4~15차 — R8 반영 범위

현행 AGENTS 변경은 갈무리11 지정 `2c8ca3bf8`, 15차 추가 `faecb9cbd`, 실행 파일 아이콘 `d047bf9a3`([0.4](#exe-icon)), webpj favicon `11b16b778`(DN 해당 없음), 인계 문서 정리 규칙 `1fc63cb1a`(문서 관리만, 2026-11-23 이후 정리에 적용), 해상도 정책 `33aae129b`(2026-11-28: 4차 와이드 최대 1280×720·세로는 화면비에 따라 800·960·1024, 8차 FSR 목록에 1920×1080 추가·FSR 실질 해상도 1280×720, [3.2](#dotnet-resolution-1280))까지 확인했다(2026-11-29 재확인). 아래는 새 경로 기준이다.

| 차수 | 처리 및 검증 |
| --- | --- |
| 4 로컬 MCP·와이드 | stdio JSON-RPC로 모든 조작·상태 조회·화면 캡처·소리 포함 녹화. 기본 논리 크기는 최대1280×720·800·960·1024(16:9·16:10·4:3·5:4), 그래픽 크기 유지. [DN-RES-1~4 체크(3.2)](#dotnet-resolution-1280)·[계획](docs/dotnet-resolution-1280-plan-20261128.md). [MCP](docs/exe/cpp-mcp-server-20261106.md) · [와이드](docs/exe/cpp-wide-resolution-20261106.md) |
| 5 사용자 데이터 | Windows `%USERPROFILE%\Saved Games\Netstorm\` 아래 모든 런타임 생성물. 설정·진행은 `Saves/`, 맵은 설치 경로와 `CustomMaps/` 양쪽 읽기, 새 Edit 맵은 `CustomMaps/` 저장. 목록 무제한 스크롤과 읽기 전용 설치 확인. [cpppj 사용자 루트](docs/exe/cpp-user-data-root-20261105.md) · DN 결선 완료: 1.041 옵션 경로·1.042 CustomMaps 읽기·저장·1.043 목록 스크롤·1.044 읽기 전용 확인(단위 문서 제목의 `WP-5a~d`는 [1.1](#r4-detail) WP-5 RawGunTarget과 다른 묶음) |
| 6 한국어 | 외부 갈무리11과 한국어 명칭 규칙. 표시용 부호화·`DisplayTextInput`의 선행 이식을 화면·번역과 연결한다. [전환 체크](#korean-font-change) |
| 7 오류·로그 | 공통 오류/예외 처리와 상세 로그(`logs/yyyyMMddHHmmss.log`), 시작 실패부터 추적 가능해야 한다. [cpppj 로그](docs/exe/cpp-error-log-20261111.md) |
| 8 AA·FSR 1.0 | AA는 Options에서 별도 선택하며 기본OFF. **2026-11-29 후속:** FSR은 가로1280 초과 지원 해상도에서 자동ON,1280 이하로 낮추면 자동OFF·저장하며 FSR 직접 선택 항목은 지원 여부와 관계없이 제거한다. 미지원 환경에서는1280 초과 해상도를 선택할 수 없다. 지원 환경의1920·2560·3840 폭/네 화면비는 같은 화면비의1280 입력에서 확대한다.3840의16:9·16:10·4:3·5:4 높이는2160·2400·2880·3072. **DN 미완료**, [DN-RES 체크(3.2)](#dotnet-resolution-1280)·[계획](docs/dotnet-resolution-1280-plan-20261128.md)·[CP1389 계약](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md). |
| 9 시나리오 Edit | 새 맵 기본 `.english` 자동 생성, 누락 시 Test Battle 종료 오류 교정, 편집 UI에서 초기 SP·테크·플레이어·동맹 수정. [cpppj 편집](docs/exe/cpp-scenario-s3-ui-20261111.md) |
| 10 알려진 버그 | cpppj의 34건 판정과 수정 10건을 해당 파일의 이식·검증에 반영하고 NB 번호를 기록한다. [판정표](docs/exe/cpp-known-bugs-status-20261111.md) |
| 11 난이도 | Options 행과 AI 배율 부품 선행. 기본은 보통(원본), 쉬움은 적 AI의 다리·생산 주기 ×4와 채취 유닛 절반(최소 1), 어려움은 적 AI의 주기 ×½. 동맹 판정 포함. [cpppj 난이도](docs/exe/cpp-difficulty-d-20261111.md) |
| 12 스커미시 | Campaign에서 시작/취소, 적 수·AI별 난이도/동맹, 금지 유닛 최대 5개(Outpost 포함). 멀티플레이 규칙의 임의 섬·간헐천. **2026-11-29 사용자 표시 요구:** 선택 표시는 `*` 문자열 대신 기존 Options와 같은 `$Checked=라벨,명령,인자,선택값,활성값` → `MenuGumpControls.AddChecked` → `MenuGumpDraw`의 선택 아이콘을 재사용한다. 현재 DN에는 Campaign의 `Patch1101.Skirmish` 항목 삽입만 있고 해당 설정 화면·선택 표시 생성기가 없어 이번에 교체할 구현은 없었다. 화면 구현 시 AI 수·개별 난이도·동맹·금지 유닛 모두 이 계약으로 확인한다. [조사 근거](docs/dotnet-skirmish-selection-scope-20261129.md) · [cpppj 스커미시](docs/exe/cpp-skirmish-sk-20261111.md) |
| 13 기타 언어 | 일본어와 신규 독일어·프랑스어·스페인어를 포함해 영어·한국어와 총6개 언어를 목표로 한다. **CP1392~1394·WB E1504 완료, DN 구현 미착수.** 일본어 UI·공식43본문/help128주제와 신규3개 언어 모두 cpppj가 확정한 공통 자료(`assets/lang/`)를 적용한다. 외부 글꼴·영어 대체·선택/저장/재실행을 [DN-LANG-1~4](#dotnet-language-expansion)에서 검증한다. [공통 계획](LEFT_JOBS.md#language-expansion) |
| 14 QuickJS | quickjs-ng 엔진 탑재·자체 검사·라이선스 동봉. **2026-11-23 사용자 결정: 모딩 지원** — webpj 이름 체계의 공통 모드 API를 QuickJS로 제공하고 게임 로직은 C#을 유지한다. cpppj도2026-11-29 결정으로 CP-MOD-1~5 대상이며제품1428·배포1429에서1~5 전체를 완료했다. 결정·세부 단위는 [3.1](#dotnet-modding). [cpppj 엔진 계약](docs/exe/cpp-quickjs-engine-20261111.md) |
| **15 Reset All** | **미착수.** Options 맨 아래에 Reset All을 제공한다. 취소 시 현재 설정·진행을 보존하고 확인 시 `options.cfg`를 포함한 설정·게임 진행을 초기화한 뒤 종료한다. 다시 실행해 최초 상태를 검증한다. cpppj1325에서 확인/취소·초기화·종료와 최초 상태 복원을 구현했다(2026-11-22). DN은 해당 Source를 옮길 때 대조한다. [AGENTS.md](AGENTS.md) |

**공통 완료 사항.** 기존 배포의 `Netstorm.exe` 이름과 압축 스크립트, 11.01·Credits 3항목·HJOW/AI 크레딧 및 카피라이트(0.150·0.342), 폐기 클라이언트 유효성 검사 비활성·외부 접속 문서화(0.151). 0.807에서 직역 호스트가 `Netstorm.exe` 이름을 승계하고 원본 아이콘을 EXE/ZIP에 적용했다(창 표시 확인은 [0.4](#exe-icon)). 새 소비자가 생기면 외부 접속 목록을 갱신한다. [배포 스크립트](dotnetpj/package-dotnetpj.ps1) · [외부 접속](docs/dotnet-external-endpoints-20261103.md)

<a id="dotnet-modding"></a>

### 3.1 14차 모딩 — QuickJS + webpj 이름 체계의 공통 모드 API (2026-11-23 사용자 결정)

**결정.**
- dotnetpj에 QuickJS(quickjs-ng, cpppj와 같은 v0.18.0 소스·provenance `cpppj/third_party/quickjs-ng`)를 탑재해 다른 사용자가 기능을 더하는 모딩을 지원한다.
- 모드 API는 webpj의 함수·클래스 이름 체계를 따른다. webpj 내부 모듈(`Raw*`·원문 주소식 이름 등)을 그대로 노출하지 않고, 이름·형태를 webpj에 맞춘 얇은 공개 계약을 정한다. webpj가 기준 구현이고(브라우저 JS라 엔진 불필요) dotnetpj는 같은 계약을 QuickJS 바인딩으로 제공한다. 계약 설계 뒤 webpj도 맞춰 바뀔 수 있다([WB 모딩 API](LEFT_JOBS.webpj.md#modding-api)).
- 게임 로직은 C#을 유지한다(로직을 JS로 옮겨 webpj 코드를 재사용하는 안은 채택하지 않음). cpppj에도 2026-11-29 사용자 결정으로 같은 계약의 CP-MOD-1~5를 적용한다(제품1428·배포1429에서1~5 전체 완료이며 D7의 추가 연동 보류를 대체, [LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)·[계획](docs/exe/cpp-modding-plan-20261129.md)). CP 진행을 DN MOD-2~5 완료로 세지 않는다.
- **2026-11-28 사용자 변경:** DN 구현은 중지한다. WB가 공통 명세를 먼저 설계해 [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)으로 확정했다(E1470). MOD-1은 이 산출물로 완료이며 WB가 기준 구현을 계속한다. DN 재개 후 MOD-2/3 → R6 해당 기능 결선 → MOD-4/5 순서로 적용한다. 이 문서 반영을 DN 엔진/게임 구현 완료로 세지 않는다.

**2026-11-30 후속 CP-POST-MOD-1/공통1430 계획 반영 완료.** CPP CP-MOD-5c1429 완료 뒤 [최종 CPP→DN 대응/선행 조건/완료 기준](docs/dotnet-modding-port-plan-20261130.md)을 작성하고 아래 단위를 세분화했다. 후속 CP-POST-MOD-2 제작자 문서는1431에서 [한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md)와 예제/배포 검증까지 완료했다. DN은 실제 지원 미구현으로 명시했다. DN 제품1.274의 사용자 중지·이식 기준1323/오라클1322·기존 복원 순서를 유지한다. 이번 문서 갱신은 DN 구현/빌드/실행/적합성 검증이 아니다.

- [x] **MOD-PLAN-CP 최종 CPP 단계/검증 근거 동기화(공통1430).** CP1396~1429의 최종 단계→아래 DN 단위와 [상세 대응표](docs/dotnet-modding-port-plan-20261130.md)를 연결했다. 네이티브 ABI/한도·비실행 AST/파일·격리/고정 수학·실제 조회/입력/세션·저장/GUI·LAN 구성/입장/실행/기존 ID 복구·실제 TCP 봇/배포 관문의 선행 조건과 완료 기준을 기록했다. DN MOD-1만 기존 완료이며 아래 구현은 미완료다.

**검토 근거(2026-11-23 측정, scratchpad 임시 실행기·헤드리스 Chromium).**
- QuickJS-ng 0.18(cpppj Release 정적 라이브러리)이 webpj 실제 ES 모듈(상대 import 포함)을 고치지 않고 불러 실행했다.
- 속도: 같은 벤치마크(webpj `IndexedSurface.drawImage` 합성·float32 수치·private 필드 클래스/Map·BigInt)에서 V8 JIT보다 5~115배(합계 약 41배), V8 인터프리터보다 2.0~2.8배 느리다. 모드 API는 이벤트·명령 단위로 하고 매 프레임·매 유닛 반복 처리를 모드에 맡기지 않는다.
- 결정론: `Math.sin`·`cos`·`atan2`·`pow`의 double 결과가 V8과 각각 2.6%·2.7%·17.3%·0.15% 다르다(2만 입력, float32로 줄이면 0건). 엔진의 이 함수들을 V8과 같은 fdlibm 구현으로 바꾼다.

**세부 단위(각각 완료 기준).**
- [x] **MOD-1 공통 모드 API 계약 v0 — WB E1470.** [확정 명세](docs/netstorm-common-mod-api-v0-20261128.md)·[API 이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[공통 예제](shared/modding/v0/examples/session-observer.nsmod.json). 이벤트/읽기 전용 조회/원래 입력 큐 명령·camelCase·정확 버전·오류/순서·독립 결정론 RNG·Math 비트 규칙·격리/자원 프로필·기본 꺼짐·DN 모드 경로를 확정했다. DN의 실제 엔진/바인딩/양쪽 적합성은 MOD-2~5 미완료로 유지한다. 브라우저의 hardMemoryLimit/hardStackLimit=false와 DN의16MiB/256KiB 강제 한도를 구분한다.
- [ ] **MOD-2 QuickJS 엔진 탑재.** quickjs-ng를 win-x64 네이티브 라이브러리로 빌드해(ARM64·Linux는 후순위) `Netstorm.Game` 배포에 넣고 얇은 C 래퍼 + P/Invoke로 런타임·컨텍스트·평가를 감싼다. quickjs-libc는 넣지 않고 한도는 cpppj `ScriptEngineLimits`와 같게 둔다. 완료 기준: cpppj `--quickjs-selftest` 6항목과 같은 자체 검사 통과, 배포 ZIP에 라이브러리·라이선스 포함.
- [ ] **MOD-3 모듈 로더·호스트 shim.** 모드 폴더 안 ES 모듈만 불러오는 로더, `console`/`print` → 7차 로그, 계약이 요구하는 최소 전역, `Math.sin/cos/atan2/pow`의 고정 JS 구현 주입. E1480 실제 브라우저/Node의`cos(0.1)`1ulp 차이로 native V8 기준을 교정했다. 공통`stdlib-fdlibm-js-v0` 프로필(`@stdlib/math-base-special-sin/cos/atan2/pow` 각0.3.1·WB lock 전이)을 동일 신뢰 JS prelude로 묶어 QuickJS에 먼저 적재할 수 있다. 기본 libm/다른 fdlibm 포트를 이름만으로 같다고 간주하지 않는다. 완료 기준: 공통29+256수학 벡터와 WB가 비트 일치, 모드 폴더 밖/동적/URL import 거부. 공통 패키지 정규화·모드별 RNG·동기 핸들러·전역 차단·시계/명령 장벽도 명세를 따른다. 문서 반영만 했고 구현은 미착수다.
- [ ] **MOD-4 API 바인딩.** E1471의 [같은 패키지/상태·사건/기준 출력·RNG·수학 벡터](shared/modding/v0/conformance/README.md)를 소비한다(WB 순수API 검증이며 DN 실행 아님). E1477 보강(로그인 또는 실제 AI 참가자 조회, 모드별 sequence, 경계당 결과사건1회/최대16결과·tick1회, 요청별 명령8개)을 포함한 계약 v0의 이벤트·조회·명령을 DN Client/Core에 연결한다(명령은 원본 입력 큐 경유, 원본 호출 순서 보존). 완료 기준: 공통 적합성 시험 모드 스크립트가 DN과 webpj에서 같은 결과를 낸다.
- [ ] **MOD-5 모드 관리·멀티플레이.** Options에서 모드 목록·켜기/끄기(기본 꺼짐), 모드 오류 시 그 모드만 끄고 로그, LAN(R11)에서는 참가자 모드 목록·해시 일치 검사. WB E1483의 [관리 화면/저장 경계](docs/webpj-mod-options-20261128.md)를 기준으로 새 설치/명시 교체는 꺼짐, 변경은 다음 미션, 설치 중 entry 비실행을 따른다. 옛 실행의 오류는 직렬 저장 단계에서 현재 정규화 패키지 원문을 비교해 같은 설치만 끄며 이미 교체/삭제한 항목을 덮지 않는다. Reset All에는 설치 모드도 포함한다. 완료 기준: 실제 GUI에서 켜기·끄기·오류 격리·교체 경합·초기화와 해시 불일치 시 접속 거부 확인. 인계만 갱신했고 구현은 미착수다.


**CPP 최종 단계에 따른 DN 세부 작업(1430 계획만 완료).** 각 행의 소스/검사/완료 기준은 [상세 계획](docs/dotnet-modding-port-plan-20261130.md#단계-대응과-완료-기준)에 있다. 재개 지시 후 기존 R4/R5 복원 순서를 유지하며 MOD-2/3 → R6 실제 소비자 → MOD-4/5a → R11 실제 TCP/복구 → MOD-5b/5c 순서로 진행한다. 기존 엔진 탑재·CPP 통과 수를 새 DN 성공으로 세지 않는다.

- [ ] **MOD-1-CP** 최종 공통 계약/CPP 대응표 재대조와 DN 실제 소비자 대응(기존 MOD-1 완료 유지).
- [ ] **MOD-2a/2b** 같은 QuickJS0.18.0 DLL·C ABI/PInvoke 소유/반납·자체 검사 → 모드별 VM/미션 수명·16MiB/256KiB/1,000ms 강제 한도와 오류 격리.
- [ ] **MOD-3a/3b/3c** guest 비실행 패키지/AST·경로/파일·메모리 로더 → 최소 전역/컴파일·비동기 차단/UTF16·JSON → 동일 고정JS수학285비트 벡터/독립RNG·전체 고지.
- [ ] **MOD-4a/4b/4c** R6 실제 값 사본/사건·공개 시계·미션 반납 → 원래39칸 FIFO/입력 재검증·지연 결과 → WB-DN 적합성·MOD off/원본 fixture 불변·실제 진입/대기.
- [ ] **MOD-5a1/5a2/5a3** 사용자 저장/원문 동일성·늦은 오류/실패 거래 → 지원 언어 관리UI/Reset All → 실제 파일 선택기/교체·취소/재실행·쓰기 거부 설치 관문.
- [ ] **MOD-5b1/5b2/5b3** R11 활성 목록/정확 버전/정규화·신뢰 자산 해시 → Native 앞 합의/로비/인계 → 실제 고정 원문/seed·로컬 입력 VM/기본simul/참가자별 포트·월드/SP.
- [ ] **MOD-5b4a/5b4b/5b5** Native976B 결합 별도 고정원문/seed/로컬fault/route codec → 열기 전 guard·pending/완료·reader/lease·Reset All → DN 상대 봇 실제 TCP 정상/off·로비/게임 네 불일치·기존 ID 복구/인수·삭제/오류 고정 관문. 새 ID 중도 참가 추가 안 함.
- [ ] **MOD-5c** DLL/실행 자산·예제/한국어·영어 안내·172상류 고지 포함 ZIP 전수 해시/압축 해제본·MOD/off/오류/복구·설치/보호 불변·인계/로컬 커밋.

초기 native Math 교체 제안은 최종 CP1401과 같은 `stdlib-fdlibm-js-v0` 신뢰 JS 번들 주입으로 구체화한다. float32/오차 허용으로 binary64 대조를 대신하지 않는다. INFO는 경고/오류 전까지 메모리 보관이다. 제작자 안내와 DN 배포에 이 정책을 명시한다. CP-MOD-5 최종 [배포1429](docs/exe/cpp-mod-distribution-1429-20261130.md)는 CPP 검증이며 DN은 위 관문을 별도로 수행한다.

<a id="dotnet-resolution-1280"></a>

### 3.2 4·8차 해상도 — 1280 기본 상한과 FSR 출력(DN-RES-1~4)

**기준.** AGENTS `33aae129b`(2026-11-28)와 [공통 정책](docs/resolution-policy-1280-20261128.md)(CP1384 완료)을 따른다. 기본 목록은 원본 세 해상도 + 1280×720·800·960·1024(16:9·16:10·4:3·5:4)의7행이다. FSR 사용 가능 시1920·2560·3840 폭 × 네 화면비의12출력을 더하고 입력은 같은 화면비의1280 폭이다(예 3840×2160←1280×720). 1920은 일반 렌더링 크기가 아니라 FSR 전용 출력이다. 옛1366×768·1600×900과 FSR 미지원 저장값은 가장 가까운 화면비의1280으로 복구한다. CP1384 검증을 DN 검증으로 세지 않는다. 착수 시점은 [DN 계획1.216](docs/dotnet-resolution-1280-plan-20261128.md)대로 기존 복원 순서(0.1)를 유지한다.

**2026-11-29 FSR 후속 — 인계 반영 완료·제품 구현 미완료.** 사용자가 [CP1389](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md)(`6e10db44d`)의 동작을 DN에도 적용하도록 요청했다. 가로1280 초과 해상도 선택 시 FSR이 꺼져 있어도 자동으로 켜고,1280 이하로 낮추면 켜져 있어도 자동으로 끈다. 미지원 환경은1280 초과 해상도 선택을 막고, FSR 켜기/끄기 항목은 모든 Options 경로에서 제거한다. 안티앨리어싱은 독립 선택으로 유지한다. 현행 `HostPopupMenu.cs`에는 `FSR 1.0 Upscaling` 수동 토글이 남아 있어 제거 대상이다. DN-RES 구현은 기존 복원 순서를 따른다(2026-11-29 재확인:1.229 뒤 `ScreenResolutions`·`HostOptions`·`HostPopupMenu` 변경 없음). CP 검사186건·GUI5회를 DN 검증으로 세지 않는다.

- [ ] **DN-RES-1 공유 정책과 시작 설정.**
  - 완료(1.229): `ScreenResolutions`의 기본7/FSR12 목록·지원/논리 변환·옛 값/잘못된 값/거리 동률 복구, `HostOptions`의 현재 기본 크기 복구·저장, `HostPopupMenu` 기본7행, 기본7해상도의 실제 GPU 치수·RGBA 일치. 실제 FSR 장치가 없어 지원 판정은 false다. [1.229](docs/dotnet-canon-1229-20261129.md)
  - [ ] **DN-RES-1a 표시/논리 크기 분리.** `HostOptions`에서 표시 크기와 논리 크기를 나누고 `Program`이 큰 `Screen`을 할당하기 전에 정리한다. 완료 기준: CLI·`options.cfg`·메뉴가 같은 정책을 쓰고 표시≠논리 쌍이 저장·재실행 뒤에도 같은 값으로 복구된다.
- [ ] **DN-RES-2 실제 FSR 장치.** DesktopGL 출력에 AMD 공식 EASU→RCAS를 연결한다(cpppj `third_party/fsr1` 헤더·라이선스 공유, 창/문맥 소유는 MonoGame). 먼저1.216 후보의 두 실패를 해소한다: 검사 Screen의 모드/clip 미초기화로 GPU 입력이 검정, AMD 헤더 `packHalf2x16`의 GLSL 4.2 요구. 완료 기준: 셰이더 컴파일·표면 준비 성공 뒤에만 지원을 공개하고 실패 시 같은 화면비1280으로 복구하며, 실제 GPU에서 단색/방향/가장자리 출력과 GL 상태 복원·resize/context 재생성/Dispose 수명을 확인한다.
- [ ] **DN-RES-3 메뉴와 실제 변경.** 원본 `SETSIZE` Tell부터 창·`Screen`·메뉴·입력·미션 소유자가 바뀌는 실제 호스트 변경을 잇고 미션 중 변경 허용 여부를 판정·검증한다.
  - [ ] **DN-RES-3a 목록·직접 선택 제거.** `HostPopupMenu`와 공통/게임 중 Options의 FSR 토글을 제거한다. FSR12행은 실제 장치 준비 성공 시에만 추가하고 체크는 표시 크기로 읽는다. 미지원 시 기본7행만 보이며 CLI·직접 Tell·해상도 변경 API로도1280 초과 출력을 우회할 수 없어야 한다.
  - [ ] **DN-RES-3b 자동 전환·저장 수명.** 지원되는1280 초과 해상도 선택은 `fsr1=1`,1280 이하 선택은 `fsr1=0`으로 동기화하고 저장한다. 시작 시 복구된 해상도에도 같은 정책을 적용하며 옛 수동 값은 덮어쓴다. 변경 취소는 기존 설정을 보존하고, 재시작 대기 중에는 실제 현재 표시 크기로 GPU 출력을 결정한다. 안티앨리어싱·다른 설정·진행값을 보존한다.
- [ ] **DN-RES-4 검증·배포.** 기본7행/FSR12행·화면비 교차곱과 고해상도12개 × 기본7개 왕복의 자동ON/OFF·저장/재실행·변경 취소, 모든 Options의 FSR 토글 부재를 확인한다. 미지원 시7행만 노출·고해상도 CLI/직접 Tell/API 거부·옛 고해상도 저장본의1280/FSR OFF 복구, 잘못된 쌍, 실제 GPU의 입력 역변환/레터박스·문자, fullscreen→종료→재실행도 확인한다. 출력 프레임은 숫자 60/120 선택 대신 [기본/향상](#dotnet-output-frame-quality) 계약과 조합하여 검증한다(해당 기능 미구현은 별도로 기록). 완료 기준: 해당 변경의 Client 전체 회귀, Game 배포의 FSR 라이선스 동봉, 인계·로컬 커밋. 물리 모니터·Windows 11/ARM은 사용자 확인으로 남긴다.

<a id="dotnet-output-frame-quality"></a>

### 3.3 R9 출력 프레임 — 기본/향상(DN-FR-1~4)

**참조 구현 갱신(2026-11-29).** CP1390(`8e24aa528`)은 기본/향상 설정·원본 주기 유지·완성 화면의 중간/현재 BGRA 표시와 전체 출력/커서·팔레트/장면 수명을 구현했고 배포1391도 검증했다([구현·439검사·한계](docs/exe/cpp-frame-output-1390-20261129.md)·[배포](docs/exe/cpp-frame-output-package-1391-20261129.md)). WB E1503은 기본만 사용하고 향상은 잠금이다. **아래 DN-FR은 모두 미구현이며 기존 복원 순서 뒤 R9에서 진행한다**(2026-11-29 재확인: `HostPopupMenu.cs`에 숫자 `Frame Rate` 하위 메뉴와 `Patch1101.SetFrameRate`가 그대로 있다). CP/WB 결과를 DN 완료로 세지 않는다.

**2026-11-29 확정 요구·문서 반영 완료·DN 구현 미완료.** [공통 계약 0.9](LEFT_JOBS.md#output-frame-quality)을 따른다. 이전 R9의 60/75/120 FPS 선택과 비행체 보간 보류를 대체한다. 기본은 **원본 게임 10.78**의 대상별 그림 교체·위치 계산·출력 동작이며 기본값이다. 향상은 모든 동적 출력에 중간 프레임을 보간하여 프레임 수를 2배로 하고, 재생 시간·게임 논리·공격·음향·난수·저장/네트워크 동작은 유지한다. 현행 cpppj 화면이나 한 가지 고정 FPS를 기본의 정의로 삼지 않는다. WB는 기본만 사용하고 향상은 잠금이라는 공통 예외를 유지한다.

- [ ] **DN-FR-1 메뉴·설정.** `HostPopupMenu`·공통/게임 중 Options의 숫자 FPS 선택을 기본/향상으로 교체하고 기본값·저장/재실행·옛 `maxFPS`/직접 명령/일반 실행 인자를 이행한다. 완료 기준: 두 모드만 선택 가능하고 옛 숫자 설정이 우회 적용되지 않는다. 검사 전용 고정 시각/프레임 수 제한은 제품 FPS 선택과 구별한다.
- [ ] **DN-FR-2 원본 기준·표시 분리.** 같은 실제 Client 시계·입력·Kernel·음향/난수 소유자를 유지하며 원본 대상별 기준을 확인하고 추가 표시를 논리 갱신과 분리한다. 완료 기준: 기본의 원본 대조와 같은 시각/입력의 기본·향상 논리 상태/공격·난수·저장 결과 일치다.
- [ ] **DN-FR-3 모든 출력 보간.** 이동·스프라이트·건물·투사체·효과·지형/팔레트·구름·카메라·메뉴/UI·커서·영상까지 공통 계약의 동적 출력 목록과 MonoGame 최종 표시를 연결한다. 완료 기준: 일부 비행체/좌표에 한정하지 않고 대상별 2배 표본·실제 중간 그림·동일 재생 시간을 확인한다.
- [ ] **DN-FR-4 통합 검증·배포.** 모드 선택/저장·전환·일시정지/재개·생성/삭제·장면 수명·음향 동기와 화면비/AA/FSR·성능·배포를 검증한다. 완료 기준: 기본 원본 대조·향상 논리 불변/보간 경로 누락0, 관련 검사와 실제 표시 결과·물리 주사율 한계 구분 및 인계·로컬 커밋이다. 기존 60/120 검사 결과나 CP 결과를 DN 완료로 세지 않는다.

<a id="dotnet-language-expansion"></a>

### 3.4 R8 13차 언어 확장 — DN-LANG-1~4(2026-11-29 계획)

**공통 자료 확정(CP1392~1394)·WB E1504 완료, DN 자료 적용/제품 구현 미착수.** 지원 목표는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. 기존 복원 순서를 유지하며 R8에서 적용한다. 선행 조건이던 CD판 번역 현황 조사는 CP1392에서 끝났다. 독일어는 CD·10.78 모두 TAFF39파일의 실제 번역이 있어 재사용했고, 프랑스어·스페인어의 `config`/`xlat` 2파일은 게임과 무관한 시험 자료여서 재사용을 거부하고 현행 영어 기준으로 번역했다(기계 번역+용어 교정이며 사람 문장 검수 완료가 아니다). 공통 자료는 `assets/lang/{german,french,spanish}/`(언어별 공식43본문·UI579키·`provenance.json`)이고 기존 언어 번호(프랑스어2·독일어3·스페인어4·일본어5·한국어7)를 보존한다. 악센트·ß·ñ·¿/¡는 원본 비트맵 글꼴에 그림이 있어 cpppj는 새 글꼴을 쓰지 않았다. [원천·공통 자료](docs/language-expansion-20261129.md) · [WB 적용](docs/webpj-six-languages-20261129.md). CD10.72 실행 복원 보류와 번역 자료 조사를 구별하고 CP/WB의 조사·검증을 DN 구현 완료로 세지 않는다.

- [ ] **DN-LANG-1 원천·재사용 대응 확인.** CP-LANG-1~2의 CD10.72/10.78/현행 영어 조사표에서 언어별 실제 번역·누락·인코딩·키/본문 대응을 확인한다. 완료 기준: 신규3개 언어의 재사용 출처와 보완 대상이 명확하고 별도 중복 번역을 시작하지 않는다. 선행 자료는 확보됐다: [공통 조사·자료](docs/language-expansion-20261129.md)·[조사 JSON](docs/language-source-audit-20261129.json)·`assets/lang/<언어>/provenance.json`(CP1392~1393).
- [ ] **DN-LANG-2 공통 번역 자산 적용.** 일본어 확정본과 CP-LANG-3의 독일어·프랑스어·스페인어 공통 자료를 실제 로더·메뉴/Tell·미션/튜토리얼·도움말에 연결한다.11.01 추가 UI·Credits/About·튜토리얼 조건 안내39키도 포함한다. 완료 기준: 원본 재사용/신규 번역/영어 대체를 추적할 수 있고 섹션·링크·그림·치환자·대본 명령과 게임 초기값을 보존한다.
- [ ] **DN-LANG-3 선택·설정·글꼴.** 실제 Game의 언어 선택·사용자 홈 설정/재실행·영어 대체와6개 언어 출력을 연결한다. 갈무리11·Noto Sans JP 정책을 유지하고 신규 언어의 악센트·합자·ß·ñ·¿/¡ 및 긴 문장/줄바꿈을 점검한다. 완료 기준: 기존 언어 식별자/설정이 유지되고 필요한 글꼴은 실행 파일에 내장하지 않고 외부 `fonts/`에 배치된다.
- [ ] **DN-LANG-4 검증·배포·인계.**6개 언어별 선택/저장/재실행·UI/도움말/미션 본문·영어 대체와 화면비별 잘림/문자·관련 검사·배포 ZIP의 번역/글꼴/라이선스를 확인한다. 완료 기준: DN 실제 경로의 결과와 남은 사람 문장 검수를 구별해 기록하고 인계·로컬 커밋을 마친다. 기존 CP/WB 결과나 영어 대체만으로 번역 완료를 판정하지 않는다.

<a id="resync-scope"></a><a id="cpppj-requests"></a><a id="dotnet-inventory"></a>

## 4. cpppj 동기화와 이식 목록

- **cpppj 현행은 제품1428/11.01·최신 ZIP1431(6개 언어·CP-MOD-1~5 전체 완료)다.** DN 이식 기준1323/오라클1322를 임의로 올리지 않는다.1328~1330 추가 요구는0.1, 일본어43본문/help128주제는 R8 13차, 1345의 확장 AI 이름31BYTE 제한은 언어 무관 후속, 도움말/LAN1363~1375는 DN-MP-01~08, 튜토리얼1371~1372는 [DN-TUT-1~4](#tutorial-objective-port), 로그1377은 R8 7차/해당 소비자 재대조, 정지 커서1382·튜토리얼 가격/난이도1383은 DN1.215에서 반영, 1280 해상도1384·FSR 자동 전환/토글 제거1389는 [3.2 DN-RES](#dotnet-resolution-1280), 생산 격자1386은 DN1.230, 스커미시 선택 표시1387은 R8 12차, 출력 프레임1390~1391은 [3.3 DN-FR](#dotnet-output-frame-quality), 6개 언어1392~1394는 [3.4 DN-LANG](#dotnet-language-expansion)에서 확인한다. cpppj 모딩 CP-MOD-1~5는1429에서 전체 완료했고,1430의 최종 단계 계획 동기화에 따라 DN은 [3.1](#dotnet-modding)을 따른다. 기존 변경 파일/base별 상세는 [정리 전4절](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)에 있다. 현재 재대조를 수행한 것으로 세지 않으며 각 소비자·fixture·검사까지 확인한 뒤 PORT_MAP base를 올린다. CP1380 사용자 결정대로 전투 중 새 ID 참가는 추가하지 않는다. [공통 현행](LEFT_JOBS.md)
- **기존 재대조 규칙.** CPP 소스는 커밋된 HEAD를 사용한다. 해당 소비자를 옮길 때 바뀐 cpp 소스·fixture·검사를 함께 확인하고, cpppj 테스트 자동 플레이와 관전 경계는 R5/R6에서 잇는다. [오라클 자동 플레이](docs/testing/cpp-autoplay-test-guide.md)
- **현재 집계(2026-11-30, 1.305 기준).** PORT_MAP 물리2,232줄/자료2,227행(port1,550·L1 537·session140), fixture572개다. `port_inventory.py`의 실제 관측은 CPP1,272단위174,754줄 중 DN 대응772단위126,203줄·미대응500단위48,551줄이다. 일부 결선을 전체 CPP 부모 이식 완료로 세지 않는다. RawSurfaceBomb.cpp의 장기 어댑터를 연결했으며 실제 Game의 후단 결합은 남는다. [근거](docs/dotnet-canon-1305-20261130.md)
- **PORT_MAP base 재대조 대기(2026-11-29 재집계).** 행의 base 뒤 cpp가 바뀐 행은378행/cpp146파일이다(고유 base564개마다 `git diff --name-only <base> HEAD -- cpppj/src` 한 번씩). 지난 정리(`0fc72ed53`) 뒤 CP1386·1387·1389·1390·1393이 바꾼 cpppj/src 23파일 중 대응표에 있는 것은10파일이다: `ClientMain.cpp`(49행 모두 미갱신)·`ClientMain.h`(25)·`UberGump.cpp`(10)·`Screen.cpp`(6)·`RawProductionControls.cpp`(6행 중5)·`BaseFile.cpp`(3)·`Screen.h`(2)·`ClientTitleBitmaps.cpp`(2)·`LanguageOptions.h`(1)·`ProductPresentation.cpp`(1). 대응표 밖13파일은 `FrameInterpolation`·`FrameRateOption`·`GpuPresenter`(각 .cpp/.h, DN-FR)·`RawGameMenus`(.cpp/.h)·`SkirmishSetup.cpp`·`KoreanResources.cpp`·`EuropeanProductCatalog.inc`·`EuropeanSkirmishCatalog.inc`(DN-LANG)·`CMakeLists.txt`다. 전체에서 미갱신 행이 많은 파일은 `ClientMain.cpp`49·`RawCampaignSession.cpp`43/62·`ClientMain.h`25·`RawSurfaceWorld.cpp`14/16·`RawMenuControls.cpp`13/14·`RawCampaignSession.h`11/25이고 `TutorialInit.cpp`(1행)도 CP1383 뒤 그대로다. 해당 소비자를 옮길 때 재대조한다.
- **PORT_MAP 행 누락(2026-11-29 재집계).** `5e173e3bb`(20261124-14 DN, RU-3 등록 명부) 뒤 새로 만든 C#313파일 중97파일에 행이 없다(1.229 정리 때191파일 중101파일. 그 뒤 새122파일은 모두 등록했고 `MissionNetwork`는1.240, `NativeMainMenuState`는1.242, `HostSession.SpriteRules`는1.290에 등록). 계열별 미등록: Assets1(`RawFileName.Query`) · Net1(`RawPacketDelay`) · Client 루트29(`ClientCampaignTransport`·`ClientMeta*`15·`ClientLocalServerDiscovery`·`ClientLocalServerSearch`·`ClientChallengeLoginReply`·`ClientConnectionEndedReceiver`·`ClientRootLoginReply`·`ClientStateBattleStart`·`NativeCarrierPacketReceivers`·`NativeConstructionPacketReceivers`·`ClientContentIncomeSender`·`ClientSurfaceGlobals.Content`·`ClientDiagnosticGlobals`·`ClientTraceLog`·`RawIntroMenu`) · Audio1(`SceneMusicWorldQueries`) · Display17(`ClientPaletteGlobals`·`Screen.NativePalette`·`RawCameraCommit`·`RawCameraPresent`·`RawDrawSubmission`·`RawRendererClouds`·`RawRendererPrelude`·`RawRendererViewport`·`RawTileSprites`·`SpriteAssetViews`·`SpriteColorBinding`·`SpriteHitPointBar`·`SpriteSessionState`·`SpriteVirtualAdditional`·`SpriteVirtualFrames`·`SpriteVtableLookup`·`SpriteWorldRenderer`) · Gump11(`BattleOptionMutations`·`BattleOptionSlots`·`BattleOptionTexts`·`KnowledgeSort`·`NativeBattleInfoInput`·`NativeBattleInfoMenus`·`NativeMetaBattleDescription`·`NativeNsInfoDispatch`·`NativeNsInfoInput`·`NativePlayerInfoInput`·`StormPowerRefresh`) · Host21(`ClientStartupStep`·`HostGumpFormRuntime`·`HostMissionHudRouting`·`HostNsInfoExternalRead`·`HostProductionFormBinding`·`HostProductionUpdate`·`HostUberRoot`·`HostSession` 부분 파일14: `AiCarriers`·`AiCollectors`·`AiDrySpots`·`AiPriests`·`Camera`·`CameraHome`·`CarrierConstructionPackets`·`Cursor`·`Energy`·`Minimap`·`ObjectMenuInfo`·`ProductionMaintenance`·`SavedState`·`WorldDrawing`) · Input2(`RawCameraPan`·`RawSavedCameraKey`) · Core5(`RawCameraHome`·`RawEnergySupply`·`RawObjectCollection`·`RawTileGroupCollection`·`RawSurfaceStorage.Gump`) · Game9(`HostAudioLog`·`ClientHostGame` 부분 파일8: `Camera`·`ContentDevices`·`HudDividers`·`MissionChat`·`PaletteConstruction`·`ProductionDeck`·`SceneWorld`·`WorldDrawing`). 이 파일들의 머리 주석이 근거로 드는 cpp 중 대응표 밖 단위(`NativeMeta*`·`NativeBattleInfo*`·`RawBattleOption*`·`RawStateBattleStart`·`RawRootLoginReply`·`RawLocalServerDiscovery`·`RawPacketDelay` 등, 0.983 정리 때31단위·2,113줄, 참조만 하는 `State`·`RawMeltdown` 포함)는 행마다 대응 판정이 필요하다. 다음 PORT_MAP 갱신 때 행을 더하고 `port_inventory.py`를 다시 돌린다. 파일 목록: `git diff --name-only --diff-filter=A 5e173e3bb HEAD -- dotnetpj/src`를 PORT_MAP csharp 열과 대조한다.
- **파일 계열 목록.** 현행 [PORT_MAP](dotnetpj/PORT_MAP.tsv)과 `python -X utf8 tools/port_inventory.py --families dn`을 사용한다. 예전 단계 배정 및 대응 파일의 미완 부분은 [보관본 2.4~2.7](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)에서 찾는다. 단위 작업은 해당 계열이나 큰 파일 하나를 옮기고 검사·호스트 결선까지 확인한다.
- **cpppj 전달 항목.** 상태 덤프와 고정 시각 요청은 해결됐다. fixture 헤더·모듈 연결 상태표, `GraphTests` 슬롯 열 범위와 `ClearProcesses` 뒤 정기 조회 진단의 이전 요청은 보관본 1.4에 있다. 변경이 필요하면 사용자에게 전달한다.

<a id="verify-levels"></a><a id="user-checks"></a><a id="dotnet-constraints"></a><a id="07-계속-유효한-결정제약"></a><a id="dotnet-commands"></a><a id="dotnet-ops"></a>

## 5. 검증과 작업 규칙

- **L1** 원본 x86 fixture, **L2** 시작 상태 덤프, **L3** 고정 시계·입력열 뒤 상태 해시, **L4a** 논리 화면 픽셀, **L4b** 소리 시점·곡 선택, **L5** 자연 완주·저장·재실행. 파일 이식·집중 검사·실제 세션 결선·전체 일치를 각각 기록한다. `snapshot`과 `snapshot-output`을 구별하고 실행 근거에 SHA·시드·고정 시각·프레임·스크립트·옵션을 남긴다.
- **사용자 확인.** L5와 전체 화면/청취·MP/LAN·공격형 공중3종 실제 생산/조작은 사용자 확인 범위다. 포획·희생·특정 적 공격·승리는 캠페인1-1~1-5·스커미시에 한해 아군AI 활성화로 테스트할 수 있고 다른 미션은 사용자 확인으로 남긴다(2026-11-22). 창 실행은 AGENTS.md의 명시 확인·예외 PC 규칙을 따른다. Windows 10에서 통과하면 Windows 11 실기와 사용자 관찰만 남은 상태에서도 다음 단계로 진행한다. 물리 DPI·4K FSR·UAC는 R8 이후, `DSERR_NODRIVER` 실장치 재검사는 출력 장치가 있는 PC에서 한다. [소리 장치 기록](docs/dotnet-sound-device-20261114.md) · [공통 실행 범위](LEFT_JOBS.md#rules-verify)
- **공통 기능 경계.** CHEAT 메뉴는 Edit에서만 표시한다. 연녹색 직사각형 분석은 보류다. 폐기된 인터넷 master/root·검증·ping/진단은 비활성 상태를 유지한다. 도움말 링크와 LAN은 해당 사용자가 선택한 경로를 따른다. [공통 계약](LEFT_JOBS.md#rules-verify)
- **오라클과 자료.** `cpppj/build/bin/Release/Netstorm.exe`를 PowerShell에서 빌드한다. 실행은 `extracted/dotnet-oracle-data/` 사본과 분리한 사용자 루트로 진행하며 `originals/` 해시를 전후 확인한다. 0.606의 VM 소프트웨어 GPU 환경은 [재측정 기록](docs/dotnet-l2-0606-20261117.md)에 있다. 일반 덤프 비교와 최초 실행 검증의 옵션을 구별한다.
- **검사 명령.** `dotnet build dotnetpj/Netstorm.sln -c Release`, `dotnet test dotnetpj/Netstorm.sln -c Release`, `python -X utf8 dotnetpj/tools/cpp_sync.py`를 쓴다. 실제 TYPE 검사는 기본 데이터 또는 `NETSTORM_DATA`로 선택한 보호 자료 사본을 읽는다. 2026-11-19 사용자 지시로 정기 전체 회귀는 4단위당 1회만 수행한다(마지막1.304:최초8,357통과·실패0·음향2미실행, 정기 이후1/4·다음1.308). fixture는 사본 없이 한 소비자 프로젝트에 링크하고 `cpp_sync.py --update --add`로 매니페스트에 등록한다. GUI 명령·변이 검사·등록 규칙 전문은 보관본 6.1에 있다. [L2 도구](docs/dotnet-l2-batch-20261114.md) · [L4a 도구](dotnetpj/tools/l4a_compare.ps1) · [덤프 형식](docs/exe/cpp-session-state-dump-20261109.md)
- **착수·보호·커밋.** AGENTS.md·LEFT_JOBS.md와 이 문서, git status/log를 확인한다. dotnetpj 이식에 디컴파일은 필요 없다. AGENTS.md·기존 원본/CD 파일·README 개요·기존 fixture를 보호한다. 작업 단위마다 0.1절 재개 순서·요약표와 1.1절 체크, 단위 문서를 갱신하고 해당 파일만 `YYYYMMDD-NN DN 요약`으로 로컬 커밋한다. 단위별 완료 문장은 단위 문서에 쓰고 이 문서에는 누적하지 않는다(머리 상태 줄과 그 아래에도 단위 문단을 쌓지 않는다 — 1.080~1.229에 쌓인 96문단과1.230~1.274에 다시 쌓인0절 단위 bullet·0.1 H-1 완료 연쇄는2026-11-29 두 차례 정리에서 보관본으로 옮김. 여러 단위가 걸리는 항목은 `완료(범위)` 한 줄과 세부 `[ ]`만 두고 끝난 세부를 체크한다. 0.1은 재개 순서와 주제 표이며 단위마다 새 표 행을 만들지 않고 기존 주제 행의 단위 범위만 늘린다. 6절도 범위 행만 갱신하고 단위별 "진행" 글머리를 더하지 않는다. 0.1 재개 순서 1번에도 단위별 완료 문장을 잇지 않는다(1.031~1.076에 쌓인 것을 1.076 정리에서 보관본으로 옮김). 1.1 체크에도 단위별 `[x]` 항목을 새로 만들지 않고 기존 완료 묶음의 범위만 늘리며, 검사 기준선 줄에는 마지막 정기 뒤 단위의 집중 수만 둔다). push 금지. 새 코드·문서는 UTF-8, AGENTS 범위의 코드 주석은 설명·사용법부터 한국어로 적는다. 작업 트리 줄바꿈은 매번 `git ls-files --eol`로 실측한다(2026-11-29: 이 문서 CRLF, 보관본 혼합; 저장소 blob은 둘 다 LF·core.autocrlf=true).

<a id="regression-audit-0640"></a>

### 5.1 0.640 회귀 지연과 실패 점검

`NETSTORM_DATA` 미지정에서도 Assets 배포 자료·Core 기술 표 검사가 기본 데이터 경로를 찾도록 고쳤고, `CanonMayPlaceTests`(약 20분 → 0.64초)와 `FortObjectSaveTests`(약 14~16분 → 0.66초)의 기록 누적 방식을 바꿔 단언을 유지한 채 Release 전체 검사를 프로젝트별 합계 약 7분으로 줄였다. 원인·시간표·TRX 위치·cpppj 대응 코드 비교는 [0.732 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732)의 5.1절에 있다.

<a id="dotnet-done-index"></a><a id="dotnet-unit-records"></a><a id="dotnet-archive-log"></a>

## 6. 완료 기록과 보관

**2026-11-29 2차 문서 정리(1.274 기준).** 정리 직전 전문을 [1.274 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)에 원문 바이트·SHA-256과 함께 보존했다. 이번 문서 작업은 DN 제품 완료 단위를 올리지 않는다. 1차 정리(1.229) 기록은 1.274 보관본 6절에 있다.

- 뺀 것: 머리의 출력 프레임 결정 문단(3.3과 중복), 0절 검사 기준선 누적 이력과1.250~1.255 단위별 bullet 5개, 0.1의 중지 인계 장문·이전 재개 이력·H-1 완료 연쇄(1.231~1.274)·요약표의 `State UI·Uber·HUD·저장` 큰 셀과 정기 회귀 단위 나열, 0.1 6번과 R5-4c4a의 CP1386 대조 경과, RU-3b·R5-4d의 중복 진행 문장, 4절 행 누락의 옛 계열 서술.
- 바로잡은 것: 머리 상태 줄, 0절 실행 칸(1.250 기본 부팅·1.251 인트로), cpppj 현행(제품1391·ZIP1391→1393·1394), 모딩의 "cpppj 미진행"→CP-MOD-1~5 등록, 언어의 "CD 번역 미확인·문서 반영만"→CP1392~1394·WB E1504 완료, 중지 뒤에도 남은 "이번 goal" 표현, PORT_MAP 재대조(326행/144파일→378행/146파일)와 행 누락 분모(257→264파일), 원본 불변 근거(1.253→1.274), DN-MP-06 파일명·줄 번호, 0.2 재확인 문장, R4-6 Source·SL-9·R3 UI 배경 GIF·RU-3b의 진행 표기.
- 나눈 것: H-1을 H-1a~g 일곱 세부로 나눴다. 새 `[x]`는1.2의 인트로·타이틀 영상(1.247~1.251) 한 건이고 기존 체크 상태는 바꾸지 않았다.

| 마지막 묶음 | 현재 판정 |
| --- | --- |
| 1.034~1.076 | WP·사용자 데이터·DI·SL과 R5 표시/도크 일부, 정기7,379통과·대표3경로 M1 0/34 유지 |
| 1.077~1.079 | 공통 도움말·메뉴 배경 숨김·생산 덱 틀 부착 완료, 집중9건. [1.079](docs/dotnet-canon-1079-20261126.md) |
| 1.080~1.281 | 주제별 완료 범위와 남은 일은 [0.1 요약표](#now). R4 2/8·R5 2/5는 그대로이며 이 범위의 새 `[x]`는 R5-4c3a·3b(1.080a/b)·WP-5(1.192)·1.2 음향 HWND(1.209)·MOD-1(WB E1470)·R5-4c4a/DN-GRID-1~2(1.230)·1.2 인트로·타이틀 영상(1.247~1.251)이다. 1.080~1.120 단위별 행은 [1.229 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229) 6절에 있다. |

정기 회귀는4단위마다 수행한다. 마지막1.304 최초 전체는 Assets383·Core4,318·Client3,656 합계8,357통과·실패0·음향2미실행이다(정기 이후1/4·다음1.308). 이전1.300의 최초8,314통과·등록1실패와 목록 재배치 뒤 관련12통과는 당시 근거에 유지한다. 첫 실패와 재실행을 구별한다(1.151→1.153, 1.158→1.161, 1.184→1.186a, 1.204→1.206, 1.210→1.212, 1.232 첫Client→교정후Client, 1.268의8,173통과·중복1실패→관련2교정은 전체 재실행 통과로 바꾸지 않는다). 1.080은 최초 L2 실패와 1.080a/b 재검증을 구분하며 실제 픽셀·수명 검증을 마쳐야 닫는다. 과거 회귀/65진입/L2 수집 이력은 [정리 전6절](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)을 따른다.

- **이전 이관.** 전체 보관본은 [1.274](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)(0절 검사 기준선 이력·1.250~1.255 단위 bullet·0.1 H-1 완료 연쇄와 재개 이력·요약표 큰 셀) · [1.229](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229)(머리·0.1의 1.080~1.229 단위/중지 문단 96개·검사 기준선 이력·6절 1.080~1.120 단위별 행) · [1.079](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)(정리1381: 0.1 주제별 상세/선행 완료 나열·6절 완료 연혁) · [1.076](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)(R4 체크의 WP·DI·SL·R5 조각 원문 `[x]`·1.031~1.076 단위 문장) · [1.030](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)(0.1 요약표 1.004~1.030 단위별 행·R4-5 하위 행동 나열·RU와 전송·수신 완료 세부·R4-7 하위 체크·6절 0.969~0.998 나열) · [0.983](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0983)(1.1 전송·수신 단위별 `[x]` 25개·0.1 선행 완료 나열·검사 기준선 집중 수·6절 0.969~0.983 행) · [0.950](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0950)(0.1 요약표 0.901~0.950 단위별 행 38개·RU-3 단위별 완료 나열·6절 0.901~0.909 행) · [0.900](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0900)(0.1 재개 인계 연쇄·6절 0.845~0.900 행·R4-2 완료 문장과 1.2 플레어·건설 문장) · [0.837](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0837)(0.1 중지 인계·R4-6 완료 bullet 12개·6절 0.798~0.822 행) · [0.797](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0797)(재개 순서·주제별 표·R4-6 완료 bullet 29건) · [0.732](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732)(0.1 단위별 완료 문장 88건) · [0.635](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261119-through-0635)(R4 체크 단위별 문장 22건) · [0.613](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)(경과·중복 체크·이식량·AGENTS 이력·파일별 목록·명령 예시) · [0.545](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261115-through-0545)이다. 각 이관에서 옮긴 것·바로잡은 것의 목록은 바로 다음 보관본의 6절에 있고(0.983 이관 기록은 1.030 보관본, 1.030 이관 기록은 1.076 보관본, 1.076 이관 기록은 1.079 보관본, 정리1381 기록은 1.229 보관본, 1.229 정리 기록은 1.274 보관본의 6절), 그 이전은 보관 파일 머리의 날짜별 색인을 본다. 아래는 이전 문서에서 참조하는 앵커다. 같은 이름의 상세는 보관본에 있다.

<a id="018-단위-기록--r0-4-네-번째-묶음-사제-panic기도와-회복-허용-2026-10-28-hjow-athlon"></a><a id="dotnet-current-plan-20261022"></a><a id="legacy-dotnet-031"></a><a id="legacy-dotnet-032"></a><a id="legacy-dotnet-033"></a><a id="legacy-dotnet-038"></a><a id="legacy-dotnet-039"></a><a id="legacy-dotnet-040"></a><a id="legacy-dotnet-041"></a><a id="legacy-dotnet-042"></a><a id="legacy-dotnet-043"></a><a id="legacy-dotnet-044"></a><a id="legacy-dotnet-045"></a><a id="legacy-dotnet-046"></a><a id="legacy-dotnet-047"></a><a id="legacy-dotnet-048"></a><a id="legacy-dotnet-049"></a><a id="legacy-dotnet-050"></a><a id="legacy-dotnet-052"></a><a id="legacy-dotnet-053"></a><a id="legacy-dotnet-055"></a><a id="legacy-dotnet-056"></a><a id="legacy-dotnet-057"></a><a id="legacy-dotnet-058"></a><a id="legacy-dotnet-059"></a><a id="legacy-dotnet-064"></a><a id="legacy-dotnet-065"></a><a id="legacy-dotnet-066"></a><a id="legacy-dotnet-067"></a><a id="legacy-dotnet-068"></a><a id="legacy-dotnet-069"></a><a id="legacy-dotnet-070"></a><a id="legacy-dotnet-071"></a><a id="legacy-dotnet-072"></a><a id="legacy-dotnet-073"></a><a id="legacy-dotnet-074"></a><a id="legacy-dotnet-075"></a><a id="legacy-dotnet-077"></a><a id="legacy-dotnet-078"></a><a id="legacy-dotnet-079"></a><a id="legacy-dotnet-080"></a><a id="legacy-dotnet-082"></a><a id="legacy-dotnet-083"></a><a id="legacy-dotnet-084"></a><a id="legacy-dotnet-088"></a><a id="legacy-dotnet-092"></a><a id="legacy-dotnet-093"></a><a id="legacy-dotnet-094"></a><a id="legacy-dotnet-096"></a><a id="legacy-dotnet-097"></a><a id="legacy-dotnet-098"></a><a id="legacy-dotnet-099"></a><a id="legacy-dotnet-100"></a><a id="legacy-dotnet-101"></a><a id="legacy-dotnet-102"></a><a id="legacy-dotnet-103"></a><a id="legacy-dotnet-104"></a><a id="legacy-dotnet-105"></a><a id="legacy-dotnet-106"></a><a id="legacy-dotnet-107"></a><a id="legacy-dotnet-history"></a><a id="sid-session-plan"></a>
