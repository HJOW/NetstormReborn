# LEFT_JOBS.dotnetpj — 현행 상태와 남은 작업

**2026-12-04 제품1.679(DN-ARC0-2·H-1f3a1 완료) · 별도 요청1.441 완료 · R4 2/8 · R5 2/5 · 아직 플레이 불가 · 다음 순서: [0.1](#now) H-1f3a2~a5 → H-1f3b~c → H-1f4a~c → H-1g1~3 → H-2 → H-3 → R5-4c3c → R5-4c4 → R5-4d → R5-3 → R5-5 → R6 · 정기1.676 9,400통과·음향2미실행 · L2 1.175 0/34 · fixture635/PORT_MAP2,621줄 · cpppj 제품1444·ZIP1431(배포 제품1428)(DN 이식 기준1323 유지; MOD 계획 동기화1430) · DN 미구현 후속: 아크 스파이어 실제 회귀 DN-ARC0-3·튜토리얼 안내 DN-TUT-1~4·최초 Edit 로딩창 DN-EDLOAD-1~2·해상도/FSR DN-RES-1~4·출력 프레임 DN-FR-1~4·6개 언어 DN-LANG-1~4·모딩 MOD-1-CP·MOD-2~5·16차 DLSS 4.5 DN-DLSS-1~3**

현행 인계는 이 문서가 기준이다. 정리 직전 전문과 1.440~1.564에 쌓인 문장(0.1 현재 위치와 최근 완료 1.509~1.544 문단, H-1f3a의 1.477~1.564 누적 문장, 요약표 `H-1f1c·H-1f2` 큰 셀, 4절 옛 집계, 6절 2026-12-02 2차 정리 기록과 정기 수치)은 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)에 있다. H-1f3a의 1.442~1.464·1.465~1.476 누적 상세는 [1.464](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-h1f3a-1464)·[1.476](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-h1f3a-1476) 상세 보관에, 1.416~1.439에 쌓인 문장은 [1.439 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)에 있다. 그 이전 보관본과 각 보관본에 옮긴 것은 [6절](#dotnet-archive-log)이 안내한다. 단위 근거는 `docs/dotnet-canon-0NNN-*.md`·`docs/dotnet-canon-1NNN-*.md`(1.215는 [사용자 후속](docs/game-user-followups-20261128.md), 1.216은 [해상도 계획](docs/dotnet-resolution-1280-plan-20261128.md), 1.415는 [메뉴 높이](docs/main-menu-full-height-20261201.md))다. cpppj·공통은 [LEFT_JOBS.md](LEFT_JOBS.md), 웹은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)가 기준이다.

<a id="dotnet-overview"></a>

## 0. 현재 상태와 다음 작업

| 경로 | 실행·플레이 | 원본과의 동일성 |
| --- | --- | --- |
| 유일한 실행 경로 `Netstorm.Game` (`Netstorm.exe`) + 내부 `Netstorm.Client` | 0.807에서 구 근사 실행기를 제거하고 직역 호스트가 이름을 승계했다. 기본 실행은 타이틀 그림 뒤 메인 메뉴로 부팅하고(1.250), 인트로 영상을 감지하면 생기는 메뉴 Intro 단추가 배포에 든 영어·독일어 SMK를 재생한다(1.251). 타이틀·메뉴·도움말·Options·Credits·캠페인 선택·Edit 목록과 이름 창이 동작한다. 개발용 `--mission <키> --handle <이름>`으로 일반31미션의 시작 상태 일부를 조립한다. 미션 화면은 카메라·타일·HUD 일부를 연결했고 일반 객체 kind 0(1.147)·타일 묶음(1.150)·건설 표시 kind 3(1.152)을 공통 출력기에 제출한다. 다리 수명 숫자·메타 Rig 그림·상태 효과·나머지 HUD·입력·규칙과 메뉴↔미션의 원문 State 부모([H](#now))는 미완료여서 아직 플레이 불가다. | 1024×768 메뉴 **12장면**의 논리 BMP가 cpppj와 바이트 일치했다(0.381~0.388). L2는 **0/34**(데모 3경로 DN 진입은 0.998에서 연결해 34경로 모두 대조)이다. 미션 진입 L4a는 `thewarbegins` 100프레임 89.0096% 불일치(1.076)이며, 1.148의 다른 75프레임 비교는 CPP와 32,836/786,432픽셀 차이다. 1.177의 별도 40프레임은 31,214픽셀 차이다. 두 조건은 별도 관측이고 L3·L4b·L5는 미착수다. 1.414까지 대표3경로 f90 덤프(1.173 기준)와 1-1 여섯 논리 화면(1.189 기준)은 바뀌지 않았다(1.238 이후 단위 문서의 반복 확인; 1.416~1.439 단위 문서는 대표3미션120프레임 종료0만 기록). |

- **새 후순위 요구(2026-12-01 AGENTS).** dotnetpj 16차 DLSS 4.5 도입 검토는 [3.5 DN-DLSS-1~3](#dotnet-dlss)에, Linux x86-64·Apple Silicon Mac 후순위와 `$HOME/.netstorm` 저장은 1절 R10·2절 D3~D5에 반영했다. 둘 다 검토·구현은 아직 하지 않았다.
- **검사 기준선.** 1.676 독립 새 빌드 정기 회귀는 Assets383·Core4,561·Client4,456 합계9,400건이 통과했고 음향 실장치2건은 건너뛰었다([검증](docs/dotnet-canon-1676-20261204.md)). 1.677 및 1.679 코드는 이 빌드에 포함되지 않는다. 실제 디스플레이 전체화면과 다른 OS는 아직 남는다. 다음 정기는 [5절](#regression-next)을 따른다.
- **L2 기준선.** 1.175의 현행 34경로(31미션·3데모) 68회 진입/대기는 모두 종료0·오류0, 원본 1,392파일은 전후 불변이다. 전체 행 일치 0/34이며 일반31경로는 cpp_only997·dn_only21, 공통 SID 101,731개 중 소유자 일치 97,413개·전체 슬롯 일치 76,643개다. 이전 0.998의 소유자 일치 90,434개·슬롯 일치 72,783개보다 늘었으나 CPP 실행본도 달라 단일 변경의 효과로 단정하지 않는다. 34경로 모두 같은 90프레임의 게임 시각은 서로 다르며, 이 수집은 동일 게임 시각의 L2 동등성을 검증하지 않는다. 1.176은 1-1 한 시점의 게임 시각만 정렬했으며 양쪽 시작·진행 상태 정렬과 전체 M1은 여전히 미완료다. [1.175](docs/dotnet-canon-1175-20261128.md) · [시각 경로](docs/dotnet-canon-1173-20261128.md) · [0.998](docs/dotnet-canon-0998-20261125.md) · [격차 분석](docs/dotnet-l2-0606-20261117.md)

<a id="now"></a><a id="09-바로-다음-작업"></a><a id="r4-board"></a>

### 0.1 재개 순서와 최근 완료 요약

<a id="dotnet-pause-1274-20261129"></a><a id="resume-1394-1395"></a>

**현재 위치(2026-12-04, 제품1.679).** H-1f1(후반 UI 장치·꼬리·최종 공개, 1.285~1.432)과 H-1f2(자동 Fort State, 1.433~1.439)를 닫았고 1.440~1.564는 H-1f3a(tail InstallUi와 여섯 준비 합동 복귀)를 진행했다. 1.442~1.511은 여섯 준비·Devastation 설치 위치·커서/HUD/월드 표시·내려놓기·복구 저장·입력 분배, 1.512~1.564는 Devastation 효과 표 선행과 메타 그림·Rig·메타맵 주기·장면·참가자/전투/NSInfo 패킷·항해 오류·객체 안내다. 주제별 범위는 아래 요약표, 단위별 수치·최초 실패는 각 단위 문서와 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)에 있다. 마지막 1.564는 객체 안내를 같은 실제 Gump·문자·스타일 트리의 별도 소유자(`HostObjectHintGump`)로 연결했다([근거](docs/dotnet-canon-1564-20261203.md)). 1.565에서 DN-ARC0-1을 완료하고 이웃 대응표 base를 CP1444로 올렸다([근거](docs/dotnet-canon-1565-20261204.md)). 현재 프레임/TYPE·권한/MissionPost·레벨·공간/플레어/피해·Runtime pin을 초기 사본이나 임시 owner로 대신하지 않는다. 정지/시간 메시지의 실제 키·Root/정기·로그인 호출자와 기존 펜스 정기/이웃 갱신 잔여는 R6/R11이다. R4 2/8·R5 2/5·L2 0/34·아직 플레이 불가·DN 기준1323 유지다.

**최근 완료(1.593~1.607).** 메타 참가자의 카메라·monitor·원본 섬 bitmap·실제 Session/CS·이름표·생성 장치를 현재 Game과 0x20 기본 분배기에 연결했다. 내부 복합 수송은 실제 Game 전역과 장기 시계로 생성·재결합할 수 있다. 원본 x86 섬 bitmap 12행 전체 픽셀과 실제 Game 수송·수신 경계를 검사했다. 세부와 각 검사 결과는 [1.593~1.600](docs/dotnet-canon-1600-20261204.md), [1.601](docs/dotnet-canon-1601-20261204.md), [1.605](docs/dotnet-canon-1605-20261204.md), [1.607](docs/dotnet-canon-1607-20261204.md) 및 번호별 단위 문서에 있다. 수송을 실제 World/로그인 수명에서 호출하는 부분은 남는다.

**최근 진행(1.608~1.611).** 패킷 등록의 실제 Session Runtime 명시 반납을 수신 복귀까지 지연하는 대여를 구현해 실제 Session과 수송 집중43건 통과 뒤 Session 정리 관문까지 보완한 집중43건도 통과했다([진행](docs/dotnet-canon-1608-20261204.md)). 이전 구현의 정기 회귀는 중지했고 새 구현의 정기9,285건이 통과했다(`extracted/dotnet-1608-full-final.log`). 1.609의 실제 복합 수송·세션 등록 서비스도 구현해 수신·반납 집중3건이 통과했다([진행](docs/dotnet-canon-1609-20261204.md)). 1.610에서 Session의 같은 Runtime·Registry 소유와 정리 결선을 구현해 집중4건이 통과했다([진행](docs/dotnet-canon-1610-20261204.md)). 1.611에서 실제 Game의 같은 Session·Runtime에 수송을 생성·대여하는 진입점을 구현해 집중3건이 통과했다([진행](docs/dotnet-canon-1611-20261204.md)). 원본 World/로그인 상태의 호출자는 후속이다.

**1.612 완료·후속 진행.** 내부 수송 소유 노드의 실제 반납을 연결하고 Game 검사를 직렬화했다. 현재 Session의 0x20 지형 관문·선행 기록 검사와 집중45건, 정기9,290건이 통과했다([근거](docs/dotnet-canon-1612-20261204.md)). 1.613~1.615의 실제 큐 전투 객체·참가자 표시·전투 Rig 생성과 반납을 완료했다([1.613](docs/dotnet-canon-1613-20261204.md), [1.614](docs/dotnet-canon-1614-20261204.md), [1.615](docs/dotnet-canon-1615-20261204.md)). 1.616에서 참가자 번호 이식 오류를 수정해 실제 입장 Rig와 관련 집중16건 및 정기9,294건이 통과했다([진행](docs/dotnet-canon-1616-20261204.md)). 1.617에서 실제 수송 항해 오류의 참가자 객체 안내를 완료했다([진행](docs/dotnet-canon-1617-20261204.md)). 자연 World/로그인 호출은 후속이다.

**1.618~1.619 완료.** 참가자 생성의 길드 버퍼·필드 폭·구독자 참조·표시 실패 접두를 원본에 맞춰 수정하고 집중24건이 통과했다([진행](docs/dotnet-canon-1618-20261204.md)). 실제 수송의 0x22 이동과 Rig 목표 갱신 검사도 완료했다([진행](docs/dotnet-canon-1619-20261204.md)). 1.616 정기는 수정 전 빌드이므로 이 수정에 대한 전체 회귀가 아니다.

**1.620 완료.** 실제 수송의 0x21 참가자 제거와 하차 Rig 집중 검사 및 참가자 생성 수정을 포함한 정기9,304건이 통과했다([진행](docs/dotnet-canon-1620-20261204.md)).

**1.621 완료.** 전투 생성의 기록 0·객체 0x1a DWORD 초기화가 기존 BYTE 쓰기와 달라 실패 두 건을 재현한 뒤 수정했고 관련 집중15건과 대응표 검사 2건이 통과했다([진행](docs/dotnet-canon-1621-20261204.md)). 1.620 정기는 이 수정 전 빌드다.

**1.622 완료.** 실제 수송의 0x24 전투 제거와 하차 Rig 집중 검사가 통과했다([진행](docs/dotnet-canon-1622-20261204.md)).

**1.623 완료.** 실제 수송의 0x88 참가자 길드 표기와 이름표 갱신 집중 검사가 통과했다([진행](docs/dotnet-canon-1623-20261204.md)).

**1.624 완료.** 실제 수송의 자기 참가자 상태 보드·섬 및 카메라 Rig 집중 검사와 정기9,309건이 통과했다([진행](docs/dotnet-canon-1624-20261204.md)).

**1.625 완료.** 전투 제거의 콜백 뒤 CS 보존과 패킷 번호 재조회에서 원본과 다른 부분을 실패 두 건으로 재현해 수정했고 관련 집중11건이 통과했다([진행](docs/dotnet-canon-1625-20261204.md)). 1.624 정기는 이 수정 전 빌드다.

**1.626 완료.** 참가자 이동 수신의 패킷 복사와 구독자·known 선행 캡처를 실패 3건으로 재현한 뒤 실제 mutable 물리·현재 참조를 쓰도록 수정해 집중105건과 후행 실패 시 프레임 보존 등 추가4건이 통과했다([진행](docs/dotnet-canon-1626-20261204.md)).

**1.627 완료·후속.** 자연 메타맵의 실제 State19 본체가 DN에 없음을 확인하고 원본 준비·선택 장치를 이식해 관련 집중11건이 통과했다. 실제 Game State 분배·World/수송 연결은 후속이다([진행](docs/dotnet-canon-1627-20261204.md)).

**1.628 완료.** State19가 같은 실제 Game의 상태·HTML 배경·권한·Player·주변음·CS를 빌리는 결선과 본체 집중6건, 정기9,321건이 통과했다([진행](docs/dotnet-canon-1628-20261204.md)).

**1.629 완료.** 메타 World 생성 전 현재 Fort 경로·Template 파일 읽기를 같은 Game의 편집 작업 공간에 Session 없이 연결해 실제 파일 집중 검사 1건이 통과했다([진행](docs/dotnet-canon-1629-20261204.md)).

**1.630 완료.** 읽은 Fort의 Core 데이터를 같은 Game의 메타 Core·Player·로딩 깊이에 연결해 관련 집중13건이 통과했다([진행](docs/dotnet-canon-1630-20261204.md)).

**1.631 완료·후속.** State19의 실제 메타 Session/Runtime이 현재 Player·Core·표면을 재초기화 없이 빌리고 수송 객체를 생성하는 집중3건이 통과했다. 표시 출력기·입력과 State19 부모 호출은 남는다([진행](docs/dotnet-canon-1631-20261204.md)).

**1.632 완료·후속.** State19 본체의 실제 Game 하위 장치 집중7건과 정기9,324건이 통과했다. 자연 부모와 표시·입력은 남는다([진행](docs/dotnet-canon-1632-20261204.md)).

**1.633 완료.** 메타 World의 실제 화면·Renderer 카메라 즉시 적용과 기존 Reset을 포함한 집중4건이 통과했다([진행](docs/dotnet-canon-1633-20261204.md)).

**1.634 완료·후속.** 메타 객체 원문 명령과 영역 하강 확인 입력 집중5건이 통과했다. 실제 메타 객체 메뉴와 입력 호출은 남는다([진행](docs/dotnet-canon-1634-20261204.md)).

**1.635 완료·후속.** 메타 Root·Challenge 접속 상태20~27 본체의 원문 순서와 실패 접두 집중7건이 통과했다([진행](docs/dotnet-canon-1635-20261204.md)).

**1.636 완료·후속.** 메타 로컬 검색 상태34~38의 기존 검색 본체와 주소·접속 예약을 포함한 집중13건과 정기9,340건이 통과했다([진행](docs/dotnet-canon-1636-20261204.md)).

**1.637 완료·후속.** 메타 연결 완료 State29~32의 현재 포트·캐시·모달 순서 집중4건이 통과했다([진행](docs/dotnet-canon-1637-20261204.md)).

**1.638 완료·후속.** 메타 표면 및 기존 미션 카메라 효과 경계를 포함한 집중3건이 통과했다([진행](docs/dotnet-canon-1638-20261204.md)).

**1.639 완료·후속.** 실제 Game 메타 Session의 카메라 표면·모드 관문을 포함한 집중3건이 통과했다([진행](docs/dotnet-canon-1639-20261204.md)).

**1.640 완료·후속.** 실제 메타 World 수집·표시 장치와 현재 색표·자산 결선을 포함한 집중3건과 정기9,345건이 통과했다([진행](docs/dotnet-canon-1640-20261204.md)).

**1.641 완료·후속.** State19 Core 뒤 같은 Game의 메타 World·표시 및 실제 Session·수송 집중4건이 통과했다([진행](docs/dotnet-canon-1641-20261204.md)).

**1.642 완료·후속.** 이전 DLL 재사용 오류를 수정하고 새 소스를 다시 빌드해 메타·일반 미션 집중3건이 통과했다([진행](docs/dotnet-canon-1642-20261204.md)).

**1.643 완료·후속.** 새 바이너리로 실제 메타 전투 수신 뒤 제품 월드 수집·그리기를 포함한 집중3건이 통과했다([진행](docs/dotnet-canon-1643-20261204.md)).

**1.644 완료·후속.** 메타 Challenge 로그인 State28과 연결 상태의 CS·안내·예약 순서 집중7건 및 정기9,348건이 통과했다([진행](docs/dotnet-canon-1644-20261204.md)).

**증분 빌드 주의(1.642).** 초안이나 단위 스냅샷을 복사하면 이전 수정 시각이 보존되어 예전 DLL·검사를 재사용할 수 있다. 복원한 소스와 검사 파일의 시각을 갱신하거나 독립 신규 산출물로 다시 빌드하고 결과를 확인한다([근거](docs/dotnet-canon-1642-20261204.md)).

**1.645 완료·후속.** 메타 전투방 State33의 Master·연결·캐시와 현재 포트 재조회 집중9건이 통과했다([진행](docs/dotnet-canon-1645-20261204.md)).

**1.646 완료·후속.** 실제 Game 메타 연결 전역과 State29~33 본체 집중10건이 통과했다([진행](docs/dotnet-canon-1646-20261204.md)).

**1.647 완료·후속.** 실제 Game의 메타 로그인 전역과 State28 본체 집중4건이 통과했다([진행](docs/dotnet-canon-1647-20261204.md)).

**1.648 완료.** 메타 로그인 BYTE 서식·256BYTE 경계와 State28 집중5건 및 정기9,355건이 통과했다([진행](docs/dotnet-canon-1648-20261204.md)).

**1.649 완료.** 실제 Game 메타 Tell serial·없는 섹션을 포함한 집중2건이 통과했다([진행](docs/dotnet-canon-1649-20261204.md)).

**1.650 완료.** 실제 Game 메타 카메라 초기화와 기존 Reset 집중4건이 통과했다([진행](docs/dotnet-canon-1650-20261204.md)).

**1.651 완료.** 진행 안내 HTML의 serial·기본 버튼·갱신 깊이와 실패 접두 집중4건 및 대응표2건이 통과했다([진행](docs/dotnet-canon-1651-20261204.md)).

**1.652 완료.** 실제 공통 HTML 공장과 진행 창 집중2건 및 정기9,362건이 통과했다([진행](docs/dotnet-canon-1652-20261204.md)).

**1.653 완료.** 실제 Game에 현재 지도 화면과 진행 창 표시·닫기를 연결해 관련2건이 통과했다([진행](docs/dotnet-canon-1653-20261204.md)).

**1.654 완료.** 메타 로그인 State28의 실제 번역·서식·진행 창·Tell과 성공·실패 집중4건이 통과했다([진행](docs/dotnet-canon-1654-20261204.md)).

**1.655 완료.** 메타 연결 완료 상태의 실제 모달·진행 창과 수송 경계를 포함한 집중5건이 통과했다([진행](docs/dotnet-canon-1655-20261204.md)).

**1.656 완료.** Root 로그인 요청 집중2건·대응표2건 및 정기9,383건이 통과했다([진행](docs/dotnet-canon-1656-20261204.md)).

**1.657 완료.** Root 로그인 요청의 실제 Game 서버 행·구독자·Core와 관련3건이 통과했다([진행](docs/dotnet-canon-1657-20261204.md)).

**1.658 완료.** Challenge 로그인 요청의 현재 상태·Core 재조회·진단·이름 및 실패 접두 집중2건과 대응표2건이 통과했다([진행](docs/dotnet-canon-1658-20261204.md)).

**1.659 완료.** Challenge 로그인의 실제 Game Chat·상태·Core·언어·이름 집중3건과 대응표2건이 통과했다([진행](docs/dotnet-canon-1659-20261204.md)).

**1.660 완료.** 메타 접속 상태의 실제 서버 목록·진행 창과 수송 경계 집중8건 및 대응표2건이 통과했다([진행](docs/dotnet-canon-1660-20261204.md)).

**1.661 완료.** TCP LAN IPv4 경계11건과 실제 루프백 소켓1건이 통과했다([진행](docs/dotnet-canon-1661-20261204.md)).

**1.662 완료.** 메타 서버 endpoint 해석과 실제 루프백 TCP 10·11 접속, 외부 주소 거부 집중2건이 통과했다([진행](docs/dotnet-canon-1662-20261204.md)).

**1.663 완료.** TCP 가변 송신의 실제 루프백 바이트·관찰 중 닫기 및 LAN 정책 집중14건이 통과했다([진행](docs/dotnet-canon-1663-20261204.md)).

**1.664 정기 재검사 완료.** 실제 Game 로그인 유선은 통과했으나 숨긴 SDL 창 생성1건이 같은 빌드 전체 회귀 두 번에서 실패했다. 단독은 통과했고 Game 검사 직렬화를 포함한 1.676 새 전체 회귀에서도 통과했다. 원인은 확정하지 않았다([진행](docs/dotnet-canon-1664-20261204.md)).

**1.665 완료.** 원본 TCP 주소 접두·쉼표 처리와 실제 Game·소켓 집중4건이 통과했다([진행](docs/dotnet-canon-1665-20261204.md)).

**1.666 완료.** 원본 TCP 집합 프레임 Core14건과 실제 Game Root 로그인 Client4건이 통과했다([진행](docs/dotnet-canon-1666-20261204.md)).

**1.667 완료.** TCP 연결·수락·재배치 동일 객체 Core15건과 실제 Game 송신 Client4건이 통과했다([진행](docs/dotnet-canon-1667-20261204.md)).

**1.668 완료.** TCP 닫힘을 실제 수신 깊이0까지 지연하는 등 집중4건이 통과했다([진행](docs/dotnet-canon-1668-20261204.md)).

**1.669 완료.** TCP 콜백 수명 Core6건과 실제 Game 송신 Client4건이 통과했다([진행](docs/dotnet-canon-1669-20261204.md)).

**1.670 완료.** 실제 TCP 수신 버퍼 오류 교정과 동일 연결 분배 Core6건, 실제 Game 송신 Client4건이 통과했다([진행](docs/dotnet-canon-1670-20261204.md)).

**1.671 완료.** 실제 메타 TCP·UDP Source 대여 Core5건, 기존 Game Client5건 및 대응표2건이 통과했다([진행](docs/dotnet-canon-1671-20261204.md)).

**1.672 완료.** 실제 Game의 메타 Source 생성·재사용·종료와 반납 후 거부, 기존 캠페인 집중2건이 통과했다([진행](docs/dotnet-canon-1672-20261204.md)).

**1.673 완료.** 동일 TCP 객체 닫기·반납·수신 Core5건과 실제 Game Client3건이 통과했다([진행](docs/dotnet-canon-1673-20261204.md)).

**1.674 완료.** TCP 소유 노드 정체성과 반납된 flags, 기존 Source·수신 등 집중9건이 통과했다([진행](docs/dotnet-canon-1674-20261204.md)).

**1.675 완료.** TCP 콜백 중 전체 메타 Source 대여 Core6건과 직렬 Game Client7건이 통과했다([진행](docs/dotnet-canon-1675-20261204.md)).

**1.676 완료.** Game 검사 공통 전역 직렬화 후 집중7건과 독립 새 빌드 전체 9,400건이 통과했다. 기존 SDL 실패와의 인과는 확정하지 않았다([진행](docs/dotnet-canon-1676-20261204.md)).

**1.677 완료.** 실제 TCP 연결·수락 노드를 공통 Registry와 메타 Source 수명에 등록하고 관련 8건이 통과했다([진행](docs/dotnet-canon-1677-20261204.md)).

**1.678 완료.** 1.674에서 통과한 TCP 반납 후 flags 보존 회귀 검사를 커밋에 추가했다([진행](docs/dotnet-canon-1678-20261204.md)).

**1.679 완료 및 사용자 요청 중단.** 공통 Registry의 실제 TCP 준비·buffered·flush를 연결하고 실제 소켓을 포함한 집중 7건이 통과했다. 검사와 후속은 [단위 문서](docs/dotnet-canon-1679-20261204.md)에 기록한다. 재개 시 직접 송신·수신 가상 호출과 콜백 후 현재 슬롯 재조회, 수신 종료 시 Registry 별칭·수명 정리 및 Game 자연 `BindNativeRegistry` 결선을 이어간다. 현재 Game은 아직 자연 메타 State 부모와 완전한 로그인 경로가 없고 플레이 불가다. 사용자가 지정한 실제 게임 재현 제한은 캠페인 1-1~1-5와 스커미시의 아군 AI를 사용하며 다른 스테이지의 포획·희생·특정 적 공격·승리는 사용자가 추후 확인한다. 단순 진입·대기·생산·건설은 허용한다.

**재개 순서(1.663 뒤).** [DN-ARC0-2](#arc-spire-zero-footprint)와 H-1f3a1은 완료했다. 다음은 **H-1f3a2 실제 수송 호출자·메타 수신 선행** → H-1f3a3~a5 → H-1f3b → H-1f3c → H-1f4a~c → H-1g1~3 → H-2 → H-3, 이후 R5 순서([1.4](#r5-detail))다. 실제 수송 World/로그인 호출자 등은 미완료다. 0x6f 기한은 같은 현재 저장소를 갱신하고 콜백 변경을 임시 사본으로 덮지 않는다. 단위마다 이 문서·단위 문서 갱신과 로컬 커밋을 한다.

**재개 검증 기준(2026-12-03).** 1.497 뒤 실제 기존·신규 Editor와 일반 Fort에서 여섯 준비·UI 꼬리·비용 표시·반납을 재검증했고([검증](docs/dotnet-editor-probe-20261203.md)) 상태1/2 자동 예약·확정·최종 공개와 30프레임 뒤 정리는 1.499에서 확인했다. 실제 디스플레이 전체화면 전환은 미검증이며 비 Windows 소프트웨어 커서 캡처는 미구현이다. 포획·희생·특정 적 공격·승리 실측은 사용자 지정 미션 범위를 따른다. 보호 원본·CD 1,817개 해시 기준은 `extracted/dotnet-1493-protected-baseline.json`이다(현재 체크아웃에는 없음, 아래).

**재개 전 확인(2026-12-03 새 체크아웃).** 이 작업 트리는 2026-12-03 21:37~21:44에 새로 만든 체크아웃이라 Git 제외 자료가 없다(2026-12-03 정리에서 `ls`/`test -e`로 확인). 없는 것: `extracted/dotnet-*` 전체(1.564 회귀 로그·`dotnet-1274-live-world` 진단 기준·`dotnet-1493-protected-baseline.json`·`dotnet-1447-inventory-summary.txt`·`dotnet-0788/next-0789.md`·`dotnet-l2-*` 수집본 등), L2/L4a 오라클 `cpppj/build/bin/Release/Netstorm.exe`와 `extracted/dotnet-oracle-data/`, DN 배포 ZIP. DN Release 빌드 출력(`dotnetpj/src/*/bin`·`dotnetpj/tests/*/bin`, Game의 `Netstorm.exe`·`NetstormSmacker.dll`·`fonts`·`game-data`)은 체크아웃 뒤 21:46~21:49에 다시 만들어져 있다. 보호 해시 기준·L2/L4a 비교·진단 기준 재현을 쓰는 단위 전에는 재빌드/재생성 또는 옛 디스크 복원이 필요했다 → **2026-12-03 정리 직후 사용자 요청으로 옛 위치 `I:\Workspace\git\NetstormReborn`에서 H:에 없는 파일만 복사해 복원했다**(새로 만든 DN `bin/obj`는 유지, [LEFT_JOBS.md D10](LEFT_JOBS.md#decisions)).

- **진단 기준.** 1.274의 `extracted/dotnet-1274-live-world/Program.cs`와 결과 JSON(`extracted/dotnet-1274-live-world-result.json`)이 제품 factory/정상 World·Deck·Player·Game 반납의 기준이다. 고정 시계 타이틀은 자체 창의 시작 클릭(`tools/testing/native_menu_start.py`, DN은 SDL 실제 마우스 상태)과 첫 메뉴 캡처를 확인하며 시각/RNG/NativeLoaded·미니맵 픽셀을 강제로 쓰지 않는다. 실제 Game 진단기는 입력 큐를 쓰고 정상 Dispose한다. Computer Use는1.272에서 캡처0x80070057/입력0x80070005로 실패해 쓰지 않는다.
- **범위 유지.** 미완료 Scene/State/전체 플레이를 완료로 바꾸지 않는다. 다른 채팅의 CPP/WB 변경은 DN 커밋에 넣지 않고 보호 원본을 유지하며 원격 push하지 않는다. 포획/희생·특정 적 공격·승리는1-1~1-5/스커미시 아군 AI만 허용하고 나머지는 사용자 확인으로 남긴다.
- **이력과 계획.** 이전 중지·재개(1.120·1.190·1.214·1.255·1.265·1.296·1.310·1.394)와 단위 문단은 [6절](#dotnet-archive-log)이 안내하는 보관본에 있다(최근 [1.564](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)·[1.439](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)). 관련 계획: [Scene 후속 A–H](docs/dotnet-scene-followup-plan-1211-20261128.md)(7·9절과1.222~1.229절) · [State 1.199](docs/dotnet-state-followup-plan-1199-20261128.md) · [State 1.204](docs/dotnet-state-followup-plan-1204-20261128.md) · [장기 음향1.206](docs/dotnet-audio-owner-followup-1206-20261128.md) · [미체크 점검1.120](docs/dotnet-handoff-audit-1120-20261127.md).

**다음 재개 선행 점검(2026-11-26 사용자 요청).** cpppj TCP/IP 상대 봇 검사에서 드러난 공통 결함/조립 누락을 DN에도 반영한다. DN-MP-01 도움말 setter·기존 검사 기대값은 1.077에서 교정했고 기존 R5 순서를 계속한다. 나머지는 해당 UI/로그인·수송을 연결하는 R6 SL-9/R11의 필수 선행 항목이다. DN-MP-08 기존 ID 복구도 필수 후속이다. 새 ID 전투 중 참가는1380 사용자 결정에 따라 추가하지 않는다. CP 재현을 DN 재현으로 세지 않는다. [건별 근거·대응 위치·완료 기준](docs/dotnet-cpp-lan-followup-20261126.md).

- [x] **DN-MP-01 공통 도움말 setter(1.077·1.079).** `GumpButtonTree.Ownership.cs`를 CP1363과 맞추고 생산 HUD 우클릭 도움말을 실제 확인했다. 원문은 [1.439 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)에 있다.
- [ ] **DN-MP-02 일반 MP 옵션 수명/스타일.** CP1364의 루트 Push/Attach·자식 Move·스타일 파서 교정을 참고해 이름/서버 반복 갱신·형제 순환·닫기를 검사한다. DN 일반 옵션 창의 실제 연결은 별도 확인한다.
- [ ] **DN-MP-03 일반 로그인 안내 두 경계.** Client 장기 State7/즉시8의 Progress와 공통72h CreatingIslands를 실제 UI에 연결한다. 미션 전용 설정만으로 일반 LAN 완료를 판정하지 않는다(CP1365 안내 연결 완료, 전체 로그인은1367 확인).
- [ ] **DN-MP-04 Source/수신·공유 Fort 모드·17/18.** CP1366/1367의 비인계Fort 두끝·누락6수신/채널 해제·객체Chaff/장기후처리3모드를 대조한다. DN RawLocalMissionState.cs:127~131에도17/18이 없다. CP1369의 레벨1d 결과 로그·즉시14/출처0+next3·전체144BYTE 보존/예외를 복원한다. CP는 집중14/14·실제 호스트 종료 뒤 상대15→16→17→14/서버 권한1/1·수락 로그·상대 정상 종료를 확인했다. DN도 실제 인수/재접속을 검증하며 임의 성공/전역 표 삭제로 우회하지 않는다.
- [ ] **DN-MP-05 실제 두 참가자 TCP 검증.** R11에서 격리 사용자/새 Fort·실시간 상대 봇으로 명단→시작ACK→로그인14/PlayerKnown→월드·단순 생산/건설→이탈/종료를 확인한다. CP 봇은 DN 지원으로 세지 않으며 사용자 직접 확인 범위는 유지한다.
- [ ] **DN-MP-06 네트워크 시계/프레임 경과.** DN `RawCampaignArcherBindings.cs:135`의 Delta<0와 `RawSurfaceWorld.cs:783`(1.269 뒤 줄 번호)의 Game<이전Game 거부를 원문00460e90/00467c80에 맞춰 교정한다. CP1368은 두 조건 교정·집중21/21·실제60초 이상 두 참가자 반복2회/정상 종료를 확인했다. 유한성 거부·상태 보존은 유지하고 공유 현재 시각·보정 증가/감소·정지/재개·인수 경계를 검증한다. DN은 정적 확인만 했으며 실제 수정/검증은 다음 작업이다.
- [ ] **DN-MP-07 배치 비용 차감 뒤 복구 저장.** CP1370 LAN 신전 배치에서 누락된 역사적 battleRefresh의 실제004b54e0은 UI 갱신이 아닌 복구 상태 저장이다. R6 Drop/건설·R11 일반 LAN에서 비용 차감/표시 뒤 같은 SP/Player·공통 작성자를 연결하고 사용자 저장 파일을 검증한다. DN은 CursorDropState 데이터만 정적으로 확인했으며 실제 본체 결함 확인/교정으로 세지 않는다. [건별 근거](docs/dotnet-cpp-lan-followup-20261126.md). CP1370은 집중12/12·실제 신전 객체/양쪽 SP1500·저장owner1/SP1500·두 정상 종료를 확인했다. DN의 기존 HostSession.SavedState/RawSavedState와 실제 장치를 공유한다.

- [ ] **DN-MP-08 기존 ID 재시작·저장 복구.** CP1375의 epoch/DWORD 시계·State13 로컬 SP·Residence 실제 SavedGame 교정을 R11의 같은 Client/Player/Surface에 대응시킨다. 1.572에서 CP `InitFullTime`의 초 경계·epoch 기준·최초 프레임 캡처가 DN `ClientClockGlobals.InitializeFullTime`/`GameClock.Initialize`에 없음을 정적으로 확인했다. 일반 미션 시각에도 영향을 줄 수 있으므로 L2 실제 시각 정렬 재평가 전에 먼저 확인하며, 고정 시각 경로는 원래 별도이므로 실제 시각과 각각 대조한다. 완료 기준: 같은 기존 ID의 실제 재시작·복구와 양쪽 월드/SP/정상 종료를 확인한다. 새 ID 중도 참가를 추가하지 않으며 CP 재현을 DN 결함/완료로 세지 않는다. [계약/CP1380 결정](docs/dotnet-cpp-lan-followup-20261126.md).

- [ ] **DN-MP-09 simulconnect 설정 해석.** 1.572 대응표 대조에서 CP `Client::InterpretNetworkOptions`가 `simulconnect`를 현재 값으로 시작해 설정이 있으면 읽고 0이 아닌 값을 참으로 저장하는 반면 DN `ClientValueOptions.InterpretNetwork`는 이를 읽지 않는 것을 확인했다. R11 네트워크 옵션/복구 결선에서 같은 `ClientLocalStateGlobals.Simulconnect`에 누락 시 기존 값 보존·0/비0 해석을 연결하고 최초/변경 알림과 미션 시작 소비자를 검사한다. 지금은 구현하지 않았다. [대조 근거](docs/dotnet-canon-1572-20261204.md).

1. **다음 — H(State7/정리/결과의 실제 호출자) → R5-4c3c → R5-4c4 → R5-4d → R5-3 → R5-5 → R6.** Scene 후속 A–G와 H 선행(1.213~1.229)은 끝났다(요약표). 남은 H를 아래 세 단위로 닫은 뒤 R5 순서([1.4](#r5-detail))로 돌아간다. 개발용 직접 진입은 아직 바꾸지 않았고 전체 Native Load9단계·로그인/AI 프레임·플레이 완료는 R6 의존이다. 튜토리얼 안내는 [0.5 DN-TUT-1~4](#tutorial-objective-port)를 R5 표시/R6 진행 소비자에 맞춰 구현한다.
   - [ ] **H-1 cleanup/UI/저장 장치와 옵션 부모 호출.** 완료 기준: 두 cleanup이 원문 위치에서 실행되어1.180~1.181의 SP 쓰기(소유자1~8 각 두 번)가 같은 경로에서 생기고, 명시 실패 없이 집중 검사·대표3경로 정상 종료를 확인한다(덤프 변화는 CPP 근거로 설명). 일회성 진단의 실제 정리 네 경로 성공은 원문 부모 연결/GUI 왕복 완료가 아니다. 일곱 세부 중 H-1a~e는 완료했고 H-1f·H-1g가 닫히면 체크한다.
     - 완료(1.231~1.284, H-1a~e): 실제 정리/저장 장치, State1/3 진입·Source, State3 Tick·UI, 타이틀·인트로, Editor 파일·Fort 읽기, Editor World·Game Session factory(1.231~1.274)에 이어 H-1a 파일·Subscriber·저장 장치와 H-1b 이름 변경(`FortCurrentNameDevices.Set`)·writer 순서(1.275), H-1c 이름/목록/경로 owner와 9BYTE FileSpec의 `ClientFortGlobals` 공유(1.276), H-1d 신규 Fort 자료/population(1.277~1.281: d1 신규 Editor 빈 지형·적재 전 가상 삭제, d2 Dude 생성/task·배출·anim과 장기 Damageable 실제 장치), H-1e checkpoint(1.282~1.284: e1 실제 사제 후반, e2 checkpoint 부모(StartupStateCheck·EditorPlayers), e3 공통 색표/다리 캡처, 네 checkpoint·정기8,225통과)를 실제 API 경로로 검증했다. 원문 `[x]` 10개는 [1.310 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261130-through-1310), 주제별 범위와 식별자는 아래 요약표의 `H-1` 여섯 행, 수치는 각 단위 문서(`docs/dotnet-canon-1231`~`1284`)에 있다. 자동 State 부모는 H-1f2(1.433~1.439)에서 이 장치들에 이었으나 제품에 next1/2/6 예약 호출자가 없어 아직 휴면이다(H-1f4c).
     - [ ] **H-1f 자동 State 부모·Guide·적재.** 네 세부 중 H-1f1(1.285~1.432)·H-1f2(1.433~1.439)는 닫았고 H-1f3·H-1f4가 닫히면 체크한다. 후반 UI/최종 공개, 자동 State3의 Fort changedState/EditorPlayers 호출, 전체 Guide Begin/Init/Start·선택된 로딩 UI, Fort namespace/적재 선행 부모를 잇는다. 짧은 State의 TypeNames 단독 호출 실패와 실제 Fort 선행 State/적재 부모도 확인한다(1.234 첫 진단의 Battle 분기 교정과 구별). 완료 기준: 실제 Game의 State 분배기가 이 부모들을 원문 순서로 부르고 명시 실패가 남지 않는다.
       - [x] **H-1f1 후반 UI 장치·꼬리·최종 공개(1.285~1.432).** a 실제 scope/State 관문(1.285)·b 실제 게임 장치 준비(b19 Devastation 후단~b23 Placement/Cursor/Builder 실제 설치, 1.286~1.429)·c 실제 UI/tail(기존 `AfterCheckpoint` tail)·State 공통 확정과 Editor 수신 등록 대여·유일한 NativeLoaded 공개(1.430~1.432)를 닫았다. 세부 원문은 [1.439](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)·[1.415](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1415)·[1.394](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261201-through-1394)·[1.310](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261130-through-1310) 보관본, 주제별 범위는 [요약표](#now)의 `H-1 후반 UI`부터 `H-1f1c·H-1f2` 행까지다.
       - [x] **H-1f2 자동 Fort State(1.433~1.439).** EditorPlayers continuation·부모 라우팅·State1/2 진입점·State1/2/6 준비 설치/복귀/ChangedState·Fort 식별자/144BYTE·checkpoint 결선·Fort Poll 게이트를 닫았다. [1.439](docs/dotnet-canon-1439-20261202.md)가 tail InstallUi를 H-1f3a로 넘기고 닫았으며 next1/2/6 예약 호출자와 실제 메뉴 왕복은 H-1f4c다. 원문 `[x]`는 [1.439 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)에 있다.
       - [ ] **H-1f3 Guide/로딩 UI.** 전체 Guide Begin/Init/Start·선택된 실제 로딩 UI의 생성/반납을 연결하고 자연 관문·실패 접두를 확인한다. 아래 세 세부가 닫히면 체크한다.
         - [ ] **H-1f3a tail InstallUi 본체와 여섯 준비 합동 복귀.** checkpoint 뒤 Devastation·커서/HUD/월드 표시·English와 tail을 원문 순서로 연결한다(제품 설치 UI `WithEditorInstallUi`·`ClientHostGame.EditorInstallUi.cs`). 2026-12-03 정리에서 남은 일을 아래 다섯 세부로 나눴고 모두 닫히면 체크한다.
           - 완료(1.442~1.564): 여섯 준비·Devastation 설치 위치·커서/HUD/월드 표시·내려놓기·복구 저장·입력 분배(1.442~1.511)와 Devastation 효과 표 선행·메타 그림/Rig·메타맵 주기/장면·참가자/전투/NSInfo 패킷·항해 오류·객체 안내(1.512~1.564). 주제별 범위는 [요약표](#now)의 두 `H-1f3a` 행, 1.442~1.476 상세는 [1.464](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-h1f3a-1464)·[1.476](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-h1f3a-1476) 상세 보관, 단위별 수치·근거는 각 단위 문서와 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)에 있다.
           - [x] **H-1f3a1 객체 안내 Game 결선(1.577).** 제품 Game에서 `HostObjectHintGump` 소유자를 생성·종료하고 실제 객체 Form 참조·현재 카메라 투영을 공급하며 0x25 수신기·수송의 현재 장치에 잇는다. 완료: 실제 Game의 0x25 경로에서 진단용 실제 객체 Form 연결·4초 만료·반납과 안내 영역 픽셀 변화를 확인했다. 수송 재결합의 현재 장치는 별도 집중 검사로 검증했고 자연 메타맵·실제 수송 호출자는 H-1f3a2~a3에 남는다. [1.577](docs/dotnet-canon-1577-20261204.md)
           - [ ] **H-1f3a2 실제 수송 호출자와 메타 수신 선행 장치.** 제품 Game에는 `ClientCampaignTransport.Make`를 부르는 실제 수송 부모가 없어 수송을 거친 메타 패킷이 종단 간 검증되지 않았다(1.528·1.555~1.562). 1.578~1.589에서 0x88 이름 번역·TYPE 기술 합계, 0x67 전투 옵션 확인 음향·초기화와 송신, 0x22 이동 뒤 현재 Core 장부·이름표, 0x20·0x22 현재 좌석 계산과 참가자 Rig 이동, 0x22 이동 음향·음악·슬롯 지면 효과와 전투 Chat 참가자 목록과 대상 표시, 0x20 구독자 DWORD와 참가자 Chat 추가를 선행 연결했다. 참가자 패킷 등 나머지 메타 수신 선행 장치도 잇는다. R4-6의 [수송 팩토리](#r4-detail) 항목과 같은 대상이며 R11 수송 backend가 필요한 갈래는 거기서 닫는다. 완료 기준: 실제 수송 호출자를 거친 메타 패킷(참가자·전투·항해 오류 등)이 현재 표시·Rig 장치로 명시 실패 없이 처리된다.
           - [ ] **H-1f3a3 자연 메타맵 진입·파괴·반납과 실제 카메라 이동.** 완료 기준: 탐침 직접 호출 없이 자연 메타맵에 들어가 파괴 중 섬 Rig·원격 구역 표식/이름표의 생성·반납과 실제 카메라 이동 입력의 표면·입자·위치 음향 통지를 확인한다.
           - [ ] **H-1f3a4 Devastation 나머지 선행 장치·별도 호스트 팝업·커서 효과.** 완료 기준: 남은 선행 장치와 호스트 팝업·커서 효과가 원본 순서로 설치·호출되고 명시 실패가 남지 않는다.
           - [ ] **H-1f3a5 합동 복귀와 State3/6·Guide 공개 경계.** State3/6·Guide 확정·공개는 [H-1f3b](#now), 사용자 메뉴 예약 호출자는 [H-1f4c](#now)와 함께 확인한다. 완료 기준: 탐침의 명시 호출 없이 여섯 준비와 tail이 실제 본체로 합동 정상 복귀하고 부분 실패 접두가 보존된다.
           - 범위 구분: 실제 F8 물리 키보드(Windows 가상 F8은 MonoGame 키 상태에 닿지 않음, 1.511)와 실제 디스플레이 전체화면 전환은 사용자 확인, 비 Windows 소프트웨어 커서 캡처는 R10, 다리 수명 숫자는 cpppj도 미복원이라 별도 원본 근거가 필요하다.
         - [ ] **H-1f3b Guide 소비·Begin/Init/Start.** Fort Poll 뒤 Guide(next==7) 소비·committed·공개 처리와 전체 Guide Begin/Init/Start를 원문 순서로 잇는다(1.439). 완료 기준: 실제 Game 분배기가 Guide 단계를 원문 순서로 부르고 명시 실패가 남지 않는다.
         - [ ] **H-1f3c 선택된 실제 로딩 UI.** 선택된 로딩 UI의 생성/반납과 자연 관문·실패 접두를 잇는다. 미션 로딩창 본체(`cf570`)가 필요하면 [DN-EDLOAD-1](#edit-first-load)과 한 번만 이식한다. 완료 기준: 실제 Game에서 로딩 UI가 생성·반납되고 반납 뒤 재호출이 거부된다.
       - [ ] **H-1f4 Fort 선행 부모.** Fort namespace/적재 선행과 짧은 State의 TypeNames 단독 호출 실패를 확인한다. 1.234 진단의 Battle 분기 교정과 구별한다. 아래 세 세부가 닫히면 체크한다.
         - [ ] **H-1f4a Fort namespace/적재 선행 부모.** 완료 기준: 실제 Fort 진입이 namespace/적재 선행 부모를 원문 순서로 거치고 명시 실패가 남지 않는다.
         - [ ] **H-1f4b 짧은 State의 TypeNames 단독 호출.** 완료 기준: 짧은 State의 TypeNames 단독 호출 실패를 원문 근거로 해소하거나 원문과 같은 실패로 판정하고 집중 검사로 고정한다.
         - [ ] **H-1f4c Fort 예약 호출자·실제 메뉴 왕복(H-1f2 이월).** 제품 Edit 경로가 next1/2/6을 예약해 휴면 중인 Fort Poll 게이트(`ShouldPollNativeFortParent`, 1.439)를 실제로 타게 한다. 완료 기준: 실제 Game에서 메뉴→Edit(Fort State)→메뉴 왕복이 정상 종료하고 이전 Session/대여가 남지 않는다.
     - [ ] **H-1g cleanup(reason1)과 선택 저장.** cleanup(reason1)을 원문 위치에 두고 선택된 Game 파일 저장을 연결·검증한다. 완료 기준: 위 H-1 완료 기준을 여기서 닫는다. 아래 세 세부가 닫히면 체크한다.
       - [ ] **H-1g1 cleanup(reason1) 원문 위치.** 완료 기준: reason1 정리가 원문 위치에서 실행되어 1.180~1.181의 SP 쓰기(소유자1~8 각 두 번)가 같은 경로에서 생긴다.
       - [ ] **H-1g2 선택 저장.** 완료 기준: 선택된 Game 파일 저장이 원문 위치에서 사용자 루트에만 쓰이고 집중 검사가 통과한다.
       - [ ] **H-1g3 H-1 종합 판정.** 완료 기준: 명시 실패 없이 집중 검사·대표3경로 정상 종료를 확인하고 덤프 변화를 CPP 근거로 설명한 뒤 H-1을 체크한다.
   - [ ] **H-2 State7 시작 몸체.** 1.224 부모 아래 CD 결과(현재 CdPresent) 대입 → 명령창 → 시각/출처 복원 → 현재 battle/Scene Start(`RawLocalMissionState.StopMusic` hook = `StartScene(true)`) → Zone/새 세션 설치 → 즉시8 접속을 원문 순서로 잇는다. 완료 기준: 실제 Game의 State7 경로가 이 순서로 돌고, 실패 시 선행 쓰기를 되돌리거나7/8을 합성하지 않음을 집중 검사한다. 아래 세 세부가 닫히면 체크한다.
     - [ ] **H-2a CD 결과·명령창.** 1.224 State7 부모 아래 현재 CdPresent 대입과 명령창을 원문 순서로 잇는다. 완료 기준: 실패 시 선행 쓰기를 되돌리고7/8을 합성하지 않음을 집중 검사한다.
     - [ ] **H-2b 시각/출처 복원·Scene Start.** 시각/출처 복원 뒤 현재 battle/Scene Start(`StartScene(true)`)를 잇는다. 완료 기준: 실제 Game의 State7 경로가 H-2a 뒤 이 순서로 호출됨을 집중 검사한다.
     - [ ] **H-2c Zone/새 세션·즉시8 접속.** Zone/새 세션 설치와 즉시8 접속을 잇는다. 완료 기준: H-2 전체 순서가 실제 Game에서 돌고 실패 접두가 보존된다.
   - [ ] **H-3 직접 진입 교체와 결과 공유.** 기존 직접 `StartMission`을 원문 부모 아래로 옮기고 cleanup Start의 현재 battle 읽기·SongEnd 쓰기·메뉴 fanfare/defeat의 같은 결과 상자를 검증한다. 완료 기준: 메뉴→미션→메뉴 왕복에서 같은 결과 상자를 쓰고 이전 Session 참조가 남지 않는다. 전체 State UI 교체·미션 적재/반납 부모가 이어지기 전에는 GUI 왕복 완료로 세지 않는다. 아래 두 세부가 닫히면 체크한다.
     - [ ] **H-3a 직접 진입 교체.** 기존 직접 `StartMission` 호출을 원문 부모(State7) 아래로 옮긴다. 완료 기준: 메뉴 경로의 미션 시작이 원문 부모를 거치고 이전 Session 참조가 남지 않는다.
     - [ ] **H-3b 결과 상자 공유.** cleanup Start의 현재 battle 읽기·SongEnd 쓰기·메뉴 fanfare/defeat가 같은 결과 상자를 쓰는지 검증한다. 완료 기준: 메뉴→미션→메뉴 왕복에서 같은 결과 상자를 쓴다(GUI 왕복 완료 판정은 전체 State UI 교체 뒤).
   - 선행 완료: AI 프레임·신전 삭제1.031~1.033, WP·DI·SL1.034~1.061, 사용자 데이터1.041~1.044, R5 수집/타일/프레임·HUD 일부1.062~1.079를 다시 만들지 않는다. 상세 완료 식별자와 옛 소견은 [정리 전 보관본0.1](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)에 있다.
   - State1/3에 필요한 Editor Source 공개·노드 수명은1.239~1.240에서 H-1 선행으로 이었다. 나머지 Root Source 공개/제출·수송은 R6 세션 수명/R11 backend, AI Drops·Bridges와 호출자 내부 live 틱은 사용자 결정대로 R6이다. 기존83VT·현재 Runtime pin·공유 지도/색표·실제 분배를 유지하며 미설치 후크를 no-op이나 임시 표로 통과시키지 않는다. PORT_MAP 행 누락 보충은 [4절](#dotnet-inventory)을 따른다.

2. **R4 마감.** [1.1절](#r4-detail)의 R4-6 나머지(RU-3a·RU-3b·전송·수신 부모와 Root Source·SL-9)와 R4-2~R4-5의 일치 대조를 닫고 R4-8(M1)로 넘어간다(R4-7은 1.003, R4-6 WP-1~WP-4는 1.040, DI는 1.050, SL-1~SL-8은 1.061에 마감). R5와 병행하며 이어서 R6~R11과 후순위 요구사항(3절)을 진행한다. R4-6 전송·수신의 R11·R6 의존 갈래는 해당 단계에서 잇는다.
3. **사용자 검사 범위(2026-11-22).** 캠페인1-1~1-5·스커미시에 한해 아군 AI 활성화로 포획/희생·특정 적 공격·시나리오 승리를 재현할 수 있다. 그 밖의 스테이지 해당 검사는 사용자 수동 확인으로 남긴다. 단순 진입/대기/생산/건설 검사는 진행한다. DN 자동 플레이의 실제 연결은 아직 없다. originals1,392파일 불변은1.414 대표3미션·1.415 메뉴 네 크기·1.442~1.464 실행 전후에 기록됐고, 1.493부터는 originals·originalCD 보호1,817파일 기준(`extracted/dotnet-1493-protected-baseline.json`)으로 1.494~1.555의 실제 실행 단위23개가 전후 불변을 기록했다(1.416~1.439·1.465~1.492·1.556~1.564 단위 문서에는 원본 해시 기록이 없다).
4. **사용자 추가 요구(2026-11-23, 기록만).** 세 프로젝트 공통 규칙은 cpppj가 1328~1330에서 정했다([공통](LEFT_JOBS.md#user-requests-20261123)). DN은 해당 소비자를 연결할 때 그 규칙을 따른다(2026-12-01 재확인(`git grep -i`): 셋 다 DN 코드에 아직 없다).
   - [ ] 방향키 카메라 이동 — 게임 중 ↑↓←→로 카메라를 옮긴다. 원본 ←/→ 조각 회전(`RawCampaignCursor.cpp:179~180`)과 TextEntry 커서 이동을 먼저 처리한다. 완료 기준: R5 카메라·R6 입력 연결 때 cpppj 규칙대로 구현하고 네 방향 이동·회전·입력 보존을 확인한다. 규칙: [cpppj1328](docs/exe/cpp-arrow-camera-1328-20261123.md)(`UserInput.cpp`·`UberGump.cpp`, 사건당 32픽셀, 입력 UI·조각 회전 우선).
   - [ ] ESC 게임 메뉴 한국어 — webpj에서 번역 누락 행과 "플레이어"(Players) 메뉴 글자 깨짐이 재현됐다. 완료 기준: DN 게임 메뉴 연결 때 Game·View·Options·Players·About 하위의 한국어 라벨과 Player 이름 표시를 화면으로 확인한다. 규칙: [cpppj1329](docs/exe/cpp-esc-menu-korean-1329-20261123.md)(공통 `assets/lang/korean/xlat.korean` 23키 보완·`RawGameMenus.cpp`). cpppj에서는 Players 글자 깨짐이 재현되지 않았다. DN 배포(`assets/game-data`)에는 아직 이 공통 번역 자산이 없다. CP1428은 전투(비미션) Players 하위의 rank/rankPicture/level/format 네 장치 누락과 메뉴 보고 UTF-8을 교정했다([4절](#dotnet-inventory) 재반영 후보, [CP1428](docs/exe/cpp-mod-frozen-recovery-1428-20261130.md)).
   - [ ] 정보(About) ▸ 버전 창 Copyright — 원본 Tell `[About]`에 11.01 패치와 `Copyright 2026 HJOW`(AGENTS.md)가 없다. 완료 기준: cpppj에서 정한 문구로 영어·한국어 창에 원본 저작권 줄·10.78 패치 줄·11.01 패치(HJOW)·`Copyright 2026 HJOW`를 표시한다. 문구: [cpppj1330](docs/exe/cpp-about-copyright-1330-20261123.md)(`ProductPresentation.cpp`의 About 확장, 원본 Tell 파일 불변). DN `ProductPresentation.cs`는 Credits 3항목·HJOW 카피라이트(0.342)만 반영했다.
   - 14차 모딩(QuickJS + webpj 이름 체계 공통 모드 API, 2026-11-23 사용자 결정)은 [3.1](#dotnet-modding)의 MOD-1~5다. 착수는 사용자 지시를 따른다.
5. **사용자 추가 요구(2026-11-28, FSR 후속2026-11-29).** CP1382/1383의 DN 몫(크로스보우 가격 `global.crossbowCost` 공개·난이도는 메인 메뉴에서만 선택·F3 채팅 여닫기/작성문 보존·정지 커서의 매 입력 프레임 재판정)은1.215에서 완료했다(Release Client 전체3,153통과). 물리 키 F3 확인과 R6 자연 건설 플레이는 기존 잔여다([범위·검증](docs/game-user-followups-20261128.md)). 해상도 정책 변경(AGENTS `33aae129b`·CP1384)과 CP1389의 해상도별 FSR 자동ON/OFF·미지원 고해상도 선택 차단·FSR 토글 제거를 [3.2 DN-RES-1~4](#dotnet-resolution-1280)에 인계했다. **이번 후속은 문서 반영이며 DN 구현은 미완료**다. 착수 시점은 기존 복원 순서를 유지한다.
6. **지원 언어 확장(2026-11-29) — CP1392~1394·WB E1504 완료, DN 미구현.** 영어·한국어·일본어에 독일어·프랑스어·스페인어를 더해 총6개 언어를 지원한다. 선행 조건이던 `originalCD`10.72 번역 조사와 재사용 확정은 CP1392~1393에서 끝났고 공통 자료가 `assets/lang/`에 있다. DN은 이 자료를 [R8 13차 DN-LANG-1~4](#dotnet-language-expansion)에서 적용하며 언어 확장은 기존 복원 순서를 바꾸지 않는다. [공통 계획](LEFT_JOBS.md#language-expansion)

**완료 묶음 요약.** 묶음별 세부와 단위 문장은 [6절](#dotnet-archive-log)이 안내하는 보관본(최근 1.440~1.564는 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564))과 각 단위 문서에 있다. 표의 범위는 완료 수(R4 2/8·R5 2/5)에 더하지 않는다. 남은 일의 기준은1.1·1.2·1.4·3.2다.

| 묶음 | 완료 범위 | 남은 연결 |
| --- | --- | --- |
| AI·월드·네트워크 본체(0.639~1.033) | AI 하위 동작·정기·건설/전투/의식·로그인/수신·Root/HUD/생산·파일 본체, 세션 호출자·AI 프레임·신전 삭제 | R4 나머지, R6 live 입력/규칙·R11 수송 |
| 월드/입력/수명(1.034~1.061) | WP-1~4·DI-1/3/4·SL-1~8, 5차 사용자 데이터 | SL-9와 단계별 소비자(WP-5는 1.192 완료) |
| 월드 표시(1.062~1.076) | 카메라·수집/타일·Submit·프레임, HUD 도크와 입장 카메라 | R5-3·R5-4·R5-5 |
| 공통 도움말·메뉴·생산 틀(1.077~1.079·1.441) | DN-MP-01·메뉴 배경/입력 숨김·생산 덱 틀/우클릭 확인·Options/Help가 메인 버튼 앞에 표시되도록 깊이 교정 | 팝업 모달·ESC/바깥 클릭 닫기는 R3, 격자 내용물·유지/입력은 R6/R11 |
| 미니맵 R5-4c3(1.080a/b~1.089·1.118~1.123·1.169·1.191/1.191a) | 진입 검증 복구·채팅 최초 도킹/숨김·카메라 좌표/프레임 갱신·종료 반납·Pop/Unpop 알림·세션/그래프 재결선 대여, 미니맵 입력·다리 VT·드래그 뒤960픽셀 교정, State 정리 뒤 재생성/crop. 차이6,000→1픽셀 | 50프레임 이후1픽셀·전환 수명·물리 입력([R5-4c3c](#r5-detail)) |
| Form·내용물·생산 HUD(1.090~1.117·1.124·1.154~1.156·1.183·1.230) | GumpForm 통지·TYPE/공장·삭제 분배, 내용물 수명 장치·원격 수입 송신·Native 부모 통지, 생산 Form 생성/부착/동기화·구분선 입력·변경 알림·유지·커서 취득/취소·SP 표시 재부착·CP1386 부모 소실/Idle 정렬(`UnbindLostGridParent`) | 완전 적재 생산·인벤토리/공통 HUD([R5-4c4](#r5-detail)) |
| 일반 객체·효과 표시(1.125~1.150·1.152) | `SpriteAssetViews`·SHP 조회·가상표83행·가상 프레임·+a4 전체 분배·화면색 합성·체력 막대·공통 색표/세션 상태·출력기, 제품 kind 0(1.147)·화면 모드/구름(1.148)·타일 공통 출력·kind 3 효과 | 다리/메타 전용 그림·상태 효과·전환 수명·L4a([R5-3d·3e](#r5-detail)) |
| 객체 정보 메뉴(1.157·1.159~1.165·1.167) | 정보 본체1,434행·소유자 이름·세션 장치·공통 서식·도움말 캐시·부착 메뉴 수명·메뉴 Form·생산 항목 정보 메뉴 | 제품 완전 적재·Help/회수 명령 종단(R6) |
| 진입 상태·난수 추적(1.168·1.170~1.177·1.179~1.182·1.187) | 실제 창 키 관측, 에지 팜 소유자 교정, 게임 시각 비교 조건·L2 시각 표시·34경로 재수집, HUD 구분선 질감, 장식 난수2,245회 차이 = SP 쓰기14회(State 정리 reason0·1)+바람4·음악1 | DN 전체 State 전환([0.1 H-1](#now))·[R4-4 남음 1](#r4-detail) |
| State UI·Uber·HUD(1.185·1.188~1.189·1.193·1.196~1.197·1.200) | 지연 삭제·정리/메뉴 별칭 반납·NSInfo TYPE/색, 실제 Uber 장치·생산/NSInfo 재생성·Root Runtime 반납 입구·Clock/UI Pause·HUD 자식/도킹 재사용 | State 부모 호출·미션 UI kind2([R5-4d](#r5-detail)) |
| 음향·음악·옵션(1.195·1.198·1.201~1.203·1.205·1.207~1.209·1.211) | 공통 음소거·곡 선택·채널/파일/열기·Fill/COM·두 채널 worker·실제 HWND·장기 음향 owner(`HostMissionAudio`), 사용자 옵션 덮어읽기/저장 | 메뉴 음향/옵션 UI·전체 State 왕복·원본 청취 대조 |
| Scene 후속 A–G(1.213~1.214·1.217~1.223) | 공유 값·월드 조회/VT·FILE 팔레트·소비자 갱신·TYPE55 Thunder·`SceneMusic` 감독/최초 시작·MonitorTime·다리 대피/붕괴(`ClientBridgeDecay.Run`)·SceneFrame | SoftwareMouse/메타맵·활성 번개 GUI 전환·일반 HostSession/FortLoad의 Count 소비자(B 잔여)·자연 붕괴 플레이 |
| H 선행(1.224~1.229) | 미션 요청(`MissionFortRequestGlobals` next144BYTE)/ZonePending·State7 부모·Guide 요청·CD/설정 전 시작·값 옵션/BYTE·언어/감지·옵션 부모(`ClientOptionsInterpreter`)/창/1280 정책 | [0.1 H-1~3](#now) |
| H-1 State 정리·저장(1.231~1.238) | 실제 cleanup 장치(UI/음향/옵션·Runtime/메타 반납)·메타맵 이탈·메뉴 미니맵 프레임, `NativeFortSnapshot` 저장 자식(`NativeFortSaveVirtual`·`NativeFortContentSave`·TypeNames/Deck·Objects/Territory·CoreData/Money·Mission/Badges·Notify/파일)과 전체 Fort/Battle 저장 부모(`NativeFortSnapshotDevices`), Game의 현재 미션 자료·대본/초기 Runtime·저장 콜백 | reason1 원문 위치·선택 저장([H-1g](#now)) |
| H-1 State1/3 진입·Source(1.239~1.243) | 로그인 없는 `EditorLocalTransport`, `MissionNetwork.Editor`·`NativeBattleSource`/`WeakNativeBattleSource`·`ClientPacketSources` 공개와 노드·배송 수명, 실제 Game 공통 Fort 진입 준비(reason0 정리→Chat 숨김→listener 반납→Editor 생성/공개/Open→Fort/서버/Core/Renderer/Chunk/옵션), State3의 HTML BYTE 배경·현재 Battle/Editor 모드·두 Fort 이름·음악 결과 상자, Guide 데이터/Tutorial 전역/일반 AI/Config 반납 | 자동 State 부모·전체 Guide([H-1f](#now)) |
| H-1 State3 Tick·UI(1.244~1.246) | 실제 저장 reader(부분 DWORD/Player/Core/pending)와 재접속 질문 HTML·Editor 공통 후반 helper, 전체 HUD의 배경 GIF(`HostBackgroundGifs`)/입력·구름 Native File·메시지 팔레트 부모, 정상 State3 Tick(`RequestNativeMainMenu`)·원문144BYTE 확정·창 제목·메뉴 복원·Welcome/Tips 대화창 | 부팅/미션 흐름의 자동 호출([H-1f](#now)) |
| H-1 타이틀·인트로(1.247~1.251) | `NativeIntroState`(39~42)·`MovieTimer`/`MoviePlayback`/`MovieLifecycle`·`WindowsSmackerDecoder`, `HostMovieControls` 영상 Gump/PCM/정지·복원, `HostTitleBitmaps`와 기본 부팅42, 영어·독일어 SMK 빌드/게시/ZIP과 메뉴 Intro 단추·메뉴 가족 깊이 −83/−82 | 원본 화면·청취 대조, 전체 MainMenu 부모(command62) |
| H-1 Editor 파일·Fort 읽기(1.252~1.268) | `RawEditorPlayers`·`RawEditorWorldFinish`(`HostSession.FinishEditorMap`)·`RawExistingEditorInstallOuter`·파일/Subscriber(`RawSubscriberIdGenerate`)·신규 Fort 자료/Notify 미션 관문·Client CRT·부재/손상 재선택 설치, `FortCoreDataLoad`·TypeNames/`FortTypeConversion`·`RawDeckRestore`·Contents/Objects stream과 Native Form 수명·Money/Badges/Technology 자식과 Game UI·Territory/State 회복·섬/청크/해시/거주 목록 공유·섬 모드/Kencloud 다시 그리기·`FortSerializationGlobals` 공유·`BuildEditorFortObjects`와 Native Pop 송신 | 없음(H-1a~e 완료) |
| H-1 Editor World·Session factory(1.269~1.284) | `RawWorldLoadLifecycle` 공통 World 수명, `HostEditorFortObjects`/`HostExistingFortChildren`의 기존 Fort World factory와 Game Player/CoreData/회복 입구, 새 Fort population·현재 권한/역할·생산 통지, `InstallExistingEditorPlayers` 기술 생성과 번역·서식, 공통 Native Pop의 섬·표면 접두/Graph, Game 소유 `PrepareNativeExistingEditorSession`·현재 파일/Subscriber·writer 선행/전체 이름 변경·목록/파일 키 owner 공유·신규 Editor 빈 지형/적재 전 전체 가상 삭제·실제 Dude 생성/task/배출·anim 생성/Native 프레임/삭제·장기 Damageable/일반 신규 population·실제 사제/카메라/저장 checkpoint와 공통 색표/다리 캡처 | Guide/로딩 UI·예약 호출자·저장([H-1f3·f4·g](#now)) |
| H-1 후반 UI 관문·주문 본체(1.285~1.299) | 같은 실제 State/checkpoint의144BYTE 요청/phase·한 번 설치·부분 실패 접두와 여섯 준비→UI→tail 관문(1.285), 주문 Regular/활성화/대상 검색/효과 수신(1.286~1.289)·상태 타이머/패킷과 실제 Kernel57/선택 조회(1.290)·폭발/은신/마비(1.291)·힐/하드너(1.292)·네 직접 피해(1.293)·트리즌(1.294)·Wind/맨 오 워 소환(1.295~1.296)·Meltdown(1.297) 본체, Native 시전시간/생성개수 숫자 배열과 실제 초기 정의(1.298)·주문 Pop 접두/Native 예약(1.299) | Game 시전/장기 분배는 H-1f1b19(1.335) 완료, 자연 플레이 입력은 R6 |
| H-1 Native 장치·피해(1.300~1.310) | 최초 Native 공통 장치 전달/자원 분배·buried 최초 몸체(1.300), 장기 주문 정기/Runtime 대여(1.301), 방어/특수 피격·현재83VT 피격 분배·실제 NoDamage/MissionPost/권한·현재 피해 전역/Player AI 통지·사제 HP/Frame/회복 취소·감시/연소·경고20칸/메시지 Gump 생성·기한/반납(1.302~1.308), 실제 상태57 타이머·Native 펜스/보호막 안내(1.309), 힐/하드너·세 버스트 정기·지형/live World 후처리(1.310) | H-1f1b19에서 합성 완료 |
| H-1f1b19 Devastation 후단(1.311~1.335) | 빔 경로·프레임/수명 L1(원본216/250/55고유입력)·실제 빔/ScreenBolt Host·음향(1.311~1.313), 네 직접 피해·트리즌 실제 소유권/펜스·플레어(1.314~1.315), 비행 `RawFlyerFrame` 제어/수명·검색/의존·Wind·훨리기그 L1(원문744/1302/334/410)과 장기 `SoundState`/256stamp·188칸 공유뷰·장기Wind/GunTarget·실제 비행 Frame/Pop/그림자·Rain·Wind/맨 오 워 소환(1.316~1.324), 다리 사건·`RawDudeBehavior` 정지/task/경로·거주 구역 대피(1.325~1.328), 공통16VT·Blast·Meltdown·공통 활성화/효과 수신·61 정기 합성과 `RawSurfaceBombBindings` 실제 Client/Session 등록(1.329~1.333), 오벨리스크 보상 `RawGemReward` L1(1250입력)·`ClientConstructionGlobals` 제외 목록·실제 보상/매몰 정기(1.334~1.335) | 자연 플레이 입력/호출(R6) |
| H-1f1b20 Kernel 초기등록(1.336) | 실제 공유 Kernel/Host 초기 사슬/반납·원문 최외곽 Regular 실패의 SID/TYPE/VT·사건/payload 진단 | 없음 |
| H-1f1b21 CarrierDrop·Pickup·너겟(1.337~1.349) | `RawCarrierDrop` L1(원문413)·`RawCarrierDropPoint`(998)·공통 객체 명령(160)·`RawCarrierPickup`(2657)·`RawPlayerGeyserBounds`/`RawNuggetReplenish`(439/372), 실제 Player/Canon·전체 배치·너겟 생성/보충·Carrier 삭제 보충/전처리·보호막 정기(`SharedForcefieldRegular`)·`InputQueue`/Source의 Native Pickup·고정4f 수신·내용물 통지 시청각/Sound47·`Gameplay.WorldCells` 기반 Drop 좌표 | 없음(H-1f1b21 완료) |
| H-1f1b21 일반 건설·CarrierDrop 결합(1.350~1.367·1.390~1.394) | Clear·wire·Confirm·Request·비용 부족/취소·Place/ActualPlace·Local·Command·Notice L1(1.350~1.358), 실패 패킷/Native 취소 수신·환불/권한·6c/2f 송신·70h 수신·비용 안내 Tell·예측 정리·배치 본체·접근점(696/288)·실제 통지(1.359~1.367), CarrierDrop 실제 요청/메뉴·서버 주문 수신/활성화·건설 확정/mutable 방송·고정3f 수신·일반 건설 요청/CarrierDrop 배치(1.390~1.393), 고정0x50 수신 및 재검사(1.394) | 없음(H-1f1b21 완료) |
| H-1f1b21 Game 준비·고정 수신(1.396~1.398·1.407~1.414·1.416~1.419) | checkpoint 뒤 `PrepareNativeCarrierDropWorld`(1.396)·고정0x3e 명령/비용과 거부 환불/취소(1.397~1.398)·Native gameplay 26개 기준표(1.407)·0x37 건설 상태/0x58 연구(1.408~1.409)·원본 순서 50행 `NativeSessionPacketReceivers`(1.410)·폭발/붕괴(1.411)·0x6b `RawRitualChoice`(1.412)·0x60 `RawCarrierStealReceive`(1.413)·동맹 요청/파기(1.414)·`RawPlayerParticipation` 동맹 장치 자동 설치·0x6f 무승부(1.416)·나머지 고정 수신6개(`HostSession.CarrierConstructionPackets`, 1.417)·Editor 설치 UI의 CarrierDrop 준비 자동 호출(1.418)·State 확정 뒤 `NativeSessionPacketReceivers.Bind` 자동 호출(1.419) | 없음 |
| H-1f1b21 선택·회피·비용·마나/사거리 표시(1.399~1.406·1.420~1.423) | 현재 선택 수명(`SelectViaActiveSelection`, 1.399), `RawCarrierEscape` 원본1,807행(1.400)·`HostSession.CarrierEscape` Session/Game 준비 결선·Motion 도착·일반 미션 설치(1.401~1.402·1.406), `FloatingSpGump` 원본426행(1.403)·`HostFloatingSpGump` 공통 Gump/투영(1.404)·Game 비용 호출과 주문 요청 접두(1.405), Game 소유 `RawUserSelection`(1.420)·`RawCursorMana` L1·Game ShowMana(1.421)·`RawCursorRange` L1·Game ShowRange(1.422)·자연 투하→회피·패킷 수명(TYPE187 명시 거부, 1.423) | 없음 |
| H-1f1b21d·e·H-1f1b23 재생·기도 후단·배치·커서·Builder(1.424~1.429) | 재생 객체 조회/기록·ConstructionBindings 전체 상태(`RawBuildReplay`, 1.424), `ConnectPriestPrayer`·`RawPriestPrayer` 실제 설치(1.425)·`CommandWorldPriest`·605 `PrayerTick`(1.426), 실제 게임 배치(`FarmPipeline` 대체 없음, 1.427)·DI-3 `BuildCursorDevices`와 같은 커서(1.428)·`PrepareNativeBuilderWorld`와 공유 본문 재사용(1.429) | panic 이동7종(R6)·604의식프레임·파일 판독/프레임 실행 엔진, Devastation 단계([H-1f3a](#now)) |
| H-1f1c·H-1f2 UI/tail·최종 공개·자동 Fort State(1.430~1.439) | State3 꼬리 묶음의 섬 수 조회·전투 종료 명시 실패(1.430)·State 공통 확정과 Editor 수신 등록 대여(1.431)·`PublishNativeEditorLoaded` 유일 공개(1.432), EditorPlayers continuation(1.433)·`ParentState` 부모 라우팅(1.434)·State1/2 진입점(1.435)·`InstallNativePreparedFortState`·State6 복귀·ChangedState(1.436)·Fort 식별자/144BYTE(1.437)·checkpoint 결선·계약8행(1.438)·`ShouldPollNativeFortParent`(1.439) | 예약 호출자·메뉴 왕복(H-1f4c) |
| H-1f3a 여섯 준비·커서·배치·입력(1.442~1.511) | 에너지·Builder 중복 준비 교정(1.442)·Devastation 실제 단계와 여섯 준비의 UI 경계(1.443)·커서 표시/자산(1.444)·HUD/미니맵 대여(1.445)·편집 월드 표시/수집(1.446)·English 생성 장치·편집 checkpoint 뒤 자동 준비(1.447~1.448)·실제 준비 부모 UI/tail(1.449)·커서와 선택 강조 공유(1.450)·커서 배치 Gump 경계(1.451)·에너지 설명 판정(1.452)·공간 배치와 차단(1.453)·마나/사정거리 Kernel 토큰(1.454)·연관 지역/표면 해시(1.455)·미리보기 독립 본체와 실제 세션(1.456~1.457)·내용물 통지/분리/복귀(1.458)·위치 독립 본체/실제 세션(1.459~1.460)·포인터 순서/자동 이동(1.461~1.462)·객체 취득 독립 본체/실제 Session(1.463~1.464), Devastation 장치 설치 위치·Kernel 오류 기록(1.465~1.472)·포인터 overlay 관문·화면 밖 Pan·선택 강조 좌표·잠금/회전 본체(1.473~1.476), Wind·사정거리·카메라 잠금/Commit 좌표(1.477·1.478·1.493), 내려놓기·비용 delta/AI 지갑·Session 부분 결선·생산 조각 반환·로컬 건설 요청/예측(1.479~1.485), 회전 입력·복구 상태 writer(`SavedStateFileWrite`)·Prepare의 현재 커서 LocalPlayer/Battle/Blocked 사본·좌클릭/일시정지 관문(1.486~1.492), 소프트웨어 커서 캡처/캐시/합성/표시(`WindowsSoftwareCursorCapture`·`SoftwareCursorCache`·`SoftwareCursorOverlay`, 1.494~1.497), 경고 명령·물리 좌클릭 배치(1.498)·상태1/2 자동 확정·공개와 수신 대여·등록 실패 즉시 복원·수신 소유자 충돌 선검사·세 장기 수신 대여(1.499~1.502)·Devastation 효과/Meltdown 준비 순서·52h 실패 뒤 수신 복구(1.503~1.504)·화면 후보 순위/픽셀 선택·월드 화면 후보 조회(1.505~1.508)·선택 모드1 물리 좌클릭·F2/F3/F7/F8 표시 키·F8 분배(1.509~1.511) | Devastation 나머지·호스트 팝업·커서 효과·합동 복귀([H-1f3a4·a5](#now)) |
| H-1f3a Devastation 선행·메타 표시(1.512~1.564) | Devastation 효과 표 선행(1.512), 메타 그림·Rig(이미지 복사·Spring·투영·Gump 순회·Host 부착·이미지 출력)·전투/참가자 섬·장기 투영·실제 표시 장치(1.513~1.526), 지정 전투·수송 재결합·참가자 이름표·NSInfo 재표시(1.527~1.532), 메타맵 주기·World 표시·Game State 호출(1.533~1.536), 메타 구역 두 링·SHP·장면 선행·LocalState 소유자·원격 구역/마커/세 이름표·카메라 깊이·전체 장면·Game State 갱신(1.537~1.548), Gump 파생 분배·장식 가시성·카메라의 표면/입자/위치 음향 뷰(1.549~1.552), 0x23·0x24·0x25 메타 모드/CS 관문·메타 전투 공장/Rig 하차·채팅 참가자 기록 망각·참가자 Rig 하차·항해 오류 언어표 번역·객체 안내 본체/UI 소유자(`HostObjectHintGump`, 1.553~1.564) | 객체 안내 Game 결선(1.577)과 메타 이름·음향·Core/이름표·옵션 송신·좌석·Rig·슬롯 효과·Chat 선행(1.578~1.587) 완료, 실제 수송 호출자·자연 메타맵([H-1f3a2~a3](#now)) |
| H-1f1b22 Builder·건설 도착(1.368~1.383·1.395) | Builder L1(1110)·Native 에너지/공급 L1(1058), 실제 Builder 장치(1.371)·불꽃/Streak L1(62/8·65행, 64비트 미대조)·표시 관리자·실제 색/선 출력(1.372~1.376), Teleport 현재 생성자·실제 Builder 이동(1.377), 건설 도착 L1(306행)·실제 Motion 진행(1.378~1.379), 마나 볼트 도착/정기 L1(101·196행)·장기 결합·실제 카메라/음향/TYPE105(1.380~1.383), 나머지 Teleport 생성자·비Native 마나 도착 도달 불가 판정·가드 시험(1.395) | 자연 플레이·원본 화면/청취(R5/R6), 64비트 행은 검증 한계 |
| H-1f1b22 EvilRay(1.384~1.389) | 생성·중단·3색 L1(17행)·프레임/타원 요청 L1(18행)·공통 표시/Host·실제 Session 생성자 분배·VFX 타원 래스터(270행)·실제 Game SHP/색/음향/고정 pane | 자연 플레이·원본 화면/청취(R5/R6), 64비트 행은 검증 한계 |
| WP-5·사용자 후속·해상도·메뉴 타이틀(1.192·1.215·1.216/1.229·1.415·1.440) | 보호 사정선48행(`[x]`)·가격/난이도/F3/정지 커서·1280 정책 일부·메인 메뉴 titleMenu 화면 높이 확대(`GifImage.FitToHeight`, CP1435와 표본 차이0)·1278×960 RGB/불투명 UI 가림(1.440, [검증](docs/dotnet-canon-1440-20261202.md)) | [3.2 DN-RES](#dotnet-resolution-1280) |
| 정기 회귀(1.092~1.564) | 1.092~1.432의 이력은 [1.439 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)과 각 단위 문서에 있다. 1.436 누락은 1.440에서 보완했고 1.440~1.564는 4단위마다 제때 수행했다(1.512는 사용자 중단으로 1.513에서 분할 완료). | 마지막 완료와 다음 기준은 [5절](#regression-next) |

<a id="first-run"></a>

### 0.2 최초 실행 상태 — DN 적용 대기

원본 관찰과 cpppj 1314 구현이 완료됐다. DN은 빈 사용자 루트·무옵션 데이터 사본에서 아래 네 항목을 메뉴/설정 결선과 함께 확인한다. 2026-11-29 재확인: DN은 1.054(SL-5)부터 `NativeMainMenuState`가 `WelcomeGiven`을 읽어 Welcome/Tips로 나눈다. 1.246에서 실제 State3 Tick이 `WelcomeGiven=0`이면 Welcome, `tellTips=1`이면 Tips 대화창을 실제 HTML로 여는 것(각 DialogCount1, intro=1을 명시한 격리 사용자 루트)을 확인했고 1.250부터 기본 실행이 타이틀→메인 메뉴로 부팅한다. Welcome2가 열릴 때 `welcomeGiven=1`이 사용자 루트에 저장되는지와 첫 실행→재실행 흐름, 셋째·넷째 항목은 아직 확인하지 않았다. `HostStartupScene.SaveOptions`는 1.041부터 사용자 루트 `Saves/options.cfg`에 쓴다(아래 둘째 항목). [원본 관찰](docs/exe/original-first-run-20261116.md) · [cpppj 1314](docs/exe/cpp-first-run-1314-20261116.md) · [1.246](docs/dotnet-canon-1246-20261129.md)

- [ ] Welcome(OK) → Welcome2(Play Early Missions / Main Menu) → 메뉴 버튼. 완료 기준: Welcome2가 열릴 때 `welcomeGiven=1`이 사용자 루트에 저장되고 재실행하면 Tips 분기로 간다.
- [x] `HostStartupScene.SaveOptions`의 설치 데이터 쓰기를 사용자 루트 `Saves/options.cfg`로 옮겼다(1.041, `Done*` 진행 키 포함; 1.044 읽기 전용 설치 시뮬레이션에서 설치 파일 불변). [1.041](docs/dotnet-canon-1041-20261126.md) · [1.044](docs/dotnet-canon-1044-20261126.md)
- [ ] Struggle For Freedom 최초 상태는 1번만 선택 가능하고 1~6번 모두 체크가 없다. 자기 `Done*`는 체크, 직전 `Done*`는 해금에 쓰고 저장·재실행을 확인한다. 실제 미션 결과 연결은 R6/R7에서 검증한다.
- [ ] 최초 Options는 소리·음악·바람·가장자리 스크롤·Auto-Demo·팁 ON, 스피커 교환 OFF, 효과음·음악 각각 5, 800×600·전체화면 요청이다. 기존 사용자 값과 진행을 보존하고 전체화면 재실행을 확인한다. 메뉴 일치 시험의 1024×768 창 모드는 시험 조건이다.

<a id="korean-font-change"></a>

### 0.3 한국어 글꼴 — DN 적용 대기

AGENTS.md의 현행 지정은 갈무리11이다.0.807에서 새 Game 빌드/게시/ZIP에 일반·굵은 TTF와 라이선스를 외부 fonts로 배치했고 D2Coding 배포 의존을 제거했다. 한국어 화면 연결은 R8 6차다. 2026-12-02 재확인(`git grep -i`): `KoreanFontFamily` 상수와 Game 화면의 갈무리11 글리프 출력은 DN 코드에 아직 없다(배포 복사만 있음). [공통 기준](LEFT_JOBS.md#korean-font-change) · [cpppj 1322](docs/exe/cpp-korean-galmuri-1322-20261117.md)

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
- [ ] DesktopGL 창·작업 표시줄의 추가 아이콘 설정 필요 여부를 확인한다. 탐색기 사람 확인은 사용자에게 남긴다. 2026-12-02 재확인: Game은 csproj `ApplicationIcon`만 지정하고 창 아이콘을 코드에서 따로 설정하지 않는다.

<a id="dotnet-stage-board"></a><a id="stage-criteria"></a>

<a id="tutorial-objective-port"></a>

### 0.5 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**2026-11-27 필수 반영, 아직 미구현(2026-12-01 재확인: DN 코드에 조건 안내 없음).** 공식 초기6미션의40단계에서 다음 알림창/미션 종료창의 실제 조건을 지도 우측 하단에 배경 없이 계속 표시한다. 현재 gate는 읽기만 하고 예약/타이머 대기를 구분하며 원래 진행 판정을 바꾸지 않는다. 공통39키·입력 투과·가림/복원·수명·검증 범위는 [세 프로젝트 적용 계약](docs/tutorial-objectives-porting-20261127.md)을 따른다. CP1372 완료를 DN 완료로 세지 않는다.

- [ ] **DN-TUT-1 조건·문구.** 실제 세션40단계/39키와 영어·한국어 자산을 대응시킨다. 완료 기준: 누락·중복0, 일본어39키의 R8 13차 이월 명시.
- [ ] **DN-TUT-2 우측 하단 표시.** R5 HUD/지도 영역과 외부 갈무리11에 입력 투과 글자를 연결한다. 완료 기준: 배경/상자 없음·줄바꿈/여백·HUD 비겹침·입력 보존.
- [ ] **DN-TUT-3 진행·수명.** R6 실제 미션 진행에 연결한다. 완료 기준: 단계 변경·예약/타이머 대기·알림/도움말/메뉴 가림과 복원·종료/재시작/전환/이탈·크기 변경에서 이전 문구가 남지 않음.
- [ ] **DN-TUT-4 검증·배포.** 완료 기준: 조건 대응 집중 검사·허용 범위 실제 F4/F8/수명·영어/한국어·창/전체화면·4:3/16:9/16:10 확인, 배포 자산/인계 갱신. 튜토리얼 후반 포획/희생·특정 적 공격/승리는 사용자 확인으로 남김.

<a id="edit-first-load"></a>

### 0.6 사용자 추가 요구 — 최초 Edit 목록 로딩창(DN-EDLOAD-1~2)

**2026-12-02 등록, 문서만·DN 미구현.** 사용자 관찰: 최초 실행 뒤 메인 메뉴 Edit(사용자 정의 캠페인)를 처음 누르면 오래 멈춘 뒤 목록이 나온다. 이 동안 캠페인 진입 때와 같은 로딩창을 띄운다. cpppj·dotnetpj·elecpj 공통(webpj 해당 없음)이며 **cpppj CP-EDLOAD-1~3이 1438~1440에서 원인 계측과 표시 계약을 확정했다**([공통](LEFT_JOBS.md#edit-first-load)·[CP1440 계약](docs/exe/cpp-edit-loading-1440-20261202.md)). 계측(1438): 첫 목록 갱신(`UberGump.cpp`의 `mapCatalog_->Refresh` → `EditorMapCatalogFiles.cpp`의 `Enumerate`·`ImportDisk`)7.39초 중 설치 폴더 loose 맵433파일(1,808,534바이트)을 사용자 `CustomMaps`로 옮기는 이관이3.30초, 분류/메타 등이4.01초였다. 계약 요약: ① 현재 원본 패턴의 실제 항목 중 장부가 Completed가 아닌 것이 있을 때만 안내하고 판정은 복사·장부를 바꾸지 않는다 ② 캠페인 진입 `cf570`과 같은 HTML 창에 기존 **Loading / Please Wait** 6개 언어 번역을 쓰고 두 번째 줄 뒤에 ` (0%)`를 붙이며 `~.`로 Cancel을 생략한다 ③ 실제 복사 대상만 분모로 복사 성공4개마다·마지막 잔여에서 갱신한다(정수 내림, 마지막100%, 433 상수 금지) ④ 복사 전0%와 각 갱신을 실제 화면에 출력하되 게임 논리/입력 루프를 더 돌리지 않는다 ⑤ 복사 뒤100%를 유지한 채 분류를 마치고 정상/예외 모두 해당 로딩창만 닫으며 무복사 재진입은 표시하지 않는다. DN의 같은 이관은 `EditorCatalogWorkspace.ImportDisk`(`dotnetpj/src/Netstorm.Client/Host/EditorCatalogWorkspace.cs`, 장부 `EditorCatalogLedger.cs`)다(elecpj E1530 실제 배포판 첫 진입502개 이관, [근거](docs/elecpj-editor-list-ui-20261201.md)). 사용자가 본 "목록이 두 줄로 나타남"은 원본의 50행 두 열 배치이며 결함이 아니다(2026-12-02 사용자 확인). CP 계약 완료를 DN 구현·검증으로 세지 않는다.

- [ ] **DN-EDLOAD-1 미션 로딩창 본체.** cpppj `MissionLoadingMessage.cpp`·`RawMenuLoading.inc`(`RawMenuControls::ShowMissionLoading`, 원문 `cf570`, "Starting Mission...")를 이식하거나 이식 단계를 확정한다. DN에는 아직 없다(2026-12-03 `git grep -i` `cf570`·`MissionLoadingMessage`·`ShowMissionLoading`·`Starting Mission` 0건, PORT_MAP 행 없음; `HostHtmlWindows`의 지도 문맥 교체만 있음). 미션 시작 안내("Starting Mission..."·"Creating Islands.")·[DN-MP-03](#now)·[H-1f3c](#now)도 같은 본체를 쓸 수 있으므로 먼저 도달하는 단위에서 한 번만 이식한다. 완료 기준: 로딩창 생성·표시·Cancel 문구·닫기/반납이 원문 순서로 동작하고 집중 검사가 통과한다.
- [ ] **DN-EDLOAD-2 첫 Edit 이관 중 표시.** CP1440 계약(위 ①~⑤, 복사4파일마다 진행률)대로 `ImportDisk` 이관이 필요할 때만 이관 시작 전에 로딩창을 실제 화면에 그린 뒤 이관하고, 끝나면 닫고 목록을 표시한다. 완료 기준: 목록 내용·순서와 이관 결과 파일/장부 바이트가 표시 전과 같고, 이관이 필요 없는 두 번째 이후 클릭에는 표시하지 않으며, 진행률이0%에서 복사4파일마다 갱신되어100%로 끝나는지와 함께 빈 사용자 홈 실제 실행으로 확인한다.

<a id="arc-spire-zero-footprint"></a>

### 0.7 공통 결함 수정 — 아크 스파이어 빔의0×0 Dude 중심(DN-ARC0-1~3)

**2026-12-03 등록, DN 이웃 본체는 1.565에서 반영.** 사용자 제보(2026-12-02, 캠페인3-3 Vicious): 두 아크 스파이어 사이의 적 워크샾이 파괴된 뒤 생기는 작은 이동 유닛 Dude(TYPE70)는 원본 자산에서 정상적으로0×0 발자국인데, 빔 `RawLightningPath.Initialize`가 그 중심을 `neighbors.Center`로 읽을 때 복원 코드의 발자국 하한(1 이상)이 거부해 같은 예외가 정기마다 반복됐다. cpppj CP1444(`7f35da31d`)가 `cpppj/src/o/RawSquidNeighbors.cpp` `ReadObject`의 조건을 `type.footX<1 || type.footY<1` → `<0`으로 고쳤고(음수·256 초과 치수와 비유한 좌표 거부는 유지, 정상0×0 중심은 같은 x/y) webpj/elecpj도 E1611(`fe3757df8`, `webpj/www/core/raw-squid-neighbors.js`)로 반영했다. 아크 스파이어·대본·피해량·타이머와 예외 보고 정책은 바꾸지 않았다. [근거](docs/arc-spire-zero-footprint-20261202.md)

- **DN 현황(2026-12-03 `git grep -i` 확인).** `dotnetpj/src/Netstorm.Core/Original/RawNeighbor.cs`의 `RawSquidNeighbors.ReadObject(SquidNeighborSource, bool, bool)`는 1.565에서 `type.FootX < 0 || type.FootY < 0`으로 고쳤다. 이 경로를 `Center`(193행)·`Footprint`·이웃 순회가 함께 쓰며 `RawBridgeConnect`·`RawIslandLifecycle`·`RawDamageablePostDestroy`·펜스 표식(`RawSurfaceStorage.FenceClear`·`FenceCreate`)·`HostSession.EditorPopulation`·`ClientHostGame.UserPick` 등이 부른다. DN 빔·소환 중심 훅은 1.567에서 cpp의 `core.neighbors.Center`와 같이 실제 이웃 탐색기에 연결했다. DN에는 아크 스파이어 정기·연쇄 빔 본체(cpp `RawArcSpire` 클래스와 `RawCampaignSession.cpp`의 `ConnectArcSpire`)가 아직 없고 PostPop만 있다(`RawArcSpire.cs`, PORT_MAP 979행 L1). PORT_MAP의 `RawSquidNeighbors.cpp`→`RawNeighbor.cs` 행 base는 1.565에서 CP1444로 갱신했다. DN 검사는 [1.565](docs/dotnet-canon-1565-20261204.md)에 기록한다.
- **재개 위치(2026-12-03 사용자 결정).** DN-ARC0-1을 1.565에서 마쳤고 DN-ARC0-2의 중심 훅을 1.567에서 연결한 뒤 타이틀 관련 대응 73행을 1.576까지 대조해 완료했다([0.1 재개 순서](#now), 기존 H-1f3a~ 순서는 그대로 이어진다). DN-ARC0-3은 실제 Session이 아크 스파이어 빔을 돌릴 수 있게 된 뒤(R6) 닫는다.

- [x] **DN-ARC0-1 이웃 발자국 하한 0(1.565).** `RawSquidNeighbors.ReadObject`의 하한을0으로 고치고(음수·256 초과 치수·비유한 좌표 거부 유지) CP1444 근거를 주석에 적는다. 완료 기준: CP `cpppj/tests/NeighborTests.cpp`의 `neighbor_zero_footprint_dude_center_and_invalid_bounds`와 같은 독립 검사(사용자 좌표 `(169.4014892578125,115.5985107421875)`의 TYPE70 0×0 중심이 같은 x/y·발자국이 `{x,y,x+1,y+1}`, 치수 −1/257·비유한 좌표 거부)를 `RawNeighborTests`에 더해 통과하고, 기존 원본 이웃·다리 변환 fixture 재생과 관련 Core 검사가 그대로 통과한다.
- [x] **DN-ARC0-2 PORT_MAP과 빔 중심 훅 대조(1.576).** PORT_MAP 1714행 base를 `7f35da31d639d6bc91238082938481c32ff6ff85`로 올린다(1715행 `RawSquidNeighbors.h`는 CP1444가 바꾸지 않았다). 같은 단위에서 CP1441~1443 타이틀 RGB 대응 기존 행(`ClientMain.cpp`·`GumpDraw.cpp/.h`·`RawBackgroundGifControls.cpp`·`Renderer.cpp`·`Screen.cpp/.h`)도 행별로 DN1.440 반영을 확인한 뒤 base를 올린다(2026-12-03 사용자 결정). DN 빔·소환 중심 훅은 1.567에서 cpp `core.neighbors.Center`와 동일한 세션 이웃 탐색기로 연결했다. 완료 기준: `CppPortMapTests`(Core, `--filter`)·`cpp_sync.py` 종료0, CP1441~1443 대응 행 base 갱신과 중심 훅 판정 기록.
- [ ] **DN-ARC0-3 실제 Session 회귀(R6 의존).** cpp `RawArcSpire` 정기·연쇄 빔 본체와 `ConnectArcSpire`를 이식해 DN 실제 Session이 아크 스파이어 빔을 돌릴 수 있게 된 뒤, CP `cpppj/tests/CampaignSessionTests.cpp`의 `CampaignArcSpire_TwoFactoriesAndBuildingNaturalDestruction`과 같이 실제 Vicious Fort에 동맹 스파이어 두 기와 적 워크샾 두 채/윈드 배터리를 둔 세 조합(86/86·87/88·88/86)을 각각150초 실제 Kernel로 돌린다. 완료 기준: 워크샾 자연 파괴 뒤 TYPE70 Dude를 대상으로 한 빔과 생존 스파이어의 정기 예약·정리 깊이가 예외 없이 유지된다. 실제 GUI 플레이는 사용자 확인 범위다.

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
| R8 AGENTS 4~16차 | 아래 차수별 요구(16차 DLSS는 DN 전용)에 도달할 때마다 기능을 검증한다. 공통 파일을 옮기는 과정에서 이미 들어온 부분도 실제 경로에서 확인한다. [요구사항](#dotnet-r8-requirements) |
| R9 출력 프레임 기본/향상 | **2026-11-29 사용자 결정으로 숫자 FPS 선택 목표를 대체한다.** 기본은 원본 10.78 기준·기본값, 향상은 모든 동적 출력의 프레임 수 2배·보간이다. [DN-FR-1~4](#dotnet-output-frame-quality) 미구현. |
| R10 Linux·Mac | AGENTS.md의 2026-12-01 갱신에 따라 Linux x86-64와 Apple Silicon Mac을 후순위 대상으로 한다. DesktopGL와 파일 장치의 경로·권한·원자 저장을 확인하고 두 OS 모두 `$HOME/.netstorm/` 아래 `Saves/`·`CustomMaps/`·`logs/`를 사용한다. |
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
    - [x] **R4-5c 신전 삭제.** 완료 기준: AI 신전 삭제가 세션에서 원문 순서·통지로 처리된다. 1.032에서 `BuildAiTempleDestroy()`가 원문 범위 검사(SID 범위, cpp `out_of_range` 순서) 뒤 전략 `setup.destroy`와 같은 실제 세션 파괴에 전달하고(`HostSession.AiBrains.cs`) 시작한 미션 흐름(`ClientHostGame`)에서 넘기게 했다. NoTemple 기록 관례(`AiBrains` 0 기록)는 유지한다. 세부 원문은 [1.394 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261201-through-1394). [1.032](docs/dotnet-canon-1032-20261125.md)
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
    - [ ] **SL-9 미룬 세션 로그인 본체(R4-7c3c에서 이관, C안 확정).** 미션 Fort 경로 서버 설치·로그인 객체 전송·미션 재적재·미션 객체 stream·새 Fort 검사와 세션 `LoadLocalConnection`·`Load`·새 Fort 설치 본체. 수송 연결 갈래는 R11에서 함께 잇는다. 근거: [분석](docs/dotnet-session-login-gap-20261125.md). 관련 진행: 기존/신규 Editor Fort 설치 선행(`RawExistingEditorInstallOuter`·`PrepareNativeExistingEditorSession`)은 [0.1 H-1](#now)의1.252~1.274에서 이었고 checkpoint 결선(H-1e)·후반 UI(H-1f1)·자동 Fort State(H-1f2)는1.284·1.432·1.439에 완료했고 Guide/로딩 UI(H-1f3)·State7·전체 적재가 남았다. 분석 문서의 `InstallExistingEditorCheckpoint`는1.283에서 Editor checkpoint 부모로 생겼고(`HostSession.EditorCheckpoint.cs`), `LoadLocalConnection` 상당 표면은 아직 없다(2026-12-02 `git grep -i` 0건). 완료 기준: 13검사가 실제 세션 경로에서 통과한다.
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

- [ ] **R6 사제 훈련 공식 완료 기록(CP1433 후속).** 별도 CPP 작업의 `MissionScript::Section` 보완을 DN 소비자에 반영한다. `bc1menu76`/`BC1Menu`의 AI2~7PriestCaptured와 `bc2bridging76`/`BC2Bridging`의 AI2PriestCaptured·Succeeded 성공 본문에 공식 Done 키를 붙인다. 본문 조회만으로 설정을 쓰지 않고 실제 기존 Config 처리/저장으로 기록하며 실패·없는 본문/다른 미션은 보존한다. 완료 기준: 이름/언어·중복 기록·저장 복원 집중 검사와 목록 표시 검증. 실제 훈련 포획/자연 완주는 사용자 확인 범위다. 기존 H/R5 순서를 유지한다. 2026-12-03 재확인: DN `MissionScript.cs`는 아직 바뀌지 않았고 PORT_MAP `Mission.cpp` 2행의 base가 CP1433 이전이다([4절](#dotnet-inventory)). [CP 근거](docs/exe/cpp-priest-training-progress-1433-20261201.md)

- [x] **R6 음향 Windows 창 핸들(1.209).** 최종 DesktopGL 창의 생존 SDL 포인터에서 같은 SDL2 SysWM으로 HWND를 조회하고 실제 DirectSound 초기화에 전달한다. 실제 숨긴 SDL 창 포함 집중17/17·별도 Explicit 실제 장치의 적재/복제/재초기화1/1·효과음 켠 제품 진입과 최종 제품 Main의 SDL/HWND/초기화 성공 진단을 확인했다. 기본 전체 회귀의 Explicit 미실행과 구별한다. 전체 음악/장기 owner·옵션/Scene·State 조립과 소리의 원본 청취 대조는 남는다. [발견](docs/dotnet-canon-1168-20261127.md) · [교정/검증](docs/dotnet-canon-1209-20261128.md)
- [x] **R6 인트로·타이틀 영상(1.247~1.251).** `NativeIntroState`(State39~42)·`MovieTimer`/`MoviePlayback`/`MovieLifecycle`과 64비트 `WindowsSmackerDecoder`(`NetstormSmacker.dll`), `HostMovieControls`의 실제 Gump·PCM·정지/복원, `HostTitleBitmaps` 타이틀과 기본 부팅, 영어·독일어 SMK의 빌드/게시/ZIP과 메뉴 Intro 단추를 연결했다. 원문149관측·전체1,890프레임/PCM 일치(1.247)와 한글 설치 경로의 영어 자연 전체1,889표시 프레임 재생(1.251)을 확인했다. 원본과의 화면·청취 대조(L4b)와 전체 MainMenu 부모(command62) 이식은 남는다. [1.247](docs/dotnet-canon-1247-20261129.md) · [1.250](docs/dotnet-canon-1250-20261129.md) · [1.251](docs/dotnet-canon-1251-20261129.md)

- [x] **R6-3 배치 본체(0.609~0.611).** 권한·관계, 지형 메이커 2종, Player 앵커·서라운딩·파이프라인을 이식했고 MayPlace 3건 전수 일치를 확인했다. 실제 농지 호출은 R4-2(0.614)에서 결선했다. 사용자 건설 입력 통합은 R6-3에서 검증한다. [0.611](docs/dotnet-canon-0611-20261118.md)
- [x] **펜스 본체 8종(0.587~0.592).** `RawFenceLifetime`·`Neighbors`·`Line`·`MarkerClear`·`Rebuild`·`Create`·`PostPop`·`Regular`과 해당 저장소 갈고리를 이식했다. 세션 Pop·정기 결선은 0.636에서 마감했다. 표식·포스 필드 생성은 0.644에서 연결했다([0.644](docs/dotnet-canon-0644-20261119.md)). 1.309에서 Native Client의 실제 장기 펜스 생성/수명/정기·`RawFenceTypeParent`와 실제 두 펜스의 표식/연결선 생성을 연결했다([1.309](docs/dotnet-canon-1309-20261130.md)). R6의 타깃·Damageable 정기 라우팅과 이웃 새로고침(기존 펜스 정기/이웃 갱신 잔여)은 열려 있다. [펜스 후처리와 정기 처리](docs/dotnet-surface-fence-postpop-20261117.md)
- [x] **시설 업그레이드 본체(0.666~0.667).** 요청·수신·공통58h writer와 사건3 그림/완료·실제 Host 정리·현재 AI 통지 본체를 이식했다. 가상/건설/표시/음향과 요청 API는0.682~0.683, 연구 내용물/Deck·부모 통지는0.686에서 실제 세션에 연결했다. 공유 분배기·58h 등록·연구 운반은 0.687에서 연결했다([0.687](docs/dotnet-canon-0687-20261120.md)). 제품 요청 전송과 UI, 세 비행장 홈 통지·게임 내 HUD 메시지(0.682)는 후속이다. [요청](docs/dotnet-canon-0666-20261120.md) · [그림/완료](docs/dotnet-canon-0667-20261120.md)
- [x] **플레어·건설 본체와 실제 장치(0.669~0.681).** 플레어 생성/정기, 건설 진행/완료/실제Host 수명, 밀어내기/실패 섬 정리(0.669~0.671), 건설 표시 생성/동기화/입자 선택1,776행·프레임/Draw1,317행과 실제10.78 Kernel/Form/공통 목록 수명12건(0.673~0.675), 공장 가상 그림·실제 SHP 캡처(0.677), 같은 WorldRendering/Host/Kernel·COL 팔레트·현재 카메라/dirty/8비트 출력의 제품 건설 표시 장치(0.678), 플레어의 실제 장치·정기·음향(0.679), 건설 진행/완료 장치(0.681)를 연결했다. private 효과의 DropIsland 낙하/전송, 실제 건설 요청, Carrier 플레이 효과, 나머지 캡처·전용 색표·R5 월드 뷰는 후속이다. [플레어](docs/dotnet-canon-0669-20261120.md) · [건설 진행](docs/dotnet-canon-0670-20261120.md) · [표시 프레임](docs/dotnet-canon-0674-20261120.md) · [0.678](docs/dotnet-canon-0678-20261120.md) · [0.681](docs/dotnet-canon-0681-20261120.md)
- [x] **간헐천 수명과 벌룬 본체(0.583~0.584).** 세션 Pop·사건 0 정기는 0.634에서 결선했다. 채굴 `RawGeyserMined`은0.803에서독립2312관측/Host5bh를연결했다. Root의전체음향/가상삭제와운반상위는남았다. `RawBalloonFrame`은0.795의Path본체에포함되며제품Root설치가남았다. AI 등록은 R4-5에서 잇는다. [간헐천](docs/dotnet-surface-geyser-20261117.md) · [벌룬](docs/dotnet-surface-balloon-20261117.md)
- [x] **Outpost 전처리 본체(0.582).** 장기 삭제 분배·목록 압축·부모 호출을 집중 검사했다. 전체 Outpost 수명과 LAN 통합은 R11에서 이어간다. [Outpost](docs/dotnet-surface-outpost-20261117.md)
- [ ] **공통 장치의 실제 미션 연결.** `RawSurfaceAssetDeletion/Notice`·`Content/Reward`·`Lifetime/Deletion`·`PriestDeletion`·`Damageable/Fence/Balloon`은 대응 본체 또는 분배 장치가 있다. 1.300에서 최초 Native 자원 후처리가 Damageable·펜스·벌룬·아이스 타워·buried 등을 기존 실제 본체로 분배하게 했다([1.300](docs/dotnet-canon-1300-20261130.md)). 큰 파일의 미이식 분기와 호출자 장치는 R4-2~R6에서 확인한다. `RawIceTower`의 성장 정기·완성형 파괴·재생성/삭제와 Native 설치도 남아 있다. [R4-1 감사](docs/dotnet-r4-1-close-20261117.md)

<a id="r3-r2-detail"></a><a id="carried-limits"></a>

### 1.3 앞 단계에서 이월한 작업

- [ ] **R3 UI.** `ParseDialogPage`·`ConfigOverwriteAndQueueLifetime` 잔여와 MessageGump, 맵/파일/기술 목록·Guide·모달·명령 소유자, QuickHelp TYPE/AST, Console/클립보드/Save as/숫자 창, ChatWindow 하위 화면(상태·기하·전체 부모·공장은 0.767~0.774, NativeRoot 창 생성·Enter는 RU-3c 0.989에서 완료), 배경 GIF 노드·창(실제 노드 `HostBackgroundGifs`/`BackgroundGifGumpNode`는1.245에 전체 공장으로 연결, 자동 State 호출은 [H](#now)), 하위 화면 라벨과 실제 명령 소비. HTML/스타일 그림의 실제 자산/본문·메뉴 출력은0.773 완료이며 Native 색표7/옵션 변경 부모는 후속이다.
- [ ] **R2 화면 통합.** 실자산·그리기 결선과 구름 카메라·시간 이동·dirty 갱신·구름 파일 fallback(R5). 빠른 물리 입력 이력과 옵션 변경 중 소리 수명은 R6.
- [ ] **파일·호스트 경계.** `--set` 중복 처리 차이, `MatchDisk` 절대/긴 경로, Linux·Mac `WriteAtomic`·`ReadOnly`, 이름 정규화·옛 인코딩, Fort 이름/Template 소유자·Save as는 해당 소비자를 옮길 때 대조한다. CD 슬롯 폭·경계의 하네스와 기존 단위의 예외·할당·복사 경계는 보관본 2.6과 단위 문서를 참조한다.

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
  - [ ] **R5-3d 일반 자산 그림(kind 0).** 1.147에서 `SubmitWorldDrawing`의 kind 0을 같은 SHP·공통 색표·카메라·세션 규칙의 `SpriteWorldRenderer`로 연결했다. 1-1·튜토리얼1·surrounded의 진입/대기는 정상 종료했으나 다리·메타 전용 추가 그림과 실제 비행 기한·미션 전환 수명은 남는다(상태 효과 TYPE57 타이머의 표시 조회는1.290, 실제 생성/만료는1.309에서 연결). 완료 기준: 모든 선택 분기의 실제 장치를 잇고 진입 직후 객체 픽셀이 L4a와 일치한다. [1.147](docs/dotnet-canon-1147-20261127.md)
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
  - [ ] **R5-4d UberRoot·패널 결선.** 1.074 조립 진입점을 제품 진입 경로에 잇고 네 자식·메시지 공장으로 패널을 만든다(RU-3b 남음과 같은 대상). 월드 UI 그리기(kind 2)의 `월드 UI 그리기 미연결(R5-4)` 명시 실패도 여기서 닫는다. 완료 기준: 미션 진입 Root가 UberRoot 패널을 소유하고 UI kind가 명시 실패 없이 그려진다. 아래 세 세부(진행 뒤의 남은 일)가 닫히면 체크한다.
    - 진행: 채팅·구분선 사건 라우터(1.089), 실제 네 공장·현재 전역/입력/도킹 adapter의 제품 설치와 생산/NSInfo 재생성(1.193, 집중61/61), Root Runtime 반납 입구(1.196, 집중40/40), HUD 자식/도킹 재사용(1.200), H-1 선행인 실제 배경 GIF/구름 File·전체 메시지/팔레트 부모와 입력·소멸(1.245, 집중83·실제 네 경로). [1.193](docs/dotnet-canon-1193-20261128.md) · [1.200](docs/dotnet-canon-1200-20261128.md) · [1.245](docs/dotnet-canon-1245-20261129.md) 실제 경고20칸/메시지 Text 생성·기한·수명 owner도 연결했다(1.306~1.307·원문718관측·실제 UI 자연 만료/반납). 정지/시간/접속의 전체 호출자는 R6/R11이다. [메시지](docs/dotnet-canon-1307-20261130.md)
    - [ ] **R5-4d1 State/Replace 자동 호출.** `ReplaceNativeUberRoot` 입구를 전체 State 분배([H-1f](#now))가 부르게 한다. 완료 기준: 실제 State 전환에서 UberRoot 교체가 자동으로 돈다.
    - [ ] **R5-4d2 자동 미션 Root 진입.** 완료 기준: 미션 진입 Root가 UberRoot 패널(네 자식·메시지 공장)을 소유한다(RU-3b 남음과 같은 대상).
    - [ ] **R5-4d3 kind 2 출력.** 완료 기준: 월드 UI 그리기(kind 2)가 `월드 UI 그리기 미연결(R5-4)` 명시 실패 없이 그려진다.
- [ ] **R5-5 가장자리 스크롤·전체 대조(D2).** 전체화면 가장자리 스크롤과 34경로 진입·N프레임 뒤 L4a 차이 0. 완료 기준: D2 판정을 닫는다.
  - [ ] **R5-5a 전체화면 가장자리 스크롤.** AGENTS 요구대로 전체화면에서 커서가 화면 끝에 닿으면 카메라를 옮긴다(옵션 끔 존중, Pan 본체는 1.050). 완료 기준: 네 방향·옵션 끔·창 모드를 집중 검사한다.
  - [ ] **R5-5b 34경로 L4a 대조.** 진입 직후와 N프레임 뒤 34경로 논리 화면을 cpp와 비교한다. 완료 기준: 차이 0이고 압축 해제 실행과 일치한다(D2 판정).

<a id="dotnet-current-plan-20261028"></a><a id="05-실행-순서-r0r8"></a><a id="04-기존-dotnetpj-소스의-재수정-판정"></a><a id="decisions"></a><a id="08-사용자-확인이-필요한-것-확인-전까지-에이전트-기본값으로-진행"></a><a id="dotnet-user-decisions"></a>

## 2. 계속 유효한 결정

- **원본 10.78 경계 보존.** 화면은 8비트 인덱스 버퍼·256색 팔레트, MonoGame은 창·입력·오디오 장치·최종 출력이다. cpppj의 파일/클래스·호출 순서·부작용·정수 폭·float32 저장·목록·난수·PATCH 50바이트 슬롯 배치를 보존한다. 플랫폼 장치는 .NET/MonoGame으로 대체하고 OS 전용 동작은 호스트에 둔다. cpppj 미복원·보류 경계는 명시 진단으로 드러낸다. CD 10.72 제품 복원은 cpppj 범위다.
- **D1(사용자 결정).** cpppj HEAD의 요구사항 코드가 공통 파일에 섞여 있으면 함께 옮긴다. 기본 영어·보통·원본 기준 출력(내부 상한 기본75)·4:3 창 모드에서 원본 동작을 먼저 대조하고 후순위 기능은 R8에서 검증한다. 2026-11-29 출력 선택은 [기본/향상](#dotnet-output-frame-quality)으로 확정했으며 숫자 FPS를 고르는 목표는 폐기한다. 파일 장치는 사용자 루트 정책을 초기 이식부터 적용한다.
- **D2(사용자 결정,0.807 적용 완료).** 2026-11-22 사용자가 즉시 전환을 지시해 구 실행기를 제거하고 직역 호스트가 Game/Netstorm.exe를 승계했다. 기존 settings.json은 가져오지 않으며 홈의 기존 저장값을 삭제하지 않았다. 전용 자동 실행 검사16개는 은퇴시켰고 공통 부품/L1 검사는 유지한다. R5 전환/R6 삭제라는 이전 에이전트 해석은 폐기한다.
- **D3~D5(사용자 결정).** R8에서 로컬 MCP와 한국어·일본어 화면을 검증한다. 2026-11-29 언어 확장 결정에 따라 독일어·프랑스어·스페인어도13차에 포함하며, CD판 번역 조사·재사용 확정(CP1392~1393)의 공통 자료를 적용한다([DN-LANG](#dotnet-language-expansion)). Linux·Mac은 `$HOME/.netstorm/` 아래에 저장한다(AGENTS `a654bcc82`). Template 판독·433 Fort 왕복 검사의 기존 결정은 [Template 계획](docs/dotnet-template-storage-plan-20261101.md)에 있다.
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

## 3. AGENTS 4~16차 — R8 반영 범위

현행 AGENTS 변경은 갈무리11 지정 `2c8ca3bf8`, 15차 추가 `faecb9cbd`, 실행 파일 아이콘 `d047bf9a3`([0.4](#exe-icon)), webpj favicon `11b16b778`(DN 해당 없음), 인계 문서 정리 규칙 `1fc63cb1a`(문서 관리만, 2026-11-23 이후 정리에 적용), 해상도 정책 `33aae129b`(2026-11-28: 4차 와이드 최대 1280×720·세로는 화면비에 따라 800·960·1024, 8차 FSR 목록에 1920×1080 추가·FSR 실질 해상도 1280×720, [3.2](#dotnet-resolution-1280)), Linux·Mac 후순위와 `$HOME/.netstorm` 저장 `a654bcc82`(2026-12-01, 1절 R10·2절 D3~D5), dotnetpj 16차 DLSS 4.5 도입 검토 `407527a9a`·`e831e3a09`·`b597a149e`(2026-12-01, 최종 문구 DLSS 4.5, [3.5](#dotnet-dlss)), elecpj 신설과 네 버전 체계 `5920ad91b`·`3d4fe4701`·`29286ba26`(DN 해당 없음: elecpj 커밋 코드는 WB, 인계 문서는 LEFT_JOBS.webpj.md), 오타 수정 `4b9eb5a34`(wepbj→webpj)·글꼴 문구 `309ffd034`(webpj는 Google Fonts CDN, elecpj는 fonts 디렉토리 웹폰트; DN은 실행 파일 옆 외부 `fonts/` 그대로라 해당 없음)까지 확인했다(2026-12-03 정리 재확인: `309ffd034` 뒤 AGENTS 변경 없음). 아래는 새 경로 기준이다.

| 차수 | 처리 및 검증 |
| --- | --- |
| 4 로컬 MCP·와이드 | stdio JSON-RPC로 모든 조작·상태 조회·화면 캡처·소리 포함 녹화. 기본 논리 크기는 최대1280×720·800·960·1024(16:9·16:10·4:3·5:4), 그래픽 크기 유지. [DN-RES-1~4 체크(3.2)](#dotnet-resolution-1280)·[계획](docs/dotnet-resolution-1280-plan-20261128.md). [MCP](docs/exe/cpp-mcp-server-20261106.md) · [와이드](docs/exe/cpp-wide-resolution-20261106.md) |
| 5 사용자 데이터 | Windows `%USERPROFILE%\Saved Games\Netstorm\` 아래 모든 런타임 생성물. 설정·진행은 `Saves/`, 맵은 설치 경로와 `CustomMaps/` 양쪽 읽기, 새 Edit 맵은 `CustomMaps/` 저장. 목록 무제한 스크롤과 읽기 전용 설치 확인. [cpppj 사용자 루트](docs/exe/cpp-user-data-root-20261105.md) · DN 결선 완료: 1.041 옵션 경로·1.042 CustomMaps 읽기·저장·1.043 목록 스크롤·1.044 읽기 전용 확인(단위 문서 제목의 `WP-5a~d`는 [1.1](#r4-detail) WP-5 RawGunTarget과 다른 묶음) |
| 6 한국어 | 외부 갈무리11과 한국어 명칭 규칙. 표시용 부호화·`DisplayTextInput`의 선행 이식을 화면·번역과 연결한다. [전환 체크](#korean-font-change) |
| 7 오류·로그 | 공통 오류/예외 처리와 상세 로그(`logs/yyyyMMddHHmmss.log`), 시작 실패부터 추적 가능해야 한다. **1.576 대조 미완료:** CP `LogClientDisplayAssertion`은 현재 `AssertionDetail`의 TYPE/프레임 상세를 assertion 전에 로그에 남기지만 DN 실제 `ClientHostGame`은 `ErrorLog.RecordAssertion`만 연결한다. 같은 장기 상세를 로그에 먼저 기록하고 빈 값·기존 assertion 및 선택 창 순서를 검증한다. [cpppj 로그](docs/exe/cpp-error-log-20261111.md) |
| 8 AA·FSR 1.0 | AA는 Options에서 별도 선택하며 기본OFF. **2026-11-29 후속:** FSR은 가로1280 초과 지원 해상도에서 자동ON,1280 이하로 낮추면 자동OFF·저장하며 FSR 직접 선택 항목은 지원 여부와 관계없이 제거한다. 미지원 환경에서는1280 초과 해상도를 선택할 수 없다. 지원 환경의1920·2560·3840 폭/네 화면비는 같은 화면비의1280 입력에서 확대한다.3840의16:9·16:10·4:3·5:4 높이는2160·2400·2880·3072. **DN 미완료**, [DN-RES 체크(3.2)](#dotnet-resolution-1280)·[계획](docs/dotnet-resolution-1280-plan-20261128.md)·[CP1389 계약](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md). |
| 9 시나리오 Edit | 새 맵 기본 `.english` 자동 생성, 누락 시 Test Battle 종료 오류 교정, 편집 UI에서 초기 SP·테크·플레이어·동맹 수정. [cpppj 편집](docs/exe/cpp-scenario-s3-ui-20261111.md) |
| 10 알려진 버그 | cpppj의 34건 판정과 수정 10건을 해당 파일의 이식·검증에 반영하고 NB 번호를 기록한다. [판정표](docs/exe/cpp-known-bugs-status-20261111.md) |
| 11 난이도 | Options 행과 AI 배율 부품 선행. 기본은 보통(원본), 쉬움은 적 AI의 다리·생산 주기 ×4와 채취 유닛 절반(최소 1), 어려움은 적 AI의 주기 ×½. 동맹 판정 포함. [cpppj 난이도](docs/exe/cpp-difficulty-d-20261111.md) |
| 12 스커미시 | Campaign에서 시작/취소, 적 수·AI별 난이도/동맹, 금지 유닛 최대 5개(Outpost 포함). 멀티플레이 규칙의 임의 섬·간헐천. **2026-11-29 사용자 표시 요구:** 선택 표시는 `*` 문자열 대신 기존 Options와 같은 `$Checked=라벨,명령,인자,선택값,활성값` → `MenuGumpControls.AddChecked` → `MenuGumpDraw`의 선택 아이콘을 재사용한다. 현재 DN에는 Campaign의 `Patch1101.Skirmish` 항목 삽입만 있고 해당 설정 화면·선택 표시 생성기가 없어 이번에 교체할 구현은 없었다. 화면 구현 시 AI 수·개별 난이도·동맹·금지 유닛 모두 이 계약으로 확인한다. [조사 근거](docs/dotnet-skirmish-selection-scope-20261129.md) · [cpppj 스커미시](docs/exe/cpp-skirmish-sk-20261111.md) |
| 13 기타 언어 | 일본어와 신규 독일어·프랑스어·스페인어를 포함해 영어·한국어와 총6개 언어를 목표로 한다. **CP1392~1394·WB E1504 완료, DN 구현 미착수.** 일본어 UI·공식43본문/help128주제와 신규3개 언어 모두 cpppj가 확정한 공통 자료(`assets/lang/`)를 적용한다. 외부 글꼴·영어 대체·선택/저장/재실행을 [DN-LANG-1~4](#dotnet-language-expansion)에서 검증한다. [공통 계획](LEFT_JOBS.md#language-expansion) |
| 14 QuickJS | quickjs-ng 엔진 탑재·자체 검사·라이선스 동봉. **2026-11-23 사용자 결정: 모딩 지원** — webpj 이름 체계의 공통 모드 API를 QuickJS로 제공하고 게임 로직은 C#을 유지한다. cpppj도2026-11-29 결정으로 CP-MOD-1~5 대상이며제품1428·배포1429에서1~5 전체를 완료했다. 결정·세부 단위는 [3.1](#dotnet-modding). [cpppj 엔진 계약](docs/exe/cpp-quickjs-engine-20261111.md) |
| **15 Reset All** | **미착수.** Options 맨 아래에 Reset All을 제공한다. 취소 시 현재 설정·진행을 보존하고 확인 시 `options.cfg`를 포함한 설정·게임 진행을 초기화한 뒤 종료한다. 다시 실행해 최초 상태를 검증한다. cpppj1325에서 확인/취소·초기화·종료와 최초 상태 복원을 구현했다(2026-11-22). DN은 해당 Source를 옮길 때 대조한다. [AGENTS.md](AGENTS.md) |
| 16 DLSS 4.5(DN 전용) | **미착수(2026-12-01 AGENTS).** 도입 가능하면 Options "업스케일링 방법"에서 FSR(기본)/DLSS를 고르고 1280 초과 해상도에서 적용한다. 프레임 보간은 쓰지 않고 미지원 환경에서는 항목을 숨긴다. [DN-DLSS-1~3(3.5)](#dotnet-dlss) · [NVIDIA DLSS](https://github.com/NVIDIA/DLSS) |

**공통 완료 사항.** 기존 배포의 `Netstorm.exe` 이름과 압축 스크립트, 11.01·Credits 3항목·HJOW/AI 크레딧 및 카피라이트(0.150·0.342), 폐기 클라이언트 유효성 검사 비활성·외부 접속 문서화(0.151). 0.807에서 직역 호스트가 `Netstorm.exe` 이름을 승계하고 원본 아이콘을 EXE/ZIP에 적용했다(창 표시 확인은 [0.4](#exe-icon)). 새 소비자가 생기면 외부 접속 목록을 갱신한다. [배포 스크립트](dotnetpj/package-dotnetpj.ps1) · [외부 접속](docs/dotnet-external-endpoints-20261103.md)

<a id="dotnet-modding"></a>

### 3.1 14차 모딩 — QuickJS + webpj 이름 체계의 공통 모드 API (2026-11-23 사용자 결정)

**결정.**
- dotnetpj에 QuickJS(quickjs-ng, cpppj와 같은 v0.18.0 소스·provenance `cpppj/third_party/quickjs-ng`)를 탑재해 다른 사용자가 기능을 더하는 모딩을 지원한다.
- 모드 API는 webpj의 함수·클래스 이름 체계를 따른다. webpj 내부 모듈(`Raw*`·원문 주소식 이름 등)을 그대로 노출하지 않고, 이름·형태를 webpj에 맞춘 얇은 공개 계약을 정한다. webpj가 기준 구현이고(브라우저 JS라 엔진 불필요) dotnetpj는 같은 계약을 QuickJS 바인딩으로 제공한다. 계약 설계 뒤 webpj도 맞춰 바뀔 수 있다([WB 모딩 API](LEFT_JOBS.webpj.md#modding-api)).
- 게임 로직은 C#을 유지한다(로직을 JS로 옮겨 webpj 코드를 재사용하는 안은 채택하지 않음). cpppj에도 2026-11-29 사용자 결정으로 같은 계약의 CP-MOD-1~5를 적용한다(제품1428·배포1429에서1~5 전체 완료이며 D7의 추가 연동 보류를 대체, [LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)·[계획](docs/exe/cpp-modding-plan-20261129.md)). CP 진행을 DN MOD-2~5 완료로 세지 않는다.
- **2026-11-28 사용자 변경:** DN 구현은 중지한다. WB가 공통 명세를 먼저 설계해 [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)으로 확정했다(E1470). MOD-1은 이 산출물로 완료이며 WB가 기준 구현을 계속한다. DN 재개 후 MOD-2/3 → R6 해당 기능 결선 → MOD-4/5 순서로 적용한다. 이 문서 반영을 DN 엔진/게임 구현 완료로 세지 않는다.

**2026-11-30 후속 CP-POST-MOD-1/공통1430 계획 반영 완료.** CPP CP-MOD-5c1429 완료 뒤 [최종 CPP→DN 대응/선행 조건/완료 기준](docs/dotnet-modding-port-plan-20261130.md)을 작성하고 아래 MOD-2~5를 하위 단위로 나눴다. 후속 CP-POST-MOD-2 제작자 문서는1431에서 [한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md)와 예제/배포 검증까지 완료했다. DN 실제 지원은 미구현이다. DN은 기존 복원 순서(1.439 뒤 H-1f3 차례)·이식 기준1323/오라클1322를 유지한다(계획 문서 머리의 "DN 제품1.274"는 작성 당시 값). 이 문서 갱신은 DN 구현/빌드/실행/적합성 검증이 아니다.

- [x] **MOD-PLAN-CP 최종 CPP 단계/검증 근거 동기화(공통1430).** CP1396~1429의 최종 단계→아래 DN 단위와 [상세 대응표](docs/dotnet-modding-port-plan-20261130.md)를 연결했다. 네이티브 ABI/한도·비실행 AST/파일·격리/고정 수학·실제 조회/입력/세션·저장/GUI·LAN 구성/입장/실행/기존 ID 복구·실제 TCP 봇/배포 관문의 선행 조건과 완료 기준을 기록했다. DN MOD-1만 기존 완료이며 아래 구현은 미완료다.

**검토 근거(2026-11-23 측정, scratchpad 임시 실행기·헤드리스 Chromium).** QuickJS-ng 0.18(cpppj Release 정적 라이브러리)이 webpj 실제 ES 모듈을 고치지 않고 실행했다. V8 JIT보다 5~115배(합계 약41배) 느리므로 모드 API는 이벤트·명령 단위로 두고 매 프레임·매 유닛 반복을 모드에 맡기지 않는다. `Math.sin`·`cos`·`atan2`·`pow`는 V8과 결과가 달라(2만 입력 중0.15~17.3%) 고정 JS 수학(MOD-3c)으로 맞춘다. 측정 상세는 [1.310 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261130-through-1310)의 3.1에 있다.

**세부 단위(각각 완료 기준).** 재개 지시 뒤에도 기존 R4/R5 복원 순서를 유지하며 MOD-1-CP → MOD-2/3 → R6 실제 소비자 → MOD-4/5a → R11 실제 TCP/복구 → MOD-5b/5c 순서로 진행한다. 하위 단위(1430)의 소스·검사·완료 기준 전문은 [상세 계획](docs/dotnet-modding-port-plan-20261130.md#단계-대응과-완료-기준)에 있고 아래는 한 줄 요약이다. 기존 엔진 탑재·CPP 통과 수를 새 DN 성공으로 세지 않는다.
- [x] **MOD-1 공통 모드 API 계약 v0 — WB E1470.** [확정 명세](docs/netstorm-common-mod-api-v0-20261128.md)·[API 이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[공통 예제](shared/modding/v0/examples/session-observer.nsmod.json). 이벤트/읽기 전용 조회/원래 입력 큐 명령·camelCase·정확 버전·오류/순서·독립 결정론 RNG·Math 비트 규칙·격리/자원 프로필·기본 꺼짐·DN 모드 경로를 확정했다. DN의 실제 엔진/바인딩/양쪽 적합성은 MOD-2~5 미완료로 유지한다. 브라우저의 hardMemoryLimit/hardStackLimit=false와 DN의16MiB/256KiB 강제 한도를 구분한다.
- [ ] **MOD-1-CP 계약 재대조.** 최종 공통 계약/CPP 대응표(`shared/modding/v0/cpp-bindings.json`)와 DN 실제 소유자를 대응시킨다(기존 MOD-1 완료 유지). 완료 기준: 공개 root10/명령7/사건4·키/오류·격리 프로필이 공통 JSON/스키마와 자동 대조되고 CP 전용 주소/객체를 DN API로 새로 노출하지 않는다.
- [ ] **MOD-2 QuickJS 엔진 탑재.** quickjs-ng0.18.0을 win-x64 네이티브 DLL로 빌드해(ARM64·Linux·Mac은 후순위) `Netstorm.Game` 배포에 넣고 얇은 C ABI + P/Invoke로 감싼다. quickjs-libc는 넣지 않고 한도는 cpppj `ScriptEngineLimits`와 같게 둔다. 완료 기준: cpppj `--quickjs-selftest` 6항목과 같은 자체 검사 통과, 배포 ZIP에 라이브러리·라이선스 포함. 아래 두 세부가 닫히면 체크한다.
  - [ ] **MOD-2a 네이티브 경계.** 완료 기준: 핸들/UTF8 문자열/JSValue 소유·예외 변환·콜백 rooting·Dispose/반복 생성·네이티브 오류 뒤 생존 검사와 CPP 자체 검사6항목 대응 DN 실행 검사, DLL/엔진 MIT 배포 확인.
  - [ ] **MOD-2b 모드별 VM/한도.** 완료 기준: 모드/미션별 runtime/context에서 메모리16MiB·스택256KiB·등록/사건1,000ms를 실제 강제하고 무한 루프/메모리·재귀/예외가 그 모드만 멈추며 다른 모드·게임·반복 세션/반납이 생존한다.
- [ ] **MOD-3 모듈 로더·호스트 shim.** 모드 폴더 안 ES 모듈만 불러오는 로더, `console`/`print` → 7차 로그, 계약 최소 전역, 공통 `stdlib-fdlibm-js-v0` 고정 JS 수학(`@stdlib/math-base-special-sin/cos/atan2/pow` 각0.3.1, E1480 교정)을 먼저 적재한다. 완료 기준: 공통29+256수학 벡터가 WB와 비트 일치하고 모드 폴더 밖/동적/URL import를 거부한다. 아래 세 세부가 닫히면 체크한다.
  - [ ] **MOD-3a 패키지/파일/로더.** 완료 기준: `.nsmod.json`과 `Mods/<id>/manifest.json`+정적 모듈의 WB 정규화 원문, 고정 Acorn8.19.0 AST·UTF8/중복키/경로/정확 버전·1MiB/256KiB/32모듈 검사, 금지 import·Windows 예약명·reparse·경로 탈출 거부, 검증/적재 중 guest0·메모리 로더 밖 I/O0, 공통 정상/거부 fixture 대조.
  - [ ] **MOD-3b 최소 전역/격리.** 완료 기준: Date/performance/타이머/Math.random/crypto·eval/Function/생성자 우회/Wasm·Promise/비동기 handler 차단(이름 삭제만으로 판정하지 않음), 호스트 권한 없음·7차 제한 로그, UTF16 단독 surrogate·JSON/UTF8 무손실 대조.
  - [ ] **MOD-3c 고정 수학/RNG.** 완료 기준: 동일 JS 번들/lock 전이·172상류 고지 재사용, sin/cos/atan2/pow29+256벡터 binary64 비트 일치(NaN payload 제외, native libm·float32·허용 오차 대체 금지), 게임 최초 seed+modId의 FNV-1a/xorshift32·게임 RNG 소비0·같은 입력 재현.
- [ ] **MOD-4 API 바인딩.** E1471 [적합성 자료](shared/modding/v0/conformance/README.md)와 E1477 보강(로그인 또는 실제 AI 참가자 조회, 모드별 sequence, 경계당 결과사건1회/최대16결과·tick1회, 요청별 명령8개)을 포함한 계약 v0의 이벤트·조회·명령을 DN Client/Core에 연결한다(명령은 원본 입력 큐 경유, 원본 호출 순서 보존, R6 실제 소비자 선행). 완료 기준: 공통 적합성 시험 모드 스크립트가 DN과 webpj에서 같은 결과를 낸다. 아래 세 세부가 닫히면 체크한다.
  - [ ] **MOD-4a 조회/사건/세션.** 완료 기준: R6 실제 World/Player/Brain/선택/현재 시계의 새 값 사본 조회, sessionStart→결과→tick·종료 순서/모드별 sequence, tick1게임초·경계당 최대1회, Kernel/RNG 무조작, 적재 전 null·pause·종료/전환/재시작 수명 확인.
  - [ ] **MOD-4b 실제 입력 장벽.** 완료 기준: 원래 FIFO/누름·뗌/보조 키로 공통7명령 예약, 39유효칸·원자 쌍 수용, 다음 입력 단계의 로그인·세션·pause/모달/채팅·큐 여유 재검증, 직접 SP/HP/기술/생산 호출0, stale/포화/종료 결과·늦은 입력 폐기 검사.
  - [ ] **MOD-4c 양쪽 적합성/off.** 완료 기준: 같은 패키지·정규화 상태/사건/입력열의 WB/DN 값·순서·로그·RNG/수학 대조, 모드 꺼짐 덤프/화면·원래 FIFO 불변, 원본 비교/고정 입력 fixture 강제 꺼짐, DN 실제 단일 플레이 진입/대기·새 세션 반납.
- [ ] **MOD-5 모드 관리·멀티플레이.** Options에서 모드 목록·켜기/끄기(기본 꺼짐), 모드 오류 시 그 모드만 끄고 로그, LAN(R11)에서는 참가자 모드 목록·해시 일치 검사. WB E1483의 [관리 화면/저장 경계](docs/webpj-mod-options-20261128.md)와 CP1408~1429를 기준으로 새 설치/명시 교체는 꺼짐, 변경은 다음 미션, Reset All에는 설치 모드도 포함한다. 완료 기준: 실제 GUI에서 켜기·끄기·오류 격리·교체 경합·초기화와 해시 불일치 시 접속 거부 확인. 아래 열 세부가 닫히면 체크한다.
  - [ ] **MOD-5a1 저장/원문 동일성.** 완료 기준: 사용자 루트 Mods/Saves에만 직렬/원자 쓰기, 설치/교체는 꺼짐·비실행·다음 세션 적용, 실제 실패/부분 파일·junction 검사, 옛 오류는 현재 정규화 원문이 같을 때만 끄고 교체/삭제를 덮거나 되살리지 않음.
  - [ ] **MOD-5a2 관리 UI/초기화.** 완료 기준: 메인/게임 Options의 목록·파일 가져오기·켜기/끄기·명시 교체/취소·삭제·마지막 오류를 지원 언어로 연결하고 Reset All에 설치·활성 설정을 포함한다(CustomMaps/logs 보존 정책·현재 세션과 다음 설정 분리).
  - [ ] **MOD-5a3 실제 GUI 관문.** 완료 기준: DN 배포 사본에서 실제 OS 파일 선택기/한글 경로·최대8목록·교체 취소/확정·오류 격리/재실행·초기화·쓰기 거부 설치를 확인하고 설치 자산 불변·사용자 저장만 변경됨을 해시로 검증한다.
  - [ ] **MOD-5b1 LAN 구성.** 완료 기준: 활성ID/정확 버전/WB 정규화 패키지 SHA256·신뢰 API/수학 바이트 SHA256의 ASCII ID순 정규 wire(최대8/4,096B)와 잘린 접두어·재해시 잘못된 선언·네 불일치(list/version/content/runtime) 검사.
  - [ ] **MOD-5b2 입장/로비.** 완료 기준: Native type1/보관 로그인·최초 Native 프레임 앞의 별도 preface 합의, 부분 송수신/상한/기한·Cancel/상대 교체·불변 세션 인계 수명, 불일치 때 Native receiver/guest0의 보존 장부 증명.
  - [ ] **MOD-5b3 실제 전투 실행.** 완료 기준: 동일 고정 원문/초기 post-density seed의 참가자별 로컬 입력 VM, 기본 simul=1/명시0·참가자별 로컬 포트·로그인14/PlayerKnown 이후 실행·게임 RNG 추가 소비0, 실제 p 입력→본인 사제 선택·공유 월드/SP 비교.
  - [ ] **MOD-5b4a 복구 자료.** 완료 기준: Native976B 성공 저장과 별도 자료(고정 원문/구성/seed/로컬 fault mask/route codec)의 세대·digest 결합, 복구 시 guest 비실행 재검증, 손상/누락/외래 구성·잘린 접두어·잘못된 필드 거부.
  - [ ] **MOD-5b4b 거래/실제 복구.** 완료 기준: 실제 Native 열기 전 guard·pending→976B/nonce 완료·lease/늦은 저장/부분 실패·세대 교차·잠금 삭제·Reset All, 거부 정리의 실제 커서/UI/World 반납, 새 프로세스 기존 ID 복구·꺼짐·손상 부팅 거부.
  - [ ] **MOD-5b5 최종 실제 TCP.** 완료 기준: DN 실제 상대 봇으로 정상 MOD/off·생산/건설·기존 ID 복구/서버 인수·로비/게임 네 불일치·관리 교체/삭제·다음 설정 재활성·로컬 오류 고정을 검증하고 시도 세대별 Native/receiver/guest 계수를 수집한다. 새 ID 중도 참가는 추가하지 않는다.
  - [ ] **MOD-5c 배포/인계.** 완료 기준: DN ZIP에 Game/네이티브 DLL·외부 fonts·신뢰 API/수학/Acorn·전체 고지(172상류)/출처·예제·한국어/영어 안내를 넣고(사용자 설치 MOD 제외) 전수 해시·한글 경로 압축 해제본 MOD/off·오류/복구·설치/보호 불변과 인계/로컬 커밋을 마친다. CPP ZIP 성공을 DN 배포 성공으로 세지 않는다.

초기 native Math 교체 제안은 최종 CP1401과 같은 `stdlib-fdlibm-js-v0` 신뢰 JS 번들 주입으로 구체화한다. float32/오차 허용으로 binary64 대조를 대신하지 않는다. INFO는 경고/오류 전까지 메모리 보관이다. 제작자 안내와 DN 배포에 이 정책을 명시한다. CP-MOD-5 최종 [배포1429](docs/exe/cpp-mod-distribution-1429-20261130.md)는 CPP 검증이며 DN은 위 관문을 별도로 수행한다.

<a id="dotnet-resolution-1280"></a>

### 3.2 4·8차 해상도 — 1280 기본 상한과 FSR 출력(DN-RES-1~4)

**기준.** AGENTS `33aae129b`(2026-11-28)와 [공통 정책](docs/resolution-policy-1280-20261128.md)(CP1384 완료)을 따른다. 기본 목록은 원본 세 해상도 + 1280×720·800·960·1024(16:9·16:10·4:3·5:4)의7행이다. FSR 사용 가능 시1920·2560·3840 폭 × 네 화면비의12출력을 더하고 입력은 같은 화면비의1280 폭이다(예 3840×2160←1280×720). 1920은 일반 렌더링 크기가 아니라 FSR 전용 출력이다. 옛1366×768·1600×900과 FSR 미지원 저장값은 가장 가까운 화면비의1280으로 복구한다. CP1384 검증을 DN 검증으로 세지 않는다. 착수 시점은 [DN 계획1.216](docs/dotnet-resolution-1280-plan-20261128.md)대로 기존 복원 순서(0.1)를 유지한다.

**2026-11-29 FSR 후속 — 인계 반영 완료·제품 구현 미완료.** 사용자가 [CP1389](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md)(`6e10db44d`)의 동작을 DN에도 적용하도록 요청했다. 가로1280 초과 해상도 선택 시 FSR이 꺼져 있어도 자동으로 켜고,1280 이하로 낮추면 켜져 있어도 자동으로 끈다. 미지원 환경은1280 초과 해상도 선택을 막고, FSR 켜기/끄기 항목은 모든 Options 경로에서 제거한다. 안티앨리어싱은 독립 선택으로 유지한다. 현행 `HostPopupMenu.cs`에는 `FSR 1.0 Upscaling` 수동 토글이 남아 있어 제거 대상이다. DN-RES 구현은 기존 복원 순서를 따른다(2026-12-03 재확인:1.229 뒤 `ScreenResolutions`·`HostOptions` 변경 없음, `HostPopupMenu`는1.441의 표시 깊이 교정뿐이며 FSR 토글이 그대로 있음). CP 검사186건·GUI5회를 DN 검증으로 세지 않는다.

- [ ] **DN-RES-1 공유 정책과 시작 설정.**
  - 완료(1.229): `ScreenResolutions`의 기본7/FSR12 목록·지원/논리 변환·옛 값/잘못된 값/거리 동률 복구, `HostOptions`의 현재 기본 크기 복구·저장, `HostPopupMenu` 기본7행, 기본7해상도의 실제 GPU 치수·RGBA 일치. 실제 FSR 장치가 없어 지원 판정은 false다. [1.229](docs/dotnet-canon-1229-20261129.md)
  - [ ] **DN-RES-1a 표시/논리 크기 분리.** `HostOptions`에서 표시 크기와 논리 크기를 나누고 `Program`이 큰 `Screen`을 할당하기 전에 정리한다. 완료 기준: CLI·`options.cfg`·메뉴가 같은 정책을 쓰고 표시≠논리 쌍이 저장·재실행 뒤에도 같은 값으로 복구된다.
- [ ] **DN-RES-2 실제 FSR 장치.** DesktopGL 출력에 AMD 공식 EASU→RCAS를 연결한다(cpppj `third_party/fsr1` 헤더·라이선스 공유, 창/문맥 소유는 MonoGame). 먼저1.216 후보의 두 실패를 해소한다: 검사 Screen의 모드/clip 미초기화로 GPU 입력이 검정, AMD 헤더 `packHalf2x16`의 GLSL 4.2 요구. 완료 기준: 셰이더 컴파일·표면 준비 성공 뒤에만 지원을 공개하고 실패 시 같은 화면비1280으로 복구하며, 실제 GPU에서 단색/방향/가장자리 출력과 GL 상태 복원·resize/context 재생성/Dispose 수명을 확인한다. 아래 세 세부가 닫히면 체크한다.
  - [ ] **DN-RES-2a 1.216 후보 실패 해소.** 검사 Screen의 모드/clip 미초기화로 GPU 입력이 검정인 문제와 AMD 헤더 `packHalf2x16`의 GLSL 4.2 요구를 해결한다. 완료 기준: 실제 GPU에서 셰이더 컴파일·표면 준비가 성공한다.
  - [ ] **DN-RES-2b EASU→RCAS 연결과 지원 공개.** 완료 기준: 준비 성공 뒤에만 지원을 공개하고 실패 시 같은 화면비1280으로 복구한다.
  - [ ] **DN-RES-2c 출력·수명 확인.** 완료 기준: 실제 GPU에서 단색/방향/가장자리 출력과 GL 상태 복원·resize/context 재생성/Dispose 수명을 확인한다.
- [ ] **DN-RES-3 메뉴와 실제 변경.** 원본 `SETSIZE` Tell부터 창·`Screen`·메뉴·입력·미션 소유자가 바뀌는 실제 호스트 변경을 잇고 미션 중 변경 허용 여부를 판정·검증한다.
  - [ ] **DN-RES-3a 목록·직접 선택 제거.** `HostPopupMenu`와 공통/게임 중 Options의 FSR 토글을 제거한다. FSR12행은 실제 장치 준비 성공 시에만 추가하고 체크는 표시 크기로 읽는다. 미지원 시 기본7행만 보이며 CLI·직접 Tell·해상도 변경 API로도1280 초과 출력을 우회할 수 없어야 한다.
  - [ ] **DN-RES-3b 자동 전환·저장 수명.** 지원되는1280 초과 해상도 선택은 `fsr1=1`,1280 이하 선택은 `fsr1=0`으로 동기화하고 저장한다. 시작 시 복구된 해상도에도 같은 정책을 적용하며 옛 수동 값은 덮어쓴다. 1.574 대조에서 제품 `InterpretNativeOptions`가 FSR 가능 여부를 고정 false로 전달하고 CP `InterpretFsrOptions`에 대응하는 자동 동기화가 아직 없음을 확인했다. 변경 취소는 기존 설정을 보존하고, 재시작 대기 중에는 실제 현재 표시 크기로 GPU 출력을 결정한다. 안티앨리어싱·다른 설정·진행값을 보존한다.
- [ ] **DN-RES-4 검증·배포.** 기본7행/FSR12행·화면비 교차곱과 고해상도12개 × 기본7개 왕복의 자동ON/OFF·저장/재실행·변경 취소, 모든 Options의 FSR 토글 부재를 확인한다. 미지원 시7행만 노출·고해상도 CLI/직접 Tell/API 거부·옛 고해상도 저장본의1280/FSR OFF 복구, 잘못된 쌍, 실제 GPU의 입력 역변환/레터박스·문자, fullscreen→종료→재실행도 확인한다. 출력 프레임은 숫자 60/120 선택 대신 [기본/향상](#dotnet-output-frame-quality) 계약과 조합하여 검증한다(해당 기능 미구현은 별도로 기록). 완료 기준: 해당 변경의 Client 전체 회귀, Game 배포의 FSR 라이선스 동봉, 인계·로컬 커밋. 물리 모니터·Windows 11/ARM은 사용자 확인으로 남긴다.

<a id="dotnet-output-frame-quality"></a>

### 3.3 R9 출력 프레임 — 기본/향상(DN-FR-1~4)

**참조 구현 갱신(2026-11-29).** CP1390(`8e24aa528`)은 기본/향상 설정·원본 주기 유지·완성 화면의 중간/현재 BGRA 표시와 전체 출력/커서·팔레트/장면 수명을 구현했고 배포1391도 검증했다([구현·439검사·한계](docs/exe/cpp-frame-output-1390-20261129.md)·[배포](docs/exe/cpp-frame-output-package-1391-20261129.md)). WB E1503은 기본만 사용하고 향상은 잠금이다. **아래 DN-FR은 모두 미구현이며 기존 복원 순서 뒤 R9에서 진행한다**(2026-12-03 재확인: `HostPopupMenu.cs`에 숫자 `Frame Rate` 하위 메뉴와 `Patch1101.SetFrameRate`가 그대로 있다). CP/WB 결과를 DN 완료로 세지 않는다.

**2026-11-29 확정 요구·문서 반영 완료·DN 구현 미완료.** [공통 계약 0.9](LEFT_JOBS.md#output-frame-quality)을 따른다. 이전 R9의 60/75/120 FPS 선택과 비행체 보간 보류를 대체한다. 기본은 **원본 게임 10.78**의 대상별 그림 교체·위치 계산·출력 동작이며 기본값이다. 향상은 모든 동적 출력에 중간 프레임을 보간하여 프레임 수를 2배로 하고, 재생 시간·게임 논리·공격·음향·난수·저장/네트워크 동작은 유지한다. 현행 cpppj 화면이나 한 가지 고정 FPS를 기본의 정의로 삼지 않는다. WB는 기본만 사용하고 향상은 잠금이라는 공통 예외를 유지한다.

- [ ] **DN-FR-1 메뉴·설정.** `HostPopupMenu`·공통/게임 중 Options의 숫자 FPS 선택을 기본/향상으로 교체하고 기본값·저장/재실행·옛 `maxFPS`/직접 명령/일반 실행 인자를 이행한다. 1.574 대조에서 DN `ClientOptionsInterpreter`는 여전히 `maxFPS`를 읽는 반면 CP는 이 키를 제거하고 `frameQuality`를 읽는다. 완료 기준: 두 모드만 선택 가능하고 옛 숫자 설정이 우회 적용되지 않는다. 검사 전용 고정 시각/프레임 수 제한은 제품 FPS 선택과 구별한다.
- [ ] **DN-FR-2 원본 기준·표시 분리.** 같은 실제 Client 시계·입력·Kernel·음향/난수 소유자를 유지하며 원본 대상별 기준을 확인하고 추가 표시를 논리 갱신과 분리한다. 완료 기준: 기본의 원본 대조와 같은 시각/입력의 기본·향상 논리 상태/공격·난수·저장 결과 일치다.
- [ ] **DN-FR-3 모든 출력 보간.** CP `Client::RefreshPaletteConsumers`의 향상 모드 커서 팔레트 재생성 조건과 제품 `ClientHostGame.PaletteRefresh`의 미연결 소프트웨어 커서 장치도 같은 단계에서 연결한다(1.572 대응표 재대조에서 미구현 확인). 1.576 대조에서 CP 주 프레임·영상 전환의 `BeginFrameOutput`/`ResetFrameOutput`과 두 번 표시 경계가 DN `ClientHostGame.Update`/`Draw`에는 아직 없는 것도 확인했다. 이동·스프라이트·건물·투사체·효과·지형/팔레트·구름·카메라·메뉴/UI·커서·영상까지 공통 계약의 동적 출력 목록과 MonoGame 최종 표시를 연결한다. 완료 기준: 일부 비행체/좌표에 한정하지 않고 대상별 2배 표본·실제 중간 그림·동일 재생 시간을 확인한다.
- [ ] **DN-FR-4 통합 검증·배포.** 모드 선택/저장·전환·일시정지/재개·생성/삭제·장면 수명·음향 동기와 화면비/AA/FSR·성능·배포를 검증한다. 완료 기준: 기본 원본 대조·향상 논리 불변/보간 경로 누락0, 관련 검사와 실제 표시 결과·물리 주사율 한계 구분 및 인계·로컬 커밋이다. 기존 60/120 검사 결과나 CP 결과를 DN 완료로 세지 않는다.

<a id="dotnet-language-expansion"></a>

### 3.4 R8 13차 언어 확장 — DN-LANG-1~4(2026-11-29 계획)

**공통 자료 확정(CP1392~1394)·WB E1504 완료, DN 자료 적용/제품 구현 미착수.** 지원 목표는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. 기존 복원 순서를 유지하며 R8에서 적용한다. 선행 조건이던 CD판 번역 현황 조사는 CP1392에서 끝났다. 독일어는 CD·10.78 모두 TAFF39파일의 실제 번역이 있어 재사용했고, 프랑스어·스페인어의 `config`/`xlat` 2파일은 게임과 무관한 시험 자료여서 재사용을 거부하고 현행 영어 기준으로 번역했다(기계 번역+용어 교정이며 사람 문장 검수 완료가 아니다). 공통 자료는 `assets/lang/{german,french,spanish}/`(언어별 공식43본문·UI579키·`provenance.json`)이고 기존 언어 번호(프랑스어2·독일어3·스페인어4·일본어5·한국어7)를 보존한다. 악센트·ß·ñ·¿/¡는 원본 비트맵 글꼴에 그림이 있어 cpppj는 새 글꼴을 쓰지 않았다. [원천·공통 자료](docs/language-expansion-20261129.md) · [WB 적용](docs/webpj-six-languages-20261129.md). CD10.72 실행 복원 보류와 번역 자료 조사를 구별하고 CP/WB의 조사·검증을 DN 구현 완료로 세지 않는다.

- [ ] **DN-LANG-1 원천·재사용 대응 확인.** CP-LANG-1~2의 CD10.72/10.78/현행 영어 조사표에서 언어별 실제 번역·누락·인코딩·키/본문 대응을 확인한다. 완료 기준: 신규3개 언어의 재사용 출처와 보완 대상이 명확하고 별도 중복 번역을 시작하지 않는다. 선행 자료는 확보됐다: [공통 조사·자료](docs/language-expansion-20261129.md)·[조사 JSON](docs/language-source-audit-20261129.json)·`assets/lang/<언어>/provenance.json`(CP1392~1393).
- [ ] **DN-LANG-2 공통 번역 자산 적용.** 일본어 확정본과 CP-LANG-3의 독일어·프랑스어·스페인어 공통 자료를 실제 로더·메뉴/Tell·미션/튜토리얼·도움말에 연결한다.11.01 추가 UI·Credits/About·튜토리얼 조건 안내39키도 포함한다. 1.573 대조에서 CP `UsesBundledLanguage`의 독일어·프랑스어·스페인어 공통 번역표 선택과 적재가 DN에 연결되지 않았음을 확인했다. 기존 `RootLanguageNumbers.IsExtended`는 일본어·한국어 글꼴 판정이므로 공통 번역 자산 선택과 구별한다. 1.576에서 실제 `ClientHostGame.RootFactories` 번역 소비자는 아직 `d/xlat.<언어>`만 직접 조회하는 것을 확인했으며 공통 번역 자산과 영어 대체도 이 소비자까지 연결해야 한다. 완료 기준: 원본 재사용/신규 번역/영어 대체를 추적할 수 있고 섹션·링크·그림·치환자·대본 명령과 게임 초기값을 보존한다.
- [ ] **DN-LANG-3 선택·설정·글꼴.** 실제 Game의 언어 선택·사용자 홈 설정/재실행·영어 대체와6개 언어 출력을 연결한다. 갈무리11·Noto Sans JP 정책을 유지하고 신규 언어의 악센트·합자·ß·ñ·¿/¡ 및 긴 문장/줄바꿈을 점검한다. 완료 기준: 기존 언어 식별자/설정이 유지되고 필요한 글꼴은 실행 파일에 내장하지 않고 외부 `fonts/`에 배치된다.
- [ ] **DN-LANG-4 검증·배포·인계.**6개 언어별 선택/저장/재실행·UI/도움말/미션 본문·영어 대체와 화면비별 잘림/문자·관련 검사·배포 ZIP의 번역/글꼴/라이선스를 확인한다. 완료 기준: DN 실제 경로의 결과와 남은 사람 문장 검수를 구별해 기록하고 인계·로컬 커밋을 마친다. 기존 CP/WB 결과나 영어 대체만으로 번역 완료를 판정하지 않는다.

<a id="dotnet-dlss"></a>

### 3.5 16차 DLSS 4.5 도입 검토 — DN-DLSS-1~3(2026-12-01 AGENTS)

**기준.** AGENTS.md dotnetpj 16차(`407527a9a`·`e831e3a09`·`b597a149e`, 최종 문구 DLSS 4.5)를 따른다. 참고 자료는 [NVIDIA DLSS](https://github.com/NVIDIA/DLSS)다. 도입이 가능하면 메인 메뉴 Options에 "업스케일링 방법"(FSR/DLSS, 기본 FSR)을 추가하고 업스케일링이 동작하는 1280 초과 해상도에서 선택한 방식을 적용한다. DLSS 프레임 보간은 쓰지 않으며 DLSS를 쓸 수 없는 환경에서는 항목 자체를 숨긴다. dotnetpj 전용 요구이며 [3.2 DN-RES](#dotnet-resolution-1280)의 실제 FSR 장치 뒤 후순위다. 검토·구현은 아직 하지 않았다.

- [ ] **DN-DLSS-1 도입 가능성 검토.** DesktopGL/MonoGame 출력 경로와 DLSS SDK의 그래픽 API·GPU/드라이버 요구·라이선스/재배포 조건을 대조한다. 완료 기준: 도입 가능/불가 판정과 근거 문서를 남기고, 불가면 사용자에게 보고한 뒤 아래 두 단위를 진행하지 않는다. 첫 확인 대상은 MonoGame DesktopGL(OpenGL) 출력에서 DLSS SDK를 쓸 수 있는지다. 검토는 2026-12-01 사용자 결정로 나중에 진행한다.
- [ ] **DN-DLSS-2 업스케일링 방법 선택.** DN-RES-2의 FSR 출력과 같은 경로에 DLSS를 붙이고 Options "업스케일링 방법"(FSR 기본)·저장/재실행·1280 초과에서만 동작·프레임 보간 미사용·미지원 환경 항목 숨김을 연결한다. 완료 기준: 지원/미지원 두 환경에서 항목 노출·선택·저장 복구가 계약대로 동작한다.
- [ ] **DN-DLSS-3 검증·배포.** 완료 기준: 실제 GPU의 출력·레터박스·입력 역변환·resize/수명 확인, 배포 ZIP의 DLSS 런타임/라이선스 고지, 인계·로컬 커밋. 물리 GPU 확인은 사용자 확인으로 남긴다.

<a id="resync-scope"></a><a id="cpppj-requests"></a><a id="dotnet-inventory"></a>

## 4. cpppj 동기화와 이식 목록

- **cpppj 현행은 제품1444/11.01·최신 ZIP1431(배포 제품1428, 6개 언어·CP-MOD-1~5 전체 완료)다.** DN 이식 기준1323/오라클1322를 임의로 올리지 않는다.1328~1330 추가 요구는0.1, 일본어43본문/help128주제는 R8 13차, 1345의 확장 AI 이름31BYTE 제한은 언어 무관 후속, 도움말/LAN1363~1375는 DN-MP-01~08, 튜토리얼1371~1372는 [DN-TUT-1~4](#tutorial-objective-port), 로그1377은 R8 7차/해당 소비자 재대조, 정지 커서1382·튜토리얼 가격/난이도1383은 DN1.215에서 반영, 1280 해상도1384·FSR 자동 전환/토글 제거1389는 [3.2 DN-RES](#dotnet-resolution-1280), 생산 격자1386은 DN1.230, 스커미시 선택 표시1387은 R8 12차, 출력 프레임1390~1391은 [3.3 DN-FR](#dotnet-output-frame-quality), 6개 언어1392~1394는 [3.4 DN-LANG](#dotnet-language-expansion), 사제 훈련 공식 완료 기록1433은 [1.2](#r6-preports)에서 확인하고, 메인 메뉴 타이틀 높이1435는 DN1.415, 타이틀 RGB 업스케일1441~1443은 DN1.440에서 반영했고, 최초 Edit 로딩창1438~1440은 [0.6 DN-EDLOAD-1~2](#edit-first-load), 아크 스파이어0×0 Dude 중심 수정1444는 [0.7 DN-ARC0-1~3](#arc-spire-zero-footprint)(DN 이웃 본체 1.565 반영, 실제 Session 회귀는 R6 이후)이다. cpppj 모딩 CP-MOD-1~5는1429에서 전체 완료했고,1430의 최종 단계 계획 동기화에 따라 DN은 [3.1](#dotnet-modding)을 따른다. 기존 변경 파일/base별 상세는 [정리 전4절](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)에 있다. 현재 재대조를 수행한 것으로 세지 않으며 각 소비자·fixture·검사까지 확인한 뒤 PORT_MAP base를 올린다. CP1380 사용자 결정대로 전투 중 새 ID 참가는 추가하지 않는다. [공통 현행](LEFT_JOBS.md)
- **기존 재대조 규칙.** CPP 소스는 커밋된 HEAD를 사용한다. 해당 소비자를 옮길 때 바뀐 cpp 소스·fixture·검사를 함께 확인하고, cpppj 테스트 자동 플레이와 관전 경계는 R5/R6에서 잇는다. [오라클 자동 플레이](docs/testing/cpp-autoplay-test-guide.md)
- **현재 집계(2026-12-03 정리 재집계, 1.564 기준).** PORT_MAP은 1.577에서 객체 안내 대응 2행을 등록해 물리2,555줄/자료2,550행이다(기존 1.564 집계: port1,666·L1 630·session252, 고유 base709개; 새 행 session2). fixture634개(`dotnetpj/tests/Shared/cpp-fixture-manifest.tsv`)이고 `5e173e3bb` 뒤 새 C#524파일 중115파일이 미등록이다(아래 행 누락). `tools/port_inventory.py`의 실제 관측은 CPP1,273단위174,964줄 중 DN 대응862단위137,484줄·미대응411단위37,480줄이다. 이 도구는 파일 단위라 1.447의 시나리오, 1.456·1.459·1.463·1.476·1.479의 미리보기·위치·객체 취득·커서 동작·내려놓기, 1.482 생산 조각 반환처럼 기본 생성/경로나 독립 본체만 대응한 CPP 행도 파일 전체를 대응으로 센다. 일부 결선을 전체 CPP 부모 이식 완료로 세지 않는다. 1.337~1.564의 범위는 [0.1 요약표](#now)에 있고 남은 tail InstallUi·Guide/로딩 UI는 [H-1f3](#now)이다. RawSurfaceRitual.cpp는 보호막 getter/분배만 대응한다. 파일 쌍별 git 이력 조회(`cpp_sync.py --ports`)는1.344에서 장시간 실행되어 중단했으므로 base 재대조는 아래처럼 고유 base마다 한 번씩 센다. [등록표 교정](docs/dotnet-canon-1344-20261201.md)
- **PORT_MAP base 재대조 대기(2026-12-03 재집계).** 행의 base 뒤 cpp가 바뀐 행은470행/cpp171파일이다(고유 base709개마다 `git diff --name-only <base> HEAD -- cpppj/src` 한 번씩, 직전 정리449행/166파일). 미갱신 상위는 `RawCampaignSession.cpp`57/106·`ClientMain.cpp`55/55·`ClientMain.h`25·`RawCampaignSession.h`25·`RawMenuControls.cpp`14/17·`RawSurfaceWorld.cpp`14/16·`UberGump.cpp`13/13·`CampaignClientServices.cpp`7/9·`CampaignTemplateStorage.cpp`7·`ClientCampaignTransport.cpp`·`RawMenuControls.h`·`Screen.cpp`·`RawAssetPostPop.cpp` 각6/6·`UberEditor.inc`6/9다. **직전 정리(`90c4ea270`) 뒤 cpppj/src 변경21파일 판정:** CP1438~1440 최초 Edit 로딩창(`EditorMapCatalogFiles.cpp/.h`·`SoloMapCatalog.cpp`·`UberGump.cpp/.h`)은 [DN-EDLOAD-1~2](#edit-first-load), CP1441~1443 타이틀 RGB(`ClientMain.cpp`·`GumpDraw.cpp/.h`·`RawBackgroundGifControls.cpp`·`Renderer.cpp`·`Screen.cpp/.h`)는 DN1.440이 동작을 반영했으나 새 `MenuTitleColor.cpp/.h` 2행만 `329d2ac69`로 등록하고 기존 대응 행은 1.566에서 7행, 1.568에서 18행, 1.569~1.571에서 9행, 1.572에서 15행, 1.573~1.575에서 11행, 1.576에서 남은 13행을 대조해 관련 73행에 미갱신 base가 없다(DN-ARC0-2 완료; 후순위 미구현은 각 항목 유지)(대응표 밖 `FrameInterpolation`은 DN-FR, `FrameRecorder`·`McpServer.cpp`는 4차 MCP, `CMakeLists.txt`는 빌드). CP1444 아크 스파이어(`RawSquidNeighbors.cpp`)는 **DN 이웃 본체·해당 base를 1.565에서 반영**했다([DN-ARC0-1~3](#arc-spire-zero-footprint)). **이전 판정 유지:** CP1435 대응 중 DN1.415가 올린3행 밖(`Assets/GifImage.cs`, `GifImage.h`→`Display/GifImage.cs`, `BackgroundGifStorage.cs`·`ClientHostGame.BackgroundGifs.cs`)과 CP1433 `client/Mission.cpp`의 대응2행(`MissionScript.cs`·`GuideMissionScriptLifetime.cs`, [1.2 사제 훈련 기록](#r6-preports))은 미갱신이고 `TutorialInit.cpp`(1행)도 CP1383 뒤 그대로다. CP1396~1429(모딩·LAN) 변경 cpppj/src101파일(신규47) 중 대응표 안29파일(`ClientCampaignTransport.cpp`·`UberEditor.inc`·`app/main.cpp`·`UberGump.cpp` 등)은 대부분 MOD/LAN 복구 결선([3.1](#dotnet-modding)·R11)이다. **언어·모드 무관 재반영 후보**는 1428의 MP Players 메뉴 네 장치(`RawCampaignSession.cpp`의 rank/level/rankPicture/format)와 메뉴 보고 UTF-8(`RawMenuControls.cpp`의 `MenuReportText`)이다. 1444의 `RawSquidNeighbors.cpp` 발자국 하한은 1.565에서 반영했다. 다리 복구 관측(`RawBridgeObservation`·`RawSquidReceive/Transmission.cpp`·`RawBridgeDecay.cpp`)은 동작을 바꾸지 않는 진단이다. 대응표 밖72파일은 신규 MOD/LAN47(`platform/Mod*`·`client/Mod*`·`LanRecovery*`·`LanBattleRoutes`·`ClientModManager`·`PacketExecution*` 등)과 기존 수정25(`ResetAllSettings.cpp`·`UberLan.inc`·`UberReconnect.inc`·`RawBattleReconnect`·`McpServer.cpp`·`ScriptEngine` 등)다. `RawPacketDelay.cpp`는 DN `RawPacketDelay.cs`가 있으나 행이 없다(아래 행 누락). CP1386~1393의 대응표 안 `Screen.cpp`·`Screen.h`·`RawProductionControls.cpp`·`BaseFile.cpp`·`ClientTitleBitmaps.cpp`·`LanguageOptions.h`도 미갱신이고, 대응표 밖 `FrameInterpolation`·`FrameRateOption`·`GpuPresenter`는 DN-FR, `RawGameMenus`·`SkirmishSetup.cpp`·`KoreanResources.cpp`·`EuropeanProductCatalog.inc`·`EuropeanSkirmishCatalog.inc`는 DN-LANG/R8 대상이다. 새 행을 손으로 등록할 때 base는 floor `f95a8db28`가 아니라 대조한 cpp 파일의 마지막 변경 커밋(40자)을 쓴다(2026-12-02 후속에서 floor 등록12행을 바로잡은 경위는 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564) 4절). 파일별 행 수 목록은 [1.394 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261201-through-1394) 4절에 있다. 해당 소비자를 옮길 때 재대조한다.
- **PORT_MAP 행 누락(2026-12-03 재집계).** `5e173e3bb`(20261124-14 DN, RU-3 등록 명부) 뒤 새로 만든 C#524파일 중115파일에 행이 없다(직전 정리111파일). 그 사이 기존 미등록4파일(`ClientCampaignTransport`·`SpriteWorldRenderer`·`HostSession.Cursor`·`ClientHostGame.WorldDrawing`)은 등록됐고, 1.440~1.564의 새 C#55파일 중8파일(`SoftwareCursorOverlay`·`SoftwareCursorCache`·`WindowsSoftwareCursorCapture`·`ClientHostGame.SoftwareCursor`·`SavedStateFileWrite`·`ClientHostGame.SavedStateWrite`·`HostSession.ConstructionLocal`·`HostObjectHintGump`)이 새로 미등록이었다. 1.577에서 `HostObjectHintGump`와 새 `ClientHostGame.ObjectHint`를 등록해 현행 미등록은114파일이다. 계열별 미등록: Assets1(`RawFileName.Query`) · Net1(`RawPacketDelay`) · Client 루트30(`ExistingEditorCommitState`·`SavedStateFileWrite`·`ClientMeta*`15·`ClientLocalServerDiscovery`·`ClientLocalServerSearch`·`ClientChallengeLoginReply`·`ClientConnectionEndedReceiver`·`ClientRootLoginReply`·`ClientStateBattleStart`·`NativeCarrierPacketReceivers`·`NativeConstructionPacketReceivers`·`ClientContentIncomeSender`·`ClientSurfaceGlobals.Content`·`ClientDiagnosticGlobals`·`ClientTraceLog`·`RawIntroMenu`) · Audio1(`SceneMusicWorldQueries`) · Display17(`ClientPaletteGlobals`·`Screen.NativePalette`·`SoftwareCursorOverlay`·`RawCameraCommit`·`RawCameraPresent`·`RawDrawSubmission`·`RawRendererClouds`·`RawRendererPrelude`·`RawRendererViewport`·`RawTileSprites`·`SpriteAssetViews`·`SpriteColorBinding`·`SpriteHitPointBar`·`SpriteSessionState`·`SpriteVirtualAdditional`·`SpriteVirtualFrames`·`SpriteVtableLookup`) · Gump11(`BattleOptionMutations`·`BattleOptionSlots`·`BattleOptionTexts`·`KnowledgeSort`·`NativeBattleInfoInput`·`NativeBattleInfoMenus`·`NativeMetaBattleDescription`·`NativeNsInfoDispatch`·`NativeNsInfoInput`·`NativePlayerInfoInput`·`StormPowerRefresh`) · Host28(`ClientStartupStep`·`HostGumpFormRuntime`·`HostHtmlText.FloatingSp`·`HostMissionHudRouting`·`HostNsInfoExternalRead`·`HostProductionFormBinding`·`HostProductionUpdate`·`HostUberRoot`·`HostSession` 부분 파일20: `AcidZap`·`AiCarriers`·`AiCollectors`·`AiDrySpots`·`AiPriests`·`Camera`·`CameraHome`·`CarrierMove`·`ConstructionLocal`·`CursorMana`·`CursorRange`·`EditorCommit`·`Minimap`·`MoneyNotice`·`ObjectMenuInfo`·`ProductionMaintenance`·`SalvageCommand`·`SavedState`·`VortexDeparture`·`WorldDrawing`) · Input2(`RawCameraPan`·`RawSavedCameraKey`) · Core4(`RawCameraHome`·`RawObjectCollection`·`RawTileGroupCollection`·`RawSurfaceStorage.Gump`) · Game19(`HostAudioLog`·`SoftwareCursorCache`·`WindowsSoftwareCursorCapture`·`ClientHostGame` 부분 파일16: `Builder`·`Camera`·`CarrierDrop`·`ContentDevices`·`Cursor`·`EditorCommit`·`FloatingSp`·`HudDividers`·`MissionChat`·`PaletteConstruction`·`Placement`·`PriestPrayer`·`ProductionDeck`·`SavedStateWrite`·`SceneWorld`·`SoftwareCursor`). 이 파일들의 머리 주석이 근거로 드는 cpp 중 대응표 밖 단위(`NativeMeta*`·`NativeBattleInfo*`·`RawBattleOption*`·`RawStateBattleStart`·`RawRootLoginReply`·`RawLocalServerDiscovery`·`RawPacketDelay` 등, 0.983 정리 때31단위·2,113줄, 참조만 하는 `State`·`RawMeltdown` 포함)는 행마다 대응 판정이 필요하다. 다음 PORT_MAP 갱신 때 행을 더하고 `port_inventory.py`를 다시 돌린다. 파일 목록: `git diff --name-only --diff-filter=A 5e173e3bb HEAD -- dotnetpj/src`를 PORT_MAP csharp 열과 대조한다.
- **파일 계열 목록.** 현행 [PORT_MAP](dotnetpj/PORT_MAP.tsv)과 `python -X utf8 tools/port_inventory.py --families dn`을 사용한다. 예전 단계 배정 및 대응 파일의 미완 부분은 [보관본 2.4~2.7](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)에서 찾는다. 단위 작업은 해당 계열이나 큰 파일 하나를 옮기고 검사·호스트 결선까지 확인한다.
- **cpppj 전달 항목.** 상태 덤프와 고정 시각 요청은 해결됐다. fixture 헤더·모듈 연결 상태표, `GraphTests` 슬롯 열 범위와 `ClearProcesses` 뒤 정기 조회 진단의 이전 요청은 보관본 1.4에 있다. 변경이 필요하면 사용자에게 전달한다.

<a id="verify-levels"></a><a id="user-checks"></a><a id="dotnet-constraints"></a><a id="07-계속-유효한-결정제약"></a><a id="dotnet-commands"></a><a id="dotnet-ops"></a>

## 5. 검증과 작업 규칙

- **L1** 원본 x86 fixture, **L2** 시작 상태 덤프, **L3** 고정 시계·입력열 뒤 상태 해시, **L4a** 논리 화면 픽셀, **L4b** 소리 시점·곡 선택, **L5** 자연 완주·저장·재실행. 파일 이식·집중 검사·실제 세션 결선·전체 일치를 각각 기록한다. `snapshot`과 `snapshot-output`을 구별하고 실행 근거에 SHA·시드·고정 시각·프레임·스크립트·옵션을 남긴다.
- **사용자 확인.** L5와 전체 화면/청취·MP/LAN·공격형 공중3종 실제 생산/조작은 사용자 확인 범위다. 포획·희생·특정 적 공격·승리는 캠페인1-1~1-5·스커미시에 한해 아군AI 활성화로 테스트할 수 있고 다른 미션은 사용자 확인으로 남긴다(2026-11-22). 창 실행은 AGENTS.md의 명시 확인·예외 PC 규칙을 따른다. Windows 10에서 통과하면 Windows 11 실기와 사용자 관찰만 남은 상태에서도 다음 단계로 진행한다. 물리 DPI·4K FSR·UAC는 R8 이후, `DSERR_NODRIVER` 실장치 재검사는 출력 장치가 있는 PC에서 한다. [소리 장치 기록](docs/dotnet-sound-device-20261114.md) · [공통 실행 범위](LEFT_JOBS.md#rules-verify)
- **공통 기능 경계.** CHEAT 메뉴는 Edit에서만 표시한다. 연녹색 직사각형 분석은 보류다. 폐기된 인터넷 master/root·검증·ping/진단은 비활성 상태를 유지한다. 도움말 링크와 LAN은 해당 사용자가 선택한 경로를 따른다. [공통 계약](LEFT_JOBS.md#rules-verify)
- **오라클과 자료.** `cpppj/build/bin/Release/Netstorm.exe`를 PowerShell에서 빌드한다. 실행은 `extracted/dotnet-oracle-data/` 사본과 분리한 사용자 루트로 진행하며 `originals/` 해시를 전후 확인한다. 0.606의 VM 소프트웨어 GPU 환경은 [재측정 기록](docs/dotnet-l2-0606-20261117.md)에 있다. 일반 덤프 비교와 최초 실행 검증의 옵션을 구별한다.
- **검사 명령.** `dotnet build dotnetpj/Netstorm.sln -c Release`, `dotnet test dotnetpj/Netstorm.sln -c Release`, `python -X utf8 dotnetpj/tools/cpp_sync.py`를 쓴다. 실제 TYPE 검사는 기본 데이터 또는 `NETSTORM_DATA`로 선택한 보호 자료 사본을 읽는다. 2026-11-19 사용자 지시로 정기 전체 회귀는 4단위당 1회만 수행한다(마지막 완료·다음 번호는 [정기 기준](#regression-next)). fixture는 사본 없이 한 소비자 프로젝트에 링크하고 `cpp_sync.py --update --add`로 매니페스트에 등록한다. GUI 명령·변이 검사·등록 규칙 전문은 보관본 6.1에 있다. 정기 전체(약16분+빌드)는 도구 포그라운드 제한(600초)을 넘으므로 Git Bash에서 `dotnet test dotnetpj/Netstorm.sln -c Release --artifacts-path extracted/dotnet-NNNN-full-artifacts -m:1 -p:UseSharedCompilation=false --logger "trx;LogFilePrefix=dotnet-NNNN-full" > extracted/dotnet-NNNN-full.log 2>&1`을 백그라운드로 실행하고(PowerShell 5.1의 `>`·`Tee-Object`는 UTF-16) Assets·Core·Client 세 결과 줄을 확인한다(1.393처럼 Assets DLL이 빠지면 같은 명령을 다시 실행). [L2 도구](docs/dotnet-l2-batch-20261114.md) · [L4a 도구](dotnetpj/tools/l4a_compare.ps1) · [덤프 형식](docs/exe/cpp-session-state-dump-20261109.md)
- <a id="regression-next"></a>**정기 회귀 단일 기준(이 줄만 갱신).** 1.676에서 1.675 소스와 직렬화 검사를 독립 새 빌드해 Assets383·Core4,561·Client4,456 합계9,400건이 통과했고 음향 실장치2건은 건너뛰었다. 상세와 결과 파일은 [1.676](docs/dotnet-canon-1676-20261204.md)에 있다. 1.677과 1.679의 코드는 이 회귀에 포함되지 않는다. **다음 정기는1.680 단위 커밋 전** 수행한다. 다른 절·단위 문서에는 다음 번호를 따로 적지 않는다.
- **착수·보호·커밋.** AGENTS.md·LEFT_JOBS.md와 이 문서, git status/log를 확인한다. dotnetpj 이식에 디컴파일은 필요 없다. AGENTS.md·기존 원본/CD 파일·README 개요·기존 fixture를 보호한다. 작업 단위마다 0.1절 재개 순서·요약표와 1.1절 체크, 단위 문서를 갱신하고 해당 파일만 `YYYYMMDD-NN DN 요약`으로 로컬 커밋한다. 단위별 완료 문장은 단위 문서에 쓰고 이 문서에는 누적하지 않는다(머리 상태 줄과 그 아래에도 단위 문단을 쌓지 않는다 — 1.080~1.229에 쌓인 96문단과1.230~1.274에 다시 쌓인0절 단위 bullet·0.1 H-1 완료 연쇄는2026-11-29 두 차례 정리에서 보관본으로 옮김. 여러 단위가 걸리는 항목은 `완료(범위)` 한 줄과 세부 `[ ]`만 두고 끝난 세부를 체크한다. 0.1은 재개 순서와 주제 표이며 단위마다 새 표 행을 만들지 않고 기존 주제 행의 단위 범위만 늘린다. 6절도 범위 행만 갱신하고 단위별 "진행" 글머리를 더하지 않는다. 0.1 재개 순서 1번에도 단위별 완료 문장을 잇지 않는다(1.031~1.076에 쌓인 것을 1.076 정리에서 보관본으로 옮김). 1.1 체크에도 단위별 `[x]` 항목을 새로 만들지 않고 기존 완료 묶음의 범위만 늘리며, 검사 기준선 줄에는 마지막 정기 뒤 단위의 집중 수만 둔다). push 금지. 새 코드·문서는 UTF-8, AGENTS 범위의 코드 주석은 설명·사용법부터 한국어로 적는다. 작업 트리 줄바꿈은 매번 `git ls-files --eol`로 실측한다(2026-12-03: 두 파일 모두 작업 트리 CRLF; 저장소 blob은 둘 다 LF·core.autocrlf=true).

<a id="regression-audit-0640"></a>

### 5.1 0.640 회귀 지연과 실패 점검

`NETSTORM_DATA` 미지정에서도 Assets 배포 자료·Core 기술 표 검사가 기본 데이터 경로를 찾도록 고쳤고, `CanonMayPlaceTests`(약 20분 → 0.64초)와 `FortObjectSaveTests`(약 14~16분 → 0.66초)의 기록 누적 방식을 바꿔 단언을 유지한 채 Release 전체 검사를 프로젝트별 합계 약 7분으로 줄였다. 원인·시간표·TRX 위치·cpppj 대응 코드 비교는 [0.732 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732)의 5.1절에 있다.

<a id="dotnet-done-index"></a><a id="dotnet-unit-records"></a><a id="dotnet-archive-log"></a>

## 6. 완료 기록과 보관

**2026-12-03 문서 정리(1.564 기준).** 정리 직전 전문을 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)에 원문 바이트·SHA-256과 함께 보존했다. 이 정리는 DN 제품 단위를 올리지 않는다. 2026-12-02 2차 정리 기록과 그 직후 사용자 결정은 1.564 보관본 6절에 있다.

- 뺀 것: 0.1 현재 위치(1.464)와 최근 완료 1.509~1.544 문단·지난 '다음 확인'·재개 검증 상세, H-1f3a의 1.477~1.564 단위별 누적 문장, H-1f1·H-1f2 `[x]` 상세, 요약표 `H-1f1c·H-1f2` 큰 셀(1.442~1.564 나열), 4절 1.482 부분 추가 문단과 2026-12-02 2차 집계·floor 12행 교정 경위, 6절 2026-12-02 2차 정리 기록과 정기 수치 나열.
- 새로 넣은 것: [0.7 DN-ARC0-1~3](#arc-spire-zero-footprint)(CP1444·WB E1611의 아크 스파이어0×0 Dude 중심 수정, DN 미반영)과 0.1 재개 순서의 첫 단위 권고, 0.1 재개 전 확인(새 체크아웃의 Git 제외 자료 부재, 공통 D10과 같은 사안), 요약표 H-1f3a 두 행.
- 바로잡은 것(②): 머리 cpppj 제품1443→1444, 4절 cpppj 현행1435→1444와 CP1438~1444 판정, 0.6 원인 후보(측정 전)→CP1440 계약 요약, 4절 집계(PORT_MAP2,485→2,553줄·fixture615→634·미등록111→115·port_inventory 대응838→862단위·base 미갱신449/166→470/171), 0.1 3번의 원본 해시 기록(1,817 보호 기준), 1.2·3.2·3.3의 재확인 날짜와 문장. `[ ]`→`[x]` 전환은 없다(1.440~1.564 단위 문서가 닫은 체크 항목이 없다).
- 나눈 것(③): H-1f3a를 a1~a5(객체 안내 Game 결선·실제 수송 호출자/메타 선행·자연 메타맵/카메라·Devastation 나머지/팝업/커서 효과·합동 복귀)로 나눴다. 정리 직후 사용자가 이 분할과 a1부터의 순서, DN-ARC0-1~2 첫 단위, CP1441~1443 대응 행 base의 DN-ARC0-2 동시 갱신을 결정했다(2026-12-03).

| 마지막 묶음 | 현재 판정 |
| --- | --- |
| 1.034~1.076 | WP·사용자 데이터·DI·SL과 R5 표시/도크 일부, 정기7,379통과·대표3경로 M1 0/34 유지 |
| 1.077~1.079·1.441 | 공통 도움말·메뉴 배경 숨김·생산 덱 틀 부착 완료, 집중9건. [1.441](docs/dotnet-canon-1441-20261202.md)은 Options/Help 표시 순서 교정·집중115건 통과. [1.079](docs/dotnet-canon-1079-20261126.md) |
| 1.080~1.564 | 주제별 완료 범위와 남은 일은 [0.1 요약표](#now). R4 2/8·R5 2/5는 그대로이며 이 범위의 새 `[x]`는 R5-4c3a·3b(1.080a/b)·WP-5(1.192)·1.2 음향 HWND(1.209)·MOD-1(WB E1470)·R5-4c4a/DN-GRID-1~2(1.230)·1.2 인트로·타이틀 영상(1.247~1.251)·H-1a~e(하위 포함10개, 1.275~1.284)·MOD-PLAN-CP(공통1430)·H-1f1과 하위 전체(1.285~1.432)·H-1f2와 하위(1.433~1.439)이고 1.440~1.564에는 새 `[x]`가 없다. 1.080~1.120 단위별 행은 [1.229 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229) 6절에 있다. |

정기 회귀는4단위마다 수행한다. 1.440~1.564는 차례마다 수행했고(1.512는 사용자 중단으로 1.513에서 분할 완료) 최근은 1.564의 9,203건 통과·음향 실장치2미실행이다. 수치 나열과 이전 누락/최초 실패·교정 기록은 [1.564 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)·[1.439 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439) 6절과 각 단위 문서에 있다. 다음 번호는 [5절 정기 기준](#regression-next)을 따른다.

- **이전 이관.** 전체 보관본은 [1.564](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-through-1564)(0.1 현재 위치와 최근 완료 1.509~1.544 문단·H-1f3a의 1.477~1.564 누적 문장·H-1f1/H-1f2 `[x]` 상세·요약표 `H-1f1c·H-1f2` 큰 셀·4절 옛 집계와 floor 12행 교정 경위·6절 2026-12-02 2차 정리 기록과 정기 수치) · H-1f3a 상세 보관 [1.464](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-h1f3a-1464)·[1.476](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261203-h1f3a-1476) · [1.439](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1439)(0절 1.415 별도 요청 문단·0.1 1.416~1.439 현재 위치 나열·완료된 재개 A·B와 CP1386 항목·DN-MP-01 상세·H-1f1/H-1f2 원문 `[x]`·요약표 1.416~1.432 나열 셀·옛 정기 수치·6절 1.415 정리 기록) · [1.415](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261202-through-1415)(0절 1.394 중지/재개 bullet·0.1 재개 절차 A·B와 진행 지시·H-1f1b21b/21c 단위 경과·원문 `[x]` 3개·요약표 `H-1f1b21` 큰 셀·6절 1.394 정리 기록·정기 수치 나열) · [1.394](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261201-through-1394)(0절 검사 기준선·0.1 현재 작업의 단위 서술·H-1f1b19~21 원문·요약표 큰 셀·4절 단위 나열·6절 1.310 정리 기록) · [1.310](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261130-through-1310)(H-1a~e·H-1f1b1~b18 단위별 `[x]`·3.1 MOD 옛 서술/1430 평면 목록·검토 근거 상세·6절 2차 정리 기록) · [1.274](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1274)(0절 검사 기준선 이력·1.250~1.255 단위 bullet·0.1 H-1 완료 연쇄와 재개 이력·요약표 큰 셀) · [1.229](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261129-through-1229)(머리·0.1의 1.080~1.229 단위/중지 문단 96개·검사 기준선 이력·6절 1.080~1.120 단위별 행) · [1.079](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261127-through-1079-checkpoint1080)(정리1381: 0.1 주제별 상세/선행 완료 나열·6절 완료 연혁) · [1.076](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261126-through-1076)(R4 체크의 WP·DI·SL·R5 조각 원문 `[x]`·1.031~1.076 단위 문장) · [1.030](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261125-through-1030)(0.1 요약표 1.004~1.030 단위별 행·R4-5 하위 행동 나열·RU와 전송·수신 완료 세부·R4-7 하위 체크·6절 0.969~0.998 나열) · [0.983](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0983)(1.1 전송·수신 단위별 `[x]` 25개·0.1 선행 완료 나열·검사 기준선 집중 수·6절 0.969~0.983 행) · [0.950](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261124-through-0950)(0.1 요약표 0.901~0.950 단위별 행 38개·RU-3 단위별 완료 나열·6절 0.901~0.909 행) · [0.900](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0900)(0.1 재개 인계 연쇄·6절 0.845~0.900 행·R4-2 완료 문장과 1.2 플레어·건설 문장) · [0.837](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261123-through-0837)(0.1 중지 인계·R4-6 완료 bullet 12개·6절 0.798~0.822 행) · [0.797](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0797)(재개 순서·주제별 표·R4-6 완료 bullet 29건) · [0.732](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732)(0.1 단위별 완료 문장 88건) · [0.635](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261119-through-0635)(R4 체크 단위별 문장 22건) · [0.613](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)(경과·중복 체크·이식량·AGENTS 이력·파일별 목록·명령 예시) · [0.545](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261115-through-0545)이다. 각 이관에서 옮긴 것·바로잡은 것의 목록은 바로 다음 보관본의 6절에 있고(0.983 이관 기록은 1.030 보관본, 1.030 이관 기록은 1.076 보관본, 1.076 이관 기록은 1.079 보관본, 정리1381 기록은 1.229 보관본, 1.229 정리 기록은 1.274 보관본, 1.274 정리 기록은 1.310 보관본, 1.310 정리 기록은 1.394 보관본, 1.394 정리 기록은 1.415 보관본, 1.415 정리 기록은 1.439 보관본, 1.439 정리 기록은 1.564 보관본의 6절), 그 이전은 보관 파일 머리의 날짜별 색인을 본다. 아래는 이전 문서에서 참조하는 앵커다. 같은 이름의 상세는 보관본에 있다.

<a id="018-단위-기록--r0-4-네-번째-묶음-사제-panic기도와-회복-허용-2026-10-28-hjow-athlon"></a><a id="dotnet-current-plan-20261022"></a><a id="legacy-dotnet-031"></a><a id="legacy-dotnet-032"></a><a id="legacy-dotnet-033"></a><a id="legacy-dotnet-038"></a><a id="legacy-dotnet-039"></a><a id="legacy-dotnet-040"></a><a id="legacy-dotnet-041"></a><a id="legacy-dotnet-042"></a><a id="legacy-dotnet-043"></a><a id="legacy-dotnet-044"></a><a id="legacy-dotnet-045"></a><a id="legacy-dotnet-046"></a><a id="legacy-dotnet-047"></a><a id="legacy-dotnet-048"></a><a id="legacy-dotnet-049"></a><a id="legacy-dotnet-050"></a><a id="legacy-dotnet-052"></a><a id="legacy-dotnet-053"></a><a id="legacy-dotnet-055"></a><a id="legacy-dotnet-056"></a><a id="legacy-dotnet-057"></a><a id="legacy-dotnet-058"></a><a id="legacy-dotnet-059"></a><a id="legacy-dotnet-064"></a><a id="legacy-dotnet-065"></a><a id="legacy-dotnet-066"></a><a id="legacy-dotnet-067"></a><a id="legacy-dotnet-068"></a><a id="legacy-dotnet-069"></a><a id="legacy-dotnet-070"></a><a id="legacy-dotnet-071"></a><a id="legacy-dotnet-072"></a><a id="legacy-dotnet-073"></a><a id="legacy-dotnet-074"></a><a id="legacy-dotnet-075"></a><a id="legacy-dotnet-077"></a><a id="legacy-dotnet-078"></a><a id="legacy-dotnet-079"></a><a id="legacy-dotnet-080"></a><a id="legacy-dotnet-082"></a><a id="legacy-dotnet-083"></a><a id="legacy-dotnet-084"></a><a id="legacy-dotnet-088"></a><a id="legacy-dotnet-092"></a><a id="legacy-dotnet-093"></a><a id="legacy-dotnet-094"></a><a id="legacy-dotnet-096"></a><a id="legacy-dotnet-097"></a><a id="legacy-dotnet-098"></a><a id="legacy-dotnet-099"></a><a id="legacy-dotnet-100"></a><a id="legacy-dotnet-101"></a><a id="legacy-dotnet-102"></a><a id="legacy-dotnet-103"></a><a id="legacy-dotnet-104"></a><a id="legacy-dotnet-105"></a><a id="legacy-dotnet-106"></a><a id="legacy-dotnet-107"></a><a id="legacy-dotnet-history"></a><a id="sid-session-plan"></a>
