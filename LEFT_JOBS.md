# LEFT_JOBS — cpppj 현행 상태와 남은 작업

**현재 상태(2026-12-26, CP1583).** 새 goal의 cpppj·공통 자동 작업을 마쳤다. CM-DOC-1 모드 문서와 예제 실행(1581~1582), CM-DOC-2 세 언어 게임 도움말(1583)을 완료했다. 제품 1579 / 11.01, 최신 ZIP 1580, 기본 전체 CTest 5,567/5,567(실패 0). 새 단위 번호는 **1584**다. 제품 코드·바이너리는 변경하지 않았다. 현재·마지막 디컴파일 PC는 HJOW-Athlon이다. [제품 최종 결과](docs/testing/cpp-resume-final-1580-20261226.md)

| 남은 것 | 내용 |
| --- | --- |
| 자동으로 할 일 | 없음. 공통 문서 CM-DOC-1·2 완료([0.25](#docs-moddev-helps)). DN·EL 배포판 연결은 각 판본 인계를 따른다. |
| 사용자 확인 | 자연 완주, 어려움 이상 체감, 실제 LAN 희생, 실물 LAN·WAN, 소리·번역 검수 등 — [0.3](#user-checks) |
| 보류 | CD 10.72 실행(D1), 전체화면 한국어 선명도(D8), 조각 회전 대체(D11), 첫 실행 인트로 대체(D14), 방어·초반 경제 AI(CP-AIDEF-1) — [0.2](#decisions) |
| 정보 필요 | 알려진 버그 12건의 재현 조건(D4) |

현재 상태·남은 작업·유효한 규칙만 유지한다. 정리 직전 원문 전체는 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580)에, 그 앞 보관본 목록은 [7절](#refs)에 있다. [dotnetpj](LEFT_JOBS.dotnetpj.md)와 [webpj·elecpj](LEFT_JOBS.webpj.md)는 각 인계 문서가 기준이다.

<a id="now"></a>

## 0. 현재 작업판

### 0.1 현재 위치와 재개 기준

**지난 정리(1482, 2026-12-20) 뒤 완료한 것.** 단위별 수치와 경과는 각 근거 문서와 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580) 0절에 있다.

| 단위 | 내용 | 대표 근거 |
| --- | --- | --- |
| 1483~1493 | 5단계 난이도와 숨김 해금([0.17](#difficulty-system-change)) | [1491](docs/exe/cpp-difficulty-menu-unlocks-1491-20261221.md) |
| 1494~1497·1525 | 한국어·일본어 일반 굵기, 두 유닛의 생산 비용과 비용 관리 원천 | [1495](docs/exe/cpp-cjk-regular-latin-1495-20261221.md)·[1525](docs/testing/cpp-unit-cost-resources-1525-20261221.md) |
| 1500~1529 | 메타 정보창·번개, 스커미시 시작 섬, 멀티 버그 5건 판정·수정 | [1528](docs/testing/cpp-native-begin-1528-20261221.md)·[1529](docs/testing/cpp-lan-hp-1529-20261221.md) |
| 1501~1545 | 2026-12-18 회귀 실패 77사례 전부 마감 | [1545](docs/testing/cpp-regression-final-1545-20261221.md) |
| 1547~1557 | 자기 서버 접속, 메타 검색 창, 전투 옵션·결과 창, 개인 요새 배포 제외, 번역·표시, NetstormHQ 안내 삭제 | [1557](docs/testing/cpp-final-package-1557-20261224.md) |
| 1558~1559 | elecpj 대조용 메타 추적 도구(시험 전용) | [사용법](docs/exe/cpp-meta-rig-trace-1558-20261224.md) |
| 1560~1568 | 3차: 서버 IP·포트 입력, `R.exe` 원격 수락 설정, 시작 경합, LAN 희생·랭크, 메시지 12~15([0.23](#mp-server-ip)) | [감사](docs/testing/cpp-stage3-audit-1568-20261224.md) |
| 1569~1573 | 20차 개선 AI와 배포, AI 자금 음수 근거([0.24](#ai-improvement-stage20)) | [1571](docs/exe/cpp-ai-improved-1571-20261224.md)·[1572](docs/exe/cpp-ai-improved-followup-1572-20261224.md) |
| 1574~1576 | VS2022(HJOW-X3D) 컴파일 오류 수정, 중단됐던 네 파일 마감 | [1576](docs/testing/cpp-resume-1576-20261226.md) |
| 1577 | AI의 스톰파워 부족 생산 차단과 업그레이드 중복 차감 제거([0.20](#ai-production-funds)) | [1577](docs/exe/cpp-ai-funds-1577-20261226.md) |
| 1578 | LAN 희생 기한, 제단에 화면 부품이 붙은 채 끝나는 희생, 붙잡힌 사제 해방([0.22](#lan-dais)) | [1578](docs/exe/cpp-restored-crash-bindings-1578-20261226.md) |
| 1579 | 로딩 문구 글자, 안내 창 위치, 메타맵 Esc 뒤 종료 | [1579](docs/exe/cpp-ui-followups-1579-20261226.md) |
| 1580 | 전체 회귀·ZIP·설치본 확인과 중단 인계 | [1580](docs/testing/cpp-resume-final-1580-20261226.md) |

<a id="next-cp"></a>

**다음 작업.** cpppj·공통에 등록된 자동 작업은 없다. 2026-12-26 goal에서 다음 세 단위를 완료했다. 기존 보류와 사용자 직접 확인은 유지한다.

- [x] **CM-DOC-1a / CP1581:** 한국어·영어·일본어 튜토리얼/API의 md·html판, 오프라인 링크·계약 대조.
- [x] **CM-DOC-1b / CP1582:** 튜토리얼 예제를 실제 cpppj 설치 저장소와 미션에서 실행·관측하고 결과를 기록.
- [x] **CM-DOC-2 / CP1583:** 세 언어 HTML 도움말과 원본 자산 기반 유닛 그림·설명, 링크/화면 검사.

아래는 개별 사용자 결정 뒤에만 착수한다.

- [ ] **CP-AIDEF-1 [보류 — 2026-12-24 사용자 답: "나중에 결정"] 방어·초반 경제 개선.** 20차 요구 범위 밖의 제안이다(다른 문서의 옛 이름은 CP-AI20-T2). 1-3·1-4와 1-5 한 시드는 기존·개선 전략 모두 이기지 못하는데, 원인은 방어 배치와 수집 우선순위다. 하기로 하면 우회 구간·연결 거점의 위협 평가와 시드·미션을 늘린 가중치 조정을 함께 다룬다. 원본과 더 멀어지고 어려움 이상이 더 어려워진다.
- [ ] **CP-LPRC-5 조각 회전 대체** — D11 보류([0.13](#long-press-right-click)).
- [ ] **D8 한국어 선명도 세 항목** — 보류([0.7](#korean-font-change)).
- [ ] **CD-R1~R4 CD 10.72 실행 복원** — D1 보류([세부 단위](#cd1072-resume)).

| 구분 | 현재 기준 |
| --- | --- |
| 제품·배포 | 제품 1579 / 11.01, ZIP 1580(2,138항목 전수, 설치본 메뉴·Options·QuickJS·1-5 실행 확인). 해시는 [0.5](#baseline-values) |
| 회귀 | 1580 기본 전체 CTest 5,567/5,567, 독립 제단 검사 1/1. 선택형 묶음과 GUI 전체를 새로 돌린 것은 아니다. |
| LAN | 상대 봇·재접속·서버 인수·추가 건설·기존 ID 복구·직접 IP 접속·희생·랭크까지 한 PC에서 확인했다. **D9: 전투 중 새 ID 참가는 추가하지 않는다.** dotnetpj 배포판은 cpppj의 `R.exe`를 동봉한다. [봇 안내](docs/testing/cpp-lan-opponent-guide.md)·[MOD LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md) |
| DN | 제품 2.478, 정기 회귀 2.471. 싱글플레이와 한 PC의 LAN 전투(cpppj·elecpj 교차 포함)까지 된다. 일본어 글꼴, AI 자금 세부 차이, 새 배포 ZIP 확인은 끝났다. 바로 할 일은 정기 전체 회귀다. 자연 완주·PC 두 대·Linux/Mac은 보지 않았다. [DN 재개 순서](LEFT_JOBS.dotnetpj.md#autonomous-order) |
| WB | E3026. 브라우저에서 플레이할 수 있고 고정 기준선의 이식 잔여는 0이다. 할 일은 공유 소스의 cpppj 1577·1579 후속([WB-CP1577·WB-CP1579-01](LEFT_JOBS.webpj.md#cpp-1577-1580)), 대응표 21행 판정(WB-PMAP-01), 차례가 된 정기 회귀(Node26)다. 그 밖은 사용자 확인이다. [WB 진행 순서](LEFT_JOBS.webpj.md#next) |
| EL | E3026. 싱글플레이·편집·LAN 전투·단독 서버가 Windows x64·Linux x64 ZIP에서 동작한다. 할 일은 다른 네트워크 참가자 받기([EL-RMT-01~06](LEFT_JOBS.webpj.md#el-remote-players)), 메타 안내 창 확인(EL-CP1579-01), 차례가 된 정기 회귀다. macOS·ARM64와 PC 두 대는 확인하지 않았다. [EL 진행판](LEFT_JOBS.webpj.md#elecpj) |
| 새 단위 착수 | 자동 플레이는 [AI 검사 안내](docs/testing/cpp-autoplay-test-guide.md)를 먼저 읽고 [도구](tools/cpp_campaign_autoplay.py)를 쓴다. CP 검증을 DN/WB/EL 검증으로 세지 않는다. |

**AGENTS 변경.** 마지막 변경은 2026-12-24 `edb9a3811`(20차)이며 현행 요구는 모두 이 문서와 두 인계에 등록돼 있다. **cpppj에서 options.cfg·진행·fort/english·LAN 패킷 형식을 바꾸면 webpj([3.6](LEFT_JOBS.webpj.md#cpp-delta))와 elecpj([7절](LEFT_JOBS.webpj.md#elecpj))에도 영향을 기록하고, 공통 복원 결함을 고치면 DN·WB/EL 대응 파일의 반영 여부를 각 인계에 등록한다([6절](#rules-ops) 11번).**

<a id="cpp-end-handoff"></a>

**다른 판본 전달.** 2026-12-23 지시로 이 목록에 모아 두었던 CP1547~1579 전달 사항은 2026-12-26 정리에서 두 인계 문서로 옮겼다. 전달 원문은 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580)의 같은 절에 있다.

| cpppj 단위 | dotnetpj | webpj·elecpj |
| --- | --- | --- |
| 1547~1572 | 반영됨([DN 4.2](LEFT_JOBS.dotnetpj.md#cpp-end-1580)). 1562 원격 수락은 `R.exe`를 동봉하므로 옮길 코드가 없다. | 1562 외에는 반영됨. 1562는 [EL-RMT](LEFT_JOBS.webpj.md#el-remote-players)가 맡는다. |
| 1577 AI 자금 | 정책은 2.450에 있고 세부가 다르다 → DN-CP1577-1 | 정책은 E2845~E2850에 있고 세부가 다르다 → WB-CP1577-01~04 |
| 1578 희생·제단·사제 해방 | 이미 같다 | 이미 같다 |
| 1579 로딩 글꼴·안내 창·지원 문구 | 안내 창은 같다. 로딩 글꼴과 지원 문구 → DN-CP1579-1 | 로딩 글꼴은 해당 없다. 지원 문구 → WB-CP1579-01, 메타 안내 창 → EL-CP1579-01 |
| 1576·1580 | 옮길 것 없음 | 옮길 것 없음 |

판정은 2026-12-26에 코드와 단위 문서를 대조한 것이며 실행 확인은 아니다. AI 자금에서 두 구현에 함께 남은 차이는 고정 관문(지갑 1,200 이상) 때문에 비용 800·1,000인 시설도 1,200이 있어야 업그레이드를 시작하는 것과, 자금이 모자란 비행 수집자가 난수·안내·소리를 그대로 쓰는 것이다.

<a id="user-requests-20261123"></a>

**사용자 추가 요구(2026-11-23, 1328~1330 — cpppj 완료).** 방향키 카메라 이동([계약](docs/exe/cpp-arrow-camera-1328-20261123.md)), ESC 게임 메뉴 한국어 점검([1329](docs/exe/cpp-esc-menu-korean-1329-20261123.md)), 정보 창의 11.01 Copyright([1330](docs/exe/cpp-about-copyright-1330-20261123.md)). 방향키는 글자 입력·채팅 커서와 조각 회전이 우선한다.

<a id="tutorial-next-condition"></a>

**튜토리얼 진행 조건 안내(2026-11-27 사용자 요구, TUT-1~5 완료 1371~1372).** 초기 미션 6개의 40단계에서 다음 진행 조건을 화면 오른쪽 아래에 **글자만** 보여 준다(배경·상자 없음, 튜토리얼에만 적용). 네 판본에 모두 넣었다. 후반의 포획·희생·승리 전환은 사용자 확인이다. [조건표](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[공통 계약](docs/tutorial-objectives-porting-20261127.md)·[DN](LEFT_JOBS.dotnetpj.md#tutorial-objective-port)·[WB](LEFT_JOBS.webpj.md#tutorial-objective-port)

<a id="decisions"></a>

### 0.2 사용자 결정/정보 대기

<a id="user-decisions-20261226"></a>

**2026-12-26 사용자 결정 4건.**

| 사용자 결정 | 적용 대상과 상태 |
| --- | --- |
| elecpj LAN 서버는 다른 네트워크의 참가자도 받는다. | elecpj. 구현 전이다. 작업은 [EL-RMT-01~08](LEFT_JOBS.webpj.md#el-remote-players)이다. 원격 허용의 기본값과 메인 메뉴 LAN 대기실까지 넓힐지는 사용자 말에 없어 그 작업에서 묻는다. cpppj `R.exe`의 기본값(같은 LAN만 수락, `rootAllowRemoteConnections=1`로 허용)은 바꾸지 않는다. |
| elecpj 메타맵 채팅 단추 아래 18픽셀 차이를 맞추는 일은 보류한다. | elecpj EL-9-89. 지시 전에는 착수하지 않는다. |
| 일본어 글꼴은 NotoSansJP를 사용해야 한다. | 네 판본 공통. 네 판본 모두 쓴다. dotnetpj는 2.475에서 바꿨다([DN-LANG-3](LEFT_JOBS.dotnetpj.md#dotnet-language-expansion)). 공통 기준은 [0.7](#japanese-font). |
| 영어·독일어 외 언어의 첫 실행 인트로를 영어 영상으로 대신할지는 일단 보류한다. | D14(아래 표). |

별도 지시 전에는 아래 현행 기준을 유지한다.

| ID | 항목 | 현행 기준 / 필요한 결정 |
| --- | --- | --- |
| D1 | CD10.72 범위·CD 정책 | **CD판 실행 복원은 보류**. 재개 시 메뉴+튜토리얼 최소 범위부터 권고하며 세부 단위는 [CD-R1~R4](#cd1072-resume)다. 로컬 `CDDir`+표시 파일로 확인하며 CD 삽입 대기·온라인 검증은 복구하지 않는다. 언어 확장의 선행 작업인 CD 번역 자료 조사·재사용 계획은 이 보류와 구별한다([2.2](#language-expansion)). |
| D2·D3 | 출력 프레임, 6개 언어 | 결정·구현 완료. 계약은 [0.9](#output-frame-quality)·[2.2](#language-expansion)다. |
| D4 | 알려진 버그12건 | NB28 설계 기준, NB01/06/13/14/19/21/25/26/27/32/33 재현 조건·올바른 동작이 필요하다. [건별 필요한 자료](docs/exe/cpp-known-bugs-status-20261111.md). |
| D5 | NB04·NB29 공식 | 현행 Even 구역 순서 섞기·6명 이후 인당 간헐천6개 증가 공식을 유지한다. 변경 목표가 주어질 때만 조정한다. |
| D6 | 스커미시 시작 섬 | 현행22개 모양 후보·사람 남쪽(소유자1)을 유지한다. 위치/모양 확장은 선택 사항이다. |
| D7 | QuickJS 모딩 | 네 판본 완료. 공개 API와 파일·네트워크·OS 비노출 경계를 유지한다. [0.10](#cpp-modding) |
| D8 | 한국어 글자 선명도(2026-11-23 기록, 일부 보류) | ① 전체화면 확대 방식: 현행 픽셀 중심 최근접 비정수 확대(`ScreenPresentation.cpp` `ScaleScreenPresentation`)를 유지할지, 정수 최근접 뒤 부드러운 축소(webpj `sharp`)나 8차 안티앨리어싱·FSR 경로와 묶을지. ② '고해상도 글자 층'(아래 0.7) 채택 여부와 글꼴(갈무리11 정수배 또는 Noto Sans KR 등 외곽선 글꼴; AGENTS.md 지정은 현재 갈무리11). ③ 한국어 큰 슬롯 배율을 webpj(제목 2배)와 맞출지. 이 세 가지는 결정 전 현행 유지. ①에는 DN의 전체화면 배율도 포함한다(DN은 정수 배율이라 1080p에서 1024×768이 1배, cpppj는 화면비 맞춤 — [DN 2.389](docs/dotnet-canon-2389-20261223.md)). **굵기는 2026-12-20 사용자 요청으로 한국어·일본어 모두 일반으로 확정했고 cpppj(CP-FONT-1)·dotnetpj(2.357)에 적용했다([0.18](#font-weight-normal)).** |
| D9 | 진행 중 LAN의 새 ID 참가 | **1380 사용자 결정 완료(2026-11-27): 원본대로 유지, 새 ID 중도 참가 기능은 추가하지 않는다.** 기존 ID의 저장 복구는1375 완료이며 현재 작업 범위를 확장하지 않는다. |
| D10 | Git 제외 산출물 복원 | 2026-12-03 새 체크아웃에 없던 `extracted/refined/` 등을 옛 위치에서 복사해 해결했다. 2026-12-26 현재 `extracted/refined/`와 Release 제품은 있고, 복사 원본이던 `I:` 드라이브는 연결돼 있지 않다. 같은 부재가 보이면 재디컴파일(`tools/ghidra/refine_all.ps1`)·재빌드로 먼저 확보한다. |
| D11 | 조각 회전 대체 | **cpppj·dotnetpj는 보류**, webpj·elecpj는 2026-12-22 오른쪽 아래 회전 버튼으로 적용(E2933). 터치에서는 조각을 든 상태의 오른쪽 클릭 회전을 할 수 없어 다른 방법이 필요하다. 후보는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11). 결정 통보 전에는 CP-LPRC-5·DN-LPRC-4에 착수하지 않는다. |
| D12 | AI 수송 유닛의 에너지 없는 배치(2026-12-10 결정) | **에너지 검사를 추가한다 — 네 판본 완료.** 원본 `00415920`에는 검사가 없어 원본과 의도적으로 달라진다. cpppj1461·webpj/elecpj E1878~E1879·dotnetpj 2.293. 규칙은 [공통 계약 6절](docs/user-reports-sendall-ai-energy-20261210.md). |
| D13 | 사용자 실제 폴더 부수 효과 | 2026-12-15 결정으로 정리 완료. 재발 방지는 [6절](#rules-ops) 12번이다. |
| <a id="d14-intro-language"></a>D14 | 첫 실행 인트로 영상의 언어(2026-12-26 등록) | **보류.** 원본 CD의 인트로 영상은 영어와 독일어뿐이다. 다른 네 언어로 처음 실행하면 영상 없이 다음 화면으로 넘어가며, 이 동작은 cpppj와 dotnetpj가 같다([DN 2.472](docs/dotnet-canon-2472-20261225.md)). 영어 영상으로 대신할지는 사용자가 다시 정한다. |

<a id="cd1072-resume"></a>

**D1 재개 시 세부 단위(2026-11-30 분할, 사용자 재개 지시 전 착수 금지).** C1 구동 원인·해결 방안과 C2 판본 게이트 목록은 [C1·C2](docs/exe/cpp-cd1072-startup-and-gates-20261111.md)에서 마쳤다. CD 로컬 자료/실행 옵션/기본 화면 크기/메시지 Gump/설정 CDDir/전투 옵션8바이트/Player 초기화 API는1302~1309, 미션 Start·AI 설정의 순수 몸체는1310까지다. 아래는 권고 최소 범위(메뉴+튜토리얼)인 C3·C5의 남은 순서이며 근거는 [보류 인계](docs/exe/cpp-cd1072-deferred-20261114.md)·[튜토리얼 설치 경계](docs/exe/cpp-cd1072-tutorial-integration-audit-20261114.md)다. 보류 인계의 미완성 `prepare.py`는 그대로 실행하지 않는다.

- [ ] **CD-R1 Tell(HTML) 창 CD판.** CD `HtmlWindowGump`(실제 크기0x11e8)·Factory 단일 Parse·Metadata7패턴·Fit 중심 계산을 복원하고 `RawMenuHtml.inc`의 PATCH 전제 게이트를 판본별로 나눈다. 완료 기준: CD 원문(`004c2210`~`004c3430`) 대조 집중 검사 통과, 10.78 Tell 창 상태/화면 대조 불변.
- [ ] **CD-R2 Player·Start/AI 실제 결선.** 1309 Player 초기화 API와1310 Start/AI 순수 몸체를 실제 CD Session에 연결하고 172바이트 Player 기록·Early 1 판정(`00410c60`)·단계 증가(`00410be0`)를 더한다. `00411570`은 지정 단계 이동이라 단계 증가로 쓰지 않는다. 완료 기준: 원문 대조 집중 검사 통과, 기존 PATCH fixture·호출자 불변.
- [ ] **CD-R3 CD 월드 설치.** SessionAssets·World에 CD 판본을 전달하고 CD 공장·Pop·Graph를 같은 공유 저장소에 연결한 뒤 Guide·Start를 켠다. 완료 기준: 도달 생성자를 원문 순서로 복원하고 Tutorial1 월드 조립이 명시 오류 없이 끝나는 집중 검사 통과.
- [ ] **CD-R4 실행 검증(C5).** `originalCD` 사본을 `--run <사본> --cd --window`로 실행해 메인 메뉴→튜토리얼 진입·대기를 확인한다. 완료 기준: 실제 실행 종료0·FATAL0, CD 삽입 대기/외부 접속 없음, originalCD 해시 불변, 10.78 관련 집중 검사 불변.
- 최소 범위 밖(CD 일반 전투·모든 미션·CD LAN 호환 C4)은 D1에서 따로 결정한다.

<a id="user-checks"></a>

### 0.3 사용자 확인 대기 — AI 실행 제외

| 영역 | 확인할 것 |
| --- | --- |
| 플레이·동일성 | 모든 시나리오 자연 완주, 사제 포획/희생·특정 적 공격·승리, 전체 화면/음향 동일성. |
| MP·LAN | 실제 LAN/Join/Test Battle·debugBurst·Outpost·희생 안내, 메타 맵 커서 깊이0 반례, 로비 섬 사제·거주 구역 표시, 공인 주소로의 직접 접속(WAN). AI는 한 PC에서 TCP 상대 봇(1364~1380), 직접 IP 접속·두 서버·희생·랭크 저장(1561~1568)까지 확인했다. [봇 안내](docs/testing/cpp-lan-opponent-guide.md) |
| 한국어 | 물리 IME·클립보드·본문 문장 교정. 좁은 창의 영문/한글 혼합 H2 제목 잘림은 근본 원인 미확정이다. |
| 일본어 | 물리 IME·클립보드·번역/라이선스 저작권 줄·화면 크기별 굵기. 가변 Noto Sans JP 기본 인스턴스는 Thin이다. |
| 알려진 버그 | NB03/05/09/10/11/18/19/22/23 및 NB34의 실제 LAN 교전·원격 HP 막대/피해 후 회복, 그 밖의 실제 조작·장시간·MP·교전 확인. 건별 조건은 [현황표](docs/exe/cpp-known-bugs-status-20261111.md)를 따른다. |
| 난이도·스커미시 | AI 속도 체감·게임 중 변경 반영, 금지 유닛의 AI 적용·동맹/전투/승패·유닛 이름·MP 규칙 섬 배치 체감. |
| 화면·설치 | 1390 기본/향상의 원본 기준 출력·2배 보간 육안 품질/소리 동기·실제 주사율 확인([0.9](#output-frame-quality)), 실물4K/FSR(1384의1920·2560·3840 폭 네 화면비 출력 포함)·활성 전체화면·다른 모니터/DPI·앱 전환·청취, 실제 Program Files/UAC·CD·Windows11/ARM. |
| 초기 미션 진행 안내 | 1372의40단계 안내 구현·초기6미션 진입·실제 F4 단계 변경/F8/미션 전환·이탈은 확인했다. 튜토리얼 후반 포획/희생·특정 적 공격·승리의 자연 진행은 사용자 직접 확인이다. |
| 미션 흐름·관전 | 실제 승리 창의 Next Missions 버튼 클릭(1320), 테스트 자동 플레이 관전 카메라의 희생 의식 중 제단 이동·전체 자연 플레이/원본 전략 동일성(1312·1326). |
| 모딩·MOD LAN | 실물 LAN(두 PC)의 MOD 구성 일치/불일치·기존 ID 복구, 물리 입력의 모드 관리 UI 사용, KO/EN 제작 안내 문장 검수. AI가 확인한 범위(1410 실제 GUI17회·1421~1428 로컬 TCP 봇·1429/1431 압축 해제본 실행)는 [0.10](#cpp-modding)·[1431](docs/exe/cpp-mod-author-guides-1431-20261130.md)에 있다. |
| 아이콘 | cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시([0.8](#exe-icon)). |
| 길게 눌러 오른쪽 클릭 | 실물 터치스크린·펜의 체감, Windows 터치/펜 '길게 눌러 오른쪽 클릭' 설정 켬/끔 조합([0.13](#long-press-right-click)). AI는 마우스 물리 입력24사례(1453~1456)만 확인했다. |
| 사제·제단 복원 후속 | CP1578의 실제 LAN 기한 전 EarlySacrifice 안내/기한 후 보상 메뉴, 메뉴/숫자가 붙은 자연 희생 종료와 붙잡힌 사제 자연 해방. 원문 결선·창 없는 실제 월드/Kernel4검사는 완료다. |
| <a id="user-checks-ai20"></a>20차 개선 AI | 어려움·아주 어려움을 사람이 상대할 때의 체감 난이도와 자연 완주, 자기 사제가 포획된 뒤 구출에 **성공**해 돌아오는 장면, 3-1 Breaking Through의 희생 의식 금지. AI는 1-1~1-5 두 시드 자동 플레이와 스커미시·설치본 실행, 구출 거점 발동(성공은 못 봄)까지 확인했다([1571](docs/exe/cpp-ai-improved-1571-20261224.md)·[1572](docs/exe/cpp-ai-improved-followup-1572-20261224.md)). |

<a id="stages"></a>

### 0.4 AGENTS 단계별 상태

1~15차와 20차의 cpppj 구현은 마감했다. 아래 '잔여'는 사용자 확인·보류뿐이다.

| 단계 | 상태 | 잔여 |
| --- | --- | --- |
| 1차 10.78 복원 | 완료(비MP 활성 범위). 승인된 의도적 차이: AI 배치 에너지 검사1461, 생산 덱24개 초과 최소2열1465, 최종 미션 엔딩1478, AI 자금 검사1577 | 자연 완주·전체 동일성은 사용자 확인 |
| 2차 Windows10/11 | 호환 구현 마감 | 다른 모니터/DPI·Windows11/ARM 실기 |
| 3차 LAN·Outpost·서버 주소 입력 | 완료(1363~1380·1411~1428·1446~1448·1500~1529·1560~1568). [감사](docs/testing/cpp-stage3-audit-1568-20261224.md) | 실물 LAN·WAN은 사용자 확인 |
| 4차 MCP·와이드 | 구현 마감, 1384에서 최대1280×720·800·960·1024로 변경(AGENTS `33aae129b`) | 구체적 누락 제보 시 재개 |
| 5차 사용자 홈·맵 목록 | 구현·읽기 전용 설치 확인, 최초 Edit 이관 로딩창·진행률1438~1440 완료([0.11](#edit-first-load)), 폴더 이동 뒤 Edit 장부 교정1472 | 실제 Program Files/UAC |
| 6차 한국어 | K1~K5·갈무리11 전환/상수 분리1322 완료 | 사람 검수·물리 입력·다른 DPI, 전체화면 글자 선명도는 D8 |
| 7차 오류·상세 로그 | 완료·1377 표시/Regular 문맥 보완18/18 | 던진 위치 스택 없음·ARM64 레지스터 미구현 |
| 8차 AA·FSR1.0 | 구현 마감, AA 기본OFF·FSR은1389에서 해상도별 자동ON/OFF·직접 선택 제거, 1384의 출력1920·2560·3840 폭(입력1280) | 실물4K·성능·물리 출력 |
| 9차 시나리오 편집 | S1~S4 완료 | 없음 |
| 10차 알려진 버그 | 34건 판정 마감, 멀티 버그 5건은 1518~1529에서 판정·수정 | D4·D5·사용자 확인 |
| 11차 난이도 | 5단계 완료1483~1493([0.17](#difficulty-system-change)) | 전투 체감·최종 미션 자연 승리는 사용자 확인 |
| 12차 스커미시 | 완료. 시작 섬 후보 교정1503~1504, 6개 언어 시작 표시1554 | D6·사용자 확인 |
| 13차 기타 언어 | 6개 언어 완료1362·1392~1394, 번역 교정1506~1508·1553~1554 | 사람 문장 교정·물리 입력 |
| 14차 QuickJS·모딩 | v0.18.0 정적 탑재·자체 검사·ARM64 교차 빌드 완료. CP-MOD-1~5 완료1396~1429(단일 플레이 API·관리·LAN·배포), 제작 안내1431([0.10](#cpp-modding)), MOD 공개 SP 사본 정규화1462 | ARM64 실기, 실물 LAN·문장 검수는 [0.3](#user-checks) |
| 15차 설정 초기화 | **1325 완료** | 없음. 집중6/6·실제GUI8경로, 초기화 후 정상 종료·최초 상태 재실행 및 맵/로그 보존 |
| 20차 개선 AI | 완료1571~1572·1577([0.24](#ai-improvement-stage20)) | 체감·구출 성공 장면은 [0.3](#user-checks-ai20), 방어·경제 제안은 CP-AIDEF-1 보류 |
| 후순위 | 출력 프레임 기본/향상·완성 화면2배 보간1390 구현/제품 검증, 배포1391 완료([CP-FR-1~4](#output-frame-quality)) | 물리 육안/청취 확인, CD 실행 복원 보류(D1) |

<a id="baseline-values"></a>

### 0.5 기준값

**현행 CP1579/ZIP1580:** Netstorm.exe SHA256 `bdab56b29af3140734597a1164d3c4cdfa20be633ce458f601b148515ee18039`, R.exe `f61c0d03b1864b0f16b39bc85212694a8f852ec83aed790c40d6fa758593b76d`(2026-12-26 작업 트리 실측). [상세](docs/testing/cpp-resume-final-1580-20261226.md)

| 항목 | 현재 기준 |
| --- | --- |
| 이전 배포 제품 | 1572(ZIP1572): Netstorm.exe `33813422c4e847ce21bb459b70689a3763f7e48d6f1ad4fd3e09b79f3a020f6c`, R.exe `c7a71455dbeecfafddbd59379ef8046fcd8364def3d20e94f27af78c769415a7`. 1571·1566과 그 앞 제품(1479~1555)의 해시는 각 근거 문서와 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580) 0.5절에 있다. |
| 실행·플레이 | 10.78 메뉴·미션·스커미시 플레이 가능. CD는 메뉴만 확인했고 튜토리얼/플레이 미완료다. 전체 원본 동일성은 미확정이다. |
| ZIP·전체 검사 | 최신은 1580이다. 전체 실행 관문은 **1327 M8**(제품1326)과 일본어 최종 관문1362, 그 뒤 배포별 확인 범위는 [3절](#final-gate)을 따른다. |
| 디컴파일 | Client 양판본2026-11-03·R전용2026-11-07, 모두 **HJOW-Athlon(192.168.0.94)**. 이후 원문 변경·재디컴파일 없음. [기록](docs/exe/cpp-decompilation-20261103.md). 결과 폴더 `extracted/refined/`는 2026-12-03 새 체크아웃에 없어 옛 위치에서 복원했고2026-12-20 정리1482에서 존재를 다시 확인했다([D10](#decisions)). |
| 보호 | AGENTS.md·originals·originalCD·기존 fixture·README 개요를 보존한다. 최근 CD 사본 실행 전후 originalCD 전체 해시는 불변이었다. 비교용 10.37 자료 `original1037/`은 사용자 커밋 `e1f4d1ba5`(2026-12-03)로 저장소에서 제거됐다. 저장된 fixture를 쓰는 시험은 영향이 없으나 10.37 오라클 재생성·비교 도구(`tools/decomp_*_oracle.py`의 `original1037` 명세, `tools/compare_original1037*.py`)는 자료 없이 다시 돌릴 수 없다. 분석 결과([10.37 비교](docs/exe/original1037-comparison.md))는 유지한다. |

<a id="first-run"></a>

### 0.6 최초 실행 상태 — cpppj1314·WB·DN(2.050) 완료

사용자 커밋 `4040c1029`로 `originals/d/options.cfg`·`originals/fullscreenStateFile.dat`가 제거됐다. **원래 처음 설치 시 없는 파일이므로 복원하지 않는다.** 기존 스크린샷의 완료 기록·옛 옵션을 기본값으로 삼지 않는다. 기준은 [원본 분석](docs/exe/original-first-run-20261116.md), 완료 근거는 [cpppj1314 구현·제품 화면·검증](docs/exe/cpp-first-run-1314-20261116.md)과 [analyzeManager1317](docs/exe/analyze-manager-first-run-1317-20261117.md)이다.

- **기준 동작.** Welcome(OK) → Welcome2(Play Early Missions / Main Menu) → 메뉴. Welcome2가 열릴 때 `welcomeGiven=1`을 저장하며 최초에는 Tips로 대체하지 않는다. Struggle For Freedom은 1번만 선택 가능하고 모두 체크가 없다. 자기 `Done*`는 체크, 직전 `Done*`는 해금이다(1번은 상수1). Options는 소리·음악·바람·가장자리 스크롤·Auto-Demo·시작 팁 ON, 스피커 교환 OFF, **효과음5·음악5**, 800×600·전체화면 요청이다. 원본 캡처용1024×768을 기본값으로 가져오지 않으며 기존 사용자 설정·진행(예: 음량3·2)은 초기화하지 않는다.
- [x] **cpppj1314·analyzeManager1317.** 빈 사용자 루트/무옵션 사본의 시작 안내·잠금·옵션과 저장/재실행·전체화면 재실행을 집중48건·제품GUI13회로 확인했다. analyzeManager는 없는 `options.cfg`의 관찰 사본에만 네 화면/경로 키를 만든다(단위114통과).
- [x] **WB 적용.** webpj E616에서 반영하고 Chromium 2/2로 확인했다. [webpj 최초 실행](docs/webpj-first-run-20261116.md)
- [x] **DN 적용**(2.050) 빈 사용자 홈의 시작창·잠금/체크·Options·저장/재실행을 실제 Game에서 확인했다. [DN 인계 0.2](LEFT_JOBS.dotnetpj.md#first-run)

<a id="korean-font-change"></a>

### 0.7 한국어·일본어 글꼴 — 한국어 갈무리11 네 판본 적용(cpppj1322), 일본어 Noto Sans JP 네 판본 적용, 선명도 D8은 보류

작은 게임 글씨에서 D2Coding이 깨져 보인다는 제보로 세 프로젝트 모두 갈무리11을 사용한다. 이 사용자 지시가 AGENTS.md의 이전 D2Coding 지정과 기존 유지/업그레이드 계획보다 우선했으며(현재 AGENTS.md도 갈무리11 지정) AGENTS.md는 수정하지 않는다.

| 대상 | 제공 파일과 상태 |
| --- | --- |
| cpppj | `fonts/Galmuri11Bitmap-Regular-2.40.4.ttf`·`fonts/Galmuri11Bitmap-Bold-2.40.4.ttf`(내부 family `Galmuri11Bitmap`)를 실행 파일 옆 `fonts/`에서 읽는다. GDI가 TTF를 등록하지 못해 `EmbeddedBitmapFont`로 외부 EBDT/EBLC를 직접 읽고, 굵은 파일에 없는 글자는 같은 일반 파일로 대체한다. 글꼴명·파일명은 `cpppj/assets/korean-font.json` → CMake 생성 상수(`kKoreanFontFamily` 등)로 파일 탐색·FontStore·배포 스크립트·ZIP 검사가 공유한다. **1322 완료**(관련47/47·실제GUI5회, 파일 바이트 내장0). [근거/화면](docs/exe/cpp-korean-galmuri-1322-20261117.md) |
| dotnetpj | 같은 두 TTF를 실행 파일 옆 `fonts/`로 배포한다(0.807). `EmbeddedBitmapFont` 판독기·혼합 판정(1.794~1.795)과 8비트 화면 출력·한국어 임무 본문(2.154·2.189~2.190)까지 마쳤다. 사람 눈의 작은 글씨 확인은 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#korean-font-change) |
| webpj | `fonts/Galmuri11.woff2`·`fonts/Galmuri11-Bold.woff2`를 `webpj/www/data/fonts/`로 복사해 FontFace에 등록한다. 굵기는 사용자 결정으로 보통체를 유지한다. elecpj는 같은 글꼴을 배포판 `fonts/`에서 읽고 일본어도 CDN 대신 로컬 Noto Sans JP를 쓴다(E1508, 2026-12-01 사용자 결정 D-EL-4·AGENTS `309ffd034`: 오프라인 실행을 위해 elecpj는 로컬 내장·CDN 대체는 webpj만). E1288에서 12px 설계 격자·4배 그리기 칸 평균으로 Canvas 번짐을 없애고 cpppj처럼 숫자·영문·공백을 원본 `.chfnt` 글리프로 그린다. [WB 인계](LEFT_JOBS.webpj.md#korean-font-change) · [E1288](docs/webpj-korean-glyph-grid-20261123.md) |
| 라이선스 | `fonts/Galmuri11-LICENSE.txt`를 각 배포판에 글꼴과 함께 포함한다. |

<a id="japanese-font"></a>

**일본어 글꼴 — Noto Sans JP(2026-12-26 사용자 결정, 네 판본 공통).** 사용 굵기는 일반(400)이다. 제공 파일 `fonts/NotoSansJP-VariableFont_wght.ttf`는 가변 글꼴이고 기본 인스턴스가 굵기 100(Thin)이라 400을 직접 골라야 한다. 글꼴은 실행 파일에 넣지 않고 외부 `fonts/`와 라이선스 `fonts/NotoSansJP-License.txt`로 배포한다(webpj는 Google Fonts CDN).

| 대상 | 상태 |
| --- | --- |
| cpppj | 적용됨. `ClientMain.cpp` `ApplyExtendedFontForLanguage`가 `KoreanResources.cpp` `FindJapaneseFontFile`로 찾은 파일을 등록하고, 시작 로딩 문구도 같은 글꼴을 쓴다(1579). |
| webpj·elecpj | 적용됨. webpj는 CDN, elecpj는 배포판 `fonts/`의 파일이다. |
| dotnetpj | 적용됨([2.475](docs/dotnet-canon-2475-20261226.md)). 실행 파일 옆 `fonts/`의 파일을 Windows GDI로 그리고 시작 로딩 문구도 같다. 배포 ZIP에서도 확인했다([2.477](docs/dotnet-canon-2477-20261226.md)). |

**WB E1288 점검의 cpppj 해당 여부(2026-11-23, 정적 대조·기존 화면 캡처, cpppj 실행 없음).** 사용자 지시로 기록만 한다([D8](#decisions)). webpj에서 고친 세 결함(11px 축소로 획 빠짐·SP 숫자 확대·Tutorial3 D1 그림 줄바꿈)은 cpppj에 없다: strike 비트맵을 정수배 복제하고(`EmbeddedBitmapFont`) Windows-1252 글자는 `EncodeBytes`→`.chfnt`로 그린다. [근거](docs/webpj-korean-glyph-grid-20261123.md)

- [ ] **전체화면 1px 획 불균일(D8 ①).** 1024×768을 1080p 등으로 픽셀 중심 최근접 비정수 확대(1.40625배, `ScreenPresentation.cpp:50` `ScaleScreenPresentation`)해 갈무리11의 1px 획·간격이 1~2px로 들쑥날쑥하다. 창 모드 1:1은 해당 없음. 완료 기준: D8에서 정한 방식으로 1080p 전체화면의 획 굵기가 고르고 기존 화면 대조 시험이 통과한다.
- [ ] **고해상도 글자 층(D8 ②, 제안).** `GumpTextDraw` 글리프 출력 훅에서 위치·코드·슬롯·색·잘림 영역과 그리기 전후 표면 픽셀을 기록하고, 표시 단계(`StretchDIBits`/`ScaleScreenPresentation`)에서 가려지지 않은 글자만 배경을 되돌린 뒤 GDI/DirectWrite로 출력 해상도 글자를 덧그린다. 논리 화면은 바뀌지 않아 대조 시험에 영향이 없고 8차 AA 옵션과 묶는 것이 자연스럽다. 완료 기준: 옵션 ON에서 한국어가 출력 해상도로 그려지고 OFF는 현행 화면과 같다.
- [ ] **webpj와의 차이(D8 ③).** 큰 슬롯 배율(cpppj strike ppem16 → 슬롯3 1배·슬롯4 3배, webpj 2배·4배)·한글 기준선(cpppj 칸 기준12줄이라 슬롯0에서 원본 기준선보다 1줄 아래, webpj 잉크 기준11줄)은 결정 대기다. 굵기 차이는 [CP-FONT-1](#font-weight-normal)에서 일반으로 맞춰 없어졌다. 완료 기준: 배율·기준선을 결정된 쪽으로 맞추거나 차이 유지 결정을 기록한다.

<a id="exe-icon"></a>

### 0.8 실행 파일 아이콘·favicon — cpppj1323·DN0.807·WB E894/E1446·EL E1523~E1524 적용, 탐색기 사람 확인 남음

사용자 커밋 `d047bf9a3`(cpppj·dotnetpj `Netstorm.exe`)과 `11b16b778`(webpj favicon)의 요구이며, 2026-12-01 AGENTS(`5920ad91b`)가 elecpj의 Windows `Netstorm.exe` 이름·아이콘과 favicon을 더했다. 기준은 원본 `originals/Netstorm.exe`(SHA-256 `a305414cfe0b9449…`)의 RT_GROUP_ICON **102(0x66)** 32×32·4bpp(탐색기 파일 아이콘)와 **144(0x90)** 16×16·4bpp, 언어1033이다. 원본 `R.exe`에는 아이콘이 없다. 두 이미지를 공통 [assets/Netstorm.ico](assets/Netstorm.ico)에 담았다. [추출 도구·SHA-256](docs/exe/cpp-exe-icon-1323-20261119.md)

| 대상 | 상태 |
| --- | --- |
| cpppj | `cpppj/src/app/ProductVersion.rc`에 102·144/1033을 지정하고, 창 아이콘은 `ClientMain.cpp`에서 게임 폴더의 원본 `Netstorm.exe`를 자료로 열어 같은 ID를 읽는다. Release PE 바이트 대조·Windows 추출 API·배포 `-DryRun` 통과(1323). |
| dotnetpj | 0.807에서 `Netstorm.Game`/`Netstorm.exe`의 `ApplicationIcon`으로 공통 ICO를 지정하고 EXE·ZIP의 두 원시 아이콘 바이트 일치를 확인했다. 창·작업 표시줄 아이콘은 2.050에서 붙였고 배포본 바이트를 2.327에서 다시 대조했다. 탐색기 사람 확인만 남았다. [DN 인계](LEFT_JOBS.dotnetpj.md#exe-icon) |
| webpj | E894에서 `webpj/www/favicon.ico`와 상대 경로 링크를 넣고 바이트 대조·Chromium HTTP 200·해독을 확인했다. **E1446(2026-11-27)에서 실제 Chrome 탭의 favicon 표시를 직접 시각 확인해 완료했다.** [WB favicon](docs/webpj-favicon-20261119.md)·[WB 인계](LEFT_JOBS.webpj.md#favicon) |
| elecpj | 2026-12-01 AGENTS 요구. E1523(EL-11a) 패키지의 Windows `Netstorm.exe`는 공통 [assets/Netstorm.ico](assets/Netstorm.ico)로 만들고 32·16 프레임을 PE `RT_ICON`과 바이트 대조한다. E1524(EL-11e)에서 `elecpj/app/favicon.ico`(공통 ICO·webpj favicon과 같은 SHA-256)와 `BrowserWindow.icon`을 연결해 실제 Windows 패키지 창의 `WM_GETICON` 16·32픽셀이 원본과 차이0임을 확인했다. Windows x64·ARM64 ZIP 스크립트는 E1525다(ARM64 실기 미확인). [아이콘](docs/elecpj-icons-20261201.md)·[패키징](docs/elecpj-packaging-20261201.md)·[WB 7절](LEFT_JOBS.webpj.md#elecpj) |

- [ ] **사용자 확인.** cpppj 배포 ZIP 압축 해제본의 탐색기 아이콘 표시를 확인한다(0.3).

<a id="output-frame-quality"></a>

### 0.9 출력 프레임 — 기본/향상 공통 계약(2026-11-29 사용자 결정)

**네 판본 반영 완료 — CP1390·배포1391, WB E1503(elecpj 공유, 기본만·향상 잠금), DN 2.317.** CP는 관련439검사·실제 메뉴/미션/영상/표시 전환·기준 상태/화면 대조와 ZIP1391 검증을 마쳤다([1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)·[E1503](docs/webpj-frame-output-basic-20261129.md)·[DN 2.317](docs/dotnet-canon-2317-20261219.md)). 이 사용자 결정이 AGENTS.md의 이전60/120 목표와 F1~F5를 대체하며 AGENTS.md는 수정하지 않는다. DN의 향상 보간 확인 범위는 [DN 인계](LEFT_JOBS.dotnetpj.md#dotnet-output-frame-quality)를 따른다.

| 설정 | cpppj·dotnetpj | webpj |
| --- | --- | --- |
| **기본** | **기본값. 원본 게임 10.78의 대상별 출력·애니메이션 동작을 따른다.** 현행 cpppj의 화면을 그대로 유지하는 의미가 아니다. | **유일하게 사용할 수 있는 설정·기본값.** 같은 원본 기준을 브라우저 표시 환경에 적용한다. |
| **향상** | 원본 기준의 **모든 동적 출력 프레임 수를 2배로 늘리고 보간을 적용**한다. 기존 프레임 사이의 중간 시각을 보간하여 전체 재생 시간과 동작 속도는 유지한다. | 메뉴에 선택지를 표시하되 **잠긴 상태로 선택 불가**다. 실제 동작과 저장된 유효값은 기본만 허용한다. |

- **숫자 상한 선택 제거.** 메인 Options·게임 중 Options와 해당 보조 경로의 60/75/120 FPS 및 임의 숫자 상한 조절을 위 두 선택지로 교체한다. 원본의 내부 `maxFPS` 기본75는 원본 동작을 설명하는 값이며 사용자에게 고르는 FPS 항목으로 제공하지 않는다. 내부 표시 일정과 필요한 대기는 모드에 맞춰 관리하며 화면 상한을 무제한으로 푸는 요구로 해석하지 않는다.
- **원본 기준 확보.** 원본은 대상마다 그림 장수·교체 주기·이동 계산 방식이 다르다. 영상의 간헐천 약24회/초·회오리/연기 약12회/초는 관측 예이며 모든 대상을 24/12 또는 하나의 FPS로 고정하는 규칙이 아니다. 기본의 타이머·이동·출력은 원본 코드와 해당 관측을 대조한다. [원본 루프](docs/exe/main-loop.md)·[영상 측정](docs/videos/animation-timing.md)
- **모든 출력 적용.** 이동·스프라이트·건물·투사체·연기/불/폭발 등 효과·지형/팔레트·구름·카메라·메뉴/UI·커서·영상 등 게임의 동적 출력 경로를 목록화하여 기본/향상을 적용한다. 일부 비행체나 좌표만 처리하고 전체 완료로 세지 않는다. 정지 요소는 원래 모양을 유지한다.
- **표시와 게임 진행 분리.** 향상의 중간 프레임에서는 원본 논리 갱신을 추가 실행하지 않는다. 공격/판정·AI·이동 속도·난수 소비·네트워크·저장·음향/영상 재생 시간은 기본과 동일하게 유지한다. 그림을 두 번 반복하는 것으로 보간을 대신하지 않으며, 위치 보간과 스프라이트 그림 변화 보간을 각각 확인한다.
- **설정 이행.** 새 설정이 없거나 유효하지 않으면 기본이다. 옛 `maxFPS`·`Patch1101.SetFrameRate(...)` 및 일반 설정/실행 인자 경로가 숫자 상한 선택을 되살리거나 향상으로 암묵 전환하지 않도록 이행한다. webpj는 설정 불러오기·localStorage·직접 명령으로 향상을 우회 선택할 수도 없어야 한다. 검사 전용 고정 시각·프레임 수 제한은 제품의 FPS 선택과 구별한다.
- **표시 한계와 검증.** 향상의 생성 표본은 원본 각 대상의 2배를 기준으로 하며, 모니터 주사율·브라우저 표시 기회·처리 성능에 따른 실제 표시 횟수는 별도로 기록한다. 이 한계를 이유로 일부 출력 경로를 보간 대상에서 임의 제외하지 않는다. 메뉴/저장·재실행·모드 전환·일시정지/재개·생성/삭제·방향/상태 전환·장면 변경과 화면비·AA/FSR 조합을 확인한다.

**cpppj 작업 단위 CP-FR-1~4는 모두 완료했다(1390 구현/제품 검증, 1391 배포).** 메뉴·설정 교체, 원본 기준·표시 분리, 전체 출력2배 보간, 통합 검증·배포의 단위별 완료 기준은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 0.9절에 있다. 옛60/120 검사 결과를 새 모드 완료 근거로 세지 않으며 물리 환경의 육안/청취는 [0.3](#user-checks) 사용자 확인이다.

<a id="cpp-modding"></a>

### 0.10 14차 모딩 — CP-MOD-1~5 완료(2026-11-29 사용자 결정)

**CP-MOD-1~5 전체 완료(1396~1429), 후속 DN 계획 동기화1430·MOD 제작 안내/배포1431 완료.** 2026-11-29 결정으로 DN의 [MOD-1~5](LEFT_JOBS.dotnetpj.md#dotnet-modding)를 cpppj에도 적용했다. 이 결정은 D7의 추가 연동 보류와 2026-11-23/28 기록의 cpppj 모딩 제외를 대체한다. 엔진 탑재1301과 WB 계약 E1470/기준 구현 E1471~E1484는 재사용 근거다. 세부 단위(2a~5c)별 완료 기준·체크와 진행 문장은 [상세 계획](docs/exe/cpp-modding-plan-20261129.md)과 [1431 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431) 0.10절에 있다.

**단위별 범위·근거.** CP-MOD-1 공통 계약(WB API v0.1.0 채택, 공개 root10·명령7·사건4와 오류/키/한도 JSON 일치, [1396](docs/exe/cpp-modding-1396-20261129.md)) → CP-MOD-2 실행 수명(기존 v0.18.0 엔진 재사용, 모드별 runtime/context·16MiB/JS 스택256KiB/1000ms 한도·오류 격리, [1397](docs/exe/cpp-modding-1397-20261129.md)) → CP-MOD-3 로더·shim(검증된 정적 ES 모듈·고정 Acorn8.19.0·경로 탈출 거절, 시간/난수/eval/비동기 차단·공통 RNG/JS 수학, 1398~1402) → CP-MOD-4 게임 API(조회 사본·네 사건·공통7명령→원본39유효칸 입력 FIFO, 1403~1407) → CP-MOD-5a 관리(Options 목록/가져오기/켜기·끄기/교체/삭제·Reset All, 1408~1410·[도구](docs/testing/cpp-mod-management-guide.md)) → CP-MOD-5b LAN(구성 해시·입장 장벽·게임 TCP 정책·기존 ID 복구·실제 TCP 봇 관문, 1411~1428·[공통 LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)) → CP-MOD-5c 배포(ZIP1429 2,133항목, [1429](docs/exe/cpp-mod-distribution-1429-20261130.md)). 단위별 근거 링크 표 전체는 [1448 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448) 0.10절에 있다.

- **유지할 경계.** 공개 API와 기존 입력 의미만 노출하고 파일/네트워크/OS·quickjs-libc·임의 평가는 노출하지 않는다([4.1](#contracts)). 모드 난수와 게임 난수를 분리한다. 새 ID 중도 참가·물리 LAN·자연 플레이로 검증 범위를 넓히지 않는다(D9·[0.3](#user-checks)).
- **보조 도구 사용법.** [패킷 실행 계수](docs/testing/cpp-packet-execution-guide.md)·[로비 불일치](docs/testing/cpp-mod-mismatch-lobby-guide.md)·[복구 불일치](docs/testing/cpp-mod-mismatch-recovery-guide.md). 1416~1420·1422의 원문 경계와 최초 실패는 각 단위 근거에 있다.

<a id="cpp-mod-post"></a>

**CP-MOD-5 직후 후속(2026-11-30 사용자 요청) — 완료.** CP-POST-MOD-1 DN 모딩 계획 동기화1430([DN MOD-1~5](LEFT_JOBS.dotnetpj.md#dotnet-modding)·[CPP→DN 대응표](docs/dotnet-modding-port-plan-20261130.md), DN 코드/실행 없음)과 CP-POST-MOD-2 MOD 제작자용 [한국어](docs/modding/mod-development.ko.md)/[English](docs/modding/mod-development.en.md) 안내·예제 동봉 ZIP1431(한글 경로 사본 hello 예제 실제 VM/세션·tick 로그·종료0, [근거](docs/exe/cpp-mod-author-guides-1431-20261130.md)·[감사](cpppj/mod-author-guides-1431.json))을 마쳤다.

<a id="edit-first-load"></a>

### 0.11 최초 Edit 목록 이관 로딩창 — CP·DN·EL 공통(2026-12-02 사용자 요청, 세 판본 완료)

최초 Edit 진입이 설치 폴더의 맵을 사용자 `CustomMaps`로 옮기는 동안 캠페인 로딩창(` (n%)` 포함)을 띄운다(CP-EDLOAD-1~3, 1438~1440). 이관이 필요 없는 재진입에는 띄우지 않는다. [공통 계약](docs/exe/cpp-edit-loading-1440-20261202.md)·[EL](LEFT_JOBS.webpj.md#el-edit-first-load)·[DN](LEFT_JOBS.dotnetpj.md#edit-first-load)

<a id="lan-udp-reuse"></a>

### 0.12 LAN 서버 UDP 포트 공유 — CP·DN·EL 공통(2026-12-04 사용자 결정, 완료)

`R.exe`의 UDP 소켓은 첫 bind부터 포트를 공유한다(`SO_REUSEADDR`, CP-UDPREUSE-1~2, 1446~1447). 원본은 첫 bind가 실패한 뒤에만 공유해서, Windows 10/11에서 R을 먼저 띄우면 같은 PC의 서버 찾기가 실패했다. 승인된 의도적 차이이며 TCP와 오류 보고는 원문 그대로다. [1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)

- 뒤이어 찾은 세 결함도 고쳤다: 다중 어댑터 PC의 자기 서버 로그인 멈춤은 루프백 접속으로(CP-UDPREUSE-3, [1547](docs/testing/cpp-local-self-connect-1547-20261223.md)), 검색 진행 창 미표시(CP-UDPREUSE-4, [1548](docs/testing/cpp-search-progress-1548-20261223.md)), 메타 링에서 master가 사라질 때의 종료(CP-METARING-1, [1549](docs/testing/cpp-meta-master-loss-1549-20261223.md)).
- 다른 판본은 EL E1721·E2986·E2993, DN 2.265·2.405~2.407에서 같은 내용을 처리했다.

<a id="long-press-right-click"></a>

### 0.13 길게 눌러 오른쪽 클릭 — CP·DN·WB·EL 공통(2026-12-06 사용자 요청, CP-LPRC-1~4 완료1450~1456)

**사용자 요청(2026-12-06).** 마우스 오른쪽 버튼을 쓸 수 없는 환경(터치스크린, 제스처 지원 브라우저 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 선택 기능이지만 기본 켜짐이며, 기준은 기본1.5초이고 0.5초 단위로 **1.0~3.0초**에서 고른다. 설정은 **메인 메뉴 Options에만** 둔다. 대상은 오른쪽 클릭이 가능한 모든 대상으로 ① 월드(편집·메타맵 포함) 객체(유닛·사제·신전·워크샾·제단·다리·거주 구역·에지 팜(섬 가장자리 풀숲, 정보 창 `Edge Farm`)·간헐천·스톰 크리스탈·비석 등) ② UI 오른쪽 클릭(버튼 도움말·생산 메뉴 아이콘 정보 등)이다. ③ 조각을 든 상태의 오른쪽 클릭 회전은 변환하지 않으며, 그 대체 방안은 사용자가 나중에 결정해 알려 줄 때까지 보류한다([D11](#decisions)). 네 판본이 따를 규칙·대응 위치·회전 후보는 [공통 계약](docs/long-press-right-click-20261206.md)에 있고, cpppj가 먼저 구현해 확정값(2.4~2.7절)으로 그 문서를 갱신했다(1450~1456).

- **핵심 규칙.** 원본은 월드 객체를 왼쪽으로 누르는 즉시 선택·이동·편집 취득을 실행하고(`UserInput.cpp:71~99`), 그 뒤의 오른쪽 누름은 선택 모드에서 객체 메뉴 대신 선택 해제가 된다(`UserInput.cpp:65`). 그래서 기능이 켜져 있고 조각을 들지 않은 상태에서 오른쪽 대상 위를 왼쪽으로 누르면 그 누름을 보류한다. 기준 시간 전에 떼면 보류한 왼쪽 누름과 뗌을 넣고, 이동 허용치를 넘거나 다른 버튼·창 비활성이 생기면 보류한 왼쪽 누름을 즉시 넣는다. 기준 시간에 닿으면 같은 좌표·수정 키의 오른쪽 누름과 뗌을 넣고 뒤의 왼쪽 뗌을 삼킨다. 대상 위 왼쪽 동작이 뗄 때로 늦어지는 것은 사용자가 수용했다(끄면 원본처럼 즉시 동작). 물리 입력에만 적용하고 MOD·스크립트·MCP 합성 입력은 바꾸지 않는다.
- **cpppj 구현 위치(1450~1456).** 순수 판정·설정 `cpppj/src/client/LongPressRightClick.h/.cpp`, 물리 입력 변환·폴링 `ClientMain.cpp`, 메타 `ClientMetaPointerInput.cpp`, UI 대상 `RawButtonControls`·`InventoryItemGump`·`RawProductionControls`·`ScrollingTextGumpWidgets`·`RawMenuControls`, 메인 Options `RawGameMenus.cpp`·`UberGump.cpp`. 등록 시점의 원본 대응 위치(월드 `UserInput.cpp:64~70`·조각 `RawCampaignCursor.cpp:178~185` 등)는 [공통 계약 3절](docs/long-press-right-click-20261206.md), 확정값은 2.4~2.7절에 있다.
- [x] **CP-LPRC-1~4(1450~1456).** 판정 계약, 메인 Options 설정(`longPressRightClick`·`longPressRightClickMs`), 입력 변환, 마우스 물리 입력 24사례 확인. [공통 계약 2.4~2.7절](docs/long-press-right-click-20261206.md)·[1456](docs/exe/cpp-long-press-meta-1456-20261207.md)
- [ ] **CP-LPRC-5 조각 회전 대체(D11 보류 — 사용자 결정 통보 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)이다: 터치만으로 회전 가능, 오른쪽 클릭·←/→ 원본 회전과 `rotmode` 방향 유지, 회전 뒤 배치 결과 동일.
- 다른 판본의 남은 확인(실제 터치 등)은 [DN](LEFT_JOBS.dotnetpj.md#long-press-right-click)·[WB 0.10](LEFT_JOBS.webpj.md#long-press-right-click)을 따른다.

<a id="user-reports-20261210"></a>

### 0.14 사용자 제보 점검 — 전체 보내기·AI 에너지·MOD SP 사본(네 판본 완료)

2026-12-10 제보다. ① webpj의 "전체 보내기" 무동작은 웹 이식 결함이었고 cpppj에서는 재현되지 않았다(1458). ② 적 AI가 에너지가 부족한 곳에 짓는 것은 원본에도 있는 재검사 누락이며, 사용자 승인으로 원본과 다르게 막았다(1460~1461, D12). ③ 모드에 공개하는 SP 사본을 정수로 바꿨다(1462). 원본과 같은 동작이면 임의로 고치지 않고 사용자에게 묻는다. [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)

<a id="final-campaign-ending"></a>

### 0.15 최종 미션 승리 후 엔딩 — 네 판본 공통(2026-12-18 CP1474 사용자 결정 반영)

**11.01 확정 요구 — 네 판본 구현 완료.** 사용자가 **10.78과 달라도 `Final Confrontation 승리 → 승리 메시지 확인 → 게임 화면 전체 엔딩 → 엔딩 종료 → 메인 메뉴`를 적용**하기로 결정했다(승인된 의도적 차이). 메시지 확인 전에 엔딩을 열거나 엔딩이 끝나기 전에 메인 메뉴를 표시하지 않고, 완료 저장을 보존하며, 해당 승리당 한 번만 호출한다. 일반 미션·실패·중단·재시작·스커미시/LAN에서는 호출하지 않는다. 원본의 실제 연출은 미확정이고 구현 선행 조건이 아니다. [공통 결정](docs/final-campaign-ending-1473-20261218.md)·[네 판본 계약](docs/final-campaign-ending-1101-contract.md)

- [x] **CP-END-1~3(1476~1478).** 계약 확정 → 제품 연결(집중17/17) → 영어/한국어×세 화면비 실제6화면·재시작6회·전체 픽셀 일치. 자연 최종 승리는 [0.3](#user-checks) 사용자 확인이다. [1477](docs/exe/cpp-final-ending-1477-20261218.md)·[1478](docs/exe/cpp-final-ending-1478-20261218.md)
- **다른 판본:** WB-END·EL-END는 E2797~E2799에서 완료([WB](LEFT_JOBS.webpj.md#final-campaign-ending)). DN: 2.284에서 구현했고 자연 완주 확인(DN-END-03)만 남았다 ([DN](LEFT_JOBS.dotnetpj.md#final-campaign-ending))

<a id="multiplayer-cancel-return"></a>

### 0.16 멀티플레이어 선택 화면 취소 시 메인 메뉴 복귀(CP1475 등록, 2026-12-18 사용자 제보)

**cpppj CP1479~1480·elecpj E2796·dotnetpj 2.334 완료.** 메인 메뉴 → Multiplayer → 프로토콜·플레이어 프로필 선택 화면에서 Cancel을 누르면 선택 창만 사라지고 메인 메뉴가 돌아오지 않던 제보다(webpj는 멀티플레이어가 없어 제외). 최상위 Cancel이 빈 창만 예약하던 것을 정상 메인 메뉴 상태(State3) 복귀로 바꿨다. 이름·주소·프로필 하위 입력창의 개별 취소와 연결 뒤 대기실 취소는 그대로다.

- [x] **CP-MPCANCEL-1 취소 복귀 수정(1479).** 집중226/226·실제 복귀. [근거](docs/exe/cpp-multiplayer-cancel-1479-20261218.md)
- [x] **CP-MPCANCEL-2 실제 복귀·재진입 검증(1480).** 영어/한국어 각 세 차례 왕복·Campaign/Options·하위 취소·로컬 호스트 대기실·종료0. [결과](docs/exe/cpp-multiplayer-cancel-1480-20261218.md)
- **다른 판본:** [DN-MPCANCEL-01·02](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return)·[EL-9-66·67](LEFT_JOBS.webpj.md#multiplayer-cancel-return).

<a id="difficulty-system-change"></a>

### 0.17 난이도 체계 — 네 판본 공통 규칙(2026-12-20 사용자 요청, cpppj 완료1483~1493)

| 난이도 | 적 AI 컨트롤 주기 | 채취 유닛 수 | 간헐천 기본 최대 SP | 적 AI 시작 SP 가산 |
| --- | --- | --- | --- | --- |
| 아주 쉬움 | 4배 | 1/2, 최소 1 | 4000 | 0 |
| 쉬움 | 2배 | 2/3, 최소 1 | 3000 | 0 |
| 보통(기본값) | 현행 | 현행 | 3000 | 0 |
| 어려움 | 현행 | 현행 + 1 | 2000 | +1000 |
| 아주 어려움 | 1/2(2배 빠름) | 현행 + 1 | 2000 | +2000 |

- **숨김·해금.** 최초에는 쉬움·보통·어려움만 선택 목록에 표시한다. `Final Confrontation`을 **보통 또는 어려움**으로 한 번이라도 클리어하면 아주 어려움을 해금한다. `The War Begins!`·`Master of Whirligigs`·`Save the Islands!` 중 하나를 **쉬움 또는 보통**으로 플레이해 패배하면 아주 쉬움을 해금한다. 두 해금은 영구 저장하되 Reset All에서 함께 초기화한다.
- **채취 유닛 수·간헐천.** 정수 처리와 저장 형식은 네 판본이 같다(네이티브 `options.cfg`, 웹 localStorage). 해금 조건 미충족·다른 난이도·중단을 승리나 패배로 세지 않는다.
- **완료 범위(CP-DIFF-1~3).** 계산·선택 화면·해금·저장·초기화·스커미시 AI별 선택과, 아주 쉬움 해금의 실제 1-3 패배·재시작까지 확인했다. 최종 미션 자연 승리로 아주 어려움이 풀리는 장면은 사용자 확인이다. [해금](docs/exe/cpp-difficulty-unlock-save-1490-20261221.md)·[선택 화면](docs/exe/cpp-difficulty-menu-unlocks-1491-20261221.md)·[간헐천](docs/exe/cpp-difficulty-geyser-capacity-1489-20261221.md)
- 다른 판본: [DN](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)·[WB/EL](LEFT_JOBS.webpj.md#difficulty-system-change)도 적용했다.

<a id="font-weight-normal"></a>

### 0.18 한국어·일본어 글꼴 일반 굵기(2026-12-20 사용자 요청, 완료)

한국어·일본어를 고르면 모든 슬롯과 스타일에서 글꼴 굵기를 일반(400)으로 쓴다(CP-FONT-1, [1494](docs/exe/cpp-cjk-font-weight-1494-20261221.md)·[1495](docs/exe/cpp-cjk-regular-latin-1495-20261221.md)). 다른 언어는 바꾸지 않는다. dotnetpj는 2.357에서 적용했고 webpj·elecpj는 원래 일반 굵기다.

<a id="unit-production-cost-change"></a>

### 0.19 특정 유닛의 생산 비용(2026-12-21 사용자 요청, 네 판본 완료)

| 유닛 | 기존 생산 비용 | 변경 생산 비용 |
| --- | --- | --- |
| Sun disc Thrower | 300 SP | **200 SP** |
| Stone Tower | 400 SP | **300 SP** |

원본 자료·CD·분석용 로더는 그대로 두고 11.01 제품의 TYPE 비용에만 적용한다(CP-COST-1, 1496~1497). 비용은 클론 TYPE 파일에서 관리한다([1525](docs/testing/cpp-unit-cost-resources-1525-20261221.md)). AI가 이 비용으로 생산하는 경계는 1577에서 확인했다.

<a id="ai-production-funds"></a>

### 0.20 AI의 스톰파워 부족 생산 차단 — 네 판본 공통(2026-12-24 사용자 지시, cpppj 완료1577)

**사용자 지시: "인공지능이라 해도 생산에 필요한 스톰파워가 부족하면 생산하지 못하게 막아야 한다. cpppj·dotnetpj·elecpj·webpj 모두 해당한다."** 적·동맹·시험용 아군 AI 모두, 유닛 배치와 시설 업그레이드 모두에 적용한다. 원본과 의도적으로 다른 11.01 규칙이다.

- **네 판본이 지킬 계약.** ① 요청·최종 배치·업그레이드 수신에서 현재 자기 지갑과 유효 비용을 검사해 부족하면 거절한다. ② 업그레이드 비용은 수신 때 한 번만 뺀다. ③ 완료 통지와 화면 표시 SP 동기화에서 다시 빼지 않는다. ④ 비용과 지갑이 정확히 같으면 생산할 수 있다.
- **결과.** 1-5에서 지갑이 −1300까지 내려가던 원인(완료 때 재청구, 표시 SP 동기화의 중복 차감)을 없앴다. 실제 자동 플레이 5회의 지갑 표본 4,229개에 음수가 없다. [1577](docs/exe/cpp-ai-funds-1577-20261226.md)·[발생 내역 1573](docs/exe/cpp-ai-negative-sp-evidence-1573-20261224.md)
- **다른 판본.** [DN-AIPROD-1](LEFT_JOBS.dotnetpj.md#ai-production-funds)·[WB/EL](LEFT_JOBS.webpj.md#ai-production-funds).

<a id="dist-scripts-20261223"></a>

### 0.21 판본별 배포 스크립트(2026-12-23 AGENTS `d606a6e16`, 완료)

cpppj에는 새 요구가 없었다. dotnetpj 소스 배포판([2.395](docs/dotnet-canon-2395-20261223.md)), webpj 배포 ZIP(E2941), elecpj 소스 배포판(E2942) 스크립트를 모두 만들었다([DN](LEFT_JOBS.dotnetpj.md#dist-scripts-20261223)·[WB/EL](LEFT_JOBS.webpj.md#dist-scripts-20261223)). 루트 `package-source.bat`는 네 서브프로젝트를 함께 배치하는 별도 도구다([사용법](docs/source-distribution.md)).

<a id="lan-dais"></a>

### 0.22 LAN 희생과 제단 — 네 판본 공통(cpppj 완료1564~1565·1578)

LAN 전투에서 사제를 바치거나 풀어 줄 때 종료되거나 보상이 빠지던 복원 누락을 고쳤다. 자연 플레이에서의 확인은 [0.3](#user-checks)의 '사제·제단 복원 후속'이다.

- [x] **CM-DAIS-MP-1~2 희생 안내·랭크·기술 보상.** cpppj 1564~1565, DN 2.460, elecpj E3018이 실제 한 PC LAN 희생까지 확인했다. [판정](docs/exe/cpp-dais-multiplayer-1564-20261224.md)·[실행](docs/testing/cpp-lan-sacrifice-1565-20261224.md)
- [x] **CP-DAIS-EARLY-1 희생 제한 시간(1578).** 기한 전에는 안내만 하고 기한 뒤에 바칠 수 있다. 창 없는 검사로 확인했다. [1578](docs/exe/cpp-restored-crash-bindings-1578-20261226.md)
- [x] <a id="cp-daisform-1"></a>**CP-DAISFORM-1 제단에 메뉴·비용 숫자가 붙은 채 끝나는 희생(1578).** 원본처럼 처리 대상이 아닌 부품을 건너뛴다. DN 2.472, webpj·elecpj E3024와 같다.
- [x] **붙잡힌 사제의 해방(1578).** 원래 칸이 비어 있지 않을 때 종료되던 배치 장치 누락을 연결했다. DN 2.468과 같다.

<a id="mp-server-ip"></a>
### 0.23 멀티플레이어 서버 접속 IP 주소·포트 입력(AGENTS 3차, cpppj 완료1560~1568)

로컬 네트워크가 아닌 멀티플레이어 서버에도 `IPv4[:포트]`를 입력해 접속한다(CP-MPIP-1~3). 포트를 생략하면 `rootServerBasePort`를 쓰고 마지막 주소는 `options.cfg`의 `multiplayerServerAddress`에 저장한다. 기존 UDP 검색은 그대로 두며, 실패하거나 15초 동안 응답이 없으면 안내 뒤 돌아온다. [접속](docs/testing/cpp-direct-server-1561-20261224.md)·[감사](docs/testing/cpp-stage3-audit-1568-20261224.md)

- **서버의 원격 수락.** cpppj `R.exe`는 `rootAllowRemoteConnections=1`일 때만 다른 네트워크의 참가자를 받는다(기본 0, [1562](docs/exe/cpp-remote-root-server-1562-20261224.md)). elecpj 서버는 2026-12-26 결정으로 다른 네트워크 참가자도 받는다([0.2](#user-decisions-20261226)).
- **다른 판본.** DN 2.439([DN-MPIP-1](LEFT_JOBS.dotnetpj.md#mp-server-ip))와 elecpj E3007([EL-MPIP-1](LEFT_JOBS.webpj.md#mp-server-ip))이 같은 화면·옵션 키로 넣었다. 실물 WAN은 사용자 확인이다.

<a id="ai-improvement-stage20"></a>

### 0.24 20차 — 전략적인 컴퓨터 AI 개선(2026-12-24 사용자 요청, cpppj 완료1569~1572)

기존 AI는 그대로 두고, 어려움·아주 어려움의 적 AI와 시험용 자동 플레이의 아군 AI가 새 전략(`Improved20`)을 쓴다. 데모·편집·LAN·일반 동맹은 기존 AI다.

- **사용자 요구.** ① 지금 공격할 수 있는 적이 있어도 더 유리한 위치로 다리를 놓아 전진한다. ② 이미 충분히 공격하고 있는 표적에 시설을 더 짓는 일은 낮게 평가한다. ③ 워크샾·신전·사제에 높은 가치를 주되 손실이 크면 무리하지 않는다. ④ 자기 사제가 잡히면 구출을 우선한다.
- **결과.** 우회 다리·적 섬 연결까지 구현했다. 1-1~1-5를 두 시드로 비교하면 승리 수는 기존과 같아(각 4/10) 승률이 나아졌다고는 말할 수 없다. 1-1은 두 시드 모두 이겼다. 다시 조정할 때는 `cpp_ai_policy_compare.py`로 같은 조건을 비교한다. [구현](docs/exe/cpp-ai-improved-1571-20261224.md)·[후속](docs/exe/cpp-ai-improved-followup-1572-20261224.md)·[조사·설계](docs/exe/cpp-ai-improvement-research-1569-20261224.md)
- **유지할 점.** 난이도 값은 `Easy1/Normal2/Hard3/VeryEasy4/VeryHard5`라 `>=3`으로 비교하지 않는다. 전략을 고치면 같은 diff를 DN `AiImprovedStrategy.cs`와 WB `ai-improved-strategy.js`에 반영한다.
- 작업 항목 CP-AI20-0~7·6a·T1·Z1·Q1은 모두 끝났다. 남은 것은 [0.3 사용자 확인](#user-checks-ai20)과 보류 중인 [CP-AIDEF-1](#next-cp)이다.

<a id="docs-moddev-helps"></a>

### 0.25 모드 개발 문서 `moddev`와 게임 도움말 문서 `helps`(2026-12-26 AGENTS `a306783b0`, 1581~1583 완료)

사용자가 AGENTS.md에 두 문서 세트를 추가했다. 둘 다 게임 개발 서브프로젝트가 아니다. 새 goal에서 CP1581~1583을 완료했다. 1581은 [moddev 색인](moddev/index.html)·세 언어 튜토리얼/API md·html·세 패키지·계약 사본을 작성했다. API 이름51개/한도14개×3언어, 정적 패키지3/3, HTML7페이지 로컬 참조120개, Chromium 두 폭14화면을 확인했다. 실제 실행은 1582에서 세 예제의 guest 생성/등록/시작·tick·선택을 확인했다. 최초 선택 검사의 TYPE 기대1은 검사 오류였고 원문 대응158로 교정 후 해당1/1이 통과했다. 세 실행은 각각 종료0·보호3,956파일 불변이다. [실행 근거](docs/testing/cpp-moddev-examples-1582-20261226.md). [근거](docs/testing/cpp-moddev-1581-20261226.md). DN·EL 배포판 포함은 각각 DN-MODDEV-1·EL-MODDEV-1이 맡는다. 요구 전문은 AGENTS.md의 `moddev`·`helps` 항목이 기준이다.

- [x] **CM-DOC-1 `moddev` 모드 개발 문서(1581~1582 완료).** 한국어·영어·일본어, md판과 html판, 튜토리얼과 API 문서를 따로 만든다. 완료 기준: 네 판본(cpppj·dotnetpj·webpj·elecpj)마다 다르게 해야 하는 일을 적고, 튜토리얼의 예제를 실제로 설치해 돌려 본다. 바탕 자료는 [현행 안내 한국어](docs/modding/mod-development.ko.md)·[영어](docs/modding/mod-development.en.md), [공통 API v0](docs/netstorm-common-mod-api-v0-20261128.md), [LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)이다.
- [x] **CM-DOC-2 `helps` 게임 도움말 문서(1583 완료).** 한국어·영어·일본어 html판. 일반 사용자에게 게임 소개와 플레이 방법을 안내하고 유닛마다 그림과 설명을 싣는다. 배포판에는 넣지 않는다. 유닛 이름은 AGENTS.md의 번역 규칙을 따른다.
- **1583 결과.** [helps 색인](helps/index.html)에서 세 언어 플레이 안내·그림 도감을 읽는다. 유닛·건물·환경·주문65종×3언어 설명195개·원본 그림65개, HTML7페이지·로컬 참조480개·Chromium 두 폭14레이아웃·검색6레이아웃을 확인했다. 그림은 비교 캡처가 아닌 문서용 원본 자산 변환이며 원천/프레임/해시는 `helps/sources.json`에 있다. [근거](docs/testing/cpp-game-help-1583-20261226.md).
- **배포판에 넣기.** `moddev`는 dotnetpj([DN-MODDEV-1](LEFT_JOBS.dotnetpj.md#dotnet-moddev))와 elecpj([EL-MODDEV-1](LEFT_JOBS.webpj.md#el-moddev)) 배포판에 들어가야 한다. 둘 다 끝났다([2.478](docs/dotnet-canon-2478-20261226.md)·[E3031](docs/elecpj-moddev-package-3031-20261226.md)). cpppj와 webpj는 AGENTS.md에 적혀 있지 않다.

<a id="done"></a>

## 1. 완료 묶음과 근거

이미 마감한 구현을 다시 만들지 않는다. 단위별 완료 행·주소·상세 수치는 [1380 정리 전 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380)과 각 근거 문서를 따른다.

| 묶음 | 완료 범위·근거 |
| --- | --- |
| 10.78 비MP·호환 | UI·Edit·미션·수명/파일 구현 마감. [미션 범위](docs/exe/cpp-mission-state-scope-20261106.md)·[M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md) |
| 사용자 데이터·한국어·편집 | 최초 실행1314·한국어 정보1315·갈무리11 1322·아이콘1323·Reset All1325, K1~K5·S1~S4 완료. [최초 실행](docs/exe/cpp-first-run-1314-20261116.md)·[갈무리11](docs/exe/cpp-korean-galmuri-1322-20261117.md)·[읽기 전용 설치/시나리오](docs/exe/cpp-scenario-s4-readonly-home-20261111.md) |
| M8·미션 흐름·검사 | 전환1320·검사 계약1304~1324·AI 진단1326·관문1327 완료. 최신 검사 범위는 [4.2](#baselines), 관문은 [3절](#final-gate) |
| 추가 요구1328~1330·주문1339 | 방향키 카메라·한국어 ESC 메뉴·버전 Copyright와 주문/골렘 포획 교정. [추가 요구](#user-requests-20261123)·[1339](docs/exe/cpp-spell-capture-1339-20261124.md) |
| 일본어1333~1362 | UI·공식43본문·help128주제·최종 관문 완료. 번역표는1393 뒤 한국어·일본어·독일어·프랑스어·스페인어 각579키다. [2절](#lang)·[최종 관문](docs/exe/cpp-japanese-final-gate-1362-20261126.md) |
| LAN1363~1375·1380 | 공통 도움말·옵션/로그인·Fort/수신·시계·인수·배치 저장·생산/건설·기존 ID 복구.1380 최신 제품 재확인/원본 범위 확정. [봇/단위별 근거](docs/testing/cpp-lan-opponent-guide.md)·[1380](docs/exe/cpp-original-lan-scope-1380-20261127.md) |
| 튜토리얼1371~1372 | 공식6미션/40단계 안내·집중22/22·GUI19경로 종료0. [조건](docs/exe/cpp-tutorial-objectives-1371-20261127.md)·[구현/화면](docs/exe/cpp-tutorial-objective-display-1372-20261127.md) |
| 로그/최신 ZIP1377~1378 | 표시 상세/Regular 문맥18/18·정상 GUI, ZIP1,480항목/GUI2회 종료0·배포/보호 불변. [1377](docs/exe/cpp-error-context-1377-20261127.md)·[1378](docs/exe/cpp-final-package-1378-20261127.md) |
| 사용자 요청1382~1384 | 정지 커서 에너지·공간 재판정, Tutorial6 가격 변수·메인 메뉴 전용 난이도, 1280 폭/화면비별 FSR. [1382](docs/exe/cpp-stationary-placement-1382-20261128.md)·[1383](docs/game-user-followups-20261128.md)·[1384](docs/resolution-policy-1280-20261128.md) |
| 사용자 요청1386~1387 | 생산 격자 부모 소실 뒤 반납된 Form 번호 재삭제 방지(원본과의 의도적 차이), 스커미시 선택을 기존 Options 아이콘으로 통일. [1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md)·[1387](docs/exe/cpp-skirmish-selection-icon-1387-20261129.md) |
| 배포1388·FSR 자동1389 | 제품1387 ZIP 정적 전수와 한/영 안내 갱신(게임 미실행), 해상도별 FSR 자동 켜짐/꺼짐·저장과 FSR 직접 선택 제거. [1388](docs/exe/cpp-final-package-1388-20261129.md)·[1389](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md) |
| 출력 프레임1390·배포1391 | 기본/향상·완성 화면 2배 보간·옛 설정 정규화(관련439검사), 제품1390 ZIP 압축 해제본 실행 확인. [1390](docs/exe/cpp-frame-output-1390-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md) |
| 6개 언어1392~1394 | CD/10.78 번역 원천 조사, 독일어 재사용·프랑스어/스페인어 번역(공식129본문·언어별579키), 6개 선택/저장/재실행과 배포1394. [원천·구현·검증](docs/language-expansion-20261129.md) |
| 모딩1396~1431 | CP-MOD-1~5(공통 계약·실행 수명·로더/shim·게임 API·관리/LAN/배포)와 DN 계획1430·제작 안내1431. 최신 ZIP1431(2,136항목). [0.10](#cpp-modding) |
| 사용자 요청1441~1443 | 메인 메뉴 titleMenu 업스케일: 무료 방법 조사(원본639×480·181색·CD와 동일, 8비트 표시 경계)1441, 로컬 Real-ESRGAN 2배1278×960 자산1442, 실제 RGB 표시/가림·캡처·녹화·배포 포함1443(실제8실행 종료0·네 화면비/향상/FSR/원본 대체/팝업 복귀·보호 불변). DN1.440·WB/EL E1603도 같은 자산을 적용했다. 시작 관문/스플래시 클릭 누락 제보는 [공통 UI 검사 안내](docs/testing/menu-title-ui-guide.md)의 실제 입력·메뉴 도달 확인으로 교정했다. [조사](docs/exe/cpp-title-upscale-research-1441-20261202.md)·[자산](docs/exe/cpp-title-upscale-1442-20261202.md)·[구현/검증](docs/exe/cpp-title-upscale-1443-20261202.md) |
| 사용자 요청1438~1440 | 최초 Edit 이관 계측·cf570 로딩창·4파일마다 % 갱신·재시작/한국어/오류 정리·DN/EL 계약. 49/49·172/172·제품GUI4회(정상3·의도 오류1)·보호 불변. [1440](docs/exe/cpp-edit-loading-1440-20261202.md) |
| 사용자 요청1433·1435 | 사제 훈련1·2단계 성공 안내의 공식 완료 키 기록 보완(`Mission.cpp`, 집중41/41·실제GUI3회 종료0·새 프로세스 목록 표시, WB E1505도 반영). 메인 메뉴 titleMenu를 비율 유지·화면 높이·가로 중앙으로 확대(`GifImage`·`RawBackgroundGifControls`·`UberGump`, 관련8/8·네 화면비 실제 종료0·원본 해시 불변, 같은 요청 DN1.415·WB/EL E1541). [1433](docs/exe/cpp-priest-training-progress-1433-20261201.md)·[1435](docs/main-menu-full-height-20261201.md) |
| 사용자 제보1444 | 캠페인3-3 아크 스파이어가 워크샾 파괴 뒤 생긴 Dude(TYPE70)의 정상0×0 발자국을 이웃 중심 조회(`RawSquidNeighbors::ReadObject`)에서 거부하던 복원 오류 수정(하한1→0, 음수·초과·비유한 거부 유지). 실제 Vicious 3조합150초 재현/수정2/2·이웃 자료5/5·재빌드(창 없는 실제 Session/Kernel 검사). WB/EL E1611·DN1.565~1.576·실제 회귀2.223 반영. [근거](docs/arc-spire-zero-footprint-20261202.md) |
| LAN 후속1446~1447 | UDP 첫 bind 공유·strict compact 지연 복제·메타 그림 공통 삭제 결선. Release·집중13/13·실제 Native 발견/내부 서버 실행 두 Client 종료0·기존 직접 대기실 두 종료0·수정 전 R 음성 대조·보호2,816파일 불변. [1446](docs/exe/cpp-lan-udp-reuse-1446-20261205.md)·[1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md) |
| WB 대조 교정1448 | Electron E1774의 CPP 대조에서 찾은 LAN 일반 Login layout2의 Surrounded 중앙섬 읽기 실패(영역 표만 읽으면서 전체 Fort child 검사에 걸림)를 독립 `ReadFortWorldTerritory`로 교정했다. 기존 전체 child 검사·원본534입력·CD 깊이 순서 유지, Release·집중4/4·실제 CPP16사례/WB 집중20 일치(창 없는 검사). WB/EL E1774 반영, DN은 1.753부터 정적 영역 읽기라 결함 없음(base 갱신·진단 차이 대조 [DN-CP1448-1](LEFT_JOBS.dotnetpj.md#dn-cp1448-territory)). [1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md) |
| 길게 누르기1450~1456 | 2026-12-06 사용자 요구 CP-LPRC-1~4: 판정·계약1450, 설정·메인 Options1451, 입력 변환1452, 마우스 물리 입력24사례(월드12·UI/회귀6·편집3·로컬 TCP 메타3)1453~1456. 메타 링 기본 이름 조회가 전투 AI 설치를 요구하던 복원 오류를 같은 현재 Pool/TYPE·언어/설정 치환 대여로 교정(새/기존 집중2/2·Release). DN/WB/EL 후속 등록. [0.13](#long-press-right-click)·[1456](docs/exe/cpp-long-press-meta-1456-20261207.md) |
| 사용자 제보 점검1458~1462 | 전체 보내기 점검1458(재현 안 됨·제품 변경 없음, CP-SENDALL-2 미적용), AI 에너지 원본 대조1459(원본에도 배치 직전 재검사 없음), 사용자 승인에 따른 원본과의 의도적 차이로 배치 직전 에너지 재검사1460·D12 수송 유닛 본섬 배치 에너지 검사1461, MOD 공개 SP 사본 정수화1462. 모두 Release 빌드·제품/실제 실행 종료0(실제 Session AI27중 기존 AiCarrierActions 실패1 유지). [0.14](#user-reports-20261210)·[1458](docs/exe/cpp-sendall-1458-20261210.md)·[1459](docs/exe/cpp-ai-energy-1459-20261210.md)·[1460](docs/exe/cpp-ai-energy-recheck-1460-20261210.md)·[1461](docs/exe/cpp-ai-collector-energy-1461-20261210.md)·[1462](docs/exe/cpp-mod-sp-snapshot-1462-20261210.md) |
| 생산 덱1464~1465 | 원본 x86/C++196입력·집중20/20·실제 편집5화면/일반 생산. 실제 유닛24개 초과 최소2열은 원본과의 승인된 차이이며 DN/WB/EL 후속 등록. [공통 규칙·근거](docs/production-deck-columns-20261212.md) |
| LAN 운반체1467~1471 | 운반체 송신·도착·정지·사제 이동을 복사해 둔 값이 아닌 현재 권한/모드/TYPE로 조회(실제 세 Client 원격 수입 SP+200). WB/EL E2301~E2332 반영, DN은 같은 결함 없음. [1467](docs/exe/cpp-current-carrier-sender-1467-20261215.md)·[1468](docs/exe/cpp-carrier-arrival-authority-1468-20261215.md)·[1470](docs/exe/cpp-motion-current-authority-1470-20261215.md)·[1471](docs/exe/cpp-priest-current-modes-1471-20261215.md) |
| 시작 화면·Edit 장부1472 | 향상 모드 스플래시 즉시 출력·초기 로딩 그림·폴더 이동 뒤 Edit 장부 교정. DN 2.213~2.214·EL 반영. [1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md) |
| 최종 엔딩·취소 복귀1473~1480 | [0.15](#final-campaign-ending)·[0.16](#multiplayer-cancel-return) |
| 1483~1580 | [0.1](#now)의 표 |
| 선택 기능 | 난이도·스커미시·AA/FSR·출력 프레임 기본/향상·QuickJS 엔진과 모딩 구현 완료. CD10.72는 메뉴까지 확인 후 보류([CD-R1~R4](#cd1072-resume)). [단계별 잔여](#stages) |

<a id="bugs"></a>

### 1.1 알려진 버그

판정34건: 수정10·기반영1·미재현4·해당없음1·D4 정보 필요12·MP 미수정6이다. [NB01~34 현황표](docs/exe/cpp-known-bugs-status-20261111.md)가 근거·재현 조건의 기준이다. NB04/NB29 공식은D5, 새로운 제보는 해당 행을 다시 연다. 사용자 지시로1339에서 NB18의 잘못된 주문1 검사를 실제 운반물0x20으로 교정했고 원본과 같은 주문 보유 골렘 포획/Drop을 확인했다. [1339](docs/exe/cpp-spell-capture-1339-20261124.md) 목록 밖 사용자 제보로1444에서 아크 스파이어0×0 Dude 빔 예외(원본 결함이 아닌 복원 검증 조건 오류)를 고쳤다([1절](#done), DN1.565~1.576 반영). 1448에서는 WB E1774 대조로 찾은 Surrounded 중앙섬 영역 읽기 관문 오류(원본 결함이 아닌 복원 오류)를 고쳤다([1절](#done)). 1456에서는 길게 누르기 실제 검증 중 찾은 메타 링 기본 이름 조회 오류(전투 전용 장치 의존, 복원 오류)를 고쳤다(DN-CP1456-1·WB/EL-CP1456-1 후속).

<a id="cp-nsinfo"></a>

- [x] **CP-NSINFO-1 메타 정보창 좌우 태그·재부착(1500·1519).** 실제 두 창의 좌우 옵션·정렬·제외 추가/제거를 확인했다. [근거](docs/testing/cpp-meta-info-1519-20261221.md)

<a id="mp-bugs"></a>

**멀티 버그 판정(CP-MPBUG-1~5, 1518~1529 완료).** elecpj [EL-10-02~07](LEFT_JOBS.webpj.md#el-10b)의 착수 조건이었다.

- [x] **NB12·NB15·NB16·NB17** — 한 PC TCP 조건에서 현행 미재현. 그 과정에서 메타 이탈의 Core 검사와 Drop SP 불일치를 고쳤다. [1518](docs/testing/cpp-native-core-1518-20261221.md)·[1520](docs/testing/cpp-lan-acid-1520-20261221.md)·[1522](docs/testing/cpp-lan-carrier-1522-20261221.md)
- [x] **NB30 호스트 종료 시 fort 보존** — 시작 완료 전의 불완전한 복구 저장을 막았다. [1528](docs/testing/cpp-native-begin-1528-20261221.md)
- [x] **NB34 원격 HP 표시** — 원본에도 있는 복호 오류를 고쳤다. 자연 교전에서 HP 막대를 눈으로 보는 확인은 [0.3](#user-checks) '알려진 버그'에 있다. [1529](docs/testing/cpp-lan-hp-1529-20261221.md)

<a id="cp-reg"></a>

**2026-12-18 전체 회귀 실패(CP-REG-1~8) — 모두 마감(1501~1545).** 처음 실패한 77사례는 검사 장치·옛 기대값·입력 준비 문제였고 제품 결함은 건설 표시의 정리 경로 하나였다(1514). 단언을 약화하지 않았다. 뒤이은 전체 회귀(1556·1567·1572·1576·1580)는 모두 통과했다. 1575는 다른 PC의 컴파일 오류 기록이며 1576에서 고쳤다. 항목별 판정은 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580) 1.1절과 [1545](docs/testing/cpp-regression-final-1545-20261221.md)에 있다.

<a id="cp-zip"></a>

- [x] **배포 ZIP(CP-ZIP-1~3).** 1546·1557·1568·1572·1580을 차례로 만들었고 최신은 1580이다([3절](#final-gate)).

<a id="cp-skm"></a>

- [x] **CP-SKM-1 스커미시 시작 섬 후보 2건(1503~1504).** 사제가 지면 밖에 생기던 `sh3_n_2`·`tnron51`의 4번 영역을 후보에서 뺐다. [1504](docs/exe/cpp-skirmish-island-1504-20261221.md)

<a id="lang"></a>

## 2. 언어 지원 — 총6개 언어 구현·검증

### 2.1 일본어 본문 번역(D3) 완료 범위

일본어 UI(509키+보완23키)·공식43본문·도움말128고유 주제/138앵커를1333~1361에 번역하고 최종 관문1362(용어 대조·언어52/채팅6검사·ZIP1,480항목·압축 해제본 실제GUI2회)를 통과했다. 새 본문은 `assets/lang/japanese/d/`(UTF-8 BOM)에 두며 없는 파일은 영어 대체를 유지한다. 단위 기준은 [번역판](docs/exe/cpp-japanese-translation-20261123.md), 묶음 요약은 [1절](#done)이다. 1340~1362 세부 단위 체크와 단위 공통 완료 기준은 [1370 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370) 2절에 있다.

- 남은 것: 사람 문장·라이선스 저작권 줄 검수와 물리 IME([0.3](#user-checks)). 독일어·프랑스어·스페인어는 아래1392~1394 완료 근거를 따르며, webpj·dotnetpj의13차 반영은 각 인계 문서를 따른다.

<a id="language-expansion"></a>

### 2.2 6개 언어 공통 자료 — 네 판본 연결 완료(2026-11-29 사용자 결정)

지원 언어는 **영어·한국어·일본어·독일어·프랑스어·스페인어**다. cpppj 1392~1394, webpj E1504, dotnetpj 2.316에서 연결했다. [원천·구현·검증](docs/language-expansion-20261129.md)·[조사 JSON](docs/language-source-audit-20261129.json)

- **원천 판정.** `originalCD`(10.72)·`originals`(10.78)의 TAFF 전수와 느슨한 파일·PE 리소스를 실행 없이 조사했다. 독일어는 실제 번역이 있어 현행10.78 대응 문구를 우선 재사용했고, 프랑스어·스페인어의 config/xlat는 게임과 무관한 시험 자료라 재사용을 거부한 뒤 번역했다. 한국어·일본어는 원본 자료가 없어 기존 공통 번역을 유지한다. 언어 선택지나 파일 존재만으로 번역 완료를 판정하지 않는다.
- **공통 자료.** `assets/lang/{german,french,spanish}/`에 언어별 공식43본문(합129)·UI579키·문장 캐시(`phrases.json`)·출처(`provenance.json`)가 있고 용어 교정은 `assets/lang/european-overrides.json`이다. 새 번역은 기계 번역 뒤 주요 용어를 교정한 것이며 사람 문장 교정 완료가 아니다. 번역 서비스 접속은 개발 도구의 `--translate`뿐이고 게임 실행에는 새 외부 접속이 없다. 재생성 명령은 근거 문서를 따른다.
- **세 프로젝트가 지킬 계약.** 기존 언어 번호(영어0/1·프랑스어2·독일어3·스페인어4·일본어5·한국어7)와 기존 설정을 보존한다. 공식 번들이 원본 TAFF의 유럽어 시험/구판 본문보다 우선하고, 누락 파일/키는 영어 대체를 유지하되 영어 대체를 번역 완료로 세지 않는다. 대본의 명령·초기값·진행 조건·치환자·그림·링크는 현행10.78 기준을 보존하며 CD판 대본을 통째로 이식하지 않는다. 11.01 추가 문구(Options·Credits/About·난이도·스커미시·Reset All·출력 모드·튜토리얼 조건 안내39키)도 공통 자료를 쓴다.
- **글꼴.** 독일어·프랑스어·스페인어는 원본 비트맵 글꼴에 필요한 글자가 모두 있어 그대로 쓴다. 한국어는 갈무리11, 일본어는 Noto Sans JP다([0.7](#japanese-font)).

<a id="cp-lang-6"></a>

- [x] **번역 교정(CP-LANG-6~8, 1506~1508·1553~1554).** 독일어·스페인어 `Quit`, 프랑스어 음량, 유럽어 팁 단추, LAN 문구 27개, `View Netstorm Knowledge`, 한국어 캠페인 안내, 스커미시 시작 화면을 공통 자료와 웹 사본에서 고쳤다. 공통 번역을 바꾸면 `tools/build_european_languages.py --write`와 `webpj/tools/prepare-assets.js`를 다시 돌린다.
- **남은 것.** 모국어 문장 교정·물리 입력은 [0.3](#user-checks)이다. dotnetpj의 번역 잔여는 [DN 인계](LEFT_JOBS.dotnetpj.md#user-reports-20261220)를 따른다.

### 2.2a 공통 번역·표시에서 본 문제(DN 2.387~2.468에서 발견, cpppj 모두 완료)

- [x] **배포판 해상도 목록 `×`, 전투 방 옵션의 `50%` 종료, 전투 결과 `Continue`, 개인 요새 배포(1550~1554).** [1550](docs/testing/cpp-menu-percent-1550-20261223.md)·[1551](docs/testing/cpp-result-continue-1551-20261223.md)·[1552](docs/testing/cpp-profile-package-1552-20261223.md)·[1554](docs/testing/cpp-language-display-1554-20261224.md)
- [x] **시작 로딩 화면의 한국어 깨짐, LAN 안내 창 위치, 메타맵 Esc 뒤 종료, 붙잡힌 사제 해방(1578~1579).** [1579](docs/exe/cpp-ui-followups-1579-20261226.md)

### 2.3 cpppj 단위 — CP-LANG-1~5(1392~1394 완료)

단위별 완료 기준과 착수 전 계획 원문은 [1394 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394) 2.2~2.3절에 있다.

<a id="final-gate"></a>

## 3. M8 최종 관문 — 1327 완료

제품1326의 [최종 보고](docs/exe/cpp-m8-final-gate-1327-20261122.md)·[기계 판독 결과](cpppj/m8-final-gate-1327-20261122.json)가 현재 기준이다. Release 종료0·ZIP1,437항목 전수·일반31/데모3 전체진입·3언어Credits/스커미시4경로·QuickJS6/6·아이콘 원본4payload 일치·외부 정적 감사·배포1,437/보호2,808파일 불변을 확인했다. 최신 선정752는751통과·NB08의 옛 경로 기대1실패 뒤 해당1건만 교정해 통과했으며 전체를 반복하지 않았다.

ZIP: `extracted/cpp-m8-1327/NetstormReborn-11.01-cpppj.zip`(205,883,413바이트), SHA-256 `b8d7f37d9b649db46760ae02cea4140e36bc1954d6aa5b166433a85abaeb5a05`.

기존1327 관문은 유지한다. 그 뒤의 배포 확인은 아래 표와 같다. 어느 배포에서도 자연 플레이는 수행하지 않았으며 사용자 직접 확인·CD/선택 보류·전체 솔루션/원본 전체 동일성 미판정은 유지한다. ZIP은 모두 Git 제외 `extracted/` 아래에 있다.

| 단위 | 대상 | ZIP 바이트 / SHA-256 | 확인 범위·근거 |
| --- | --- | --- | --- |
| **1580(최신)** | 제품1579 | `cpp-final-package-1580/NetstormReborn-11.01-cpppj-1580.zip` 210,175,980 / `cd4cd85e7f50155015ce4924ca3230e9b3702f32f7e4dae3d5b6c21189173621`(2,138항목) | 전수 원천 대조·설치본 메뉴/Options/QuickJS/1-5 개선 AI6,000프레임 종료0·설치/보호 불변. [1580](docs/testing/cpp-resume-final-1580-20261226.md) |
| 1568(이전) | 제품1566, 3차 마감 | [1568 문서](docs/testing/cpp-final-package-1568-20261224.md) | 여섯 언어·생산·MOD·두 서버의 희생/저장까지 총18회 실행 종료0. 이 범위는 1580에서 다시 돌리지 않았다. |
| 1502~1572(그 밖의 이전) | 제품1500~1572 | 해시는 각 문서와 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580) 3절 | [1502](docs/exe/cpp-package-1502-20261221.md)·[1525](docs/testing/cpp-unit-cost-resources-1525-20261221.md)·[1546](docs/testing/cpp-final-package-1546-20261221.md)·[1557](docs/testing/cpp-final-package-1557-20261224.md)·[1572](docs/testing/cpp-final-package-1572-20261224.md) |
| 1332·1378·1388·1391·1394 | 이전 배포(1,437~1,618항목) | 1332~1391은 [1431 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431) 3절, 1394(제품1393·6개 언어 `cpp-languages-1394-final/`)는 [1433 보관본](LEFT_JOBS.old.md#archive-20261201-through-1433) 3절 | 1327 뒤 소규모 확인·로그 보완 ZIP·정적 전수·출력 프레임·6개 언어 배포. OK 교정 전의 `cpp-languages-1394/` ZIP은 쓰지 않는다. [1332](docs/exe/cpp-followups-gate-1332-20261123.md)·[1378](docs/exe/cpp-final-package-1378-20261127.md)·[1388](docs/exe/cpp-final-package-1388-20261129.md)·[1391](docs/exe/cpp-frame-output-package-1391-20261129.md)·[1394](docs/language-expansion-20261129.md) |
| 1362 | 일본어 최종 관문 | `cpp-japanese-final-1362/` 206,341,786 / `f11339669585ceb515fc0a5742127944224e6e0e76ff46f092efeebcdba65288`(1,480항목) | 용어 대조·언어/채팅 검사·압축 해제본 실제 GUI2회. [1362](docs/exe/cpp-japanese-final-gate-1362-20261126.md) |
| **1429** | 제품1428·MOD/6개 언어 | `cpp-mod-package-1429/NetstormReborn-11.01-cpppj-final.zip` 207,994,265 / `b04007bbcb9d9d1b3bcfda4bedcba69fcbe71350d8aeb3abf4e4a115cce52cbd`(2,133항목) | 전수 크기/SHA256·한글 경로 사본 MOD/off·관찰/고정 삭제/오류 복구9프로세스 종료0·설치/보호 불변. 최종 비실행3항목 변경 뒤 게임 재실행으로 세지 않는다. [1429](docs/exe/cpp-mod-distribution-1429-20261130.md) |
| **1431(이전)** | 제품1428·MOD 제작 안내/예제 | `cpp-mod-guides-1431/NetstormReborn-11.01-cpppj-final.zip` 208,012,387 / `d5e4d7b85c0d65d13f2940667af3ce298f43850f27ec552362c4008c84aa53cc`(2,136항목) | 전수 크기/SHA256·동봉 안내 링크20·한글 경로 사본 hello 실제 VM/세션·tick 로그/종료0·설치/보호 불변. 기존1429 LAN/off 관문 유지. [1431](docs/exe/cpp-mod-author-guides-1431-20261130.md) |

### 3.1 이전 관문1311 — 제품1310 기준

1311(제품1310)의 결과 표와 ZIP 해시(`extracted/cpp-m8-1310/NetstormReborn-11.01-cpppj.zip`)는 [최종 보고](docs/exe/cpp-m8-final-gate-1310-20261114.md)·[기계 판독 결과](cpppj/m8-final-gate-20261114.json)에, 더 이전 결과는 [1294~1297](docs/exe/cpp-m8-final-gate-1294-20261111.md)에 있다.

<a id="contracts"></a>

## 4. 유지할 계약과 검사 기준선

### 4.1 구현 계약

- 장기 Client의 Pool/TYPE/SP/HP/Canon/Chunks·목록·Player/시계/단일 난수를 공유한다. 임시 World/Player·가짜 ACK·빈 성공 callback으로 활성 호출자를 대신하지 않는다.
- weak 대여→실제 Runtime pin→함수 사본→호출을 유지한다. 본체를 backing보다 먼저 반납하며 메뉴/Session/Host 정리 뒤 장치를 끊는다. NoWorld 허용은 메타 TYPE108/109/161뿐이다. 나머지 도달 불가 경계의 명시 오류를 유지한다.
- LAN/R은 현재 TCP/UDP·등록표·Config/주소/시계 소유자를 유지한다. 3BYTE/47BYTE 존은 compact 호환 범위다. 폐기7f/80·온라인 검증·PIRATE quota·원문에 없는 관리 포트를 복구하지 않는다. IPX/SPX는 명시 미지원이다.
- 스커미시는 생성 동안만 MP 시작 규칙을 적용하고 예외에도 모드를 복원한다. 5명 이상은100개 섬 기록 제한 때문에 군도 밀도5~8%를 쓴다. 일반 미션에는 적용하지 않는다.
- QuickJS 상류 파일·provenance·`-text`와 엔진 헤더를 감추는 ScriptEngine 경계를 보존한다. [D7/CP-MOD-1~5](#cpp-modding)의 공통 모드 API만 추가하며 quickjs-libc·파일/네트워크/OS 기능·임의 진단 평가/미션 대본 확장은 노출하지 않는다. 메모리 한도는 할당자 callback 예산이고 게임 난수/논리와 모드 실행을 분리한다.
- 세부 가상표/필드/호출 순서 계약은 [1310 보관본4.1](LEFT_JOBS.old.md#archive-20261114-through-1310)과 [M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md)을 따른다.

<a id="baselines"></a>

### 4.2 과거 실패와 현행 기준선 — 실행 범위를 구별한다

**최신1580:** 기본 전체5,567/5,567·실패0·종료0(342.24초), 집중55/55. 아래는 묶음별로 마지막에 확인한 기준이다.

| 대상 | 마지막 확인 기준 |
| --- | --- |
| mission_entry(1320) | **전체119/119 통과**(1316 Template owner 교정115건 + 1320 flush·종료 수신/호출 수명4건). [근거](docs/exe/cpp-mission-transition-1320-20261117.md). |
| pop_context(1321) | **선정325: 324통과·1실패 → 일반 Sprite `0050cc08` 지원 기대값 교정 후 통과.** fixture988파일 불변. 전체1175건/옛 실패24건 재집계는 아니다. [근거](docs/exe/cpp-pop-test-baseline-1321-20261117.md). |
| world_generation(1319) | **제네레이터1/1·SharedKernel4/4 통과**(그림자 대상색 인자·외부 Client 프로세스 정리 가정 교정). AiCarrierActions 옛 실패는 제외 범위. 전체 통과로 확대하지 않는다. [근거](docs/exe/cpp-world-test-contracts-1319-20261117.md). |
| guide_fort_request(1324) | 선정89: 최초87통과·2실패 → 표본 복사/State6 오류 문자열 계약 반영 뒤 89/89(1327 재확인). |
| file_directory(1318) | **전체18/18 통과**(실제 존재조회37칸 소비 반영). [근거](docs/exe/cpp-startup-name-test-1318-20261117.md). |
| menu_session·main_popup·file(1324·1331) | 최초 menu4·file5 실패 → 교정 후 최신 menu194/194·popup79/79·file390 중389(NB08 1실패 → 교정 후 통과, 1327). 과거 전체 실패수와 구별한다. 1331 메뉴 확장256 중254통과·포획 안내2예외 → 검사 장치 교정 후 관련3/3 통과(전체 재실행 아님). [1331](docs/exe/cpp-carrier-notice-tests-1331-20261123.md). |
| 실제 미션 하네스 | 옛 AGENTS 해시 때문에 passed:false 기록이 있다. 실행/종료 결과와 보호 해시를 따로 확인한다. |
| 선택형131개·GUI 묶음(1481) | 2026-12-18 제품1479가 마지막 전체 실행이다. 실패는 CP-REG에서 모두 마감했으며 묶음 전체를 다시 돌리지는 않았다. [1481](docs/testing/cpp-regression-20261218.md) |
| 이전 주 CTest | 1514(5,484 중77실패) → 1545(5,494 통과) → 1556(5,503) → 1567(5,531) → 1572(5,553) → 1576(5,555) → 1580(5,567) |

변경 전과 같은 실패인지 실제 기준선으로 비교한다. 과거 세부 로그·수치는 보관본4.2에 있다.

<a id="rules-verify"></a>

## 5. 검증 제외·남은 한계

- **실행 범위.** HJOW-Athlon은 AGENTS.md의 게임 실행 확인 예외 호스트다. 1389~1480에서 메뉴·도움말·미션 진입·영상·모드 관리·로컬 TCP 봇·최초 Edit·길게 누르기 물리 입력·생산 덱·최종 엔딩·멀티 취소를 실제 창으로 확인했고, 자연 완주·실제 두 PC·장시간 플레이는 하지 않았다. 단위별 실행 범위와 한계는 각 근거 문서와 [1481 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481) 5절에 있다. 과거 허용을 근거로 검증 범위를 넓히지 않는다.
- 사제 포획/희생·특정 적 공격·시나리오 승리·전체 자연 완주·사용자 직접 확인 검사는 건너뛴다. 2026-12-02 새 goal의 단순 미션 진입/대기/생산/건설 검사는 허용되며, 사용자 직접 확인 항목은 제외한다.
- 예외(2026-11-21 사용자 요청, 1312 방식): **캠페인1-1~1-5·스커미시에 한해서** 테스트 전용 자동 플레이(`--test-*`, [AI 사용 안내](docs/testing/cpp-autoplay-test-guide.md))로 아군 AI가 캠페인/스커미시를 진행·승리하는지 확인하는 실행은 허용된다. 이는 사람 플레이·원본 동일성 검증을 대신하지 않으며 결과는 "테스트 자동 플레이"로 구분해 기록한다.
- 2026-11-26 사용자 goal로 TCP/IP 로컬 상대 봇 개발과 MP 실행 검증을 재개해 1364~1380에서 마쳤다(D9로 범위 확정). 기존 디컴파일을 기준으로 구현하며 실제 LAN·물리 환경의 사용자 확인은 유지한다. 옛 MP 단위/통신 실행 제외는 이 범위에 적용하지 않는다. 공중3종(훨리기그·맨오워·더스트 데빌) 전용 생성/생산/행동 관측도 실행 제외다.
- 스펠 도움말 그림·연녹색 직사각형 추가 분석은 보류다. 물리 입력/캡처는 이전 환경에서 반복 timeout이었으므로 환경 변화 전 재시도하지 않는다.
- 일반 Battle/자연 완주 잔여를 임의 demo=1·상태 주입·전략/승리 단언 약화로 우회하지 않는다. TEST02 자동 공략 지원은 별도 요청 전 하지 않는다.
- 설정/경로의 EncodeOriginalText와 화면용 EncodeDisplayText/DecodeDisplayText를 구별한다. [부호화 경계](docs/exe/cpp-font-face-encoding-20261103.md)를 따른다.
- 원문32비트 ABI·미작성값·x87 전 입력·물리 I/O 장애·ARM 실기·전체 화면/청취는 검증 한계다. 활성 호출자 미연결을 이 한계로 숨기지 않는다. 약200자를 넘는 설치 경로에는 원문256BYTE 경로 작성기 한계가 있다.

<a id="rules-ops"></a>

## 6. 착수·검증·커밋 규칙

1. AGENTS.md·이 문서와 git status/log를 확인한다(AGENTS 2026-12-01: cpppj·공통은 이 문서, dotnetpj는 LEFT_JOBS.dotnetpj.md, webpj·elecpj는 LEFT_JOBS.webpj.md). 공통 요구를 건드리면 해당 인계도 읽는다. 마지막 디컴파일 호스트가 다르거나 결과 폴더 `extracted/refined/`가 없으면([D10](#decisions) 같은 새 체크아웃) cpppj/원문 분석 전에 `tools/ghidra/refine_all.ps1`, 필요 시 `refine_root_server.ps1`을 다시 수행하고 호스트를 기록한다.
2. 단위마다 현행 상태/다음 번호·근거·인계를 갱신하고 **자기 파일만** `YYYYMMDD-NN CP 요약`+Co-Authored-By로 로컬 커밋한다. 실패해도 작업은 계속한다. DN/WB/EL 파일·stage와 저장소/전역 설정을 건드리지 않고 **push하지 않는다**.
3. HJOW-Athlon은 VS18/MSBuild18, HJOW-X3D는 VS17/v143이다. 아래4병렬 명령의 실제 종료0을 확인한다. **빌드 중 제품 소스를 수정하지 않는다.** 큰 헤더 변경은 긴 재컴파일을 일으킨다.
4. 최초 실패/교정 원시·기대값을 보존한다. 관련 집중 검사 뒤 다음 단위로 가며 전체 검사/ZIP은 관문에서만 반복한다. 준비본·정적 대조·컴파일·단위 실행·GUI·실물 검증을 구별한다.
5. AGENTS.md·originals/originalCD 기존 파일·기존 fixture·README.md **개요**를 보호한다. 실행 전후 해시/허용 설정 복원·내가 시작한 프로세스만 종료를 유지한다. 현재 HJOW-Athlon은 게임/별도 창 실행 확인의 호스트 예외다.
6. 제품은 Netstorm.exe·11.01·Patch Credits(HJOW/AI/카피라이트)를 유지한다. 무인자 GUI/--help/--run/분석 CLI/--quickjs-selftest, EXE 옆 game/netstorm.tarc 우선·원본 자동 탐색 금지, 배포 스크립트의 무인자 경로 입력/빈 값 취소·에셋/글꼴/라이선스 동봉을 보존한다.
7. 외부 접속은 [정책](docs/exe/cpp-external-services-20261101.md)·[목록](cpppj/external-endpoints-20261101.json)에 기록하며 폐기 클라이언트 검증은 비활성화한다.
8. 응답·새 주석은 한국어, 새 코드/문서는 UTF-8이다. 네임스페이스·상수·함수·구조체·클래스·멤버·반복문 주석, AGENTS 번역명·외부 fonts 규칙을 따른다. **LEFT_JOBS.md 작업 트리는 CRLF**로 저장한다(전역 `core.autocrlf=true`라 저장소 blob은 CP1444 `7f35da31d`부터 LF이고, 혼합 blob인 LEFT_JOBS.old.md는 보관본 바이트가 그대로 저장된다). 원시/fixture/`-text` 소스의 기존 바이트·혼합 줄바꿈은 국소 수정으로 보존한다. 코드 줄 중간의 `//`가 뒤 코드를 삼키지 않게 한다.
9. 현행 지시가 옛 보고서의 "다음"보다 우선한다. 남은 CPP 작업은 [0.1 작업 순서](#next-cp) 하나만 기준으로 삼고, 새 사용자 요구는 그 목록과 해당 절에 완료 기준이 있는 `[ ]`로 등록한다. D9 원본 범위 유지·D1/D8/D11 보류와 사용자 확인은 유지한다. DN/WB/EL 후속은 각 인계의 재개 순서를 따른다.
10. **LEFT_JOBS 정리 요청 시**(AGENTS.md `1fc63cb1a`): 정리 직전 원문 전체를 [LEFT_JOBS.old.md](LEFT_JOBS.old.md) 끝에 앵커·SHA-256과 함께 보관한 뒤 만료·상세 불필요 내용은 요약만 남기고, 완료됐는데 미표시인 항목을 점검하며, 너무 큰 작업 단위는 완료 기준이 있는 세부 단위로 나눈다.
11. **공통 복원 결함 수정**(예: 1444)은 같은 대응 파일을 가진 DN(`dotnetpj/PORT_MAP.tsv`)·WB/EL(`webpj/PORT_MAP.tsv`·`elecpj/PORT_MAP.tsv`)의 반영 여부를 커밋 전에 확인하고, 미반영이면 해당 인계에 완료 기준이 있는 `[ ]` 항목으로 등록한다. 2026-12-03 정리1445에서 CP1444의 DN 미반영이 인계에 없던 것을 찾아 추가한 규칙이다.
12. **실제 게임 실행(GUI·`--run`·UI 스크립트·자동 플레이)은 `NETSTORM_USER_DATA`를 `extracted/` 아래 별도 경로로 먼저 지정**해 사용자 실제 `%USERPROFILE%\Saved Games\Netstorm`을 쓰지 않는다. WB/EL이 cpppj를 비교 기준으로 실행할 때도 같다. 2026-12-12 정리1466에서 WB E2050의 격리 누락([D13](#decisions))을 보고 추가한 규칙이다. 자동 시험도 사용자 실제 폴더를 쓰면 안 된다(DN Client 정기 회귀의 같은 사고는 [DN-ISO-1](LEFT_JOBS.dotnetpj.md#dn-iso-1)로 격리했다, 2.195).
13. **비교 근거 자료의 Git 보관(2026-12-21 사용자 요청).** 사진·영상·원시 압축은 `extracted/evidence/cpppj/` 등 Git 제외 로컬 경로에 보존하고, Git에는 설명/결과 JSON 등 텍스트만 남긴다. 이미 있는 원시 파일은 삭제하지 않으며 이동 시 크기/SHA-256을 대조한다. `*.zip` 무시 규칙을 `git add -f`로 우회하지 않는다. 커밋 전 새 파일과 미푸시 이력에100MB 초과 blob이 없는지 확인한다. 에셋은 이 비교 근거 정책과 구별하되 GitHub 크기 제한은 그대로 적용한다.
14. **병행 세션 포트 충돌(2026-12-23 사용자 지시).** 포트 충돌은 제품 결함으로 단정하지 않고 다른 포트로 최대3회 재시도한다. 다른 세션의 프로세스와 서버를 종료하지 않는다.
15. **타 판본 전달.** 2026-12-23의 "이번 목표 중 다른 인계를 고치지 않는다"는 지시는 그 목표가 끝나 2026-12-26 정리에서 해제했다. 이후에는 11번에 따라 각 인계에 등록한다.

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
```

<a id="refs"></a>

## 7. 근거·보관

**2026-12-26 정리(18차).** [1580 전문](LEFT_JOBS.old.md#archive-20261226-through-1580)을 보관했다. ① 머리와 0.1에 쌓인 CP1547~1580 단위 문단, 0.5의 이전 제품 해시 24행, 끝난 0.11~0.24·CP-REG·번역 항목의 세부를 요약했다. ② 끝났는데 남은 것으로 적힌 것을 고쳤다: CP-DAIS-EARLY-1·CP-MPBUG-5(구현 완료, 남은 확인은 0.3에 있음), 0.17~0.21의 "다음 작업" 제목, 1절의 "난이도 미착수". ③ 다른 판본 전달 목록을 두 인계로 옮기고, 2026-12-26 사용자 결정 4건을 [0.2](#user-decisions-20261226)에 등록했다.

**보관본(최신순).** 모두 정리 직전 문서 전체를 원문 바이트로 보존했으며 기존 보관본은 수정하지 않았다.

- [1580 정리 전 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580): 머리의 CP1547~1580 단위 문단, 0.1의 1470~1557 단위 표와 재개 순서 이력, 다른 판본 전달 목록 원문, 0.5 제품1479~1571의 EXE/R SHA-256, 0.11·0.12·0.14·0.17~0.24의 항목별 완료 기준과 수치, 1.1 CP-MPBUG·CP-REG 항목별 판정, 2.2a 발견 기록, 3절 ZIP1502~1557 행, 7절의 1482 정리 기록.
- [1481 정리 전 보관본](LEFT_JOBS.old.md#archive-20261220-through-1481): 머리의 CP1472~1481 단위 문단과 2026-12-15 중지 문단, 0.1의 CP1467~1471·WB E2303~E2334 경과·제품 범위 문단, WB/EL·DN 행의 E2334·2.194 기준 서술, 0.5 이전 제품1447·1465·1468·1472 행(EXE SHA-256), 0.14 CP1458~1462 검사 수치, 0.15·0.16의 원래 완료 기준, 5절1447·1458~1465 실행 범위, 7절의1469·1466 정리 기록.
- [1468 정리 전 보관본](LEFT_JOBS.old.md#archive-20261215-through-1468): 머리의 2026-12-14 네 판본 중지 문단, 0.1의 E2304 중지 문단, WB/EL·DN 행의 E2248·2.152 기준 서술, 0.5 이전 제품1462 행(EXE SHA-256), D13의 E2050 실행 명령·폴더 관측 세부.
- [1465 정리 전 보관본](LEFT_JOBS.old.md#archive-20261212-through-1465): 0.1의 CP-DECKCOL-1a/1b 세부 수치·사용자 제보 점검 문단 원문·CP1444/CP1448 개별 문단, WB/EL·DN 행의 E1886·2.003 기준 서술, 0.5 이전 제품1456·1461 행(EXE SHA-256), 1절1458~1462 행·5절1458~1462 실행 범위 원문, 7절의1463 정리 기록.
- [1462 정리 전 보관본](LEFT_JOBS.old.md#archive-20261211-through-1462): 0.1의 사용자 제보 점검·CP1444·CP1448·길게 누르기 기준 문단 원문과 제품·배포 행의1456~1461 검사 수치, WB/EL·DN 행의 E1819·1.858 기준 서술, 0.5 이전 제품1452·1460 행(EXE SHA-256), 0.14 CP-SENDALL/CP-AIPOW [x]의 원래·조건부 완료 기준, 1절1458~1462 개별 행, 5절1460·1461~1462 실행 범위 원문, 7절의1457 정리 기록.
- [1456 정리 전 보관본](LEFT_JOBS.old.md#archive-20261207-through-1456): 0.1의 CP1444·CP1448 문단 세부와 CP-LPRC 단위별 경과, D10 세부, 0.5 이전 제품1448 행(EXE SHA-256), 0.11 원인 계측·로딩창 계약, 0.13 CP-LPRC-1~4 [x]의 원래 기준·4a~4d 세부와 등록 시점 대응 위치, 7절의 1449 정리 기록.
- [1448 정리 전 보관본](LEFT_JOBS.old.md#archive-20261206-through-1448): 0.1의 CP1444 세 판본 대조 경과·타이틀 업스케일 완료 문단, D10 복사 제외 목록·발견 당시 기록, 0.5 이전 제품1444 행·1447 행 세부, 0.10 CP-MOD 단위별 근거 표, 0.12 Winsock 관측과 CP-UDPREUSE [x] 세부 수치, 7절의 1445 정리 기록.
- [1444 정리 전 보관본](LEFT_JOBS.old.md#archive-20261203-through-1444): 0.1의 CP1442~1443 완료 문단과 현재 작업 행의 단위별 검사 수치, 0.1 AGENTS 변경 문단 원문, 0.11 CP-EDLOAD [x] 세 항목의 원 요구 설명·측정 전 원인 후보, 1절 1441 조사 행, 7절의 1437 정리 기록.
- [1436 정리 전 보관본](LEFT_JOBS.old.md#archive-20261202-through-1436): 0.1 AGENTS 변경 문단의 커밋별 서술, WB·EL·DN 행의 E1541·1.415 기준 서술, 0.9의 DN 중지 문장, 7절의 1436 정리 기록.
- [1435 정리 전 보관본](LEFT_JOBS.old.md#archive-20261202-through-1435): 0절 머리의 CP1435 완료 문단, 0.1 AGENTS 변경 문단 원문과 WB·EL·DN 행의 옛 서술, 0.5 제품1433 행(EXE SHA-256), 0.8 elecpj 미적용 행, 7절의 1434 정리 기록.
- [1433 정리 전 보관본](LEFT_JOBS.old.md#archive-20261201-through-1433): 머리·0.1 현재 위치의 1396~1433 경과, 0.1의 '완료한 사용자 요청1382~1389'·'튜토리얼 안내' 행과 옛 'DN/WB 후속' 한 칸 서술, CP-MOD-5 직후 후속 절의 [x] 두 항목 원문, 1절 요청/배포 행(1382~1394)의 검사 수치, 3절 ZIP1394 행(경로·바이트·SHA-256), 7절의 1432 정리 기록.
- [1431 정리 전 보관본](LEFT_JOBS.old.md#archive-20261130-through-1431): 머리·0.1의 1396~1431 단위별 경과 문장, 0.10의 CP-MOD-1~5 세부 체크(2a~5c)와 "구현 재개 시" 진행 문단, 3절 이전 배포 ZIP 행(1332·1378·1388·1391), 7절의 1395 정리 기록.
- [1394 정리 전 보관본](LEFT_JOBS.old.md#archive-20261129-through-1394): 0.1의 1382~1394 요청별 행·이전 FSR/배포 goal 완료 항목, 0.5 ZIP 행과 3절의 ZIP 경과 문장, 0.9 CP-FR-1~4·2.2 착수 전 공통 계획·2.3 CP-LANG-1~5의 완료 기준, 5절·6절 9번의 진행 문장, 7절의 모딩 요구 반영·1385 정리 기록.
- [1384 정리 전 보관본](LEFT_JOBS.old.md#archive-20261129-through-1384): 0.1의 1382~1384 단위 문단·중지 인계 문단, 0.3 MP·LAN 행의 단위별 경과, 0.5 ZIP 행과 3절의 ZIP1376 해시, 0.7 webpj 행 세부, 7절의 1381·2026-11-26 정리 기록.
- [1380 정리 전 보관본](LEFT_JOBS.old.md#archive-20261127-through-1380): 1371~1380의 중복 경과·완료 세부(TUT-1~5 세부 완료 기준 포함)와 D9 응답 대기 기록. 당시 정리 근거는 [1381 문서](docs/handoff-cleanup-1381-20261127.md).
- [1370 정리 전 보관본](LEFT_JOBS.old.md#archive-20261126-through-1370): 1340~1370 단위별 완료 행(일본어·LAN), 2절 일본어 세부 단위 체크와 단위 공통 완료 기준.
- [1339 정리 전 보관본](LEFT_JOBS.old.md#archive-20261124-through-1339): 1328~1339 단위별 경과, 추가 요구 세 항목의 원 설명.
- [2차 정리 전 보관본](LEFT_JOBS.old.md#archive-20261123-second-through-1327): 0.7의 WB E1288 점검 세부, 1절 검사 교정 단위별 행.
- [1327 전체 보관본](LEFT_JOBS.old.md#archive-20261123-through-1327): 1314~1327 단위별 상태, 0.6~0.8 완료 세부, 3.1 이전 관문1311 표.
- [1310 전체 보관본](LEFT_JOBS.old.md#archive-20261114-through-1310): 1302~1310 경과·끝난 작업 상세·AGENTS 변경 이력표.

주요 기준: [SOURCE_MAP](cpppj/SOURCE_MAP.md)·[디컴파일 신뢰도](docs/exe/decompile-reliability.md)·[제품](docs/exe/cpp-product-1101-20261101.md)·[미션 대응](docs/gameplay/demo-campaign-map.md)·[MCP/session dump](docs/exe/cpp-session-state-dump-20261109.md). DN/WB 요청·상태는 각 인계 문서를 따른다. AGENTS.md는 수정하지 않으며 현행1~15차·DN4~18차·WB4~15차·EL4~15차와 DN 18차 범위는 각 프로젝트에서 유지한다(2026-12-22 `d8598ed8a`의 17·18차는 [DN 3.6](LEFT_JOBS.dotnetpj.md#dotnet-asset-upscaling)·[EL-14](LEFT_JOBS.webpj.md#el-14)·[계획](docs/enhanced-assets-plan-20261222.md), webpj 제외).
