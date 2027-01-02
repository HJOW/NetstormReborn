# LEFT_JOBS — cpppj 현행 상태와 남은 작업

**현재 상태(2027-01-03, CP1615).** 코드는 [1615](docs/ai-cadence-1615-20270102.md)(쉬움의 모든 행동 2배, 스커미시 시작 섬 정리)이다. 그 앞은 [1614](docs/cpp-ci-fix-1614-20270102.md)(GitHub Actions의 시험 실패 8건, 게임 동작은 그대로)이다. 그 앞은 [1613](docs/skirmish-ban-names-20270101.md)(스커미시 금지 유닛의 틀린 이름 넷)이다. 그 앞은 [1612](docs/keep-island-results-endless-dn2524-cp1612-20270101.md)(21차 캠페인의 승패 창 실적, 패배 연출, 무한 모드)이다. 그 앞은 [1611](docs/fort-name-window-20270101.md)(이름 창의 입력 칸이 창 밖으로 나오던 결함 수정)과 [1610](docs/cpp-canon-1610-20270101.md)([1609](docs/cpp-canon-1609-20270101.md) 커스텀 맵 목록 창 개편과 그 페이지 키 수정)이다. 배포 ZIP은 1615 / 11.01이다([배포 기록](docs/release-20270103.md)). 1608은 [업스케일링 기본값을 FSR 3.1로](docs/cpp-canon-1608-20270101.md) 바꿨다. 1607은 [FSR 3.1과 「업스케일링 방법」 옵션, 창 모드 GPU 출력이 느리던 결함 수정](docs/cpp-fsr31-1607-20261231.md)이다. 최종 코드 기본 전체 **5,661/5,661·실패 0**(1614). 다음 제품 번호는 1615다. 1606은 사용자 맵 폴더의 `Guide` 파일도 사용자 제작 캠페인 목록에 넣었다([1606](docs/cpp-canon-1606-20261231.md)). 22차 `nsmap`의 cpppj 구현(편집기 전환, 메시지·번역 편집 화면)이 끝났다. 21차에 난이도별 시작 자금, Arc Spire 업그레이드, 6번째 웨이브부터의 난이도 심화, 업그레이드 비용을 넣은 회수 금액을 넣었다. 희생 의식과 대기실의 음악이 그 상황이 끝날 때까지 이어진다. 도움말 링크가 임의 프로그램을 실행하지 못하게 막았다. 21차 공중 적이 좌우로 퍼져 나온다(사용자 요청). 21차의 붉은 다리가 붙어만 있는 것처럼 보이던 이음새를 네 판본에서 고쳤다(사용자 제보). 21차 캠페인 "Twisted Tide"를 넣고([1595](docs/cpp-canon-1595-20261230.md)) 유닛 업그레이드를 새 정책으로 바꿨다(1596). 18차 「향상된 에셋 사용」은 1594에서 넣었다. 난이도 정책 CP-DIFF-4~9와 튜토리얼 자금 예외를 마쳤고 배포 ZIP 2,114항목 전수·압축 해제본 10경로를 확인했다([1590](docs/testing/cpp-difficulty-1590-20261227.md)). 2026-12-31에 등록한 [22차 커스텀 맵 새 포맷](#nsmap)은 배포본까지 끝났다. 네 판본의 [새 유닛 업그레이드 정책](#keep-your-island-upgrade-2)도 끝났다. 2026-12-30 사용자 결정으로 **16차 FSR 3.1·18차 향상된 에셋·21차 "Twisted Tide"가 cpppj의 [적용 대상](#cpp-stage-16-18-21)이 됐다.** 같은 날 등록한 [메인 메뉴 추가 요구](#main-menu-additions)는 cpppj와 webpj·elecpj에서 끝났고 dotnetpj가 남았다. [CM-BSOD-1](#cm-orig-1)은 전체 11회 충돌 0에서 사용자의 추가 관찰 생략 결정으로 종료했다. 마지막 디컴파일 PC는 **HJOW-Athlon**이며 원문 변경·재디컴파일는 없다.

| 구분 | 남은 일 |
| --- | --- |
| 앞선 작업(2027-01-01, webpj, 완료) | **[23차 webpj용 커스텀 맵](LEFT_JOBS.webpj.md#web-custom-map).** 웹에서 맵 생성·`nsmap` 불러오기·편집·내려받기를 한다([공통 계약](docs/webpj-custom-map-contract-20270101.md)). 첫 단위인 elecpj 편집기에서 LAN 나누기는 [E3088](docs/elecpj-solo-editor-3088-20270101.md)에서, 공유 모듈을 `webpj/www/editor`로 옮기는 일은 [E3089](docs/webpj-shared-editor-3089-20270101.md)에서, 웹 Edit의 맵 생성과 불러오기는 [E3090](docs/webpj-edit-menu-3090-20270101.md)에서, 편집 화면과 Test Battle 확인은 [E3091](docs/webpj-map-editor-play-3091-20270101.md)에서, 네 판본이 서로 여는 확인과 도움말은 [E3092](docs/webpj-custom-map-finish-3092-20270101.md)에서 끝났다. 웹 배포본은 만들지 않았다. cpppj와 dotnetpj는 서로 연 맵을 확인할 때만 쓴다 |
| 앞선 작업(2027-01-02 사용자 제보, 완료) | **[모든 행동의 난이도 배율과 스커미시 시작 섬](#ai-cadence-20270102).** cpppj 1615, webpj·elecpj E3097, dotnetpj 2.529에서 끝났다. 쉬움의 워크샾 간격이 보통의 약 2배가 됐고, 인공지능이 멈추던 시작 섬 아홉 곳을 뺐다. [기록](docs/ai-cadence-1615-20270102.md). cpppj·webpj·elecpj는 배포본까지 만들었고([배포 기록](docs/release-20270103.md)), dotnetpj의 Windows 배포본은 2027-01-03에 DLSS를 넣어 만들었다(실행 확인 남음, [DN](LEFT_JOBS.dotnetpj.md#dn-release-dlss)) |
| 앞선 작업(2027-01-01 등록, 네 가지 완료) | **[새 요구 네 가지](#kyis-results-endless).** ①·②는 네 판본에서 끝났다([E3093](docs/keep-island-results-endless-e3093-20270101.md), [DN 2.524·CP1612·E3094](docs/keep-island-results-endless-dn2524-cp1612-20270101.md)). ③·④도 webpj·elecpj에서 끝났다([E3095](docs/web-setup-panels-e3095-20270101.md)). 모두 2027-01-02 배포본에 들어 있다([배포 기록](docs/release-20270102.md)). CM-SKIRMISH-NAMES도 [끝났다](docs/skirmish-ban-names-20270101.md). ① "Twisted Tide" 승패 창의 실적과 패배 연출, ② 무한 모드 스테이지는 네 판본 공통이고, ③ 시나리오 편집과 ④ 스커미시 설정의 웹 기반 창은 webpj·elecpj만 한다 |
| 앞선 작업(2026-12-30, 소스 점검에서 발견) | [CM-AUD-1 희생 의식과 대기실의 전용 음악](#cm-aud-1). cpppj 1600, webpj·elecpj E3079로 세 판본 모두 끝났다(dotnetpj는 원래 연결돼 있었다) |
| 앞선 작업(2027-01-01, 완료) | **[커스텀 맵 목록 창 개편](#editor-map-list).** 한 줄에 맵 하나, 화살표 페이지 버튼, 검색. cpppj 1609·1610, elecpj E3086, dotnetpj 2.522에서 끝났고 webpj는 제외다. 이어서 [이름 창의 입력 칸](docs/fort-name-window-20270101.md)도 고쳤고, 세 판본의 전체 회귀와 배포본까지 끝났다([배포 기록](docs/release-20270101.md)) |
| 앞선 작업(2026-12-31 등록, 완료) | **[22차 커스텀 맵 새 포맷 `nsmap`](#nsmap).** 공통 자료와 cpppj·elecpj([E3084](docs/elecpj-nsmap-3084-20261231.md))·dotnetpj([2.517~2.519](docs/dotnet-nsmap-2519-20261231.md)) 구현과 서로 여는 확인이 끝났다. 배포본 확인과 맵 제작 안내도 끝났다([배포 기록](docs/nsmap-release-20261231.md)). [CM-GUIDE-1](#cm-guide-1)과 cpppj 전체 회귀도 끝났다([배포 기록](docs/guides-release-20261231.md)). 맨 마지막으로 미룬 [cpppj의 16차 FSR 3.1](#cpp-stage-16-18-21)도 [1607](docs/cpp-fsr31-1607-20261231.md)에서 끝나 **cpppj에 등록된 자동 작업은 없다.** 1607의 전체 회귀와 배포 ZIP도 끝났다([배포 기록](docs/fsr31-release-20261231.md)). 2026-12-30에 등록한 [21차 "Twisted Tide" 추가 조정](#keep-your-island-balance-3)은 네 판본 모두 끝났다([E3080](docs/keep-island-balance-e3080-20261230.md), [2.514·1601](docs/keep-island-balance-dn2514-cp1601-20261230.md)) |
| 앞선 작업(2026-12-30 사용자 지시, 완료) | [21차 유닛 업그레이드 정책 변경](#keep-your-island-upgrade-2). 네 판본 모두 끝났다. 이어서 [cpppj의 16차 FSR 3.1](#cpp-stage-16-18-21)도 1607에서 끝났다 |
| 앞선 작업(2026-12-30 등록, 완료) | **[메인 메뉴 추가 요구](#main-menu-additions).** ① 업데이트·기술 지원 팁 삭제와 ② 도움말 메뉴의 "지식"은 네 판본 공통이고, ③ `homepage.js`는 webpj·elecpj만 한다. ③은 E3071, cpppj의 ①·②는 1593에서 끝났다. webpj·elecpj의 ①·②는 E3072, dotnetpj의 ①·②는 2.510에서 끝났다. **네 판본 모두 완료다.** |
| **cpppj 새 적용 대상(2026-12-30 사용자 결정)** | **[16차 FSR 3.1 옵션, 18차 향상된 에셋, 21차 "Twisted Tide"](#cpp-stage-16-18-21).** **18차(CP-ENH-1~3)는 1594에서 끝났다.** **21차(CP-KYIS-1~6)는 1595·1596에서 끝났다.** **16차(CP-FSR31-1~4)는 [1607](docs/cpp-fsr31-1607-20261231.md)에서 끝났다.** 남은 것은 별도 그래픽 카드와 실제 4K 화면의 사용자 확인이다. |
| 앞선 공통 작업(2026-12-29 등록, 완료) | **① [MCP 메시지 창 도구와 AI 플레이용 조회](#mcp-dialog-play), ② [개선 AI의 사제 안전](#ai-priest-safety).** ①은 네 판본 모두 끝났다. ②도 네 판본 모두 끝났다(1592·2.503·E3064). 그다음 **③ [21차 캠페인 조정](#keep-your-island-tuning)**(시작 자금 1000, 먼 간헐천, 경로 2배)와 ④ [21차 유닛 업그레이드](#keep-your-island-upgrade)도 세 판본에서 끝났다(E3066·E3067·2.505). |
| cpppj·공통 자동 작업 | **[22차 `nsmap`](#nsmap)과 [CM-GUIDE-1](#cm-guide-1)은 전체 회귀와 배포본까지 끝났다.** **21차 [공통 자료 CM-KYIS](#keep-your-island)는 완료(2026-12-29).** [21차 유닛 업그레이드](#keep-your-island-upgrade)도 끝났다. cpppj의 [메인 메뉴 추가 요구](#main-menu-additions)도 1593에서 끝났다. 위의 [새 적용 대상](#cpp-stage-16-18-21)도 모두 끝났다. [맵 목록 창 개편](#editor-map-list)도 1609에서 끝났다. LAN 기도 종료 결함 [CP-PRAY-1](#cp-pray-1)은 1591에서 고쳤다. CP-DIFF-4~9 완료1590, CM-BSOD-1은 전체 11회 충돌 0·사용자 결정으로 추가 관찰 종료. DN·WB·EL은 각 인계의 재개 순서를 따른다. |
| 사용자 확인 | 자연 완주·개선 AI 체감·실물 LAN/WAN·음향·번역·물리 입력 — [0.3](#user-checks) |
| 보류 | CD 10.72(D1), 한국어 선명도(D8), CP/DN 조각 회전(D11), 방어·초반 경제 AI(CP-AIDEF-1) — [0.2](#decisions) |
| 정보 필요 | 알려진 버그 12건의 재현 조건(D4) |

현재 상태·남은 작업·유효한 규칙을 유지한다. 정리 직전 전문·완료 세부·이전 보관본 색인은 [CP1583 보관본](LEFT_JOBS.old.md#archive-20261226-through-1583)에 있다. [dotnetpj](LEFT_JOBS.dotnetpj.md)와 [webpj·elecpj](LEFT_JOBS.webpj.md)는 각 문서가 기준이다.

<a id="project-purpose"></a>

**프로젝트 목적(2026-12-27 사용자 변경, 네 판본 공통).** 지원이 끝난 원본 게임의 복각은 cpppj와 webpj에서 사실상 끝났다(사용자 판단. 멀티플레이를 뺀 캠페인 스테이지 플레이는 완료). 앞으로의 주 목적은 **① 버그 수정, ② 플레이 경험 개선, ③ 새 콘텐츠 추가**다. 이 문서의 단계별 요구(AGENTS.md)와 앞선 사용자 결정은 취소 지시가 없는 한 유지한다. AGENTS.md와 README의 "개요" 문구는 사용자가 직접 고친다.

아래는 이 변경을 작업에 적용하는 방식이다(에이전트의 해석이며, 사용자가 다르게 정하면 고친다).

- **작업 우선순위.** 게임이 멈추거나 진행이 막히는 버그 → 플레이 중 느껴지는 문제 → 개선 → 새 콘텐츠 순으로 본다.
- **원본과의 비교.** 원본 동작은 버그인지 판단하는 기준과 회귀 검사의 기준으로 계속 쓴다. 다만 플레이에 영향이 없는 차이를 원본에 맞추기 위한 작업은 새로 만들지 않는다. 원본과 다르게 개선한 것은 의도적 차이로 기록한다.
- **dotnetpj.** cpppj와 체감 차이가 남아 있어 [플레이 경험 재대조](LEFT_JOBS.dotnetpj.md#dn-experience)를 먼저 한다.
- **새 콘텐츠.** 첫 항목은 [21차 캠페인 "Twisted Tide"](#keep-your-island)다(2026-12-29). 사용자가 정하면 공통 계약 문서를 먼저 쓰고 판본별 작업을 등록한다. 저장 파일·커스텀 맵·LAN 통신·모드 API의 호환에 주는 영향을 계약에 적는다.
- **Linux x64.** 이 PC의 WSL에서 시험할 수 있어 dotnetpj와 elecpj의 작업 대상으로 더했다. elecpj 배포본은 실행되고 dotnetpj는 시작 직후 멈춘다. cpppj는 Windows 전용이라 대상이 아니다. [확인 기록](docs/linux-wsl-check-20261227.md)
- **그대로인 것.** 원본 폴더 보호, 외부 접속 제한, 보류 항목의 재개 조건, 네 판본에 공통 변경을 전달하는 규칙.

<a id="now"></a>

## 0. 현재 작업판

### 0.1 현재 위치와 재개 기준

<a id="next-cp"></a>

**재개 기준.** 난이도 계산·아군 자금·동맹 전략·실제 경로·튜토리얼 예외·배포 관문은 **CP1586~1590(CP-DIFF-4~9) 완료**다. [CP-PRAY-1](#cp-pray-1)과 CP-MCP-1~4는 **CP1591 완료**다. 2026-12-30에 등록한 [0.29](#main-menu-additions)는 **CP1593 완료**이고 18차는 **CP1594**, 21차는 **CP1595~1598·1601 완료**이고 다음 제품 단위는 **1602**다. **다음 작업은 2026-12-31에 등록한 [22차 `nsmap`](#nsmap)이고, 16차는 그 뒤 맨 마지막에 한다.** 2026-12-29에 등록한 두 공통 작업([0.27](#mcp-dialog-play)·[0.28](#ai-priest-safety))은 끝났다. CM-BSOD-1은 전체 11회 충돌 0에서 사용자가 “10회 정도면 충분”하다고 정해 추가 관찰을 종료했다. 12회차 사용자 중단은 완료 횟수에 포함하지 않는다. CM-CI-2는 사용자 결과 대기이고, D1/D8/D11·CP-AIDEF-1 보류와 0.3의 사용자 직접 확인은 재개하지 않는다.

- [x] **CP-DIFF-4 정책 계약·계산기 갱신(1586 완료).** [0.17의 새 수치](#difficulty-system-change)를 공통 계약과 `AiDifficulty` 계산기에 반영한다. 완료 기준: 아주 어려움 채취 목표가 기존 +2이고 어려움은 +1이며, 5단계의 주기·자금·채취 수·간헐천 및 정수 경계 집중 검사가 통과한다. **결과:** 계산 10/10·실제 미션 초기화 포함 28/28, 실패 0. [1586](docs/testing/cpp-difficulty-1586-20261227.md)
- [x] **CP-DIFF-5 플레이어·동맹 시작 자금 연결(1587 완료).** 쉬움 +1000·아주 쉬움 +2000을 미션의 플레이어·동맹 기본 자금에 더한다. 완료 기준: 실제 새 미션/스커미시 초기화에서 대상별 SP가 맞고, 적에게 아군 보너스가 들어가거나 저장 복원·AI 재생성에서 중복 가산되지 않는다. **결과:** 실제 미션/재시작 포함 30/30·Client/스커미시 원천 14/14, 실패 0. 실제 창 통합은 CP-DIFF-7이다. [1587](docs/testing/cpp-difficulty-1587-20261227.md)
- [x] **CP-DIFF-6 아주 쉬움 동맹 개선 AI 연결(1588 완료).** 기존 `Improved20`을 일반 동맹 AI에도 정책에 따라 선택한다. 완료 기준: 아주 쉬움 동맹만 새로 개선 AI를 쓰고, 어려움·아주 어려움 적/시험용 아군의 기존 선택과 보통의 기존 AI가 집중 검사에서 유지된다. **결과:** 전략/연결 142/142·실제 미션 포함 30/30, 실패 0. [1588](docs/testing/cpp-difficulty-1588-20261227.md)
- [x] **CP-DIFF-7 실제 경로·회귀 확인(1589 완료).** 캠페인·스커미시의 새 자금/채취 수/AI 선택, 숨김·해금·저장·Reset All을 확인한다. 완료 기준: 관련 집중 검사와 허용된 실제 실행의 결과·한계를 기록하고, 데모·편집/Test Battle·LAN에 새 보너스가 유입되지 않으며 보통 기준선이 유지된다. **결과:** 집중 32/32·실제 일반 미션/스커미시 7실행·메뉴 5실행·튜토리얼 3실행 통과. 튜토리얼 예외 사용자 결정을 반영했다. [1589](docs/testing/cpp-difficulty-1589-20261227.md)
  - **검토할 것(DN 2.487·WB E3038에서 발견).** 튜토리얼 1은 보유 SP가 200·600을 넘으면 다음 단계로 간다. 쉬움 계열의 +1000/+2000을 더하면 채취 수업이 건너뛰어지므로 두 판본은 튜토리얼 1~6의 플레이어 가산을 뺐다. cpppj 1587에는 이 예외가 없다. [근거](docs/dotnet-difficulty-2487-20261227.md)
- [x] **CP-DIFF-9 튜토리얼의 동맹·적 AI 시작 자금 제외(1590 구현·집중 완료).** 사용자 결정(2026-12-27)은 보유 자금 정책 전체에서 튜토리얼을 빼는 것이다. CP1589는 플레이어만 뺐다. 완료 기준: 튜토리얼 1~6에서 동맹·적 AI의 시작 자금이 다섯 난이도 모두 대본 값이고 주기·채취 수·전략은 그대로다. DN2.488·WB/EL E3039와 같은 경계다. CPP는 6개 튜토리얼×5단계 자금을 실제 Session으로 대조해 집중 32/32 통과했다. 배포/최종 전체도 CP-DIFF-8에서 확인했다. [근거](docs/difficulty-tutorial-money-20261227.md)
- [x] **CP-DIFF-8 타 판본 전달·배포 관문(1590 완료).** 구현 결과를 DN·WB/EL 대응 코드와 대조하고 각 인계에 완료 기준이 있는 후속을 등록한다. 완료 기준: 공통 계약·대응표·인계가 일치하고, cpppj 전체 검사와 새 ZIP/압축 해제본 확인을 마친 뒤에만 이번 정책을 완료로 바꾼다. 전체 검사 전 CM-BSOD-1을 따른다. **결과:** 최종 전체 5,574/5,574·실패 0, ZIP 2,114항목 전수·압축 해제본 10경로·QuickJS 6/6, DN/WB·EL 후속 등록 완료. [1590](docs/testing/cpp-difficulty-1590-20261227.md)

- [x] **번역표 보충(2026-12-29).** cpppj 한국어에서 `Build 썬 워크샾`처럼 영어가 남던 건설 메뉴와 전투 안내·채팅 도우미 문구를 공통 표에 더했다([E3062](docs/build-menu-translation-3062-20261229.md)). 코드 변경은 없고, 배포 ZIP 1590에는 들어 있지 않으므로 다음 ZIP에 반영된다.
- [x] <a id="cp-pray-1"></a>**CP-PRAY-1 LAN 전투의 「Pray」 종료 — 1591 완료(2026-12-29).** 허용 목록에 명령을 넣었고 LAN 전투에서 기도·시전까지 확인했다([기록](docs/cpp-canon-1591-20261229.md)). 새 ZIP은 1592와 함께 만든다. 처음 기록: LAN 전투에서 사제 메뉴 → Pray → Devastation을 누르면 cpppj가 종료된다(`원본 메뉴 항목 명령 미연결: 50331870`). `cpppj/src/client/UberGump.cpp` 477행의 허용 목록에 `0x030000de`가 없다. 그 뒤의 처리(`CampaignObjectMenuClient::Command`)는 있다. 캠페인·스커미시에는 이 항목이 나오지 않는다. 완료 기준: 명령을 연결한 뒤 LAN 전투에서 기도 완료와 주문 시전까지 종료 없이 확인하고 새 ZIP을 만든다. 재현 방법은 [DN 2.497](docs/dotnet-canon-2497-20261229.md).
- [ ] **CP-AIDEF-1 [보류] 방어·초반 경제 개선.** 사용자 답은 “나중에 결정”(2026-12-24)이다. 재개하면 위협 평가와 수집 우선순위를 조정하고 같은 시드·미션으로 기존/개선 전략을 비교한다. 승률 개선과 원본에서 달라진 범위를 기록해야 완료다. 옛 이름 CP-AI20-T2는 쓰지 않는다.
- [ ] **CP-LPRC-5 [보류] 조각 회전 대체** — D11과 [0.13](#long-press-right-click).
- [ ] **D8 [보류] 한국어 선명도 세 항목** — [0.7](#korean-font-change).
- [ ] **CD-R1~R4 [보류] CD 10.72 실행 복원** — [세부 단위](#cd1072-resume).

| 구분 | 현재 기준 |
| --- | --- |
| 제품·배포 | 제품·ZIP 1606(`dist/`, 2,220항목, 247MB. 압축 해제본에서 `nsmap`과 사용자 캠페인 확인, [배포 기록](docs/guides-release-20261231.md)). 앞의 ZIP 1601( 2,220항목, 247MB. 압축 해제본에서 21차 추가 조정 확인. 장면 음악은 1600 ZIP, 도움말 링크 차단은 1599 ZIP, 공중 적의 등장은 1598 ZIP, 다리 이음새는 1597 ZIP, 새 업그레이드 정책은 1596 ZIP, "Twisted Tide"의 여섯 언어 목록과 승리·패배는 1595 ZIP에서 확인). 배포 전수 관문은 1590에서 했다: 저장소 원천 2,114항목 전수·설치 파일 불변·압축 해제본 난이도/스커미시/튜토리얼 10경로·QuickJS 6/6. [해시](#baseline-values) |
| 회귀 | 최종 코드 기본 전체 5,638/5,638·실패 0(1603). CM-BSOD-1은 전체 11회 충돌 0·사용자 결정으로 추가 관찰 종료. 선택형·GUI 전체의 최신 반복 실행을 뜻하지 않는다. |
| LAN | 한 PC에서 상대 봇·재접속·서버 인수·건설·기존 ID 복구·직접 IP·희생·랭크까지 확인. **D9: 새 ID 중도 참가는 추가하지 않는다.** [봇 안내](docs/testing/cpp-lan-opponent-guide.md) |
| DN | 제품 2.521(FSR 3.1을 쓸 수 없으면 저장값도 FSR 1.0으로, 사용자 맵 폴더의 `Guide` 파일, 22차 `nsmap` 편집기, 업데이트 팁 삭제와 메인 메뉴의 "지식", 21차 플레이 의견 여섯 가지·조각 모양 경로·검붉은 다리·적 3배·새 이름, Linux의 인트로 영상과 모드, 21차 유닛 업그레이드). 전체 회귀 2.519 실패 0(11,823). 배포본은 2.520이다([배포 기록](docs/guides-release-20261231.md)). CP1577·1579 반영, 일본어 글꼴·새 ZIP·`moddev` 동봉 완료. [DN 재개 순서](LEFT_JOBS.dotnetpj.md#autonomous-order) |
| WB·EL | E3070(21차 플레이 의견 여섯 가지·조각 모양 경로·검붉은 다리·적 3배·새 이름). Linux x64는 배포본에서 플레이·편집·LAN을 확인했고 사람이 듣는 소리만 남았다. CP1577·1579와 대응표 후속은 E3027·E3029 완료. EL 모드 문서 배포는 E3031 완료, Electron 전체 4,131/4,131. 두 컴퓨터의 메타 전투 시작·복귀를 확인했다([E3043](docs/elecpj-meta-two-pc-3043-20261228.md)). elecpj가 첫 실행 때 맞춤법 사전을 외부에서 받던 것을 없앴다([E3044](docs/elecpj-external-dictionary-3044-20261228.md)). 남은 것은 종료 지연 관찰·실물 검증·사용자 확인이다. [WB·EL 재개 순서](LEFT_JOBS.webpj.md#next) |

**현행 지침.** 2026-12-31에 사용자가 AGENTS.md에 22차(커스텀 맵 새 포맷)를 더했고 [0.34](#nsmap)에 등록했다(커밋 `c361c1f08`). 그 앞은 **`837956303`(2026-12-30, 21차 시작 자금과 Arc Spire 업그레이드)**이 최신이고 [0.33](#keep-your-island-balance-3)에 등록했다. 그 앞의 `b35b045a9`(배포판은 `dist`에 만든다)는 6절 16번 규칙과 같다. `69e76d135`(21차 업그레이드 정책 변경)는 [0.31](#keep-your-island-upgrade-2)에서 끝났다. 같은 날 `8e92ff5e8`·`396ec51af`는 16~18차·21차를 cpppj와 웹의 요구로 옮겼다. 그 앞은 `32d55af05`(2026-12-29, 21차 캠페인 이름을 "Twisted Tide"로)와 `a9fee3170`(21차 유닛 업그레이드)이다. 추가된 요구는 [0.26](#keep-your-island-upgrade)에 등록했다. 그 앞의 `adc2a658c`(21차 시작 자금 1000)는 CM-KYIS-04에서, `c3d0ed6a9`(4차 MCP 확장)는 [0.27](#mcp-dialog-play)에서 반영했다. 그 앞의 난이도 정책 변경(`7e3c5b148`)에 따른 쉬움·아주 쉬움의 플레이어/동맹 시작 자금 가산, 아주 쉬움 동맹 개선 AI, 아주 어려움 채취 유닛 +2를 [0.17](#difficulty-system-change)과 CP-DIFF-4~9에서 완료했다. 이전의 구체적 사용자 결정은 취소 지시가 없는 한 유지한다. cpppj의 설정·진행·fort/english·LAN 패킷이나 공통 복원 동작이 바뀌면 DN·WB/EL 대응 파일을 대조하고 각 인계에 후속을 등록한다.

<a id="local-inputs"></a>

**로컬 입력 자료.** `originals`·`originalCD`는 사용자 커밋 `25ed69a33`·`f9de99618`로 Git 추적에서 빠졌지만 이 PC에는 남아 있다. 새 체크아웃에 원본·디컴파일 결과·Release가 있다고 가정하지 않는다([영향과 남은 일](#cm-orig-1)). 2026-12-26 HJOW-Athlon에서는 `extracted/refined/`와 Release EXE/R도 존재함을 확인했다. 원본·CD 파일 보호 규칙과 재디컴파일 호스트 확인 규칙은 유지한다.

<a id="cm-orig-1"></a>

**원본 폴더를 Git에서 뺀 영향(CM-ORIG, 2026-12-26).** 이 PC에서는 원본 폴더가 남아 있어 드러나지 않지만, 새 체크아웃·GitHub Actions에서는 원본을 읽던 빌드·배포·시험이 달라진다.

- [x] **CM-ORIG-1 인트로 영상을 cpppj 에셋에 포함(사용자 요청).** `originalCD/MOVIE`의 `englishintro2x.smk`·`germanintro2x.smk`를 [cpppj/assets/MOVIE](cpppj/assets/MOVIE)에 바이트 그대로 담았다(약 63MB, SHA-256 앞자리 `bd180bee`·`df3c0ac5`). cpppj 배포 스크립트, dotnetpj 빌드·소스 배포판, 루트 소스 배포판, 배포 대조 도구, 두 판본의 해독기 시험이 이 자리를 읽는다. 그 전에는 CD 폴더가 없으면 dotnetpj 빌드가 오류로 멈추고 cpppj 배포판에 영상이 빠졌다. 확인: cpppj 배포 ZIP 2,138항목 전수 대조, dotnetpj 소스 배포 ZIP을 저장소 밖에 풀어 Release 빌드(오류 0), dotnetpj 영상 시험 8/8, cpppj 해독기 시험 3/3, 소스 배포 집중 검사 106개 단언. `.sh` 소스 배포 스크립트는 파일 배치까지 확인했고, 이 PC의 Git Bash에 `zip`과 실제 `python3`가 없어 압축 단계는 확인하지 못했다. 제품 번호·실행 파일은 그대로다.
- [x] **CM-ORIG-1b webpj·elecpj의 인트로 경로 점검(사용자 요청).** webpj는 영상을 쓰지 않아 해당이 없다(E1202). elecpj는 같은 날 사용자 지시로 재생을 구현했고(E3035) 저장소의 `cpppj/assets/MOVIE`를 쓴다. "인트로 봄" 표시(`intro=1`)는 cpppj와 같은 형식으로 `options.cfg`에 저장한다. [E3035](docs/elecpj-intro-movie-3035-20261226.md)
- [x] **CM-ORIG-2 elecpj 편집 맵 원천(2026-12-26 사용자 결정, E3036).** `originals/d`의 지도 432개·본문·`!rootservers.dat` 1,017개를 [assets/original-maps/d](assets/original-maps/d)에 원본 바이트로 담았고 개발 실행·배포판·소스 배포판이 이 자리를 먼저 읽는다. [근거](docs/originals-free-build-20261227.md)
- [x] **CM-ORIG-4 cpppj 배포판의 게임 데이터 원천(2026-12-27, CP1584).** `originals`가 없으면 `assets/game-data`와 `assets/original-maps`로 만든다. 원본 실행 파일에서 읽던 커서 18개를 제품에 넣어 원본 EXE가 없어도 같은 그림을 쓴다. 두 원천의 ZIP은 원본 EXE·색 캐시·맵 제작자 메모 등 24개를 빼면 게임 파일이 모두 같다. [근거](docs/originals-free-build-20261227.md)
- [x] **CM-ORIG-3 원본 파일을 직접 읽는 시험(D15 ②, 2026-12-27).** 원본 폴더가 없어도 네 판본의 시험이 실패 없이 돈다. 10.78 자료를 읽는 시험은 저장소 사본을 읽고, 원본 `Netstorm.exe`나 CD판이 꼭 필요한 시험만 파일이 없을 때 건너뛴다(cpppj 27건, dotnetpj 10건, webpj 1건, elecpj 1건). 새 시험은 원본 폴더를 직접 읽지 말고 `cpppj/tests/OriginalInputs.h`, `dotnetpj/tests/Shared/OriginalInputs.cs`, `elecpj/tests/original-input.mjs`를 쓴다. `assets/game-data`에는 원본과 다른 파일(단가를 조정한 TYPE 두 개, 옛 `TEST02`, 줄바꿈이 다른 본문)이 있으므로 원본과 같다고 가정하지 않는다. [근거](docs/originals-free-build-20261227.md#original-tests)
- [x] **CM-BSOD-1 개발 PC 블루스크린과 `ClientOptionsDisk` 시험(2026-12-27, 추가 관찰 종료).** 12월 중지 오류 7건이 이 시험 도중에 발생했다. Acronis 보호 해제 후 단독 시험 20회와 전체 **11회에서 충돌 0회**였고, 사용자가 “10회 정도면 충분하니 건너뛰어줘”라고 정해 기존 20회 목표를 생략했다. 진행 중 12회차는 사용자 요청으로 중단해 완료 횟수에서 제외했다. 원인 확정은 아니며 새 중지 오류 발생 시 이 기록으로 다시 조사한다. 추가 반복은 재개 지시 전 수행하지 않는다. [조사 기록](docs/testing/windows-bsod-options-disk-20261227.md)
- [x] **CM-CI-1 GitHub Actions의 경로 길이 검사(2026-12-27).** 검사가 첫 단계에서 멈추던 원인 세 가지를 고쳤다. (1) 파일명 40자·폴더 24자 상한에 5,732건이 걸렸다. 이름을 바꾸지 않고 상한을 64자로 맞췄다. 긴 경로 오류를 실제로 막는 상대경로 160자·절대경로 200자 기준은 그대로이고 넘는 파일이 없다([기준](docs/path-rules.md)). (2) 출력 인코딩이 cp1252인 환경에서는 한글을 쓰다가 `UnicodeEncodeError`로 끝났다. 도구가 UTF-8로 쓰게 했다. (3) `dotnetpj/build-smacker.ps1`·`build-script.ps1`은 `Visual Studio 17 2022` 생성기를 지정하는데 GitHub 안내에서 `windows-latest`가 Visual Studio 2026 이미지로 바뀌어, Windows 작업을 `windows-2022`로 고정했다. 확인(HJOW-Athlon): 검사 40,921개 위반 0·종료 0(cp1252 출력에서도 같음), 65자 이름은 거부, CI와 같은 cpppj 구성·전체 대상 빌드와 dotnetpj 솔루션 빌드 종료 0.
- [ ] **CM-CI-2 [사용자] GitHub Actions 실제 실행 결과.** 첫 결과(2026-12-27, `20261227-09`)를 사용자가 전달했다. dotnetpj는 두 OS 모두 경로 검사와 빌드를 지나 시험에서 실패했다. cpppj 작업의 결과는 받지 못했다.
  - **Ubuntu:** `Netstorm.Client.Tests` 384건 실패 뒤 시험 프로세스가 139로 죽었다. 전달받은 로그(일부 생략)의 실패는 모두 미션 소리 장치가 Windows 전용이라는 예외였다. 리눅스 지원은 미착수([R10](LEFT_JOBS.dotnetpj.md#r10-detail))이므로 CI의 Linux 작업은 전체 빌드와 OS에 매이지 않는 세 프로젝트(Core·Assets·Upscale) 시험만 한다. Windows 검색 장치를 부르는 Assets 시험 1건은 다른 OS에서 건너뛴다.
  - **Windows:** Client 1건 실패의 이름을 `20261227-10` 결과에서 확인했다. `OpenGlFsrPresenterTests.UpscalesWithOrientationAndRestoresState`이며, GitHub 러너에 OpenGL framebuffer_object를 지원하는 그래픽 장치가 없어 MonoGame이 장치를 만들지 못했다. 실제 GPU가 있어야 하는 시험이므로 바로 그 오류일 때만 건너뛰고, 다른 이유의 장치 생성 실패는 그대로 실패로 둔다. 확인(HJOW-Athlon): GPU 있음 통과, 같은 오류를 일으키면 건너뜀, 다른 오류는 실패. GitHub에서는 이 시험이 건너뜀으로 남으므로 FSR 실제 출력은 GPU가 있는 PC에서 확인한다.
  - **진단 보강:** `tools/ci_test_failures.py`가 실패한 시험의 이름·오류를 마지막 단계와 실행 요약 화면에 모아 보여 준다.
  - **두 번째 결과(`20261227-10`, 두 OS 공통):** Core 4,980건 중 `CppPortMapTests.PortMapBasesResolveToCommitObjects` 1건 실패. CI가 최근 커밋만 내려받아 `PORT_MAP.tsv`의 기준 커밋이 없었다. dotnetpj 작업이 전체 커밋 이력을 받되 지난 파일 내용은 빼도록(`fetch-depth: 0`, `filter: blob:none`) 고쳤다. 로컬 복제로 확인: 최근 커밋만 받으면 고유 기준 커밋 956개가 모두 없어 같은 오류, 고친 방식이면 956개가 모두 있고 시험도 통과. GitHub 재실행 확인은 남았다. Windows에서도 같은 시험이 실패했고 Assets 405건·Upscale 15건은 통과했다. Ubuntu의 Assets·Upscale 결과는 전달받은 내용에 없었다.
  - **세 번째 결과(2026-12-27, 사용자 전달):** 위 두 수정이 들어간 실행에서 dotnetpj 작업은 Windows와 Ubuntu 모두 빌드·시험이 성공했다. cpppj 작업은 아직 실행 중이라 결과를 기다린다.
  - **네 번째 결과(2027-01-02, 사용자 전달, `cpp-build-test`):** 빌드는 지나고 시험에서 검사 8개가 실패했다. GitHub의 짧은 TEMP 경로(`RUNNER~1`)로 생긴 시험 쪽 문제 7개와 Visual Studio 2022에서만 나는 정규식 예외 1개였다. 같은 조건을 만들어 8개를 재현했고 [CP1614](docs/cpp-ci-fix-1614-20270102.md)에서 모두 고쳤다. dotnetpj 작업은 최근 실행에서 두 OS 모두 성공이다. 남은 것은 사용자가 올린 뒤의 `cpp-build-test` 성공 확인이다.
  - 완료 기준: 위 수정이 들어간 실행에서 dotnetpj 두 작업과 cpppj 작업이 끝까지 통과한다.
- [x] **CM-CI-3 cpppj CI의 병렬 빌드와 실패 시험 모아 보기(2027-01-02 사용자 지시).** 빌드에 `build-cpppj.ps1`과 같은 병렬 옵션을 코어 수만큼 넣었다(전에는 차례로 빌드해 약 3시간). 시험이 실패하면 `tools/ci_cpp_test_failures.py`가 실패한 시험의 이름과 위치를 마지막 단계와 실행 요약 화면에 보여 주고, 도중에 죽었으면 마지막으로 끝난 시험을 알린다. 짝을 짓기 위해 `TestMain.cpp`가 시험마다 출력을 내보낸다. 확인(HJOW-Athlon): Visual Studio 2022와 CI의 명령 그대로 새 폴더에 전체 빌드 종료 0(10개 병렬 1,958초), 그 결과물로 5,661건 실패 0, 일부러 낸 실패 4건의 이름과 위치 표시. GitHub에서 줄어드는 시간은 CM-CI-2의 실행에서 함께 본다.
<a id="cm-vs-1"></a>

- [x] **CM-VS-1 빌드 도구를 Visual Studio 2026 / Build Tools 2026으로(2027-01-02 사용자 지시).** cpppj·dotnetpj·threepj의 빌드 요구사항을 2022에서 올렸다. CMake는 2026 생성기가 생긴 4.2 이상이 필요하다.
  - **바뀐 것:** cpppj는 2026보다 낮은 MSVC를 구성 단계에서 거절하고, 프리셋 이름이 `vs2022`에서 `vs2026`이 됐다. 배포 스크립트는 2026 이상의 런타임 DLL만 VS 폴더에서 찾는다. dotnetpj·threepj의 `build-script.ps1`·`build-smacker.ps1`은 2026 생성기를 쓰고, 2022로 만든 캐시가 남아 있으면 새로 만든다. `PREPARE.ps1`은 2026(18.x)과 CMake 4.2 이상을 점검·설치한다. CI는 `windows-2025-vs2026` 이미지를 쓴다.
  - **확인(HJOW-Athlon, VS 18.13, MSVC 14.52):** dotnetpj·threepj Release 빌드 오류 0, 두 DLL을 쓰는 dotnetpj 시험 15건과 threepj 시험 68건 실패 0, cpppj 2022 거절과 2026 프리셋 구성, cpppj·dotnetpj 배포 ZIP 생성(임시 폴더).
  - **하지 않은 것:** 전체 회귀, 새 배포본, GitHub에서의 CI 실행(push 필요), `PREPARE.ps1`의 실제 설치, ARM64 빌드. 게임 코드는 바꾸지 않아 제품 번호는 그대로다. threepj는 배포 스크립트가 아직 없다(TP-5). 2022만 있는 PC는 2026을 설치해야 한다.


- [x] **CM-VS-2 빌드 도구 후보에 Visual Studio 2026 Insiders 추가(2027-01-02 사용자 지시).** 정식판이나 Build Tools 2026이 없어도 Insiders로 cpppj·dotnetpj·threepj를 빌드한다.
  - **바뀐 것:** `vswhere`는 `-prerelease`가 없으면 Insiders 채널을 빼므로 `build-cpppj.ps1`·`package-cpppj.ps1`·`PREPARE.ps1`의 조회에 넣었다. cpppj 배포 스크립트는 실행 파일을 빌드한 Visual Studio의 런타임 DLL을 먼저 쓴다. dotnetpj·threepj는 새 `find-cmake.ps1`이 CMake를 PATH에서 찾고, 없거나 4.2보다 낮으면 Visual Studio에 든 것을 쓴다. 정식판과 Insiders가 함께 있으면 컴파일러는 CMake가 고른다([직접 정하는 법](docs/cpp-build.md)).
  - **확인(HJOW-X3D, VS 18.13.2, MSVC 14.52):** cpppj 게임 빌드와 배포 ZIP(임시 폴더), dotnetpj·threepj Release 빌드 오류 0, PATH에서 CMake를 뺀 네이티브 DLL 4개 빌드, dotnetpj의 영상·스크립트 관련 시험 247건, threepj 시험 68건, 소스 배포 검사 110건 실패 0.
  - **하지 않은 것:** 이 PC의 VS는 설치 폴더 이름만 `Insiders`이고 채널은 정식판(`VisualStudio.18.Release`)이다. Insiders 채널만 있는 경우는 가짜 `vswhere`로 탐색까지만 보았고, 실제 Insiders 채널 설치로 빌드하지는 않았다. 전체 회귀와 새 배포본도 하지 않았다. 게임 코드는 그대로라 제품 번호도 그대로다.

- [x] **CM-VS-3 빌드·배포 스크립트 점검과 수정(2027-01-02 사용자 지시).** 점검에서 찾은 여덟 가지를 고쳤다.
  - **cpppj:** 두 스크립트의 탐색 코드를 `cpppj/cmake-tools.ps1`로 합쳤다. PATH에 `cmake`가 여럿이면 실패하던 것과 4.2보다 낮은 CMake를 그대로 쓰던 것을 고쳤다. 2022로 구성했거나 지워진 Visual Studio를 가리키는 빌드 폴더는 새로 구성한다. `-TestTarget a,b`와 `-DryRun` 표시도 고쳤다.
  - **dotnetpj·threepj:** 구성에 쓴 Visual Studio가 지워지면 네이티브 DLL 캐시를 새로 만든다. dotnetpj 배포본은 `R.exe`가 cpppj 소스보다 오래되면 경고하고, 서버와 런타임의 버전·해시를 `BUILD_INFO.txt`에 적는다. 런타임 DLL은 Visual Studio 재배포 폴더와 `System32` 가운데 버전이 높은 쪽을 쓴다.
  - **elecpj:** `package-windows.ps1`을 PowerShell 창에서 직접 부를 때의 상대 경로를 현재 위치 기준으로 읽는다.
  - **확인(HJOW-X3D):** 위 상황을 임시 폴더에서 다시 만들어 통과했다. 2022 캐시가 남은 저장소 사본에서 cpppj 배포 ZIP, 이 저장소에서 dotnetpj 배포 ZIP을 만들었고(모두 임시 폴더), threepj Release 빌드 오류 0, 소스 배포 검사 111건 실패 0이다.
  - **하지 않은 것:** webpj·elecpj 배포본 제작, 리눅스·맥 스크립트 실행, 새 배포본. 게임 코드는 그대로라 제품 번호도 그대로다.
  - **전체 회귀(2027-01-02, HJOW-Athlon, 커밋 `5f97960d3`, 사용자 요청):** 세 프로젝트를 Release로 빌드(오류 0)한 뒤 cpppj 5,661, dotnetpj 11,851(Assets 418, Core 4,979, Client 6,439, Upscale 15), threepj 68건 모두 실패 0이다. 소스 배포 검사 111건도 통과했다. cpppj는 이름별로 나눠 실행하고 `--list`의 5,661개가 모두 실행된 것을 대조했다. dotnetpj의 실제 음향 장치 시험 2건은 전과 같이 돌리지 않았다. 사용자 저장 폴더는 전후 해시가 같다. 이어서 elecpj 전체 4,201건도 실패 0이다. webpj는 돌리지 않았다.

<a id="cpp-end-handoff"></a>

**타 판본 전달 상태(2026-12-26).** CP1547~1572는 DN·WB/EL 모두 반영했다. CP1577 자금의 고정 1,200 관문·수집자 사전 검사 차이도 DN2.474~2.476 / WB E3027에서 끝났다. CP1578 희생·사제 해방은 이미 같고, CP1579 로딩 글꼴·지원 문구는 DN2.475, 웹 지원 문구는 E3027, EL 메타 안내 확인은 E3029로 닫았다. 상세 판정은 [DN](LEFT_JOBS.dotnetpj.md#cpp-end-1580)·[WB/EL](LEFT_JOBS.webpj.md#cpp-1577-1580)을 따른다. CP1580 회귀를 다른 판본의 회귀로 세지 않는다.

<a id="user-requests-20261123"></a>

방향키 카메라·한국어 ESC·Copyright(1328~1330)는 완료다. 글자 입력·조각 회전의 방향키 처리가 카메라보다 우선한다. [방향키 계약](docs/exe/cpp-arrow-camera-1328-20261123.md)

<a id="tutorial-next-condition"></a>

튜토리얼 6편·40단계의 진행 조건 안내(1371~1372)는 네 판본에 반영했다. 오른쪽 아래 글자만 표시하며 후반 포획·희생·승리의 자연 진행은 사용자 확인이다. [공통 계약](docs/tutorial-objectives-porting-20261127.md)

<a id="decisions"></a>

### 0.2 사용자 결정/정보 대기

<a id="user-decisions-20261226"></a>

**2026-12-26 사용자 결정 4건.**

| 사용자 결정 | 적용 대상과 상태 |
| --- | --- |
| elecpj LAN 서버는 다른 네트워크의 참가자도 받는다. | elecpj의 일반 LAN 범위에 대한 명시적 예외 결정이다. EL-RMT-01~06은 E3028 완료, 실제 다른 네트워크 시험(-07)·대기실 범위 결정(-08)은 남았다. [EL-RMT](LEFT_JOBS.webpj.md#el-remote-players)를 따른다. cpppj `R.exe`의 기본값(같은 LAN만 수락, `rootAllowRemoteConnections=1`로 허용)은 바꾸지 않는다. |
| elecpj 메타맵 채팅 단추 아래 18픽셀 차이를 맞추는 일은 보류한다. | elecpj EL-9-89. 지시 전에는 착수하지 않는다. |
| 일본어 글꼴은 NotoSansJP를 사용해야 한다. | 네 판본 공통. 네 판본 모두 쓴다. dotnetpj는 2.475에서 바꿨다([DN-LANG-3](LEFT_JOBS.dotnetpj.md#dotnet-language-expansion)). 공통 기준은 [0.7](#japanese-font). |
| 영어·독일어 외 언어의 첫 실행 인트로는 일단 보류했다가, 같은 날 "영어판과 독일어판은 기존 그대로, 그외 언어는 영어판으로"로 정했다. | D14 완료(아래 표). |

별도 지시 전에는 아래 현행 기준을 유지한다.

| ID | 항목 | 현행 기준 / 필요한 결정 |
| --- | --- | --- |
| D1 | CD10.72 범위·CD 정책 | **CD판 실행 복원은 보류**. 재개 시 메뉴+튜토리얼 최소 범위부터 권고하며 세부 단위는 [CD-R1~R4](#cd1072-resume)다. 로컬 `CDDir`+표시 파일로 확인하며 CD 삽입 대기·온라인 검증은 복구하지 않는다. 언어 확장의 선행 작업인 CD 번역 자료 조사·재사용 계획은 이 보류와 구별한다([2.2](#language-expansion)). |
| D2·D3 | 출력 프레임, 6개 언어 | 결정·구현 완료. 계약은 [0.9](#output-frame-quality)·[2.2](#language-expansion)다. |
| D4 | 알려진 버그12건 | NB28 설계 기준, NB01/06/13/14/19/21/25/26/27/32/33 재현 조건·올바른 동작이 필요하다. [건별 필요한 자료](docs/exe/cpp-known-bugs-status-20261111.md). |
| D5 | NB04·NB29 공식 | 현행 Even 구역 순서 섞기·6명 이후 인당 간헐천6개 증가 공식을 유지한다. 변경 목표가 주어질 때만 조정한다. |
| D6 | 스커미시 시작 섬 | 현행20개 모양 후보·사람 남쪽(소유자1)을 유지한다(1503~1504에서 지면 밖 후보 2개 제외). 위치/모양 확장은 선택 사항이다. |
| D7 | QuickJS 모딩 | 네 판본 완료. 공개 API와 파일·네트워크·OS 비노출 경계를 유지한다. [0.10](#cpp-modding) |
| D8 | 한국어 글자 선명도(2026-11-23 기록, 일부 보류) | ① 전체화면 확대 방식: 현행 픽셀 중심 최근접 비정수 확대(`ScreenPresentation.cpp` `ScaleScreenPresentation`)를 유지할지, 정수 최근접 뒤 부드러운 축소(webpj `sharp`)나 8차 안티앨리어싱·FSR 경로와 묶을지. ② '고해상도 글자 층'(아래 0.7) 채택 여부와 글꼴(갈무리11 정수배 또는 Noto Sans KR 등 외곽선 글꼴; AGENTS.md 지정은 현재 갈무리11). ③ 한국어 큰 슬롯 배율을 webpj(제목 2배)와 맞출지. 이 세 가지는 결정 전 현행 유지. ①에는 DN의 전체화면 배율도 포함한다(DN은 정수 배율이라 1080p에서 1024×768이 1배, cpppj는 화면비 맞춤 — [DN 2.389](docs/dotnet-canon-2389-20261223.md)). **굵기는 2026-12-20 사용자 요청으로 한국어·일본어 모두 일반으로 확정했고 cpppj(CP-FONT-1)·dotnetpj(2.357)에 적용했다([0.18](#font-weight-normal)).** |
| D9 | 진행 중 LAN의 새 ID 참가 | **1380 사용자 결정 완료(2026-11-27): 원본대로 유지, 새 ID 중도 참가 기능은 추가하지 않는다.** 기존 ID의 저장 복구는1375 완료이며 현재 작업 범위를 확장하지 않는다. |
| D10 | Git 제외 산출물 복원 | 2026-12-03 새 체크아웃에 없던 `extracted/refined/` 등을 옛 위치에서 복사해 해결했다. 2026-12-26 현재 `extracted/refined/`와 Release 제품은 있고, 복사 원본이던 `I:` 드라이브는 연결돼 있지 않다. 같은 부재가 보이면 재디컴파일(`tools/ghidra/refine_all.ps1`)·재빌드로 먼저 확보한다. |
| D11 | 조각 회전 대체 | **cpppj·dotnetpj는 보류**, webpj·elecpj는 2026-12-22 오른쪽 아래 회전 버튼으로 적용(E2933). 터치에서는 조각을 든 상태의 오른쪽 클릭 회전을 할 수 없어 다른 방법이 필요하다. 후보는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11). 결정 통보 전에는 CP-LPRC-5·DN-LPRC-4에 착수하지 않는다. |
| D12 | AI 수송 유닛의 에너지 없는 배치(2026-12-10 결정) | **에너지 검사를 추가한다 — 네 판본 완료.** 원본 `00415920`에는 검사가 없어 원본과 의도적으로 달라진다. cpppj1461·webpj/elecpj E1878~E1879·dotnetpj 2.293. 규칙은 [공통 계약 6절](docs/user-reports-sendall-ai-energy-20261210.md). |
| D13 | 사용자 실제 폴더 부수 효과 | 2026-12-15 결정으로 정리 완료. 재발 방지는 [6절](#rules-ops) 12번이다. |
| <a id="d14-intro-language"></a>D14 | 첫 실행 인트로 영상의 언어(2026-12-26 결정) | **결정·구현 완료.** 영어·독일어는 자기 영상을, 원본 영상이 없는 한국어·일본어·프랑스어·스페인어는 영어 영상을 쓴다. 사용자가 그 언어의 영상을 넣으면 그것을 먼저 쓴다. cpppj 1584·dotnetpj 2.480·elecpj E3036이 같은 규칙이고 webpj는 영상이 없다. [근거](docs/originals-free-build-20261227.md) |
| <a id="d15-originals"></a>D15 | 원본 폴더가 없는 새 체크아웃의 지원 범위(2026-12-26 등록) | ① **결정·구현 완료:** 편집 맵과 서버 목록을 `assets/original-maps/d`에 담고, cpppj 배포판도 저장소 자료로 만든다. ② **결정·구현 완료(2026-12-27 "추천 방법대로"):** 시험은 저장소 사본을 읽고, 원본 실행 파일이나 CD판이 꼭 필요한 시험만 없을 때 건너뛴다. [CM-ORIG-3](#cm-orig-1) |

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
| 플레이·동일성 | 멀티플레이를 뺀 캠페인 스테이지 플레이는 사용자가 완료했다고 알렸다(2026-12-27, 미션별 기록은 없음). 남은 것은 그 밖의 시나리오 완주, 사제 포획/희생·특정 적 공격·승리, 전체 화면/음향 동일성. |
| MP·LAN | 실제 LAN/Join/Test Battle·debugBurst·Outpost·희생 안내, 메타 맵 커서 깊이0 반례, 로비 섬 사제·거주 구역 표시, 공인 주소로의 직접 접속(WAN). AI는 한 PC에서 TCP 상대 봇(1364~1380), 직접 IP 접속·두 서버·희생·랭크 저장(1561~1568)까지 확인했다. [봇 안내](docs/testing/cpp-lan-opponent-guide.md) |
| 한국어 | 물리 IME·클립보드·본문 문장 교정. 좁은 창의 영문/한글 혼합 H2 제목 잘림은 근본 원인 미확정이다. |
| 일본어 | 물리 IME·클립보드·번역/라이선스 저작권 줄·화면 크기별 굵기. 가변 Noto Sans JP 기본 인스턴스는 Thin이다. |
| 알려진 버그 | NB03/05/09/10/11/18/19/22/23 및 NB34의 실제 LAN 교전·원격 HP 막대/피해 후 회복, 그 밖의 실제 조작·장시간·MP·교전 확인. 건별 조건은 [현황표](docs/exe/cpp-known-bugs-status-20261111.md)를 따른다. |
| 난이도·스커미시 | AI 속도 체감·게임 중 변경 반영, 금지 유닛의 AI 적용·동맹/전투/승패·유닛 이름·MP 규칙 섬 배치 체감. 2026-12-27 정책 구현 뒤에는 쉬움·아주 쉬움의 시작 자금과 아주 쉬움 동맹 개선 AI의 체감도 확인한다. |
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

1~15차와 20차의 기존 cpppj 구현 및 **2026-12-27 추가 난이도 정책·튜토리얼 자금 예외(CP-DIFF-4~9)**를 CP1590에서 마감했다. 12차 스커미시의 새 정책 경계도 확인했다. 남은 것은 사용자 확인·보류이며 CM-BSOD-1 추가 관찰은 사용자 결정으로 종료했다.

| 단계 | 상태 | 잔여 |
| --- | --- | --- |
| 1차 10.78 복원 | 완료(비MP 활성 범위). 승인된 의도적 차이: AI 배치 에너지 검사1461, 생산 덱24개 초과 최소2열1465, 최종 미션 엔딩1478, AI 자금 검사1577 | 자연 완주·전체 동일성은 사용자 확인 |
| 2차 Windows10/11 | 호환 구현 마감 | 다른 모니터/DPI·Windows11/ARM 실기 |
| 3차 LAN·Outpost·서버 주소 입력 | 완료(1363~1380·1411~1428·1446~1448·1500~1529·1560~1568). [감사](docs/testing/cpp-stage3-audit-1568-20261224.md) | 실물 LAN·WAN은 사용자 확인 |
| 4차 MCP·와이드 | 기존 구현 마감, 1384에서 최대1280×720·800·960·1024로 변경(AGENTS `33aae129b`). **2026-12-29 추가 MCP 요구는 미구현** | [CP-MCP-1~4](#mcp-dialog-play) |
| 5차 사용자 홈·맵 목록 | 구현·읽기 전용 설치 확인, 최초 Edit 이관 로딩창·진행률1438~1440 완료([0.11](#edit-first-load)), 폴더 이동 뒤 Edit 장부 교정1472 | 실제 Program Files/UAC |
| 6차 한국어 | K1~K5·갈무리11 전환/상수 분리1322 완료 | 사람 검수·물리 입력·다른 DPI, 전체화면 글자 선명도는 D8 |
| 7차 오류·상세 로그 | 완료·1377 표시/Regular 문맥 보완18/18 | 던진 위치 스택 없음·ARM64 레지스터 미구현 |
| 8차 AA·FSR1.0 | 구현 마감, AA 기본OFF·FSR은1389에서 해상도별 자동ON/OFF·직접 선택 제거, 1384의 출력1920·2560·3840 폭(입력1280) | 실물4K·성능·물리 출력 |
| 9차 시나리오 편집 | S1~S4 완료 | 없음 |
| 10차 알려진 버그 | 34건 판정 마감, 멀티 버그 5건은 1518~1529에서 판정·수정 | D4·D5·사용자 확인 |
| 11차 난이도 | 5단계·새 아군 자금/채취 +2/동맹 전략·튜토리얼 자금 예외 완료1590([0.17](#difficulty-system-change)) | 전투 체감·최종 미션 자연 승리는 사용자 확인 |
| 12차 스커미시 | 기존 구현·시작 섬 후보·6개 언어 완료. 메인 난이도와 AI별 난이도/동맹의 새 자금·전략 경계도 1590에서 확인 | D6·플레이 체감은 사용자 확인 |
| 13차 기타 언어 | 6개 언어 완료1362·1392~1394, 번역 교정1506~1508·1553~1554 | 사람 문장 교정·물리 입력 |
| 14차 QuickJS·모딩 | v0.18.0 정적 탑재·자체 검사·ARM64 교차 빌드 완료. CP-MOD-1~5 완료1396~1429(단일 플레이 API·관리·LAN·배포), 제작 안내1431([0.10](#cpp-modding)), MOD 공개 SP 사본 정규화1462 | ARM64 실기, 실물 LAN·문장 검수는 [0.3](#user-checks) |
| 15차 설정 초기화 | **1325 완료** | 없음. 집중6/6·실제GUI8경로, 초기화 후 정상 종료·최초 상태 재실행 및 맵/로그 보존 |
| 16차 FSR 3.1 옵션 | **완료([1607](docs/cpp-fsr31-1607-20261231.md)).** 기본값은 [1608](docs/cpp-canon-1608-20270101.md)부터 FSR 3.1(쓸 수 없으면 FSR 1.0). 별도 그래픽 카드·실제 4K 화면은 사용자 확인. DLSS 4.5는 cpppj 범위 밖(dotnetpj만 작업 대상) | [CP-FSR31-1~5](#cpp-stage-16-18-21) |
| 17차 업스케일링 도구 | dotnetpj 전용. 결과물만 쓴다 | 없음 |
| 18차 향상된 에셋 | **1594 완료**([기록](docs/cpp-canon-1594-20261230.md)) | 물리 화면에서 보이는 느낌은 사용자 확인 |
| 20차 개선 AI | 기존 전략 완료1571~1572·1577. **아주 쉬움 동맹 적용 CP-DIFF-6 완료1588**([0.24](#ai-improvement-stage20)) | 체감·구출 성공 장면은 [0.3](#user-checks-ai20), 방어·경제 제안은 CP-AIDEF-1 보류 |
| 21차 새 캠페인 | **1595 완료**([기록](docs/cpp-canon-1595-20261230.md)), 새 업그레이드 정책 [1596](docs/keep-island-upgrade-e3076-dn2511-20261230.md) | 난이도 체감과 완주는 사용자 확인 |
| 22차 커스텀 맵 새 포맷 | **세 판본 완료(2026-12-31).** 지도와 여섯 언어의 시나리오를 파일 하나에 담고, 모든 메시지와 번역을 편집하는 화면을 더한다 | [CM-NSMAP-1·CP-NSMAP-1~7](#nsmap) |
| 후순위 | 출력 프레임 기본/향상·완성 화면2배 보간1390 구현/제품 검증, 배포1391 완료([CP-FR-1~4](#output-frame-quality)) | 물리 육안/청취 확인, CD 실행 복원 보류(D1) |

<a id="baseline-values"></a>

### 0.5 기준값

**현행 CP1606/ZIP1606:** Netstorm.exe SHA-256 `44f9e6802a3552eeb25e378c1bd5405602e1d3666779e4791cda0810a9d8918a`, R.exe `2fe2ea905baf4a0ffbf9f24093969238cae47c8141e0157bb2d7bd83f5fe81cf`. [상세](docs/guides-release-20261231.md)

**앞선 CP1605/ZIP1605:** Netstorm.exe SHA-256 `b7d30bceed735539f620f6e31cf58acf110d9ed99f738193e733f81f43b506f2`, R.exe `f16e1fd72a3aadc3877ef74cd9aaaea6ca74c77af1652a71c9d2cab989822e37`. [상세](docs/nsmap-release-20261231.md)

**앞선 CP1598/ZIP1598:** Netstorm.exe SHA-256 `e11d46e092c222071d6cffb22dda20747d8af74eebd1373dd1701e6a811fb88f`, R.exe `c2b8cc911cf51e9f9416330c4622ce32034b35445998e497c821794b20e16d31`. [상세](docs/keep-island-air-spread-e3078-dn2513-20261230.md)

**앞선 CP1597/ZIP1597:** Netstorm.exe SHA-256 `0d92a69118508938e6135eb362c40f8759a38caa530ee0a14d6991e03bafc48d`, R.exe `0aa1d45963183d34b674352d12dc633a0b7f4cd61a1ef8de499fa4609b16064d`. [상세](docs/keep-island-bridge-e3077-dn2512-20261230.md)

**앞선 CP1596/ZIP1596:** Netstorm.exe SHA-256 `367d5a19af75c666144a05189988d63b55c2f03f33567de0d9ff2db979812101`, R.exe `17a4bf8f89edfef7a0facc2cece3aee816cb27519e57b1c461cb42bd7c3e6e90`. [상세](docs/keep-island-upgrade-e3076-dn2511-20261230.md)

**앞선 CP1595/ZIP1595:** Netstorm.exe SHA-256 `4464d72f11f39b8bceb6a29b54ba381ffa7e212e971cc1142df39442587c748c`, R.exe `5c2a5cd6e258ecb5cdf81824e8a5d6ef296eb7f221f1388766af8814e005efb9`. [상세](docs/cpp-canon-1595-20261230.md)

**앞선 CP1594/ZIP1594:** Netstorm.exe SHA-256 `a005b257087d75891d17a2396d56a80060480815d6f45983853c068eda735cbb`, R.exe `7f90dba01a8b42da3db3a44e4c5f4b0cc80001bd3edd8a3b264f5b376eb2196c`. [상세](docs/cpp-canon-1594-20261230.md)

**앞선 CP1592/ZIP1592:** Netstorm.exe SHA-256 `7d0ae20e809608f6d6ef475a7949986566eb2f84a0e24a9b80f38ae91000f3bd`, R.exe `aae2831ef9d1976dc43d9da1b76dd9cc1e22cba83b34c6e1ef21bafbc8c3cd8c`. [상세](docs/cpp-canon-1592-20261229.md)

**이전 CP1590/ZIP1590:** Netstorm.exe SHA-256 `8c4de3cc19e23503e2cfd710c5a8d2e6fbed08dde14750f0cc7808c20ea6f628`, R.exe `c94a2eac762e154e162d067e2c4fe27160596f7e6e3b91ede4e0f2f544e4af1d`. [상세](docs/testing/cpp-difficulty-1590-results.json)

| 항목 | 현재 기준 |
| --- | --- |
| 이전 배포 제품 | 1572(ZIP1572): Netstorm.exe `33813422c4e847ce21bb459b70689a3763f7e48d6f1ad4fd3e09b79f3a020f6c`, R.exe `c7a71455dbeecfafddbd59379ef8046fcd8364def3d20e94f27af78c769415a7`. 1571·1566과 그 앞 제품(1479~1555)의 해시는 각 근거 문서와 [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580) 0.5절에 있다. |
| 실행·플레이 | 10.78 메뉴·미션·스커미시 플레이 가능. CD는 메뉴만 확인했고 튜토리얼/플레이 미완료다. 전체 원본 동일성은 미확정이다. |
| ZIP·전체 검사 | 최신 ZIP은 1606이고 기본 전체는 1606에서 5,642/5,642·실패 0이다. 배포 전수 관문은 1590: 기본 전체 5,574/5,574·실패 0, ZIP 2,114항목 전수·설치본 실행 10경로. 과거 M8·일본어 관문을 모두 반복한 것으로 세지 않는다([3절](#final-gate)). |
| 디컴파일 | Client 양판본2026-11-03·R전용2026-11-07, 모두 **HJOW-Athlon(192.168.0.94)**. 이후 원문 변경·재디컴파일 없음. [기록](docs/exe/cpp-decompilation-20261103.md). 결과 폴더 `extracted/refined/`는 2026-12-03 새 체크아웃에 없어 옛 위치에서 복원했고2026-12-20 정리1482에서 존재를 다시 확인했다([D10](#decisions)). |
| 보호 | AGENTS.md·originals·originalCD·기존 fixture·README 개요를 보존한다. 최근 CD 사본 실행 전후 originalCD 전체 해시는 불변이었다. 비교용 10.37 자료 `original1037/`은 사용자 커밋 `e1f4d1ba5`(2026-12-03)로 저장소에서 제거됐다. 저장된 fixture를 쓰는 시험은 영향이 없으나 10.37 오라클 재생성·비교 도구(`tools/decomp_*_oracle.py`의 `original1037` 명세, `tools/compare_original1037*.py`)는 자료 없이 다시 돌릴 수 없다. 분석 결과([10.37 비교](docs/exe/original1037-comparison.md))는 유지한다. |

<a id="first-run"></a>

### 0.6 최초 실행 상태 — 네 판본 반영 완료

Welcome → Welcome2의 최초 분기·진행 잠금/체크·설정 저장은 CP1314·DN2.050·WB E616에서 확인했다. 기본은 800×600 전체화면 요청·효과음/음악 5이며 기존 사용자 설정을 초기화하지 않는다. 원래 최초 설치에 없는 `options.cfg`·`fullscreenStateFile.dat`를 옛 캡처 값으로 복원하지 않는다. [원본 기준](docs/exe/original-first-run-20261116.md)·[CP1314](docs/exe/cpp-first-run-1314-20261116.md)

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

**구현 완료:** CP1390·배포1391, DN2.317·2.322, WB/EL E1503. [공통 구현 근거](docs/exe/cpp-frame-output-1390-20261129.md)·[DN](LEFT_JOBS.dotnetpj.md#dotnet-output-frame-quality)

| 설정 | cpppj·dotnetpj | webpj·elecpj |
| --- | --- | --- |
| 기본 | 기본값. 원본 10.78의 대상별 출력·애니메이션 주기를 따른다. | 유일한 유효값·기본값. |
| 향상 | 모든 동적 출력의 중간 그림을 보간해 출력 수를 2배로 늘린다. | 선택지는 보이되 잠금, 저장·명령으로도 우회 불가. |

숫자 FPS 선택은 폐기한 사용자 결정(2026-11-29)을 유지한다. 내부 `maxFPS=75`를 사용자 선택지로 되살리지 않는다. 향상 표시가 공격·AI·난수·저장·네트워크·음향/영상의 재생 시간이나 논리 갱신 횟수를 바꾸면 안 된다. 이동·스프라이트·효과·팔레트·구름·카메라·UI·커서·영상 전체가 계약 대상이다. 설정 이행·일시정지/생성·삭제/장면 전환·AA/FSR 조합 검증의 상세는 [CP1583 보관본](LEFT_JOBS.old.md#archive-20261226-through-1583) 0.9절에 보존했다. 물리 주사율·육안·청취는 [사용자 확인](#user-checks)이다.

<a id="cpp-modding"></a>

### 0.10 14차 모딩 — CP-MOD-1~5 완료(2026-11-29 사용자 결정)

**CP-MOD-1~5 완료(1396~1429), DN 계획1430·제작 안내1431 완료.** 공통 API 계약·QuickJS 실행 수명·모듈 로더/shim·게임 API·관리 UI·LAN·배포를 연결했다. [계획·단위 근거](docs/exe/cpp-modding-plan-20261129.md)·[공통 API](docs/netstorm-common-mod-api-v0-20261128.md)·[LAN 확장](docs/netstorm-common-mod-lan-v1-20261130.md)

공개 API와 기존 입력 의미만 노출하며 파일·네트워크·OS·quickjs-libc·임의 평가를 노출하지 않는다. 게임과 모드의 난수를 분리하고 Runtime pin과 메모리/시간 한도를 보존한다. 실제 두 PC의 MOD 일치/불일치·복구와 자연 플레이는 [0.3](#user-checks)이다. 보조 도구는 [관리](docs/testing/cpp-mod-management-guide.md)·[패킷 계수](docs/testing/cpp-packet-execution-guide.md)·[로비 불일치](docs/testing/cpp-mod-mismatch-lobby-guide.md)·[복구 불일치](docs/testing/cpp-mod-mismatch-recovery-guide.md)를 따른다.

<a id="cpp-mod-post"></a>

현재 제작자 문서는 [moddev](moddev/index.html)(세 언어 튜토리얼/API)이다. DN·EL 배포판 포함도 끝났다([0.25](#docs-moddev-helps)). 과거 두 언어 안내와 1396~1431 세부 수치는 보관본에서 찾는다.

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

CP-LPRC-1~4(1450~1456)는 완료다. 왼쪽 길게 누르기를 오른쪽 클릭으로 바꾸며 기본 켜짐·1.5초, 선택 범위 1.0~3.0초(0.5초 단위), 설정은 메인 Options에만 둔다. 오른쪽 대상의 왼쪽 누름은 판정 동안 보류하고, 짧게 떼면 원래 왼쪽 입력을 보낸다. 물리 입력만 바꾸고 MOD·스크립트·MCP 합성 입력은 바꾸지 않는다. 월드·UI·편집·메타를 포함하며 조각을 든 동안 회전은 이 변환에서 제외한다. 마우스 24사례는 확인했고 실물 터치/펜은 사용자 확인이다. [공통 계약·구현 위치·확정값](docs/long-press-right-click-20261206.md)·[1456](docs/exe/cpp-long-press-meta-1456-20261207.md)

- [ ] **CP-LPRC-5 [D11 보류] 조각 회전 대체.** 재개 뒤 터치만으로 회전 가능하고 원래 오른쪽 클릭·방향키의 방향/배치 결과가 같음을 확인한다. WB/EL은 회전 버튼(E2933)으로 완료했지만 CP/DN에는 적용 지시가 없다.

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

### 0.17 난이도 체계 — 2026-12-27 추가 정책·튜토리얼 자금 예외 완료1590

**요구 기준:** AGENTS `7e3c5b148`과 2026-12-27 튜토리얼 자금 제외 사용자 결정. 아래 정책은 **CP1586~1590에서 구현·집중·최종 전체·배포 검증 완료**다. 2026-12-20의 1483~1493은 이전 완료 근거로 유지한다.

| 난이도 | 적 AI 컨트롤 주기 | 적 채취 유닛 목표 | 간헐천 기본 최대 SP | 플레이어·동맹 시작 SP 가산 | 적 AI 시작 SP 가산 | 일반 동맹 / 적 AI 전략 |
| --- | --- | --- | --- | --- | --- | --- |
| 아주 쉬움 | 4배(느려짐) | 1/2 내림, 최소 1 | 4000 | **+2000** | 0 | **개선** / 기존 |
| 쉬움 | 2배(느려짐) | 2/3 내림, 최소 1 | 3000 | **+1000** | 0 | 기존 / 기존 |
| 보통(기본값) | 현행 | 현행 | 3000 | 0 | 0 | 기존 / 기존 |
| 어려움 | 현행 | 현행 + 1 | 2000 | 0 | +1000 | 기존 / 개선 |
| 아주 어려움 | 1/2(2배 빠름) | **현행 + 2** | 2000 | 0 | +2000 | 기존 / 개선 |

- **구현 위치·결과.** `AiDifficulty.cpp`는 아주 어려움 적 채취 +2와 쉬움 계열 아군 자금 포화 계산을, `RawCampaignMissionStartBindings.cpp`는 새 시작 자금·튜토리얼 전체 소유자 자금 제외를, `AiImprovedStrategy.cpp`와 Session은 메인 아주 쉬움의 일반 동맹 개선 전략을 연결한다. 데모·편집/Test Battle·LAN 제외와 시험용 명시 SP/전략 우선순위를 유지했다. [1590](docs/testing/cpp-difficulty-1590-20261227.md)
- **구현 순서·완료 기준.** [0.1 CP-DIFF-4~8](#next-cp)을 따른다. CP-DIFF-4는 아주 어려움 +2에서 signed 정수 상한·음수 특수값, 쉬움 계열의 내림/최소 1, 보통 불변을 검사한다. CP-DIFF-5는 기본 자금에 새 게임 시작당 한 번만 가산하고 실제 동맹 관계로 대상을 구별한다. CP-DIFF-6은 적 난이도 조회가 동맹을 보통으로 정규화하는 경계도 조사해, 일반 동맹의 아주 쉬움 판정이 사라지지 않게 한다. 기존 AI/개선 AI를 모두 보존하며 보류 중인 방어·초반 경제 CP-AIDEF-1은 재개하지 않는다.
- **캠페인·스커미시 경계.** 스커미시의 적별 난이도는 계속 각 AI에 적용하고, 공통 간헐천은 메인 Options 난이도로 정한다. 새 플레이어/동맹 보너스와 동맹 전략에 쓸 난이도 원천, 적별 난이도·동맹이 섞인 조합의 우선순위는 CP-DIFF-4에서 공통 계약에 명시한 뒤 연결한다. 데모·편집/Test Battle·LAN의 기존 제외와 시험용 아군 AI의 개선 전략 선택을 유지한다. 주기 배율·채취 목표는 적 AI 조정이며 동맹까지 일괄 적용하지 않는다.

- **튜토리얼 예외(2026-12-27 사용자 결정).** 튜토리얼 1~6의 플레이어·동맹·적 시작 자금은 가산하지 않아 SP 수집 수업을 보존한다. DN2.487·WB/EL E3038의 같은 예외를 승인했고 CP1589에서 연결·검증했다.
- **숨김·해금.** 최초에는 쉬움·보통·어려움만 선택 목록에 표시한다. `Final Confrontation`을 **보통 또는 어려움**으로 한 번이라도 클리어하면 아주 어려움을 해금한다. `The War Begins!`·`Master of Whirligigs`·`Save the Islands!` 중 하나를 **쉬움 또는 보통**으로 플레이해 패배하면 아주 쉬움을 해금한다. 두 해금은 영구 저장하되 Reset All에서 함께 초기화한다.
- **저장·간헐천 계약 유지.** 난이도 저장값 `Easy1/Normal2/Hard3/VeryEasy4/VeryHard5`, 기본 보통, 잠금·해금 키와 초기화 형식은 유지한다(네이티브 `options.cfg`, 웹 localStorage). 기본 간헐천 3000만 표대로 조정하고 별도 지정 용량은 유지한다. 해금 조건 미충족·다른 난이도·중단을 승리나 패배로 세지 않는다.
- **기존 완료 범위(CP-DIFF-1~3).** 계산·선택 화면·해금·저장·초기화·스커미시 AI별 선택과, 아주 쉬움 해금의 실제 1-3 패배·재시작까지 확인했다. 이번 추가 정책의 검증으로 세지 않는다. 최종 미션 자연 승리로 아주 어려움이 풀리는 장면은 사용자 확인이다. [해금](docs/exe/cpp-difficulty-unlock-save-1490-20261221.md)·[선택 화면](docs/exe/cpp-difficulty-menu-unlocks-1491-20261221.md)·[간헐천](docs/exe/cpp-difficulty-geyser-capacity-1489-20261221.md)
- **타 판본 전달.** DN2.488·WB/EL E3039의 대응 구현과 [공통 계약](docs/difficulty-contract-20261221.md)을 대조했다. 다음 각 판본 배포·기존 대응표 확인은 [DN-DIFF-4](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)·[WB-DIFF-5/EL-DIFF-3](LEFT_JOBS.webpj.md#difficulty-system-change)에 완료 기준을 등록했다. CPP 배포 검증을 타 판본 배포 검증으로 세지 않는다.

<a id="ai-cadence-20270102"></a>

**2027-01-02 사용자 제보(네 판본 공통, 완료).** 제보는 ① 쉬움에서 인공지능이 느려진 느낌이 없다, ② 인공지능이 여럿이면 하나만 활발하다는 것이다. 사용자 기준은 "보통 난이도 대비 모든 행동의 주기가 2배 느려져야" 하고, 행동 주기는 플레이어마다 따로여야 한다는 것이다. [점검 기록](docs/ai-cadence-audit-20270102.md)

- **쉬움의 주기는 결함이다.** 배율이 설정값 세 개(다리 보충·재생산·행동 간격)에만 걸린다. 다리 간격은 보통 2.3초, 쉬움 4.3초로 늘지만 신전·워크샾 건설, 자리 탐색, 간헐천 재시도처럼 고정된 대기에는 걸리지 않는다. 자금이 넉넉하면 첫 워크샾이 두 난이도 모두 40초에 나온다.
- **행동 주기는 나눠 쓰지 않는다.** 기한이 인공지능마다 따로 있고, 난이도를 섞은 실행에서도 각자 자기 간격(8.3·4.3·2.3·1.3초)으로 움직였다.
- **하나만 활발한 현상은 스커미시 시작 섬 때문이다.** 후보 20곳 중 `tnron42:5`·`Thundere:2`·`Imp3:5` 등은 신전이나 워크샾을 놓을 자리가 모자라 그 섬의 인공지능이 거의 멈춘다. 간헐천까지의 거리와 대본의 시작 자금 차이도 영향을 준다.
- 스커미시의 적은 메인 옵션이 아니라 스커미시 화면에서 고른 난이도를 쓴다(기본 보통, AGENTS 12차).

- [x] **CM-AICAD-1 공통 계약과 cpppj 구현.** 1615 완료. [기록](docs/ai-cadence-1615-20270102.md). 워크샾 간격은 보통 25초, 쉬움 45~60초다. 보통·어려움은 1614와 8,000프레임까지 상태가 같다. 등록 때의 기준: 배율을 인공지능마다 보관하고 [점검 기록의 고정 대기](docs/ai-cadence-audit-20270102.md)에도 곱한다. 사제·채취 유닛 명령에는 인공지능별 기한을 두고, 완공 뒤 다음 건설까지의 대기를 둔다. 건설 시간·업그레이드 시간·이동 속도는 바꾸지 않는다. 완료 기준: 같은 조건에서 쉬움의 다리·건설·명령 간격이 보통의 약 2배(아주 쉬움 4배, 아주 어려움 절반)이고, 보통·어려움의 결과는 지금과 같다.
- [x] **CM-AICAD-2 dotnetpj·webpj·elecpj 반영.** E3097·2.529 완료. [DN-AICAD-1](LEFT_JOBS.dotnetpj.md#dn-aicad)·[WB-AICAD-1](LEFT_JOBS.webpj.md#wb-aicad). 완료 기준은 위와 같다.
- [x] **CM-SKISLE-1 스커미시 시작 섬 후보 정리(네 판본).** 완료. 워크샾 네 기까지 놓을 수 있는 섬은 여섯 곳뿐이라 기준을 세 기로 낮췄고, 20곳 중 11곳이 남았다. 등록 때의 기준: 신전과 워크샾 네 기를 놓을 수 없는 후보를 공통 표에서 뺀다. 보지 못한 `Imp1:2`·`school5:1`과 결과가 갈린 `school5:0`·`school5:2`·`FWOS9:3`은 따로 확인한다. 완료 기준: 남은 후보가 여덟 곳 이상이고, 인공지능 7명 실행에서 자금이 충분하면 모두 워크샾을 짓는다.

<a id="font-weight-normal"></a>

### 0.18 한국어·일본어 글꼴 일반 굵기(2026-12-20 사용자 요청, 완료)

한국어·일본어를 고르면 모든 슬롯과 스타일에서 글꼴 굵기를 일반(400)으로 쓴다(CP-FONT-1, [1494](docs/exe/cpp-cjk-font-weight-1494-20261221.md)·[1495](docs/exe/cpp-cjk-regular-latin-1495-20261221.md)). 다른 언어는 바꾸지 않는다. dotnetpj는 2.357에서 적용했고 webpj·elecpj는 원래 일반 굵기다.

**예외: 스톰파워 숫자(2026-12-27 사용자 요청).** 이 규칙이 숫자에도 적용돼 화면 왼쪽 위 스톰파워 숫자까지 얇아졌다. 그 숫자만 원본 굵기(700)로 되돌렸다. cpppj 1585·dotnetpj 2.481이며, webpj·elecpj는 이 숫자를 원본 굵은 글꼴로 그려 바꿀 것이 없다. [근거](docs/storm-power-font-weight-20261227.md)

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
- [ ] <a id="cp-metaaddr-1"></a>**CP-METAADDR-1 다른 PC에 알리는 방장 주소.** 방장이 자기 PC의 `R.exe`에 `127.0.0.1`로 접속하므로([1547](docs/testing/cpp-local-self-connect-1547-20261223.md)) 서버가 그 주소를 참가자에게 그대로 알린다(`cpppj/src/root/ChallengeLogin.cpp`·`ChallengeParticipants.cpp`). 다른 PC의 cpppj 참가자는 자기 자신에게 접속해 메타 전투가 시작되지 않는다. 완료 기준: 서버가 받는 쪽이 닿은 서버 주소로 알리거나 참가자가 서버 주소로 바꿔 접속하고, 두 컴퓨터에서 연결 목록의 상대 주소가 서버 PC임을 확인한다. elecpj·dotnetpj는 [E3043·2.493](docs/elecpj-meta-two-pc-3043-20261228.md)에서 두 방법 중 자기 몫을 넣었다(cpppj 소스는 손대지 않음).
- **다른 판본.** DN 2.439([DN-MPIP-1](LEFT_JOBS.dotnetpj.md#mp-server-ip))와 elecpj E3007([EL-MPIP-1](LEFT_JOBS.webpj.md#mp-server-ip))이 같은 화면·옵션 키로 넣었다. 실물 WAN은 사용자 확인이다.

<a id="ai-improvement-stage20"></a>

### 0.24 20차 — 전략적인 컴퓨터 AI 개선(기존 구현1569~1572·아주 쉬움 동맹 적용1588~1590 완료)

현행 제품은 기존 AI를 보존하고, 어려움·아주 어려움의 적 AI와 시험용 자동 플레이의 아군 AI가 새 전략(`Improved20`)을 쓴다. 아주 쉬움의 일반 동맹은 CP1588에서 개선 AI를 적용했다. 데모·편집·LAN과 다른 난이도의 일반 동맹은 기존 AI다. CP-DIFF-7의 실제 창 통합 검증도 CP1589에서 끝났다. 다른 난이도의 일반 동맹과 데모·편집·LAN은 기존 정책을 유지한다.

- **사용자 요구.** ① 지금 공격할 수 있는 적이 있어도 더 유리한 위치로 다리를 놓아 전진한다. ② 이미 충분히 공격하고 있는 표적에 시설을 더 짓는 일은 낮게 평가한다. ③ 워크샾·신전·사제에 높은 가치를 주되 손실이 크면 무리하지 않는다. ④ 자기 사제가 잡히면 구출을 우선한다.
- **결과.** 우회 다리·적 섬 연결까지 구현했다. 1-1~1-5를 두 시드로 비교하면 승리 수는 기존과 같아(각 4/10) 승률이 나아졌다고는 말할 수 없다. 1-1은 두 시드 모두 이겼다. 다시 조정할 때는 `cpp_ai_policy_compare.py`로 같은 조건을 비교한다. [구현](docs/exe/cpp-ai-improved-1571-20261224.md)·[후속](docs/exe/cpp-ai-improved-followup-1572-20261224.md)·[조사·설계](docs/exe/cpp-ai-improvement-research-1569-20261224.md)
- **유지할 점.** 난이도 값은 `Easy1/Normal2/Hard3/VeryEasy4/VeryHard5`라 `>=3`으로 비교하지 않는다. 전략을 고치면 같은 diff를 DN `AiImprovedStrategy.cs`와 WB `ai-improved-strategy.js`에 반영한다.
- 작업 항목 CP-AI20-0~7·6a·T1·Z1·Q1은 모두 끝났다. 추가 적용 작업은 [CP-DIFF-6~7](#next-cp)이며, [0.3 사용자 확인](#user-checks-ai20)과 보류 중인 [CP-AIDEF-1](#next-cp)도 유지한다.

<a id="docs-moddev-helps"></a>

### 0.25 모드 개발 문서 `moddev`와 게임 도움말 문서 `helps`(2026-12-26 AGENTS `a306783b0`, 1581~1583 완료)

두 문서 세트는 게임 개발 서브프로젝트가 아니다. **CM-DOC-1(1581~1582)**은 [moddev](moddev/index.html)에 한국어·영어·일본어 튜토리얼/API md·html판과 세 예제·계약 사본을 마련했다. 링크 120개·실제 예제 실행을 확인했다. **CM-DOC-2(1583)**는 [helps](helps/index.html)에 세 언어 플레이 안내·65종 그림 도감을 마련했다. 상세 검증은 [1581](docs/testing/cpp-moddev-1581-20261226.md)·[1582](docs/testing/cpp-moddev-examples-1582-20261226.md)·[1583](docs/testing/cpp-game-help-1583-20261226.md)이다.

`moddev`는 DN2.478·EL E3031에서 바이너리/소스 배포판에 포함했다. EL macOS 실제 패키징은 장치 확인으로 남긴다. `helps`는 배포판에 넣지 않는다. 네 판본의 모드 API 차이·세 언어 지원·유닛 이름 규칙은 AGENTS.md를 따른다.
<a id="keep-your-island"></a>

### 0.26 21차 캠페인 "Twisted Tide" — dotnetpj·webpj·elecpj 공통(2026-12-29 사용자 결정) — 세 판본 구현 완료, 조정 요청(CM-KYIS-04~06)과 유닛 업그레이드(CM-KYIS-07) 반영

터렛 디펜스 규칙의 새 캠페인이다. 규칙·수치·사용자 결정·확인할 점은 [공통 계약](docs/keep-your-island-sacred-contract-20261229.md)이 기준이다. AGENTS.md 21차는 `6b482c886`에서 추가됐고, 두 번째 카운트다운부터 30초라는 변경은 2026-12-29 사용자가 이어서 고쳤다. 2026-12-30에 cpppj도 대상이 됐다([CP-KYIS-1~5](#cpp-stage-16-18-21)).

- **진행 순서:** 공통 자료(CM-KYIS) → [webpj·elecpj](LEFT_JOBS.webpj.md#keep-your-island) → [dotnetpj](LEFT_JOBS.dotnetpj.md#keep-your-island).
- **보류:** 적이 플레이어 유닛을 공격하는 기능(사용자가 나중에 도입할 예정).

- [x] **CM-KYIS-01 스테이지 자료 형식과 검사기.** [자료와 형식 안내](assets/keep-your-island/README.md), 검사기 `python tools/keep_island_check.py`(2026-12-29). 끊긴 경로, 웨이브 수, 길이 비율, 유닛 이름, 갈래 합류, 겹침, 금지 목록을 일부러 틀리게 한 시험 10개가 통과했다.
- [x] **CM-KYIS-02 여섯 스테이지의 섬·경로·웨이브 초안.** 1스테이지 경로를 64칸으로 정했다(CM-KYIS-04에서 128칸). 웨이브별 HP 합계와 예상 수입은 [수치표](docs/keep-your-island-stage-tables-20261229.md)에 있다(2026-12-29). 균형은 계산으로 잡은 초안이며 체감은 사용자가 확인한다.
- [x] **CM-KYIS-03 이름·스토리·안내 문구.** 여섯 언어에 목록 대본 1개와 스테이지 대본 6개씩 넣었다(2026-12-29). 섹션·키·명령 줄이 영어와 같은지 같은 검사기가 본다. `assets/lang/<언어>/d`의 43개 본문은 바꾸지 않았다.

<a id="keep-your-island-tuning"></a>

**2026-12-29 사용자 조정 요청.** 원문: "1. 처음 주어진 스톰파워(돈)을 2000 --> 1000 으로 감소. 2. 간헐천도 신전에서 훨씬 멀리 떨어진 곳에 배치 3. 적 이동 경로 (다리) 길이를 모든 스테이지에 각 2배씩 증가". 세 판본이 같은 `stages.json`을 읽으므로 자료를 한 번 고쳐 함께 반영한다. [개선 AI의 사제 안전](#ai-priest-safety) 다음에 한다. AGENTS.md 21차는 사용자가 `adc2a658c`에서 고쳤다.

- [x] **CM-KYIS-04 자료 조정.** 완료(2026-12-29, [E3065](docs/webpj-elecpj-keep-island-tuning-3065-20261229.md)). 시작 자금 1000, 간헐천을 신전에서 멀리, 여섯 스테이지의 모든 갈래를 지금의 2배(64·128·192·128×2·5스테이지 현재 길이·128×4칸의 두 배)로 늘린다. 스테이지끼리의 길이 비율과 구불구불한 정도는 그대로 둔다. 완료 기준: 검사기의 길이 기준과 자금·간헐천 거리 검사를 새 값으로 바꿔 통과하고, 간헐천이 가려진 구역이나 적의 다리와 겹치지 않으며 플레이어가 다리를 이어 닿을 수 있다. 공통 계약과 수치표를 갱신한다.
- [x] **CM-KYIS-05 웹·elecpj 반영.** E3065 완료. 완료 기준: 자료 사본과 번들을 갱신하고, 여섯 스테이지에 들어가 시작 자금·간헐천·다리·적 이동이 맞고 오류가 없다. 승리·패배 재현은 하지 않는다.
<a id="keep-your-island-upgrade"></a>

**2026-12-29 유닛 업그레이드 추가(AGENTS.md `a9fee3170`).** 규칙과 사용자 결정, 에이전트가 정한 기본값은 [공통 계약 3.1절](docs/keep-your-island-sacred-contract-20261229.md)이 기준이다. 구현은 webpj·elecpj([WB-KYIS-09·EL-KYIS-03](LEFT_JOBS.webpj.md#keep-your-island)) 다음 dotnetpj([DN-KYIS-08](LEFT_JOBS.dotnetpj.md#keep-your-island)) 순서로 했고 [2.505](docs/dotnet-canon-2505-20261229.md)에서 모두 끝났다.

- [x] **CM-KYIS-07 업그레이드 자료와 문구.** [E3066](docs/webpj-elecpj-keep-island-upgrade-3066-20261229.md) 완료. 최대 레벨 3, 증가율 20%, 시간 4초, 제외 유닛을 `stages.json`의 공통 규칙에 넣고 메뉴·정보 문구를 여섯 언어에 넣는다. 완료 기준: 검사기가 값과 여섯 언어의 키를 확인하고, 일부러 틀리게 한 시험이 걸러진다. 도움말 세 언어에도 적는다.
- [x] **CM-KYIS-06 dotnetpj 반영.** 2.504 완료. 완료 기준: CM-KYIS-05와 같다. 새 배포 ZIP에 넣는다.
- [x] **CM-KYIS-08 적 3배와 썬 워크샾 레벨 III(2026-12-29 사용자 요청).** [E3068·2.507](docs/keep-island-tide-e3068-dn2507-20261229.md) 완료. 적이 많은 웨이브는 세 조로 나누어 내보낸다. 세 판본에 반영했다.
- [x] **CM-KYIS-15 공중 적의 퍼진 등장(2026-12-30 사용자 요청).** [E3078](docs/keep-island-air-spread-e3078-dn2513-20261230.md) 완료. 폭은 `stages.json`의 `spawn.airSpread`다.
- [x] **CM-KYIS-14 간헐천 2배(2026-12-30 사용자 요청).** [E3070·2.509](docs/keep-island-fixes-e3070-dn2509-20261230.md) 완료. 개수는 검사기의 `GEYSER_COUNTS`가 본다.
- [x] **CM-KYIS-13 적의 출현 간격(2026-12-30 사용자 요청).** [E3070·2.509](docs/keep-island-fixes-e3070-dn2509-20261230.md) 완료. 값은 `stages.json`의 `spawn`이다.
- [x] **CM-KYIS-12 조각을 이은 모양의 경로(2026-12-29 사용자 요청).** [E3069·2.508](docs/keep-island-path-e3069-dn2508-20261229.md) 완료.
- [x] **CM-KYIS-11 최상위 등급의 검붉은 다리(2026-12-29 사용자 제보).** [E3068·2.507](docs/keep-island-tide-e3068-dn2507-20261229.md) 완료. 더스트 데빌이 하얀 다리의 등급을 낮추던 것을 막고 적의 경로를 검붉은 다리로 바꿨다. 여섯 언어의 이야기와 도움말도 고쳤다.
- [x] **CM-KYIS-10 웨이브별 적 HP 보너스(2026-12-29 사용자 플레이 의견).** [E3068·2.507](docs/keep-island-tide-e3068-dn2507-20261229.md) 완료. 갈수록 쉬워진다는 의견에 따라 웨이브마다 6%씩 더한다. 값은 `stages.json`의 `hpPerWave` 하나다.
- [x] **CM-KYIS-09 이름을 "Twisted Tide"로(AGENTS.md `32d55af05`).** [E3068·2.507](docs/keep-island-tide-e3068-dn2507-20261229.md) 완료. 파일과 미션의 내부 이름은 저장된 완료 표시를 지키려고 바꾸지 않았다.

<a id="mcp-dialog-play"></a>

### 0.27 MCP 메시지 창 도구와 AI 플레이용 조회 — 네 판본 공통(2026-12-29 AGENTS 4차 변경) — cpppj 완료(1591), DN·WB·EL 남음

요구, 도구 이름과 응답 형식, 완료 기준은 [공통 계약](docs/mcp-dialog-play-contract-20261229.md)이 기준이다. 판본별 항목은 [DN-MCP-05~07](LEFT_JOBS.dotnetpj.md#mcp-dialog-play)과 [WB-MCP-2·EL-MCP-2](LEFT_JOBS.webpj.md#mcp-dialog-play)에 있다.

- [x] **CP-MCP-1 메시지 창 조회 `netstorm_dialog`.** 1591 완료([기록](docs/cpp-canon-1591-20261229.md)). 창이 떠 있는지, 그 창이 게임을 멈췄는지, 제목·본문, 누를 수 있는 버튼을 알려 준다. 완료 기준: 창 종류 표를 만들고, 멈추는 창과 멈추지 않는 창에서 값이 화면과 같다.
- [x] **CP-MCP-2 버튼 누르기 `netstorm_dialog_click`.** 1591 완료([기록](docs/cpp-canon-1591-20261229.md)). 완료 기준: 한국어·영어에서 버튼을 눌러 창이 닫히고 게임이 이어진다. 없는 버튼이나 바뀐 창에는 아무것도 누르지 않고 오류를 준다.
- [x] **CP-MCP-3 배치 가능 좌표 조회 `netstorm_placement_candidates`.** 1591 완료([기록](docs/cpp-canon-1591-20261229.md)). 다른 판본에는 있고 **cpppj에만 없다.** 완료 기준: DN·웹과 입력·응답이 같고, 돌려준 좌표에 실제로 놓을 수 있다.
- [x] **CP-MCP-4 플레이용 상태 조회 `netstorm_view`와 사용 확인.** 1591 완료([기록](docs/cpp-canon-1591-20261229.md)). 완료 기준: 1-1에서 새 도구와 기존 입력만으로 창 닫기·워크샾 건설·골렘 생산·채집·다리 놓기를 마친다. 형식을 확정해 계약을 고치고 사용법 문서와 새 ZIP에 반영한다.

<a id="ai-priest-safety"></a>

### 0.28 개선 AI의 사제 안전 — 네 판본 공통(2026-12-29 사용자 요청) — cpppj 완료(1592)

개선 AI의 사제가 위험한 채집·건설을 하러 가지 않고, 다른 할 일이 없으면 신전이 공격받아도 신전 곁에 머문다. 위험 판단, 예외, 완료 기준은 [공통 계약](docs/ai-priest-safety-contract-20261229.md)이 기준이다. 판본별 항목은 [DN-AISAFE-1](LEFT_JOBS.dotnetpj.md#ai-priest-safety)과 [WB-AISAFE-1·EL-AISAFE-1](LEFT_JOBS.webpj.md#ai-priest-safety)에 있다. 보류 중인 CP-AIDEF-1과는 별개다.

- [x] **CP-AISAFE-1 위험 판단 계산기.** 1592 완료([기록](docs/cpp-canon-1592-20261229.md)). 한 칸과 경로의 위험도, 허용 기준, 예외를 게임 상태와 분리해 만든다. 완료 기준: 계약의 단위 시험 항목이 모두 통과한다.
- [x] **CP-AISAFE-2 사제 이동에 연결.** 1592 완료. 건설·채집에 개선 AI일 때만 적용하고, 위험해지면 신전으로 돌려보낸다. 완료 기준: 실제 미션 상태를 쓴 시험에서 기존 AI는 위험한 자리로 가고 개선 AI는 가지 않는다. 보통 난이도와 데모의 결과는 변경 전과 같다.
- [x] **CP-AISAFE-3 진행 확인과 전달.** 1592 완료. 비교는 캠페인 1-5에서 했다(사용자 지시). 완료 기준: 정해진 프레임의 건물·채집 유닛 수를 변경 전과 비교해 진행이 막히지 않음을 적고, 수치를 확정해 DN·WB에 넘긴다. 승패까지 가는 플레이 시험은 사용자가 다시 지시할 때 한다.

<a id="main-menu-additions"></a>

### 0.29 메인 메뉴 추가 요구 — 팁 삭제·도움말의 "지식"·homepage.js(2026-12-30 사용자 요청) — 완료(cpppj 1593, WB·EL E3071·E3072, DN 2.510)

요구, 규칙, 완료 기준은 [공통 계약](docs/main-menu-additions-contract-20261230.md)이 기준이다. 판본별 항목은 [DN-TIP-1·DN-KNOW-1~2](LEFT_JOBS.dotnetpj.md#main-menu-additions)와 [WB·EL 항목](LEFT_JOBS.webpj.md#main-menu-additions)에 있다. `homepage.js`는 webpj·elecpj 전용이라 cpppj와 dotnetpj에는 할 일이 없다.

- [x] **CP-TIP-1 업데이트·기술 지원 팁 삭제.** 1593 완료([기록](docs/cpp-canon-1593-20261230.md)). `RetiredSiteText.cpp`에서 `tip0`을 지우고 뒤 번호를 하나씩 당긴다. 마지막 팁은 옛 번호 39에도 남긴다. 완료 기준: 여섯 언어에서 서로 다른 팁이 39개이고 새 설정의 첫 팁이 F2 다리 연결 팁이다. 이전·다음 팁과 마지막 팁 뒤의 처음으로 돌아가기가 동작하고, 도움말·기술 지원 화면의 GitHub 주소는 남는다.
- [x] **CP-KNOW-1 미션 없이 여는 지식 창.** 1593 완료([기록](docs/cpp-canon-1593-20261230.md)). `RawMenuControls::OpenKnowledge`에 Session 없이 여는 경로를 더하고 모든 유닛을 활성으로 표시한다. 완료 기준: 미션에 들어간 적이 없는 상태와 미션에서 돌아온 상태에서 카드가 모두 활성으로 만들어지고, 미션 안 F6의 결과는 변경 전과 같다.
- [x] **CP-KNOW-2 도움말 메뉴 연결과 화면 확인.** 1593 완료([기록](docs/cpp-canon-1593-20261230.md)). "일반 도움말" 바로 아래에 "지식"을 넣는다. 완료 기준: 실제 창에서 바깥 클릭과 ESC로 닫히고 뒤의 메인 메뉴 버튼은 눌리지 않는다. 카드에서 유닛 도움말로 갔다가 돌아온다. 도움말 메뉴를 좌표로 누르는 도구를 함께 고치고 새 ZIP을 만든다. 선행: CP-KNOW-1.

<a id="cpp-stage-16-18-21"></a>

### 0.30 cpppj에 16차·18차·21차 적용(2026-12-30 사용자 결정) — 18차 완료(1594), 21차 완료(1595), 16차 완료(1607)

**사용자 지시 원문:** "cpppj 에도 16차 (FSR 3.1 옵션 적용) 18차 (업스케일링된 에셋 적용), 21차 (Twisted Tide 캠페인) 적용 대상으로 넣어줘". 21차에서 cpppj를 뺐던 2026-12-29 결정은 이 결정으로 바뀌었다. AGENTS.md도 2026-12-30에 같은 내용으로 바뀌었다(`8e92ff5e8`).

| 단계 | 기준 문서 | 먼저 만든 판본 |
| --- | --- | --- |
| 16차 FSR 3.1 옵션 | [DN 설계 2.490](docs/dotnet-fsr31-design-2490-20261227.md)·[연결 2.491](docs/dotnet-fsr31-2491-20261228.md) | dotnetpj |
| 18차 향상된 에셋 | [설계](docs/enhanced-assets-design-20261222.md)·[elecpj 표시](docs/elecpj-enhanced-assets-display-3015-20261225.md) | dotnetpj, elecpj |
| 21차 "Twisted Tide" | [공통 계약](docs/keep-your-island-sacred-contract-20261229.md) | webpj, elecpj, dotnetpj |

- **범위에 넣지 않은 것.** 16차의 DLSS 4.5는 지시에 없어 넣지 않는다(dotnetpj는 2027-01-02 사용자 지시로 [작업 대상](LEFT_JOBS.dotnetpj.md#dotnet-dlss)). 17차 업스케일링 도구는 dotnetpj의 것을 그대로 쓰므로 cpppj에 새로 만들지 않는다.
- **공유하는 것.** 옵션 키(`upscaler`, `enhancedAssets`), 향상된 에셋 묶음(`assets/enhanced/pack-2x`), 캠페인 자료(`assets/keep-your-island`), 완료 기록(`DoneKeepIsland1`~`6`)은 다른 판본과 같은 것을 쓴다. Windows에서는 `options.cfg`를 함께 쓰므로 한 판본에서 고른 값이 다른 판본에서도 이어져야 한다.
- **순서.** **16차는 다른 작업들보다 나중에, 맨 마지막에 한다**(2026-12-30 사용자 지시). 여기에는 다른 판본에 남은 [메인 메뉴 추가 요구](#main-menu-additions)도 들어간다. 18차는 1594, 21차는 1595에서 끝냈다. [업그레이드 정책 변경](#keep-your-island-upgrade-2)은 1596에서, 16차는 1607에서 끝났다.
- 세 작업은 보통 실행의 기존 동작을 바꾸지 않는다. 18차는 기본 꺼짐이고, 21차는 그 캠페인 밖의 규칙에 영향을 주지 않는다. 원본 비교용 상태 덤프와 8비트 논리 화면도 그대로 둔다.

**21차 "Twisted Tide"**

- [x] **CP-KYIS-1 자료 연결과 배포.** [1595](docs/cpp-canon-1595-20261230.md) 완료. `assets/keep-your-island`를 읽고 Campaign 목록 맨 아래에 구분선과 캠페인을 넣어 스테이지 선택 창을 연다. 배포 스크립트의 언어별 본문 43개 검사는 그대로 두고 이 자료를 따로 담는다. 완료 기준: 여섯 언어에서 목록·이야기·스테이지 창이 나오고, 배포 ZIP과 소스 배포판에 자료가 들어 있다.
- [x] **CP-KYIS-2 월드·웨이브·적 이동.** [1595](docs/cpp-canon-1595-20261230.md) 완료. 시작 배치, 경로 다리, 180초·30초 카운트다운, 웨이브 출현 규칙, 갈래별 이동, 도착 때의 피해와 승패를 넣는다. 완료 기준: 여섯 스테이지에 들어가 자료의 웨이브 수·적 수·출현 간격이 dotnetpj·webpj와 같다. 사제가 없어도 바로 패배하거나 승리하지 않는다. 선행: CP-KYIS-1.
- [x] **CP-KYIS-3 플레이어 규칙과 유닛 업그레이드.** [1595](docs/cpp-canon-1595-20261230.md) 완료. 시작 자금 1000, 처치 수입 25%, Arc Spire 가격, Acid Barricade·Crystal Crab 금지, 최상위 다리, 유닛 업그레이드(계약 3.1절)를 넣는다. 완료 기준: 계약의 수치와 같고, 다른 캠페인·스커미시·LAN의 가격과 규칙은 변경 전과 같다. 선행: CP-KYIS-2.
- [x] **CP-KYIS-4 화면과 저장.** [1595](docs/cpp-canon-1595-20261230.md) 완료. 카운트다운·웨이브 표시, 가려진 위쪽 구역, 일그러진 적 그림, 도착 폭발, 다음 웨이브 바로 시작, 승리 창의 시간과 파괴 수, 완료 표시를 넣는다. 완료 기준: 한국어·영어의 4:3과 와이드에서 dotnetpj와 나란히 비교해 같고, 완료 기록이 재실행과 dotnetpj·elecpj에서 이어진다. 선행: CP-KYIS-3.
- [x] **CP-KYIS-5 확인과 배포.** [1595](docs/cpp-canon-1595-20261230.md) 완료. 완료 기준: 기존 전체 시험이 통과하고, 40웨이브를 시험용 시간 단축으로 돌려도 객체와 메모리가 쌓이지 않는다. MCP 조회에 카운트다운과 업그레이드 메뉴가 나오고 새 ZIP으로 확인한다. 난이도 체감과 완주는 사용자가 확인한다. 선행: CP-KYIS-4.

**18차 향상된 에셋**

- [x] **CP-ENH-1 묶음 읽기와 검증.** [1594](docs/cpp-canon-1594-20261230.md) 완료. `pack-2x`의 형식을 읽고 SHA-256과 원천을 확인한다. 완료 기준: dotnetpj와 같은 그림을 얻고, 묶음이 없거나 손상되면 원본 그림을 쓰며 이유를 로그에 남긴다.
- [x] **CP-ENH-2 두 배 크기 층.** [1594](docs/cpp-canon-1594-20261230.md) 완료(합성 시간 중앙값 약 4.5ms). 8비트 논리 화면은 그대로 두고 표시용 층을 옆에 그려 `GpuPresenter`의 색 화면 입력으로 넘긴다. 유닛·건물·지형·효과·구름·타이틀·커서를 다룬다. 완료 기준: 빠지거나 어긋난 그림이 없고 dotnetpj의 같은 장면과 같다. 끄면 화면이 변경 전과 픽셀까지 같다. 프레임 시간을 재서 적는다. 선행: CP-ENH-1.
- [x] **CP-ENH-3 옵션·저장·배포.** [1594](docs/cpp-canon-1594-20261230.md) 완료(ZIP 47MB 증가). 메인 메뉴와 미션 중 Options에 「향상된 에셋 사용」(기본 꺼짐)을 넣는다. 완료 기준: 고르면 바로 적용되고 재실행 뒤에도 유지되며 Reset All에서 꺼진다. 같은 `options.cfg`를 dotnetpj·elecpj가 읽는다. 배포 ZIP에 묶음과 `NOTICE.txt`를 넣고 늘어난 크기를 적는다. 선행: CP-ENH-2.

**16차 FSR 3.1 — [1607](docs/cpp-fsr31-1607-20261231.md) 완료**

- **먼저 풀 문제.** dotnetpj가 쓰는 FidelityFX SDK v1.1.4의 배포 DLL은 **Vulkan과 DirectX 12용뿐이다.** cpppj의 화면 출력(`GpuPresenter`)은 **Direct3D 11**이라 그대로 붙일 수 없다. DirectX 12 출력기를 새로 두거나 Direct3D 11과 12 사이에 화면을 공유하는 방법을 먼저 정해야 한다. → 두 방법의 시간 차이가 약 1ms 안쪽이라 **공유하는 방법**으로 정했다.

- [x] **CP-FSR31-1 연결 방식 조사와 설계.** [1607](docs/cpp-fsr31-1607-20261231.md) 완료. 선행: CP-KYIS-5, CP-ENH-3과 그때 등록돼 있는 다른 작업. 완료 기준: 두 방법을 작은 시험으로 비교해 하나를 정하고, 창 모드·전체화면·캡처·녹화·장치 손실에 주는 영향과 ARM64·미지원 장치의 FSR 1.0 복구 방법을 설계 문서에 적는다.
- [x] **CP-FSR31-2 입력 자료.** [1607](docs/cpp-fsr31-1607-20261231.md) 완료(화면 132장이 dotnetpj와 바이트까지 같고 중앙값 약 1.7~1.9ms). dotnetpj의 `TemporalUpscaleInputs`를 기준으로 픽셀별 움직임·깊이·지터를 만든다. 완료 기준: 같은 장면에서 dotnetpj와 같은 값이 나오고 프레임당 시간을 적는다. 선행: CP-FSR31-1.
- [x] **CP-FSR31-3 출력 연결.** [1607](docs/cpp-fsr31-1607-20261231.md) 완료. cpppj는 해상도를 바꾸면 게임을 다시 시작하므로 크기 변경은 출력기 시험으로 봤다. 완료 기준: 1920×1080·2560×1440·3840×2160에서 FSR 3.1로 그리고, 미션 중 크기 변경과 장치 재생성 뒤에도 이어진다. DLL이 없거나 쓸 수 없는 장치에서는 FSR 1.0으로 그린다. 선행: CP-FSR31-2.
- [x] **CP-FSR31-4 옵션과 배포.** [1607](docs/cpp-fsr31-1607-20261231.md) 완료. 기본값은 당시 AGENTS.md 문구대로 FSR 1.0이었고 CP-FSR31-5에서 바꿨다. 배포 ZIP의 DLL·라이선스와 압축 해제본 실행도 확인했다([배포 기록](docs/fsr31-release-20261231.md)). Options에 「업스케일링 방법」(FSR 3.1 / FSR 1.0)을 넣는다. 이름, 저장 키, 쓸 수 없을 때 숨기는 규칙, 「프레임 출력」 향상 중의 처리는 dotnetpj와 같게 한다. **속도를 보고 자동으로 바꾸지 않는다**(2026-12-28 사용자 지시). 완료 기준: 바로 적용되고 재실행 뒤에도 유지되며, 세 크기의 속도와 화면을 FSR 1.0과 비교해 적는다. ZIP에 DLL과 라이선스를 넣는다. 별도 그래픽 카드와 실제 4K 화면은 사용자가 확인한다. 선행: CP-FSR31-3.
- [x] **CP-FSR31-5 기본값을 FSR 3.1로(2027-01-01 사용자 지시).** [1608](docs/cpp-canon-1608-20270101.md) 완료. AGENTS.md 16차가 "FSR 3.1 (단 3.1 사용 불가 시 1.0) 을 기본값으로 한다"로 바뀌었다. 고른 적이 없으면 FSR 3.1로 그리고, 쓸 수 없으면 FSR 1.0으로 그리되 저장하지 않는다. 저장값이 `fsr31`인데 쓸 수 없으면 `fsr1`로 바꾼다. 전체 회귀 5,651건 실패 0, 배포 ZIP 1608과 압축 해제본 확인도 끝났다.

<a id="keep-your-island-upgrade-2"></a>

### 0.31 21차 유닛 업그레이드 정책 변경(2026-12-30 AGENTS 변경) — 네 판본 완료

AGENTS.md `69e76d135`에서 바뀌었다. **순서는 사용자가 정했다: webpj·elecpj를 먼저 하고, 그다음 dotnetpj와 cpppj에 반영한다.** 규칙은 [공통 계약 3.1절](docs/keep-your-island-sacred-contract-20261229.md)에 적는다.

| 항목 | 전 | 후 |
| --- | --- | --- |
| 최고 레벨 | 3 | **10** |
| 가격 | 매번 건설 가격 | 첫 업그레이드는 건설 가격, 그다음부터 레벨마다 **20%씩 복리** |
| HP·공격력 | 원래 값의 20%씩 더함 | 레벨마다 **20%씩 복리** |
| 사정거리 | 20%씩 더함 | 원래 값의 **10%씩 더함, 3레벨까지만**(최대 120%) |

대상, 4초, HP 회복, Arc Spire 제외는 그대로다.

**같은 날 사용자 제보(완료):** 붉은 다리의 이음새가 붙어만 있는 것처럼 보이던 결함을 [E3077·2.512·1597](docs/keep-island-bridge-e3077-dn2512-20261230.md)에서 네 판본 모두 고쳤다.

**같은 날 사용자 요청(완료):** 공중 적이 좌우로 퍼져 나오는 규칙을 [E3078·2.513·1598](docs/keep-island-air-spread-e3078-dn2513-20261230.md)에서 네 판본 모두에 넣었다.

- [x] **CM-KYIS-UP2 공통 자료와 계약.** [E3076](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. `stages.json`의 업그레이드 규칙, 검사기, 계약을 고친다. 제네레이터 공급 범위와 반올림처럼 원문에 없는 값도 정해 적는다. 완료 기준: 검사기가 새 값을 확인한다.
- [x] **WB-KYIS-13·EL-KYIS-04 webpj·elecpj.** [E3076](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. 선행: CM-KYIS-UP2.
- [x] **DN-KYIS-12 dotnetpj.** [2.511](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. 선행: WB-KYIS-13.
- [x] **CP-KYIS-6 cpppj.** [1596](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. 선행: DN-KYIS-12. 완료 기준(세 항목 공통): 10레벨까지의 가격·HP·피해·사거리가 계약과 같고, 메뉴 제목이 X까지 나오며, 다른 미션의 값은 그대로다.

<a id="source-audit"></a>

### 0.32 소스 점검 — 주석 규칙과 악성 코드(2026-12-30 사용자 요청) — 완료

네 판본과 도구의 소스 전체를 점검했다. 기록과 방법은 [점검 기록](docs/source-audit-20261230.md)에 있다. 악성 코드는 없었다. 5,983개 파일에 설명을 달거나 진행 상황만 적은 주석을 고쳤다. 해시로 고정된 소스 약 900개는 이유를 적고 남겨 두었다. 보안 허점 한 건(도움말 링크로 프로그램이 실행될 수 있던 것)은 cpppj 1599에서 막았다.

- **주석만 바꾼 커밋.** cpppj 소스 대부분이 바뀌었지만 코드는 같다. 커밋 제목의 `[주석만]` 표시를 `webpj/tools/port-map.mjs`와 `dotnetpj/tools/cpp_sync.py`가 읽어 이식 대상 변경에서 뺀다. 앞으로도 주석만 바꾸는 cpppj 커밋에는 이 표시를 붙인다.
- [x] <a id="cm-aud-1"></a>**CM-AUD-1 희생 의식과 대기실의 전용 음악(점검 중 발견).** 곡이 시작은 됐지만, 의식이나 대기가 곡보다 길면 다른 곡으로 넘어갔다. 원본처럼 곡 기한이 지날 때마다 "의식 중인가", "대기실인가"를 현재 월드에 묻게 한다(처음에 "나오지 않는다"고 적은 것은 틀린 설명이었다). [기록](docs/scene-music-1600-e3079-20261230.md)
  - [x] **cpppj 1600.** 원본 관측 984행 일치, 실제 LAN 전투와 메타 대기실에서 확인.
  - [x] **webpj·elecpj E3079.** 같은 판정을 쓴다. elecpj 실제 창에서 의식 전체와 대기실을 확인했고, 메뉴에서 바로 메타로 들어가면 대기 곡이 나오지 않던 것도 고쳤다.

<a id="keep-your-island-balance-3"></a>

### 0.33 21차 "Twisted Tide" 추가 조정(2026-12-30 AGENTS 변경과 사용자 요청) — 네 판본 완료

규칙과 수치는 [공통 계약 3.2절](docs/keep-your-island-sacred-contract-20261229.md#balance-3)이 기준이다. 1·2는 AGENTS.md `837956303`, 3·4는 같은 날 사용자가 따로 요청했다.

| 번호 | 내용 | 전 | 바꾼 뒤 |
| --- | --- | --- | --- |
| 1 | 시작 자금 | 모든 난이도 1000 | 아주 쉬움 3000, 쉬움 2500, 보통 2000, 어려움 1500, 아주 어려움 1000 |
| 2 | Arc Spire 업그레이드 | 할 수 없음 | 다른 유닛과 같게 10레벨까지. 공격력만 원래 값의 5%씩 더함 |
| 3 | 웨이브별 적 HP | 웨이브마다 +6% | 5번째까지 그대로, 6번째부터 +8%(사용자 승인) |
| 4 | 유닛 회수 금액 | 건설 가격의 25% | 건설과 업그레이드에 들어간 돈 전체의 25%. HP 감가는 그대로 |

**워크샾 확인 결과:** 워크샾은 이미 4번 규칙대로다. 썬 워크샾 레벨 III은 들어간 돈 2,400의 25%인 600을 돌려준다. 코드와 웹 실행으로 확인했다.

순서는 앞선 변경과 같게 공통 자료 → webpj·elecpj → dotnetpj → cpppj로 한다.

- [x] **CM-KYIS-16 공통 자료와 검사기.** [E3080](docs/keep-island-balance-e3080-20261230.md) 완료. `stages.json`에 난이도별 시작 자금, 6번째 웨이브부터의 증가율, Arc Spire의 공격력 규칙을 넣는다. 자료 안내, [수치표](docs/keep-your-island-stage-tables-20261229.md), `tools/keep_island_check.py`와 그 시험을 함께 고친다. 아직 옛 규칙을 쓰는 판본이 같은 자료를 읽으므로 새 값은 새 이름(`difficultyMoney`, `hpPerWaveLate`, `upgrade.linearDamage`)으로 더했다. 옛 값 `startMoney`와 `upgrade.excluded`는 cpppj까지 끝난 뒤 지웠다. 완료 기준: 검사기가 새 값을 확인한다.
- [x] **WB-KYIS-16·EL-KYIS-05 webpj·elecpj.** [E3080](docs/keep-island-balance-e3080-20261230.md) 완료. [WB 인계](LEFT_JOBS.webpj.md#keep-your-island). 선행: CM-KYIS-16.
- [x] **CM-KYIS-17 붉은 다리에 플레이어 다리를 이을 수 있게 할지.** 2026-12-30 사용자 결정: 그대로 둔다. 붉은 다리의 이어지지 않은 면이 모두 닫혀 있어 이을 수 없고, 계약 2.1절을 여기에 맞게 고쳤다.
- [x] **DN-KYIS-15 dotnetpj.** [2.514](docs/keep-island-balance-dn2514-cp1601-20261230.md) 완료. [DN 인계](LEFT_JOBS.dotnetpj.md#keep-your-island).
- [x] **CP-KYIS-7 cpppj.** [1601](docs/keep-island-balance-dn2514-cp1601-20261230.md) 완료. 다시 시작해도 처음 난이도가 남던 결함도 고쳤다. 전류의 두 연결 지점을 모두 고치고 실제 실행에서 피해를 쟀다.
- **완료 기준(네 판본 공통):** 다섯 난이도의 시작 자금이 맞고 다시 시작해도 같다. 1~5번째 웨이브의 적 HP는 전과 같고 6·10·20·40번째가 계약 표와 같다. Arc Spire가 10레벨까지 오르고 공격력 145%, 이어진 두 스파이어 중 낮은 레벨이 방향마다 따로 적용된다. 업그레이드 중에 회수하면 워크샾처럼 방금 낸 비용은 빠진다. 업그레이드한 유닛의 회수 금액이 메뉴와 실제 지급에서 같고 계약의 예와 맞으며, HP를 깎으면 줄고 절반 아래면 0이다. 워크샾, 다른 미션, 적은 바뀌지 않는다.

<a id="kyis-results-endless"></a>

### 0.36 2027-01-01 새 요구 네 가지 — 완료

사용자가 2027-01-01에 요청했다. AGENTS.md에는 아직 없다(에이전트는 그 문서를 고칠 수 없다).

| 요구 | 대상 | 기준 문서 |
| --- | --- | --- |
| ① "Twisted Tide" 승리·패배 창에 보유 스톰파워와 실적, 패배 창 전에 플레이어 유닛이 모두 부서지는 연출 | 네 판본 | [공통 계약 3.3절](docs/keep-your-island-sacred-contract-20261229.md#results-endless) |
| ② "Twisted Tide" 무한 모드 스테이지. 승리가 없고 적의 HP가 계속 늘어난다 | 네 판본 | 같은 곳 |
| ③ 커스텀 맵의 시나리오 편집을 웹 기반 창으로 | webpj·elecpj | [웹 기반 설정 창 계약](docs/web-setup-panels-contract-20270101.md)·[WB 항목](LEFT_JOBS.webpj.md#web-panels) |
| ④ 스커미시 시작 전 설정을 웹 기반 창으로 | webpj·elecpj | 같은 곳 |

계약에서 **[기본]** 으로 적은 것은 에이전트가 정한 값이다. 사용자가 바꾸면 계약부터 고친다. ①과 ②의 순서는 앞선 변경과 같게 공통 자료 → webpj·elecpj → dotnetpj → cpppj다.

- [x] **CM-KYIS-18 실적 문구.** [E3093](docs/keep-island-results-endless-e3093-20270101.md) 완료. 스테이지 대본은 고치지 않고 목록 대본의 새 키로 넣었다. 아직 구현하지 않은 판본에 채워지지 않은 자리표시가 보이지 않게 하려는 것이다. 완료 기준: `python tools/keep_island_check.py` 통과.
- [x] **CM-KYIS-19 무한 모드 자료.** [E3093](docs/keep-island-results-endless-e3093-20270101.md) 완료. `stages.json`과 나눈 `endless.json`이다. 일곱째 스테이지의 지도와 되풀이할 웨이브 묶음, HP 증가율, 적 수 상한, 이름과 이야기(여섯 언어), 목록 줄. 스테이지가 여섯이라고 정해 둔 검사기와 배포 목록을 고친다. 완료 기준: 검사기가 200번째 웨이브까지의 HP와 적 수를 계산해 상한을 확인한다. 선행: CM-KYIS-18.
- [x] **WB-KYIS-17·18·EL-KYIS-06 webpj·elecpj.** [E3093](docs/keep-island-results-endless-e3093-20270101.md) 완료. [WB 인계](LEFT_JOBS.webpj.md#keep-your-island).
- [x] **DN-KYIS-18·19 dotnetpj.** [2.524](docs/keep-island-results-endless-dn2524-cp1612-20270101.md) 완료. [DN 인계](LEFT_JOBS.dotnetpj.md#keep-your-island).
- [x] **CP-KYIS-8 cpppj의 실적과 패배 연출.** [CP1612](docs/keep-island-results-endless-dn2524-cp1612-20270101.md) 완료. 선행: DN-KYIS-18.
- [x] **CP-KYIS-9 cpppj의 무한 모드.** [CP1612](docs/keep-island-results-endless-dn2524-cp1612-20270101.md) 완료. `package-cpppj.ps1`의 대본 수(언어마다 여덟 개)와 `endless.json`, 도움말의 스테이지 수도 고쳤다. 다음 배포 때 ZIP에 들어갔는지 확인한다. 선행: DN-KYIS-19.
- [x] **WB-PANEL-1~4·EL-PANEL-1 웹 기반 설정 창.** [E3095](docs/web-setup-panels-e3095-20270101.md) 완료. [WB 인계](LEFT_JOBS.webpj.md#web-panels).
- [x] **CM-SKIRMISH-NAMES 스커미시 금지 목록의 틀린 이름 넷(cpppj·dotnetpj).** [CP1613·DN 2.525](docs/skirmish-ban-names-20270101.md) 완료. 이름을 추정으로 적어 `sunWalker`가 Fire Ant, `sunBalloon`이 Whirligig, `windBalloon`이 Dust Devil, `rainBalloon`이 Man o'War로 나온다. TYPE 자료의 이름은 각각 Golem, Balloon, Air Ship, Cloud Floater다. 금지되는 유닛은 맞다. 고칠 곳: `cpppj/src/client/SkirmishSetup.cpp`, `dotnetpj/src/Netstorm.Client/SkirmishSetup.cs`. webpj·elecpj는 E3095에서 고쳤다.
- **완료 기준(①, 네 판본 공통):** 승리와 패배 창의 금액이 승패가 정해진 순간과 같다. 패배하면 플레이어의 모든 유닛이 부서지고 폭발이 끝난 뒤 창이 뜬다. 일시 정지, 다시 시작, 나가기를 연출 도중에 해도 멈추거나 다음 판에 남지 않는다. 연출이 처치 수와 금액을 바꾸지 않는다.
- **완료 기준(②, 네 판본 공통):** 승리 창이 나오지 않고 200웨이브를 시험용 시간 단축으로 지나도 객체와 메모리가 늘어난 채 남지 않는다. 같은 웨이브의 적 구성과 HP가 네 판본에서 같다. 최고 기록이 저장되고 Reset All에서 지워진다. 기존 여섯 스테이지는 그대로다.

<a id="nsmap"></a>

### 0.34 22차 커스텀 맵 새 포맷 `nsmap`(2026-12-31 AGENTS 변경과 사용자 결정) — 완료

형식, 동작, 편집 화면, 완료 기준은 [공통 계약](docs/nsmap-contract-20261231.md)이 기준이다. 지도(`.fort`)와 언어별 시나리오 파일을 `이름.nsmap` 하나로 합치고, 문구 자리에 ID를 넣어 언어마다 되풀이되던 설정을 없앤다. webpj는 이 차수에서 제외했고 [23차](LEFT_JOBS.webpj.md#web-custom-map)에서 한다.

**사용자 결정(2026-12-31).** 기존 맵은 저장할 때 `nsmap`으로 바꾸고 원래 파일은 남긴다. 기존 포맷으로 저장하는 기능과 삭제 안내는 만들지 않는다. 같은 이름이면 편집기와 사용자 제작 캠페인에서 `nsmap`만 쓴다. 손상되면 기존 맵을 대신 열지 않는다. 멀티플레이 요새와 `Guide*.english`는 바꾸지 않는다. 메시지·번역 편집 화면을 포함한다.

순서는 공통 자료 → cpppj → [elecpj](LEFT_JOBS.webpj.md#nsmap) → [dotnetpj](LEFT_JOBS.dotnetpj.md#nsmap)다(2026-12-31 사용자 요청으로 elecpj를 앞당겼다). 세 판본이 Windows에서 같은 맵 폴더를 쓰므로 **배포 ZIP은 세 판본의 구현이 끝난 뒤 함께 만든다.** cpppj의 16차보다 먼저 한다.

- [x] **CM-NSMAP-1 공통 자료와 검사 도구.** 2026-12-31 완료. 표본 36개와 [`tools/nsmap_check.py`](tools/nsmap_check.py)가 [공통 표본 안내](shared/nsmap/README.md)대로 통과하고, 원본 433개의 왕복 결과가 같다. 처음 정한 내용: `shared/nsmap/`에 JSON Schema, 정상·손상 표본, 언어별로 푼 결과를 두고 `tools/`에 파일 검사 도구를 만든다. 완료 기준: 계약 3절의 규칙마다 통과·거부 표본이 하나 이상 있고, 도구와 그 시험이 통과한다. 도구 사용법을 문서로 남긴다.
- [x] **CP-NSMAP-1 읽기·쓰기·문구 바꾸기.** [1602](docs/cpp-canon-1602-20261231.md) 완료. 파일과 게임 상태에 의존하지 않는 부품이다. 완료 기준: 공통 표본의 결과가 같고, 모르는 항목이 저장 뒤에도 남고, 번역이 없는 문구만 기본 언어로 나온다. 크기·깊이·Base64·ID 오류를 거부한다. 선행: CM-NSMAP-1.
- [x] **CP-NSMAP-2 기존 맵 변환.** [1602](docs/cpp-canon-1602-20261231.md) 완료. 영어 대본을 기준으로 뼈대를 만들고 같은 구역의 번역만 옮긴다. 완료 기준: 원본 433개의 지도 바이트와 기준 언어 대본이 변환 전과 같다. 영어·독일어 쌍 64개와 공식 번역 32개 미션의 결과가 계약 7절과 같다. 선행: CP-NSMAP-1.
- [x] **CP-NSMAP-3 목록·열기·저장·Test Battle.** [1603](docs/cpp-canon-1603-20261231.md) 완료. 완료 기준: 새 맵은 `nsmap` 하나만 만든다. 기존 맵은 열기만 해서는 파일이 생기지 않고 저장이나 Test Battle 때 `nsmap`이 생기며 기존 파일은 그대로다. 중복 이름·다른 이름으로 저장·삭제·손상·새 버전 번호가 계약 4절과 같다. 읽기 전용 설치 폴더에서도 동작한다. 선행: CP-NSMAP-2.
- [x] **CP-NSMAP-4 사용자 제작 캠페인.** [1603](docs/cpp-canon-1603-20261231.md) 완료. 착수할 때 사용자 폴더의 미션을 읽는 지금 경로를 먼저 확인한다. 완료 기준: 목록에서 `nsmap` 미션이 시작되고 다시 시작·다음 미션이 된다. 같은 이름의 `nsmap`이 있어도 공식 캠페인·스커미시·Twisted Tide·LAN이 전과 같다. 선행: CP-NSMAP-3.
- [x] **CP-NSMAP-5 언어 선택과 문구 편집 화면.** [1603](docs/cpp-canon-1603-20261231.md) 완료. 언어 화면, 메시지 목록(스크롤), 본문·버튼 문구 편집을 만든다. 완료 기준: 모든 메시지를 여섯 언어로 고칠 수 있고, 기본 언어 문구와 빠진 번역이 보이고, 저장 전에는 파일이 바뀌지 않는다. 새 화면 문구는 여섯 언어로 준비한다. 선행: CP-NSMAP-3.
- [x] **CP-NSMAP-6 메시지·버튼 추가와 삭제.** [1603](docs/cpp-canon-1603-20261231.md)·[1604](docs/cpp-canon-1604-20261231.md) 완료. 완료 기준: 계약 5절의 조건과 버튼 동작을 골라 더하고 지울 수 있다. 목록에 없는 기존 조건과 명령은 그대로 남는다. 지우면 모든 언어의 문구가 함께 없어진다. 선행: CP-NSMAP-5.
- [x] **CP-NSMAP-7 실제 창 확인과 배포.** 세 판본의 창 확인과 서로 열기는 [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md)에서, 새 ZIP의 압축 해제본 확인과 안내 문서는 [배포 기록](docs/nsmap-release-20261231.md)에서 끝났다. cpppj 전체 회귀는 1606에서 5,642건 실패 0이다([배포 기록](docs/guides-release-20261231.md)). 완료 기준: 계약 7절의 5·6번을 실제 창에서 확인하고, 세 판본의 파일을 서로 열어 본다. 전체 검사와 새 ZIP의 압축 해제본 확인을 마치고, 맵 제작 안내([mission-script.md](docs/formats/mission-script.md))와 형식 문서를 고친다. 선행: CP-NSMAP-4·6, DN-NSMAP-4, EL-NSMAP-4.
- [x] <a id="cm-guide-1"></a>**CM-GUIDE-1 사용자 제작 캠페인의 `Guide` 파일을 사용자 맵 폴더에서도 읽기(cpppj·dotnetpj).** 2026-12-31 배포본 확인에서 찾아 [1606](docs/cpp-canon-1606-20261231.md)·[2.520](docs/dotnet-guides-2520-20261231.md)에서 끝냈다([배포 기록](docs/guides-release-20261231.md)). 전에는 게임 폴더의 `d`에서만 읽었다. 완료 기준: 두 판본이 `CustomMaps\D`의 `Guide*.<언어>`를 목록에 넣고, 같은 이름이면 사용자 폴더 것을 쓰며, 공식 캠페인 목록은 그대로다. [nsmap.md](docs/formats/nsmap.md)의 폴더 표를 고친다.
- [ ] **[사용자] 만든 맵의 완주와 번역 문장 확인.** 배포본이 준비됐다.

<a id="editor-map-list"></a>

### 0.35 커스텀 맵 목록 창 개편(2027-01-01 사용자 요청) — 완료

**요구.** 메인 메뉴 → Edit의 목록 창에서 ① 한 줄에 맵 하나만 보이고 ② 페이지 이동을 글자 없는 화살표 버튼으로 따로 두고 ③ 검색 기능을 넣는다. 타당성 검토 결과와 창의 동작, 완료 기준은 [공통 계약](docs/editor-map-list-contract-20270101.md)이 기준이다. 세 판본 모두 있는 부품으로 만들 수 있다. webpj는 Edit가 없어 제외한다.

순서는 cpppj → [elecpj](LEFT_JOBS.webpj.md#editor-map-list) → [dotnetpj](LEFT_JOBS.dotnetpj.md#editor-map-list)다. 사용자가 권장안(창 안의 검색 칸)으로 세 판본을 차례로 구현하도록 결정했다. 배포본은 만들지 않는다.

- [x] **CM-MAPLIST-1 타당성 검토와 공통 계약.** 2027-01-01 완료. 640×480에서 버튼이 화면 밖으로 나가는 것과 두 열의 순서가 뒤집힌 것을 실제 화면에서 찾았다. 새 창으로 함께 없앤다.
- [x] **CP-MAPLIST-1 거르기와 페이지 계산.** [1609](docs/cpp-canon-1609-20270101.md) 완료. 공통 표본은 [`shared/editor-map-list`](shared/editor-map-list/README.md)에 있다. 화면과 파일에 의존하지 않는 부품이다. 완료 기준: 줄 수 0·1·한 페이지·한 페이지+1·552에서 빠지거나 겹치는 줄이 없고, 계약 4.1·4.3절의 줄 수와 검색 규칙을 지킨다. 다른 판본이 쓸 입력과 결과 표본을 함께 만든다.
- [x] **CP-MAPLIST-2 전용 목록 창.** [1609](docs/cpp-canon-1609-20270101.md) 완료. 검색 칸, 한 열 목록, 화살표 버튼, 페이지 숫자를 넣고 Edit의 목록을 이 창으로 바꾼다. 완료 기준: 계약 6절의 1~7번. `TellMapMenus`의 원본 대조 시험은 그대로 통과한다. 선행: CP-MAPLIST-1.
- [x] **CP-MAPLIST-3 MCP와 실제 창 확인, 안내 문서.** [1609](docs/cpp-canon-1609-20270101.md) 완료. Page Up/Down이 두 쪽씩 넘어가던 것은 [1610](docs/cpp-canon-1610-20270101.md)에서 고쳤다. 완료 기준: 계약 6절의 8번. 네 해상도와 여섯 언어를 확인하고, 이 창을 누르던 기존 확인 도구와 도움말·맵 제작 안내의 설명을 고친다. 전체 회귀와 배포 ZIP은 시점을 사용자에게 묻는다. 선행: CP-MAPLIST-2.
- [x] **CM-MAPLIST-2 세 판본 비교와 도움말.** 2027-01-01 완료. 같은 맵 폴더에서 세 판본이 463개 맵을 같은 이름과 순서로 보인다. 도움말 세 언어에 검색과 페이지 넘기기를 더했다. elecpj는 [E3086](docs/elecpj-map-list-3086-20270101.md), dotnetpj는 [2.522](docs/dotnet-map-list-2522-20270101.md)다.
- [x] **CM-FORTNAME-1 이름 창의 입력 칸이 창 밖으로 나오던 결함.** 2027-01-01 세 판본 완료(CP1611·DN 2.523·E3087, [기록](docs/fort-name-window-20270101.md)). 한국어의 새 맵 이름 창과 영어의 저장 창이 대상이었다. 전체 회귀와 배포본도 끝났다([배포 기록](docs/release-20270101.md)).

<a id="done"></a>

## 1. 완료 묶음과 근거

이미 마감한 구현을 다시 만들지 않는다. 단계별 현황은 [0.4](#stages), 완료 항목의 주소·해시·실행 수치와 1483~1583 단위별 표는 [CP1583 보관본](LEFT_JOBS.old.md#archive-20261226-through-1583)에 있다.

| 묶음 | 대표 근거 |
| --- | --- |
| 10.78 복원·호환·미션 수명 | [M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md)·[M8 관문](docs/exe/cpp-m8-final-gate-1327-20261122.md) |
| 사용자 홈·한국어·편집·최초 실행·아이콘·Reset All | [사용자 홈/편집](docs/exe/cpp-scenario-s4-readonly-home-20261111.md)·[최초 실행](docs/exe/cpp-first-run-1314-20261116.md) |
| 언어·화면·모딩·추가 사용자 요구 | [2절](#lang)·[출력 계약](#output-frame-quality)·[모딩](#cpp-modding)·[공통 제보](docs/user-reports-sendall-ai-energy-20261210.md) |
| LAN·서버 직접 접속·희생·개선 AI·AI 자금 | [3차 감사](docs/testing/cpp-stage3-audit-1568-20261224.md)·[개선 AI](#ai-improvement-stage20)·[AI 자금](#ai-production-funds) |
| 최종 제품·배포와 문서 | [1580](docs/testing/cpp-resume-final-1580-20261226.md)·[문서 세트](#docs-moddev-helps) |

<a id="bugs"></a>

### 1.1 알려진 버그

NB01~34의 최초 판정·재현 조건은 [현황표](docs/exe/cpp-known-bugs-status-20261111.md)에 있다. 그 표의 초기 분류 “MP 미수정 6건”은 현재 대기 수가 아니다. NB12·15·16·17은 1518~1522에서 한 PC TCP 조건 미재현, NB30·34는 1528~1529에서 수정했고 아래에 근거를 남겼다. D4의 자료 필요 12건과 D5의 공식 유지 결정, 자연 교전·실물 LAN 확인은 그대로다. 새 제보가 있으면 해당 NB를 다시 연다. 목록 밖 복원 결함(아크 스파이어 0×0·중앙섬 영역 읽기·메타 기본 이름)도 마감했으며 상세는 보관본에 있다.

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

- [x] **배포 ZIP(CP-ZIP-1~3).** 1546·1557·1568·1572·1580을 차례로 만들었고 최신은 1590이다([3절](#final-gate)).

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

## 3. 제품 관문·배포와 유지할 계약

**최신 제품·ZIP 1590.** `extracted/cpp-package-1590/NetstormReborn-11.01-cpppj-1590.zip`은 209,435,270바이트·2,114항목, SHA-256 `5eba8bd07cb2716aba3c0ef7d78f5244a687cbfec47649273c285b1c48ba5d87`이다. 저장소 자료로 생성해 원천 전수·필수/금지·압축 해제 바이트를 대조했다. 설치본 실제 미션 5단계·혼합 스커미시 2조합·Tutorial6 3단계와 QuickJS 6/6이 통과했고 실행 뒤 설치 파일 2,114개가 불변이다. 자연 완주·전 기능 GUI 재확인을 뜻하지 않는다. [1590 결과](docs/testing/cpp-difficulty-1590-20261227.md)

M8(1327)·일본어 관문(1362)·3차 관문(1568)·선택형/GUI(1481)는 각각 당시 범위의 근거다. 최신 배포에서 전부 반복한 것으로 세지 않는다. 이전 ZIP/EXE 해시와 관문 표는 [CP1583 보관본](LEFT_JOBS.old.md#archive-20261226-through-1583) 3절에 있다.

<a id="contracts"></a>

## 4. 유지할 계약과 검사 기준선

### 4.1 구현 계약

- 장기 Client의 Pool/TYPE/SP/HP/목록·Player/시계·단일 난수를 공유한다. 임시 World/Player·가짜 ACK·빈 성공 callback으로 활성 호출자를 대신하지 않는다.
- weak 대여 → 실제 Runtime pin → 함수 사본 → 호출을 유지하고 backing보다 본체를 먼저 반납한다. NoWorld는 메타 TYPE108/109/161만 허용한다.
- LAN/R은 현재 TCP/UDP·주소·시계 소유자를 유지한다. compact 3BYTE/47BYTE는 호환 범위이며 폐기7f/80·온라인 검증·PIRATE quota·원문에 없는 관리 포트는 복구하지 않는다. IPX/SPX는 명시 미지원이다.
- 스커미시 생성 동안만 MP 규칙을 쓰고 예외에도 모드를 복원한다. 5명 이상은 100섬 한계 때문에 군도 밀도 5~8%다.
- QuickJS 상류 파일/provenance/`-text`·ScriptEngine 경계, 공통 모드 API·한도·게임/모드 난수 분리를 지킨다. 파일·네트워크·OS·임의 평가를 노출하지 않는다.
- 세부 필드·가상표·호출 순서는 [M6 종결](docs/exe/cpp-m6n-reachability-closure-20261111.md)과 [1310 보관본](LEFT_JOBS.old.md#archive-20261114-through-1310)을 따른다.

<a id="baselines"></a>

### 4.2 과거 실패와 현행 기준선 — 실행 범위를 구별한다

**최신1590:** 기본 전체 실행 파일 **5,574/5,574·실패 0·종료 0**, 집중 32/32. 최종 코드 첫 전체는 431.72초였고 최종 코드 전체 9~11회는 같은 실행 파일로 모두 통과했다. 추가 관찰은 사용자 결정으로 종료했다. [1590](docs/testing/cpp-difficulty-1590-20261227.md)

선택형 131개·GUI 묶음의 마지막 전체 실행은 1481(제품1479)이다. 그때의 실패는 CP-REG-1~8(1501~1545)에서 개별 마감했지만 선택형/GUI 전체를 반복하지 않았다. 예전 pop_context·world_generation·menu/file의 실패 수와 기대값 교정 이력은 [CP1583 보관본](LEFT_JOBS.old.md#archive-20261226-through-1583) 4.2절에 있다. 기본 전체 통과를 선택형·물리 환경·자연 플레이 전체 통과로 확대하지 않는다.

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
3. HJOW-Athlon은 VS18/MSBuild18이다. HJOW-X3D도 VS18을 쓴다([CM-VS-2](#cm-vs-1)). 2022로 만든 `cpppj/build`는 `build-cpppj.ps1`이 새로 구성한다([CM-VS-3](#cm-vs-1)). 아래4병렬 명령의 실제 종료0을 확인한다. **빌드 중 제품 소스를 수정하지 않는다.** 큰 헤더 변경은 긴 재컴파일을 일으킨다.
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
16. **배포판 폴더와 정리(2026-12-30 사용자 지시).** 배포판은 루트 `dist/`에 만들고 압축 해제 확인도 그 밖의 임시 폴더에서 한 뒤 치운다. 용량 정리는 사용자가 [`clean.bat`](docs/clean-bat.md)으로 한다. 지우면 안 되는 새 근거 자료는 `extracted/evidence/`에 두거나 `tools/clean-outputs.ps1`의 `$Protected`에 더한다. 네 판본 공통이다.

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
```

<a id="refs"></a>

## 7. 근거·보관

**2026-12-26 2차 정리 완료(CP1583·DN2.478·WB/EL E3034 기준).** 정리 직전 [원문 전문](LEFT_JOBS.old.md#archive-20261226-through-1583)을 바이트·SHA-256과 함께 보관했다. 완료한 사용자 요구·이전 관문·해시·시험 이력은 요약하고, CP1577·1579의 타 판본 반영 및 모드 문서 배포 완료를 공통 현황에 반영했다. AGENTS 최신 커밋과 Git에서 제외된 원본의 로컬 존재 여부도 갱신했다. 제품 변경·빌드·게임 실행·전체 회귀는 이번 작업에서 하지 않았다.

**같은 날 보완.** 정리 뒤 원본 폴더가 Git에서 빠진 영향을 조사해 [CM-ORIG·CM-CI-1](#cm-orig-1)·D15를 등록하고 인트로 영상을 cpppj 에셋으로 옮겼다. README 한/영도 최신화했다.

**2026-12-27 난이도 정책 계획 반영.** AGENTS `7e3c5b148`과 현행 cpppj 계산기·미션 시작·AI 선택을 정적으로 대조해 CP-DIFF-4~8을 등록했다. 11차·20차의 추가 적용을 미완료로 표시하고, 12차 스커미시 회귀를 연결했다. 이번 변경은 계획 문서뿐이며, 제품 구현·빌드·게임 실행·배포 및 타 판본 반영은 하지 않았다.

이전 전체 보관본 목록은 [직전 본문의 7절](LEFT_JOBS.old.md#archive-20261226-through-1583)에 있다. [1580 보관본](LEFT_JOBS.old.md#archive-20261226-through-1580)과 그 앞 원문·근거는 수정하지 않았다.

주요 기준: [SOURCE_MAP](cpppj/SOURCE_MAP.md)·[디컴파일 신뢰도](docs/exe/decompile-reliability.md)·[제품](docs/exe/cpp-product-1101-20261101.md)·[미션 대응](docs/gameplay/demo-campaign-map.md)·[MCP/session dump](docs/exe/cpp-session-state-dump-20261109.md).

**2026-12-27 난이도 추가 정책 완료(CP1590).** CP1586~1590으로 계산·아군 자금·일반 동맹 개선 전략·튜토리얼 자금 예외를 연결하고 실제 경로·최종 전체·배포를 확인했다. CM-BSOD-1은 전체 11회 충돌 0에서 2026-12-27 사용자 결정으로 추가 관찰을 종료했다. 12회차는 사용자 중단이며 완료 횟수에 넣지 않는다.
