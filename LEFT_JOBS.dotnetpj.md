# LEFT_JOBS.dotnetpj — 현행 상태와 남은 작업

**현재(제품 2.532, 배포본 2.532(Windows)·2.525(Linux x64), 정기 전체 회귀 2.532, 문서 정리 2026-12-26).** 싱글플레이는 메뉴에서 시작해 건설·생산·전투까지 진행되고, 한 PC에서 창 두세 개로 하는 LAN 전투도 cpppj·elecpj를 상대로 접속·전투·희생·인수·재접속까지 된다. 34경로의 시작 90프레임 화면과 상태, 미션 경로의 4,000프레임 진행이 cpppj와 같다(진행 비교는 AI 자금 관문을 끈 비교 빌드, [2.468](docs/dotnet-canon-2468-20261225.md)·[2.471](docs/dotnet-canon-2471-20261225.md)). **완성된 상태로 보지 않는다.** 사람이 미션을 끝까지 이겨 확인한 적이 없고(아군 AI로는 배포 ZIP에서 1-1·1-2를 이겼다, 2.501), 두 컴퓨터의 통신은 Windows와 WSL 사이에서만 보았다. "구현"·"확인"의 대부분은 개발 빌드·자동화 입력에서 본 것이다([확인 범위 표](#verify-scope)).

**목적 변경(2026-12-27 사용자).** 프로젝트의 주 목적이 원본 복각에서 버그 수정·경험 개선·새 콘텐츠 추가로 바뀌었다([공통 기준](LEFT_JOBS.md#project-purpose)). dotnetpj는 cpppj와 체감 차이가 남아 있으므로 [플레이 경험 재대조](#dn-experience)가 첫 작업이고, FSR 3.1을 [확정 작업](#dotnet-dlss)으로 올렸다. DLSS 4.5는 2027-01-02 사용자 지시로 시작해 Windows x64에 넣었다([2.527](docs/dotnet-dlss-2527-20270102.md)).

**빌드 도구(2027-01-02 사용자 지시).** Windows 빌드에는 Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구와 CMake 4.2 이상이 필요하다. CMake가 PATH에 없으면 `find-cmake.ps1`이 Visual Studio에 든 것을 찾는다([CM-VS-1](LEFT_JOBS.md#cm-vs-1)). 게임 코드는 바꾸지 않아 제품 번호는 그대로다.

**다음 제품 단위 번호는 2.533이다.** 2.532는 미리 골라 둔 유닛이 완성돼도 커서가 바뀌지 않던 결함과 전체 화면에서 돌아온 창의 위치를 고쳤다([2.532](docs/dotnet-2532-20270103.md)). 전체 회귀가 통과했고 Windows 배포본을 만들어 실행까지 확인했다. 2.531은 Windows 배율이 100%가 아니어도 실제 화소로 그린다([2.531](docs/dotnet-dpi-2531-20270103.md)). 전체 회귀가 통과했고 Windows 배포본을 만들어 실행까지 확인했다. 2.530은 옵션 「업스케일링 방법」의 DLSS를 "DLSS 4.5"로 표시한다([2.530](docs/dotnet-dlss-fetch-20270103.md#dn-2530)). 2.529는 난이도 배율을 모든 행동에 걸고 스커미시 시작 섬을 정리했다([2.529](docs/ai-cadence-1615-20270102.md)). 전체 회귀는 통과했고([기록](docs/release-20270103.md#regression)), Windows 배포본을 DLSS를 넣어 만들었다([기록](docs/dotnet-dlss-fetch-20270103.md)). 2.528은 메뉴 버튼의 눌린 그림과 효과음이 뗄 때까지 미뤄지던 결함을 고쳤다([2.528](docs/dotnet-button-press-2528-20270102.md)). 2.527은 옵션 「업스케일링 방법」에 DLSS 4.5를 넣었다(Windows x64의 Vulkan·DirectX 12, [2.527](docs/dotnet-dlss-2527-20270102.md)). 배포본과 전체 회귀는 아직이다. 2.526은 게임 창을 OpenGL이 쓰고 있다고 Vulkan이 거절되어 시작 직후 종료되던 결함을 고쳤다([2.526](docs/dotnet-vulkan-window-2526-20270102.md)). 2.525 배포본에는 이 수정이 없고, 새 배포본은 사용자가 시점을 정한다. 전체 회귀는 2.526에서 통과했다. 2.525는 스커미시 금지 유닛의 틀린 이름 넷을 고쳤다([2.525](docs/skirmish-ban-names-20270101.md)). 2.524는 21차 캠페인의 승패 창 실적, 패배 연출, 무한 모드다([2.524](docs/keep-island-results-endless-dn2524-cp1612-20270101.md)). 둘 다 2.525 배포본에 들어 있다([배포 기록](docs/release-20270102.md)). 2.523은 이름 창의 입력 칸이 창 밖으로 나오던 결함을 고쳤다([2.523](docs/fort-name-window-20270101.md)). 2.520 뒤의 변경은 모두 2.523 배포본에 들어 있다([배포 기록](docs/release-20270101.md)). 2.522는 Edit의 맵 목록을 검색과 화살표 페이지 버튼이 있는 새 창으로 바꿨다([2.522](docs/dotnet-map-list-2522-20270101.md)). 2.521은 FSR 3.1을 쓸 수 없으면 저장값도 FSR 1.0으로 바꾼다([2.521](docs/dotnet-upscaler-2521-20270101.md)). 2.520은 사용자 맵 폴더의 `Guide` 파일도 사용자 제작 캠페인 목록에 넣고 새 배포본을 만들었다([2.520](docs/dotnet-guides-2520-20261231.md), [배포 기록](docs/guides-release-20261231.md)). [22차 커스텀 맵 새 포맷 `nsmap`](#nsmap)의 구현과 세 판본 교차 확인은 [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md)에서 끝났다. 전체 회귀와 배포본(DN-NSMAP-5, [배포 기록](docs/nsmap-release-20261231.md))도 끝났다. 그 앞에 등록된 작업은 모두 끝났다. 2.516은 21차 시작 화면의 위치 수정이다([2.516](docs/keep-island-balance-dn2514-cp1601-20261230.md), 배포 ZIP은 사용자 결정으로 나중에 만든다). 2.515는 유닛 메뉴를 열면 사라지던 웨이브 표시 수정과 전체 회귀, 새 배포 ZIP이다([2.515](docs/keep-island-balance-dn2514-cp1601-20261230.md)). 2.514는 21차 추가 조정(난이도별 시작 자금, Arc Spire 업그레이드, 6번째 웨이브부터의 난이도 심화, 회수 금액)과 새 배포 ZIP이다([2.514](docs/keep-island-balance-dn2514-cp1601-20261230.md)). 2026-12-30 소스 점검에서 주석만 보완했고 제품 번호는 그대로다([점검 기록](docs/source-audit-20261230.md), 전체 회귀 11,813건 실패 0). 2.513은 21차 공중 적의 퍼진 등장과 새 배포 ZIP이다([2.513](docs/keep-island-air-spread-e3078-dn2513-20261230.md)). 2.512는 21차 붉은 다리의 잘못 고른 조각 수정과 새 배포 ZIP이다([2.512](docs/keep-island-bridge-e3077-dn2512-20261230.md)). 2.511은 21차 유닛 업그레이드의 새 정책(최고 10레벨, 20% 복리, 사정거리 10%씩 3레벨까지)과 새 배포 ZIP이다([2.511](docs/keep-island-upgrade-e3076-dn2511-20261230.md)). 2.510은 업데이트·기술 지원 팁 삭제, 메인 메뉴 도움말의 "지식", 팁을 끝까지 본 뒤 처음으로 돌아가지 않던 결함 수정과 새 배포 ZIP이다([근거](docs/dotnet-canon-2510-20261230.md)). 2.509는 21차 캠페인의 플레이 의견 여섯 가지(출현 간격, 승리 창, 멈추는 적, 간헐천 2배, 도착 폭발, 가격 확인)와 새 배포 ZIP이다([근거](docs/keep-island-fixes-e3070-dn2509-20261230.md)). 2.508은 21차 캠페인의 적 경로를 다리 조각을 이은 모양으로 바꾸고 새 배포 ZIP을 만들었다([근거](docs/keep-island-path-e3069-dn2508-20261229.md)). 2.507은 21차 캠페인의 적 3배, 웨이브별 HP 보너스, 검붉은 최상위 다리, 썬 워크샾 레벨 III, 새 이름과 새 배포 ZIP이다([근거](docs/keep-island-tide-e3068-dn2507-20261229.md)). 2.506은 Linux에서 인트로 영상과 모드를 동작하게 했다([근거](docs/dotnet-linux-native-2506-20261229.md)). 새 Windows ZIP은 만들지 않았다. 2.505는 21차 캠페인의 유닛 업그레이드와 새 배포 ZIP이다([근거](docs/dotnet-canon-2505-20261229.md)). 2.504는 21차 캠페인 조정(시작 자금 1000, 먼 간헐천, 경로 2배)을 넣은 새 배포 ZIP이다([근거](docs/dotnet-canon-2504-20261229.md)). 2.503은 개선 AI의 사제가 위험한 채집·건설을 피하고 신전 곁에 머물게 하고 새 배포 ZIP을 만들었다([근거](docs/dotnet-canon-2503-20261229.md)). 2.502는 MCP의 메시지 창 조회·클릭과 플레이 조회를 더했다([근거](docs/dotnet-canon-2502-20261229.md)). 2.501은 2.498~2.500이 든 새 배포 ZIP을 만들어 1-1 조작 여섯 단계와 아군 AI의 1-1·1-2 승리·저장을 확인했다(코드 변경 없음)([근거](docs/dotnet-canon-2501-20261229.md)). 2.500은 건설 메뉴·전투 안내·채팅 도우미에 남아 있던 영어를 다섯 언어 공통 표에 보충했다(코드 변경 없음)([근거](docs/build-menu-translation-3062-20261229.md)). 2.499는 21차 캠페인의 간헐천 아랫부분이 잘려 보이던 결함을 고쳤다(webpj 기준 사용자 제보, 세 판본 공통)([근거](docs/webpj-keep-island-geyser-3061-20261229.md)). 2.498은 Linux 편집기의 맵 저장·다시 열기를 확인하고 뒤섞이던 맵 목록 순서를 고쳤다([근거](docs/dotnet-linux-2498-20261229.md)). 2.497은 사제의 기도와 주문 시전을 실제 LAN 전투에서 확인했다. 제품 코드는 2.496과 같다([근거](docs/dotnet-canon-2497-20261229.md)). 2.496은 새 배포 ZIP에서 21차 캠페인과 인트로 자막을 확인하고 도움말에 캠페인 설명을 넣었다([근거](docs/dotnet-keep-your-island-2495-20261229.md)). 2.495는 21차 캠페인 "Twisted Tide"를 만들었다([근거](docs/dotnet-keep-your-island-2495-20261229.md)). 2.494는 영어 인트로를 대신 보여 주는 네 언어에 번역 자막을 붙였다([근거](docs/dotnet-intro-subtitles-2494-20261229.md)). 2.493는 다른 컴퓨터의 메타 전투에서 방장 주소를 바로잡고 메타 화면의 서버 이름 줄을 채웠다([근거](docs/elecpj-meta-two-pc-3043-20261228.md)). 2.492는 Linux에서 Node.js로 로컬 서버를 열고, 세로가 긴 화면의 왼쪽 막대 검은 띠를 고치고, 새 ZIP의 난이도와 FSR을 확인했다([근거](docs/dotnet-linux-server-2492-20261228.md)). 2.491은 FSR 3.1을 Vulkan·DirectX 12에 연결하고 옵션에 업스케일링 방법을 넣었다([근거](docs/dotnet-fsr31-2491-20261228.md)). 2.490는 FSR 3.1의 SDK 판과 연결 방식을 정하고 움직임·깊이·반응 마스크를 만드는 계산을 넣었다([근거](docs/dotnet-fsr31-design-2490-20261227.md)). 2.489는 Linux x64에서 메뉴·미션·전투·배포본이 동작하게 하고 난이도 대응표를 대조했다([근거](docs/dotnet-linux-2489-20261227.md)). 2.488는 튜토리얼 1~6에서 동맹·적 AI의 난이도별 시작 자금도 뺐다(사용자 결정)([근거](docs/difficulty-tutorial-money-20261227.md)). 2.487는 2026-12-27 난이도 정책(쉬움 계열의 플레이어·동맹 지원, 아주 어려움 채취 +2)을 적용했다([근거](docs/dotnet-difficulty-2487-20261227.md)). 2.486는 창 뒤로 새는 클릭과 세 언어의 빈 정보 창, 금액 부족의 물음표를 고치고 장면별로 cpppj와 대조했다([근거](docs/dotnet-canon-2486-20261227.md)). 2.485는 언어를 바꾸면 게임이 종료되던 결함과 한글이 ?로 나오던 자리를 고치고 막힌 칸 격자·신전 소리·카메라 사본을 연결했다([근거](docs/dotnet-canon-2485-20261227.md)). 2.484는 전투 결과 알림을 잇고 편집기의 좌클릭 선택과 선택 키를 원문과 맞췄다([근거](docs/dotnet-canon-2484-20261227.md)). 2.483는 화면 이동(Alt·가운데 버튼)·방향키 반복·가장자리 스크롤·짧은 클릭을 원문 순서로 이었다([근거](docs/dotnet-canon-2483-20261227.md)). 2.482는 게임 시계·채취 커서·소리 연결과 프레임 속도를 고쳤다([근거](docs/dotnet-canon-2482-20261227.md)). 2.481은 한국어·일본어의 스톰파워 숫자를 원본 굵기로 되돌렸다([근거](docs/storm-power-font-weight-20261227.md)). 2.480은 원본 영상이 없는 네 언어의 인트로를 영어 영상으로 바꿨다([근거](docs/originals-free-build-20261227.md)). 정기 전체 회귀는 2.479에서 실패 없이 끝났고 다음은 2.483 뒤다([5절](#regression-next)).

| 구분 | 지금 있는 일 | 자세한 곳 |
| --- | --- | --- |
| **다음 작업** | **등록된 구현 작업은 없다.** [DN-CURSOR-1 완성된 유닛의 커서](#dn-cursor-1)와 [DN-WINPOS-1 창의 위치](#dn-winpos-1)는 [2.532](docs/dotnet-2532-20270103.md)에서 끝났다. [DN-DPI-1 Windows 배율](#dn-dpi-1)은 [2.531](docs/dotnet-dpi-2531-20270103.md)에서 끝났다. [모든 행동의 난이도 배율과 시작 섬](#dn-aicad)은 [2.529](docs/ai-cadence-1615-20270102.md)에서 끝났다. 전체 회귀는 2.532에서 통과했다. **Windows 배포본 2.532는 DLSS를 넣어 만들었고([기록](docs/dotnet-2532-20270103.md)), 실행을 확인했다. Linux 배포본이 남았다([DN-REL-2529](#dn-release-dlss)).** [16차 DLSS 4.5](#dotnet-dlss)는 [2.527](docs/dotnet-dlss-2527-20270102.md)에서 Windows x64까지 끝났다. Linux는 사용자 지시로 미뤘다. 그 앞의 작업은 다음과 같이 끝났다. [22차 커스텀 맵 새 포맷 `nsmap`](#nsmap) 구현은 [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md)에서 끝났다. 배포본도 확인했다([배포 기록](docs/nsmap-release-20261231.md)). 전체 회귀는 2.519에서 실패 0이다. [CM-GUIDE-1](LEFT_JOBS.md#cm-guide-1)도 [2.520](docs/dotnet-guides-2520-20261231.md)에서 끝났다. [커스텀 맵 목록 창 개편](#editor-map-list)(DN-MAPLIST-1~2)도 [2.522](docs/dotnet-map-list-2522-20270101.md)에서 끝났다. 전체 회귀와 배포본도 2.523에서 끝났다([배포 기록](docs/release-20270101.md)). [21차 추가 조정](#keep-your-island)(DN-KYIS-15)은 [2.514](docs/keep-island-balance-dn2514-cp1601-20261230.md)에서 끝났다. 그 앞에 등록된 작업은 모두 끝났다. 2026-12-30의 메인 메뉴 추가 요구(DN-TIP-1, DN-KNOW-1~2)는 2.510에서, 2026-12-29에 등록한 작업은 2.502~2.509에서 끝났다 | [작업 항목](#main-menu-additions) |
| 새로 등록된 일(2027-01-01) | 21차 캠페인의 승패 창 실적·패배 연출과 무한 모드([DN-KYIS-18·19](#keep-your-island))는 [2.524](docs/keep-island-results-endless-dn2524-cp1612-20270101.md)에서 끝났고 2.525 배포본에 들어 있다 | [공통 등록](LEFT_JOBS.md#kyis-results-endless) |
| 이 PC에서 바로 할 수 있는 일 | 등록된 구현 작업은 없다. 21차 캠페인([DN-KYIS](#keep-your-island))은 2.496에서 끝났다. 정기 전체 회귀([5절](#regression-next))는 시작 시점을 사용자에게 묻는다. Linux 영상·모드 라이브러리(R10-08·09)는 2.506에서 끝났다 | [DN-KYIS](#keep-your-island)·[재대조](#dn-experience)·[FSR 3.1](#dotnet-dlss)·[R10](#r10-detail) |
| 다른 PC·장치가 필요한 일 | RTX 20·30·40이 있는 Windows PC(DLSS의 부담), 실제 GPU가 있는 Linux, PC 두 대의 LAN, Apple Silicon Mac, Windows 11/ARM·4K·다른 GPU | [DN-V6](#verify-bundles)·[R10](#r10-detail) |
| 사용자가 할 일 | 직접 플레이·완주, 전체화면·소리·터치, 번역 문장 검수 | [사용자 개입 목록](#user-needed) |
| 보류(지시 전에는 하지 않음) | 조각 회전 대체(D11), 한국어 글자 선명도(D8), 알려진 버그의 재현 조건(D4), 개선 AI의 후속 조정, 제작자용 명령, `TEST02.fort` | [보류 목록](#on-hold) |

**사용자가 정한 진행 방식(계속 유효).** webpj·elecpj 작업을 DN보다 먼저 한다(2026-12-23, [WB 인계](LEFT_JOBS.webpj.md#next)). 멀티플레이 관련 작업은 DN과 함께 한다(2026-12-24). DN 플레이 시험은 다음으로 미루고, 캠페인 완주가 필요한 항목은 모두 연기한다(2026-12-24, 1-1은 사용자가 직접 플레이). cpppj 제품은 1579/ZIP1580이며, 공통 문서 작업은 CP1583까지 완료했다.

정리 직전 원문은 [2.478 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2478)에 있고 더 앞은 [old 문서 머리 색인](LEFT_JOBS.dotnetpj.old.md)에서 찾는다. 단위 근거는 `docs/dotnet-canon-NNNN-*.md`이고, 이름이 다른 것은 [6절](#dotnet-archive-log)에 적었다. cpppj·공통은 [LEFT_JOBS.md](LEFT_JOBS.md), 웹·Electron은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)가 기준이다.

<a id="dotnet-overview"></a>

## 0. 현재 상태와 다음 작업

실행 경로는 `Netstorm.Game`(`Netstorm.exe`) + 내부 `Netstorm.Client` 하나다.

| 영역 | 지금까지 본 것과 근거 | 결함·확인하지 않은 것 |
| --- | --- | --- |
| 캠페인·튜토리얼·훈련(31미션)·데모 3 | 영어·한국어 진입 600프레임 62/62 종료 0(2.286), 1-1~1-5 아군 AI 각 15,000프레임 종료 0(2.331·2.335). 사람 입력의 건설·연구·생산·업그레이드·이동·회수·다리 놓기가 cpppj와 같다(2.472). 다리 단축키와 게임 중 키·마우스는 배포 ZIP의 실제 입력으로 대조했다(2.377·2.388·2.389). 한글 입력 상태에서도 글자 단축키가 듣는다(2.451) | 자연 승리·완주는 확인하지 않았다. 승리 창·Next Mission·최종 엔딩은 동맹을 바꾼 대본으로만 봤다(2.284·2.291). 적 사제를 든 운반체로 제단을 누르는 조작은 [2.508](docs/dotnet-captive-altar-2508-20261230.md)에서 확인했다 |
| 대본 전체·사용자 제작 | `originals/d` 대본 437개 중 423개가 600프레임을 통과했다(2.320). 10개는 안내 화면 파일이다. fort가 없는 4개는 안내 창을 띄운다(2.451) | — |
| 스커미시 | 설정·시작·적 AI 건설·개선 AI 전개(2.318~2.320·2.473), 여섯 언어 시작 화면(2.408·2.446) | 전투·승패(사용자) |
| Edit | 맵·시나리오 편집, Add Island, Save as, Test Battle. 화면·저장 파일이 cpppj와 같다(2.464) | — |
| 설정·표시 | 6개 언어, 해상도 7 + FSR 12(Windows), 안티앨리어싱, 출력 프레임 기본/향상, 5단계 난이도, 그래픽 모드 Vulkan(기본)·DirectX 12와 OpenGL 복구, Reset All, 향상된 에셋, 자동 데모. 배포 ZIP으로 메뉴·옵션(2.370·2.387)·설정 저장(2.438)·향상된 에셋(2.453)을, 개발 빌드로 여섯 언어의 Campaign·Credits·브리핑(2.446)을 확인했다 | 일본어 글꼴과 난이도별 간헐천도 배포 ZIP에서 확인했다([2.477](docs/dotnet-canon-2477-20261226.md)). 물리 화면의 육안 확인은 사용자 몫이다 |
| 로컬 멀티플레이 | 한 PC에서 LAN 대기실 → 전투 → 건설·생산·송금·동맹·무승부·희생 → 인수·재접속·신전 상승, cpppj·elecpj 교차, 세 명 전투, 메타 서버 직접 접속(2.340~2.472). 배포 ZIP에 `R.exe`를 넣는다([사용법](docs/dotnet-server-usage.md)) | 두 컴퓨터의 메타 전투는 Windows와 WSL로 보았다([2.493](docs/elecpj-meta-two-pc-3043-20261228.md)). 실제 인터넷 접속은 보지 않았다. 싸워서 이기고 지는 결과는 사용자 확인이다 |
| 모딩·MCP | 14차 QuickJS 모드(2.454~2.459), 로컬 MCP(2.424~2.426) | Windows ARM64·Linux용 엔진 DLL |

- <a id="verify-scope"></a>**확인 범위(중요).** 실제 창 검사는 거의 모두 **개발 빌드**(`bin/Release`)에 `--ui-script` 자동화 입력과 `--fixed-frame-ms` 고정 시각을 쓴 것이다. 자동화 키는 입력 큐에 사건을 바로 넣으므로(2.177) 실제 키보드가 지나는 경로를 확인하지 못한다. 배포 ZIP 실행은 아래 표의 범위뿐이다.

| 실행 형태 | 확인한 것 |
| --- | --- |
| 배포 ZIP, 실제 OS 입력(에이전트의 Win32 `mouse_event`·`keybd_event`)·실제 시계 | cpppj 1546과 나란히: 그래픽 모드 전환·설정 초기화·한국어 옵션 메뉴(2.369), 메인 메뉴 옵션·도움말·해상도 하위 메뉴의 5개 언어와 메뉴·미션 ESC(2.370), 난이도 표시·저장·초기화(2.371), 1-1 객체 메뉴·바깥 클릭·사제/신전 메뉴 한국어·다리/직전 키·T·Pause·방향키(2.377), 스커미시·LAN 전투의 다리 키·C·Tab·U·한글 입력 상태(2.388), 게임 중 키·마우스 대조와 채팅·미니맵·F12 등 여섯 결함 수정·길게 누르기(2.389) |
| 배포 ZIP, 자동화 입력(시계 기록이 있는 것은 고정 시각) | 한국어 메인 메뉴와 3개 미션 각 600프레임 무오류(2.294), 영어 스커미시·1-1 진입(2.320), 새 맵·Add Island·다리 배치·1-1 진입·전체화면 메뉴 커서(2.326), Connect!→메타맵(2.350), 생산 비용 경계(2.365). 실제 시계로는 튜토리얼 1~6과 여섯 언어 안내(2.437), 화면 흐름과 설정·저장·Reset All(2.438), 한일 일반 굵기 창/전체화면(2.357)과 해상도 19종·옵션/화면 10조합(2.363), 두 참가자 전투 시작과 로그인 안내(2.384), 다섯 언어의 하위 메뉴·게임 중 옵션·워크샾 메뉴(2.387), 새 사용자 폴더에서 영어/한국어 1-1 아군 AI 2,400프레임과 3개 미션 1,800프레임(2.472, 종료 0)을 봤다. 5개 언어는 2.316 문서가 "배포본의 실제 창"이라고 적지만 화면별 기록은 개발 빌드 것만 있다. 2.281(DN-TUT-4c)은 ZIP을 풀지 않고 파일 목록만 봤다 |
| 배포 ZIP, 사람 입력 | 사용자 시험뿐이다. 결함 제보: 편집 덱 다리·전체화면 커서(2.326에서 처리), 옵션 메뉴 번역·다리 단축키([0.14](#user-reports-20261220)) |
| 개발 빌드, 일반 실행(실제 시계)·자동화 입력 | 타이틀(2.295), 1-1 진입 750~900프레임(2.317·2.322), 해상도/FSR 전환과 재실행(2.321), 영어 스커미시 장시간(2.320), 1-1 단축키 입력(2.354), 두 그래픽 API의 `thewarbegins` 900프레임(2.368), 두 참가자 LAN 전투 시작(2.380, 확인 접속 포트를 바꾼 임시 빌드), 자동 데모 15분(2.391), LAN 전투 방·종료 판정·대기실·재접속·신전 상승과 cpppj·elecpj 교차(2.392~2.404, `--ui-follow`·`--ui-script`) |
| 개발 빌드, 자동화 입력·고정 시각(시계를 적지 않은 단위도 여기에 둔다) | 그 밖의 실제 창 확인 전부(메뉴·단축키·한국어·6개 언어·튜토리얼 48조합·Edit·Test Battle·엔딩·취소 복귀·멀티플레이). 단축키 확인(2.094~2.184)은 영어 화면이다 |
| 창 없는 세션·단위 시험만 | 길게 누르기의 UI 대상(1.895~1.898, 도움말 없는 버튼은 2.528에서 실제 창으로 확인), 전체화면 가장자리 스크롤(1.778), AI 에너지 검사(2.293), 알려진 버그 10건(2.324, 코드 대조), 난이도의 AI 적용, 대피·낙하(2.303~2.304), 장시간 미션 실행(2.312) |

- **원본과의 동일성.** 메인 메뉴 12장면의 논리 화면은 cpppj와 바이트까지 같다(0.381~0.388). 34경로의 90프레임 상태·화면(2.468), AI만 움직이는 미션 경로의 4,000프레임([2.471](docs/dotnet-canon-2471-20261225.md)), 사람 입력 진행([2.472](docs/dotnet-canon-2472-20261225.md)), 개선 AI끼리의 1-1~1-5([2.473](docs/dotnet-canon-2473-20261225.md))도 같다. 데모 셋은 시계가 25/75ms 어긋나 바이트로 비교하지 못했고 소리(L5)는 비교하지 않았다. 2.470~2.473은 AI 자금 관문을 끈 빌드의 비교였고, 관문을 켠 채 미션 경로 31개와 1-1~1-5를 다시 견주어 역시 같음을 확인했다([2.476](docs/dotnet-canon-2476-20261226.md)).

<a id="now"></a><a id="09-바로-다음-작업"></a><a id="r4-board"></a>

### 0.1 재개 순서와 남은 작업

<a id="dotnet-pause-1274-20261129"></a><a id="resume-1394-1395"></a>

<a id="autonomous-order"></a>**재개 순서(2026-12-30, 제품 2.510 기준).** 새 사용자 목표와 마지막 단위의 남은 일을 먼저 확인한다. 창 실행은 AGENTS.md의 확인·예외 호스트 규칙을 따른다.

**[DN-KYIS 21차 새 캠페인](#keep-your-island)은 2026-12-30의 추가 조정(DN-KYIS-15)까지 2.514에서 끝났다.** 그다음은 사용자의 플레이다. 개선 AI 사제 안전(2.503)도 끝났다. 아래 메인 메뉴 추가 요구도 2.510에서 끝났다. 2026-12-31에 등록한 [22차 `nsmap`](#nsmap)도 구현이 끝났다. 다음은 번호 목록에서 사용자가 고르거나 허락한 항목을 한다.

<a id="nsmap"></a>**22차 커스텀 맵 새 포맷 `nsmap`(2026-12-31 AGENTS 변경과 사용자 결정) — 배포본까지 완료.** [공통 계약](docs/nsmap-contract-20261231.md)과 [cpppj 항목](LEFT_JOBS.md#nsmap)을 따른다. 지도와 여섯 언어의 시나리오를 `이름.nsmap` 하나에 담고, 모든 메시지와 번역을 편집하는 화면을 더한다. **cpppj 구현이 [1602](docs/cpp-canon-1602-20261231.md)·[1603](docs/cpp-canon-1603-20261231.md)에서 끝났고 dotnetpj는 [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md)에서 옮겼다.** 옮기기 전에 1603의 "다른 판본이 알아야 할 것"을 읽는다. 시험은 [공통 표본](shared/nsmap/README.md)을 쓴다. 새 C# 파일은 [PORT_MAP 행](#port-map-registration)을 등록한다.

- [x] **DN-NSMAP-1 읽기·쓰기·문구 바꾸기와 기존 맵 변환.** [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md) 완료. 완료 기준: 공통 표본과 원본 433개의 결과가 cpppj와 같다. 선행: CM-NSMAP-1, CP-NSMAP-2.
- [x] **DN-NSMAP-2 목록·열기·저장·Test Battle과 사용자 제작 캠페인.** [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md) 완료. 대상은 `EditorCatalogWorkspace.cs`·`EditorScenarioFiles.cs`·`ClientHostGame`의 편집 경로와 미션 읽기다. 완료 기준: 계약 4절의 동작이 cpppj와 같고, 공식 캠페인·스커미시·Twisted Tide·LAN이 전과 같다. 선행: DN-NSMAP-1, CP-NSMAP-4.
- [x] **DN-NSMAP-3 메시지·번역 편집 화면.** [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md) 완료. 기준은 [1603](docs/cpp-canon-1603-20261231.md)·[1604](docs/cpp-canon-1604-20261231.md)다. 구역이 모자란 맵은 [1605](docs/cpp-canon-1605-20261231.md)처럼 거부한다. 언어 선택, 메시지 목록, 문구 편집, 메시지·버튼 추가와 삭제. 완료 기준: 여섯 언어에서 화면과 저장 결과가 cpppj와 같다. 선행: DN-NSMAP-2, CP-NSMAP-6.
- [x] **DN-NSMAP-4 개발 빌드의 실제 창과 교차 확인.** [2.517~2.519](docs/dotnet-nsmap-2519-20261231.md) 완료. 완료 기준: 계약 7절의 5·6번을 실제 시계로 확인하고, cpppj와 elecpj가 저장한 맵을 열어 다시 저장해도 내용이 같다. 선행: DN-NSMAP-3.
- [x] **DN-NSMAP-5 배포본과 문서.** [배포 기록](docs/nsmap-release-20261231.md) 완료. 완료 기준: 압축을 푼 Windows 배포본에서 한국어로 cpppj와 나란히 확인하고, WSL의 Linux x64 배포본에서 만들기·저장·Test Battle을 확인한다. 소스 배포판도 빌드된다. 전체 회귀는 시작 시점을 사용자에게 묻는다. 선행: DN-NSMAP-4, CP-NSMAP-6, EL-NSMAP-4.

<a id="editor-map-list"></a>**커스텀 맵 목록 창 개편(2027-01-01 사용자 요청) — 완료.** [공통 계약](docs/editor-map-list-contract-20270101.md)과 [cpppj 항목](LEFT_JOBS.md#editor-map-list)을 따른다. Edit의 맵 목록을 한 줄에 하나로 바꾸고, 화살표 페이지 버튼과 검색을 넣는다. 연결할 곳은 `HostEditorSelection`·`HostHtmlFactory`이고, 창은 `HostSaveFortDialog`의 부품으로 만든다. `TellMapMenus`는 멀티플레이 저장 요새 목록이 계속 쓰므로 고치지 않는다.

- [x] **DN-MAPLIST-1 거르기·페이지 계산과 전용 창.** [2.522](docs/dotnet-map-list-2522-20270101.md) 완료. 완료 기준: 공통 표본의 결과가 cpppj와 같고 계약 6절의 1~7번을 지킨다. 640×480에서 지금 버튼이 화면 밖으로 나가는지도 먼저 확인한다. 선행: CP-MAPLIST-2.
- [x] **DN-MAPLIST-2 MCP와 실제 창 확인.** [2.522](docs/dotnet-map-list-2522-20270101.md) 완료. 관련 시험만 돌렸고 전체 회귀는 하지 않았다. 완료 기준: 계약 6절의 8번. 실제 시계로 cpppj와 나란히 비교하고 두 그래픽 모드와 WSL의 Linux에서 본다. 전체 회귀와 배포본은 시점을 사용자에게 묻는다. 선행: DN-MAPLIST-1, CP-MAPLIST-3.

<a id="main-menu-additions"></a>**메인 메뉴 추가 요구(2026-12-30 사용자 요청) — 완료(2.510).** [공통 계약](docs/main-menu-additions-contract-20261230.md)과 [cpppj 항목](LEFT_JOBS.md#main-menu-additions)을 따른다. `homepage.js`는 webpj·elecpj 전용이라 dotnetpj에는 할 일이 없다. 옮기기 전에 [1593 기록](docs/cpp-canon-1593-20261230.md)의 "다른 판본이 알아야 할 것"을 본다.

- [x] **DN-TIP-1 업데이트·기술 지원 팁 삭제.** 2.510 완료([기록](docs/dotnet-canon-2510-20261230.md)). `RetiredSiteText.cs`에서 `tip0`을 지우고 뒤 번호를 하나씩 당긴다. 같은 문구가 있는 `StartupTips.cs`와 시험도 맞춘다. 마지막 팁은 옛 번호 39에도 남긴다. 완료 기준: 여섯 언어에서 서로 다른 팁이 39개이고 새 설정의 첫 팁이 F2 다리 연결 팁이다. 결과가 cpppj와 같고, 도움말·기술 지원 화면의 GitHub 주소는 남는다. 선행: CP-TIP-1.
- [x] **DN-KNOW-1 미션 없이 여는 지식 창.** 2.510 완료([기록](docs/dotnet-canon-2510-20261230.md)). `HostHtmlMenus.OpenKnowledge`와 `DispatchNativeKnowledgeCommand`에 세션 없이 여는 경로를 더하고 모든 유닛을 활성으로 표시한다. 완료 기준: 미션에 들어간 적이 없는 상태와 미션에서 돌아온 상태에서 열리고, 미션 안 F6의 결과는 변경 전과 같다. 선행: CP-KNOW-1.
- [x] **DN-KNOW-2 도움말 메뉴 연결과 화면 확인.** 2.510 완료([기록](docs/dotnet-canon-2510-20261230.md)). 입력은 MCP로 넣었다. `HostPopupMenu.OpenHelp`의 "일반 도움말" 바로 아래에 "지식"을 넣는다. 완료 기준: 배포 ZIP의 일반 실행을 cpppj와 나란히 비교해 메뉴와 창이 같다. 바깥 클릭과 ESC로 닫히고 뒤의 메인 메뉴 버튼은 눌리지 않는다. 카드에서 유닛 도움말로 갔다가 돌아온다. 선행: DN-KNOW-1, CP-KNOW-2.

<a id="mcp-dialog-play"></a>**MCP 메시지 창 도구와 AI 플레이용 조회.** [공통 계약](docs/mcp-dialog-play-contract-20261229.md)과 [cpppj 항목](LEFT_JOBS.md#mcp-dialog-play)을 따른다. 이름과 응답 형식은 cpppj와 같게 한다.

- [x] **DN-MCP-05 메시지 창 조회 `netstorm_dialog`.** 2.502 완료([기록](docs/dotnet-canon-2502-20261229.md)). 완료 기준: 창 유무, 그 창이 게임을 멈췄는지, 제목·본문, 누를 수 있는 버튼이 화면과 같다. 1-5의 브리핑과 편지 창을 포함한다.
- [x] **DN-MCP-06 버튼 누르기 `netstorm_dialog_click`.** 2.502 완료([기록](docs/dotnet-canon-2502-20261229.md)). 완료 기준: 한국어·영어에서 버튼을 눌러 창이 닫히고 게임이 이어진다. 잘못된 요청은 아무것도 누르지 않는다. `tools/dn_ally_ai_run.py`의 창 처리를 이 도구로 바꾼다.
- [x] **DN-MCP-07 플레이용 상태 조회 `netstorm_view`.** 2.502 완료([기록](docs/dotnet-canon-2502-20261229.md)). 완료 기준: 1-1 조작 단계를 원시 바이트 해석과 미리 적은 좌표 없이 마친다(`tools/mcp_first_mission_play.py dn`). 새 ZIP은 DN-AISAFE-1과 함께 만든다.

<a id="ai-priest-safety"></a>**개선 AI의 사제 안전.** [공통 계약](docs/ai-priest-safety-contract-20261229.md)과 [cpppj 항목](LEFT_JOBS.md#ai-priest-safety)을 따른다.

- [x] **DN-AISAFE-1 cpppj 변경 이식.** 2.503 완료([기록](docs/dotnet-canon-2503-20261229.md)). 대상은 `AiImprovedStrategy.cs`·`AiImprovedDirector.cs`·`HostSession.AiImproved.cs`·`HostSession.AiPriests.cs`와 시험이다. 완료 기준: cpppj와 수치·판단 순서가 같고 계약의 단위 시험이 통과하며, 보통 난이도와 데모의 결과가 변경 전과 같다. 선행: CP-AISAFE-1~3.


1. **DN-EXP 플레이 경험 재대조(재대조 항목 중 최우선).** [0.17](#dn-experience)의 진행 순서를 따른다. F-01·I-01·S-01~S-05·F-09는 2.482에서 끝났다. I-02~I-06·I-09~I-12는 2.483, F-02·I-07·I-08은 2.484에서 끝났다. S-06~S-08·F-03~F-06·H-03~H-06·H-14·I-14는 2.485에서 끝났다. [대조] 항목 대부분은 2.486에서 끝났다. 남은 것은 사람이 봐야 하는 T-01·T-07(대피)·S-11·H-15다. 재대조에서 이 PC로 할 구현은 마쳤다.
2. **DN-FSR31 FSR 3.1.** 연결과 옵션은 [2.491](docs/dotnet-fsr31-2491-20261228.md), 배포 ZIP 확인은 [2.492](docs/dotnet-linux-server-2492-20261228.md)에서 끝났다. 남은 것은 [사용자] 별도 그래픽 카드와 실제 4K 화면이다([3.5](#dotnet-dlss)).
3. **DN-V1 정기 전체 회귀.** 2.479에서 끝났다. 다음 차례는 2.483 뒤이고 그때 시작 시점을 사용자에게 확인한다. [단일 기준·명령](#regression-next)
4. **DN-DLSS DLSS 4.5.** Windows x64는 [2.527](docs/dotnet-dlss-2527-20270102.md)에서 끝났다. 남은 것은 다른 GPU에서의 확인이고, Linux는 사용자 지시(2027-01-02)로 미뤘다([3.5](#dotnet-dlss)).
5. **R10 Linux x64(2026-12-27 사용자 지시로 작업 대상).** 실행과 배포본은 2.489, LAN 서버는 2.492에서 끝났다. 인트로 영상과 모드는 2.506에서 끝나 이 PC에서 자동으로 할 일은 없다. Mac(R10-05)은 장비가 생길 때 한다. 사용자 플레이·자연 완주는 연기를 유지한다.

끝난 재개 항목은 다시 수행하지 않는다. 일본어 글꼴/로딩/지원 문구·대응표는 2.475, AI 자금은 2.474·2.476, 새 ZIP은 2.477, `moddev` 배포는 2.478에서 마감했다. [동기화 요약](#cpp-end-1580)

<a id="dn-sub"></a>

- [x] **DN-SUB 인트로 번역 자막(2026-12-28 사용자 요청).** [2.494](docs/dotnet-intro-subtitles-2494-20261229.md)에서 끝냈다. 배포 ZIP 확인도 2.496에서 끝냈다. 번역 문장 검수와 스피커 청취는 사용자 확인이다([DN-V5](#verify-bundles)).
  - [x] **DN-SUB-01 공통 자막 연결.** [EL-SUB-01](LEFT_JOBS.webpj.md#el-sub)에서 영어 음성을 받아쓰고 대사별 시작·종료 프레임과 한국어·일본어·프랑스어·스페인어 번역을 담은 파일을 만든다. 같은 파일을 dotnetpj 빌드와 배포판에 포함한다. [D14](LEFT_JOBS.md#d14-intro-language)에 따라 네 언어에서 `englishintro2x.smk`를 대신 재생할 때만 선택한 언어의 자막을 표시한다. 영어·독일어와 사용자가 넣은 해당 언어 영상은 자막 없이 재생한다.
  - [x] **DN-SUB-02 표시와 동기화.** [HostMovieControls.cs](dotnetpj/src/Netstorm.Game/HostMovieControls.cs)의 실제 표시 프레임(`BufferFrame`)에 맞춰 자막을 띄우고 지운다. 640×320 영상 바로 아래 검은 여백에 가운데 정렬로 최대 두 줄을 그린다. 자막이 바뀔 때 이전 글자가 남지 않도록 여백도 다시 그린다.
  - [x] **DN-SUB-03 검증.** 여섯 언어의 첫 실행과 메뉴 Intro 재생을 확인한다. 640×480(하단 80픽셀)과 와이드 화면에서 글자 잘림·영상 겹침, 실제 음성과 자막의 시작·종료 시점, 건너뛰기·자연 종료 뒤 자막 제거와 재재생 시 동기화를 확인한다.

<a id="keep-your-island"></a>

- [ ] **DN-KYIS 21차 캠페인 "Twisted Tide"(2026-12-29 사용자 요청).** 규칙과 수치는 [공통 계약](docs/keep-your-island-sacred-contract-20261229.md), 공통 자료는 [CM-KYIS](LEFT_JOBS.md#keep-your-island)를 따른다. webpj·elecpj는 2026-12-29에 구현을 마쳤다. 만들기 전에 [연결 지점과 고친 문제](docs/webpj-keep-your-island-3055-20261229.md)와 [실제 창 확인](docs/elecpj-keep-your-island-3058-20261229.md)을 읽고, 그 결과와 자료를 맞춘다.
  - [x] **DN-KYIS-18 승패 창의 실적과 패배 연출(2027-01-01 사용자 요청).** [2.524](docs/keep-island-results-endless-dn2524-cp1612-20270101.md) 완료. 본보기와 잰 시간은 [E3093](docs/keep-island-results-endless-e3093-20270101.md)에 있다. 규칙은 [공통 계약 3.3절](docs/keep-your-island-sacred-contract-20261229.md#results-endless), 완료 기준은 [공통 등록](LEFT_JOBS.md#kyis-results-endless). 선행: CM-KYIS-18, WB-KYIS-17.
  - [x] **DN-KYIS-19 무한 모드 스테이지(2027-01-01 사용자 요청).** [2.524](docs/keep-island-results-endless-dn2524-cp1612-20270101.md) 완료. 난이도 체감은 사용자가 본다. 규칙과 완료 기준은 DN-KYIS-18과 같은 곳. 자료는 `assets/keep-your-island/endless.json`이며 `Netstorm.Game.csproj`가 담도록 한 줄을 더한다(대본은 이미 모두 담는다). `package-dotnetpj.ps1`의 확인 목록에도 더한다. 선행: CM-KYIS-19, WB-KYIS-18.
  - [x] **DN-KYIS-01 자료와 캠페인 창.** [2.495](docs/dotnet-keep-your-island-2495-20261229.md)에서 끝냈다. 여섯 언어 목록, 완료 값 저장, 설정 초기화를 확인했다.
  - [x] **DN-KYIS-02 시작 배치와 가려진 구역.** [2.495](docs/dotnet-keep-your-island-2495-20261229.md)에서 끝냈다. 시작 배치와 2000 SP, 카메라 제한을 확인했다. 배치·미니맵·사격 제한은 단위 시험과 코드로 확인했다.
  - [x] **DN-KYIS-03 웨이브 진행.** [2.495](docs/dotnet-keep-your-island-2495-20261229.md)에서 끝냈다. 승리·패배·다시 시작·다음 미션을 확인했다.
  - [x] **DN-KYIS-04 적.** [2.495](docs/dotnet-keep-your-island-2495-20261229.md)에서 끝냈다. 적 종류별 모양과 수입 25%, 실제 포격 처치를 확인했다.
  - [x] **DN-KYIS-05 사용 제한과 가격.** [2.495](docs/dotnet-keep-your-island-2495-20261229.md)에서 끝냈다. 아크 스파이어 800, 다시 시작해도 800이고 금지 유닛은 목록에 없다.
  - [x] **DN-KYIS-17 시작 화면의 위치가 다름(2026-12-31 발견).** [2.516](docs/keep-island-balance-dn2514-cp1601-20261230.md) 완료. 세 해상도에서 시작 카메라가 cpppj와 같다.
  - [x] **DN-KYIS-16 유닛 메뉴를 열면 웨이브 표시가 사라짐(2026-12-31 발견).** [2.515](docs/keep-island-balance-dn2514-cp1601-20261230.md) 완료. 게임 메뉴와 지식 창에서만 사라진다.
  - [x] **DN-KYIS-15 추가 조정 네 가지(2026-12-30 AGENTS `837956303`과 사용자 요청).** [2.514](docs/keep-island-balance-dn2514-cp1601-20261230.md) 완료. 난이도별 시작 자금, Arc Spire 업그레이드(이웃마다 낮은 레벨), 6번째 웨이브부터 난이도 심화, 업그레이드 비용을 넣은 회수 금액. 규칙은 [공통 계약 3.2절](docs/keep-your-island-sacred-contract-20261229.md#balance-3)이다. 다시 시작해도 처음 난이도가 남던 결함도 고쳤다. 실제 실행과 새 ZIP(`dist/`)으로 확인했고 전체 회귀는 하지 않았다. 남은 것은 사용자의 난이도 체감이다.
  - [x] **DN-KYIS-14 공중 적의 퍼진 등장(2026-12-30 사용자 요청).** [2.513](docs/keep-island-air-spread-e3078-dn2513-20261230.md) 완료.
  - [x] **DN-KYIS-13 붉은 다리의 이음새(2026-12-30 사용자 제보).** [2.512](docs/keep-island-bridge-e3077-dn2512-20261230.md) 완료.
  - [x] **DN-KYIS-12 업그레이드 정책 변경(2026-12-30 AGENTS 변경).** [2.511](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. 관련 시험 216건(Core 132, Client 84) 실패 0. 전체 회귀는 2.510이 최신이다.
  - [x] **DN-KYIS-11 플레이 의견 여섯 가지(2026-12-30 사용자 요청).** [2.509](docs/keep-island-fixes-e3070-dn2509-20261230.md) 완료. 난이도 체감은 사용자 확인이다([DN-V5](#verify-bundles)).
  - [x] **DN-KYIS-10 조각을 이은 모양의 경로(2026-12-29 사용자 요청).** [2.508](docs/keep-island-path-e3069-dn2508-20261229.md) 완료.
  - [x] **DN-KYIS-09 적 3배·웨이브별 HP 보너스·검붉은 최상위 다리·썬 워크샾 레벨 III·이름 "Twisted Tide"(2026-12-29 사용자 요청).** [2.507](docs/keep-island-tide-e3068-dn2507-20261229.md) 완료. 새 배포 ZIP에 넣었다.
  - [x] **DN-KYIS-08 유닛 업그레이드(2026-12-29 AGENTS 추가).** [2.505](docs/dotnet-canon-2505-20261229.md) 완료. 규칙은 [공통 계약 3.1절](docs/keep-your-island-sacred-contract-20261229.md). 선행: CM-KYIS-07, WB-KYIS-09.
    - [x] **08-01 규칙과 수치.** 유닛별 레벨, 가격, HP·공격력·사정거리·에너지 범위, 4초 동안 동작 정지. 완료 기준: webpj와 같은 값의 단위 시험이 통과하고, 같은 종류의 다른 유닛·적·다른 캠페인의 값이 그대로다.
    - [x] **08-02 메뉴와 표시.** 오른쪽 클릭과 길게 누르기로 고르고, 워크샾과 같은 어두워짐 효과를 쓴다. 완료 기준: 실제 창에서 3레벨까지 올리고, 돈이 모자라거나 진행 중이거나 3레벨이거나 Arc Spire면 고를 수 없다. 전후 그림이 같다. 새 배포 ZIP에 넣는다.
  - [x] **DN-KYIS-07 2026-12-29 사용자 조정 반영.** [2.504](docs/dotnet-canon-2504-20261229.md) 완료. 시작 자금 1000, 먼 간헐천, 경로 2배. 내용과 완료 기준은 [CM-KYIS-04·06](LEFT_JOBS.md#keep-your-island-tuning). DN-AISAFE-1 다음에 한다.
  - [x] **DN-KYIS-06 검증과 배포.** [2.496](docs/dotnet-keep-your-island-2495-20261229.md)에서 끝냈다. 여섯 스테이지를 개발 빌드와 배포 ZIP에서 끝까지 돌려 처치 수가 webpj와 같다. **이 자동 승리·패배 재현은 [사용자 검사 범위](#user-test-scope)를 벗어난 시험이었다.** 참고 기록으로만 두고 사용자 확인을 대신하지 않는다. 소스 배포판은 빌드까지 확인했고 도움말은 세 언어에 넣었다. 실제로 방어하며 하는 완주와 난이도 체감은 사용자 확인이다([DN-V5](#verify-bundles)).

<a id="user-decisions-20261226"></a>**2026-12-26 사용자 결정.** 네 판본 공통 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#user-decisions-20261226)에 있다. 사용자 원문: "1. elecpj LAN 서버가 다른 네트워크 참가자도 받음. 2. 18픽셀 차이 맞추는 건 보류. 3. 일본어 글꼴은 NotoSansJP 를 사용해야 함. 4. 일단 보류." DN에 걸리는 것은 다음과 같다.

- **일본어 글꼴:** NotoSansJP를 사용해야 한다. 적용했다([2.475](docs/dotnet-canon-2475-20261226.md)). 배포 ZIP도 확인했다([2.477](docs/dotnet-canon-2477-20261226.md)).
- **첫 실행 인트로 언어(D14):** 처음에는 일단 보류였고, 같은 날 "영어판과 독일어판은 기존 그대로, 그외 언어는 영어판으로"로 정해 2.480에서 적용했다([근거](docs/originals-free-build-20261227.md)). 영어판을 보는 네 언어의 번역 자막은 [2.494](docs/dotnet-intro-subtitles-2494-20261229.md)에서 붙였다.
- **elecpj LAN 서버의 원격 참가자:** elecpj 쪽 작업이다. DN의 현재 동작은 [0.16](#mp-server-ip)에 사실만 적었다.

<a id="user-decisions-20261224"></a>**2026-12-24 사용자 결정(유효한 것).**

- 14차 모딩과 17·18차 향상된 에셋을 착수한다(2.452~2.459에서 끝남).
- **D-ENH-1** 확대 방식은 유닛·건물·GIF가 AI(`realesrgan-x4plus`), 지형과 정보창 초상 셰이프가 MMPX다. **D-ENH-2** 기본값은 꺼짐이다. **D-ENH-3**은 묻지 않아 현행(타이틀 RGB 항상 사용)을 유지한다.
- **R7-03** fort가 없는 캠페인은 안내 창을 띄운다. **D-IME-1** 글자 입력칸이 없으면 한글 입력 상태여도 글자 단축키가 듣게 한다(둘 다 2.451 완료, cpppj와 의도적으로 다름).
- **D-EL-10(elecpj)** 단독 Node 서버는 배포 ZIP과 소스 배포판에 스크립트와 bat/sh 실행기로 넣고 사용자가 설치한 Node.js로 실행한다.
- AI도 스톰파워가 부족하면 생산하지 못하게 막는다. 네 판본 모두 적용한다([DN-AIPROD-1](#ai-production-funds)).
- 고르지 않아 보류로 남은 것: 16차(FSR 3.1은 2026-12-27에, DLSS 4.5는 2027-01-02에 작업 대상으로 바뀌어 2.527에서 구현), dotnetpj 조각 회전 버튼(DN-LPRC-4), `TEST02.fort` 교체.

<a id="on-hold"></a>**보류(지시 전에는 하지 않는다).**

- **D11 조각 회전의 길게 누르기 대체:** [DN-LPRC-4](#long-press-right-click).
- **D8 한국어 글자 선명도:** DN 전체화면의 정수 1배 배율과 cpppj 화면비 맞춤의 차이도 여기서 정한다([0.3](#korean-font-change), [2.389](docs/dotnet-canon-2389-20261223.md)).
- **D4 알려진 버그 12건:** 재현 조건과 올바른 동작을 사용자가 알려 줘야 한다([LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)).
- **개선 AI의 방어·초반 경제 후속:** cpppj [`CP-AIDEF-1`](LEFT_JOBS.md)이 보류라 [DN-AI20-03](#dn-ai20)도 기다린다.
- **제작자용 명령:** [DN-PMAP-5-02](#dn-pmap-5).
- **`assets/game-data/d/TEST02.fort`:** `originals/d`보다 낡았다(2,121바이트 대 5,282바이트, 개발용 시험 맵). 2026-12-24에 고르지 않아 그대로 둔다([2.327](docs/dotnet-canon-2327-20261220.md)).

<a id="user-needed"></a>**사용자 개입이 필요한 항목.**

- **답이 필요한 것(2026-12-29).** ① 다음 정기 전체 회귀(정기 기준은 2.533 뒤)를 시작할 시점([5절](#regression-next)). ② [보류 목록](#on-hold)의 항목을 시작할지. ③ Linux의 DLSS를 시작할 시점([3.5](#dotnet-dlss)).
- **사용자 환경에서 확인할 것.** 배포판 전체화면에서 커서가 보이지 않던 제보는 개발 PC에서 재현하지 못해 게임이 직접 그리도록 바꿨다. 제보한 환경의 확인이 필요하다([2.326](docs/dotnet-canon-2326-20261220.md)).
- **사람이 직접 봐야 하는 확인 → [DN-V5](#verify-bundles).** 자연 승리·완주와 최종 엔딩([DN-END-03](#final-campaign-ending)), 미션 조작([DN-ZIP-03](#user-reports-20261220)), 어려움 이상의 개선 AI와 싸우기([DN-AI20-02](#dn-ai20)), 튜토리얼 전체화면·후반([DN-TUT-4b](#tutorial-objective-port)), 스커미시와 LAN 전투의 승패([DN-GMENU-1b](#r6-flow)), 난이도 해금 화면, 전체화면 전환·재실행, 물리 키보드·마우스·터치 길게 누르기, 소리 청취([R4-4 남음 2b](#r4-detail)), 자동 데모 중 Esc 메뉴([2.391](docs/dotnet-canon-2391-20261223.md)), 탐색기 아이콘([0.4](#exe-icon)), 번역 문장 검수([DN-LANG-4](#dotnet-language-expansion)), 다른 DPI·모니터·4K, 향상된 에셋의 육안 판단.
- **다른 PC·OS → [DN-V6](#verify-bundles).**

<a id="verify-bundles"></a>**검증 묶음.** 한 번의 실행에서 함께 확인할 수 있는 남은 검증이다. 체크와 완료 기준은 원래 위치(링크)에 있다. 실행한 결과는 단위 문서에 항목 ID별로 적고 해당 체크를 갱신한다.

| 묶음 | 포함 항목 | 한 번에 할 절차 | 완료 기준 | 선행 조건 |
| --- | --- | --- | --- | --- |
| **DN-V1** 정기 전체 회귀 | 5절 [정기 단일 기준](#regression-next) | 5절 명령을 백그라운드로 1회 실행하고 세 결과 줄과 TRX `<Counters`를 확인한 뒤 5절 한 줄만 갱신 | 실패 0(음향 실장치 2건 미실행은 구분), `%USERPROFILE%\Saved Games\Netstorm` 전후 불변([DN-ISO-1](#dn-iso-1)) | 2.479 완료. 다음 차례에 사용자에게 시점 확인 |
| **DN-V5** 사람 확인 | [사용자 개입 목록](#user-needed)의 직접 플레이·완주·물리 입력·청취·문장 검수 | 배포 ZIP에서 확인하고 항목별 기록 | 사용자 확인 기록 | 사용자 플레이 재개 |
| **DN-V6** 다른 OS·장치 | DLSS 4.5(RTX 50 외의 GPU, [DN-DLSS-4](#dotnet-dlss))·R10·PC 두 대의 LAN·Windows 11/ARM·4K·다른 GPU·엔진 DLL·음향 실장치 | 같은 배포본·체크리스트로 장치별 확인 | 장치별 결과 | 해당 장치 |
| **DN-V7** 다음 배포 ZIP의 표준 절차 | 이번 몫은 2.477 완료 | 새 폴더에 풀고 격리 사용자 루트, 실제 시계·OS 키/마우스 입력으로 cpppj ZIP과 비교 | 해당 변경의 완료 기준 | 다음 배포 변경 |

DN-V2 상태·화면 재수집은 2.476, DN-V3 메뉴 경로는 2.465·2.472, DN-V4 로컬 두 참가자의 자율 몫은 2.467·2.472에서 끝났다. PC 두 대·사람 확인까지 완료한 것으로 세지 않는다. 세부 절차는 [2.478 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2478) 0.1절에 있다.

**재개 시 지킬 경계.** 현재 프레임/TYPE·권한/MissionPost·레벨·공간·피해·Runtime pin과 공유 Player/Core·Surface·Source·Registry는 실제 장치를 쓴다. 장치 결선 위치는 단일 미션 `ClientHostGame.BuildMissionSession`·`LoadOwnedNativeMissionWorld`, LAN 전투 `LoadOwnedNativeBattleWorld`(`ClientHostGame.NativeBattleWorld`)다. 미연결 후크를 무동작이나 임시 표로 통과시키지 않는다(사슬에 없는 가상 표는 조용히 지연값을 돌려주므로 2.337처럼 동작이 빠져도 오류가 나지 않는다). 다른 채팅의 CPP/WB 변경은 DN 커밋에 넣지 않고 보호 원본을 유지하며 push하지 않는다. 단위 스냅샷을 복사할 때는 독립 새 산출물로 이전 DLL 재사용을 막는다([1.642](docs/dotnet-canon-1642-20261204.md)). 보호 원본/CD 1,817파일의 기준은 `extracted/dotnet-1493-protected-baseline.json`이다.

<a id="user-test-scope"></a>**사용자 검사 범위(2026-11-22·2026-12-19 지시).** 포획/희생·특정 적 공격·시나리오 승리는 캠페인 1-1~1-5와 스커미시의 아군 AI(`--test-ally-ai`)로만 재현하고 나머지는 사용자 확인으로 둔다. 완주 시험은 하지 않고 진입을 막는 결함과 진입 뒤 600프레임 무오류만 확인한다(플레이는 사용자). `--test-ally-ai`·`--ui-script` 등 검사 옵션은 일반 실행·메뉴에 노출하지 않는다. **21차 캠페인도 범위 밖이다.** 승리·패배를 자동으로 재현하지 않고 진입·대기·생산·건설까지만 본다. 2.495~2.496에서 이를 어기고 여섯 스테이지를 끝까지 돌렸다(2026-12-29 지적). `dn_keep_island_run.py`는 사용자가 요청할 때만 쓴다.

<a id="dn-ai20"></a>**20차 개선 AI(2.447·2.448).** cpppj의 개선 AI(전략 판본 `Improved20`)를 옮겼다. 기존 AI는 그대로이고 어려움/아주 어려움의 적 AI와 `--test-ally-ai`의 로컬·동맹 AI만 개선 전략을 쓴다(데모·편집·LAN/메타는 기존). 코드는 `AiImprovedStrategy.cs`·`AiImprovedDirector.cs`·`HostSession.AiImproved.cs`다. [2.447](docs/dotnet-canon-2447-20261224.md) · [2.448](docs/dotnet-canon-2448-20261224.md) · [CPP 1571](docs/exe/cpp-ai-improved-1571-20261224.md)

- [x] **DN-AI20-01·05 이식과 CPP1572 후속(2.447·2.448).**
- [x] **사제 안전 개선(2026-12-29 등록)** 2.503 → [DN-AISAFE-1](#ai-priest-safety).
- [ ] **DN-AI20-02 [사용자] 어려움·아주 어려움 직접 플레이.** 완료 기준: 일반 실행이나 배포 ZIP에서 개선 AI를 적으로 두고 싸워 본 기록. 자동으로 볼 수 있는 것은 [2.473](docs/dotnet-canon-2473-20261225.md)에서 끝냈다.
- [ ] **DN-AI20-03 [보류] cpppj 후속 조정 반영.** 선행인 cpppj `CP-AIDEF-1`(방어·초반 경제)을 사용자가 2026-12-24에 "나중에 결정"으로 답해 보류했다. 자율로 할 일은 없다. 완료 기준: cpppj 전략이 바뀌면 같은 diff를 `AiImprovedStrategy.cs`·`HostSession.AiImproved.cs`·`AiImprovedStrategyTests.cs`에 반영한다.
- [x] **DN-AI20-04 대응표 잔여.** 완료 기준: `RawCampaignSession.cpp`를 옮긴 `HostSession.AiBrains`·`AiDrops`·`AiDropEvaluation`·`ClientHostGame` 행을 현재 cpp와 대조해 base를 올린다. [DN-PMAP-6-02](#dn-pmap-6)와 같은 파일이라 함께 한다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 네 행의 변경이 모두 DN에 있어 base를 올렸다.

<a id="dn-mp-03"></a>**R11 로컬 멀티플레이.** [공통 근거](docs/dotnet-cpp-lan-followup-20261126.md). 새 ID 중도 참가는 추가하지 않는다(CP1380 사용자 결정). 서버는 동봉한 11.01 `R.exe`이며 LAN 서버 UDP 공유 정책([LEFT_JOBS.md 0.12](LEFT_JOBS.md#lan-udp-reuse))을 따른다. 한 PC 두 번째 프로세스는 `gameServerPort`를 6799·6800이 아닌 값으로 두고 빈 도전 링에는 `passedDiags=1`이 필요하다([사용법](docs/dotnet-server-usage.md)).

- [x] **DN-MP-03 로그인·입장 안내 구별.** -01 `… is present` 지속은 2.411에서 끝났다.
  - [x] **DN-MP-03-02 접속 형태별 안내.** 일반 시작과 저장 재접속은 [2.421](docs/dotnet-canon-2421-20261224.md), 중앙섬이 있는 메타 전투는 [2.493](docs/elecpj-meta-two-pc-3043-20261228.md)에서 cpppj와 같은 순서임을 화면으로 확인했다. 중앙섬이 없으면 원문도 안내를 띄우지 않는다.
<a id="dn-cp1547-1"></a><a id="dn-mp-08-03"></a><a id="dn-cp1456-meta-name"></a><a id="dn-cp1448-territory"></a>

완료한 R11·H·cpppj 개별 대응 ID와 근거는 [2.478 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2478) 0.1절에 보존했다. 자기 서버 루프백·검색창(2.405~2.412), 현재 권한·compact·메타 정보(2.046~2.436), 인수/재접속·교차 접속(2.334~2.472)은 마감했다. 두 컴퓨터의 메타 전투는 Windows와 WSL로 확인했다([2.493](docs/elecpj-meta-two-pc-3043-20261228.md)).

**이식 묶음 요약.** 코드로 옮긴 범위이며 배포판 확인을 뜻하지 않는다([확인 범위](#verify-scope)).

| 범위 | 옮긴 것(검색 단서) |
| --- | --- |
| 0.639~1.251 | AI 하위 행동·월드·패킷/파일, 경로·화면·커서·카메라, 월드 그리기·미니맵·HUD·음향·State UI·영상 |
| 1.252~1.908 | Editor·Fort·World/Session·피해/빔/비행, 메타 수신/수송·LAN TCP/UDP·로그인 State7~18, 메뉴 왕복, 길게 누르기(`HostLongPressPump`) |
| 1.909~2.152 | R4 현행 대조, AI live 틱(`HostSession.Ai*.cs`)·Dais 장치, 상단 메뉴·단축키, 승패, 요새 적재 |
| 2.153~2.296 | 튜토리얼 목표, 월드 객체 메뉴, 갈무리11 출력과 한국어 본문, 생산 덱 최소 2열, 제단·룬·사제·크랩, Gun 서버 관문, 최종 엔딩, 미션 요청 배송(`HostSession.MissionRequests.cs`), Reset All, Test Battle |
| 2.297~2.353 | 사람 플레이 경로 복구, 장시간 실행 결함, 6개 언어, 출력 프레임, 스커미시, FSR·AA, 시나리오 편집, 치명 로그, 서버 객체 누락 수정(2.335), 로컬 서버 접속 → 전투 → 인수 |
| 2.354~2.404 | 사용자 제보 수정, 난이도(`DifficultyRules`), DirectX 12·Vulkan 출력(`Dx12ScreenPresenter`·`VulkanScreenPresenter`), 생산 비용, 17차 도구(`nsupscale`), 자동 데모, 11.01 LAN 대기실(`LanBattleLobby`), 재접속, 신전 상승(`RawVortexAscend`), NetstormHQ 삭제(`RetiredSiteText`) |
| 2.405~2.446 | cpppj 1547~1566 반영, 주민 생성·벌룬 낙하·냉각 김, 전투·개인 Fort 조립의 장치 누락 수정, 로컬 MCP(`--mcp`), 메타 서버 직접 접속, 희생 보상, 여섯 언어 화면 마감 |
| 2.447~2.473 | 20차 개선 AI, AI 자금 관문, 입력기(`WindowsInputMethod`), 향상된 에셋, 모딩(QuickJS), 창 생성 전 실패 안내, 편집·LAN·메타 화면 대조, 34경로·4,000프레임·사람 입력 비교, 전투 자원 프레임, 난이도별 간헐천 |

<a id="first-run"></a>

### 0.2 최초 실행 상태 — 완료(2.050)

Welcome→Welcome2→Tips 분기와 저장, `Saves/options.cfg` 쓰기, Struggle For Freedom의 최초 잠금/체크, 최초 Options 기본값을 빈 사용자 루트의 실제 Game에서 확인했다(1.041·2.050). 시작 잠금은 `Done*` 하나뿐이고 DN만의 추가 잠금은 없다(2.286). 실제 승리 뒤 `Done*` 저장은 2.284의 성공 대본으로 확인했고 자연 승리는 사용자 확인이다. [원본 관찰](docs/exe/original-first-run-20261116.md) · [cpppj 1314](docs/exe/cpp-first-run-1314-20261116.md) · [2.050](docs/dotnet-canon-2050-20261213.md)

<a id="korean-font-change"></a>

### 0.3 한국어 글꼴 — 완료, 선명도(D8)는 보류

갈무리11 판독기(`EmbeddedBitmapFont`·`KoreanFontFamily`, 1.794), 8비트 출력(`FontStore.SetExtendedFace`·`BitmapFont`, 2.154), 외부 `fonts/` 배포(0.807), 한국어 임무 본문(2.189~2.190), 일반 굵기(2.357), Tutorial3의 줄 배치(2.465), 배포 ZIP의 메뉴(2.387)와 개발 빌드의 나머지 화면(2.446)을 마쳤다. 원본 1252 글자는 `.chfnt`, 확장 글자만 갈무리11로 그린다. 로딩 화면의 한국어도 갈무리11이다([2.475](docs/dotnet-canon-2475-20261226.md)). [공통 기준](LEFT_JOBS.md#korean-font-change) · [글자 격자 근거](docs/webpj-korean-glyph-grid-20261123.md)

<a id="exe-icon"></a>

### 0.4 실행 파일 아이콘 — 완료, 탐색기 사람 확인 남음

공통 [assets/Netstorm.ico](assets/Netstorm.ico)를 EXE·ZIP에 적용하고 원본 32×32·16×16과 바이트 일치를 두 번 확인했다(0.807·2.327). 창·작업 표시줄 아이콘은 `WindowsWindowIcon.cs`(2.050)다. [공통 기준](LEFT_JOBS.md#exe-icon)

<a id="dotnet-stage-board"></a><a id="stage-criteria"></a>

<a id="tutorial-objective-port"></a>

### 0.5 튜토리얼 다음 단계 조건 안내 — 전체화면·후반 확인 남음

DN-TUT-1~3 문구·표시·수명(1.791·2.153~2.193), DN-TUT-4a 튜토리얼 6편×2언어×4해상도(2.332), DN-TUT-4c 배포 자산(2.281), DN-TUT-4-01 배포 ZIP의 메뉴 진입과 F4·F8·여섯 언어([2.437](docs/dotnet-canon-2437-20261224.md))는 완료다. 코드는 `TutorialObjectiveCatalog`·`TutorialObjectiveGates`·`TutorialObjectiveGump`다. [적용 계약](docs/tutorial-objectives-porting-20261127.md)

- [ ] **DN-TUT-4 검증·배포.** 4b가 닫히면 체크한다.
  - [ ] **DN-TUT-4b 전체화면·후반 완주(사용자, [DN-V5](#verify-bundles)).** 완료 기준: 실제 전체화면에서 같은 표시를 확인하고, 튜토리얼 후반 포획/희생·특정 적 공격·승리와 승리 뒤 다음 미션 전환의 사용자 확인 기록을 남긴다.

<a id="edit-first-load"></a>

### 0.6 사용자 추가 요구 — 최초 Edit 목록 로딩창(완료)

DN-EDLOAD-1 로딩창 본체(1.651~1.653)와 DN-EDLOAD-2 첫 Edit 이관 중 표시(1.792~1.796, 빈 사용자 홈에서 433파일 이관·재실행 무표시)를 마쳤다. [CP1440 계약](docs/exe/cpp-edit-loading-1440-20261202.md) · [1.796](docs/dotnet-canon-1796-20261205.md)

<a id="arc-spire-zero-footprint"></a>

### 0.7 공통 결함 수정 — 아크 스파이어 빔의 0×0 Dude 중심(완료)

DN-ARC0-1 이웃 발자국 하한 0(1.565)·DN-ARC0-2 대응표와 빔 중심(1.576)·DN-ARC0-3 실제 세션 회귀(2.223, Vicious 세 조합 각 150초)를 마쳤다. 실제 화면은 사용자 확인 범위다. [근거](docs/arc-spire-zero-footprint-20261202.md) · [2.223](docs/dotnet-canon-2223-20261217.md)

<a id="long-press-right-click"></a>

### 0.8 길게 눌러 오른쪽 클릭 — 조각 회전만 보류

DN-LPRC-1 설정·Options(1.898), DN-LPRC-2 입력 변환·UI 대상(1.895~1.897), DN-LPRC-3 월드·편집·메타 대상(2.166·2.167·[2.467](docs/dotnet-canon-2467-20261225.md))은 완료다. 도움말 없는 버튼은 누름을 보류하지 않는다([2.528](docs/dotnet-button-press-2528-20270102.md)). 판정기는 `LongPressRightClick.cs`, 펌프는 `HostLongPressPump`(`ClientHostGame.LongPress.cs`)다. 터치 실물은 사용자 확인이다. [공통 계약](docs/long-press-right-click-20261206.md)

- [ ] **DN-LPRC-4 조각 회전 대체(D11 보류 — 사용자 결정 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)과 같다.

<a id="user-reports-20261210"></a>

### 0.9 사용자 제보 — 전체 보내기·AI 에너지·MOD SP 사본(완료)

DN-SENDALL-1(2.292·2.351), DN-AIPOW-1a·1b·2(1.962~1.966·2.293, 수송 유닛의 본섬 배치 검사는 원본에 없는 승인된 차이), DN-MODSP-1([2.455](docs/dotnet-canon-2455-20261225.md), 공개 `stormPower`만 유한 값 제한·절삭). [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)

<a id="dn-deck-columns"></a>

### 0.10 생산 덱 최소 2열 — 완료

실제 표시 유닛 항목이 24개를 넘으면 최소 2열로 한다(원본과의 승인된 차이). DN-DECKCOL-1a~1c(2.196·2.199·2.333·[2.465](docs/dotnet-canon-2465-20261225.md)). 편집 화면의 2열 덱은 cpppj와 0픽셀 차이다. 24개를 넘는 미션 덱을 실제로 만들어 보지는 않았다. [공통 규칙](docs/production-deck-columns-20261212.md)

<a id="dn-deck-visual"></a>

### 0.11 미션 왼쪽 덱 도킹 — 완료

DN-DECK-VISUAL-1~3(`045e96249`·2.194·2.291), LAN 전투의 덱 영역도 cpppj와 0픽셀 차이다([2.466](docs/dotnet-canon-2466-20261225.md)).

<a id="final-campaign-ending"></a>

### 0.12 최종 미션 승리 후 엔딩(자연 완주 확인 남음)

**사용자 결정(2026-12-18):** 원본 10.78과 달라도 최종 승리 메시지 확인 → 전체 화면 엔딩 → 메인 메뉴로 간다. DN-END-01·02는 2.284에서 개발 빌드로 확인했다(동맹을 바꾼 성공 대본, 영어/한국어×세 화면비 6/6, 기대 화면 불일치 0픽셀, `Donefinalconfrontation` 저장·재실행). [공통 결정](docs/final-campaign-ending-1473-20261218.md) · [2.284](docs/dotnet-canon-2284-20261219.md)

- [ ] **DN-END-03 자연 완주·엔딩 확인(사용자, [DN-V5](#verify-bundles)).** 완료 기준: 실제 최종 승리 뒤 같은 순서로 엔딩과 메뉴 이동·완료 저장을 확인한다.

<a id="multiplayer-cancel-return"></a>

### 0.13 멀티플레이어 선택 화면 취소 시 메인 메뉴 복귀(개발 빌드 확인)

DN-MPCANCEL-01·02를 2.334에서 마쳤다(영어·한국어 3회 왕복 뒤 Campaign·Options 입력과 1-1 시작 확인). 2.313의 임시 안내 창은 없앴다. [공통 요구](LEFT_JOBS.md#multiplayer-cancel-return) · [2.334](docs/dotnet-canon-2334-20261220.md)

<a id="user-reports-20261220"></a>

### 0.14 사용자 제보 — 배포판 옵션 메뉴 번역·다리 단축키(고침)와 배포 ZIP 확인

2026-12-20 제보("dotnetpj 쪽은 더 자세히 봐야 해. …")의 두 결함과 같은 종류의 차이는 2.354에서 고쳤고, 배포 ZIP·실제 시계·실제 입력으로 cpppj와 나란히 확인했다. 원문과 조사는 [조사 문서](docs/dotnet-user-report-20261220.md)에 있다. 이런 결함은 개발 빌드·자동화 입력에서 드러나지 않으므로 [DN-V7](#verify-bundles) 절차를 계속 쓴다.

- 완료: DN-OPTTR-1 메뉴 번역(2.370·2.387), DN-BRKEY-1 다리·직전·T·Pause·C·Tab·U 키와 한글 입력 상태(2.377·2.388·[2.451](docs/dotnet-canon-2451-20261225.md)), DN-OBJPOS-1·DN-ESC-1·DN-POPUP-1(2.370·2.377)
<a id="dn-zip-01-de"></a>

- [ ] **DN-ZIP-03 미션 조작 [사용자, 2026-12-24 연기].** 2.501에서 건설·생산·채집·다리·회수는 배포 ZIP에 자동 입력으로 확인했다([근거](docs/dotnet-canon-2501-20261229.md)). 남은 것은 사람이 직접 하는 것이다. 1-1 일반 실행에서 사제 건설·연구·생산·다리·선택/이동·채집·회수를 한 번씩 수행하고 무반응·오류 로그가 없는지 기록한다. 이 확인까지 끝나야 상위 DN-ZIP을 닫는다.
- **완료:** DN-ZIP-01·02·04~06(메뉴/입력·튜토리얼·화면 흐름/설정), DN-ZIP-07(2.477: 난이도별 간헐천 4,000/3,000/2,000·AI 지갑·동봉 R.exe 해시·일본어 글꼴). [2.477](docs/dotnet-canon-2477-20261226.md)

`moddev`를 포함한 최신 배포 ZIP은 **2.478**이다. 2.477의 화면별 비교에는 일본어 일부가 수정 전 ZIP이었다는 제한이 있으므로 전체 최종 ZIP의 모든 화면을 재확인했다고 쓰지 않는다. [2.478](docs/dotnet-canon-2478-20261226.md)

<a id="next-user-requests-20261220"></a>

### 0.15 2026-12-20~22 추가 요청 — 난이도·일반 굵기·전체 재점검·그래픽 API·생산 비용·AI 자금(구현 완료)

- **1. 난이도(DN-DIFF-1·2, 2.356·2.371·2.473).** [공통 수치·해금 조건](LEFT_JOBS.md#difficulty-system-change) · [CPP1493 계약](docs/difficulty-contract-20261221.md). 기존 `difficulty` 1/2/3을 보존하고 아주 쉬움/아주 어려움은 4/5, 해금 키는 `difficultyVeryEasyUnlocked`·`difficultyVeryHardUnlocked`다. 메뉴로 시작한 미션의 간헐천이 난이도와 상관없이 3,000이던 것은 [2.473](docs/dotnet-canon-2473-20261225.md)에서 고쳤다.
- [x] **DN-DIFF-3 2026-12-27 추가 정책.** 2.487에서 끝났다. 아주 어려움 적 채취 +2, 쉬움/아주 쉬움의 플레이어·동맹 +1000/+2000, 아주 쉬움 동맹의 개선 AI를 메인 옵션 기준으로 적용했다. 튜토리얼 1~6의 플레이어 가산은 뺐다(튜토리얼 1이 보유 SP로 단계를 넘긴다). 2026-12-27 사용자 결정으로 2.488에서 튜토리얼 1~6의 동맹·적 AI 시작 자금도 뺐다([근거](docs/difficulty-tutorial-money-20261227.md)). 남은 것은 다음 배포 ZIP의 확인이다. [근거](docs/dotnet-difficulty-2487-20261227.md)
- [x] <a id="dn-aicad"></a>**DN-AICAD-1 모든 행동에 난이도 배율(2027-01-02 사용자 제보).** 2.529 완료([기록](docs/ai-cadence-1615-20270102.md)). 워크샾 간격은 보통 20~35초, 쉬움 45~60초다. 시작 섬이 지도 가장자리에 닿으면 게임이 꺼지던 결함도 고쳤다. 고치기 전에는 배율이 `AiDifficulty.ApplyAiDifficulty`의 세 값에만 걸리고 `RawAiDeployment`·`RawAiPriestActions`·`RawAiBridgePlanning`·`RawAiObjectNotice`의 고정 대기에는 걸리지 않는다. 다리 간격은 쉬움이 보통의 약 1.9배다. 인공지능끼리 주기를 나눠 쓰지는 않는다. [점검 기록](docs/ai-cadence-audit-20270102.md)·[공통 완료 기준](LEFT_JOBS.md#ai-cadence-20270102)
- [x] **DN-SKISLE-1 스커미시 시작 섬 후보 정리.** 2.529 완료. `SkirmishStartIslands.cs`에 신전이나 워크샾을 놓을 수 없는 섬이 있다. 공통 CM-SKISLE-1의 표를 그대로 쓴다.
- [x] **DN-DIFF-4 CPP1590 최종 대조·새 배포판.** 코드 대조는 2.489, 새 ZIP의 자금·채취·동맹 AI·튜토리얼 1~6 제외·숨김/저장/Reset All 확인은 [2.492](docs/dotnet-linux-server-2492-20261228.md)에서 끝났다. 근거: [최종 계약](docs/difficulty-contract-20261221.md)·[CPP1590](docs/testing/cpp-difficulty-1590-20261227.md).
- **2. 한국어·일본어 일반 굵기(DN-FONT-1, 2.357).** `!1101-regular-` 캐시·weight 400. 스톰파워 숫자만 2.481에서 원본 굵기로 되돌렸다. [공통 요구](LEFT_JOBS.md#font-weight-normal)
- **3. 소스·기능 전면 재점검(DN-AUDIT-1~3, 2.358~2.360·2.364).** 도구는 `dotnetpj/tools/audit_dn_inventory.py`·`classify_dn_*.py`다. [2.358](docs/dotnet-audit-2358-20261222.md) · [2.364](docs/dotnet-canon-2364-20261222.md)
- <a id="dotnet-graphics-api"></a>**4. 그래픽 API(DN-GFX-1~8, 2.361~2.369).** Options의 「그래픽 모드」(Vulkan/DirectX 12)를 `options.cfg`의 `graphicsApi`(기본 Vulkan)에 저장하고 바꾸면 다시 실행한다. 초기화에 실패하면 Vulkan → DirectX 12 → OpenGL 순서로 복구하고 안내한다. 확인하지 않은 것: ARM64·다른 GPU·`vulkan-1.dll`이 없는 PC·실행 중 장치 손실·다른 모니터/DPI([DN-V6](#verify-bundles)). [계획](docs/dotnet-graphics-plan-20261222.md) · [2.369](docs/dotnet-canon-2369-20261222.md)
- **5. 생산 비용(DN-COST-1, 2.355·2.365).** Sun disc Thrower 200 SP, Stone Tower 300 SP. 원천은 공통 `assets/game-data/d/sunArcher.type`·`sunBlocker.type`이다. [공통 계약](docs/unit-production-cost-contract-20261221.md)
- <a id="ai-production-funds"></a>**6. AI 생산 자금(DN-AIPROD-1, [2.450](docs/dotnet-canon-2450-20261225.md)).** 2026-12-24 사용자 지시에 따라 모든 AI(테스트 아군·동맹 포함)의 배치와 업그레이드를 지갑 안에서만 하게 했다. cpppj도 [1577](docs/exe/cpp-ai-funds-1577-20261226.md)에서 같은 정책을 넣었다. 두 구현의 세부는 [2.474](docs/dotnet-canon-2474-20261226.md)에서 맞췄다. [네 판본 공통 요구](LEFT_JOBS.md#ai-production-funds)

<a id="mp-server-ip"></a>

### 0.16 멀티플레이어 서버 IP 주소·포트 입력 — 완료(2.439)

LAN 선택 창의 `Connect to Multiplayer Server`(IPv4[:포트], 포트를 생략하면 `rootServerBasePort`, `options.cfg` `multiplayerServerAddress`)와 `Find Multiplayer Server`(UDP 검색)를 cpppj 1561과 같게 넣었다(DN-MPIP-1, [2.439](docs/dotnet-canon-2439-20261224.md)). 공통 등록은 [LEFT_JOBS.md 0.23](LEFT_JOBS.md#mp-server-ip)이다. 남은 것은 실제 인터넷 접속과 원격 전투(환경)다.

**다른 네트워크 상대를 받는 범위(2026-12-26 코드 확인, 실행하지 않음).** 메타 서버 직접 접속은 공인 IPv4로도 나가고, 그 접속으로 이어진 전투는 공인 주소의 상대를 받는다(`LocalTcpTransport.AllowRemotePeers`). **LAN 대기실은 받지 않는다.** 공인 주소를 넣으면 오류 문장을 보이고, 주최할 때 공인 주소의 상대는 거절한다(`LocalNetworkPolicy.IsLanAddress`). cpppj의 LAN 대기실도 같다. 따라서 elecpj가 다른 네트워크 참가자를 받게 되어도 DN은 LAN 대기실로는 그 서버에 들어가지 못한다. DN을 바꾸라는 지시는 없다.

<a id="dn-experience"></a>

### 0.17 플레이 경험 재대조(2026-12-27 사용자 요청) — 최우선

**배경.** 사용자가 배포판을 직접 플레이해 보니 cpppj와 다르게 느껴지는 부분이 아직 많았다. 예로 든 것은 스톰파워 숫자 글꼴, 이동형 유닛을 고르고 간헐천에 커서를 대도 채취 커서로 바뀌지 않는 것, 골렘에게 명령할 때 음성이 안 들리는 경우다. 34경로 화면·상태 비교가 모두 같았는데도 이런 차이가 남은 까닭은 비교가 고정 시각·자동 입력·화면과 상태에만 있었고, 소리·커서·실제 시계·계속 누르는 입력은 비교하지 않았기 때문이다.

**이번 조사(2026-12-27, 코드만 읽음).** cpppj와 dotnetpj의 입력·소리·프레임 순서를 대조했다. 드러난 유형은 대부분 **본체는 옮겼는데 제품에서 부르는 곳이나 장치 연결이 빠진 것**이다. 아래 근거 표시는 다음 뜻이다.

- **[확정]** 두 판본의 코드에서 차이를 직접 확인했다. 실제 화면·소리로 본 것은 아니다.
- **[의심]** 가능성이 있으나 코드만으로 정하지 못했다. 먼저 재현한다.
- **[대조]** 아직 비교하지 않은 영역이다.

**진행 순서.** F-01(게임 시계) → I-01(채취 커서) → S-01·S-03·S-04·S-05(소리) → I-02~I-06 → F-02 → 나머지 [확정] → [의심] → [대조]. 시계를 먼저 고치는 것은 움직임·효과의 체감 차이가 시계에서 올 수 있어서다. **완료 기준 공통:** 제품 호출자를 확인하고, 해당하는 경로(미션·LAN·편집·메타)를 모두 보며, 한국어·일반 실행(실제 시계)·실제 입력으로 cpppj와 나란히 비교한 결과를 단위 문서에 적는다.

- [ ] **DN-EXP-T 대조 방법과 전수 점검.** 완료 기준: 아래 항목이 모두 끝난다.
  - [ ] **DN-EXP-T-01 체감 비교 절차 [사용자].** 네 경로 × 배포 ZIP × 한국어 × 실제 시계 × 실제 입력으로 cpppj와 나란히 볼 동작 목록(선택·이동·채취·건설·생산·공격·회수·기도·희생·메뉴·카메라)을 표로 만들고 한 번 끝까지 채운다. 2.486에서 개발 빌드의 장면별 화면·소리 비교까지 했다. 2.501에서 배포 ZIP의 1-1 조작 여섯 단계를 자동 입력으로 봤다([근거](docs/dotnet-canon-2501-20261229.md)). 배포 ZIP에서 사람 입력으로 보는 것이 남았다.
  - [x] **DN-EXP-T-02 소리 재생 기록 비교.** 두 판본이 재생 요청마다 프레임·소리 이름·우선순위·음량·좌우·결과·재생 중 개수를 남기게 하고 같은 입력의 두 기록을 비교한다. 소리(L4b)는 지금까지 비교한 적이 없다. **2.482에서 끝났다.** 기록과 비교 도구를 만들어 Beginning과 아군 AI 6,000프레임에 썼다. 종류별 대조는 S-09에서 한다. [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-T-03 커서·선택 기록 비교.** 매 프레임의 커서 번호·선택 모드·강조 대상을 남겨 같은 입력에서 비교한다. **2.482에서 끝났다.** [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-T-04 실제 시계 프레임 기록.** 일반 실행 1,000프레임의 게임 시계 경과 분포를 남긴다. 고정 시각 검사는 이 문제를 가린다. **2.482에서 끝났다.** DN 13.45ms(표준편차 1.52), cpppj 14.08ms다. [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-T-05 호출자 없는 메서드 전수 점검.** 이름으로 세어 제품 참조가 없는 public/internal 메서드가 449개 나왔다(검사용·옛 규칙 코드 포함, 하나씩 보지는 않음). 연결 누락·검사 전용·삭제 대상으로 나눈다. **2.486에서 끝났다.** 455개를 나눴고 연결 누락만 고쳤다. 옛 규칙 약 140개는 지우지 않았다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-T-06 빈 장치·미연결 표시 전수 점검.** 제품 코드의 "미연결"·"미조립"·"R5/R6에서 잇는다" 주석, 예외만 던지는 훅, 빈 람다, 0·false 상수를 넘기는 훅을 찾아 도달 여부를 정한다. **2.486에서 끝났다.** 도달하는 장면을 찾지 못한 훅 여섯 곳은 근거에 적었다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [ ] **DN-EXP-T-07 "창 없는 시험만" 항목의 실제 확인.** [확인 범위 표](#verify-scope)의 마지막 행(길게 누르기 대상, 전체화면 가장자리 스크롤, 회수·기도·대피·낙하 등)을 제품에서 실제로 본다. 가장자리 스크롤은 2.483, 회수는 2.486, 기도와 주문 시전은 [2.497](docs/dotnet-canon-2497-20261229.md)에서 봤다. 대피가 남았다. **[사용자]** LAN 전투에서 주인 없는 사제가 생겨야 일어난다.
- [x] **DN-EXP-I 커서·선택·입력.** 완료 기준: 아래 항목이 모두 끝난다. 하위 16개가 2.482~2.486에서 끝났다.
  - [x] **DN-EXP-I-01 이동·채취 커서 [확정, 사용자 제보].** cpppj는 유닛을 고른 상태에서 매 프레임 커서 아래 대상을 판정한다(`UserInput.cpp` `UpdateCursor` → `UpdateMovementCursor`, 메타는 `ClientMetaPointerInput.cpp` `Poll`). DN은 `ClientHostGame.cs`의 `CursorAfterOverlay`가 커서 잠금 중이면 바로 끝나고, 메타용 `PollMetaPointer`는 시험에서만 부른다. 미션·LAN·편집·메타가 함께 걸린다. 완료 기준: 간헐천·적·막힌 곳·신전·제단에서 커서가 cpppj와 같고, 마우스를 멈춘 채 카메라나 대상이 움직여도 바뀐다. **2.482에서 끝났다.** 미션에서 커서·선택이 cpppj와 같다. LAN은 같은 본체를 쓰고, 메타·편집의 실제 확인은 T-01에서 한다. [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-I-02 Alt·가운데 버튼 화면 이동 [확정].** 본체 `RawCameraPan`은 있으나 `HostSession.Camera.cs`가 장치를 조립하지 않아 항상 거짓이고, 포인터 폴링도 Alt 코드(`0x120000`)가 아닌 `0xffff`를 넘긴다. 완료 기준: 네 경로에서 이동·Shift 축 고정·팝업 닫힘이 같다. **2.483에서 끝났다.** 미션에서 이동량과 Shift 축 고정이 cpppj와 같다. LAN·메타·편집의 실제 확인은 T-01에서 한다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-03 방향키 계속 누르기 [확정].** cpppj는 Windows 자동 반복마다 32픽셀씩 움직인다. DN의 `PumpKeyboard`는 처음 누를 때만 넣어 한 번만 움직인다. 완료 기준: 1초간 누른 이동량과 조각 회전 반복이 같고, 한 번만 실행할 키(F키·Pause)는 반복되지 않는다. **2.483에서 끝났다.** [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-04 가장자리 스크롤 조건 [확정].** 객체 메뉴 같은 팝업이 떠 있어도 스크롤되고, ESC 상단 메뉴 쪽으로 올리면 지도가 밀리며, 스크롤해도 팝업이 닫히지 않고, 비활성 전체화면에서도 움직인다(`ClientHostGame.EdgeScroll.cs`). 완료 기준: 네 조건이 cpppj `RawEdgeScroll.cpp`·`UberGumpCamera.cpp`와 같다. **2.483에서 끝났다.** 상단 메뉴와 객체 메뉴가 열린 채로도 실제 전체화면에서 확인했다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-05 가장자리 스크롤 속도 [의심].** 경과 시간으로 환산한 뒤 정수로 잘라 느릴 수 있다(계산상 75FPS에서 시작 2→1픽셀, 최대 35→33픽셀). 완료 기준: 시작·최대 초당 이동량을 재서 cpppj와 맞춘다. **2.483에서 끝났다.** 이동량은 프레임당 픽셀이며 원문 식 그대로다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-06 다른 창으로 전환한 뒤의 마우스 [확정, 체감은 실기].** 전체화면에서 `PumpMouse`가 창이 비활성이어도 커서를 게임 안으로 되돌린다. cpppj는 비활성이 되면 제한을 푼다. 완료 기준: 비활성 중 커서를 옮기지 않는다. **2.483에서 끝났다.** 모니터가 하나라 실제로 재현하지는 못했다. 여러 모니터 확인은 사용자 몫이다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-07 편집 모드의 좌클릭 선택·이동 [확정].** 편집이면 조각 취득만 처리해 객체 선택, Ctrl·Shift 클릭, 선택 유닛 이동이 빠진다(`ClientHostGame.UserPickup.cs`). 완료 기준: 선택 모드별 결과가 cpppj와 같다. **2.484에서 끝났다.** 편집기 20단계의 선택·이동·다리 품질이 cpppj와 같다. [근거](docs/dotnet-canon-2484-20261227.md)
  - [x] **DN-EXP-I-08 편집 모드의 선택·보기 키 [확정].** `N`·`P`·`R`·`H`·`F4`~`F6`을 편집에서 막는다(`ClientHostGame.MissionSelectionKeys.cs`). cpppj에는 그 조건이 없다. 완료 기준: 편집에서도 같은 키가 듣는다. **2.484에서 끝났다.** 편집에서도 같은 키가 듣는다. [근거](docs/dotnet-canon-2484-20261227.md)
  - [x] **DN-EXP-I-09 오른쪽·가운데 버튼의 보조 키 [확정, 영향 작음].** Ctrl·Shift·Alt 정보를 왼쪽 버튼에만 싣는다. 완료 기준: 편집의 Ctrl+오른쪽 클릭이 cpppj와 같다. **2.483에서 끝났다.** 편집의 Ctrl+오른쪽 클릭 확인은 I-07에서 한다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-10 Tab 한 번에 두 칸 [의심].** 최근 건설 위치 이동이 글자 Tab과 키 Tab을 모두 받는다. 건설 위치 세 곳 이상에서 실제 키로 확인한다. **2.483에서 끝났다.** 가상 키 Tab을 넣지 않는다. 건설 위치 세 곳 이동은 T-01에서 실제 키로 본다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-11 창을 활성화하는 첫 클릭 [의심].** cpppj는 그 클릭을 삼킨다. DN에는 표식이 없어 이동 명령이 나갈 수 있다. 완료 기준: 창으로 돌아오는 클릭이 게임 명령이 되지 않는다. **2.483에서 끝났다.** [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-12 짧은 클릭과 빠른 연타 [의심].** cpppj는 창 메시지마다 받고 DN은 프레임마다 상태 차이만 본다. 10ms 클릭 100회의 누락 수와 클릭 좌표를 비교한다. **2.483에서 끝났다.** 10ms 클릭 100회의 반응 수가 두 판본 모두 50이다. [근거](docs/dotnet-canon-2483-20261227.md)
  - [x] **DN-EXP-I-13 유닛별 명령 반응 [대조].** 사제·골렘·훨리기그·풍선류·발사기·생산 건물마다 선택·이동·채취·전달·회수·취소·거부를 한 번씩 수행해 커서·표시·음성·움직임 시작 시각을 비교한다. **2.486에서 끝났다.** 사제·골렘·생산 건물·발사기를 비교했다. 훨리기그·풍선류의 사람 조종은 DN-V1 플레이 때 본다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-I-14 수송 유닛·발사기의 오른쪽 클릭 메뉴 [의심].** cpppj는 `RawUserSelection`의 `CarrierMenu`·`ArcherMenu`를 쓰고 DN은 다른 경로다. 선택 상태와 사거리 표시까지 같은지 본다. **2.485에서 끝났다.** [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-I-15 조각 되돌리기·선택 해제·사제 클릭 판정 [대조].** `ReturnCursorPiece`·`ClearActiveSelection`·`HitWorldPriest`의 제품 호출 여부와 대체 경로를 정한다. **2.486에서 끝났다.** 다른 경로가 같은 일을 한다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-I-16 미니맵 끌기와 선택 유닛 이동 [대조].** 연결은 같지만 끌기 본체는 비교하지 않았다. **2.486에서 끝났다.** 프레임별 이동이 같다. [근거](docs/dotnet-canon-2486-20261227.md)
- [ ] **DN-EXP-S 소리·음성·음악.** 완료 기준: 아래 항목이 모두 끝난다.
  - [x] **DN-EXP-S-01 재생 중 소리 다시 세기 [확정].** cpppj는 매 프레임 재생 중인 소리를 다시 센다(`ClientMain.cpp`의 `CountPlaying`). DN의 `SoundPlayer.Recount`는 제품에서 부르지 않는다. 자연히 끝난 소리가 줄지 않아 8개에 닿으면 우선순위 0인 소리(선택음, 발사·충돌, 발소리, 건설, 경고)가 나지 않는다. 완료 기준: 짧은 소리를 8번 넘게 낸 뒤에도 선택음이 난다. **2.482에서 끝났다.** [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-S-02 골렘·사제 명령 음성 [원인 미확정, 사용자 제보].** 이동 음성은 우선순위 1이라 S-01에 막히지 않는다. 후보는 ① I-01과 같은 대상 판정 문제로 명령이 음성 없는 갈래로 가는 것, ② 제보한 소리가 실제로는 우선순위 0인 선택음인 것이다. 명령마다 판정 결과·`Acknowledge` 진입·재생 결과·음량을 기록해 정한다. 완료 기준: 원인을 적고, 같은 명령 30회의 음성 재생이 cpppj와 같다. **2.482에서 끝났다.** 사제 명령 30회의 음성이 두 판본 모두 30회 났다. 갈 수 없는 곳을 누르면 두 판본 모두 거절 커서만 나오고 음성이 없다. 옛 판본에서 안 나던 순간은 재현하지 않았고 S-01·I-01의 결과로 판단했다. [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-S-03 게임 중 소리 옵션 [확정].** 옵션의 소리·음악·음량·좌우 바꿈이 단추 소리에만 바로 적용되고 유닛음과 음악에는 적용되지 않는다(`BindPopup`이 `_buttonSound.ApplyOptions`만 넘김, `HostMissionAudio`의 `Interpret`는 제품 호출자 없음). 완료 기준: 미션 중 끄기/켜기·음량·좌우가 바로 바뀐다. **2.482에서 끝났다.** 좌우와 끄기/켜기가 바로 바뀐다. 음량 크기는 S-11에서 듣는다. DN은 끈 뒤 다시 켤 수 있게 했다(cpppj는 메뉴가 회색이 된다). [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-S-04 비행 유닛의 발사음 [확정].** `HostSession.FlyerWorld.cs`가 없는 키 `firingSound`를 읽는다. 실제 키는 `fireSound`다. 두 유닛(맨 오 워·훨리기그)의 자료에 값이 있는지 함께 확인한다. 완료 기준: 발사할 때 재생 요청이 cpppj와 같다. **2.482에서 끝났다.** [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-S-05 단추·HUD·대본 소리의 별도 재생기 [확정].** cpppj는 재생기가 하나인데 DN은 `HostButtonSound`를 따로 쓴다. 파일 이름의 감쇠(`이름-500.wav`)를 찾지 못해 조각 집는 소리(`getPiece`)가 나지 않고, 일부는 원음량으로 크게 나며, 게임 정지 때 음소거되지 않고, 오류가 한 번 나면 종료 때까지 꺼진다. 완료 기준: 제품 재생기가 하나이고 선택 파일·음량이 cpppj와 같다. **2.482에서 끝났다.** [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-S-06 메타 화면의 위치 소리 [확정, 체감 미확인].** 소리 위치 계산에 현재 카메라를 읽는 훅이 연결되지 않아 메타에서는 옛 카메라 기준이다. 창 크기나 HUD만 바뀐 경우도 함께 본다. 완료 기준: 좌우·음량이 cpppj와 같다. **2.485에서 끝났다.** 메타 화면 청취는 T-01에서 본다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-S-07 신전 생성 충격음 [의심].** 재생 요청의 횟수만 세고 소리 번호를 0으로 돌려준다(`HostSession.cs`의 `PlayImpactSound`·`TempleTypeDword`). 자료에 그 소리가 있는지 먼저 확인한다. **2.485에서 끝났다.** 천둥 신전만 소리가 있다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-S-08 음질 변경 명령 [의심, 낮음].** 본체는 있으나 제품 호출자를 찾지 못했다. 메뉴에 보이는 항목인지 확인해 연결하거나 미사용으로 적는다. **2.485에서 끝났다.** 원본 메뉴에 없는 명령이라 연결하지 않는다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-S-09 소리 종류별 대조 [대조].** T-02의 기록으로 선택·이동·건설·생산 완료·업그레이드·발사·충돌·파괴·유닛 손실·다리 균열과 낙하·섬 피격·채팅·경고창·의식·신전 상승·간헐천 고갈·날씨·주변음·메뉴를 한 종류씩 비교한다. 지금은 소리 이름이 양쪽에 있는 것만 확인했다. **2.486에서 끝났다.** 견준 장면에 나온 소리는 요청 인자가 같다. 의식·희생·승패 소리는 나오지 않았다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-S-10 음악 전환 시각 [대조].** 메뉴·브리핑·미션·승패·희생·엔딩의 곡 선택과 바뀌는 시각을 비교한다. **2.486에서 끝났다.** 미션 중 전환은 실행으로, 나머지는 코드로 대조했다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [ ] **DN-EXP-S-11 음량·좌우 청취 [사용자].** 위 항목을 고친 배포 ZIP에서 유닛 음성·효과음·음악의 크기 균형을 듣는다.
- [x] **DN-EXP-F 시계·프레임 순서·움직임.** 완료 기준: 아래 항목이 모두 끝난다. 하위 9개가 2.482~2.486에서 끝났다.
  - [x] **DN-EXP-F-01 게임 시계의 눈금 [확정].** cpppj는 1ms 눈금(`timeGetTime`+`timeBeginPeriod(1)`), DN은 `Environment.TickCount`다. 2026-12-27 이 PC에서 75FPS 간격으로 450번 잰 결과 DN 방식은 경과가 0ms 98번, 15~16ms 321번, 31~32ms 31번으로 들쭉날쭉했고 cpppj 방식은 13~14ms로 고르다(게임 밖 측정). 유닛·투사체·애니메이션이 끊겨 보일 수 있다. 완료 기준: 일반 실행의 경과 분포가 cpppj처럼 고르다. `ClientHostGame.GameMenuInput.cs`의 같은 호출도 함께 본다. **2.482에서 끝났다.** [근거](docs/dotnet-canon-2482-20261227.md)
  - [x] **DN-EXP-F-02 전투의 프레임 끝 결과 알림 [확정].** cpppj는 전투 중 프레임 끝에 `NotifyPlayerResults`를 불러 제단 단계 상승 안내와 기술 획득을 처리한다. DN은 대기값을 쓰기만 하고 처리하는 본체가 없다. `PORT_MAP`의 `RawPlayerNotification.cpp` 행은 `port`이지만 무게 계산만 옮겨졌으므로 함께 고친다. 완료 기준: 대기값별 결과와 안내가 cpppj와 같다. 전투가 아닌 미션은 해당 없다. **2.484에서 끝났다.** cpppj 자료 118건과 같다. 실제 전투에서 안내가 뜨는 장면은 T-01에서 본다. [근거](docs/dotnet-canon-2484-20261227.md)
  - [x] **DN-EXP-F-03 카메라 사본을 갱신하는 시점 [의심].** cpppj는 프레임 끝마다 복사한다. DN의 `CopyRendererSnapshot`은 제품 호출자가 없다. 카메라를 움직이는 동안 클릭 위치·커서 대상이 한 프레임 어긋나는지 본다. **2.485에서 끝났다.** [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-F-04 프레임 안 처리 순서 [의심].** 연결 점검 위치, 최종 엔딩 중 환경음·바람·월드 진행의 생략이 다르다. 영향이 있으면 맞추고 없으면 의도적 차이로 적는다. **2.485에서 끝났다.** 결과가 같거나 의도적 차이다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-F-05 월드 그리기의 고정값 [의심].** `ClientHostGame.WorldDrawing.cs`가 `OverrideActive`·`HideGroups`에 0을 넘긴다. cpppj는 현재 값을 읽는다. 값이 0이 아닌 장면이 있는지 확인한다. **2.485에서 끝났다.** [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-F-06 우선순위·쉬기 설정 [확정, 낮음].** `highPriorityValue`·`sleepPerLoop`을 읽기만 하고 쓰지 않는다. 적용하거나 의도적 제외로 적는다. **2.485에서 끝났다.** [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-F-07 움직임 속도 실측 [대조].** 유닛 이동·투사체·건설·생산·채취 왕복에 걸린 실제 시간을 일반 실행의 두 판본에서 잰다. F-01 뒤에 한다. **2.486에서 끝났다.** 건설·채취·이동의 시작과 끝 프레임이 같다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-F-08 입력에서 화면까지의 지연 [대조].** 클릭 뒤 선택 표시·음성·이동 시작까지의 프레임 수를 비교한다. **2.486에서 끝났다.** 차이 0이다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-F-09 프레임 속도 [2.482에서 발견].** 일반 실행이 약 47FPS였다. 설정 조회의 본문 복사와 Vulkan 표시의 주사율 대기가 원인이었고 약 74FPS로 고르게 됐다. [근거](docs/dotnet-canon-2482-20261227.md)
- [ ] **DN-EXP-H HUD·글자·화면 효과.** 완료 기준: 아래 항목이 모두 끝난다.
  - - [x] **DN-EXP-H-01 스톰파워 숫자 글꼴 [사용자 제보].** 한국어·일본어의 일반 굵기 규칙이 숫자에도 적용돼 얇아졌던 것을 원본 굵기로 되돌렸다(2.481, cpppj 1585도 같이). 한국어 숫자는 영어·cpppj와 0픽셀 차이다. [근거](docs/storm-power-font-weight-20261227.md)
  - [x] **DN-EXP-H-02 글자 서식 전수 대조 [대조].** 비용·수입·게임 시간·유닛 이름표·목표 안내·경고·참가자 이름의 글꼴 슬롯·굵기·색·위치·그림자를 여섯 언어에서 비교한다. **2.486에서 끝났다.** 여섯 언어가 같다. 세 언어의 빈 정보 창을 고쳤다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-03 배치할 수 없는 칸의 붉은 격자 [확정].** 전체화면에서 cpppj는 막힌 칸을 체크무늬로 보인다(`PreviewDraw.cpp`, `gridOption`). DN의 미리보기에는 이 단계가 없다. 완료 기준: 같은 위치의 전체화면 화소가 같다. **2.485에서 끝났다.** [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-H-04 도움말 창의 배우기 단추 [확정, 나타나는 조건 미확인].** 누르면 "도움말 기술 학습 미연결" 예외가 난다(`ClientHostGame.QuickHelp.cs`, 같은 파일의 목록 스트림도 예외). 완료 기준: 기술을 얻고 창이 닫힌다. **2.485에서 끝났다.** 단추가 보이는 조건은 제품에 없다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-H-05 언어를 바꾼 뒤의 미션 목록 제목 [의심].** `TellFileMenus.InvalidateLanguageFiles`의 제품 호출자가 없다. 목록을 연 뒤 언어를 바꾸고 다시 열어 확인한다. **2.485에서 끝났다.** 언어를 바꾸면 종료되던 결함도 함께 고쳤다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-H-06 HUD 크기 조절·채팅 전환 훅 [의심].** `ClientHostGame.HudDock.cs`의 일부가 비었거나 예외다. 도달하는지 확인해 연결하거나 없앤다. **2.485에서 끝났다.** 쓰이지 않는 중복 처리기를 지웠다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [x] **DN-EXP-H-07 생산 덱 [대조].** 설명 글, 금액 부족 점멸의 주기와 색, 생산 진행·완료 표시를 비교한다. **2.486에서 끝났다.** 금액 부족의 `???`를 고쳤다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-08 정보 창 [대조].** 유닛·건물 정보 창의 내용과 갱신 주기를 비교한다. **2.486에서 끝났다.** 창 뒤로 새는 클릭도 고쳤다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-09 미니맵 [대조].** 표시 내용·색·갱신 주기를 비교한다. **2.486에서 끝났다.** [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-10 짧은 도움말 [대조].** 뜨는 지연·위치·사라지는 조건을 비교한다. **2.486에서 끝났다.** [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-11 채팅·말풍선·이름표 [대조].** 나타나고 사라지는 시각, 위치, 겹침을 비교한다. **2.486에서 끝났다.** [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-12 체력 막대와 선택 표시 [대조].** 막대의 표시 조건·색·길이와 선택 점멸을 비교한다. **2.486에서 끝났다.** [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-13 화면 효과 [대조].** 화면 흔들림·번쩍임·날씨·안개·입자를 일반 실행에서 비교한다. **2.486에서 끝났다.** 날씨·간헐천·물결·건설과 전투 초반이 같다. 큰 폭발은 사용자 플레이 때 본다. [근거](docs/dotnet-canon-2486-20261227.md)
  - [x] **DN-EXP-H-14 미션 중 해상도·창 크기 변경 [의심].** 월드 그리기 장치를 미션 시작 때의 크기로 만든다. 바꾼 뒤 HUD·클릭 위치·소리 좌우가 맞는지 본다. **2.485에서 끝났다.** 그리는 크기는 실행 중에 바뀌지 않는다. [근거](docs/dotnet-canon-2485-20261227.md)
  - [ ] **DN-EXP-H-15 전체화면 커서의 무게감 [대조, 실기].** DN은 전체화면 커서를 항상 직접 그린다(의도적 차이). 끌리는 느낌이 있는지 프레임 지연을 재서 판단한다. 사용자 확인으로 남긴다.

**차이를 찾지 못한 영역(코드 대조).** 커서 18종의 번호와 자원, 미션의 선택·다중 선택·이동·선택 해제, 조각 회전, ESC 처리 순서, 숫자 키 화면 저장, 소리 재생 본체와 장치, 곡 선택 규칙, 천둥 번쩍임, 경고 게시판, 게임 시간, 일시정지. 실제 화면과 소리로 확인한 것은 아니다. 상자 끌기 선택·더블클릭·휠은 cpppj에도 없다.

## 1. 단계별 작업과 완료 기준

| 단계 | 현행 상태와 완료 기준 |
| --- | --- |
| R0~R2 기준선·화면 호스트·그리기 | 완료. |
| R3 Gump UI·메뉴 → D1 | 완료. 메뉴 12장면 일치(0.381~0.388), 배포 ZIP의 메뉴 번역 대조(2.370·2.387), 나머지 화면은 개발 빌드(2.446). |
| **R4 월드 세션 조립 → M1** | **7/8 완료, M1 충족.** 남은 것은 소리 출력 확인이다. [R4 체크](#r4-detail) |
| R5 월드 화면·카메라·HUD → D2 | 완료([2.468](docs/dotnet-canon-2468-20261225.md)). [R5](#r5-detail) |
| R6 플레이·규칙·AI·음향 → M2/M3 | 코드는 이었고 cpppj와 진행이 같다(2.471~2.473). 남은 것은 사용자 플레이([DN-ZIP-03](#user-reports-20261220))와 M3(1-1·1-2 승리, 2026-12-24 지시로 연기)다. 1-1은 아군 AI로 희생 완료까지 봤다(2.310). |
| R7 미션 전체·Edit·설정·배포 → M4 | 완료. 자연 승리 뒤의 흐름은 사용자 확인이다. [R7](#r7-detail) |
| R8 AGENTS 3~20차 | 모두 구현했다. 16차의 DLSS 4.5는 Windows x64만이다([2.527](docs/dotnet-dlss-2527-20270102.md)). 모드 개발 문서도 배포판에 넣었다([2.478](docs/dotnet-canon-2478-20261226.md)). [요구사항](#dotnet-r8-requirements) |
| R9 출력 프레임 기본/향상 | 구현(2.317·2.322)과 배포 ZIP 저장 확인(2.438)까지 했다. 물리 주사율·육안은 사용자 확인이다. [3.3](#dotnet-output-frame-quality) |
| R10 Linux·Mac | Linux x64는 작업 대상(2026-12-27), WSL에서 메뉴·미션·전투·배포본 실행(2.489), LAN 서버(2.492). 영상·모드 라이브러리가 남음. Mac은 후순위. [R10](#r10-detail) |
| R11 로컬 멀티플레이·Outpost | 한 PC와 Windows·WSL 두 컴퓨터로 할 수 있는 것은 끝났다. 남은 것은 실물 PC 사이의 확인이다([DN-V6](#verify-bundles)). |

<a id="r4-detail"></a>

### 1.1 R4 세션 조립 체크 (7/8 완료)

세부는 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473) 1.1절과 단위 문서에 있다. 2.335부터 `--mission`이 메뉴와 같은 제품 경로다.

- [x] **R4-1 객체 수명 공통층(0.546~0.600)·R4-2 적재 Pop 전체 상태·R4-3 신전/첫 지역.** <a id="dn-fortpop-1"></a>DN-FORTPOP-1 요새 적재(2.152)와 R4-2c·2d·3a·3b의 34경로 일치([2.468](docs/dotnet-canon-2468-20261225.md))를 포함한다.
- [ ] **R4-4 정기 처리·프로세스 초기 등록.** 본체·결선·난수 순서는 완료다. <a id="dn-clock-1"></a>DN-CLOCK-1 시계 비교는 cpp 시계가 시작 화면에서 9.075초 더 흐르는 것 외에는 같다(2.468).
  - [ ] **남음 2b — Dais·신전 소리의 실제 출력(사용자, [DN-V5](#verify-bundles)).** 완료 기준: 실제 장치로 의식 소리를 듣는다.
- [x] **R4-5 AI 초기화·R4-6 내부 로그인/전송·R4-7 데모·R4-8 M1 판정(2.055·2.466·2.468·2.472).**
  - <a id="sl9-mission-fort-login"></a>**SL-9-01 의도된 구조 차이(2.472).** cpppj는 단일 미션도 내부 연결로 로그인해 요청을 보낸다. DN은 로그인 8단계에서 멈추고 요청을 대체 큐(`HostSession.MissionRequests.cs`)로 다음 프레임의 같은 수신 처리에 넘긴다. `NativeLoaded`는 거짓으로 남아 원래 완료 기준은 충족하지 않았다. 결과가 cpppj와 바이트까지 같아 바꾸지 않는다. 제품 호출자가 없는 `ConnectMissionFortLogin` 계열과 `BuildMissionFort*Devices`는 남겨 둔다. 단일 미션에서 다른 동작이 발견되면 다시 연다. [2.472](docs/dotnet-canon-2472-20261225.md) · [분석](docs/dotnet-session-login-gap-20261125.md)

<a id="r6-preports"></a>

### 1.2 R6 잔여

- 완료: R6-01 냉각 김([2.423](docs/dotnet-canon-2423-20261224.md)), R6-03 낙하(2.415), R6-04 주민 생성·이탈 알림(2.414), <a id="r6-05"></a>R6-05 제품에서 닿는 명시 실패 재점검(2.420·2.429·2.430·2.460~2.462·[2.467](docs/dotnet-canon-2467-20261225.md), LAN 희생 훅은 2.444·2.460에서 이음)
- [x] **R6-02 실제 창에서 조작하지 않은 명령.** 적 사제를 든 운반체로 제단을 눌러 의식이 시작되고 오류가 없음을 [2.508](docs/dotnet-captive-altar-2508-20261230.md)에서 자동 입력으로 확인했다. 나머지 조작(Cast/Drop·업그레이드·채집·재충전·비 벌룬·아이스 타워 등)은 2.420~2.434·[2.472](docs/dotnet-canon-2472-20261225.md)·[2.473](docs/dotnet-canon-2473-20261225.md)에서 확인했다. 포획·희생·승리는 [사용자 검사 범위](#user-test-scope)를 따른다.

<a id="r3-r2-detail"></a><a id="carried-limits"></a>

### 1.3 앞 단계에서 이월한 작업 — 완료

R3 UI 잔여(2.463), R2 구름 배경(2.467), 파일·호스트 경계의 Windows 몫(2.465)을 닫았다. Linux·Mac의 저장·읽기 전용·이름 정규화는 [R10](#r10-detail)에서 본다.

<a id="r5-detail"></a>

### 1.4 R5 월드 화면 — 완료

R5-1~5(1.062~2.468). 34경로의 40·90프레임을 개발 빌드와 배포 ZIP에서 cpp와 비교했다. 남는 차이는 왼쪽 위 시계 숫자, `thunderingpower`의 브리핑 그림 반짝임 147픽셀, `dissolvedalliance` 데모의 2프레임이다. [2.468](docs/dotnet-canon-2468-20261225.md)

<a id="r6-flow"></a>

### 1.5 R6 게임 플로우

R6-G1~G6(2.052~2.200·2.297)은 완료다.

- [ ] **DN-GMENU-1 단일 미션 밖 게임 메뉴 행.** 1a 미션 문맥은 2.296에서 끝났다.
  - [ ] **DN-GMENU-1b LAN 문맥 행(사용자).** 메뉴 줄·동맹·무승부·퇴각·Battle Over·Continue·메타맵·세 명 전투는 cpppj와 같다([2.466](docs/dotnet-canon-2466-20261225.md)·[2.467](docs/dotnet-canon-2467-20261225.md)·[2.472](docs/dotnet-canon-2472-20261225.md)). 완료 기준: 싸워서 이기고 지는 결과를 본 기록.

<a id="r7-detail"></a>

### 1.6 R7 잔여 — 완료

R7-01 자동 데모([2.391](docs/dotnet-canon-2391-20261223.md)), R7-02 편집·저장 대조([2.464](docs/dotnet-canon-2464-20261225.md)), R7-03 fort가 없는 사용자 캠페인 4개([2.451](docs/dotnet-canon-2451-20261225.md)).

<a id="r10-detail"></a>

### 1.7 R10 Linux x64(작업 대상)·Mac(후순위)

두 OS 모두 `$HOME/.netstorm/` 아래 `Saves/`·`CustomMaps/`·`logs/`를 쓴다.

**Linux 작업 환경(2026-12-27 확인).** 이 PC의 WSL2 `Ubuntu-26.04`를 쓴다. .NET SDK와 도구는 관리자 권한 없이 `~/netstorm-linux`에만 풀었고 `~/netstorm-linux/env.sh`로 켠다. 화면(WSLg)·소리 서버·Vulkan 1.4·OpenGL 4.5가 잡히지만 GPU 가속이 아니라 CPU로 그린다. 그래서 동작 확인에는 쓰되 성능과 실제 GPU 확인에는 쓰지 않는다. vm-debian-codex는 이날 응답이 없었다. [확인 기록](docs/linux-wsl-check-20261227.md)

**2026-12-27 결과(2.489).** 한국어·일본어 메뉴와 미션, 1-1 전투 4,000프레임, 배포본 실행이 WSL에서 정상 종료했고 1-1 화면은 Windows와 픽셀까지 같다. 인트로 영상과 모드는 C 컴파일러가 없어 확인하지 못했다. [근거와 미확인 목록](docs/dotnet-linux-2489-20261227.md)

- [x] **R10-10 시작을 막는 Windows 전용 장치.** [2.489](docs/dotnet-linux-2489-20261227.md)에서 끝났다.
- [x] **R10-01 Linux 빌드·게시.** [2.489](docs/dotnet-linux-2489-20261227.md)의 `package-dotnetpj.sh`로 배포본을 만들고 실행했다.
- [ ] **R10-02 Linux 화면·입력·소리.** 화면과 소리 혼합은 [2.489](docs/dotnet-linux-2489-20261227.md)에서 확인했다. 남은 것: 실제 스피커, 사람의 마우스·키보드, 전체화면, 실제 GPU(DN-V6 장치).
- [x] **R10-03 Linux 파일 장치.** 사용자 경로·읽기 전용 설치·대소문자 경로는 [2.489](docs/dotnet-linux-2489-20261227.md)에서 확인했다. 편집기에서 맵을 저장하고 다시 여는 것은 [2.498](docs/dotnet-linux-2498-20261229.md)에서 확인했다. Linux에서 맵 목록이 이름순이 아니던 결함도 고쳤다.
- [ ] **R10-04 Windows 전용 장치 대체 총괄.** R10-06이 끝나면 닫는다.
- [ ] **R10-05 Apple Silicon Mac.** Vulkan 호환 계층·재배포 조건을 조사하고 실제 장비에서 메뉴·미션·저장·정상 종료를 확인한다. 장비 필요.
- [ ] **R10-06 업스케일링 [장치: 실제 GPU가 있는 Linux, DN-V6].** 연결은 [2.489](docs/dotnet-linux-2489-20261227.md)에서 끝났고 1920×1080 설정으로 실행했다. 남은 것: 확대된 최종 화면의 품질과 입력 좌표를 실제 GPU에서 본다.
- [x] **R10-07 로딩 글자·일본어 글꼴.** [2.489](docs/dotnet-linux-2489-20261227.md)에서 FreeType으로 대체했다.
- [x] **R10-08 Smacker 라이브러리.** [2.506](docs/dotnet-linux-native-2506-20261229.md)에서 끝났다. 컴파일하고 여섯 언어의 인트로를 실제 창과 배포본에서 재생했다. 강제 종료와 네 언어의 건너뜀을 고쳤다.
- [x] **R10-09 모드 엔진 라이브러리.** [2.506](docs/dotnet-linux-native-2506-20261229.md)에서 끝났다. 컴파일하고 모드 시험과 실제 창의 가져오기·실행을 확인했다. Windows ARM64 DLL은 DN-V6의 해당 장치에서 확인한다.
- [x] **R10-11 Linux LAN 서버.** elecpj의 Node.js 서버를 실행 파일 옆 `lan-server`에 넣고 게임이 연다. 방 열기·강제 종료·Windows의 접속·Node.js가 없을 때의 안내를 확인했다. [2.492](docs/dotnet-linux-server-2492-20261228.md)

CI의 Linux 시험에 `Netstorm.Client.Tests`를 다시 넣었다(2.489). 이 PC의 Linux 전체 시험은 2.506에서 봤다.

<a id="dotnet-current-plan-20261028"></a><a id="05-실행-순서-r0r8"></a><a id="04-기존-dotnetpj-소스의-재수정-판정"></a><a id="decisions"></a><a id="08-사용자-확인이-필요한-것-확인-전까지-에이전트-기본값으로-진행"></a><a id="dotnet-user-decisions"></a>

## 2. 계속 유효한 결정

- **원본 10.78 경계 보존.** 화면은 8비트 인덱스 버퍼·256색 팔레트, MonoGame은 창·입력·오디오 장치·최종 출력이다. cpppj의 파일/클래스·호출 순서·부작용·정수 폭·float32 저장·목록·난수·PATCH 50바이트 슬롯 배치를 보존한다. 플랫폼 장치는 .NET/MonoGame으로 대체하고 OS 전용 동작은 호스트에 둔다. cpppj 미복원·보류 경계는 명시 진단으로 드러낸다. CD 10.72 제품 복원은 cpppj 범위다.
- **D1(사용자 결정).** cpppj HEAD의 요구사항 코드가 공통 파일에 섞여 있으면 함께 옮긴다. 기본 영어·보통·원본 기준 출력(내부 상한 기본75)·4:3 창 모드에서 원본 동작을 먼저 대조하고 후순위 기능은 R8에서 검증한다. 2026-11-29 출력 선택은 [기본/향상](#dotnet-output-frame-quality)으로 확정했으며 숫자 FPS를 고르는 목표는 폐기한다. 파일 장치는 사용자 루트 정책을 초기 이식부터 적용한다.
- **D2(사용자 결정,0.807 적용 완료).** 2026-11-22 사용자가 즉시 전환을 지시해 구 실행기를 제거하고 직역 호스트가 Game/Netstorm.exe를 승계했다. 기존 settings.json은 가져오지 않으며 홈의 기존 저장값을 삭제하지 않았다. 전용 자동 실행 검사16개는 은퇴시켰고 공통 부품/L1 검사는 유지한다. R5 전환/R6 삭제라는 이전 에이전트 해석은 폐기한다.
- **D3~D5(사용자 결정).** R8에서 로컬 MCP와 한국어·일본어 화면을 검증한다. 2026-11-29 언어 확장 결정에 따라 독일어·프랑스어·스페인어도13차에 포함하며, CD판 번역 조사·재사용 확정(CP1392~1393)의 공통 자료를 적용한다([DN-LANG](#dotnet-language-expansion)). Linux·Mac은 `$HOME/.netstorm/` 아래에 저장한다(AGENTS `a654bcc82`). Template 판독·433 Fort 왕복 검사의 기존 결정은 [Template 계획](docs/dotnet-template-storage-plan-20261101.md)에 있다.
- **사용자 지시.** 정기 전체 회귀는 4단위당 1회만 수행하고(2026-11-19) 시작 전에 시점을 묻는다(2026-12-18). 포획/희생·특정 적 공격·승리 재현은 캠페인 1-1~1-5·스커미시에서만 아군 AI로 하고 나머지는 사용자 확인이다(2026-11-22). 완주 시험은 하지 않고 진입과 600프레임 무오류만 본다(2026-12-19). DN 플레이 시험과 완주가 필요한 확인은 연기한다(2026-12-24).
- **일본어 글꼴(2026-12-26 사용자 결정).** NotoSansJP를 사용해야 한다([DN-LANG-3](#dotnet-language-expansion)).

<a id="original-parity-plan"></a>

<a id="dn-intended-diff"></a>

### 2.1 원본과의 의도적 차이(9-1 결정)

같은 입력의 원본 근거로 동작 차이를 판정하고, 현 구조로 원본 경험을 재현할 수 있으면 유지한다. [2026-10-10 결정과 A~F 상세](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261118-through-0613)

| 항목 | 완료 범위와 다음 작업 |
| --- | --- |
| A 시계·고정 틱 | 갱신 1번에 그리기 1번으로 맞췄다(`MaxElapsedTime`, 2.317). 논리 프레임은 75다. 난수·시각 대조는 [R4-4](#r4-detail). |
| B 입력 큐 / E 부분 다시 그리기 | 입력 큐의 제품 소비 완료. 창 밖에서 시작한 누름은 받지 않는다(2.331). |
| C 설정 / D 프레임 대기 / F 실행 환경 | `options.cfg` 저장·재실행 보존(2.327), 수직 동기 끔(2.317), 전체화면 재실행 2회(2.321) 확인. |
| 승인된 추가 차이 | 최종 엔딩([0.12](#final-campaign-ending)), 생산 덱 최소2열([0.10](#dn-deck-columns)), AI 수송 유닛 에너지 검사([0.9](#user-reports-20261210)), Reset All 표식(`resetAllApplied`, 2.289), Add Island 창 높이·끌기 표시(2.326), 전체화면 커서 직접 그리기(2.326), 구름 파일이 없으면 단색 하늘로 계속(cpppj는 종료)·`--set`을 여러 번 주면 합침(cpppj는 교체)(2.465), 글자 입력칸이 없으면 입력기를 떼어 한글 상태에서도 단축키가 들음(2.451), 단일 미션 요청의 대체 큐([SL-9-01](#sl9-mission-fort-login), 2.472). |
| Esc로 닫는 창 | 미션 결과 창은 Esc로 닫지 않고, LAN 창의 Esc는 Cancel과 같다(cpppj는 둘 다 창만 닫는다, [2.466](docs/dotnet-canon-2466-20261225.md)). |

<a id="dotnet-r8-requirements"></a><a id="agents-reflection"></a>

## 3. AGENTS 3~22차 — R8 반영 범위

AGENTS.md의 현행 문구(`c3d0ed6a9`, 2026-12-29)와 계속 유효한 사용자 결정을 따른다. 2026-12-22~24의 변경(17·18차, MCP 둘째 이유, 소스 배포, NetstormHQ 삭제, 3차 적용, 20차 추가)은 모두 등록해 구현했다. "확인한 형태"의 뜻은 [확인 범위 표](#verify-scope)를 따른다.

| 차수 | 구현과 확인한 형태 | 남은 일 |
| --- | --- | --- |
| 3 멀티플레이(IP·포트 입력) | LAN 대기실·메타·인수/재접속·교차 접속, 원격 서버 직접 접속(2.439) | 실제 인터넷 접속·PC 두 대(환경) |
| 4 로컬 MCP·와이드 | 와이드(2.321), MCP 서버·배치 가능 좌표·소리 녹화(DN-MCP-01~04, 2.424~2.426). [사용법](docs/exe/dn-mcp-server-2424-20261224.md) | 2026-12-29 추가 요구 [DN-MCP-05~07](#mcp-dialog-play) |
| 5 사용자 데이터 | `%USERPROFILE%\Saved Games\Netstorm\` 아래에만 쓴다. 배포 ZIP에서 확인(2.438). [사용자 루트](docs/exe/cpp-user-data-root-20261105.md) | — |
| 6 한국어 | 구현(2.154~2.190·2.316). 메뉴는 배포 ZIP(2.387), 브리핑·Credits 등은 개발 빌드(2.446)에서 확인 | 문장 검수(사용자), D8 보류 |
| 7 오류·로그 | `logs/yyyyMMddHHmmss.log`, 처리기 밖 종료와 창 생성 전 실패 안내([2.463](docs/dotnet-canon-2463-20261225.md)). [cpppj 로그](docs/exe/cpp-error-log-20261111.md) | — |
| 8 AA·FSR 1.0 | 구현(2.321·2.322·2.362·2.368)과 배포 ZIP 확인(2.363·2.369·2.438). Windows 전용. [CP1389 계약](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md) | 4K·다른 GPU(사용자) |
| 9 시나리오 Edit | 구현(2.323·2.326·2.327), cpppj 대조(2.464), 배포 ZIP 왕복(2.438). [cpppj 편집](docs/exe/cpp-scenario-s3-ui-20261111.md) | — |
| 10 알려진 버그 | cpppj가 고친 10건과 멀티 버그 여섯 증상을 대조했다(2.324·2.435). [판정표](docs/exe/cpp-known-bugs-status-20261111.md) | 자료가 필요한 12건(D4 보류) |
| 11 난이도 | 5단계·숨김/해금·스커미시 AI별 선택(2.356·2.371·2.473). [cpppj 난이도](docs/exe/cpp-difficulty-d-20261111.md) | 실제 결과로의 해금 화면(사용자) |
| 12 스커미시 | 구현(2.318~2.320·2.408). [cpppj 스커미시](docs/exe/cpp-skirmish-sk-20261111.md) | 전투·승패(사용자) |
| 13 기타 언어 | 여섯 언어 선택·저장(2.316·2.438). 화면은 배포 ZIP(2.370·2.387)과 개발 빌드(2.446)에서 확인. 일본어 글꼴은 배포 ZIP에서 확인(2.477) | [문장 검수](#dotnet-language-expansion)(사용자) |
| 14 QuickJS | 완료(2.454~2.459) | [ARM64·Linux DLL](#dotnet-modding) |
| 15 Reset All | 구현(2.289)과 배포 ZIP 확인(2.369·2.371·2.438). 설치한 모드도 지운다 | — |
| 16 DLSS 4.5·FSR 3.1(FSR 3.1은 cpppj도 대상) | FSR 3.1은 2.491에서 연결하고 2.492에서 배포 ZIP을 확인했다. DLSS 4.5는 2.527에서 Windows x64에 넣었다. Linux는 미뤘다 | [3.5](#dotnet-dlss) |
| 17 이미지 업스케일링 도구(DN 전용) | `dotnetpj/tools/nsupscale`(2.382~2.386), [사용법](docs/dotnet-upscale-usage.md) | — |
| 18 향상된 에셋(DN·elecpj) | 표시층·묶음·옵션·배포(2.452·2.453) | 승리 그림 대조(완주 확인 때), elecpj는 [EL-14](LEFT_JOBS.webpj.md#el-14) |
| 20 개선된 컴퓨터 AI | 구현(2.447·2.448)과 cpppj 대조(2.473) | [DN-AI20-02·03](#dn-ai20) |
| 21 새 캠페인 Twisted Tide | 완료([2.495~2.496](docs/dotnet-keep-your-island-2495-20261229.md), 유닛 업그레이드 [2.505](docs/dotnet-canon-2505-20261229.md)), 체감·완주는 사용자 확인 | [DN-KYIS](#keep-your-island) |
| 22 커스텀 맵 새 포맷 `nsmap` | 구현 완료([2.517~2.519](docs/dotnet-nsmap-2519-20261231.md)), 배포본 확인 완료 | [DN-NSMAP-1~5](#nsmap) |
| DN 그래픽 API(차수 밖) | Vulkan 기본·DirectX 12 선택·OpenGL 복구(2.366~2.369) | [DN-V6](#verify-bundles) |

- <a id="dn-hq-text"></a>**NetstormHQ 삭제와 기술지원 주소(DN-HQ-1, [2.401](docs/dotnet-canon-2401-20261223.md)).** 원본·공통 번역 파일은 바꾸지 않고 읽을 때 바꾼다(`RetiredSiteText`). 도움말·마지막 팁·진단 경고는 여섯 언어로 확인했다(2.401·2.440 뒤, 일부는 시험으로만). 절이 파일 끝에 오는 경계는 2.475에서 맞췄다.
- <a id="dist-scripts-20261223"></a>**소스코드 배포판(DN-SRCPKG-1, [2.395](docs/dotnet-canon-2395-20261223.md)).** `dotnetpj/package-source-dotnetpj.bat`·`.sh`. 새 빌드 입력이 생기면 `dotnetpj/source-package.list`에 더한다. 네 판본을 함께 담는 루트 `package-source.bat`와는 별개다. 인트로 영상은 2026-12-26부터 `cpppj/assets/MOVIE`에서 읽는다(빌드도 같다). CD 폴더가 없어도 빌드되며, 소스 배포 ZIP을 저장소 밖에 풀어 Release 빌드한 결과 오류 0이다([CM-ORIG-1](LEFT_JOBS.md#cm-orig-1)). 원본 폴더를 직접 읽는 시험의 처리는 [D15](LEFT_JOBS.md#d15-originals) 결정을 따른다.
- **공통으로 들어간 것.** `Netstorm.exe` 이름·아이콘·배포 스크립트, 11.01·Credits 3항목·HJOW/AI 크레딧과 카피라이트(0.150·0.342), 폐기된 클라이언트 유효성 검사 비활성과 외부 접속 문서화(0.151), 도움말의 웹 링크는 브라우저를 열지 않음(2.314), `R.exe` 사용법(2.350). 새 소비자가 생기면 외부 접속 목록을 갱신한다. [배포 스크립트](dotnetpj/package-dotnetpj.ps1) · [서버 사용법](docs/dotnet-server-usage.md) · [외부 접속](docs/dotnet-external-endpoints-20261103.md)

<a id="dotnet-modding"></a>

### 3.1 14차 모딩 — QuickJS + 공통 모드 API(완료, 2.454~2.459)

2026-11-23 사용자 결정에 따라 QuickJS(quickjs-ng 0.18.0)를 탑재하고 webpj의 이름 체계를 따르는 [공통 API v0](docs/netstorm-common-mod-api-v0-20261128.md)를 제공한다. 게임 로직은 C#을 유지하고 webpj 내부 모듈은 노출하지 않는다. 고정 JS 수학(`stdlib-fdlibm-js-v0`)을 쓰며 float32나 오차 허용으로 대신하지 않는다. MOD-1~MOD-5c의 완료 기준과 근거는 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473) 3.1절과 단위 문서에 있다([2.454](docs/dotnet-canon-2454-20261225.md)·[2.455](docs/dotnet-canon-2455-20261225.md)·[2.456](docs/dotnet-canon-2456-20261225.md)·[2.457](docs/dotnet-canon-2457-20261225.md)·[2.458](docs/dotnet-canon-2458-20261225.md)·[2.459](docs/dotnet-canon-2459-20261225.md)). [이식 계획](docs/dotnet-modding-port-plan-20261130.md) · 제작자 안내 [한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md) · [WB 모딩 API](LEFT_JOBS.webpj.md#modding-api) · [cpppj](LEFT_JOBS.md#cpp-modding)

남은 것은 Windows ARM64와 Linux용 엔진 DLL(후순위, [DN-V6](#verify-bundles)·[R10-01](#r10-detail))이다.

<a id="dotnet-moddev"></a>
- **DN-MODDEV-1 완료(2.478).** 세 언어 튜토리얼/API md·html판을 배포 ZIP과 소스 배포판의 `moddev/`에 넣었다. 압축 해제본 문서 25개·링크 120개와 실제 세 예제를 확인했고 옛 `docs/modding` 동봉은 대체했다. 소스 배포본의 새 폴더 빌드도 E3032에서 확인했다. 예제는 미리 설치해 켰으므로 파일 가져오기 UI를 이번에 다시 확인한 것은 아니다. [2.478](docs/dotnet-canon-2478-20261226.md)

<a id="dotnet-resolution-1280"></a>

### 3.2 4·8차 해상도 — 1280 기본 상한과 FSR 출력(완료, 물리 화면 확인 남음)

DN-RES-1 표시/논리 크기 분리·DN-RES-2 실제 FSR 장치(`OpenGlFsrPresenter`, AMD EASU→RCAS)·DN-RES-3 메뉴와 실제 변경(`SETSIZE`)은 2.321, DN-RES-4 조합 검증은 2.322에서 닫았다(개발 빌드). 2.362·2.368부터 FSR·AA는 선택한 그래픽 API(Vulkan/DirectX 12, 복구 시 OpenGL)의 셰이더로 그리며, 새 배포 ZIP의 해상도 19종을 실제 시계로 확인했다(2.363 DirectX 12·2.369 Vulkan). 기본 7행, 장치 준비에 성공하면 FSR 12행(1920·2560·3840 폭 × 네 화면비, 입력은 같은 화면비의 1280)을 더한다. 준비에 실패하거나 `NETSTORM_NO_GPU=1`이면 7행만 보이고 큰 저장값은 1280으로 복구한다. 논리 크기가 달라지는 변경은 메인 메뉴에서 저장 뒤 다시 실행하고 미션 중에는 안내만 한다. 저장·재실행 유지는 배포 ZIP에서 확인했다(2.438). 물리 모니터·4K·Windows 11/ARM은 [DN-V5·V6](#verify-bundles)다. [공통 정책](docs/resolution-policy-1280-20261128.md) · [2.321](docs/dotnet-canon-2321-20261219.md) · [2.322](docs/dotnet-canon-2322-20261219.md)

<a id="dotnet-output-frame-quality"></a>

### 3.3 R9 출력 프레임 — 기본/향상(완료, 육안 확인 남음)

DN-FR-1 설정(`frameQuality`)·DN-FR-2 논리/표시 분리(같은 입력의 1-1 600프레임 상태·논리 화면 일치)는 2.317, DN-FR-3 영상/장면 이력·즉시 출력과 DN-FR-4 조합 검증은 2.322에서 닫았다. 논리 프레임은 75로 고정이고 향상은 완성 화면의 중간 그림을 만들어 두 번 표시한다(`FrameInterpolation`·`ClientHostGame.FrameOutput.cs`). 하드웨어 커서는 보간 그림에 합성하지 않는다(cpppj는 합성). 큰 화면의 빠른 이동에서는 향상의 표시 주기가 늦어질 수 있다(2.322 측정표). [공통 계약](LEFT_JOBS.md#output-frame-quality) · [2.317](docs/dotnet-canon-2317-20261219.md)

<a id="dotnet-language-expansion"></a>

### 3.4 13차 언어 확장 — 문장 검수 남음

공통 자료 `assets/lang/`를 그대로 쓰고 별도 번역을 만들지 않는다. DN-LANG-1 자료 대응(2.316)과 DN-LANG-2 여섯 언어의 화면 적용(2.387·[2.446](docs/dotnet-canon-2446-20261224.md))은 완료다. [공통 계획](LEFT_JOBS.md#language-expansion) · [공통 1506~1508 번역](docs/cpp-recent-changes-handoff-20261221.md#runtime)

**DN-LANG-3-01~05 완료(2.475·2.477).** 일본어는 외부 `fonts/NotoSansJP-VariableFont_wght.ttf`의 일반 굵기 400을 Windows GDI로 그리며, 전진폭·`×`·언어 전환 캐시·시작/Edit 로딩·누락 시 대체와 라이선스/배포 목록을 연결했다. 이전의 “모든 언어에 갈무리11”·“일본어 로딩은 Arial” 설명은 수정 전 상태라 보관본으로 옮겼다. [구현·화면](docs/dotnet-canon-2475-20261226.md)·[ZIP 비교와 남은 차이](docs/dotnet-canon-2477-20261226.md)

Linux·Mac의 글꼴 대체는 [R10-07](#r10-detail), 물리 화면/문장 검수는 DN-V5·V6이다.

- [ ] **DN-LANG-4 사람 문장 검수(사용자).** 완료 기준: 5개 번역 언어의 검수 결과를 반영한다. LAN 전용 문구 27개의 4개 언어 번역(E2807)은 공통 자료에 있다.

<a id="dotnet-dlss"></a>

### 3.5 16차 FSR 3.1·DLSS 4.5(Windows x64 구현 완료, Linux DLSS는 미룸)

**2026-12-27 사용자 지시.** dotnetpj에 한해 **FSR 3.1을 확정 작업 대상**으로 올렸다. "가능하면 적용"이 아니라 적용을 목표로 한다. 2026-12-30 사용자 결정으로 cpppj도 FSR 3.1의 대상이 됐다([CP-FSR31-1~4](LEFT_JOBS.md#cpp-stage-16-18-21), 1607에서 완료). webpj·elecpj는 대상이 아니다.

**2027-01-02 사용자 지시.** DLSS 4.5도 작업 범위에 넣는다. 2026-12-01의 "별도 착수 지시 대기"는 끝났다. 자료 조사와 라이선스 조건은 [DLSS 4.5 계획](docs/dotnet-dlss45-plan-20270102.md), 결과는 [2.527](docs/dotnet-dlss-2527-20270102.md)에 있다. 같은 날 사용자 결정으로 Linux의 DLSS는 미루고, NVIDIA 표기는 글자로만 하며, SDK와 DLL은 커밋하지 않는다. 새 PC에서 DLSS를 넣어 빌드하려면 `dotnetpj/fetch-dlss.ps1`을 한 번 실행한다([설명](dotnetpj/third_party/nvidia-dlss/README.ko.md)). 없으면 DLSS 없이 빌드된다. cpppj는 이번 지시의 대상이 아니다.

<a id="dn-release-dlss"></a>**배포본과 DLSS(2027-01-03 사용자 지시).** dotnetpj의 Windows 배포본에는 DLSS를 넣는다. SDK가 없는 PC에서는 `dotnetpj/fetch-dlss.ps1`을 한 번 실행해 받는다. DLSS 파일이 없으면 `package-dotnetpj.ps1`이 멈춘다([방법과 기록](docs/dotnet-dlss-fetch-20270103.md)). 배포 전에 RTX가 있는 HJOW-X3D에서 DLSS 시험 6건이 건너뛰지 않고 통과하는지 본다.

- [x] **DN-REL-2529-01 Windows 배포본.** HJOW-X3D에서 만들었다. 전체 회귀 11,869건 통과, DLSS 시험 6건 포함. 표시 이름을 바꾼 2.530으로 다시 만들었다(관련 시험 275건 통과).
- [x] **DN-REL-2529-02 배포본 실행 확인.** 2.530을 두 그래픽 모드, 1920×1080과 3840×2160에서 확인했다([기록](docs/dotnet-dlss-fetch-20270103.md#run-2530)).
- [ ] **DN-REL-2529-03 Linux 배포본.** .NET 10 SDK와 CMake가 있는 Linux에서 `package-dotnetpj.sh`로 만든다.

<a id="dn-dpi-1"></a>**DN-DPI-1 Windows 배율이 100%가 아닐 때의 출력 크기(2.531에서 끝남, [기록](docs/dotnet-dpi-2531-20270103.md)).** 배율 125%의 4K 전체 화면이 3072×1728까지만 그려지고 나머지는 Windows가 늘렸다. 1920×1080 창도 2400×1350으로 늘어났다. DLSS와 FSR 3.1에서 같았다([근거](docs/dotnet-dlss-fetch-20270103.md#run-2530)).

- 원인: `Netstorm.Game.csproj`의 `ApplicationHighDpiMode`는 WinForms 전용이라 효과가 없고 실행 파일에 DPI 선언이 없다. cpppj는 `ClientMain.cpp`의 `EnableModernScreenDpi`에서 창을 만들기 전에 모니터별 DPI 인식(V2)을 선언한다.
- 달라지는 점: 배율이 있는 PC에서 창 모드의 창이 지금보다 작게, 실제 화소 크기로 보인다.

- [x] **DN-DPI-1-01 DPI 인식 선언.** 창을 만들기 전에 모니터별 배율 처리를 선언한다. 배율 125%의 4K 전체 화면에서 두 그래픽 모드 모두 3840×2160으로 나온다.
- [x] **DN-DPI-1-02 함께 바뀌는 곳 확인.** 1920×1080 창의 안쪽이 실제 1920×1080이고, 창과 전체 화면에서 실제 마우스로 누른 항목이 맞는다. 로딩 글자는 화면 폭에 맞춰 줄인다.
- [x] **DN-DPI-1-03 시험과 배포본.** 전체 회귀 11,879건 통과(실패 0). 2.531 Windows 배포본을 두 해상도와 두 그래픽 모드에서 확인했다.
- [ ] **DN-DPI-1-04 배율 100%인 PC [장치, [DN-V6](#verify-bundles)].** 화면과 창 크기가 2.530과 같은지 본다. 배율이 다른 모니터 사이로 창을 옮기는 것도 함께 본다.

<a id="dn-winpos-1"></a>**DN-WINPOS-1 전체 화면에서 돌아온 창의 위치(2.532에서 고침, [기록](docs/dotnet-2532-20270103.md#window-position)).** F11로 전체 화면에 갔다가 돌아오면 창이 화면 왼쪽 위에 붙어 제목 표시줄이 화면 밖으로 나간다([근거](docs/dotnet-dpi-2531-20270103.md#window-position)).

- [x] **DN-WINPOS-1-01 위치 복원.** 전환 뒤 위치가 전과 같고, 전체 화면으로 시작해도 제목 표시줄이 화면 안에 있다. 세 그래픽 모드에서 확인했다.

<a id="dn-cursor-1"></a>**DN-CURSOR-1 미리 골라 둔 유닛이 완성돼도 커서가 바뀌지 않음(2027-01-03 사용자 제보, 2.532에서 고침, [기록](docs/dotnet-2532-20270103.md#cursor)).** 음영만 보이는 이동형 유닛을 클릭해 두고 간헐천 위에서 기다리면 완성된 뒤에도 커서가 화살표로 남았다.

- [x] **DN-CURSOR-1-01 선택 재검사 연결.** 미션 세션의 모든 배치 처리에 연결했다. 완성 순간 마우스를 움직이지 않아도 채취 커서가 된다.
- [x] **DN-CURSOR-1-02 배포본.** 2.532 Windows 배포본에서 커서와 창 위치를 확인했다. 골렘이 아닌 이동형 유닛과 LAN 전투는 실행해 보지 않았다.

**먼저 풀어야 했던 문제(2.490에서 해결).** FSR 1.0은 완성된 화면 한 장만 있으면 되지만 FSR 3.1의 업스케일링은 여러 프레임을 모으는 방식이라 화면 색 말고도 픽셀별 움직임(모션 벡터), 깊이, 프레임마다 조금씩 어긋나게 그린 화면(지터)이 필요하다. 이 게임은 8비트 2D 그림을 합성한 화면이라 이 자료가 없다. 카메라 이동과 유닛 이동에서 만들어 내는 방법을 먼저 정해야 하고, 그림이 번지거나 잔상이 남는지가 성패를 가른다.

**기준.** AGENTS.md 16차의 현행 문구를 따른다. Options 「업스케일링 방법」에서 FSR 1.0·FSR 3.1·DLSS 중에 고르고, 1280 초과 해상도에서 선택한 방식을 쓴다. 기본값은 FSR 3.1(쓸 수 없으면 FSR 1.0)이다. 쓸 수 없는 선택지는 보이지 않으며, 저장된 방식을 쓸 수 없게 되면 FSR 1.0으로 바꿔 저장한다. DLSS 프레임 보간은 쓰지 않는다. 게임이 속도를 보고 스스로 바꾸지 않는다(2026-12-28 사용자 지시). **그래픽 모드(Vulkan/DirectX 12) 선택과는 별도**이며, 쓸 수 있는지는 지금 쓰는 그래픽 모드로 판단한다. 참고 자료는 [NVIDIA DLSS](https://github.com/NVIDIA/DLSS)와 [AMD FidelityFX SDK](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK)다. 선행인 DN-GFX-4~8(Vulkan·DirectX 12 출력)은 2.369에서 끝났다.

- [x] **DN-DLSS-1 도입 조건 확정과 설계.** [2.527](docs/dotnet-dlss-2527-20270102.md)에서 끝났다. SDK 310.9.16을 C++ 연결 DLL로 부르고, 앱 번호 없이 쓴다. 모델은 세 배율 모두 M이다.
- [x] **DN-FSR31-1 조사와 설계.** [2.490](docs/dotnet-fsr31-design-2490-20261227.md)에서 끝났다. FidelityFX SDK v1.1.4(FSR 3.1.4)의 서명된 DLL을 C#에서 직접 부르고, FSR 1.0은 Linux·ARM64·실패 때의 복구로 남긴다.
- [x] **DN-FSR31-2 입력 자료 만들기.** [2.490](docs/dotnet-fsr31-design-2490-20261227.md)의 `TemporalUpscaleInputs`로 끝났다. 1-1 실제 화면에서 메뉴판·월드·움직이는 유닛이 갈리고 프레임당 1.1~1.6ms다. 지터는 0으로 시작해 DN-FSR31-3에서 화면으로 정한다.
- [x] **DN-FSR31-3 Vulkan 적용.** [2.491](docs/dotnet-fsr31-2491-20261228.md)에서 끝났다. 세 출력 크기, 미션 중 크기 변경, 장치 재생성, DLL이 없을 때의 FSR 1.0 복구를 확인했다.
- [x] **DN-FSR31-4 DirectX 12 적용.** [2.491](docs/dotnet-fsr31-2491-20261228.md)에서 DN-FSR31-3과 같은 항목을 확인했다.
- [ ] **DN-FSR31-5 비교·옵션·배포.** 비교와 옵션은 [2.491](docs/dotnet-fsr31-2491-20261228.md)에서 끝났다. 2026-12-28 사용자 지시로 **자동 전환 없이** 옵션 「업스케일링 방법」(기본 FSR 3.1)에서 고른다. 내장 GPU에서는 FSR 3.1이 느려 FSR 1.0이 낫다. 배포 ZIP의 화면비·4K 설정·DLL·라이선스는 [2.492](docs/dotnet-linux-server-2492-20261228.md)에서 확인했다. 남은 것: [사용자] 별도 그래픽 카드와 실제 4K 화면의 느낌.
- [x] **DN-FSR31-6 쓸 수 없는 저장값을 `fsr1`로(2027-01-01 사용자 결정).** [2.521](docs/dotnet-upscaler-2521-20270101.md)에서 끝났다. 저장값이 있고 지금 그래픽 모드에서 FSR 3.1을 쓸 수 없으면 `fsr1`로 바꿔 저장하고, 고른 적이 없으면 적지 않는다(cpppj [1608](docs/cpp-canon-1608-20270101.md)과 같다). 기본값은 AGENTS.md 16차대로 FSR 3.1이라 바꾸지 않았다. 전체 회귀와 ZIP은 하지 않았다.
- [x] **DN-DLSS-2 연결과 선택.** [2.527](docs/dotnet-dlss-2527-20270102.md)에서 RTX 5080으로 확인했다.
  - [x] **DN-DLSS-2-01 연결 DLL과 Vulkan 적용.** 세 출력 크기, 미션 중 크기 변경, 장치 재생성 뒤에도 이어진다. DLL이 없거나 망가지면 FSR로 그린다.
  - [x] **DN-DLSS-2-02 DirectX 12 적용.** 2-01과 같은 항목을 확인했다.
  - [x] **DN-DLSS-2-03 옵션·저장.** 쓸 수 있는 방법만 보이고, 저장된 `dlss`를 쓸 수 없으면 `fsr1`로 바꿔 저장한다.
- [x] **DN-DLSS-3 검증·배포.** 화질과 프레임당 시간 비교, 배포 ZIP의 DLL·라이선스·NVIDIA 표기, SDK 없는 소스 배포판의 빌드를 [2.527](docs/dotnet-dlss-2527-20270102.md)에서 확인했다. 새 배포본은 만들지 않았다.
- [ ] **DN-DLSS-4 다른 장치에서 확인 [장치, [DN-V6](#verify-bundles)].** RTX 20·30·40의 프레임당 시간, DLSS를 지원하지 않는 실제 GPU에서 목록에 나오지 않는지, 16:9가 아닌 모니터의 레터박스와 마우스 좌표.
- [x] **DN-DLSS-6 DLSS의 판 표시(2027-01-03 사용자 요청).** [2.530](docs/dotnet-dlss-fetch-20270103.md#dn-2530)에서 옵션에 "DLSS 4.5"로 나온다.
- [ ] **DN-DLSS-7 DLSS 5.0(일반 공개 뒤, 사용자 예고).** 공개되고 사용자가 시작하라고 하면 조사한다. 저장값 `dlss`는 4.5로 두고 5.0은 새 값으로 더한다. SDK 판이 바뀌면 `fetch-dlss.ps1`·`package-dotnetpj.ps1`·SDK README의 해시도 함께 바꾼다.
- [ ] **DN-DLSS-5 Linux x64의 DLSS(2027-01-02 사용자 지시로 미룸).** 사용자가 시작하라고 하기 전에는 하지 않는다. SDK에 Linux x86-64용 파일이 있다. Windows ARM64도 지원하지 않는다.

<a id="dotnet-asset-upscaling"></a>

### 3.6 17차 업스케일링 도구·18차 향상된 에셋 — 완료(2.382~2.386·2.452·2.453)

도구 `dotnetpj/tools/nsupscale`(DN-UPTOOL-1~5)로 만든 두 배 크기 묶음 `assets/enhanced/pack-2x`(57 MB)를 배포하고, Options **「향상된 에셋 사용」**(키 `enhancedAssets`, 기본 꺼짐)으로 고른다(DN-ENH-1~5). 도구와 AI 모델은 게임 배포 ZIP에 넣지 않는다. elecpj는 같은 묶음과 키를 쓰고 webpj에는 없다. 논리 8비트 화면은 그대로이고 표시용 두 배 층만 바뀌므로 차이는 표시가 논리보다 클 때 보인다. 건설 중·연소 그림은 그동안 원본 크기다. 남은 것은 승리 그림의 실제 창 대조와 다른 GPU·4K 육안(사용자)이다. [계획](docs/enhanced-assets-plan-20261222.md) · [설계](docs/enhanced-assets-design-20261222.md) · [2.452](docs/dotnet-canon-2452-20261225.md) · [2.453](docs/dotnet-canon-2453-20261225.md) · [자산 기록](assets/enhanced/README.md)

<a id="resync-scope"></a><a id="cpppj-requests"></a><a id="dotnet-inventory"></a>

## 4. cpppj 동기화와 이식 목록

- **현행 기준(2026-12-26).** cpppj 개발 제품 1579/11.01, 최신 ZIP 1580(`Netstorm.exe` SHA-256 `bdab56b2…`, `R.exe` `f61c0d03…`, [1580](docs/testing/cpp-resume-final-1580-20261226.md)). 34경로 L2(2.468)는 앞선 cpppj 빌드(`bd75881b…`)를 썼고, 진행 비교(2.476)는 제품1579/ZIP1580 소스로 다시 확인했다. DN 이식 기준 1323/오라클 1322는 임의로 올리지 않는다. 커밋된 cpppj 소스와 해당 검사를 실제 소비자 단위로 대조한 뒤에만 PORT_MAP base를 올리고, 새 base는 대조한 파일의 마지막 변경 커밋(40자)으로 한다.

<a id="cpp-end-1580"></a>

### 4.1 cpppj 1576~1580 반영(2026-12-26 등록)

[cpppj 종료 전달 목록](LEFT_JOBS.md#cpp-end-handoff)의 1547~1579를 DN 코드·단위 문서와 대조했다. 실행은 하지 않았다. cpppj의 통과를 DN 결과로 세지 않는다.

| cpppj | DN 판정 |
| --- | --- |
| 1576 MSVC 호환·전체 회귀 | 옮길 것 없음(.NET에 해당 없음) |
| 1577 AI 자금 | 규칙을 맞췄고(2.474) 관문을 켠 재비교도 끝났다(2.476) |
| 1578 사제 해방 배치·제단 완료 대상·희생 기한 | 이미 같음. `HostSession.ConstructionConfirm.cs`의 사제 배치 연결(2.468), `RawDaisFinishForms.cs`의 종류 범위(2.472), `CarrierInputGuards.ResolveEarlySacrifice`(2.460) |
| 1579 안내 창 위치·메타 안내 닫기 | 이미 같음. DN이 먼저 정상이었다([2.467](docs/dotnet-canon-2467-20261225.md)) |
| 1579 로딩 글꼴·지원 문구 경계 | 맞췄다(2.475) |
| 1580 최종 회귀·ZIP | 옮길 것 없음. 비교 기준만 바뀐다 |

**DN-CP1577-1-01~04 완료(2.474·2.476).** 실제 비용으로 업그레이드를 시작하고, 자금 부족 수집자는 난수·통지·소리 전에 거절한다. 데모·거절 큐·소유자/음수 비용·요청 전 검사도 cpppj와 맞췄다. 관문을 켠 상태의 일반 31미션/개선 AI 1-1~1-5 비교에서 정의된 객체·난수·SP·장부 차이 0을 확인했다. 미초기화 칸·주소 등 제외 기준은 근거 문서를 따른다. [2.474](docs/dotnet-canon-2474-20261226.md)·[2.476](docs/dotnet-canon-2476-20261226.md)

**DN-CP1579-1-01·02 완료(2.475).** 한국어 시작 로딩을 갈무리11로 바꾸고 지원 문구의 마지막 절/LF/CRLF 경계를 고쳤다. 일본어 로딩은 DN-LANG-3과 함께 완료했다. [2.475](docs/dotnet-canon-2475-20261226.md)

<a id="cpp-recent-1546"></a><a id="cpp-stage3-1568"></a><a id="cpp-end-1557"></a>

### 4.2 앞선 cpppj 변경 — 모두 반영

| cpppj | DN 판정과 근거 |
| --- | --- |
| 1323 뒤~1482의 추가 요구 | 도움말·가격·해상도/FSR·출력 프레임·언어·Edit 이관·아크 스파이어·모딩(2.454~2.459)·메타·길게 누르기·생산 덱·최종 엔딩 반영. <a id="dn-cp1467-1468"></a>1467~1471은 DN에 같은 결함 없음(2.197), <a id="dn-cp1472"></a><a id="dn-start-load-1"></a>1472 시작 화면·장부는 2.213~2.214·[2.465](docs/dotnet-canon-2465-20261225.md) |
| 1428 MP Players 네 장치·메뉴 보고 UTF-8 | 랭크·레벨·그림·서식 장치는 DN에 있다(`ClientHostGame.RootFactories.cs`, 화면 대조 2.466). `MenuReportText`는 cpppj의 검사 보고 전용이라 옮길 제품 동작이 없다 |
| 1483~1546([공통 변경표](docs/cpp-recent-changes-handoff-20261221.md)) | DN-CP1546-1~3(2.379·2.390·2.465·2.468), DN-CP1514-1(2.373). 1518은 수정 대상이 없다(`HostSession.PlayerRecords.cs`가 Player1을 고정 검사하지 않음) |
| 1547·1548 | [DN-CP1547-1·DN-CP1548-1](#dn-cp1547-1)(2.405·2.406·2.412) |
| <a id="dn-cp1549-1"></a>1549 master 상실 | 2.407·2.467 |
| 1550 메뉴 서식 끝 `%` / <a id="dn-cp1551-1"></a>1551 결과 창 Continue | 2.392 / 2.393·2.397 |
| <a id="dn-cp1552-1"></a>1552 개인 fort 제외 / <a id="dn-cp1553-1"></a>1553·1554 공통 번역 | 2.408 |
| 1555 NetstormHQ 삭제 | 2.401이 먼저 했다 |
| 1560·1561 직접 서버 주소 / 1562 `R.exe` 원격 수락 | 2.439([0.16](#mp-server-ip)) / 코드 이식 없음, [서버 사용법](docs/dotnet-server-usage.md)에 설정을 적었다 |
| 1563 메타 전투 시작 경합 | 2.443(단위 시험), 실제 두 클라이언트의 시작은 [2.493](docs/elecpj-meta-two-pc-3043-20261228.md) |
| 1564·1565 LAN 희생·경고 공장 / 1566 메시지 12~15 | 2.442·2.444·[2.460](docs/dotnet-canon-2460-20261225.md) / 2.442 |
| 1568 감사 / 1569~1572 개선 AI | 옮길 것 없음 / 2.447·2.448 |

`sh3_n_2`·`tnron51`의 지면 밖 시작 섬 후보는 DN2.320·CP1503~1504에서 제외했다. 두 후보가 cpppj에 남아 있다는 옛 설명은 만료됐다.

### 4.3 이식 대응표(`dotnetpj/PORT_MAP.tsv`)

- **현행 실측(2026-12-26, 2.478):** 3,531행(port 2,461·L1 674·session 396). 제품 2.473 때의 3,516행·847개 갱신 후보는 과거 집계라 [2.478 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2478) 4.3절로 옮겼다. 갱신 후보 수는 결함 수가 아니며 이번에는 모든 base 이후 변경을 다시 집계하지 않았다.
- <a id="dn-pmap-6"></a>**DN-PMAP-6-01·02 완료(2.474·2.475).** 신규 C# 중 이식 10파일에 12행을 더하고 DN 전용 17파일은 이유를 기록했다. 같은 단위에서 새 글꼴 관련 3파일도 등록했다. cpppj 1576~1580의 대상 30행과 개선 AI 네 행을 대조해 base를 올렸다. [2.475 대응표](docs/dotnet-canon-2475-20261226.md)

- [x] <a id="dn-pmap-5"></a>**DN-PMAP-5 대응표에 없는 cpppj 파일 대조([2.471](docs/dotnet-canon-2471-20261225.md)).** 83행을 등록하고 찾은 누락을 고쳤다. 옮기지 않은 이유는 단위 문서의 표에 있다.
- [ ] **DN-PMAP-5-02 [보류] 제작자용 명령.** `MakeAi`(0x020000b7), 객체·프로세스 덤프, 화면 연속 저장, `TakeScreenShot`·`URL`·`CreateHelpList`·`JoinTestBattle` 등은 DN에 받는 본체가 없다. 출하 자료와 정상 플레이에서 쓰지 않는다. 완료 기준: 필요해질 때 옮긴다.
- 완료: <a id="dn-pmap-1"></a>DN-PMAP-1·2(2.182·2.364), <a id="dn-pmap-3"></a>DN-PMAP-3(2.390), <a id="dn-pmap-4"></a>DN-PMAP-4(2.410).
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
- **원본 파일을 읽는 시험.** 경로를 직접 쓰지 말고 `dotnetpj/tests/Shared/OriginalInputs.cs`를 쓴다. 10.78 자료는 저장소 사본(`Patch`·`PatchMaps`)에서 읽어 원본 폴더 없이도 돌고, CD판(`Cd`)이 필요한 시험은 파일이 없으면 건너뛴다(2026-12-27 D15, [근거](docs/originals-free-build-20261227.md)).
- **검사 명령.** `dotnet build dotnetpj/Netstorm.sln -c Release`, `dotnet test dotnetpj/Netstorm.sln -c Release`, `python -X utf8 dotnetpj/tools/cpp_sync.py`를 쓴다. fixture는 사본 없이 한 소비자 프로젝트에 링크하고 `cpp_sync.py --update --add`로 매니페스트에 등록한다. 정기 전체(약 16분 + 빌드)는 도구 포그라운드 제한(600초)을 넘으므로 Git Bash에서 `dotnet test dotnetpj/Netstorm.sln -c Release --artifacts-path extracted/dotnet-NNNN-full-artifacts -m:1 -p:UseSharedCompilation=false --logger "trx;LogFilePrefix=dotnet-NNNN-full" > extracted/dotnet-NNNN-full.log 2>&1`을 백그라운드로 실행하고 Assets·Core·Client 세 결과 줄을 확인한다. 실행 중에는 소스를 바꾸지 않는다(2.242 실패 전례). [L2 도구](docs/dotnet-l2-batch-20261114.md) · [L4a 도구](dotnetpj/tools/l4a_compare.ps1) · [덤프 형식](docs/exe/cpp-session-state-dump-20261109.md)
- **검사 전용 실행 옵션.** `--fixed-frame-ms`·`--fixed-unix-seconds`·`--frames`·`--ui-script`(`script-command` 포함, 2.284)·`--ui-report`·`--mute-audio`·`--test-ally-ai`(2.311)·`--test-start-sp`(2.365)·`--test-peer-port`(2.384)·`--ui-follow`(2.393, 실행 중 계속 읽는 자동 입력, 2.404부터 객체 메뉴 행 `#row:N`)·`--log-crash-test`. 그래픽 진단 환경 변수는 `NETSTORM_GFX_DIAG=1`·`NETSTORM_GFX_FAIL=vulkan,directx12`(2.368)다. 한 PC에서 두 클라이언트를 띄우는 제약은 [서버 사용법](docs/dotnet-server-usage.md)에 있다.
- <a id="regression-next"></a>**정기 회귀 단일 기준(이 줄만 갱신).** 마지막 실행은 **2.529**(2027-01-03 HJOW-X3D, 사용자 요청, 합계 **11,869·실패 0**: Assets 418, Core 4,981, Client 6,455, Upscale 15. DLSS 6건 포함, 음향 실장치 2건 미실행, 사용자 저장 폴더 불변, [기록](docs/dotnet-dlss-fetch-20270103.md#regression)). 그 앞은 같은 2.529(2027-01-03 HJOW-Athlon, 사용자 요청, 합계 **11,863·실패 0**: Assets 418, Core 4,981, Client 6,449, Upscale 15. 동시에 돌린 묶음의 LAN 포트 충돌로 1건이 처음에 실패해 그 묶음만 다시 돌려 통과. 음향 실장치 2건과 DLSS 6건 미실행, 사용자 저장 폴더 불변, [기록](docs/release-20270103.md#regression)). 그 앞은 2.526(2027-01-02 HJOW-Athlon, 사용자 요청, VS 2026으로 빌드, 합계 **11,851·실패 0**: Assets 418, Core 4,979, Client 6,439, Upscale 15. 음향 실장치 2건 미실행, 사용자 저장 폴더 불변, [CM-VS-3](LEFT_JOBS.md#cm-vs-1)). 그 앞은 2.525(2027-01-01 HJOW-Athlon, 사용자 요청, 합계 **11,851·실패 0**: Assets 418, Core 4,979, Client 6,439, Upscale 15. 최종 코드, [기록](docs/skirmish-ban-names-20270101.md)). 그 앞은 2.524(2027-01-01 HJOW-Athlon, 합계 **11,850·실패 0**: Assets 418, Core 4,979, Client 6,438, Upscale 15. 최종 코드, [기록](docs/keep-island-results-endless-dn2524-cp1612-20270101.md)). 그 앞은 2.523(2027-01-01 HJOW-Athlon, 사용자 요청, 합계 **11,841·실패 0**: Assets 418, Core 4,979, Client 6,429, Upscale 15. 음향 실장치 2건 미실행, 사용자 저장 폴더 불변, 최종 코드, [기록](docs/release-20270101.md#regression)). 그 앞은 2.519(2026-12-31 HJOW-Athlon, 사용자 요청, 합계 **11,823·실패 0**: Assets 418, Core 4,979, Client 6,411, Upscale 15. 음향 실장치 2건 미실행, 사용자 저장 폴더 불변, 최종 코드, [기록과 나눠 돌리는 명령](docs/dotnet-nsmap-2519-20261231.md#regression)). 그 앞은 2.515(2026-12-31 HJOW-Athlon, 사용자 요청, 합계 **11,817·실패 0**: Assets 418, Core 4,979, Client 6,405, Upscale 15. 사용자 저장 폴더 불변, 최종 코드, [기록](docs/keep-island-balance-dn2514-cp1601-20261230.md)). 그 앞은 2.510(2026-12-30 HJOW-Athlon, 사용자 요청, 합계 **11,811·실패 0**: Assets 418, Core 4,977, Client 6,401, Upscale 15. 사용자 저장 폴더 불변, 최종 코드, [기록](docs/dotnet-canon-2510-20261230.md)). 같은 날 2.509는 11,801·실패 0이었다([기록](docs/keep-island-fixes-e3070-dn2509-20261230.md)). 같은 날 2.506은 Windows 11,798·실패 0이고, Linux(WSL)도 최종 코드에서 실패 0이었다([기록](docs/dotnet-linux-native-2506-20261229.md)). 같은 날 2.505는 11,797·실패 0이었다([기록](docs/dotnet-canon-2505-20261229.md)). 그 앞은 2.504(11,788·실패 0), 2.479(11,687·실패 0, [기록](docs/dotnet-canon-2479-20261226.md)). 사용자 요청으로 2026-12-27 제품 2.480에서도 한 번 더 돌려 **11,696건 실패 0**이었다(약 12분, 음향 하드웨어 2건 미실행, 사용자 저장 폴더 변화 없음). 주기는 4단위이고 다음은 **2.529 뒤**다. 앞선 실행의 수치는 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473) 5절에 있다.
- <a id="dn-iso-1"></a>**시험의 사용자 폴더 격리(DN-ISO-1, 2.195 완료).** Client 시험은 `TestUserDataDefaults`가 `NETSTORM_USER_DATA`가 비었을 때만 임시 폴더로 고정하고, 사용자 데이터를 쓰는 하네스는 `EditorTempRoot(isolateUserData: true)`를 쓴다. 새 시험도 실제 `%USERPROFILE%\Saved Games\Netstorm`에 쓰지 않게 하고 정기 회귀마다 전후 불변을 확인한다. [2.195](docs/dotnet-canon-2195-20261216.md)
- <a id="port-map-registration"></a>**새 C# 파일의 PORT_MAP 행 등록(2026-12-08 사용자 결정).** cpppj 코드를 옮긴 새 C# 파일을 만들면 같은 단위에서 그 파일이 옮긴 cpppj 원본(.cpp/.h)마다 `dotnetpj/PORT_MAP.tsv`에 `cpp`·`C#`·`base`·`상태` 행을 반드시 등록한다. 같은 cpp가 다른 C# 파일 행으로 이미 있어도 "기존 행 공유"로 대신하지 않는다. `cpp_sync.py --ports`는 cpppj가 바뀐 뒤 다시 대조할 대상을 C# 파일 단위로 알려 주므로, 행이 없는 파일은 cpppj 수정이 있어도 그 경고에서 빠진다(예: `ClientHostGame.MetaPick.cs`가 옮긴 `ClientMetaPointerInput.cpp`의 `Pick`). base는 실제로 대조한 cpp의 마지막 변경 커밋 40자(`git log -1 --format=%H -- <cpp>`)로 하고 floor나 그보다 앞선 커밋을 쓰지 않는다. 표가 정렬돼 있지 않아 `--ports-add`(표 전체 재정렬)는 쓰지 않고 파일 끝에 LF로 덧붙인다. 커밋 전 `dotnet test dotnetpj/tests/Netstorm.Core.Tests -c Release --filter FullyQualifiedName~CppPortMapTests`를 통과시키고, 단위 문서의 PORT_MAP 항목에 추가한 행을 적는다. cpppj 코드를 옮기지 않은 순수 DN 기반 파일은 행이 필요 없으며 그 이유를 단위 문서에 적는다.
- **착수·보호·커밋.** AGENTS.md·해당 인계·git status/log를 확인하고 자기 파일만 `YYYYMMDD-NN DN 요약`으로 로컬 커밋한다(번호는 그날 전체 최대+1). push하지 않는다. AGENTS·원본/CD·README 개요·기존 fixture와 다른 채팅 변경을 보호한다. 새 코드/문서는 UTF-8, 코드 주석은 AGENTS 범위의 설명/사용법을 한국어로 쓴다.
- **이 문서를 갱신하는 법.** 머리 표·자율 순서·남은 체크·정기 회귀 줄만 고친다. **단위가 끝날 때마다 머리에 문단을 덧붙이지 말고** 해당 항목의 완료/남음을 고친다. 끝난 세부는 한 줄로 줄이고 이식 묶음 표의 마지막 행 범위를 넓힌다. 다른 판본이 DN 항목을 더할 때도 해당 절의 체크 목록에 넣는다. 체크 목록은 상위 → 작업 항목 두 단계와 설명 한 단계까지이고, 새 항목은 `<상위 ID>-NN`으로 적되 이미 쓴 ID인지 먼저 찾는다. 정리할 때 원문 전문을 old에 보관하고 `git ls-files --eol`로 줄바꿈을 실측한다(2026-12-26 실측: 본문과 old는 저장소 LF·작업 트리 CRLF).

<a id="regression-audit-0640"></a><a id="dotnet-done-index"></a><a id="dotnet-unit-records"></a><a id="dotnet-archive-log"></a>

## 6. 완료 기록과 보관

**2026-12-26 2차 정리 완료(제품 2.478 기준).** [직전 전문](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2478)을 바이트·SHA-256과 함께 보관했다. 끝난 재개 항목, 일본어 글꼴·AI 자금·지원 문구·대응표·`moddev`의 수정 전 설명을 근거 링크로 줄였다. 오래된 “마지막 ZIP은 2.472”·“cpppj는 1580에서 중단” 문장과 완료한 AI 대응표를 잔여로 가리키는 링크를 고쳤다. R10-04는 네 장치 단위(-06~09)로 나눴다.

정기 회귀 2.471의 최초 실패·집중 재통과는 그대로 구별하며 회귀를 새로 실행하지 않았다. 새 코드·빌드·게임 실행은 없다. 이전 단위별 문서 이름·보관본 색인과 1.034~2.473 이력은 [직전 전문 6절](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2478), 더 앞 전체 보관본은 [old 문서 머리](LEFT_JOBS.dotnetpj.old.md)에 있다.

2.474~2.479의 근거는 `docs/dotnet-canon-2474~2479-20261226.md`이며 소스 배포판 빌드 재확인은 [E3032](docs/elecpj-exit-delay-packaged-3032-20261226.md)에 있다.

**이전 이관 색인.** 전체 보관본은 [old 문서 머리](LEFT_JOBS.dotnetpj.old.md)에 날짜/범위별로 연결돼 있다. 아래는 외부 문서의 기존 링크를 보존하는 앵커이며 같은 이름의 상세는 보관본에서 찾는다.
<a id="018-단위-기록--r0-4-네-번째-묶음-사제-panic기도와-회복-허용-2026-10-28-hjow-athlon"></a><a id="dotnet-current-plan-20261022"></a><a id="legacy-dotnet-031"></a><a id="legacy-dotnet-032"></a><a id="legacy-dotnet-033"></a><a id="legacy-dotnet-038"></a><a id="legacy-dotnet-039"></a><a id="legacy-dotnet-040"></a><a id="legacy-dotnet-041"></a><a id="legacy-dotnet-042"></a><a id="legacy-dotnet-043"></a><a id="legacy-dotnet-044"></a><a id="legacy-dotnet-045"></a><a id="legacy-dotnet-046"></a><a id="legacy-dotnet-047"></a><a id="legacy-dotnet-048"></a><a id="legacy-dotnet-049"></a><a id="legacy-dotnet-050"></a><a id="legacy-dotnet-052"></a><a id="legacy-dotnet-053"></a><a id="legacy-dotnet-055"></a><a id="legacy-dotnet-056"></a><a id="legacy-dotnet-057"></a><a id="legacy-dotnet-058"></a><a id="legacy-dotnet-059"></a><a id="legacy-dotnet-064"></a><a id="legacy-dotnet-065"></a><a id="legacy-dotnet-066"></a><a id="legacy-dotnet-067"></a><a id="legacy-dotnet-068"></a><a id="legacy-dotnet-069"></a><a id="legacy-dotnet-070"></a><a id="legacy-dotnet-071"></a><a id="legacy-dotnet-072"></a><a id="legacy-dotnet-073"></a><a id="legacy-dotnet-074"></a><a id="legacy-dotnet-075"></a><a id="legacy-dotnet-077"></a><a id="legacy-dotnet-078"></a><a id="legacy-dotnet-079"></a><a id="legacy-dotnet-080"></a><a id="legacy-dotnet-082"></a><a id="legacy-dotnet-083"></a><a id="legacy-dotnet-084"></a><a id="legacy-dotnet-088"></a><a id="legacy-dotnet-092"></a><a id="legacy-dotnet-093"></a><a id="legacy-dotnet-094"></a><a id="legacy-dotnet-096"></a><a id="legacy-dotnet-097"></a><a id="legacy-dotnet-098"></a><a id="legacy-dotnet-099"></a><a id="legacy-dotnet-100"></a><a id="legacy-dotnet-101"></a><a id="legacy-dotnet-102"></a><a id="legacy-dotnet-103"></a><a id="legacy-dotnet-104"></a><a id="legacy-dotnet-105"></a><a id="legacy-dotnet-106"></a><a id="legacy-dotnet-107"></a><a id="legacy-dotnet-history"></a><a id="sid-session-plan"></a>
