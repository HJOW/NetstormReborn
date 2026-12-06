# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 각 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 정리 전 전문은 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)과 그 앞 날짜별 보관본에 보존했다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** 0.1 현재 값·다음 작업 → [7절 Electron 진행판](#elecpj) → 3.1 웹 잔여 확인 → 0.5 작업 절차. 진행 요약은 각 프로젝트의 실행·플레이 가능 여부와 원본과의 동일성을 구분한다.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-06 E1816)

**사용자 목표 재개 — E1816 실제 장기 공통 삭제 부모:** 현재 PostPop/삭제 최초 장치·삭제 전역 재연결과 같은 CommonDeletion/최초 비용·실제 Root/SP·약한 forward/전체 Storage pin을 연결했다. CPP205행·집중5/Node22 5·제품 관련22·웹100·Session9·대응표/경계17·양쪽 lint/빌드와 Electron1,621·웹 Node26/22 각7,185 전체가 통과했다. 다음은 같은 실제 장기 가상 삭제기 getter와 Form 통지/부모다. 전용 PostPop/자원·표면 부모·나머지 기본 자산/Regular·현재 World·private writer·Client3장치/Native Session·제품 최초 설치·두 Ready도 남는다. 다음 정기 전체는 Electron E1819·웹 Node26 E1820/Node22 E1824다. 원본/CD/다른 채팅 변경 보존·push 금지·공격/포획·희생·승리 제한을 유지한다. [E1816](docs/elecpj-common-deletion-1816-20261206.md)

**2026-12-06 사용자 요청에 따른 목표 일시 중지:** 현재 작업 E1816의 구현·검증·문서 반영·커밋까지 마감하고 새 제품 단위를 시작하지 않는다. 재개 첫 단위는 E1817 장기 VirtualDestroy getter다. Git 제외 `elecpj/out/e1817-*`에만 다음 소스/관측 초안을 준비했다. 실제 제품 소스와 tests/fixture에는 반영하지 않았다. 초안 CPP20행·독립 JS 미리보기1개 일치는 참고 자료이며 정식 완료/회귀 수에 합산하지 않는다. 재개 시 현재 제품 SHA/CPP 라이브러리·Git 상태를 다시 확인하고 새 collector/fixture·집중/관련·Node22/lint/양쪽 빌드/번들 신선도를 마친 뒤 별도 커밋한다. 초안 보존이 없어도 공개 `cpppj/src/client/RawSurfaceLifetime.cpp::VirtualDestroy`에서 다시 진행할 수 있다.

**2026-12-05~06 사용자 목표 재개(E1760~E1772):** 남은 작업을 단위별 구현·검증·문서·커밋으로 진행해 LAN 대기실 진입(E1760~E1762)과 일반 전투 시작 앞단(E1763~E1772)을 이었다. 묶음별 완료/남음은 아래 ‘현재 LAN 경계’, 하위 체크는 7.4절 EL-9, 단위별 검증 수는 각 단위 문서와 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772) 0.1절에 있다.

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 클릭 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로 진입과 스커미시가 동작한다. 생산·건설·주문·게임 메뉴·승패 흐름·진행 저장을 연결했다. | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 개발 실행과 Windows x64 ZIP에서 메뉴·미션·파일 저장·정상 종료, 해상도/전체화면이 동작한다. Edit·Test Battle 왕복·시나리오 편집, 내장 로컬 서버와 메인 Multiplayer의 LAN 대기실 입장/취소를 연결했다(제품 메뉴 Start/Ready·Cancel/재시작은 실제 OS Node 장면 확인, 두 앱 Start는 미확인). | 게임 코어는 웹 판정을 공유한다. 파일·패킷·저장/메뉴 장치는 CPP 관측과 대조했다. LAN은 일반 전투 시작 앞단(E1763~E1774)과 FortDescend/전체 저장·직접 Join API(E1775~E1776)를 모듈 단위로 대조했고, 일반 제품 Start/Ready·Cancel 복귀는 E1787까지 연결했다. Native Join/ViewMeta 입력·실제 상대 전송/두 창 Start·메타/재접속, Electron 창의 CPP L2 직접 픽셀 대조와 자연 완주는 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련 기록 보완](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **현재 LAN 경계(7.4절 EL-9):** 모듈 port·CPP/Node 대조와 제품 GUI 완료(E1762)를 구분한다. [두 앱 입장](docs/elecpj-multiplayer-menu-1762-20261205.md) · [참가자 섬](docs/elecpj-general-battle-island-1772-20261206.md)
  - 완료: EL-9a 서버·EL-9b 전송/수명, 검색·로그인·CS·Native 전체 저장·Fort/서버 선택·State6/Connect0·대기실 백엔드(E1723~E1759), LAN 선택/주소 복귀·대기실 화면/owner·한 번 next7/Zone 예약·메인 Multiplayer와 개발/배포 두 앱 입장/취소(E1760~E1762). 일반 전투 시작 앞단은 완료 규칙·상태 시작 수신/소유 복제(E1763~E1764), State7 캡처/Native 저장·World/owner(E1765~E1766), Login 후반 몸체·공통 Begin/비동기 State7·실제 TCP 완료(E1767~E1768), 자기/원격 Fort 수신·참가자 섬(E1769~E1772), 일반 중앙섬/거주 구역·군도/Graph와 실제72h(E1773), 고정 Surrounded 지역 Template/전체 배치·반납(E1774)을 CPP 사례로 대조했다. E1772는 공유 `RawSurfaceWorld`의 생산 변경 카운터 참조 누락도 고쳤다(웹 전체 회귀 통과).
  - 남음: FortDescend 실제 입력/제품 접속 caller(c4a·c4b1 API는 E1775~E1776 완료)·LAN 전송·MOD 전투·두 앱 Start(다음 작업 1; 제품 Poll의 State7 World 소비는 E1787 완료), 메타 수신 중 인계(c1b)·메타 장면(EL-9d)·저장/재접속(EL-9e2~3)·실제 검색 두 앱 마감(c3a2/c3a3)·실물/교차 검증(EL-9g).

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | 제품1448 `36f16c42a`; 최신 ZIP1431은 제품1428이라 이후 수정 미포함. 웹 고정 기준선은 제품1313 `225553df`다. CP1447 변경3행은 E1731, CP1448 영역 reader/Session2행은 E1774에서 판정 완료(3.6절). |
| 웹 대응표 | 1,160행, 대상1,007단위(port275·session732), partial/todo0. 제외153행은 Electron 범위로 추적한다. |
| Electron 대응표 | 226행: port114·adapt25·partial14·todo60·skip12·-1. root57은 port45·adapt12로 완료. 단계 상위 체크는5/14다. |
| 번들·자료 | 웹5,965,713바이트(E1816, Git 추적); Electron6,894,678바이트(E1816, Git 제외). 공개 자산510파일, 웹 fixture manifest1,340항목. |
| 공유 경계 | 57파일·직접 throw29곳/15파일. 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| Electron 전체 E1816 | 1,621/1,621, 414.0511184초 | E1819 |
| 웹 Node26 E1816, v26.13.0 | 7,185/7,185, 479.4560872초 | E1820 |
| 웹 Node22 E1816, v22.23.5 | 7,185/7,185, 591.3970107초 | E1824 |
| 고정 시각 Chromium E1786 | 4/4(1.9분), 세 화면비0픽셀·90/130프레임 덤프 허용 밖 차이0 | 공유 화면/프레임 변경 때 |

위 최신 전체 검사는 실패·취소·미실행·todo0이다. 실패 뒤 재시험(E1762 Electron 첫 전체 등)은 정기 완료로 합산하지 않았다. 그 상세는 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772) 0.1절, 예전 전체 e2e 부하 관측·옵트인 결과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 0.1에 있다. 최신 집중 검사와 범위를 혼동하지 않는다.

<a id="next"></a>

#### 다음 작업

1. **재개 순서 — EL-9e1 실제 가상 삭제기·Form 통지(E1817부터).** 일반 제품 Start/Ready·Cancel 복귀/재시작 c2d(E1787)와 실제 두 Client의 비동기 접속 재시도 c3a(E1788)를 연결했다. 두 Ready·실제 두 창 Start/전투·메타 Source·복구는 남는다.
   1. `EL-9e1c3b3b2b` Native 장기 mutable 송신 — E1796의26F/현재 Session/대여/CPP216행은 b2a 완료다. 실제 TCP7Ah가4BYTE인 원인은 storage의 읽기전용 fallback이 Native mutable observer를 통과하지 않는 것이다. 최초 BindTransmissionDevices·같은2048BYTE/ProcessForm 방송 API는 E1797 완료다. 장기 ProcessForm 머리/선언DWORD owner는 E1798 완료다. 공개 SerializeProcessForm14파생은 E1799 완료다. 기본 전송 표 보관/첫 Host 인계는 E1800 완료다. Lifecycle/Factory 기본 owner/Host 소비는 E1801 완료다. Storage Clear/Reclaim 전체 owner pin은 E1802 완료다. Native Form 분배는 E1803 완료다. 공통 삭제 selectedRaw는 E1804 완료다. 선택 장치 결합/조회·BaseDestroy getter는 E1805 완료다. Content/Form의 선행인 보상 장치/상태는 E1806 완료다. 최초 실제 비용의 Reward 실행기는 E1807 완료다. 현재 Form 최초 장치/전역·네 약한 등록은 E1808 완료다. Native Form 본체는 E1809 완료다. 공통 자산 Pre의 현재 선택/owner는 E1810, 현재 공유 전역/최초 비용·Graph TYPE/대체 범위는 E1811, Native signed 목록은 E1812 완료다. 실제 장기 Graph/이웃의 기본 연결은 E1813 완료다. 현재 serialization owner의 공개 결합/참조는 E1814 완료다. checking 재결합은 E1815, 실제 CommonDeletion/현재 최초 장치·전역 재연결/약한 파생 pin은 E1816 완료다. 다음은 장기 가상 삭제기·전용 PostPop/기본 자산/장기 Form 부모/Regular·현재 World 장기 부모와 private writer 최초 결선·Client 장기3장치다. 기존 `usesNativeTransmissionDevices`의 미연결 Session 경로/소환 spawns/주문 정기·방송 분기를 원문에 맞춰 연결한 뒤 실제 제품 초기화/NativeGameplay guard를 활성화한다. 전체 지연 TCP Login/이전 World·두 Ready는 그 뒤 재시도한다. 임의 flag/길이 보정이나 지연 검사 우회로 대체하지 않는다.
   2. `EL-9e1c2c4b2` 제품 입력 — JoinTestBattle의 Native 현재7/실제 Source와 ViewMeta/next19를 연결한다. Native 준비/전체 저장·직접 Join API(c4a/b1)는 E1775~E1776 완료, 일반 제품 부모 c2d는 E1787 완료다. 현재 TCP 수신의 선행인 c3를 먼저 닫고 c4b2/c1b를 진행하며 ViewMeta 장면은9d와 함께 닫는다.
   3. `EL-9e1d` MOD 전투(EL-9f2c) → `EL-9e1e` 개발/배포 두 앱 Start(c4a·c4b3b 제품 시작 기준을 함께 닫음). 저장 관찰/guard·복구 거래는 e2c/3에 남는다.
2. **이후 LAN:** EL-9d 메타19/28~33·투영/표시, EL-9e2~3 저장/재접속을 진행한다. 검색34/35 재송신·만료의 실제 두 앱 검증(c3a2/c3a3)도 닫는다. EL-9f 행별 판정·EL-9g 실물 검증은 각 소비자와 함께 진행한다.
3. **후속:** EL-5a1b 종료 지연 감사, EL-8 남은 편집 확인·Yes 복귀/LAN 기록 정리 → EL-6 → EL-7 → EL-10 → EL-11c/d → EL-13. 보안 EL-12는 단계마다 확인한다.
4. **대기:** M4 남은 자연 완주·한국어/신규3개 언어 사람 검수, M5 물리 모니터·와이드 육안/청취, DN MOD-2~4 결과 대조, 원본 알려진 버그14건의 재현 자료. 새 근거 없이 완료 처리하지 않는다.

**재개 시 유지할 조건**

- 실제 공격·사제 포획/희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로 진행할 수 있다. 그 외 스테이지의 해당 검사는 사용자 직접 플레이로 남긴다. 단순 진입·일정 시간 대기·생산·건설 검사는 진행한다.
- Git 상태·현재 테스트/커밋 번호·자료 경로를 다시 확인한다. 원본/CD·기존 fixture·다른 채팅 DN 변경은 보존하고 push하지 않는다. `extracted/`·`webpj/extracted/`의 조사 자료·오라클은 Git 제외로 유지한다. 디스크 부족과 자료 복원은 E1663~E1664에서 해결됐으며 과거 여유 공간을 현재 값으로 사용하지 않는다.
- 실제 OS 완료·소유권·종료를 확인하고 임의 성공값/flag로 대체하지 않는다. 다른 채팅의 TCP 점유 충돌은 OS 오류/점유 상태를 기록한 뒤 새 임시 포트로 재시험하며 그 채팅 프로세스는 종료하지 않는다.
- 전체 회귀와 실제 창 검사는 순차 실행한다. 집중/연관·lint는 변경 단위마다, 정기 전체는 Electron3단위·웹 Node26 4단위/Node22 8단위 주기(0.5절)다. 중단/실패 검사를 정기 통과로 합산하지 않는다.
- `thewarbegins.fort`는 캠페인1-1이고 `tutorial1`의 Fort는 `BridgeTheGap`이다. [식별 근거](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

전체 단계 요약은2절, Electron 완료 묶음은7.4절, 단위별 근거와 재개/중지·회귀 차수 이력은 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)(E1760~E1772)과 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759)(그 이전)의 0.1·7.4절에 있다. 이전 보관본은 같은 문서의 날짜별 앵커에서 이어진다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-06 정리 재검사에서도 고정 기준선 `225553df` 대상의 partial/todo는 **0단위 / 0줄**이다. 기준선 이후 CPP 변경은3.6절에서 따로 판정하며 현재 판정 필요0행이다. 튜토리얼 조건 안내·출력 프레임·모딩은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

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

고정 기준선 `225553df`의 대상1,007단위는 **port 이상1,007(100%; port275·session732), partial/todo0**이다(2026-12-06 재집계). 제외153단위(멀티73·Edit42·호스트37·구판1)를 합쳐 대응표는1,160행이다. 제외153단위와 cpppj root57단위·LAN 분할16단위(`UberReconnect.inc`·`ClientCampaignTransport.cpp`·`NativeLoginPacketReceivers.cpp`·`NativeGameplayPacketReceivers.cpp`·`RawSurfaceStorage.cpp`·`RawProcessHostStorage.cpp`·`SquidFormDispatch.cpp`·`RawSquidDestroy.cpp`·`RawSurfaceReward.cpp`·`RawSurfaceDepend.cpp`·`RawSurfaceGump.cpp`·`RawSurfaceContent.cpp`·`GumpFormHost.cpp`·`DependFormHost.cpp`·`ContentFormLifetime.cpp`·`SquidDestroyLifecycle.cpp`)는 Electron 대응표226행으로 추적한다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이고 오라클 일치의 의미는 아니다(`oracle`0). [판정 근거](docs/webpj-port-map-session-20261123.md)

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
2. `webpj/www`에 모듈을 새로 추가/분리했으면 Electron 작업 중에도 웹 대응표의 모듈 완전성을 집중 검사한다(E1792의 E1789 동맹 모듈 누락 교정). webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다.
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다.
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). 최신 결과와 다음 정기 차수는 0.1절 표에서만 갱신한다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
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
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1과 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 캠페인3-2~3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 후속 검증에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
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
| E1340~E1505 | Tutorial5·6 허용 구간·캠페인16개 L3, WebMCP·튜토리얼 조건 안내·자동 허용 승리·스커미시/Outpost·모딩·6개 언어·출력 프레임·사제 훈련 완료 기록. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) |
| E1506~E1602 | Electron EL-0~4·EL-5 기본 기능·Windows 패키징/아이콘, Edit 진입·저장·CPP 양방향 열기·편집 입력. [계획](docs/elecpj-plan-20261201.md) · [교차 열기](docs/elecpj-fort-cpp-cross-20261202.md) |
| E1603~E1721 | 타이틀 RGB·아크 스파이어 예외, Edit 로딩/섬/지형·Test Battle·시나리오·특별 복귀, EL-9a 서버·EL-9b 전송/수명, 종료 진단·검색/내부 서버/36·38 접속. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) |
| E1722~E1741 | 검색34/35 장치·OS 공통 서버 존재·비동기 프레임/수신·로그인20~27·CS/이미지·FortDescend 선행·LAN 옵션. [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md) · [옵션](docs/elecpj-multiplayer-options-1741-20261205.md) |
| E1742~E1757 | NoWorld 전체 Native 저장·현재 이름·Fort/서버 선택·State6·Connect0 예약. [전체 저장](docs/elecpj-native-fort-snapshot-1754-20261205.md) · [선택/State6](docs/elecpj-multiplayer-fort-state-1756-20261205.md) · [Connect0](docs/elecpj-multiplayer-connect-1757-20261205.md) |
| E1758~E1762 | 대기실 제어 wire·불변 광고 경로·실제 TCP/MOD 합의 백엔드, 같은 일반 Fort의 LAN 선택/주소 복귀, 실제 대기실 화면/owner·한 번 next7/Zone 예약, 메인 Multiplayer와 개발/배포 두 앱 입장/취소. [실제 TCP](docs/elecpj-lan-battle-lobby-1759-20261205.md) · [선택/주소](docs/elecpj-lan-choice-1760-20261205.md) · [두 앱 입장](docs/elecpj-multiplayer-menu-1762-20261205.md) |
| E1763~E1772 | 일반 전투 시작 앞단: 완료 규칙·상태 시작 수신/소유 복제, 일반 LAN State7 캡처/저장·World/owner, Login 후반/공통 Begin·비동기 State7, 자기/원격 Fort 수신, 참가자 섬. 중앙섬·제품 Start caller·전투 World 소비는 남음. [완료 규칙](docs/elecpj-ordinary-battle-start-1763-20261205.md) · [공통 Begin](docs/elecpj-general-battle-login-front-1768-20261205.md) · [참가자 섬](docs/elecpj-general-battle-island-1772-20261206.md) |
| E1773 | 일반 중앙섬·거주 구역/군도/Graph와 실제72h metadata. CPP 전체 월드24사례 일치. Surrounded·제품 Start caller는 남음. [근거](docs/elecpj-general-battle-central-island-1773-20261206.md) |
| E1774 | Surrounded의 고정 지역 Template 읽기·전체20영역/지형/객체·반납과 실제72h. CPP1448 reader 관문 교정, 전체16사례/집중20·Electron 정기1,390·고정 시각4 통과. [근거](docs/elecpj-general-battle-surrounded-central-1774-20261206.md) |
| E1775 | 같은 Native Client의 FortDescend 준비→전체 snapshot/실제 파일 API. CPP15사례/17호출·실제 facade와 관련35 통과. 실제 입력/제품 caller는 남음. [근거](docs/elecpj-native-fort-descend-snapshot-1775-20261206.md) |
| E1776 | Native Join 직접1bh·선행 전체 저장 입력 API. CPP25사례 전체720BYTE·현재 전역·실제 기록 파일과 실제 App 부분 실패, 관련98 통과. Guide/Gump/State7·ViewMeta 제품 인계는 남음. [근거](docs/elecpj-native-join-test-battle-1776-20261206.md) |
| E1777 | 실제 General Front 타이머의 Core/Template·metadata/Player·스펠/동맹 완료 콜백. CPP24사례/26호출·관련121·Electron1,398 통과. 제품 State7/HUD는 남음. [근거](docs/elecpj-general-battle-completion-1777-20261206.md) |
| E1778 | 공개 Session의 전송 대여/일반 모듈 준비·Front 공장·World Promise/반납. CPP18사례와 실제 World/편집 World26·관련103·웹95/63/130 통과. 제품 State7/HUD는 c2d2b에 남음. [근거](docs/elecpj-general-battle-session-prepare-1778-20261206.md) |
| E1779 | State8 실제 TCP Promise·반납/상태 물리 검사와 비동기 State7/즉시8 부모. x8633행 포함 집중43·실제 TCP3포함 관련44·웹89·메타118·번들1 통과. 제품 조립/HUD는 c2d2b2에 남음. [근거](docs/elecpj-general-battle-state8-1779-20261206.md) |
| E1780 | 재접속 원문 writer·실제 Session/SP 진단과 General Front 타이머. CPP32사례 전체976BYTE/부분 파일·현재 전역/예외 일치, 집중36·관련84·웹80·양쪽 lint/빌드 통과. 실제 File/제품 연결은 e2b/c에 남음. [근거](docs/elecpj-general-battle-reconnect-write-1780-20261206.md) |
| E1781 | 고정 사용자 File writer·제한 main/preload·같은 Session/General Front 실제976BYTE와 Native 읽기/삭제·부분 쓰기/오류/EOF·권한/토큰. 집중53·관련43·웹10·lint 통과, 제품 조립과 선택 관찰/복구는 남음. [근거](docs/elecpj-saved-state-file-write-1781-20261206.md) |
| E1782 | 실제 Client/전체 World·현재 시계/기록/실행·Source/coordinator 공장. 실제 TCP·Editor 노드/반납 집중4 포함 관련30·웹/대응표32·lint 통과. 제품 조립/HUD는 b2b에 남음. [근거](docs/elecpj-client-campaign-transport-1782-20261206.md) |
| E1783 | 제품 일반 World/파일/서비스·전송 공장/OS와 State7~8 준비 API. 실제 대기실/포트 실패·커서 반납 집중3 포함 관련32·Client/편집41·웹27·lint/빌드 통과. 일반 대기/중단·HUD와 메뉴 자동 소비는 b2b2에 남음. [근거](docs/elecpj-netstorm-general-battle-start-1783-20261206.md) |
| E1784 | 일반 준비 API의 실제 HTML 창/로그인·타이머 서비스. 같은 serial/모달/본문/돌 버튼·입력 큐·한국어 픽셀·부분 실패/반납 집중8·관련 Electron31·웹85·양쪽 lint/빌드 통과. 중단 소비·완료/메뉴는 b2b2b에 남음. [근거](docs/elecpj-client-login-window-1784-20261206.md) |
| E1785 | 실제 TCP Login9/10/13/14·Ready 공개와 공유 프레임/정상 Native 저장·종료.2bh/Notify writer·같은 Form 호스트·Client 수명 연결. 집중5 포함 관련 Electron91·Node22 집중5·웹32·프레임/정리·메타27·양쪽 lint/빌드·고정 시각4 통과. 대기 입력/화면·메뉴는 b2b2b2에 남음. [근거](docs/elecpj-general-battle-ready-1785-20261206.md) |
| E1786 | 실제 HTML의 Canvas/Native 수집·CRT 정렬/픽셀·모달과 돌 버튼 raw 큐/Gump·Idle/세 화면비. 같은 Move로 재배치. 집중2 포함 관련 Electron98·Node22 집중12·웹52·lint/빌드·정기 Electron1,484·고정 시각4·신선도1 통과. 일반 명령 소비/복귀·메뉴는 b2b2b2b에 남음. [근거](docs/elecpj-login-window-presenter-1786-20261206.md) |
| E1787 | 일반 Cancel3/타이머 Abort·저장 삭제/State6 복귀·방/포트 반납과 메뉴 Host/Start 자동 Poll·Promise. 같은 포트 두 번째 Start/Ready·정상 종료 포함 제품10·관련 Electron76·Node22 집중15·웹20·lint 통과. 상위 c2d 완료, 실제 상대/두 창 Start는 c3/e다. [근거](docs/elecpj-general-battle-menu-start-1787-20261206.md) |
| E1788 | 두 Client 메뉴 Start의 실제 listener 선행 실패/State9→즉시8 재접속을 비동기 Poll에 연결. 실제 TCP9/로그인10·중첩/반납 guard 집중1·관련 Electron55·웹58·Node22 집중1·lint/빌드 통과. Native 로그인 지연 F와 전체 두 Ready는 c3b/c3c다. [근거](docs/elecpj-lan-login-retry-1788-20261206.md) |
| E1789 | Native 로그인14F/15행·27h observer·현재 Session/Runtime pin API와 동맹 공통 본문. CPP45행·새 집중6/실제 Runtime1·관련 Electron35·웹71·Node22 집중7·lint/빌드 통과. 제품 기본표/Front 대여는67h를 선행한 c3b2~3에 남음. [근거](docs/elecpj-native-login-receivers-1789-20261206.md) |
| E1790 | Native CPP 관측 코드의 컴파일 CRLF BYTE/소스 SHA를 Git 인덱스에도 보존. 실제 재수집45행·13,415BYTE 동일, Native 집중6 통과. 게임/fixture/번들은 그대로이며 정기 차수 E1792 유지. [근거](docs/elecpj-native-login-source-bytes-1790-20261206.md) |
| E1791 | 메타67h 현재 CS 하위·음향 뒤 필드 재조회/겹친 복사·NSInfo. CPP39사례 전체3,174,472BYTE·관련 Electron53·Node22 집중40·웹9·양쪽 lint 통과. 제품 공통67h는 b2b/3에 남음. [근거](docs/elecpj-native-meta-battle-options-1791-20261206.md) |
| E1792 | 장기 Client67h의87BYTE/CS·범위/비용/환불·현재 UI와 observer 보존. CPP32·관련93·Node22 집중34·웹34·lint/빌드, 정기 Electron1,570·웹 Node26/22 각7,178 통과. 첫 웹 전체 대응표2실패는 동맹 모듈 대응을 보완해 재시험. 추가 HUD 예외 반납은 c3b2c에 남음. [근거](docs/elecpj-client-meta-battle-options-1792-20261206.md) |
| E1793 | HUD 재생성의 세 생성 예외 뒤 실제 부분 루트/빈 등록·별칭 반납과 첫 예외 보존. 수정 전3실패→웹26·Node22 집중26·관련 Electron47·lint/빌드·신선도1 통과. c3b2 마감, 제품 기본표/Front는 c3b3에 남음. [근거](docs/elecpj-hud-recreate-failure-1793-20261206.md) |
| E1794 | 실제 공장 Native14F/67h 기본표와 Front의 같은 F 대여,2/69·32/64 보존. 수동 설치 없는 제품15F/metadata/현재 Runtime·관련66·웹83·Node22 제품2·대응표7·lint/빌드·신선도1 통과. 실제 TCP 지연 배송은 b3b, 두 Ready는 c3c에 남음. [근거](docs/elecpj-native-login-product-binding-1794-20261206.md) |
| E1795 | 실제 TCP27h의 원격 Fort 확장자/옛C:\NS 기본 경로를 보호 사용자 workspace에 연결. 현재 Runtime pin·원격2 manager/파일 경계, 관련46·Node22 집중2·lint/빌드·정기 Electron1,572 통과. 다음7Ah 고정 F가 미이식이라 두 Ready는 미완료, Native Gameplay26F 선행을 b3b2에 추적. [근거](docs/elecpj-tcp-remote-fort-prefix-1795-20261206.md) |
| E1796 | Native Gameplay26F/현재 Session·동일 F 대여·CPP216행, 실제 제품26F pin/새 Fort Session과 정상 카메라 목표를 대조했다. 관련29·웹66·Node22 집중5·대응표13·양쪽 lint/빌드 통과. 정기 웹 Node26 7,181/7,181 통과. Native 장기 mutable 송신/guard·두 Ready는 b3b2b에 남음. [근거](docs/elecpj-native-gameplay-receivers-1796-20261206.md) |
| E1797 | 최초 장기 송신 장치/실제 Native 선택·같은2048BYTE mutable 경로와 ProcessForm 방송 API를 이식. CPP27행 전체 버퍼/호출/첫 예외·관련26·웹49·Node22 집중3 통과. 실제 Client 최초 결합·ProcessForm writer/Session Native 분기·두 Ready는 남음. [근거](docs/elecpj-native-squid-transmission-1797-20261206.md) |
| E1798 | Native ProcessForm의 현재 두BYTE/타이머 선언DWORD0·Path 머리를 장기 owner에 복원. CPP14행의 reset/실제 Storage 준비·일반 대여·반납·독립 owner/폭과 관련24·웹33·Node22 집중2·대응표13·양쪽 lint/빌드·신선도1·정기 Electron1,582 통과. 실제 파생 writer/제품 활성화·두 Ready는 남음. [근거](docs/elecpj-native-process-headers-1798-20261206.md) |
| E1799 | 공개 SerializeProcessForm 실제14파생의 현재 헤더/force DWORD·전체 버퍼/필드/로그/첫 실패를 CPP1152행과 대조. 관련22·웹51·Node22 집중2·대응표13·양쪽 lint/빌드·신선도1 통과. private 기본 writer는 실제 Host 기본 장치로 도달해야 하므로 다음 단위에 남음. [근거](docs/elecpj-native-process-write-1799-20261206.md) |
| E1800 | 장기 Host 기본 전송의 최초 값 보관·첫 Host 인계·실패 재시도/값 복사·실제 지연 Kernel/시각을 CPP11행과 대조. 관련18·웹37·Node22 집중1 통과. Lifecycle/Factory와 Storage private 기본 writer·제품 활성화는 남음. [근거](docs/elecpj-host-transmission-defaults-1800-20261206.md) |
| E1801 | Host Lifecycle/Factory 기본 owner·NoWorld/현재/반납·같은 Pool·전체 DWORD 선택·Native Kill98/99 진단 복귀를 CPP95행과 관련23·웹83·Node22 집중2로 대조. Storage Clear/Reclaim owner pin·private 기본 writer 최초 결선/제품 활성화는 남음. [근거](docs/elecpj-host-owner-defaults-1801-20261206.md) |
| E1802 | Clear/Reclaim 전체 owner pin을 CPP15행의 실제 shared_ptr 보유 수·첫 예외·반납 재진입/재대여로 교정. 관련24·웹83·Runtime pin6·Node22 집중1 통과, 장기 Host 저장소 행 port. Native Storage 최초 결선/제품 활성화는 남음. [근거](docs/elecpj-process-storage-pin-1802-20261206.md) |
| E1803 | Native Form 분배의 현재 VT/typed TYPE·최초 루트, 함수 값 보관/현재 전체 선택 DWORD를 CPP266행·웹90·Node22 집중3으로 대조. 공통 삭제기의 raw 소비와 Storage 제품 최초 결선은 남음. [근거](docs/elecpj-native-form-dispatch-1803-20261206.md) |
| E1804 | 공통 삭제 typed/PATCH의 현재 raw DWORD 우선·전송 뒤 재조회/첫 예외·전체 실제 슬롯/Pool 반납을 CPP600행·제품22·웹89·Node22 집중1로 대조. 장기 선택/기본 부모·제품 결선은 남음. [근거](docs/elecpj-destroy-selection-1804-20261206.md) |
| E1805 | 장기 선택/해제 최초 값 보관·현재 전체 DWORD와 지연 BaseDestroy/진단 최초 시점을 CPP17행·제품26·웹91·Node22 집중1로 대조. 실제 clear/기본 부모·World 소비·제품 활성화는 남음. [근거](docs/elecpj-process-devices-1805-20261206.md) |
| E1806 | Native HP/SP 최초 장치와 같은 보상 상태의 현재 모드/editor/GameAux/checking·자원 쓰기·대여 반납을 CPP14행·제품27·웹79·Node22 집중1로 대조. SP/난수/외부 효과 소비0. 실제 최초 비용 Reward·Form/제품 결선은 남음. [근거](docs/elecpj-reward-devices-1806-20261206.md) |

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

cpppj는 제품1448·최신 ZIP1431(제품1428)이고 웹 기준선은 제품1313 `225553df`다. 전역 기준선/오라클은 유지하며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **CP1448 영역 읽기 관문(E1774):** Surrounded가 영역 표만 읽으면서 전체 Fort child를 요구하던 오류를 독립 reader로 교정했다. 웹 공유 reader도 같은 몸체를 사용하며 전체 생성자 검사는 유지한다. `RawFortWorldLoad.cpp`·`RawCampaignSession.cpp`2행 base를 `36f16c42a`로 올렸다(웹②/EL②). [CPP 근거](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md)
- CP1446~1447의 UDP 첫 bind 공유·strict compact 지연·메타 삭제 교정이 끝났다. E1731에서 웹/Electron 영향 판정을 마쳤으며 실제 교차 접속은 수정된 R.exe/Netstorm.exe로 EL-9g2에서 확인한다. [CPP 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4 ‘한국어 전체 확인’, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-a~c(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] 도움말·안내 마나 아이콘(E1336) 육안 대조 — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다.
- [ ] 시작 화면 안정화(E1300·E1308)의 배포본 처음 방문 — 완료 기준: 배포 주소 첫 방문의 확인 기록이 있다.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴 문구는 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 공통 글꼴 줄이 ‘webpj, elecpj는 woff2 파일이 없는 글꼴은 Google Fonts CDN’에서 ‘webpj는 Google Fonts CDN을 대신 이용, elecpj는 fonts의 웹폰트’로 바뀌었다. 현재 webpj는 갈무리11 woff2(일반·굵은)를 공개 데이터 `www/data/fonts`에서 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 2026-12-02 사용자 결정으로 이 현행(갈무리11 woff2 직접 제공·일본어 CDN)을 유지하며 변경 단위를 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9f, Edit은 EL-8)의 단위 문서에 적는다.
- **현재 재검사(2026-12-06 정리):** CP1448의 영역 reader/Session 변경2행은 E1774에서 판정·반영했다. 웹1,160행/오류0·port275/session732·partial/todo0. base 이후 변경4행은 모두 제외 분류의① 자동 기록이며 새 판정 필요0행, 대응표 밖48파일이다. Electron213행도 원천과 일치한다. Electron 도구는 base 신선도를 검사하지 않으므로 새로운 CPP 변경은 별도 감사한다.
- **CP1447 판정 완료(E1731):** `ClientCampaignTransport` 웹①·EL②(기존 strict compact 보정), `RawCampaignLifetimeBindings` 웹①·EL②(기존 E1215 같은 VT50c9f0 공통 삭제), `RawCampaignSession` 웹②·EL②(공유 상세 진단). 세 행 base를 `798369eb4`로 올렸다. 실제 메타 장면·교차 접속/종료는 EL-9d/g에 남긴다. [행별 근거](docs/webpj-cpp1447-audit-1731-20261205.md)
- **대응표 밖48파일:** 모드 단독/관리10·LAN14·진단8·기존 판정14·메뉴 RGB2파일이다. LAN14파일(7쌍)은 `ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`이며 EL-9f2에서 완료/미완료를 구분한다. 다음 재기준선 전까지 기존 완료율 분모에 섞지 않는다.
- E1511의20행/제외13행, 메뉴/로딩/언어/출력 등의 지난 판정과 E1721 시점 대표 cpp/헤더 base 표기 차이는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.6절과 [기존 근거](docs/webpj-cpp-delta-20261201.md)에 보존했다.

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

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 211행:** mp74·edit42·host37·legacy1(이식 안 함)·root57(cpppj 로컬 서버). 원천은 webpj 제외 행, webpj에서는 port지만 LAN 분기가 남은 분할 단위(`elecpj/tools/port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, 출처 태그 `[web-split]`; 2026-12-04 사용자 결정으로 `UberReconnect.inc` 추가), cpppj root다. 2026-12-06 정리 재검사(E1772 뒤) 집계 port103·adapt25·partial5·todo65·skip12·-1이다(root57은 port45·adapt12, mp는 port21·adapt3·partial3·todo47, edit는 port36·adapt3·partial2·todo1, host는 adapt7·skip12·todo18). 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다.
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
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(서버·Client 전송/수명, 검색/로그인·CS·Native 저장·Fort/서버 선택·대기실 백엔드(~E1759), LAN 선택·대기실 화면·메인 메뉴/두 앱 입장·취소(E1760~E1762), 일반 전투 시작 앞단의 완료 규칙~참가자 섬(E1763~E1772) 완료; 일반/Surrounded 중앙섬/72h E1773~E1774 완료; FortDescend·제품 Start caller·LAN 전송·메타/재접속·실제 검색 두 앱 마감·교차 검증 남음) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 미착수 |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525 완료, b3 ARM64 실제 실행·c·d 남음) |
| EL-12 | 보안·CSP·외부 접속 문서 | 일부(EL-0 보안 기본값, E1703 LAN 이름 조회 접속 기록) |
| EL-13 | 문서·사용법 | 일부(README·계획) |

### 7.4 단계별 체크

끝난 세부 체크의 연결·검증 전문은 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)과 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 7.4절에 있다. 아래에는 완료 묶음·대표 근거와 남은 체크/완료 기준을 유지한다. 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후 현재57)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5 해상도·전체화면·종료.** 완료 기준: 아래 셋 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트, [근거](docs/elecpj-quit-20261201.md)) · EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6a3, [근거](docs/elecpj-resolution-20261201.md)).
  - [ ] **EL-5a1 창 반납 뒤 간헐 종료 지연.** E1715 첫 개발/E1717 첫 배포의30초 초과 원인은 미확정이다(E1718~E1721 실제 창에서는 재발 없음). 기한 연장·강제 종료를 성공으로 세지 않으며 다른 채팅 프로세스를 종료하지 않는다. [근거](docs/elecpj-quit-isolation-1718-20261204.md).
    - 세부 완료: EL-5a1a 진단 도구/비교 기준선(E1718) — 자기 자식 정체성 보호·실제 OS 표시 창 확인·CDP 분리 뒤 생존 관측 장치. 제품 코드/번들 변경 없음.
    - [ ] EL-5a1b 원인 확정 — 새 지연의 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 미재현만으로 완료하지 않으며 LAN 실물 검증 마감 전에 다시 감사한다. 최근 관측: E1762 실제 두 앱 종료0(개발 host/peer430.42/695.80ms·배포1,449.12/20,001.53ms), 배포 peer의 약20초 지연은 원인 미확정. [관측](docs/elecpj-multiplayer-menu-1762-20261205.md)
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
    - 완료 선행: 선택·신규 자료/Subscriber·stream·Fort 장치·설치/Player/WorldFinish·checkpoint(E1531~E1540). 실제 Session 접합은 아래 EL-8b2에서 완료했다.
    - [x] EL-8b2 실제 파일·등록 장치(E1531~E1588) — Subscriber ID/읽기/쓰기/변경과 NewFortManagerDevices·EditorFortFileDevices·기존 Fort 설치 부모. 완료 기준: 같은 Template/현재 파일/난수 저장소를 통한 신규/기존 맵 준비 검사.
      - 기존 맵 설치·장치 접합 E1542~E1585, 새 이름 맵 E1588, Save as/메뉴 복귀 E1589~E1592 완료. [checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md) · [제품 State](docs/elecpj-editor-native-state-20261202.md) · [신규](docs/elecpj-editor-new-name-product-20261202.md)
    - [ ] EL-8b3 편집 Session·상태·입력 — UberEditor·State1/4·기존/신규 편집 월드 설치·편집 모드/팔레트/입력 연결. 완료 기준: 실제 기존 맵 열기·새 맵 진입/종료와 같은 Session 확인.
      - 제품 진입·복귀 기반의 파일 IPC/전송·수신·이름 창·메뉴막대·음악은 E1566~E1591에서 연결했다. Test Battle·섬 행동도 후속 EL-8d/8b4c에서 연결 완료했다.
      - [ ] EL-8b3a 진입·종료 — Edit 목록 선택·새 맵에서 UberEditor·State1/4로 들어가고 나온다(ReadFort/CreateNewMap 제품 연결). 완료 기준: 실제 창의 기존 맵 열기·새 맵 진입/종료.
        - 완료: 보통 기존/신규 진입·종료(E1585·E1588·E1592), checkpoint 삭제·제품 명령·시작 질문 자동 표시/창 수명(E1593~E1596). [복귀](docs/elecpj-editor-main-menu-exit-20261202.md) · [시작 질문](docs/elecpj-startup-question-product-20261202.md)
        - [ ] EL-8b3a2 선택된 특별 복귀 — 최근 유효 SavedState 질문/재접속·결과 음악/잠금·LAN 복구 거래·Tell의 다른 Fort 이어 설치/EditorPlayers·Guide 요청·실제 인트로/제목42를 연결한다. 보통 복귀에서 이 분기를 성공값으로 대체하지 않는다.
          - [ ] EL-8b3a2b 최근 저장 질문/재접속 — 실제 사용자 reader/번역/서식/창과 명령을 연결한다. Yes 재접속은 LAN 복구 부모가 필요하다.
            - [ ] EL-8b3a2b2 질문 UI/Yes 재접속 — 실제 번역/서식/동일 Html 창을 붙이고 LAN 복구 부모를 연결한다.
              - [ ] EL-8b3a2b2c Yes 재접속 — 같은 실제 LAN 복구 부모와 다음 상태/전송을 연결한다. 완료 기준: 실제 Yes 선택 뒤 복구 상태·전송 진입 검사(EL-9e 선행).
          - [ ] EL-8b3a2c 결과 음악/잠금·결과별 저장 파일 삭제 — 원문 결과 분기의 음악·잠금과 결과별 저장 파일 삭제, cpppj 최신 삭제 함수의 LAN 복구 거래/별도 기록 삭제(EL-9e 뒤)를 연결한다. 완료 기준: 결과 분기별 음악·삭제 파일 관측이 cpppj와 같다.
            - [x] EL-8b3a2c1 결과 음악/잠금·기본 checkpoint 삭제(E1626). 같은 Client의 cleanup·기한 뒤 복귀·새 전투 인계·사용자 checkpoint 삭제를 검사했다. [근거](docs/elecpj-native-result-music-1626-20261203.md)
            - [ ] EL-8b3a2c2 LAN 복구 거래·별도 기록 삭제 — EL-9e 뒤 cpppj 최신 삭제 함수와 같은 복구 기록을 정리한다. 완료 기준: 복구 거래 파일별 삭제/보존 관측 일치.
          - [x] EL-8b3a2d 다른 Fort 이어 설치(E1627~E1628). 같은 실제 Client/Session·Player 재설치와 중복 없는 HUD/완료 공개를 확인했다. 자연 UI의 희귀 Tell 재현과는 구분한다. [근거](docs/elecpj-editor-continuation-1628-20261203.md)
          - [x] EL-8b3a2e Guide 요청·제목42(E1629~E1631). 현재 Guide 소유권/State7·실제 제목42를 연결했다. 영상 자체는 D-EL-2 제외다. [Guide](docs/elecpj-guide-product-1630-20261203.md) · [제목42](docs/elecpj-native-title-1631-20261203.md)
      - [ ] EL-8b3b 편집 입력 — 편집 모드·팔레트·입력 큐 연결. 완료 기준: 같은 Session의 편집 입력 처리 검사.
        - 연결됨: 같은 World 입력/커서·팔레트 후처리(E1583)·메뉴막대 명령(E1590)·DelStateFile 같은 큐(E1594)·일반/Ctrl 좌클릭(E1598)·우클릭 객체 메뉴(E1599).
        - [x] EL-8b3b1 객체 취득·이동·배치(E1608~E1609). 실제 F8 취득/배치와 Save as 재열기 보존을 확인했다. [입력](docs/elecpj-editor-object-input-1609-20261202.md)
        - [ ] EL-8b3b2 편집 중 건설·생산 배치 — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’: 사제로 신전을 짓고 왼쪽 열 유닛·간헐천·주문을 배치)의 건설 입력이 같은 편집 Session에서 동작하고 Save as 재열기로 보존되는지 확인한다. 2026-12-03 정리 때 b1이 끝나 남은 하위가 없었지만 이 입력의 실제 창 근거는 찾지 못했다. 완료 기준: 실제 창 건설·배치와 저장 재열기 기록(이미 확인한 단위가 있으면 근거 문서를 지정해 닫는다). 2026-12-03 사용자 결정으로 유지한다.
    - [ ] EL-8b4 섬·다리 조작 — Editor island UI/bitmap/drag/layout·RawIslandAdd/Placement·RawBridgeEditor. 완료 기준: 실제 새 맵의 섬/다리 배치·이동·삭제 검사.
      - 완료: 다리 품질·일반/Ctrl 좌클릭·우클릭·owner·Destroy(E1597~E1601). [품질](docs/elecpj-editor-bridge-quality-20261202.md) · [Destroy](docs/elecpj-editor-destroy-20261202.md)
      - [x] EL-8b4b 개별 다리/편집 포인터·다리 외 TYPE(E1607). 실제12TYPE 메뉴·owner/삭제·저장 재열기. [객체 메뉴](docs/elecpj-editor-object-menus-1607-20261202.md)
      - [x] EL-8b4c 섬 창/그림·드래그/드롭·추가 섬 저장·개별 지형 삭제(E1610·E1612~E1618). 섬 전체 이동/삭제는 원본에 없어 제외(사용자 확인). [드롭](docs/elecpj-editor-island-drop-1616-20261203.md) · [저장](docs/elecpj-editor-island-save-1617-20261203.md) · [지형](docs/elecpj-editor-terrain-deletion-1618-20261203.md)
      - [ ] EL-8b4d 새 맵 조작 확인 — EL-8b4 완료 기준의 ‘실제 새 맵’ 부분이다. 섬 추가/저장(E1615~E1617)·다리 품질/Destroy·F8 이동(E1597~E1601·E1609)·지형 삭제(E1618)의 실제 창 검사는 TEST01(기존 맵)에서 했다. 완료 기준: 이름 창으로 만든 새 맵에서 섬 추가·객체 이동/삭제 뒤 Save as 재열기 보존. 2026-12-03 사용자 결정으로 유지한다.
  - [x] EL-8c 저장(E1602 CPP 양방향 교차). 전체7,269자산/896다리의 편집 월드·Save as를 왕복했다. `RawCampaignNewFort.inc`는 port, 당시 partial이던 `NativeFortSnapshot.cpp`도 E1754 전체 NoWorld 저장 대조로 port가 됐다. 실제 LAN/메타 caller 완료는 별도다. [교차](docs/elecpj-fort-cpp-cross-20261202.md) · [전체 저장](docs/elecpj-native-fort-snapshot-1754-20261205.md)
  - [x] EL-8d Test Battle·편집 복귀(E1619~E1620). TEST01·English 없는 새 맵에서 기본 English 생성과 왕복/재열기·파일 보존을 확인했다. [진입](docs/elecpj-editor-test-battle-product-1619-20261203.md) · [복귀](docs/elecpj-editor-test-battle-return-1620-20261203.md)
  - [x] EL-8e 시나리오 편집 UI(E1621~E1625). 초기 SP·기술·한글 AI·동맹·브리핑의 모델/입력/패널과 English 저장·Test Battle 반영 완료. CPP 저장 바이트도 대조했다. [화면/저장](docs/elecpj-editor-scenario-product-1624-20261203.md) · [Test Battle](docs/elecpj-editor-scenario-test-1625-20261203.md)
  - [x] <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창(E1604~E1606).** 공유 메뉴 진입점·실제 이관 계측·첫0%/4파일마다 진행률·재진입/재시작 표시를 확인했다. 두 열 목록은 원본 배치다. [공통 계약](LEFT_JOBS.md#edit-first-load) · [최종 검증](docs/elecpj-editor-loading-1606-20261202.md)
  - [x] **EL-8f 같은 앱 재초기화의 편집 소비자 수명(E1717 완료).** 모드/연결표/편집 World·이름 모달·WeakMap을 같은 Client에서 반납하고 개발/새 x64 실제 앱의 Edit→메뉴→재초기화→Edit를 확인했다. [근거](docs/elecpj-editor-client-lifecycle-1717-20261204.md).
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - [x] EL-9a 로컬 서버(E1632~E1692). root57단위(port45·adapt12)를 보호 내부 Node worker에 이식했다. 실제 개발/최종 x64 창에서 기동/reset/종료·재시작·포트 반납을 확인했다. 별도 R.exe는 만들지 않는다. [앱/배포](docs/elecpj-local-root-app-1692-20261204.md)
  - [x] EL-9b Client 전송/수명(E1693~E1716). TCP/UDP·MessagePort·Client owner/기록/지연·MOD 입장·hostname/bind·MissionNetwork·Root 로그인/서버 목록·자연 Client 생성/반납, 개발/배포 두 앱 TCP·UDP 확인. `MetaConnectionRuntime`의 나머지 메타 본문은 partial이다. [TCP 앱](docs/elecpj-lan-app-port-1696-20261204.md) · [UDP 앱](docs/elecpj-lan-udp-app-1708-20261204.md) · [자연 Client](docs/elecpj-natural-client-1716-20261204.md)
  - [ ] EL-9c LAN UI·로비 — UberLan·LanBattleLobby·MultiplayerOptionsWindow·RawMenuMultiplayer·NativeLocalServerLaunch·RawLocalServerDiscovery. 완료 기준: 서버 찾기·입장·로비 조작 검사.
    - 세부 완료: EL-9c1 검색 몸체/Client66h 수신(E1719, `RawLocalServerDiscovery` port·CPP51관측, [근거](docs/elecpj-local-server-discovery-1719-20261204.md)) · EL-9c2 내부 서버 시작(E1720, `NativeLocalServerLaunch` 원문 CPP18관측·`LocalServerProcess`는 보호 내부 `LocalRootService` adapt, [근거](docs/elecpj-local-server-launch-1720-20261204.md)). 메뉴/상태 부모와 State37 게임 UI는 c3에 남는다.
    - [ ] EL-9c3 원본 검색 UI/상태 — RawMenuMultiplayer·MultiplayerOptionsWindow·State34/35/36/37/38. ClientChallengeGlobals 등 실제 선행은 이식 때 세분화한다. 실제 UDP open 완료와 같은 CRT·현재 State를 연결하며 State36 이후 Meta UI는 EL-9d와 함께 마감한다. 완료 기준: 실제 메뉴 찾기·주소/포트 선택·실패 안내.
      - [ ] EL-9c3a 실제 검색/접속 상태 부모 — State34/35/36/38과 c2의37. 완료 기준: 같은 CRT/현재 State·실제 UDP open/검색·발견/현재 로컬 IPv4 접속·실패/수명 경계 검사.
        - 완료: EL-9c3a1 발견36/로컬38의 실제 TCP11·다음/즉시26 접속과 서버 선기동 UDP 공유(E1721). [근거](docs/elecpj-local-connection-state-1721-20261204.md)
        - [ ] EL-9c3a2 검색34/35 — 같은 Client CRT·현재 NSInfo broadcast port/두 기한·실제 UDP open/broadcast·선택한 실제 서버 존재 조회/팔레트를 연결한다. 완료 기준: 실제 Root 찾기·재송신/만료와 실패/수명 경계. 임의 존재/성공값으로 대체하지 않는다.
          - 완료 선행(E1723~E1729): 비동기 검색 몸체·CRT/NSInfo 포트·실제 UDP/팔레트·Windows Root 창/내장 worker 존재 조회·검색35 제공자·독립 프로필 OS 공통 존재 범위, 개발/배포 각 두 창의 존재 조회/반납·재시작. 실제 검색 재송신/만료 두 창과 Unix 실물 검사는 남는다. [검색](docs/elecpj-local-search-runtime-1725-20261205.md) · [최종 존재 범위](docs/elecpj-root-presence-profiles-1729-20261205.md)
        - [ ] EL-9c3a3 공통 확정/프레임 — 같은 다섯144BYTE Request/Poll/Run의 순서와 비동기 부모 재개를 실제 화면/입력에 결합한다. 완료 기준: phase/old·즉시/다음 예약·재진입/종료/재시도 검사. 이어지는 메타 상태는 EL-9d의 실제 본문과 함께 연결한다.
          - 완료 선행(E1730·E1732~E1733·E1735): 다섯144BYTE Request/Poll/Run의 비동기 확정, slot2/4 FIFO/프레임 재개·늦은 반납 거부, 자연 Client 상태 어댑터·실제 수신, 다음3/4의 일반 메뉴와 Guide7·버전 실패12 Tell. [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md) · [메뉴/Guide](docs/elecpj-meta-state-handoff-1735-20261205.md)
          - [ ] 실제 프레임·두 창 마감 — 정상 앱 검색34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포에서 확인한다.26 이후 메타 본문은 EL-9d와 함께 판정한다.
        - [x] EL-9c3a4 연결/로그인(E1734). Run20~27·실제 TCP10/11·Challenge1Ch/현재 Chat/Core/언어/이름·1Dh canonical과28/12 연결 완료. 메타28 이후는 남는다. [근거](docs/elecpj-meta-login-1734-20261205.md)
      - [x] EL-9c3b 메뉴 선행/현재 전역(E1735~E1740). 일반 Fort 준비·장기 CS21328BYTE/스칼라·가변 배열/이미지·두 TYPE·FortDescend 준비-only를 CPP 전체 바이트·부분 실패·Client 수명으로 대조했다. 투영은 초기 물리까지이며 실제 투영/메타 소비자는 EL-9d다. [CS](docs/elecpj-client-cs-1736-20261205.md) · [이미지](docs/elecpj-cs-images-1739-20261205.md) · [FortDescend](docs/elecpj-native-fort-preparation-1740-20261205.md)
      - [ ] EL-9c3c 원본 옵션 메뉴 — RawMenuMultiplayer·MultiplayerOptionsWindow의 기존 Gump/정보/입력 선택을 실제 상태 부모에 연결한다. 완료 기준: 실제 메뉴 찾기·Fort/이름/서버 선택·입장/취소·실패 안내.
        - [x] EL-9c3c1 옵션 창(E1741). 실제 공장/getter·설정·Gump/입력·float 배치·모달/부분 생성·반납 대조 완료. [근거](docs/elecpj-multiplayer-options-1741-20261205.md)
        - [x] EL-9c3c2 전체 Native 저장 선행(E1742~E1754). 같은 Client/Template·NoWorld 저장 경로와 전체 Fort/Battle/Current를 연결하고 CPP 전체 바이트·부분 실패와 실제 Client·기존 편집 회귀를 대조했다(NativeFortSnapshot port). World/loaded 관문은 기존대로 유지한다. [전체 저장](docs/elecpj-native-fort-snapshot-1754-20261205.md)
        - [x] EL-9c3c3 현재 이름·Fort/서버 선택·State6(E1755~E1756). 같은80문자열/40입력·ReadFort/next6·일반 Fort 설치/공통 확정 뒤 loaded·실제 이름/주소 입력과 Notify/파일/제목·취소/실패 재시도를 연결했다. LAN 선택에서 열린 주소 입력의 복귀 caller는 c4b1(E1760)에서 연결했다. [현재 이름](docs/elecpj-native-fort-current-name-1755-20261205.md) · [선택/State6](docs/elecpj-multiplayer-fort-state-1756-20261205.md)
        - [ ] EL-9c3c4 제품 메뉴/접속 인계 — c4a/b 선행 뒤 실제 메뉴·Connect/Cancel·검증/실패 안내와 FortDescend/전체 snapshot 인계를 개발/배포에서 확인한다. 메타19의 실제 장면 진입은 EL-9d와 함께 마감한다.
          - [x] EL-9c3c4a Connect0 예약/마지막 Fort(E1757). script parser·같은 큐·모드0/현재 lastMultiplayerFort/next6·release/FIFO·경로 실패/재예약 완료. 제품 메인 버튼 노출은 c3c4b(E1762)에서 닫았다. [근거](docs/elecpj-multiplayer-connect-1757-20261205.md)
          - [x] EL-9c3c4b 실제 메뉴/Cancel·안내(E1762) — 메인 Multiplayer·Connect0/State6·이름/옵션·Connect1/Cancel과 LAN 실패 안내를 연결하고 개발/새 x64 배포 각 두 창의 입장/명단·취소·실패/재참가·같은 포트·종료0과 외부 HTTP(S)0을 확인했다. [근거](docs/elecpj-multiplayer-menu-1762-20261205.md)
          - [ ] EL-9c3c4c Native 접속 인계 — 실제 LAN 시작/메타 caller의 FortDescend/전체 snapshot과 개발/배포 두 앱 접속 인계를 확인한다. 메타19는 EL-9d와 함께 마감한다.
    - [ ] EL-9c4 일반 Fort 로컬 대기실 — UberLan·LanBattleLobby와 편집 메뉴 connectLan. 완료 기준: 실제 두 앱 입장·조작·시작 합의와 State7 인계. 전투/재접속은 EL-9e/g다.
      - [ ] EL-9c4a 대기실 제어 — 백엔드 a1/a2는 완료했다. 상위의 제품 두 앱 입장/준비/시작 합의 확인은 c4b3 뒤 마감한다.
        - [x] EL-9c4a1 wire/광고 경로(E1758). CPP 직접82입력의 전체 결과·예외/변경 바이트와 LanBattleRoutes를 대조했다. [근거](docs/elecpj-lan-lobby-wire-1758-20261205.md)
        - [x] EL-9c4a2 실제 TCP/MOD 합의(E1759). 별도 registry/TCP·현재 Player/Client 장부·고정 Zone/명단/광고 포트·ACK/drain·한 번 요청·거부/끊김/timeout·OS 반납을 연결했다. CPP loopback12사례/86상태·양쪽 Node 집중17·관련71·Electron 전체1,032 통과. GUI caller는 c4b2·c3c4b(E1761~E1762)에서 연결했다. [근거](docs/elecpj-lan-battle-lobby-1759-20261205.md)
      - [ ] EL-9c4b 대기실 화면·진입 — 큰 단위를 아래 셋으로 나눈다. 완료 기준: 실제 개발/배포 두 앱 로비·시작 합의·State7 인계.
        - [x] EL-9c4b1 LAN 선택·주소 복귀(E1760) — 같은 실제 일반 Fort/Client의 네 Connect 단추·주소 확정/취소 복귀·옵션 독립 입력 구분·쓰기 실패 재시도·자기 창 정리. [근거](docs/elecpj-lan-choice-1760-20261205.md)
        - [x] EL-9c4b2 대기실 화면·owner 연결(E1761) — 실제 Host/Join·명단/실패·Start/Cancel·Poll/ACK/drain·한 번 next7/소유 Zone 예약·MOD 고정·준비 중 취소/재시도·자기 창/소켓 OS 반납. State7 소비는 b3b/e1이다. [근거](docs/elecpj-lan-lobby-ui-1761-20261205.md)
        - [ ] EL-9c4b3 개발/배포 두 앱 — 완료 기준: 각각 두 실행본의 입장·명단·시작/취소·실패/재시도·포트 반납과 State7 인계 기록. 종료 지연은 EL-5a1b 조건으로 함께 감사하며 c4a 제품 검증도 이때 닫는다.
          - [x] EL-9c4b3a 입장·취소(E1762) — 개발/새 x64 배포 각 두 창의 입장/명단·취소·실패/재참가·같은 포트 재사용·정상 종료0. [근거](docs/elecpj-multiplayer-menu-1762-20261205.md)
          - [ ] EL-9c4b3b Start·State7 인계 — 실제 Start/ACK 뒤 State7의 World 소비를 EL-9e1e와 함께 확인한다. 완료 기준: 두 실행본의 시작 합의·State7 인계 기록.
  - [ ] EL-9d 메타 장면 — Native/ClientMeta* 단위. 완료 기준: 실제 메타 장면 전환·표시·입력.
    - [ ] EL-9d1 메타 상태·화면 — 선행 관계에 따라 아래 셋으로 나눈다.
      - [ ] EL-9d1a 상태/연결 인계 — `NativeMetaState`·`NativeMetaConnectedState`와 Runtime19/28~33. 완료 기준: 현재/다음 상태·전송/owner 인계와 실패/종료 검사.
      - [ ] EL-9d1b 기하/투영 — `NativeMetaGeometry`·`NativeMetaProjection`의 실제 계산/보정. 완료 기준: CPP 좌표/float 비트·현재 CS 대조(초기 물리만으로 전체 구현 완료 처리하지 않음).
      - [ ] EL-9d1c 장면/표시 — `UberMeta.inc`·`NativeMetaScene`·`NativeMetaDisplay`. 완료 기준: 실제 장면 진입/표시·창 수명·종료 검사.
    - [ ] EL-9d2 참가자·전투 목록 — 두 수신 묶음으로 나눈다.
      - [ ] EL-9d2a 참가자 — `NativeMetaParticipant*`4와 `ClientMetaPacketReceivers`의 해당 수신. 완료 기준: 참가자 생성/이동/삭제의 현재 CS/표시 반영.
      - [ ] EL-9d2b 전투 — `NativeMetaBattle*`4·`ClientMetaBattle*`2와 해당 수신. 완료 기준: 전투 목록 생성/변경/삭제 반영과 종료 정리.
    - [ ] EL-9d3 입력·그림·항해 — 세 호출 묶음으로 나눈다.
      - [ ] EL-9d3a 입력/메뉴 — `ClientMetaObjectInput`·`ClientMetaPointerInput`·`ClientMetaPlayerMenu`·`NativeMetaObjectInput`·`NativeMetaPlayerMenu`. 완료 기준: 실제 포인터/객체/플레이어 메뉴 입력 처리.
      - [ ] EL-9d3b 그림 — `ClientMetaSprite*`2·`NativeMetaSprite*`2. 완료 기준: 현재 CS/장면의 그림 생성·갱신·삭제 대조.
      - [ ] EL-9d3c 항해/오류 — `NativeMetaSail`·`NativeMetaSailError`. 완료 기준: 목적지/항해 결과와 실패 안내의 상태·화면 검사.
    - d1~d3의 파일 배정은 착수 때 실제 호출 관계를 확인해 조정한다.
  - [ ] EL-9e 전투 시작·재접속·저장 — RawOrdinaryBattleStart·RawStateBattleStart·SavedState*(`SavedStateFiles`·`SavedStateFileWrite`)·RawSavedStateWrite·RawBattleReconnect·UberReconnect. 완료 기준: 전투 시작·재접속·상태 복구 검사.
    - [ ] EL-9e1 전투 시작 — `RawOrdinaryBattleStart`·`RawStateBattleStart`. 완료 기준: 대기실 시작 합의(EL-9c4) 뒤 일반/상태 전투 시작의 State·전송 관측이 cpppj와 같다.
      - [x] EL-9e1a 일반 완료 규칙(E1763) — `RawOrdinaryBattleStart`의 현재 Core/Player·옵션·스펠·팀 입력·부분 실패·반복 Run을 CPP25사례의 전체 BYTE/호출로 대조했다. Native caller는 e1c2다. [근거](docs/elecpj-ordinary-battle-start-1763-20261205.md)
      - [x] EL-9e1b 상태 시작 수신(E1764) — `RawStateBattleStart`1a/1b·observer의 State/패킷·실제 등록 대여/소유 복제·직접 Run을 CPP56사례로 대조했다. 실제 Native 등록/FILE·TCP/World caller는 e1c다. [근거](docs/elecpj-state-battle-start-1764-20261205.md)
      - [ ] EL-9e1c State7의 실제 World/전송 — 큰 부모를 세 호출 경계로 나눈다.
        - [ ] EL-9e1c1 캡처/정리·복원 — 실제 일반 LAN 앞단과 메타 수신 중 인계를 나누며 두 하위가 닫히면 완료한다.
          - [x] EL-9e1c1a 일반 LAN Fort 앞단(E1765) — 현재7/분모/Zone·시각/출처 캡처와 +84 재조회 복원, Native 전체 Fort 저장→실제 World/HUD·내부9/리스너 반납을 연결했다. 대기실 Start Poll의 새 Session 소비는 c2~c3다. [근거](docs/elecpj-general-battle-prefix-1765-20261205.md)
          - [ ] EL-9e1c1b Native 메타 수신 중 인계 — 실제 Source/현재 Meta owner 일치와 callback 예외, 메타 World/표시/입력의 정리·장기 장치 인계·반납을 같은 State7 앞단에 연결한다. 값 경계의 Native token/현재 이름은 c1a 집중 검사에 포함했으며 실제 Meta 소비 완료로 세지 않는다(EL-9d/c3와 연결). 완료 기준: 실제 메타 Source/owner 일치·callback 예외·정리/인계/반납 관측이 CPP와 같다.
        - [ ] EL-9e1c2 일반 Session — 실제 GeneralBattle 설치/Native 로그인·Fort 선택/전체 snapshot과 현재 Player/State를 연결한다. 아래 공개 경계별로 검증하며 같은 World/Template/Client의 실제 설치·로그인이 닫혀야 완료다(c3c4c 포함).
          - [x] EL-9e1c2a World/owner 준비(E1766) — 현재7·장기 Player/Core/표면/난수/SP와 비미션 모드·이름을 명시 World 확장으로 준비하고 CPP24사례와 대조했다. 생성자는 Template/파일/로그인을 선택하지 않으며 제품 Start caller는 c2d다. [근거](docs/elecpj-general-battle-world-1766-20261205.md)
          - [x] EL-9e1c2b State7 후반(E1767~E1768) — 몸체와 명시 Login/비동기 전송 접합을 검증했다. Native Fort/완료·제품 caller는 c2c/d다.
            - [x] EL-9e1c2b1 후반 몸체(E1767) — simul listener·Zone 설치/token 재조회 반납·서버 시각/Renderer·PlayerKnown/밀도·진행/팔레트·즉시8을 이식하고 CPP44사례와 외부 State7 확정→8/다음9를 대조했다. [근거](docs/elecpj-general-battle-begin-1767-20261205.md)
            - [x] EL-9e1c2b2 공통 Begin/실제 Login(E1768) — 명시 공장·공통 연결 앞단과 비동기 State7, 실제 TCP Serve 완료/점유 실패·포트 재사용을 검사했다. 제품 공장은 기존 오류를 유지하며 제품 호출은 c2c/d·c3에서 닫는다. [근거](docs/elecpj-general-battle-login-front-1768-20261205.md)
          - [ ] EL-9e1c2c Native Fort 로그인 — 아래 실제 파일/수신/전투 섬 부모를 모두 연결한다(c3c4c 포함).
            - [x] EL-9e1c2c1 자기 Fort(E1769) — 파일 선택→배지→현재 Player→최소 CoreData→기술/덱과 일반 Login 등록2ah 수신기를 연결하고 CPP32사례와 대조했다. [근거](docs/elecpj-general-battle-local-fort-1769-20261205.md)
            - [x] EL-9e1c2c2 원격 Fort(E1770~E1771) — 수신 저장소와 실제 파일/명시 일반 Login 결선을 검증했다. 제품 World 공장/Start caller는 c2d에서 닫는다.
              - [x] EL-9e1c2c2a 수신 저장소(E1770) — 같은 manager의 서명 this/헤더 재조회·지역 입력 복사·섹션 병합/Changed·부분 실패를 CPP24사례로 대조했다. [근거](docs/elecpj-template-remote-image-1770-20261205.md)
              - [x] EL-9e1c2c2b 실제 파일/일반 Login(E1771) — 보호 작업 파일·manager/이미지/Changed와 등록2ah·서버/hidden·반납 관문을 연결하고 CPP16사례와 대조했다. [근거](docs/elecpj-general-battle-remote-fort-1771-20261205.md)
            - [x] EL-9e1c2c3 전투 섬(E1772~E1774) — 참가자·일반 중앙섬·Surrounded의 실제 부모/metadata를 연결하고 CPP 전체 월드와 대조했다.
              - [x] EL-9e1c2c3a 참가자 전투 섬(E1772) — 일반 Login의 client/server 실제 섬과 서버 원격 이미지를 연결하고 CPP15사례(Pool·공간/섬/Graph·공유 장부/난수/부분 실패)와 대조했다. 공유 `RawSurfaceWorld`의 생산 변경 카운터 참조 누락도 교정했다. 제품 caller는 c2d다. [근거](docs/elecpj-general-battle-island-1772-20261206.md)
              - [x] EL-9e1c2c3b 중앙/Surrounded 섬(E1773~E1774) — 두 실제72h 부모와 전체 월드·지역 Template 반납을 연결했다.
                - [x] EL-9e1c2c3b1 일반 중앙섬(E1773) — 실제72h metadata와 같은 World의 중앙 기록/지형·거주 구역·군도/Graph를 연결했다. CPP 전체 Pool·공간·섬/Graph·장기 중심·난수/옵션·부분 실패24사례 일치, Node26/22 집중 각29·관련259 통과. 제품 Start caller는 c2d다. [근거](docs/elecpj-general-battle-central-island-1773-20261206.md)
                - [x] EL-9e1c2c3b2 Surrounded(E1774) — 고정 지역 Template 읽기/전체20영역·지형·객체와 정상/실패 반납을 실제72h에 연결했다. CPP1448 reader 관문 교정 뒤 전체16사례 일치·Node26/22 각20·Electron1,390·고정 시각4 통과. 제품 Start는 c2d다. [근거](docs/elecpj-general-battle-surrounded-central-1774-20261206.md)
            - [ ] EL-9e1c2c4 FortDescend/snapshot — 실제 Native caller와 전체 snapshot/파일 저장을 연결해 기존 c3c4c를 닫는다. 완료 기준: 실제 Native caller 경로의 FortDescend/전체 snapshot·파일 저장 관측이 CPP와 같다.
              - [x] EL-9e1c2c4a 같은 Native Client 준비/전체 저장(E1775) — 실제 prepareFortDescendSnapshot API의 늦은 전체 저장 선택과 같은 Gump/파일 owner를 연결했다. CPP15사례/17호출·전체35섹션×2/지도/반환/난수/실제 파일198300BYTE 일치, 실제 App/Client facade·반납과 관련35·lint/빌드 통과. [근거](docs/elecpj-native-fort-descend-snapshot-1775-20261206.md)
              - [ ] EL-9e1c2c4b 실제 입력 caller — `NativeJoinTestBattle`·JoinTestBattle 명령의 준비/이름 관문/직접1bh, ViewMeta의 지역/서버 선택과 next19를 연결한다. 완료 기준: 실제 입력의 선행 저장·이름 거부/상태/Source·부분 실패와 전체 파일 관측 일치. 메타 장면 인계는 EL-9d와 함께 닫는다.
                - [x] EL-9e1c2c4b1 Native Join/선행 저장 입력 API(E1776) — 같은 실제 Client의 네 이름 관문/40BYTE 지역 생성/직접1bh·현재7 뒤 Source 선택과 testBattleInput의 선행 전체 저장을 연결했다. CPP25사례 전체720BYTE·현재 전역·실제 기록 파일 일치, 실제 App의 release/저장 뒤 거부·Source 실패와 반납을 검증했다. Guide/Gump 제품 등록은 b2다. [근거](docs/elecpj-native-join-test-battle-1776-20261206.md)
                - [ ] EL-9e1c2c4b2 제품 입력/메타 요청 — c2d의 실제 State7 부모·Source 인계를 선행하고 Guide/Gump 뒤 JoinTestBattle을 등록한다. ViewMeta 지역/서버·선행 저장/next19도 실제 메타 부모와 연결한다. 완료 기준: 제품 입력·전송/파일·부분 실패와 메타 장면 인계 기록. 메타 장면은 EL-9d에서 닫는다.
              - [ ] EL-9e1c2c4c 제품 접속 인계 마감 — 일반 LAN Start/메타 진입의 실제 전체 저장과 두 앱 인계를 EL-9e1e/9d에서 확인해 기존 c3c4c를 닫는다. 완료 기준: CPP가 선택하는 실제 저장 경로와 개발/배포 관측 기록. 일반 LAN의 State7 앞단 저장은 E1765 선행이며 FortDescend 입력을 임의 추가하지 않는다.
          - [x] EL-9e1c2d (E1787 마감) 완료/제품 caller — 일반 완료 규칙(e1a)·타이머/현재 Player와 실제 일반 Session/State7 부모·후속 HUD/입력 공개를 연결한다. 실제 전송의 최종 왕복은 c3/e에서 검증한다. 완료 기준: 제품 경로의 같은 Session State7 부모·완료 규칙·현재 Player·HUD/입력 공개 순서가 CPP 관측과 같다.
            - [x] EL-9e1c2d1 일반 완료 타이머(E1777) — 실제 General Front 타이머 콜백에 Core writer·Template changed·현재 metadata/Player 요청·스펠/동맹을 연결했다. CPP24사례/26호출 전체 값·Node26/22 최종 집중 각2·관련121·웹42·정기 Electron1,398 통과. 제품 부모는 c2d2다. [근거](docs/elecpj-general-battle-completion-1777-20261206.md)
            - [x] EL-9e1c2d2 (E1787 마감) 실제 일반 Session/State7·HUD — 제품 공장·같은 요청/World·전송 바인딩과 후속 HUD/입력 공개를 연결한다. 완료 기준: 실제 제품 State7의 순서·World/Player·완료 규칙·HUD/입력 공개 관측. 최종 LAN 왕복은 c3/e에서 닫는다.
              - [x] EL-9e1c2d2a Session 전송 대여/일반 준비(E1778) — 공개 bind/shared API·동일 Registry/전체 owner·실제 일반 모듈 준비와 Front 공장/명령 등록·World Promise를 연결했다. CPP18사례 전체 관측·재수집 SHA·실제 World/편집 World26·관련103·웹95/63/130 통과. Electron 내부 type1 등록과 실행 pin 중 World 반납 결함도 교정했다. 제품 부모는 b다. [근거](docs/elecpj-general-battle-session-prepare-1778-20261206.md)
              - [x] EL-9e1c2d2b (E1787 마감) 제품 State7/World·HUD — 같은 요청·전체 World·현재 전송을 실제 제품 부모에서 구성하고 일반 완료 뒤 HUD/입력을 공개한다. 완료 기준은 부모 c2d2와 같으며 최종 LAN 왕복은 c3/e에서 닫는다.
                - [x] EL-9e1c2d2b1 State7/8 비동기 접속(E1779) — 실제 Front/Session 반환과 같은 Client 비동기 공통 부모를 연결했다. State8의 OS 완료/실패·owner/명령·다섯 물리 검사 전에 next9/phase8을 확정하지 않는다. x8633행 포함 집중43·실제 TCP3포함 관련44·웹89·메타118·양쪽 lint/빌드/번들1 통과. [근거](docs/elecpj-general-battle-state8-1779-20261206.md)
                - [x] EL-9e1c2d2b2 (E1787 마감) 실제 제품 조립/공개 — 같은 요청·World·현재 전송/Source를 제품 공장에서 구성하고 State7/8 부모 및 후속 HUD/입력을 연결한다. 완료 기준은 b의 제품 관측과 같다. 일반 완료가 선행하는 SaveReconnect의 원문/e2a·실제 File/e2b는 E1780~E1781에서 준비했다. 같은 장치를 현재 Client에 구성해 사용한다.
                  - [x] EL-9e1c2d2b2a Client/World 전송 공장(E1782) — 실제 세 owner·현재 시계/기록/실행·coordinator/TCP/Editor Source 인계·공통 기본표를 연결했다. 실제 App/TCP 집중4 포함 관련30·웹/대응표32·lint 통과. 추가 Native/Meta F는9d/c1b에 남음. [근거](docs/elecpj-client-campaign-transport-1782-20261206.md)
                  - [x] EL-9e1c2d2b2b (E1787 마감) 제품 World/서비스·HUD — 같은 요청·보호 파일·일반 설치/로그인 서비스와 실제 공장/State7~8을 제품 부모에 구성하고, 일반 완료 뒤 실제 HUD/입력/표시를 공개한다. 완료 기준은 b2의 제품 관측과 같다.
                    - [x] EL-9e1c2d2b2b1 제품 준비 API(E1783) — 실제 대기실 next7/소유 Zone·현재 파일/장기 장부·새 World/전송/커서 표시와 비동기 State7~8을 조립했다. 실제 OS bind 실패의 부분 World·known/상태·반납도 확인했다. 집중3 포함 관련32·Client/편집41·웹27·lint/빌드 통과. [근거](docs/elecpj-netstorm-general-battle-start-1783-20261206.md)
                    - [x] EL-9e1c2d2b2b2 (E1787 마감) 완료/메뉴 공개 — 일반 대기/중단 UI·완료 HUD/입력/표시를 같은 실제 World에 연결하고, 이후 실제 메뉴 Start의 예약 요청을 Poll에서 자동 소비한다. 완료 기준은 b2의 제품 관측이며 실제 두 앱 Start/왕복은 c3/e에서 닫는다.
                      - [x] EL-9e1c2d2b2b2a 실제 HTML 창/로그인 서비스(E1784) — 같은 현재 HUD·HTML serial/본문/돌 버튼·모달/입력 큐·타이머/벽시각을 일반 준비 API에 연결했다. 실제 재사용·한국어 픽셀·부분 실패/반납 집중5 포함 제품8·관련 Electron31·웹85·양쪽 lint/빌드 통과. [근거](docs/elecpj-client-login-window-1784-20261206.md)
                      - [x] EL-9e1c2d2b2b2b (E1787 마감) 중단 소비·완료/메뉴 공개 — 실제 대기 입력/화면·중단과 실제 일반 Ready/정상 종료 및 메뉴 Poll 자동 Start를 연결한다. 완료 기준은 b2b2와 같다.
                        - [x] EL-9e1c2d2b2b2b1 실제 Ready/입력·HUD/정상 종료(E1785) — 실제 TCP Login9/10/13/14·known1 뒤 같은 World 공개와 공유 프레임,2bh/Notify 파일 저장 및 Source→Native 전투 snapshot/World→Client/OS 반납을 연결했다. 실제976BYTE·Fort·반납 집중5 포함 관련 Electron91·Node22 집중5·웹32·프레임/정리·메타27·lint 통과. [근거](docs/elecpj-general-battle-ready-1785-20261206.md)
                        - [x] EL-9e1c2d2b2b2b2 (E1787 마감) 대기 입력/화면·중단·메뉴 공개 — 실제 대기 Gump 입력의 Cancel/Start와 Native 중단 상태/저장 삭제, 대기 화면 합성, 메뉴 Poll Start 자동 소비를 연결한다. 완료 기준은 b2b2b와 같다.
                          - [x] EL-9e1c2d2b2b2b2a Canvas/원시 Gump 입력(E1786) — 실제 수집/CRT 정렬·픽셀/모달·돌 버튼 좌표·raw 큐/Gump·같은 Cleanup/Idle·세 화면비를 연결했다. Move(Push→Attach) 재배치로 순환을 교정했다. 집중2 포함 관련 Electron98·Node22 집중12·웹52·lint/빌드 통과. [근거](docs/elecpj-login-window-presenter-1786-20261206.md)
                          - [x] EL-9e1c2d2b2b2b2b 일반 명령/중단·복귀·메뉴 공개(E1787) — 같은 큐 Cancel3/Start·타이머 Abort·실제 저장 삭제/State6 복귀·방/listener 반납과 메뉴 Poll의 비동기 Start를 연결했다. 같은 포트 두 번째 Start/Ready·정상 종료 포함 제품10·관련 Electron76·Node22 집중15·웹20·lint 통과. 실제 두 앱은 c3/e다. [근거](docs/elecpj-general-battle-menu-start-1787-20261206.md)
        - [ ] EL-9e1c3 LAN 전송 — 실제 Composite/TCP/UDP·State8/9/10과 상대 패킷/Native 수신을 같은 Session에 연결한다. 완료 기준: 실제 소켓/Current Player·시드/월드와 반납 대조.
          - [x] EL-9e1c3a 비동기 접속 재시도(E1788) — 실제 두 Client 메뉴 Start/ACK 뒤 Peer를 먼저 시작해 게임 listener 부재/실패를 재현했다. State9 확정→현재8/phase9/next0 대기→OS 완료→State8/next9와 실제 다음 TCP9/로그인10·재진입/반납 guard를 확인했다. [근거](docs/elecpj-lan-login-retry-1788-20261206.md)
          - [ ] EL-9e1c3b Native 로그인 지연 수신 — 14F/15행의 고정 등록과 현재 Session/Front·runtime pin을 연결한다. 완료 기준: 실제 소켓 지연 큐에서 원래 Native 진입값/metadata·현재 본문과 부분 실패/반납이 CPP와 같다.
            - [x] EL-9e1c3b1 고정14F/15행·현재 Session API(E1789) — CPP45행의 등록/대여·NoWorld/27h observer·Player52h/거부와 실제 제품 Runtime pin·예외/State6 복귀 뒤 새 Session/동맹 부분 실패를 확인했다. 제품 기본표 자동 활성화는 포함하지 않는다. [근거](docs/elecpj-native-login-receivers-1789-20261206.md)
            - [x] EL-9e1c3b2 장기 Client67h — CPP의 같은 현재 BattleOptions/CS·옵션 갱신/HUD를 실제 Client 전역 F로 연결한다. 완료 기준: 실제 현재 전역/부분 실패/NoWorld·메타/일반 모드와 CPP 관측 일치.
              - [x] EL-9e1c3b2a 메타 CS 옵션 하위(E1791) — CPP39사례의 현재/이전 CS·음향 뒤 길이/필드/기록·겹침/DWORD/부분 실패와 NSInfo 전체 관측이 일치한다. 관련53·Node22 집중40·웹9·lint 통과. [근거](docs/elecpj-native-meta-battle-options-1791-20261206.md)
              - [x] EL-9e1c3b2b Client 공통87BYTE/현재 UI(E1792) — 실제 장기67h F·현재 CS/범위/비용/환불·선택 UI를 연결했다. CPP32사례 전체 BYTE/부분 실패와 실제 Ready 뒤 HUD 교체·같은 World를 대조했다. 관련93·웹34·Node22 집중34·lint/빌드·정기 Electron1,570·웹 Node26/22 각7,178 통과. [근거](docs/elecpj-client-meta-battle-options-1792-20261206.md)
              - [x] EL-9e1c3b2c HUD 부분 실패 반납(E1793) — 현재 등록0번/부분 루트와 호스트 별칭을 반납하고 첫 예외를 보존한다. 새 루트/미니맵/생산 패널 예외의 수정 전3실패→웹26·Node22 집중26·관련 Electron47·lint/빌드·신선도1을 확인했다. [근거](docs/elecpj-hud-recreate-failure-1793-20261206.md)
            - [ ] EL-9e1c3b3 실제 Front/기본표 활성화 — b1/b2의 같은 고정 F/metadata를 현재 전송의 기본표와 Front 대여에 연결한다. 완료 기준: 실제 TCP 지연 배송·이전 lease/World 반납 뒤 현재 본문과 전체 Login/예외 수명이 유지된다.
              - [x] EL-9e1c3b3a 제품 기본표/Front 대여(E1794) — 실제 공장 Native14F/67h와 같은 F 대여 장치,2/69·32/64 보존을 연결했다. 수동 설치 없는 제품15F/metadata·현재 Runtime과 관련66·웹83·Node22 제품2·대응표7·lint/빌드·신선도1 통과. [근거](docs/elecpj-native-login-product-binding-1794-20261206.md)
              - [ ] EL-9e1c3b3b 실제 TCP 지연 배송/수명 — 실제 두 Client의 Login 패킷 F 배송·현재 Runtime pin, 이전 lease/World 반납 뒤 현재 본문과 예외 수명을 확인한다. 단독 Ready/직접 F 호출을 이 완료로 합산하지 않는다.
                - [x] EL-9e1c3b3b1 원격 Fort/TCP27h 접두(E1795) — 원본 `.player0`~`.player8` 확장자와 정확한 기본 BattleFortSpec의 옛C:\NS 루트를 사용자 namespace에 연결했다. 실제 TCP/지연27h·현재 Runtime pin과 원격2번 manager 준비, 관련46·Node22 집중2·lint/빌드·정기 Electron1,572 통과. [근거](docs/elecpj-tcp-remote-fort-prefix-1795-20261206.md)
                - [ ] EL-9e1c3b3b2 Native Gameplay26F/장기 송신 — 아래 수신과 최초 Native 송신/guard를 연결한 뒤 원래 지연 큐로 전체 TCP Login/두 Ready를 재시도한다.
                  - [x] EL-9e1c3b3b2a 수신기/현재 Session(E1796) —26F/observer·불변 코드값 진입/현재 Runtime pin·동일 F 대여를 연결했다. CPP216행·관련29·웹66·Node22 집중5·제품 정상 카메라/이전 F의 새 Fort Session·대응표13·양쪽 lint/빌드 통과. [근거](docs/elecpj-native-gameplay-receivers-1796-20261206.md)
                  - [ ] EL-9e1c3b3b2b Native mutable 송신 — 실제 상대7Ah가4BYTE인 읽기전용 fallback 경계를 닫는다. 선행 API/Session 연결/제품 활성화를 나누며 지연/observer 검사는 유지한다.
                    - [ ] EL-9e1c3b3b2b1 장기 storage API/장치 — 아래 API·파생 writer·Client 장치를 닫은 뒤 제품 활성화를 진행한다.
                      - [x] EL-9e1c3b3b2b1a 최초 장치/공통 예약(E1797) — BindTransmissionDevices·실제 callable Native 선택·같은2048BYTE mutable/기존 typed 분배와 ProcessForm 방송을 연결했다. CPP27행·관련26·웹49·Node22 집중3·대응표13·양쪽 lint/빌드·신선도1 대조. [근거](docs/elecpj-native-squid-transmission-1797-20261206.md)
                      - [ ] EL-9e1c3b3b2b1b ProcessForm writer — SerializeProcessForm/WriteDefaultForm의 현재 장기 헤더·같은 예약·실제 파생 분배를 CPP 공개 입력/정상·부분 실패로 대조한다. 미지 파생/다른 Pool을 성공으로 대체하지 않는다.
                        - [x] EL-9e1c3b3b2b1b1 장기 머리 owner(E1798) — Gun/Flyer/Sun/Wind/Rain/Timer BYTE2·타이머 선언DWORD0·Path 머리, 같은 실제 Storage/reset·대여/반납 수명을 CPP14행과 관련24·웹33·Node22 집중2·대응표13·양쪽 lint/빌드·신선도1·정기 Electron1,582로 대조했다. [근거](docs/elecpj-native-process-headers-1798-20261206.md)
                        - [x] EL-9e1c3b3b2b1b2 실제 파생 writer(E1799) — 공개 SerializeProcessForm14파생의 현재 헤더·force DWORD·같은 예약/부분 실패·필드/로그·Path Pool 정체성과 애니메이션 메타데이터를 CPP1152행·관련22·웹51·Node22 집중2로 대조했다. [근거](docs/elecpj-native-process-write-1799-20261206.md)
                        - [ ] EL-9e1c3b3b2b1b3 Host Native 기본 장치 — RawProcessHostStorage의 BindFormTransmissionDefaults/BindFormFactoryDefaults/BindLifecycleDefaults와 Storage.Processes 최초 결선을 이식한다. private WriteDefaultForm을 임의 public API로 노출하지 않고 실제 public Host 경로로 같은 공통 예약/정상·부분 실패·대여 우선순위/반납을 대조한다.
                          - [x] EL-9e1c3b3b2b1b3a 기본 전송 표 인계(E1800) — 저장소의 최초 값 보관·첫 Host 기본 전송/진단 설치·실패 재시도/값 복사·실제 지연 장치·동일 Host를 CPP11행·관련18·웹37·Node22 집중1로 대조했다. [근거](docs/elecpj-host-transmission-defaults-1800-20261206.md)
                          - [x] EL-9e1c3b3b2b1b3b Lifecycle/Factory 기본 owner(E1801) — 최초 보관/첫 Host 인계·NoWorld/현재 대여/반납·같은 Pool·전체 DWORD 선택과 Native Kill98/99 정상 진단 복귀·가상 삭제, 실제 Regular/SharedRegular를 CPP95행·관련23·웹83·Node22 집중2로 대조했다. [근거](docs/elecpj-host-owner-defaults-1801-20261206.md)
                          - [ ] EL-9e1c3b3b2b1b3c Storage 최초 결선 — 아래 실제 호출 pin과 기본 장치 최초 결선을 완료한다.
                            - [x] EL-9e1c3b3b2b1b3c1 Clear/Reclaim 전체 owner pin(E1802) — 실제 CPP shared_ptr 보유 수·pin 실패/첫 예외·기존 증빙 반납 재진입 거부·현재 pin 교체/재대여15행과 관련24·웹83·Runtime pin6·Node22 집중1을 대조했다. [근거](docs/elecpj-process-storage-pin-1802-20261206.md)
                            - [ ] EL-9e1c3b3b2b1b3c2 최초 기본 결선 — Storage.Processes의 실제 기본 전송/공장/Lifecycle과 private WriteDefaultForm을 연결한다. public Host 경로로 같은 공통 예약/현재 실제 파생·처리기 정상/부분 실패와 대여 반납을 확인한다.
                              - [x] EL-9e1c3b3b2b1b3c2a Native Form 분배/공통 선택(E1803~1804) — 아래 분배기와 실제 공통 삭제 소비를 각각 CPP 공개 입력으로 대조했다.
                                - [x] EL-9e1c3b3b2b1b3c2a1 현재 Form 분배(E1803) — 함수 값 보관·이전/신규 훅의 현재 전체 DWORD/typed 폴백, PATCH 현재 VT/typed TYPE·최초 루트 보존과 미등록/미지 VT/장치 누락을 CPP266행·웹90·Node22 집중3으로 대조했다. [근거](docs/elecpj-native-form-dispatch-1803-20261206.md)
                                - [x] EL-9e1c3b3b2b1b3c2a2 공통 삭제 선택(E1804) — typed/PATCH raw DWORD 우선/전송 뒤 재조회·해제/첫 예외·전체 슬롯/Pool 반납을 CPP600행·제품 관련22·웹89·Node22 집중1로 대조했다. [근거](docs/elecpj-destroy-selection-1804-20261206.md)
                              - [ ] EL-9e1c3b3b2b1b3c2b 장기 선택 장치 — BindProcessDevices/현재 선택/해제와 최초 Native 계약을 대조한다.
                                - [x] EL-9e1c3b3b2b1b3c2b1 최초 결합/현재 조회(E1805) — 실제 Native/두 callable·Host 저장소/공통 삭제기/대여 선행 거부·값 복사·현재 전체 DWORD·조회 실패/재시도와 prepared 반납을 CPP17행으로 대조했다. [근거](docs/elecpj-process-devices-1805-20261206.md)
                                - [ ] EL-9e1c3b3b2b1b3c2b2 실제 선택 해제 — DefaultProcessAssetHooks를 public ProcessFormDispatch/Host 경로에서 소비해 현재 clear 함수·첫 예외/부분 효과를 대조한다.
                              - [ ] EL-9e1c3b3b2b1b3c2c 장기 기본 부모 — BaseDestroy/ProcessFormDispatch/기본 자산 효과·Regular 분배의 실제 현재 장기 owner를 연결한다. 선택한 파생 분기가 크면 공개 API 경계로 분할한다.
                                - [x] EL-9e1c3b3b2b1b3c2c1 공통 삭제기 getter(E1805) — 같은 실제 Pool/Unpop/TYPE·지연 객체 정체성과 생성 전후 진단 결합 시점을 CPP17행으로 대조했다. 현재 World의 실제 장기 부모 소비는 c4에 남는다.
                                - [ ] EL-9e1c3b3b2b1b3c2c2 자산/Form 부모 — DefaultProcessAssetHooks/ProcessFormDispatch와 실제 Depend/Gump/Content·자산 가상 효과를 같은 장기 owner로 구성한다. public 경로로 선택/해제·정상/첫 예외를 대조한다.
                                  - [x] EL-9e1c3b3b2b1b3c2c2a 장기 HP/SP 장치/상태(E1806) — ContentLifetime의 선행인 실제 SP/editor 장치·같은 보상 전역을 CPP14행·제품27·웹79·Node22 집중1로 대조. SP/난수·외부 효과 소비0. [근거](docs/elecpj-reward-devices-1806-20261206.md)
                                  - [x] EL-9e1c3b3b2b1b3c2c2b 실제 Reward(E1807) — 실제 최초188비용/현재 HP·같은 실행기/Pool/장부·Native 가상80/SP/진단/지갑·표시와 부분 실패를 CPP214행·집중3·Node22 집중3·제품55·웹78로 대조. [근거](docs/elecpj-reward-owner-1807-20261206.md)
                                  - [ ] EL-9e1c3b3b2b1b3c2c2c 장기 Form — 실제 Depend/Gump/Content 및 수명/현재 약한 통지·pin을 같은 공장/공통 삭제기로 구성한다.
                                    - [x] EL-9e1c3b3b2b1b3c2c2c1 현재 장치/전역·등록(E1808) — Content 실제 cursor/localOwner/TYPE·효과와 같은 상태/현재 DWORD/권한·수입 명령/반납, 네 약한 Runtime 최초·누락·동일/중복·만료/대여 등록을 CPP54행·집중2·Node22 집중2로 대조했다. 선택 통지/pin은 다음 하위 단위에 남긴다. [근거](docs/elecpj-form-devices-1808-20261206.md)
                                    - [ ] EL-9e1c3b3b2b1b3c2c2c2 감시/UI 부모 — 장기 DependForms/GumpForms와 현재 VT 통지·UI/World 우선순위·pin 정상/예외 수명을 연결한다.
                                      - [x] EL-9e1c3b3b2b1b3c2c2c2a Native 원시 본체(E1809) — Gump 현재 전체 TYPE/필드·가상 삭제, Depend 현재 상대 VT/TYPE<70·진단/가상 삭제, 세 Form의 함수 값/전체 선택 DWORD·unsigned flags를 CPP252행·집중7·Node22 집중7로 대조. 장기 owner/통지는 다음 하위 단위다. [근거](docs/elecpj-native-form-owners-1809-20261206.md)
                                      - [ ] EL-9e1c3b3b2b1b3c2c2c2b 장기 감시 부모 — 실제 DependForms·현재 자산/내장 Form/Process 가상34와 선택 통지/pin을 연결한다.
                                      - [ ] EL-9e1c3b3b2b1b3c2c2c2c 장기 UI 부모 — 실제 GumpForms·World/UI 통지 우선순위·pin 및 같은 현재 Gump TYPE/가상 삭제를 연결한다.
                                    - [ ] EL-9e1c3b3b2b1b3c2c2c3 내용물 부모/수명 — ContentForms/ContentLifetime 및 현재 파생 부모/포획 안내·가상50·Reward/공통 삭제 결합을 연결한다.
                                  - [ ] EL-9e1c3b3b2b1b3c2c2d 자산/공유 분배 — DefaultProcessAssetHooks/ProcessFormDispatch와 자산 가상 효과를 연결하고 실제 선택/해제·현재 VT/부분 실패를 대조한다.
                                    - [ ] EL-9e1c3b3b2b1b3c2c2d1 공통 자산 부모 — Native 현재 전역/비용/목록과 실제 장기 CommonDeletion을 구성한다.
                                      - [x] EL-9e1c3b3b2b1b3c2c2d1a 현재 선택/owner(E1810) — 실제 selectedRaw·원시 기억점·UI clear 뒤 논리 선택 보존·현재 localOwner/함수 값과 typed fallback을 CPP272행·집중1·Node22 집중1로 대조. [근거](docs/elecpj-asset-pre-current-1810-20261206.md)
                                      - [x] EL-9e1c3b3b2b1b3c2c2d1b 공유 전역/비용(E1811) — 현재 loading/fort/silent/surface DWORD·억제·진단 값 소유/최초 비용 view와 실제 SP/RNG·소리·Graph H 대체 범위·Native 명시 검증을 CPP74행·집중5/Node22 5·제품 관련26/웹128로 대조. [근거](docs/elecpj-deletion-globals-1811-20261206.md)
                                      - [x] EL-9e1c3b3b2b1b3c2c2d1c 목록/Graph(E1812) — Native signed count/현재 물리·반복별 포인터·압축과 inactive 꼬리/첫 예외·현재 AI/TYPE를 CPP160행·집중1/Node22 1·제품 관련27/웹128·Node26 전체7,185개로 대조. 현재 Graph TYPE/H 대체 범위는 E1811 완료. [근거](docs/elecpj-deletion-lists-1812-20261206.md)
                                      - [ ] EL-9e1c3b3b2b1b3c2c2d1d 장기 공통 부모 — 실제 PostPop/삭제 장치·현재 serialization owner와 같은 장기 CommonDeletion 및 약한 파생 전달/pin을 연결한다.
                                        - [x] EL-9e1c3b3b2b1b3c2c2d1d1 장기 공간 getter/기본 연결(E1813) — 같은 Graph/Neighbors 물리·현재 TYPE/프레임 값·손실 상태/fresh·prepared/실제 시계를 CPP19행·최종 관련59·Electron 전체1,614개로 대조. [근거](docs/elecpj-surface-spatial-1813-20261206.md)
                                        - [x] EL-9e1c3b3b2b1b3c2c2d1d1r 공간 진단 재결합(E1815) — 외부 Graph 진단 교체 뒤 BindChecking의 기본 장치 재설치를 CPP24행·집중1/Node22 1·관련86으로 대조. [근거](docs/elecpj-checking-refresh-1815-20261206.md)
                                        - [ ] EL-9e1c3b3b2b1b3c2c2d1d2 최초 장치 — PostPop/삭제 장치의 최초 결합·재결합과 같은 실제 장기 실행기 소비를 연결한다.
                                          - [x] EL-9e1c3b3b2b1b3c2c2d1d2a 현재 최초 장치/공통 부모 소비(E1816) — 실제 현재 PostPop/삭제 장치와 공통 Root/지갑·소리/선택·AI를 CPP205행과 관련/전체로 대조했다. 전용 PostPop getter는 b에 남음. [근거](docs/elecpj-common-deletion-1816-20261206.md)
                                          - [ ] EL-9e1c3b3b2b1b3c2c2d1d2b 실제 PostPop 실행기 — 공개 장기 getter/기존 실행기 앞의 최초 등록 거부·재전파와 실제 자원/섬·표면 접두를 연결한다.
                                        - [x] EL-9e1c3b3b2b1b3c2c2d1d3 현재 전역(E1814·E1816) — serialization/loading owner와 RestoreDeletionGlobals·fresh 뒤 같은 현재 전역을 연결했다.
                                          - [x] EL-9e1c3b3b2b1b3c2c2d1d3a 직렬화 owner API(E1814) — 실제 같은 Template/Core owner·현재 loadingDepth 참조와 fallback1·대여/거부 뒤 보존을 CPP96행·집중1/Node22 1·관련67로 대조. [근거](docs/elecpj-serialization-owner-1814-20261206.md)
                                          - [x] EL-9e1c3b3b2b1b3c2c2d1d3b 삭제 전역 재연결(E1816) — RestoreDeletionGlobals 및 일반 fresh 뒤 실제 현재 loading/fort/silent/surface owner를 다시 결합하고 높은 DWORD·prepared/일반 초기화를 대조했다. [근거](docs/elecpj-common-deletion-1816-20261206.md)
                                        - [ ] EL-9e1c3b3b2b1b3c2c2d1d4 실제 공통 부모 — 같은 Reward/Graph/장부의 CommonDeletion과 약한 파생 forward/pin·기본 자산 fallback을 연결한다. 기본 자산 효과 d2와 함께 닫는다.
                                          - [x] EL-9e1c3b3b2b1b3c2c2d1d4a 공통 부모/파생 수명(E1816) — 실제 장기 getter·Root/최초 비용/SP·약한 등록/현재 pin/forward와 호출 중 binding 보유를 CPP205행·집중5/Node22 5·전체로 대조했다. [근거](docs/elecpj-common-deletion-1816-20261206.md)
                                          - [ ] EL-9e1c3b3b2b1b3c2c2d1d4b 기본 전체 자산 fallback — 77 ret8 이외 여섯 부모 통지/전용 pre·post와 같은 실제 가상 삭제를 d2에서 연결한다.
                                    - [ ] EL-9e1c3b3b2b1b3c2c2d2 자산 효과 — DefaultProcessAssetHooks·83VT pre/post/notice와 실제 선택 해제·장기 가상 삭제를 연결한다.
                                    - [ ] EL-9e1c3b3b2b1b3c2c2d3 공유 분배 — 실제 ProcessFormDispatch를 같은 Host/장기 Form에 최초 등록하고 정상/예외·대여 반납을 대조한다.
                                - [ ] EL-9e1c3b3b2b1b3c2c3 기본 Regular — 실제 현재 VT의 장기 기본 사건 분배/부모를 구현하고 필요한 파생을 나눠 대조한다. 임의 공통 payload 성공으로 대체하지 않는다.
                                - [ ] EL-9e1c3b3b2b1b3c2c4 현재 World 소비 — Native 현재 World도 같은 장기 삭제기/깊이·Form/Regular 부모를 빌리고 반납/재진입 뒤 수명을 대조한다.
                              - [ ] EL-9e1c3b3b2b1b3c2d 최초 writer/Host 결선 — 위 장치 뒤 private WriteDefaultForm과 Storage.Processes 최초 기본 결선을 완성하고 public Host 경로로 정상/부분 실패·대여/반납을 대조한다.
                      - [ ] EL-9e1c3b3b2b1c Client 장기3장치 — 현재 Player→NULL 노드→로컬 제외/실제 Source 수명·Registry mutable 송신을 장기 Client 장치로 연결하고 순서/예외/반납을 대조한다. 첫 Factory/Host 앞 제품 설치는 b3에서 활성화한다.
                    - [ ] EL-9e1c3b3b2b2 Native Session 결선 — 현재 남은 명시 오류(경로 송신 헤더, 소환 spawns, 주문 정기/방송 등)를 실제 같은 장기 owner/원문 분기로 연결한다. 기존 typed 입력은 보존한다.
                    - [ ] EL-9e1c3b3b2b3 제품 활성화/최초 guard — 첫 Factory/Host 앞에 실제 장기 장치를 설치하고 NativeGameplay의 UsesNativeTransmissionDevices 선행 계약을 연결한다. 원래 전체 TCP 초안으로 실제7Ah와 양쪽 Login/두 Ready의 후속 경계를 확인한다.
          - [ ] EL-9e1c3c 실제 두 World/Ready — c3b 뒤 같은 두 Client의 전체 Login·Player/시드/월드·Ready/HUD·일반 패킷과 반납을 대조한다. 실제 개발/배포 두 창은 e에서 마감한다.
      - [ ] EL-9e1d MOD 전투 — `ModLanBattle`와 같은 고정 구성/seed·오류/입장 정책을 연결한다(EL-9f2c). 완료 기준: 같은 실제 전투 소비자 관측 대조.
      - [ ] EL-9e1e 개발/배포 두 앱 시작 — 실제 Start/ACK 뒤 State7~10과 두 현재 월드·정상 종료를 확인하고 c4a/c4b3 제품 시작 기준을 닫는다. 공격/포획·희생·승리 검사는 사용자 제한을 따른다.
    - [ ] EL-9e2 진행 상태 저장 — `SavedStateFiles`·`SavedStateFileWrite`·`RawSavedStateWrite`(읽기 `SavedStateFileRead`·`RawSavedStateRead`는 port). 완료 기준: 전투 중 저장 파일 바이트와 결과별 삭제/보존이 cpppj와 같다.
        - [x] EL-9e2a 원문 writer·Session 진단(E1780) — `RawSavedStateWrite`의 현재 전역·976BYTE 개별 쓰기/부분 실패와 실제 SP 진단을 General Front 타이머에 연결했다. CPP32사례·집중36·관련84·웹80·양쪽 lint/빌드 통과. OS File 쓰기는 수행하지 않았다. [근거](docs/elecpj-general-battle-reconnect-write-1780-20261206.md)
        - [x] EL-9e2b 고정 사용자 File writer(E1781) — 같은 이름 고리·사용자 Saves/!state.dat·엄격한 IPC/preload와 현재 File 대여를 연결했다. CPP 원문65요청/976BYTE와 실제 디스크 전체/Native 읽기·삭제,975BYTE/OS 오류/EOF·부분 예외/권한/토큰 차단 집중53 통과. FileWrite 선택 observation/guard·checkpoint 거래는 c/3에 남아 두 대응표 행은 partial이다. [근거](docs/elecpj-saved-state-file-write-1781-20261206.md)
        - [ ] EL-9e2c 제품 저장 마감 — 같은 writer를 전투 주기·서버 장애/복구·checkpoint 관찰/메타데이터와 제품 부모에 연결한다. 완료 기준: 실제 전투 파일 바이트·실패별 삭제/보존/재개와 두 앱 관측이다.
    - [ ] EL-9e3 재접속·LAN 복구 — 아래 셋을 완료한 뒤 EL-8b3a2b2c Yes 복귀·c2 복구 기록 정리를 잇는다.
      - [ ] EL-9e3a 복구 자료/저장소 — `LanRecoveryCapsule`·`LanRecoveryStore`. 완료 기준: CPP와 저장/읽기 바이트·검증·삭제/보존 관측 일치.
      - [ ] EL-9e3b 실제 재접속 — `RawBattleReconnect`·`ClientLanRecovery`. 완료 기준: 현재 Client ID/전투 상태·MOD 구성/기존 seed의 실제 재접속·실패/취소 수명 검사.
      - [ ] EL-9e3c 재접속 UI/인계 — `UberReconnect.inc` LAN 분기(웹 단독 연결 감시는 기존 port, Electron `[web-split]` 행). 완료 기준: 실제 개발/배포에서 끊김→재접속·상태 복구와 Yes 복귀 caller 연결 기록.
  - [ ] EL-9f cpppj LAN 변경 반영 — 3.6절 LAN 10행 등의 elecpj 판정과 대응표 밖 LAN 신규 14파일. 완료 기준: 행별 elecpj 판정 기록.
    - [ ] EL-9f1 대응표 LAN 행 — E1511 LAN/TCP/재접속 10행(웹①)의 elecpj 판정을 해당 이식 단위 문서와 elecpj 대응표 note에 남긴다. 완료 기준: 10행 판정 기록.
    - [ ] EL-9f2 대응표 밖 LAN14파일(7쌍) — 완료한 선행을 아래에 명시하고 남은 전투/복구 소비자별로 닫는다.
      - [x] EL-9f2a `ModLanSnapshot`·`ModLanAdmission` — 구성/고정 사본 E1700·codec E1701·실제 TCP 정책 E1702 완료. [구성](docs/elecpj-mod-lan-config-1700-20261204.md) · [정책](docs/elecpj-local-tcp-admission-1702-20261204.md)
      - [x] EL-9f2b `LanBattleRoutes` — 불변 광고 경로 E1758 완료, E1759 실제 대기실에서도 사용. [근거](docs/elecpj-lan-lobby-wire-1758-20261205.md)
      - [ ] EL-9f2c `ModLanBattle` — EL-9e1 전투 caller와 함께 구현/판정한다. 완료 기준: 실제 전투의 seed·입장 policy·오류 중지/실패 한 번 인계·반납 대조.
      - [ ] EL-9f2d `LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery` — EL-9e3a/b와 함께 파일별 구현/판정 기록을 남긴다.
  - [ ] EL-9g 실물 검증 — 두 실행본 LAN 전투(사용자 확인)와 cpppj 교차 접속 결과.
    - [ ] EL-9g1 두 elecpj 실행본 LAN 전투 — 완료 기준: 사용자 확인 기록.
    - [ ] EL-9g2 cpppj 교차 접속 — CP1446~1447 수정이 포함된 현재 CPP1448 R.exe/Netstorm.exe로 서버 선기동/Client 선기동 양쪽 순서를 확인한다. 완료 기준: 교차 접속 결과 기록(추가 확인). [CPP 수정](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
      - [x] EL-CP1447-META 메타 그림 삭제 대조(E1731). 기존 E1215 공통 삭제가 TYPE108/109/161의 VT50c9f0·Pool/SID/Pre/Post를 처리함을 확인했다. 실제 메타 장면/종료0은 EL-9d/g에 남는다. [근거](docs/webpj-cpp1447-audit-1731-20261205.md)
      - 서버의 첫 bind 공유 정책(D-EL-6)과 과거 Windows10013/10048 관측의 전문은 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 7.4절에 있다. CPP 수정은 완료됐으며 교차 실물 검사만 남는다.
  - **아직 세부 단계에 배정하지 않은 mp todo13행(전체 mp todo46행 중):** `HtmlZsend`·`HudNsInfoMeta`·`HudPlayerButtonDraw`·`NativeBattleInfoInput`·`NativeBattleInfoMenus`·`NativeCameraRig`·`NativeIslandRig`·`NativeNsInfoInput`·`NativePlayerInfoInput`·`NativeSpring3d`·`RawNsInfoContext.h`·`RawBattleOptionMutation`·`RawBattleOptionText`. 착수 시 실제 호출 관계를 확인해 c~e에 배정한다.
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
  - [ ] EL-11d 맥 arm64 sh — macOS에서 아래 두 단위로 진행한다.
    - [ ] EL-11d1 패키징/서명 — 완료 기준: 매개변수·저장 위치 입력·빈 값 취소·ZIP 생성, ad-hoc 서명과 외장 글꼴/아이콘 경로 확인.
    - [ ] EL-11d2 압축 해제 실행 — 완료 기준: Apple Silicon에서 메뉴·미션·저장·정상 종료, 앱 아이콘 실제 표시 확인.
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

- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Windows에서 서버 선기동 시 CPP의 옛 정책도 실패함을 관측해 Electron E1721 정책을 유지했고, 사용자 결정에 따른 CPP 수정도 CP1446~1447에서 완료했다. 추가 구현 대기가 아니며 수정된 양쪽 실행본의 교차 실물 검사는 EL-9g2에 남는다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가한다.** webpj에서는 단독 연결 감시만 port라 원천에서 빠졌던 단위를 `port-map-seed.mjs`의 분할 단위 원천(`WEB_SPLIT_UNITS`, `[web-split]`)으로 더했다(211행, mp todo). LAN 재접속 분기는 EL-9e3에서 함수별로 판정한다.
- **EL-10b7 완료 기준 확정(2026-12-04 사용자 확인):** 공식 존 서버 대신 로컬 서버로 재현 경로를 정하고, "해당 없음" 판정 기록도 완료로 인정한다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다.
- **D-EL-5 첫 Edit 로딩창 우선 지시 완료(E1604~E1606).** 두 열 목록은 원본 배치다. [근거](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** `3d4fe4701`로 주석 규칙·작업 전 읽을 문서·진행 요약·디컴파일 불필요·favicon 대상에 elecpj가 들어갔다. ‘Netstorm.exe 외 실행 파일 사용법 문서화’ 대상이 cpppj·dotnetpj뿐인 것은 의도다: Electron에서는 R.exe 같은 별도 실행 파일을 만들 수 없어 로컬 서버를 본 게임에 내장하므로 elecpj는 `Netstorm.exe` 외 실행 파일을 만들지 않는다(EL-9a 로컬 서버도 게임 안). 버전 표기 줄의 `wepbj` 오타는 사용자가 고쳤다(`4b9eb5a34`). 배포 스크립트 규칙은 elecpj 항목이 cpppj·dotnetpj 규칙을 따른다고 적어 해결됐다.

## 8. 정리 기록

**2026-12-06 E1772 뒤 문서 정리 완료.** AGENTS.md 정리 규칙1~3을 적용했다. 정리 전 저장소 원문 113,635바이트·SHA-256 `f142113f561ff8fdee78e1e13567527506435ccce568c5c55cf39b3af07801ee`를 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)에 보존했다. 지난 정리 `b7c7904a8`부터 E1772 마감 `e2e4f3fe7`까지44커밋(WB13·DN31)을 확인했다. 형식 밖 커밋·Git에 들어간 산출물·`cpppj/src` 변경은 없고 AGENTS.md 마지막 변경은 `309ffd034`로 같다. 이번 수정 대상은 현행/보관 문서뿐이다.

- **이관·요약:** 0.1의 E1761~E1772 단위 나열·LAN 경계 나열·E1762 재시험 설명을 ‘현재 LAN 경계’ 완료/남음 목록으로, 2절 E1758~E1771 행을 두 묶음 행으로, 7.4 EL-9 끝난 하위 체크의 검증 수치를 한 줄 요약으로 줄였다.
- **완료 상태 점검:** E1760~E1772가 닫은 c4b1·c4b2·c3c4b·e1a·e1b·c1a·c2a·c2b·c2c1·c2c2·c2c3a는 이미 [x]였다. c3c3의 ‘주소 입력 복귀는 c4b1에 남음’, c3c4a의 ‘메인 버튼 노출은 후속’, c4a2의 ‘GUI caller는 후속’을 E1760~E1762 완료로 고쳤다. 웹8단계8/9·Electron 상위5/14는 유지했다.
- **분할:** EL-9c4b3 → b3a 입장·취소(E1762, [x])·b3b Start/State7 인계. c1b·c2c3b1/b2·c2c4·c2d에 완료 기준을 붙였고 0.1 다음 작업을 E1773부터의 재개 순서로 나눴다.
- **검증:** 웹 대응표1,160행 오류0·판정 필요0/대응표 밖48파일, Electron211행 원천 일치·경계57파일/throw29곳·15파일, 번들 크기, 정기 차수(Electron E1771·웹 Node26 E1772/Node22 E1768)를 단위 문서와 재대조했다. 제품 소스/번들 변경과 게임 실행은 없다.

이전 정리의 상세는 [E1772 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772) 8절과 그 앞 날짜별 보관본을 따른다.
