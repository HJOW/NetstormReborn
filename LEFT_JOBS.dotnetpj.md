# LEFT_JOBS.dotnetpj — 현행 상태와 남은 작업

**현재(제품 2.478, 정기 전체 회귀 2.471, 문서 정리 2026-12-26).** 싱글플레이는 메뉴에서 시작해 건설·생산·전투까지 진행되고, 한 PC에서 창 두세 개로 하는 LAN 전투도 cpppj·elecpj를 상대로 접속·전투·희생·인수·재접속까지 된다. 34경로의 시작 90프레임 화면과 상태, 미션 경로의 4,000프레임 진행이 cpppj와 같다(진행 비교는 AI 자금 관문을 끈 비교 빌드, [2.468](docs/dotnet-canon-2468-20261225.md)·[2.471](docs/dotnet-canon-2471-20261225.md)). **완성된 상태로 보지 않는다.** 미션을 끝까지 이겨 확인한 적이 없고 PC 두 대의 통신도 보지 않았다. "구현"·"확인"의 대부분은 개발 빌드·자동화 입력에서 본 것이다([확인 범위 표](#verify-scope)).

**다음 제품 단위 번호는 2.479이다.** 정기 전체 회귀가 차례다([5절](#regression-next)).

| 구분 | 지금 있는 일 | 자세한 곳 |
| --- | --- | --- |
| 이 PC에서 바로 할 수 있는 일 | 정기 전체 회귀(시작 시점을 사용자에게 묻는다) | [자율 진행 순서](#autonomous-order) |
| 다른 PC·장치가 필요한 일 | Linux(vm-debian-codex), PC 두 대의 LAN, Apple Silicon Mac, Windows 11/ARM·4K·다른 GPU | [DN-V6](#verify-bundles)·[R10](#r10-detail) |
| 사용자가 할 일 | 직접 플레이·완주, 전체화면·소리·터치, 번역 문장 검수 | [사용자 개입 목록](#user-needed) |
| 보류(지시 전에는 하지 않음) | 첫 실행 인트로 언어(D14), 16차 DLSS 4.5·FSR 3.1, 조각 회전 대체(D11), 한국어 글자 선명도(D8), 알려진 버그의 재현 조건(D4), 개선 AI의 후속 조정, 제작자용 명령, `TEST02.fort` | [보류 목록](#on-hold) |

**사용자가 정한 진행 방식(계속 유효).** webpj·elecpj 작업을 DN보다 먼저 한다(2026-12-23, [WB 인계](LEFT_JOBS.webpj.md#next)). 멀티플레이 관련 작업은 DN과 함께 한다(2026-12-24). DN 플레이 시험은 다음으로 미루고, 캠페인 완주가 필요한 항목은 모두 연기한다(2026-12-24, 1-1은 사용자가 직접 플레이). cpppj는 1580에서 사용자 지시로 멈춰 있다.

정리 직전 원문은 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473)에 있고 더 앞은 [old 문서 머리 색인](LEFT_JOBS.dotnetpj.old.md)에서 찾는다. 단위 근거는 `docs/dotnet-canon-NNNN-*.md`이고, 이름이 다른 것은 [6절](#dotnet-archive-log)에 적었다. cpppj·공통은 [LEFT_JOBS.md](LEFT_JOBS.md), 웹·Electron은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)가 기준이다.

<a id="dotnet-overview"></a>

## 0. 현재 상태와 다음 작업

실행 경로는 `Netstorm.Game`(`Netstorm.exe`) + 내부 `Netstorm.Client` 하나다.

| 영역 | 지금까지 본 것과 근거 | 결함·확인하지 않은 것 |
| --- | --- | --- |
| 캠페인·튜토리얼·훈련(31미션)·데모 3 | 영어·한국어 진입 600프레임 62/62 종료 0(2.286), 1-1~1-5 아군 AI 각 15,000프레임 종료 0(2.331·2.335). 사람 입력의 건설·연구·생산·업그레이드·이동·회수·다리 놓기가 cpppj와 같다(2.472). 다리 단축키와 게임 중 키·마우스는 배포 ZIP의 실제 입력으로 대조했다(2.377·2.388·2.389). 한글 입력 상태에서도 글자 단축키가 듣는다(2.451) | 자연 승리·완주는 확인하지 않았다. 승리 창·Next Mission·최종 엔딩은 동맹을 바꾼 대본으로만 봤다(2.284·2.291). 적 사제를 든 운반체로 제단을 누르는 조작이 남았다([R6-02](#r6-preports)) |
| 대본 전체·사용자 제작 | `originals/d` 대본 437개 중 423개가 600프레임을 통과했다(2.320). 10개는 안내 화면 파일이다. fort가 없는 4개는 안내 창을 띄운다(2.451) | — |
| 스커미시 | 설정·시작·적 AI 건설·개선 AI 전개(2.318~2.320·2.473), 여섯 언어 시작 화면(2.408·2.446) | 전투·승패(사용자) |
| Edit | 맵·시나리오 편집, Add Island, Save as, Test Battle. 화면·저장 파일이 cpppj와 같다(2.464) | — |
| 설정·표시 | 6개 언어, 해상도 7 + FSR 12(Windows), 안티앨리어싱, 출력 프레임 기본/향상, 5단계 난이도, 그래픽 모드 Vulkan(기본)·DirectX 12와 OpenGL 복구, Reset All, 향상된 에셋, 자동 데모. 배포 ZIP으로 메뉴·옵션(2.370·2.387)·설정 저장(2.438)·향상된 에셋(2.453)을, 개발 빌드로 여섯 언어의 Campaign·Credits·브리핑(2.446)을 확인했다 | 일본어 글꼴과 난이도별 간헐천도 배포 ZIP에서 확인했다([2.477](docs/dotnet-canon-2477-20261226.md)). 물리 화면의 육안 확인은 사용자 몫이다 |
| 로컬 멀티플레이 | 한 PC에서 LAN 대기실 → 전투 → 건설·생산·송금·동맹·무승부·희생 → 인수·재접속·신전 상승, cpppj·elecpj 교차, 세 명 전투, 메타 서버 직접 접속(2.340~2.472). 배포 ZIP에 `R.exe`를 넣는다([사용법](docs/dotnet-server-usage.md)) | PC 두 대와 실제 인터넷 접속은 보지 않았다. 싸워서 이기고 지는 결과는 사용자 확인이다 |
| 모딩·MCP | 14차 QuickJS 모드(2.454~2.459), 로컬 MCP(2.424~2.426) | Windows ARM64·Linux용 엔진 DLL |

- <a id="verify-scope"></a>**확인 범위(중요).** 실제 창 검사는 거의 모두 **개발 빌드**(`bin/Release`)에 `--ui-script` 자동화 입력과 `--fixed-frame-ms` 고정 시각을 쓴 것이다. 자동화 키는 입력 큐에 사건을 바로 넣으므로(2.177) 실제 키보드가 지나는 경로를 확인하지 못한다. 배포 ZIP 실행은 아래 표의 범위뿐이다.

| 실행 형태 | 확인한 것 |
| --- | --- |
| 배포 ZIP, 실제 OS 입력(에이전트의 Win32 `mouse_event`·`keybd_event`)·실제 시계 | cpppj 1546과 나란히: 그래픽 모드 전환·설정 초기화·한국어 옵션 메뉴(2.369), 메인 메뉴 옵션·도움말·해상도 하위 메뉴의 5개 언어와 메뉴·미션 ESC(2.370), 난이도 표시·저장·초기화(2.371), 1-1 객체 메뉴·바깥 클릭·사제/신전 메뉴 한국어·다리/직전 키·T·Pause·방향키(2.377), 스커미시·LAN 전투의 다리 키·C·Tab·U·한글 입력 상태(2.388), 게임 중 키·마우스 대조와 채팅·미니맵·F12 등 여섯 결함 수정·길게 누르기(2.389) |
| 배포 ZIP, 자동화 입력(시계 기록이 있는 것은 고정 시각) | 한국어 메인 메뉴와 3개 미션 각 600프레임 무오류(2.294), 영어 스커미시·1-1 진입(2.320), 새 맵·Add Island·다리 배치·1-1 진입·전체화면 메뉴 커서(2.326), Connect!→메타맵(2.350), 생산 비용 경계(2.365). 실제 시계로는 튜토리얼 1~6과 여섯 언어 안내(2.437), 화면 흐름과 설정·저장·Reset All(2.438), 한일 일반 굵기 창/전체화면(2.357)과 해상도 19종·옵션/화면 10조합(2.363), 두 참가자 전투 시작과 로그인 안내(2.384), 다섯 언어의 하위 메뉴·게임 중 옵션·워크샾 메뉴(2.387), 새 사용자 폴더에서 영어/한국어 1-1 아군 AI 2,400프레임과 3개 미션 1,800프레임(2.472, 종료 0)을 봤다. 5개 언어는 2.316 문서가 "배포본의 실제 창"이라고 적지만 화면별 기록은 개발 빌드 것만 있다. 2.281(DN-TUT-4c)은 ZIP을 풀지 않고 파일 목록만 봤다 |
| 배포 ZIP, 사람 입력 | 사용자 시험뿐이다. 결함 제보: 편집 덱 다리·전체화면 커서(2.326에서 처리), 옵션 메뉴 번역·다리 단축키([0.14](#user-reports-20261220)) |
| 개발 빌드, 일반 실행(실제 시계)·자동화 입력 | 타이틀(2.295), 1-1 진입 750~900프레임(2.317·2.322), 해상도/FSR 전환과 재실행(2.321), 영어 스커미시 장시간(2.320), 1-1 단축키 입력(2.354), 두 그래픽 API의 `thewarbegins` 900프레임(2.368), 두 참가자 LAN 전투 시작(2.380, 확인 접속 포트를 바꾼 임시 빌드), 자동 데모 15분(2.391), LAN 전투 방·종료 판정·대기실·재접속·신전 상승과 cpppj·elecpj 교차(2.392~2.404, `--ui-follow`·`--ui-script`) |
| 개발 빌드, 자동화 입력·고정 시각(시계를 적지 않은 단위도 여기에 둔다) | 그 밖의 실제 창 확인 전부(메뉴·단축키·한국어·6개 언어·튜토리얼 48조합·Edit·Test Battle·엔딩·취소 복귀·멀티플레이). 단축키 확인(2.094~2.184)은 영어 화면이다 |
| 창 없는 세션·단위 시험만 | 길게 누르기의 UI 대상(1.895~1.898), 전체화면 가장자리 스크롤(1.778), AI 에너지 검사(2.293), 알려진 버그 10건(2.324, 코드 대조), 난이도의 AI 적용, 회수·기도·대피·낙하(2.302~2.304), 장시간 미션 실행(2.312) |

- **원본과의 동일성.** 메인 메뉴 12장면의 논리 화면은 cpppj와 바이트까지 같다(0.381~0.388). 34경로의 90프레임 상태·화면(2.468), AI만 움직이는 미션 경로의 4,000프레임([2.471](docs/dotnet-canon-2471-20261225.md)), 사람 입력 진행([2.472](docs/dotnet-canon-2472-20261225.md)), 개선 AI끼리의 1-1~1-5([2.473](docs/dotnet-canon-2473-20261225.md))도 같다. 데모 셋은 시계가 25/75ms 어긋나 바이트로 비교하지 못했고 소리(L5)는 비교하지 않았다. 2.470~2.473은 AI 자금 관문을 끈 빌드의 비교였고, 관문을 켠 채 미션 경로 31개와 1-1~1-5를 다시 견주어 역시 같음을 확인했다([2.476](docs/dotnet-canon-2476-20261226.md)).

<a id="now"></a><a id="09-바로-다음-작업"></a><a id="r4-board"></a>

### 0.1 재개 순서와 남은 작업

<a id="dotnet-pause-1274-20261129"></a><a id="resume-1394-1395"></a>

<a id="autonomous-order"></a>**자율 진행 순서(사용자 개입 없이 할 수 있는 일, 2026-12-26 정리).** 착수 전에 새 사용자 지시와 마지막 단위 문서의 "남은 것"을 확인하고, 사용자가 목표를 따로 주면 그것을 먼저 한다. 창이 뜨는 검증은 AGENTS.md 예외 호스트(10.0.0.15 vm-debian-codex·10.0.0.17 VM-W11-Codex·192.168.0.94 HJOW-Athlon)에서만 확인 없이 한다.

1. **[DN-LANG-3](#dotnet-language-expansion) 일본어 글꼴** — 끝났다([2.475](docs/dotnet-canon-2475-20261226.md)·[2.477](docs/dotnet-canon-2477-20261226.md)).
2. **[DN-CP1577-1-04](#cpp-end-1580) AI 자금 관문을 켠 재비교** — 끝났다([2.476](docs/dotnet-canon-2476-20261226.md)).
3. **지원 문구 경계와 대응표 정리** — 끝났다([2.475](docs/dotnet-canon-2475-20261226.md)).
4. **정기 전체 회귀([DN-V1](#verify-bundles)).** 차례가 되었다(2.475 뒤). 시작 전에 사용자에게 시점을 묻는다.
5. **[DN-ZIP-07](#user-reports-20261220) 새 배포 ZIP 확인.** 끝났다([2.477](docs/dotnet-canon-2477-20261226.md)).
6. **[R10](#r10-detail) Linux.** vm-debian-codex에서 한다. Linux·Mac 지원은 후순위다.

<a id="user-decisions-20261226"></a>**2026-12-26 사용자 결정.** 네 판본 공통 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#user-decisions-20261226)에 있다. 사용자 원문: "1. elecpj LAN 서버가 다른 네트워크 참가자도 받음. 2. 18픽셀 차이 맞추는 건 보류. 3. 일본어 글꼴은 NotoSansJP 를 사용해야 함. 4. 일단 보류." DN에 걸리는 것은 다음과 같다.

- **일본어 글꼴:** NotoSansJP를 사용해야 한다. 적용했다([2.475](docs/dotnet-canon-2475-20261226.md)). 배포 ZIP도 확인했다([2.477](docs/dotnet-canon-2477-20261226.md)).
- **첫 실행 인트로 언어(D14):** 일단 보류다 → [보류 목록](#on-hold).
- **elecpj LAN 서버의 원격 참가자:** elecpj 쪽 작업이다. DN의 현재 동작은 [0.16](#mp-server-ip)에 사실만 적었다.

<a id="user-decisions-20261224"></a>**2026-12-24 사용자 결정(유효한 것).**

- 14차 모딩과 17·18차 향상된 에셋을 착수한다(2.452~2.459에서 끝남).
- **D-ENH-1** 확대 방식은 유닛·건물·GIF가 AI(`realesrgan-x4plus`), 지형과 정보창 초상 셰이프가 MMPX다. **D-ENH-2** 기본값은 꺼짐이다. **D-ENH-3**은 묻지 않아 현행(타이틀 RGB 항상 사용)을 유지한다.
- **R7-03** fort가 없는 캠페인은 안내 창을 띄운다. **D-IME-1** 글자 입력칸이 없으면 한글 입력 상태여도 글자 단축키가 듣게 한다(둘 다 2.451 완료, cpppj와 의도적으로 다름).
- **D-EL-10(elecpj)** 단독 Node 서버는 배포 ZIP과 소스 배포판에 스크립트와 bat/sh 실행기로 넣고 사용자가 설치한 Node.js로 실행한다.
- AI도 스톰파워가 부족하면 생산하지 못하게 막는다. 네 판본 모두 적용한다([DN-AIPROD-1](#ai-production-funds)).
- 고르지 않아 보류로 남은 것: 16차, dotnetpj 조각 회전 버튼(DN-LPRC-4), `TEST02.fort` 교체.

<a id="on-hold"></a>**보류(지시 전에는 하지 않는다).**

- **D14 영어·독일어 외 언어의 첫 실행 인트로:** 2026-12-26 "일단 보류". 원본 CD에는 영어와 독일어 영상만 있어 지금은 cpppj처럼 영상 없이 넘어간다. [공통 D14](LEFT_JOBS.md#d14-intro-language) · [2.472](docs/dotnet-canon-2472-20261225.md)
- **16차 DLSS 4.5·FSR 3.1:** [DN-DLSS-1~3·DN-FSR31-1~2](#dotnet-dlss).
- **D11 조각 회전의 길게 누르기 대체:** [DN-LPRC-4](#long-press-right-click).
- **D8 한국어 글자 선명도:** DN 전체화면의 정수 1배 배율과 cpppj 화면비 맞춤의 차이도 여기서 정한다([0.3](#korean-font-change), [2.389](docs/dotnet-canon-2389-20261223.md)).
- **D4 알려진 버그 12건:** 재현 조건과 올바른 동작을 사용자가 알려 줘야 한다([LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)).
- **개선 AI의 방어·초반 경제 후속:** cpppj [`CP-AIDEF-1`](LEFT_JOBS.md)이 보류라 [DN-AI20-03](#dn-ai20)도 기다린다.
- **제작자용 명령:** [DN-PMAP-5-02](#dn-pmap-5).
- **`assets/game-data/d/TEST02.fort`:** `originals/d`보다 낡았다(2,121바이트 대 5,282바이트, 개발용 시험 맵). 2026-12-24에 고르지 않아 그대로 둔다([2.327](docs/dotnet-canon-2327-20261220.md)).

<a id="user-needed"></a>**사용자 개입이 필요한 항목.**

- **답이 필요한 것.** 정기 전체 회귀를 언제 돌릴지(차례가 되었음, 약 20분 + 빌드, [5절](#regression-next)). 그 밖에 답을 기다리는 결정은 없다.
- **사용자 환경에서 확인할 것.** 배포판 전체화면에서 커서가 보이지 않던 제보는 개발 PC에서 재현하지 못해 게임이 직접 그리도록 바꿨다. 제보한 환경의 확인이 필요하다([2.326](docs/dotnet-canon-2326-20261220.md)).
- **사람이 직접 봐야 하는 확인 → [DN-V5](#verify-bundles).** 자연 승리·완주와 최종 엔딩([DN-END-03](#final-campaign-ending)), 미션 조작([DN-ZIP-03](#user-reports-20261220)·[R6-02](#r6-preports)), 어려움 이상의 개선 AI와 싸우기([DN-AI20-02](#dn-ai20)), 튜토리얼 전체화면·후반([DN-TUT-4b](#tutorial-objective-port)), 스커미시와 LAN 전투의 승패([DN-GMENU-1b](#r6-flow)), 난이도 해금 화면, 전체화면 전환·재실행, 물리 키보드·마우스·터치 길게 누르기, 소리 청취([R4-4 남음 2b](#r4-detail)), 자동 데모 중 Esc 메뉴([2.391](docs/dotnet-canon-2391-20261223.md)), 탐색기 아이콘([0.4](#exe-icon)), 번역 문장 검수([DN-LANG-4](#dotnet-language-expansion)), 다른 DPI·모니터·4K, 향상된 에셋의 육안 판단.
- **다른 PC·OS → [DN-V6](#verify-bundles).**

<a id="verify-bundles"></a>**검증 묶음.** 한 번의 실행에서 함께 확인할 수 있는 남은 검증이다. 체크와 완료 기준은 원래 위치(링크)에 있다. 실행한 결과는 단위 문서에 항목 ID별로 적고 해당 체크를 갱신한다.

| 묶음 | 포함 항목 | 한 번에 할 절차 | 완료 기준 | 선행 조건 |
| --- | --- | --- | --- | --- |
| **DN-V1** 정기 전체 회귀 | 5절 [정기 단일 기준](#regression-next) | 5절 명령을 백그라운드로 1회 실행하고 세 결과 줄과 TRX `<Counters`를 확인한 뒤 5절 한 줄만 갱신 | 실패 0(음향 실장치 2건 미실행은 구분), `%USERPROFILE%\Saved Games\Netstorm` 전후 불변([DN-ISO-1](#dn-iso-1)) | 사용자에게 시점 확인 |
| **DN-V2** 34경로 상태·화면 재수집 | 자율 몫은 [2.476](docs/dotnet-canon-2476-20261226.md)에서 끝났다 | `dotnetpj/tools/l2_compare.py --capture`와 `dotnetpj/tools/l4a_mission_batch.py`를 cpppj 1580 제품으로 돌린다. 앞선 실행은 [2.468](docs/dotnet-canon-2468-20261225.md)에서 끝났다 | 항목의 완료 기준 | DN-CP1577-1-01~03 |
| **DN-V3** 메뉴 경로 진행 | 자율 몫은 [2.465](docs/dotnet-canon-2465-20261225.md)·[2.472](docs/dotnet-canon-2472-20261225.md)에서 끝났다 | 남은 [R6-02](#r6-preports)는 DN-V5에서 본다 | — | — |
| **DN-V4** 로컬 두 참가자 | 자율 몫은 끝났다(2.467·2.472) | 남은 [DN-MP-03-02](#dn-mp-03)는 PC 두 대가 필요해 DN-V6에서 본다 | — | — |
| **DN-V5** 사람 확인(사용자) | [사용자 개입 목록](#user-needed)의 사람 확인 전부 | 배포 ZIP 압축 해제본 하나로 확인 | 사용자 확인 기록 | DN-ZIP-07의 새 ZIP |
| **DN-V6** 다른 OS·하드웨어 | [R10](#r10-detail), PC 두 대의 LAN([DN-MP-03-02](#dn-mp-03)·메타 전투 시작), Windows 11/ARM·4K([3.2](#dotnet-resolution-1280)), [다른 GPU](#dotnet-graphics-api), ARM64·Linux 엔진 DLL([3.1](#dotnet-modding)), 음향 실장치 2건·`DSERR_NODRIVER` | 장치별로 같은 배포본·같은 체크리스트 | 장치별 확인 기록 | 해당 장치(Linux는 예외 호스트에서 자율) |
| **DN-V7** 배포 ZIP 확인(자율) | 이번 몫은 [2.477](docs/dotnet-canon-2477-20261226.md)에서 끝났다. 다음 ZIP에도 같은 절차를 쓴다 | `package-dotnetpj.ps1`로 만든 ZIP을 새 폴더에 풀고 격리 사용자 루트로 `--fixed-frame-ms`·`--ui-script` 없이 띄운다. 조작은 운영체제의 실제 키·마우스 입력(방향키는 확장 키 표시)으로 하고 cpppj ZIP 1580과 나란히 캡처한다 | 각 항목의 완료 기준 | DN-LANG-3-04·DN-CP1577-1-03 |

**재개 시 지킬 경계.** 현재 프레임/TYPE·권한/MissionPost·레벨·공간·피해·Runtime pin과 공유 Player/Core·Surface·Source·Registry는 실제 장치를 쓴다. 장치 결선 위치는 단일 미션 `ClientHostGame.BuildMissionSession`·`LoadOwnedNativeMissionWorld`, LAN 전투 `LoadOwnedNativeBattleWorld`(`ClientHostGame.NativeBattleWorld`)다. 미연결 후크를 무동작이나 임시 표로 통과시키지 않는다(사슬에 없는 가상 표는 조용히 지연값을 돌려주므로 2.337처럼 동작이 빠져도 오류가 나지 않는다). 다른 채팅의 CPP/WB 변경은 DN 커밋에 넣지 않고 보호 원본을 유지하며 push하지 않는다. 단위 스냅샷을 복사할 때는 독립 새 산출물로 이전 DLL 재사용을 막는다([1.642](docs/dotnet-canon-1642-20261204.md)). 보호 원본/CD 1,817파일의 기준은 `extracted/dotnet-1493-protected-baseline.json`이다.

<a id="user-test-scope"></a>**사용자 검사 범위(2026-11-22·2026-12-19 지시).** 포획/희생·특정 적 공격·시나리오 승리는 캠페인 1-1~1-5와 스커미시의 아군 AI(`--test-ally-ai`)로만 재현하고 나머지는 사용자 확인으로 둔다. 완주 시험은 하지 않고 진입을 막는 결함과 진입 뒤 600프레임 무오류만 확인한다(플레이는 사용자). `--test-ally-ai`·`--ui-script` 등 검사 옵션은 일반 실행·메뉴에 노출하지 않는다.

<a id="dn-ai20"></a>**20차 개선 AI(2.447·2.448).** cpppj의 개선 AI(전략 판본 `Improved20`)를 옮겼다. 기존 AI는 그대로이고 어려움/아주 어려움의 적 AI와 `--test-ally-ai`의 로컬·동맹 AI만 개선 전략을 쓴다(데모·편집·LAN/메타는 기존). 코드는 `AiImprovedStrategy.cs`·`AiImprovedDirector.cs`·`HostSession.AiImproved.cs`다. [2.447](docs/dotnet-canon-2447-20261224.md) · [2.448](docs/dotnet-canon-2448-20261224.md) · [CPP 1571](docs/exe/cpp-ai-improved-1571-20261224.md)

- [x] **DN-AI20-01·05 이식과 CPP1572 후속(2.447·2.448).**
- [ ] **DN-AI20-02 [사용자] 어려움·아주 어려움 직접 플레이.** 완료 기준: 일반 실행이나 배포 ZIP에서 개선 AI를 적으로 두고 싸워 본 기록. 자동으로 볼 수 있는 것은 [2.473](docs/dotnet-canon-2473-20261225.md)에서 끝냈다.
- [ ] **DN-AI20-03 [보류] cpppj 후속 조정 반영.** 선행인 cpppj `CP-AIDEF-1`(방어·초반 경제)을 사용자가 2026-12-24에 "나중에 결정"으로 답해 보류했다. 자율로 할 일은 없다. 완료 기준: cpppj 전략이 바뀌면 같은 diff를 `AiImprovedStrategy.cs`·`HostSession.AiImproved.cs`·`AiImprovedStrategyTests.cs`에 반영한다.
- [x] **DN-AI20-04 대응표 잔여.** 완료 기준: `RawCampaignSession.cpp`를 옮긴 `HostSession.AiBrains`·`AiDrops`·`AiDropEvaluation`·`ClientHostGame` 행을 현재 cpp와 대조해 base를 올린다. [DN-PMAP-6-02](#dn-pmap-6)와 같은 파일이라 함께 한다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 네 행의 변경이 모두 DN에 있어 base를 올렸다.

<a id="dn-mp-03"></a>**R11 로컬 멀티플레이.** [공통 근거](docs/dotnet-cpp-lan-followup-20261126.md). 새 ID 중도 참가는 추가하지 않는다(CP1380 사용자 결정). 서버는 동봉한 11.01 `R.exe`이며 LAN 서버 UDP 공유 정책([LEFT_JOBS.md 0.12](LEFT_JOBS.md#lan-udp-reuse))을 따른다. 한 PC 두 번째 프로세스는 `gameServerPort`를 6799·6800이 아닌 값으로 두고 빈 도전 링에는 `passedDiags=1`이 필요하다([사용법](docs/dotnet-server-usage.md)).

- [ ] **DN-MP-03 로그인·입장 안내 구별.** -01 `… is present` 지속은 2.411에서 끝났다.
  - [ ] **DN-MP-03-02 접속 형태별 안내.** 일반 시작과 저장 재접속 안내는 화면으로 구별했다([2.421](docs/dotnet-canon-2421-20261224.md)). 완료 기준: 중앙섬 유/무의 안내를 실제 UI로 본다. 메타 전투 방 옵션에서만 고를 수 있어 PC 두 대가 필요하다(EL-9-88과 같음).
- 완료한 항목:
  - <a id="dn-cp1547-1"></a>DN-CP1547-1 자기 서버 루프백·DN-CP1548-1 검색 진행창(2.405·2.406·2.412)
  - DN-CP1522-1 내용물 Drop 지급 억제(2.376·2.427·2.428), DN-CP1526-1 부분 적재 복구(2.378·2.419), DN-CP1528-1 연결 표 방송(2.378·2.380·2.403), DN-CP1529-1 BYTE HP(2.372·2.418)
  - DN-MP-01·06·09, DN-MP-02 옵션 창·대기실·교차(2.334·2.396~2.404), DN-MP-04 인수/재접속 보존(2.472), DN-MP-05 두 참가자 TCP(2.340~2.398), DN-MP-07 복구 저장(2.264), <a id="dn-mp-08-03"></a>DN-MP-08 재시작·저장 복구(2.398·2.403), DN-MP-11 신전 상승(2.400), DN-MP-12 알려진 멀티 버그 대조(2.435), DN-MP-13 로그인 안내(2.381·2.384), DN-MP-14 포트 점유 종료는 cpppj와 같음(2.409)
  - DN-CP1447-1 compact 지연 복제(2.436)·DN-CP1447-2 메타 그림 삭제(2.265), <a id="dn-cp1456-meta-name"></a>DN-CP1456-1 메타 객체 기본 이름(1.907), <a id="dn-cp1448-territory"></a>DN-CP1448-1 중앙섬 reader(2.046), DN-CP1500-1 메타 정보창(2.393), DN-CP1512-1
  - H-1~H-3 State7·정리·결과의 실제 호출자(1.801·1.873~1.876·2.352·2.393·2.398·2.416·2.417)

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

DN-LPRC-1 설정·Options(1.898), DN-LPRC-2 입력 변환·UI 대상(1.895~1.897), DN-LPRC-3 월드·편집·메타 대상(2.166·2.167·[2.467](docs/dotnet-canon-2467-20261225.md))은 완료다. 판정기는 `LongPressRightClick.cs`, 펌프는 `HostLongPressPump`(`ClientHostGame.LongPress.cs`)다. 터치 실물은 사용자 확인이다. [공통 계약](docs/long-press-right-click-20261206.md)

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
- [ ] **DN-ZIP 배포 ZIP 확인.** DN-ZIP-03이 닫히면 체크한다.
  - [x] **DN-ZIP-01·02·04·05·06.** 여섯 언어 글자([2.446](docs/dotnet-canon-2446-20261224.md), 메뉴는 배포 ZIP·브리핑 등은 개발 빌드, <a id="dn-zip-01-de"></a>독일어 LAN 창 머리글은 2.441), 키·마우스([2.389](docs/dotnet-canon-2389-20261223.md)), 튜토리얼(2.437), 화면 흐름과 설정·저장([2.438](docs/dotnet-canon-2438-20261224.md)).
  - [ ] **DN-ZIP-03 미션 조작(사용자, 2026-12-24 연기).** 완료 기준: 1-1을 일반 실행해 사제 건설·연구·생산·다리·선택/이동·채집·회수를 한 번씩 하고 멈춤·무반응·오류 로그가 없는지 적는다.
  - [x] **DN-ZIP-07 다음 배포 ZIP(자율, [DN-V7](#verify-bundles)).** 마지막 ZIP은 2.472라 2.473의 난이도별 간헐천 수정이 없다. 완료 기준: 새 ZIP의 압축 해제본에서 ① 메뉴로 시작한 미션의 간헐천이 난이도에 따라 4,000/3,000/2,000, ② 여러 AI의 지갑이 음수가 되지 않음(2.450에서 미룬 확인), ③ 동봉 `R.exe`가 빌드에 쓴 cpppj `R.exe`와 같은 SHA-256임을 기록한다. 일본어 글꼴은 DN-LANG-3-05에서 함께 본다. **완료([2.477](docs/dotnet-canon-2477-20261226.md)):** 셋 모두 확인했다.

<a id="next-user-requests-20261220"></a>

### 0.15 2026-12-20~22 추가 요청 — 난이도·일반 굵기·전체 재점검·그래픽 API·생산 비용·AI 자금(구현 완료)

- **1. 난이도(DN-DIFF-1·2, 2.356·2.371·2.473).** [공통 수치·해금 조건](LEFT_JOBS.md#difficulty-system-change) · [CPP1493 계약](docs/difficulty-contract-20261221.md). 기존 `difficulty` 1/2/3을 보존하고 아주 쉬움/아주 어려움은 4/5, 해금 키는 `difficultyVeryEasyUnlocked`·`difficultyVeryHardUnlocked`다. 메뉴로 시작한 미션의 간헐천이 난이도와 상관없이 3,000이던 것은 [2.473](docs/dotnet-canon-2473-20261225.md)에서 고쳤다.
- **2. 한국어·일본어 일반 굵기(DN-FONT-1, 2.357).** `!1101-regular-` 캐시·weight 400. [공통 요구](LEFT_JOBS.md#font-weight-normal)
- **3. 소스·기능 전면 재점검(DN-AUDIT-1~3, 2.358~2.360·2.364).** 도구는 `dotnetpj/tools/audit_dn_inventory.py`·`classify_dn_*.py`다. [2.358](docs/dotnet-audit-2358-20261222.md) · [2.364](docs/dotnet-canon-2364-20261222.md)
- <a id="dotnet-graphics-api"></a>**4. 그래픽 API(DN-GFX-1~8, 2.361~2.369).** Options의 「그래픽 모드」(Vulkan/DirectX 12)를 `options.cfg`의 `graphicsApi`(기본 Vulkan)에 저장하고 바꾸면 다시 실행한다. 초기화에 실패하면 Vulkan → DirectX 12 → OpenGL 순서로 복구하고 안내한다. 확인하지 않은 것: ARM64·다른 GPU·`vulkan-1.dll`이 없는 PC·실행 중 장치 손실·다른 모니터/DPI([DN-V6](#verify-bundles)). [계획](docs/dotnet-graphics-plan-20261222.md) · [2.369](docs/dotnet-canon-2369-20261222.md)
- **5. 생산 비용(DN-COST-1, 2.355·2.365).** Sun disc Thrower 200 SP, Stone Tower 300 SP. 원천은 공통 `assets/game-data/d/sunArcher.type`·`sunBlocker.type`이다. [공통 계약](docs/unit-production-cost-contract-20261221.md)
- <a id="ai-production-funds"></a>**6. AI 생산 자금(DN-AIPROD-1, [2.450](docs/dotnet-canon-2450-20261225.md)).** 2026-12-24 사용자 지시에 따라 모든 AI(테스트 아군·동맹 포함)의 배치와 업그레이드를 지갑 안에서만 하게 했다. cpppj도 [1577](docs/exe/cpp-ai-funds-1577-20261226.md)에서 같은 정책을 넣었다. 두 구현의 세부는 [2.474](docs/dotnet-canon-2474-20261226.md)에서 맞췄다. [네 판본 공통 요구](LEFT_JOBS.md#ai-production-funds)

<a id="mp-server-ip"></a>

### 0.16 멀티플레이어 서버 IP 주소·포트 입력 — 완료(2.439)

LAN 선택 창의 `Connect to Multiplayer Server`(IPv4[:포트], 포트를 생략하면 `rootServerBasePort`, `options.cfg` `multiplayerServerAddress`)와 `Find Multiplayer Server`(UDP 검색)를 cpppj 1561과 같게 넣었다(DN-MPIP-1, [2.439](docs/dotnet-canon-2439-20261224.md)). 공통 등록은 [LEFT_JOBS.md 0.23](LEFT_JOBS.md#mp-server-ip)이다. 남은 것은 실제 인터넷 접속과 원격 전투(환경)다.

**다른 네트워크 상대를 받는 범위(2026-12-26 코드 확인, 실행하지 않음).** 메타 서버 직접 접속은 공인 IPv4로도 나가고, 그 접속으로 이어진 전투는 공인 주소의 상대를 받는다(`LocalTcpTransport.AllowRemotePeers`). **LAN 대기실은 받지 않는다.** 공인 주소를 넣으면 오류 문장을 보이고, 주최할 때 공인 주소의 상대는 거절한다(`LocalNetworkPolicy.IsLanAddress`). cpppj의 LAN 대기실도 같다. 따라서 elecpj가 다른 네트워크 참가자를 받게 되어도 DN은 LAN 대기실로는 그 서버에 들어가지 못한다. DN을 바꾸라는 지시는 없다.

## 1. 단계별 작업과 완료 기준

| 단계 | 현행 상태와 완료 기준 |
| --- | --- |
| R0~R2 기준선·화면 호스트·그리기 | 완료. |
| R3 Gump UI·메뉴 → D1 | 완료. 메뉴 12장면 일치(0.381~0.388), 배포 ZIP의 메뉴 번역 대조(2.370·2.387), 나머지 화면은 개발 빌드(2.446). |
| **R4 월드 세션 조립 → M1** | **7/8 완료, M1 충족.** 남은 것은 소리 출력 확인이다. [R4 체크](#r4-detail) |
| R5 월드 화면·카메라·HUD → D2 | 완료([2.468](docs/dotnet-canon-2468-20261225.md)). [R5](#r5-detail) |
| R6 플레이·규칙·AI·음향 → M2/M3 | 코드는 이었고 cpppj와 진행이 같다(2.471~2.473). 남은 것은 사용자 플레이([DN-ZIP-03](#user-reports-20261220)·[R6-02](#r6-preports))와 M3(1-1·1-2 승리, 2026-12-24 지시로 연기)다. 1-1은 아군 AI로 희생 완료까지 봤다(2.310). |
| R7 미션 전체·Edit·설정·배포 → M4 | 완료. 자연 승리 뒤의 흐름은 사용자 확인이다. [R7](#r7-detail) |
| R8 AGENTS 3~20차 | 16차(보류) 말고는 구현했다. 모드 개발 문서도 배포판에 넣었다([2.478](docs/dotnet-canon-2478-20261226.md)). [요구사항](#dotnet-r8-requirements) |
| R9 출력 프레임 기본/향상 | 구현(2.317·2.322)과 배포 ZIP 저장 확인(2.438)까지 했다. 물리 주사율·육안은 사용자 확인이다. [3.3](#dotnet-output-frame-quality) |
| R10 Linux·Mac | 미착수·후순위. [R10](#r10-detail) |
| R11 로컬 멀티플레이·Outpost | 한 PC에서 할 수 있는 것은 끝났다. 남은 것은 [PC 두 대의 확인](#dn-mp-03)이다. |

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
- [ ] **R6-02 실제 창에서 조작하지 않은 명령(사용자, [DN-V5](#verify-bundles)).** 완료 기준: 적 사제를 든 운반체로 제단을 눌러 오류가 없음을 기록한다. 나머지 조작(Cast/Drop·업그레이드·채집·재충전·비 벌룬·아이스 타워 등)은 2.420~2.434·[2.472](docs/dotnet-canon-2472-20261225.md)·[2.473](docs/dotnet-canon-2473-20261225.md)에서 확인했다. 포획·희생·승리는 [사용자 검사 범위](#user-test-scope)를 따른다.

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

### 1.7 R10 Linux·Mac(후순위)

두 OS 모두 `$HOME/.netstorm/` 아래 `Saves/`·`CustomMaps/`·`logs/`를 쓴다. FSR·시작 로딩 글자·Smacker 디코더·글꼴의 GDI 경로는 지금 Windows 전용이다. Linux는 vm-debian-codex에서 자율로 할 수 있다.

- [ ] **R10 Linux·Mac.** 아래 다섯이 닫히면 체크한다.
  - [ ] **R10-01 Linux 빌드·게시.** 완료 기준: x86-64 게시본에 필요한 네이티브 라이브러리(SDL2·OpenAL·Vulkan·모드 엔진)의 목록과 준비 방법을 기록하고 실행 파일이 뜬다.
  - [ ] **R10-02 Linux 화면·입력·소리.** 완료 기준: Vulkan 출력으로 메인 메뉴 → 1-1 진입 600프레임이 오류 없이 돈다.
  - [ ] **R10-03 Linux 파일 장치.** 완료 기준: 저장 경로·권한·원자 저장·읽기 전용 설치 폴더·이름 정규화·대소문자 경로를 확인한다.
  - [ ] **R10-04 Windows 전용 장치의 대체.** 완료 기준: FSR·로딩 글자·Smacker·일본어 글꼴 각각의 대체 방법이나 빠지는 기능을 정해 적용한다.
  - [ ] **R10-05 Apple Silicon Mac(장비 필요).** 완료 기준: Vulkan 호환 계층의 도입 가능성과 재배포 조건을 조사하고 실제 장비에서 실행한다.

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

## 3. AGENTS 3~20차 — R8 반영 범위

AGENTS.md의 현행 문구(2026-12-24 `edb9a3811`)와 이후 사용자 결정을 따른다. 2026-12-22~24의 변경(17·18차, MCP 둘째 이유, 소스 배포, NetstormHQ 삭제, 3차 적용, 20차 추가)은 모두 등록해 구현했다. "확인한 형태"의 뜻은 [확인 범위 표](#verify-scope)를 따른다.

| 차수 | 구현과 확인한 형태 | 남은 일 |
| --- | --- | --- |
| 3 멀티플레이(IP·포트 입력) | LAN 대기실·메타·인수/재접속·교차 접속, 원격 서버 직접 접속(2.439) | 실제 인터넷 접속·PC 두 대(환경) |
| 4 로컬 MCP·와이드 | 와이드(2.321), MCP 서버·배치 가능 좌표·소리 녹화(DN-MCP-01~04, 2.424~2.426). [사용법](docs/exe/dn-mcp-server-2424-20261224.md) | — |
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
| 16 DLSS 4.5·FSR 3.1(DN 전용) | 검토·적용 미착수, 보류 | [3.5](#dotnet-dlss) |
| 17 이미지 업스케일링 도구(DN 전용) | `dotnetpj/tools/nsupscale`(2.382~2.386), [사용법](docs/dotnet-upscale-usage.md) | — |
| 18 향상된 에셋(DN·elecpj) | 표시층·묶음·옵션·배포(2.452·2.453) | 승리 그림 대조(완주 확인 때), elecpj는 [EL-14](LEFT_JOBS.webpj.md#el-14) |
| 20 개선된 컴퓨터 AI | 구현(2.447·2.448)과 cpppj 대조(2.473) | [DN-AI20-02~04](#dn-ai20) |
| DN 그래픽 API(차수 밖) | Vulkan 기본·DirectX 12 선택·OpenGL 복구(2.366~2.369) | [DN-V6](#verify-bundles) |

- <a id="dn-hq-text"></a>**NetstormHQ 삭제와 기술지원 주소(DN-HQ-1, [2.401](docs/dotnet-canon-2401-20261223.md)).** 원본·공통 번역 파일은 바꾸지 않고 읽을 때 바꾼다(`RetiredSiteText`). 도움말·마지막 팁·진단 경고는 여섯 언어로 확인했다(2.401·2.440 뒤, 일부는 시험으로만). 절이 파일 끝에 오는 경계는 2.475에서 맞췄다.
- <a id="dist-scripts-20261223"></a>**소스코드 배포판(DN-SRCPKG-1, [2.395](docs/dotnet-canon-2395-20261223.md)).** `dotnetpj/package-source-dotnetpj.bat`·`.sh`. 새 빌드 입력이 생기면 `dotnetpj/source-package.list`에 더한다. 네 판본을 함께 담는 루트 `package-source.bat`와는 별개다.
- **공통으로 들어간 것.** `Netstorm.exe` 이름·아이콘·배포 스크립트, 11.01·Credits 3항목·HJOW/AI 크레딧과 카피라이트(0.150·0.342), 폐기된 클라이언트 유효성 검사 비활성과 외부 접속 문서화(0.151), 도움말의 웹 링크는 브라우저를 열지 않음(2.314), `R.exe` 사용법(2.350). 새 소비자가 생기면 외부 접속 목록을 갱신한다. [배포 스크립트](dotnetpj/package-dotnetpj.ps1) · [서버 사용법](docs/dotnet-server-usage.md) · [외부 접속](docs/dotnet-external-endpoints-20261103.md)

<a id="dotnet-modding"></a>

### 3.1 14차 모딩 — QuickJS + 공통 모드 API(완료, 2.454~2.459)

2026-11-23 사용자 결정에 따라 QuickJS(quickjs-ng 0.18.0)를 탑재하고 webpj의 이름 체계를 따르는 [공통 API v0](docs/netstorm-common-mod-api-v0-20261128.md)를 제공한다. 게임 로직은 C#을 유지하고 webpj 내부 모듈은 노출하지 않는다. 고정 JS 수학(`stdlib-fdlibm-js-v0`)을 쓰며 float32나 오차 허용으로 대신하지 않는다. MOD-1~MOD-5c의 완료 기준과 근거는 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473) 3.1절과 단위 문서에 있다([2.454](docs/dotnet-canon-2454-20261225.md)·[2.455](docs/dotnet-canon-2455-20261225.md)·[2.456](docs/dotnet-canon-2456-20261225.md)·[2.457](docs/dotnet-canon-2457-20261225.md)·[2.458](docs/dotnet-canon-2458-20261225.md)·[2.459](docs/dotnet-canon-2459-20261225.md)). [이식 계획](docs/dotnet-modding-port-plan-20261130.md) · 제작자 안내 [한국어](docs/modding/mod-development.ko.md)·[English](docs/modding/mod-development.en.md) · [WB 모딩 API](LEFT_JOBS.webpj.md#modding-api) · [cpppj](LEFT_JOBS.md#cpp-modding)

남은 것은 Windows ARM64와 Linux용 엔진 DLL(후순위, [DN-V6](#verify-bundles)·[R10-01](#r10-detail))이다.

<a id="dotnet-moddev"></a>
- [x] **DN-MODDEV-1 모드 개발 문서를 배포판에 넣기(2026-12-26 AGENTS `a306783b0`).** 문서 세트 `moddev`는 네 판본 공통이며 [CM-DOC-1](LEFT_JOBS.md#docs-moddev-helps)에서 만든다. 완료 기준: `package-dotnetpj.ps1`의 ZIP에 `moddev`의 md판과 html판(한국어·영어·일본어, 튜토리얼과 API)이 들어가고, 압축 해제본에서 문서 사이의 링크와 그림이 열리며, `README.txt`의 안내가 새 위치를 가리킨다. 지금 ZIP에는 `docs/modding/mod-development.ko.md`·`.en.md`만 있다. 선행: CM-DOC-1.
  공통 문서 선행은 CP1581~1582에서 완료했다: [오프라인 색인](moddev/index.html), 세 언어 튜토리얼/API의 md·html, 세 예제와 계약 사본이 있다. **완료([2.478](docs/dotnet-canon-2478-20261226.md)).** 배포 ZIP과 소스 배포판에 폴더째 넣었고, 압축 해제본에서 링크 120개와 세 예제의 실제 동작을 확인했다. 배포판의 옛 `docs/modding`은 뺐다.

<a id="dotnet-resolution-1280"></a>

### 3.2 4·8차 해상도 — 1280 기본 상한과 FSR 출력(완료, 물리 화면 확인 남음)

DN-RES-1 표시/논리 크기 분리·DN-RES-2 실제 FSR 장치(`OpenGlFsrPresenter`, AMD EASU→RCAS)·DN-RES-3 메뉴와 실제 변경(`SETSIZE`)은 2.321, DN-RES-4 조합 검증은 2.322에서 닫았다(개발 빌드). 2.362·2.368부터 FSR·AA는 선택한 그래픽 API(Vulkan/DirectX 12, 복구 시 OpenGL)의 셰이더로 그리며, 새 배포 ZIP의 해상도 19종을 실제 시계로 확인했다(2.363 DirectX 12·2.369 Vulkan). 기본 7행, 장치 준비에 성공하면 FSR 12행(1920·2560·3840 폭 × 네 화면비, 입력은 같은 화면비의 1280)을 더한다. 준비에 실패하거나 `NETSTORM_NO_GPU=1`이면 7행만 보이고 큰 저장값은 1280으로 복구한다. 논리 크기가 달라지는 변경은 메인 메뉴에서 저장 뒤 다시 실행하고 미션 중에는 안내만 한다. 저장·재실행 유지는 배포 ZIP에서 확인했다(2.438). 물리 모니터·4K·Windows 11/ARM은 [DN-V5·V6](#verify-bundles)다. [공통 정책](docs/resolution-policy-1280-20261128.md) · [2.321](docs/dotnet-canon-2321-20261219.md) · [2.322](docs/dotnet-canon-2322-20261219.md)

<a id="dotnet-output-frame-quality"></a>

### 3.3 R9 출력 프레임 — 기본/향상(완료, 육안 확인 남음)

DN-FR-1 설정(`frameQuality`)·DN-FR-2 논리/표시 분리(같은 입력의 1-1 600프레임 상태·논리 화면 일치)는 2.317, DN-FR-3 영상/장면 이력·즉시 출력과 DN-FR-4 조합 검증은 2.322에서 닫았다. 논리 프레임은 75로 고정이고 향상은 완성 화면의 중간 그림을 만들어 두 번 표시한다(`FrameInterpolation`·`ClientHostGame.FrameOutput.cs`). 하드웨어 커서는 보간 그림에 합성하지 않는다(cpppj는 합성). 큰 화면의 빠른 이동에서는 향상의 표시 주기가 늦어질 수 있다(2.322 측정표). [공통 계약](LEFT_JOBS.md#output-frame-quality) · [2.317](docs/dotnet-canon-2317-20261219.md)

<a id="dotnet-language-expansion"></a>

### 3.4 13차 언어 확장 — 문장 검수 남음

공통 자료 `assets/lang/`를 그대로 쓰고 별도 번역을 만들지 않는다. DN-LANG-1 자료 대응(2.316)과 DN-LANG-2 여섯 언어의 화면 적용(2.387·[2.446](docs/dotnet-canon-2446-20261224.md))은 완료다. [공통 계획](LEFT_JOBS.md#language-expansion) · [공통 1506~1508 번역](docs/cpp-recent-changes-handoff-20261221.md#runtime)

**DN-LANG-3의 결정과 지금 상태.** 2026-12-26 사용자 결정: 일본어 글꼴은 NotoSansJP를 사용해야 한다([공통 문단](LEFT_JOBS.md#japanese-font)). 2.475에서 적용해 [2.387](docs/dotnet-canon-2387-20261223.md)에 적은 cpppj와의 글자 크기 차이가 없어졌다. 작업 전에 코드를 읽어 확인한 사실은 다음과 같다.

- DN은 언어와 상관없이 갈무리11을 확장 글꼴로 넣는다(`ClientHostGame.Language.cs`의 `ApplyExtendedFontForLanguage`). 글자는 `EmbeddedBitmapFont`가 비트맵 표(EBLC)에서만 읽고, 전진폭은 `가`(U+AC00)로 정한다(`BitmapFont.cs`의 `ExtendedGlyph`·`ExtendedAdvance`).
- `fonts/NotoSansJP-VariableFont_wght.ttf`는 비트맵 표가 없는 윤곽선 가변 글꼴이다. 굵기 축은 최소 100·기본 100·최대 900이라 그냥 읽으면 가장 가는 글자가 나온다.
- cpppj는 `fonts/`의 `NotoSansJP*.ttf`를 GDI에 등록해 굵기 400으로 그리고, 전진폭은 `あ`(U+3042)로 정하며, `×`(U+00D7)도 이 글꼴로 그린다(`ClientMain.cpp`·`KoreanResources.cpp`의 `FindJapaneseFontFile`·`BitmapFont.cpp`).

- [x] **DN-LANG-3 일본어 글꼴 Noto Sans JP.** 아래 다섯이 모두 끝났다.
  - [x] **DN-LANG-3-01 설계.** 정할 것: ① 굵기 400을 고르는 방법 ② 글리프를 만드는 방법(Windows는 cpppj와 같은 GDI가 후보, Linux·Mac은 R10-04, 새 NuGet 패키지가 필요하면 사용자에게 먼저 묻는다) ③ 글꼴과 라이선스 파일의 배치 ④ 파일이 없거나 읽지 못할 때의 대체(갈무리11 또는 종전 경로) ⑤ 비교할 화면. 완료 기준: 다섯 가지를 단위 문서에 정하고, 시험으로 굵기 400의 글자가 100과 다르게 나옴을 보인다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 다섯 가지를 단위 문서에 정했다.
  - [x] **DN-LANG-3-02 게임 글자 연결.** 완료 기준: 일본어에서만 Noto를 쓰고, 전진폭 기준 글자·`×`·언어를 바꿀 때의 글꼴 캐시 초기화가 cpppj와 같으며, 한국어와 영어 화면은 바뀌지 않는다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 메뉴·캠페인·도움말이 cpppj와 화소까지 같다. `×`만 cpppj처럼 모든 언어에서 외부 글꼴을 쓴다.
  - [x] **DN-LANG-3-03 배치와 고지.** 완료 기준: 게시본·배포 ZIP(`Netstorm.Game.csproj`·`package-dotnetpj.ps1`)·소스 배포(`dotnetpj/source-package.list`)의 `fonts/`에 글꼴과 `NotoSansJP-License.txt`가 들어가고 고지 문구가 있다. 실행 파일에는 넣지 않는다. 글꼴 파일을 지운 사본도 정한 대체로 정상 종료한다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 목록과 고지를 넣고 파일을 지운 사본의 정상 종료를 확인했다. 실제 ZIP에 들어갔는지는 -05에서 본다.
  - [x] **DN-LANG-3-04 로딩 화면의 일본어.** 완료 기준: 시작 로딩과 Edit 로딩의 일본어 문구가 cpppj 1579처럼 Noto Sans JP 굵기 400으로 나온다(지금은 Arial, `ClientHostGame.LoadingScreen.cs`). **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 시작 로딩을 cpppj 1579 화면과 견주었다. Edit 로딩은 같은 게임 글꼴을 쓰지만 화면으로 보지 않았으니 -05에서 함께 본다.
  - [x] **DN-LANG-3-05 배포 ZIP 대조([DN-V7](#verify-bundles)).** 완료 기준: cpppj ZIP 1580과 나란히 메뉴·도움말·입력창·브리핑·게임 중 메뉴·로딩을 캡처해 잘린 글자가 없고, 남은 차이를 목록으로 적는다. **완료([2.477](docs/dotnet-canon-2477-20261226.md)):** 잘린 글자가 없고 남은 차이를 적었다. 도움말 창의 글자색·테두리와 옵션의 서버 진단 체크를 고쳤다.
- [ ] **DN-LANG-4 사람 문장 검수(사용자).** 완료 기준: 5개 번역 언어의 검수 결과를 반영한다. LAN 전용 문구 27개의 4개 언어 번역(E2807)은 공통 자료에 있다.

<a id="dotnet-dlss"></a>

### 3.5 16차 DLSS 4.5·FSR 3.1 도입 검토 및 가능 시 적용 — 보류(착수 지시 대기)

**기준.** AGENTS.md dotnetpj 16차의 최신 문구(`8737b7835`·`fd46f9e00`·`d8598ed8a`)에 따라 **DLSS 4.5와 FSR 3.1을 각각 도입 검토하고 가능하면 적용**한다. 참고 자료는 [NVIDIA DLSS](https://github.com/NVIDIA/DLSS)와 [AMD FidelityFX SDK](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK)다. 도입이 가능하면 메인 메뉴 Options에 "업스케일링 방법"(FSR/DLSS, 기본 FSR)을 추가하고 업스케일링이 동작하는 1280 초과 해상도에서 선택한 방식을 적용한다. DLSS 프레임 보간은 쓰지 않으며 DLSS를 쓸 수 없는 환경에서는 항목 자체를 숨기고 FSR을 기본 선택한다. **그래픽 모드(Vulkan/DirectX 12) 선택과는 별도**이며, 선택한 API의 실제 지원 여부로 업스케일러 지원도 재판정한다. 8차 FSR 1.0 구현을 FSR 3.1 완료로 세지 않는다. dotnetpj 전용·후순위 요구이고 2026-12-01의 별도 착수 지시 대기를 유지한다. 검토·구현은 아직 하지 않았다([계획](docs/dotnet-graphics-plan-20261222.md)). 선행인 DN-GFX-4~8(Vulkan·DirectX 12 출력)은 2.369에서 끝났다.

- [ ] **DN-DLSS-1 도입 가능성 검토.** [DN-GFX-4~8](#dotnet-graphics-api)의 Vulkan 우선·DX12 통합 결과와 DLSS 4.5 SDK의 API별 GPU/드라이버 요구·라이선스/재배포 조건, 현재 8비트 합성 화면이 필요한 입력 자료를 제공할 수 있는지 대조한다. 완료 기준: API별 도입 가능/불가와 근거를 기록하고 불가면 보고 후 DLSS 구현을 진행하지 않는다. DLSS 판정이 FSR 3.1의 별도 판정을 대신하지 않는다.
- [ ] **DN-FSR31-1 FSR 3.1 도입 가능성 검토.** FidelityFX SDK의 Vulkan/DX12별 지원 조건·라이선스/재배포·모션 벡터/깊이/시간 정보 등 필요한 입력과 현재 렌더러의 제공 가능성을 조사한다. 완료 기준: API별 가능/불가·자료 확보 방안·FSR 1.0 호환/대체 정책을 기록함. 프레임 생성은 이번 계획에 포함하지 않는다.
- [ ] **DN-FSR31-2 FSR 3.1 적용·검증·배포.** 가능 판정 뒤 실제 업스케일링 출력을 연결한다. 완료 기준: API/GPU별 출력·해상도/화면비·FSR 기본 선택·저장/재실행·기존 FSR 1.0 경로와의 관계·배포 파일/고지를 확인함. 불가 판정이면 근거와 FSR 1.0 유지 범위를 기록하고 구현 완료로 세지 않는다.
- [ ] **DN-DLSS-2 업스케일링 방법 선택.** 도입 가능한 FSR 출력과 같은 경계에 DLSS를 붙이고 Options "업스케일링 방법"(FSR 기본)·저장/재실행·1280 초과에서만 동작·DLSS 프레임 보간 미사용·DLSS 미지원 환경 항목 전체 숨김·FSR 기본 선택을 연결한다. 완료 기준: 선택한 그래픽 API별 지원/미지원 환경에서 노출·선택·저장 복구가 계약대로 동작하고 그래픽 모드 선택과 독립적으로 유지됨.
- [ ] **DN-DLSS-3 검증·배포.** 완료 기준: 실제 GPU의 API별 출력·레터박스·입력 역변환·resize/수명 확인, 배포 ZIP의 DLSS 런타임/라이선스 고지, 인계·로컬 커밋. FSR 3.1 결과는 DN-FSR31-2에 별도로 기록하며 물리 GPU 확인은 사용자 확인으로 남긴다.

<a id="dotnet-asset-upscaling"></a>

### 3.6 17차 업스케일링 도구·18차 향상된 에셋 — 완료(2.382~2.386·2.452·2.453)

도구 `dotnetpj/tools/nsupscale`(DN-UPTOOL-1~5)로 만든 두 배 크기 묶음 `assets/enhanced/pack-2x`(57 MB)를 배포하고, Options **「향상된 에셋 사용」**(키 `enhancedAssets`, 기본 꺼짐)으로 고른다(DN-ENH-1~5). 도구와 AI 모델은 게임 배포 ZIP에 넣지 않는다. elecpj는 같은 묶음과 키를 쓰고 webpj에는 없다. 논리 8비트 화면은 그대로이고 표시용 두 배 층만 바뀌므로 차이는 표시가 논리보다 클 때 보인다. 건설 중·연소 그림은 그동안 원본 크기다. 남은 것은 승리 그림의 실제 창 대조와 다른 GPU·4K 육안(사용자)이다. [계획](docs/enhanced-assets-plan-20261222.md) · [설계](docs/enhanced-assets-design-20261222.md) · [2.452](docs/dotnet-canon-2452-20261225.md) · [2.453](docs/dotnet-canon-2453-20261225.md) · [자산 기록](assets/enhanced/README.md)

<a id="resync-scope"></a><a id="cpppj-requests"></a><a id="dotnet-inventory"></a>

## 4. cpppj 동기화와 이식 목록

- **현행 기준(2026-12-26).** cpppj 개발 제품 1579/11.01, 최신 ZIP 1580(`Netstorm.exe` SHA-256 `bdab56b2…`, `R.exe` `f61c0d03…`, [1580](docs/testing/cpp-resume-final-1580-20261226.md)). DN의 마지막 L2 비교는 그 앞의 cpppj 빌드(`bd75881b…`, 2.468)를 썼다. DN 이식 기준 1323/오라클 1322는 임의로 올리지 않는다. 커밋된 cpppj 소스와 해당 검사를 실제 소비자 단위로 대조한 뒤에만 PORT_MAP base를 올리고, 새 base는 대조한 파일의 마지막 변경 커밋(40자)으로 한다.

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

- [x] **DN-CP1577-1 AI 자금 규칙을 cpppj 1577과 맞추기.** 같은 것: 배치 직전 비용 확인, 업그레이드 수신 때 한 번만 차감하고 중복 수신은 무시, 완료 때 다시 빼지 않음, 로컬 AI의 표시 SP 맞춤에서 다시 빼지 않음. [cpppj 1577](docs/exe/cpp-ai-funds-1577-20261226.md) · [2.450](docs/dotnet-canon-2450-20261225.md)
  - [x] **DN-CP1577-1-01 업그레이드 시작 조건.** DN은 옛 고정값(지갑 > 1,199)을 남긴 채 실제 비용도 본다(`RawAiFactoryProduction.cs`). 그래서 비용 800이나 1,000인 시설도 1,200 이상이 있어야 업그레이드를 시작한다. 완료 기준: cpppj처럼 실제 비용만 보고, 비용 −1/0/+1 경계 시험이 있다. **완료([2.474](docs/dotnet-canon-2474-20261226.md)):** 실제 비용만 본다.
  - [x] **DN-CP1577-1-02 특수 수집자의 사전 확인.** cpppj는 자금이 모자라면 난수·자리 찾기·통지 전에 끝낸다. DN은 자리 찾기를 다 한 뒤 배치만 거절하고 통지와 소리는 그대로 낸다(`RawAiCollectors`). 완료 기준: 자금 부족 때 난수 소비·통지·소리가 0이다. **완료([2.474](docs/dotnet-canon-2474-20261226.md)):** 난수를 쓰기 전에 끝난다.
  - [x] **DN-CP1577-1-03 나머지 차이 판정.** 데모에서 관문을 끄는 것(cpppj는 예외 없음), 업그레이드 거절 때 되돌리는 큐, 소유자·본체 일치와 음수 비용 확인, 요청을 보내기 전 확인. 완료 기준: 넷을 각각 맞추거나 의도적 차이의 이유를 [2.1](#dn-intended-diff)에 적는다. **완료([2.474](docs/dotnet-canon-2474-20261226.md)):** 넷 모두 cpppj와 같게 했다. 의도적 차이는 없다.
  - [x] **DN-CP1577-1-04 관문을 켠 재비교([DN-V2](#verify-bundles)).** 완료 기준: cpppj 1580 제품과 미션 경로 4,000프레임, 전에 갈렸던 `bc6mows76`, 개선 AI의 1-1~1-5를 AI 자금 관문을 켠 채 비교해 차이 0이거나 남은 차이의 원인을 적는다. **완료([2.476](docs/dotnet-canon-2476-20261226.md)):** 객체·난수·SP·장부 차이 0. 움직이기 전 AI의 SP가 미리 채워지던 결함을 찾아 고쳤다.
- [x] **DN-CP1579-1 cpppj 1579의 로딩 글꼴과 지원 문구.** 일본어 로딩 문구는 DN-LANG-3-04가 맡는다. [cpppj 1579](docs/exe/cpp-ui-followups-1579-20261226.md) **완료([2.475](docs/dotnet-canon-2475-20261226.md)).**
  - [x] **DN-CP1579-1-01 한국어 로딩 문구를 갈무리11로.** DN은 모든 언어를 Arial로 그린다(글자는 깨지지 않는다). 완료 기준: 한국어 로딩 문구가 외부 갈무리11로 나오고, 글꼴 파일이 없으면 종전 경로로 정상 표시된다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 화면이 cpppj와 화소까지 같다.
  - [x] **DN-CP1579-1-02 마지막 절의 지원 문구.** `RetiredSiteText.TechSupport`는 뒤에 다른 절이 있어야만 바꾼다. 지금 배포하는 번역 다섯 개에는 모두 뒤 절이 있어 화면에는 영향이 없다. 완료 기준: `[TechSupport]`가 파일의 마지막 절이거나 본문이 비어도 바꾸는 시험이 통과한다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** LF·CRLF 다섯 경계 시험이 통과한다.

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
| 1563 메타 전투 시작 경합 | 2.443(단위 시험). 실제 두 클라이언트 시작은 PC 두 대가 필요하다([DN-V6](#verify-bundles)) |
| 1564·1565 LAN 희생·경고 공장 / 1566 메시지 12~15 | 2.442·2.444·[2.460](docs/dotnet-canon-2460-20261225.md) / 2.442 |
| 1568 감사 / 1569~1572 개선 AI | 옮길 것 없음 / 2.447·2.448 |

`sh3_n_2`·`tnron51` 시작 섬 후보(2.320)는 cpppj에도 있는 공통 문제다.

### 4.3 이식 대응표(`dotnetpj/PORT_MAP.tsv`)

- **재집계(2026-12-26, 제품 2.473).** 자료 3,516행(port 2,454·L1 674·session 388), 고유 base 959개가 모두 커밋이다. base 뒤에 cpppj가 바뀐 행은 847행/201파일이다(2026-12-23에는 769행/177파일). 큰 파일은 `RawCampaignSession.cpp` 189행·`ClientMain.cpp` 72행·`UberGump.cpp` 49행이다. 이 수는 "다시 볼 후보"이며 결함 수가 아니다. 해당 소비자를 옮길 때 대조하고 base를 올린다.
- [x] <a id="dn-pmap-6"></a>**DN-PMAP-6 2.405~2.473 대응표 보완(2026-12-26 정리에서 발견).** [행 등록 규칙](#port-map-registration)을 따른다.
  - [x] **DN-PMAP-6-01 행이 없는 새 C# 27파일.** 주석에 cpppj를 옮겼다고 적은 것은 `HostSession.BattleResourceFrame.cs`·`HostSession.Smoke.cs`·`ClientHostGame.BattleResources.cs`·`ClientHostGame.LanMods.cs`·`ClientHostGame.SacrificeMenu.cs`·`ClientHostGame.ServerMenu.cs`·`ClientHostGame.Mcp.cs`와 `Modding/`의 `ModFilePicker.cs`·`ModText.cs`·`ScriptSelfCheck.cs`다. 나머지 17개(향상된 에셋 표시 6·묶음 4, `HostSession.CursorProbe`·`HostSession.TestCarrier`·`StartupPathLimit`·`MissingFortNotice`·`ClientHostGame.InputMethod`·`SessionJournal`·`WindowsInputMethod`)는 DN 전용으로 보인다. 완료 기준: 옮긴 파일은 행을 더하고 DN 전용은 이유를 단위 문서에 적으며 `CppPortMapTests`가 통과한다. **완료([2.475](docs/dotnet-canon-2475-20261226.md)):** 10파일에 12행을 더했고 나머지는 DN 전용이라 이유를 적었다.
  - [x] **DN-PMAP-6-02 cpppj 1576~1580으로 새로 낡은 30행.** `RawDaisDeletion.cpp` 5, `RawCampaignCarrierInput.inc` 4, AI 자금 관련 파일 등이다. 완료 기준: DN-CP1577-1·DN-CP1579-1을 고칠 때 함께 대조해 base를 올린다. **완료([2.474](docs/dotnet-canon-2474-20261226.md)):** 29행을 대조해 올렸다. 로딩 화면 행은 2.475에서 올렸다.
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
- **검사 명령.** `dotnet build dotnetpj/Netstorm.sln -c Release`, `dotnet test dotnetpj/Netstorm.sln -c Release`, `python -X utf8 dotnetpj/tools/cpp_sync.py`를 쓴다. fixture는 사본 없이 한 소비자 프로젝트에 링크하고 `cpp_sync.py --update --add`로 매니페스트에 등록한다. 정기 전체(약 16분 + 빌드)는 도구 포그라운드 제한(600초)을 넘으므로 Git Bash에서 `dotnet test dotnetpj/Netstorm.sln -c Release --artifacts-path extracted/dotnet-NNNN-full-artifacts -m:1 -p:UseSharedCompilation=false --logger "trx;LogFilePrefix=dotnet-NNNN-full" > extracted/dotnet-NNNN-full.log 2>&1`을 백그라운드로 실행하고 Assets·Core·Client 세 결과 줄을 확인한다. 실행 중에는 소스를 바꾸지 않는다(2.242 실패 전례). [L2 도구](docs/dotnet-l2-batch-20261114.md) · [L4a 도구](dotnetpj/tools/l4a_compare.ps1) · [덤프 형식](docs/exe/cpp-session-state-dump-20261109.md)
- **검사 전용 실행 옵션.** `--fixed-frame-ms`·`--fixed-unix-seconds`·`--frames`·`--ui-script`(`script-command` 포함, 2.284)·`--ui-report`·`--mute-audio`·`--test-ally-ai`(2.311)·`--test-start-sp`(2.365)·`--test-peer-port`(2.384)·`--ui-follow`(2.393, 실행 중 계속 읽는 자동 입력, 2.404부터 객체 메뉴 행 `#row:N`)·`--log-crash-test`. 그래픽 진단 환경 변수는 `NETSTORM_GFX_DIAG=1`·`NETSTORM_GFX_FAIL=vulkan,directx12`(2.368)다. 한 PC에서 두 클라이언트를 띄우는 제약은 [서버 사용법](docs/dotnet-server-usage.md)에 있다.
- <a id="regression-next"></a>**정기 회귀 단일 기준(이 줄만 갱신).** 마지막 실행은 **2.471**(`98d31bd07`, 2026-12-25 HJOW-Athlon, 합계 **11,664·실패 1**. 낡은 시험 `CommonPostDestroyRoutesViaEmit`이라 고치고 그 클래스만 다시 돌려 통과, 음향 하드웨어 2건 미실행, [2.472](docs/dotnet-canon-2472-20261225.md)). 실패 없이 끝난 마지막 실행은 2.463(11,601)이다. 주기는 4단위이고 다음은 **2.475 뒤**다. 앞선 실행의 수치는 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473) 5절에 있다.
- <a id="dn-iso-1"></a>**시험의 사용자 폴더 격리(DN-ISO-1, 2.195 완료).** Client 시험은 `TestUserDataDefaults`가 `NETSTORM_USER_DATA`가 비었을 때만 임시 폴더로 고정하고, 사용자 데이터를 쓰는 하네스는 `EditorTempRoot(isolateUserData: true)`를 쓴다. 새 시험도 실제 `%USERPROFILE%\Saved Games\Netstorm`에 쓰지 않게 하고 정기 회귀마다 전후 불변을 확인한다. [2.195](docs/dotnet-canon-2195-20261216.md)
- <a id="port-map-registration"></a>**새 C# 파일의 PORT_MAP 행 등록(2026-12-08 사용자 결정).** cpppj 코드를 옮긴 새 C# 파일을 만들면 같은 단위에서 그 파일이 옮긴 cpppj 원본(.cpp/.h)마다 `dotnetpj/PORT_MAP.tsv`에 `cpp`·`C#`·`base`·`상태` 행을 반드시 등록한다. 같은 cpp가 다른 C# 파일 행으로 이미 있어도 "기존 행 공유"로 대신하지 않는다. `cpp_sync.py --ports`는 cpppj가 바뀐 뒤 다시 대조할 대상을 C# 파일 단위로 알려 주므로, 행이 없는 파일은 cpppj 수정이 있어도 그 경고에서 빠진다(예: `ClientHostGame.MetaPick.cs`가 옮긴 `ClientMetaPointerInput.cpp`의 `Pick`). base는 실제로 대조한 cpp의 마지막 변경 커밋 40자(`git log -1 --format=%H -- <cpp>`)로 하고 floor나 그보다 앞선 커밋을 쓰지 않는다. 표가 정렬돼 있지 않아 `--ports-add`(표 전체 재정렬)는 쓰지 않고 파일 끝에 LF로 덧붙인다. 커밋 전 `dotnet test dotnetpj/tests/Netstorm.Core.Tests -c Release --filter FullyQualifiedName~CppPortMapTests`를 통과시키고, 단위 문서의 PORT_MAP 항목에 추가한 행을 적는다. cpppj 코드를 옮기지 않은 순수 DN 기반 파일은 행이 필요 없으며 그 이유를 단위 문서에 적는다.
- **착수·보호·커밋.** AGENTS.md·해당 인계·git status/log를 확인하고 자기 파일만 `YYYYMMDD-NN DN 요약`으로 로컬 커밋한다(번호는 그날 전체 최대+1). push하지 않는다. AGENTS·원본/CD·README 개요·기존 fixture와 다른 채팅 변경을 보호한다. 새 코드/문서는 UTF-8, 코드 주석은 AGENTS 범위의 설명/사용법을 한국어로 쓴다.
- **이 문서를 갱신하는 법.** 머리 표·자율 순서·남은 체크·정기 회귀 줄만 고친다. **단위가 끝날 때마다 머리에 문단을 덧붙이지 말고** 해당 항목의 완료/남음을 고친다. 끝난 세부는 한 줄로 줄이고 이식 묶음 표의 마지막 행 범위를 넓힌다. 다른 판본이 DN 항목을 더할 때도 해당 절의 체크 목록에 넣는다. 체크 목록은 상위 → 작업 항목 두 단계와 설명 한 단계까지이고, 새 항목은 `<상위 ID>-NN`으로 적되 이미 쓴 ID인지 먼저 찾는다. 정리할 때 원문 전문을 old에 보관하고 `git ls-files --eol`로 줄바꿈을 실측한다(2026-12-26: 본문은 저장소·작업 트리 LF, old는 저장소 LF·작업 트리 CRLF).

<a id="regression-audit-0640"></a><a id="dotnet-done-index"></a><a id="dotnet-unit-records"></a><a id="dotnet-archive-log"></a>

## 6. 완료 기록과 보관

**2026-12-26 문서 정리(제품 2.473·cpppj 1580 기준, 사용자 요청).** 정리 직전 전문을 [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473)에 보존했다. 문서만 고쳤고 제품 변경·빌드·게임 실행·회귀는 없다.

- **결정 기록.** 일본어 글꼴(DN-LANG-3을 결정 대기에서 자율 작업으로 바꾸고 -01~05로 나눔), 첫 실행 인트로 언어(D14 보류), LAN 원격 참가자에 대한 DN의 현재 동작(0.16).
- **새 항목.** DN-CP1577-1·DN-CP1579-1(cpppj 1577·1579 대조), DN-ZIP-07(새 배포 ZIP), DN-PMAP-6(대응표). R10을 -01~05로 나눴다.
- **맞춘 것.** AI 자금을 "cpppj 미구현이라 의도된 차이"로 적은 문장, R4 5/8 → 7/8, 끝난 뒤에도 남은 일로 적혀 있던 DN-MCP-04·DN-CP1447-1·DN-ZIP-05·06·`… is present`·모딩 "구현 미완료"·한글 입력 결정 대기, 개선 AI의 선행 이름(`CP-AIDEF-1`), "배포판 확인 남음"으로 남아 있던 3.2·3.3 머리글.
- **줄인 것.** 머리의 단위 연쇄, 끝난 R11·H·R4·R5·모딩·MCP·향상된 에셋·cpppj 1546~1568 항목의 세부, 정기 회귀 이력.

| 범위 | 판정/찾을 곳 |
| --- | --- |
| 1.034~1.953 | [1.775](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261205-through-1775)·[1.806](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261206-through-1806)·[1.811](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261206-through-1811)·[1.858](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261207-through-1858)·[1.902](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261208-through-1902)·[1.951](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261208-through-1951)·[1.953](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261209-through-1953) 보관본 |
| 1.954~2.194 | [2.003](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261211-through-2003)·[2.003·CP1465](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261212-through-2003-cp1465)·[2.045](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261213-through-2045)·[2.152](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261214-through-2152)·[2.181](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261215-through-2181)·[2.194](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261215-through-2194)·[2.194·CP1471](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261216-through-2194-cp1471) 보관본 |
| 2.195~2.212 | [2.212·CP1472 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261217-through-2212-cp1472) |
| 2.213~2.353 | [2.353·CP1479 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261220-through-2353-cp1479) 머리·0.1 표와 `docs/dotnet-canon-2213~2353-*`(2.242는 2.243·2.247에, 2.318~2.319는 2.320에 적혀 있다) |
| 2.354~2.380 | [2.380·CP1546 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261222-through-2380-cp1546) 머리·0.14·0.15와 `docs/dotnet-canon-2354~2380-*`(2.358~2.360은 `docs/dotnet-audit-*`, 2.361·2.367은 `docs/dotnet-gfx-*`) |
| 2.381~2.404 | [2.404 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261223-through-2404) 머리·0.1과 `docs/dotnet-canon-2381~2404-*`(2.395의 정기 회귀 확정은 단위 문서 없이 인계 기록 `5c9fa092f`뿐) |
| 2.405~2.473 | [2.473 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261226-through-2473)과 `docs/dotnet-canon-2405~2473-*`(2.433·2.434는 단위 문서 없이 보관본의 R6-02에, 2.449는 [회귀 결과](docs/dotnet-regression-2449-20261224.md)) |
| 이름이 다른 단위 문서 | 1.215 [사용자 후속](docs/game-user-followups-20261128.md), 1.216 [해상도 계획](docs/dotnet-resolution-1280-plan-20261128.md), 1.415 [메뉴 높이](docs/main-menu-full-height-20261201.md) |
| 0.640 회귀 지연 | 해소됨. [0.732 보관본](LEFT_JOBS.dotnetpj.old.md#archive-dotnet-20261121-through-0732) 5.1절 |

**이전 이관 색인.** 전체 보관본은 [old 문서 머리](LEFT_JOBS.dotnetpj.old.md)에 날짜/범위별로 연결돼 있다. 아래는 외부 문서의 기존 링크를 보존하는 앵커이며 같은 이름의 상세는 보관본에서 찾는다.
<a id="018-단위-기록--r0-4-네-번째-묶음-사제-panic기도와-회복-허용-2026-10-28-hjow-athlon"></a><a id="dotnet-current-plan-20261022"></a><a id="legacy-dotnet-031"></a><a id="legacy-dotnet-032"></a><a id="legacy-dotnet-033"></a><a id="legacy-dotnet-038"></a><a id="legacy-dotnet-039"></a><a id="legacy-dotnet-040"></a><a id="legacy-dotnet-041"></a><a id="legacy-dotnet-042"></a><a id="legacy-dotnet-043"></a><a id="legacy-dotnet-044"></a><a id="legacy-dotnet-045"></a><a id="legacy-dotnet-046"></a><a id="legacy-dotnet-047"></a><a id="legacy-dotnet-048"></a><a id="legacy-dotnet-049"></a><a id="legacy-dotnet-050"></a><a id="legacy-dotnet-052"></a><a id="legacy-dotnet-053"></a><a id="legacy-dotnet-055"></a><a id="legacy-dotnet-056"></a><a id="legacy-dotnet-057"></a><a id="legacy-dotnet-058"></a><a id="legacy-dotnet-059"></a><a id="legacy-dotnet-064"></a><a id="legacy-dotnet-065"></a><a id="legacy-dotnet-066"></a><a id="legacy-dotnet-067"></a><a id="legacy-dotnet-068"></a><a id="legacy-dotnet-069"></a><a id="legacy-dotnet-070"></a><a id="legacy-dotnet-071"></a><a id="legacy-dotnet-072"></a><a id="legacy-dotnet-073"></a><a id="legacy-dotnet-074"></a><a id="legacy-dotnet-075"></a><a id="legacy-dotnet-077"></a><a id="legacy-dotnet-078"></a><a id="legacy-dotnet-079"></a><a id="legacy-dotnet-080"></a><a id="legacy-dotnet-082"></a><a id="legacy-dotnet-083"></a><a id="legacy-dotnet-084"></a><a id="legacy-dotnet-088"></a><a id="legacy-dotnet-092"></a><a id="legacy-dotnet-093"></a><a id="legacy-dotnet-094"></a><a id="legacy-dotnet-096"></a><a id="legacy-dotnet-097"></a><a id="legacy-dotnet-098"></a><a id="legacy-dotnet-099"></a><a id="legacy-dotnet-100"></a><a id="legacy-dotnet-101"></a><a id="legacy-dotnet-102"></a><a id="legacy-dotnet-103"></a><a id="legacy-dotnet-104"></a><a id="legacy-dotnet-105"></a><a id="legacy-dotnet-106"></a><a id="legacy-dotnet-107"></a><a id="legacy-dotnet-history"></a><a id="sid-session-plan"></a>
