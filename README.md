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
    
[다운로드](https://github.com/HJOW/NetstormReborn/releases)    
webpj 는 바로 즐길 수 있습니다. [https://shuttingstars.pages.dev/etc/netstorm/](https://shuttingstars.pages.dev/etc/netstorm/)

# 현재 개발 진행상황

**2026-12-26 기준.** AGENTS.md의 두 기준인 실행·플레이 가능 여부와 원본과의 동일성으로 요약합니다. 단위별 구현·검증 기록과 남은 작업의 세부는 [cpppj·공통](LEFT_JOBS.md)·[dotnetpj](LEFT_JOBS.dotnetpj.md)·[webpj·elecpj](LEFT_JOBS.webpj.md) 인수인계 문서와 `docs/`의 단위 문서에 있습니다.

| 프로젝트 | 실행·플레이 | 원본과의 동일성 |
| --- | --- | --- |
| **cpppj** — C++ 복원판 | **플레이 가능.** 싱글플레이 31미션(Early Missions 6·Priest Training 9·캠페인 16)과 데모 3개, Edit·시나리오 편집, 스커미시, 5단계 난이도, TCP/IP 로컬 멀티플레이(Outpost 포함)와 서버 IP 주소 직접 접속을 지원합니다. | 원본 10.78을 디컴파일해 복원했고 원본 실행 관측과 대조했습니다. 기본 자동 시험 전체를 통과했고 허용된 자동 작업은 마쳤습니다. 자연 완주·전체 화면과 소리·실물 LAN은 사용자 확인 단계입니다. |
| **dotnetpj** — C# + MonoGame | **플레이 가능(결함이 남아 있을 수 있음).** 메뉴에서 캠페인·튜토리얼·사용자 제작 미션·스커미시에 들어가 건설과 전투를 진행할 수 있고, 저장·설정·언어 선택·5단계 난이도·Edit·해상도와 화면 출력 방식(Vulkan·DirectX 12) 선택, 모딩, 향상된 에셋이 됩니다. LAN 멀티플레이는 한 PC에 창 두 개를 띄워 cpppj·elecpj를 상대로 접속·전투·희생 보상·재접속까지 확인했고, PC 두 대에서는 확인하지 않았습니다. 미션을 끝까지 이겨 확인한 적은 아직 없습니다. | cpppj의 구조와 동작을 그대로 옮기고 cpppj 실행 파일을 비교 기준으로 씁니다. 공식 미션 31개와 데모 3개의 시작 화면·내부 상태, AI만 움직이는 긴 진행, 사람이 건설·생산하는 진행이 cpppj와 같습니다. 시계 표시 같은 작은 차이가 남아 있습니다. |
| **webpj** — HTML + JavaScript | **브라우저에서 플레이 가능.** 31미션·데모·스커미시를 [바로 즐길 수 있습니다](https://shuttingstars.pages.dev/etc/netstorm/). 마지막 미션 뒤의 엔딩까지 있습니다. | 고정한 cpppj 기준 판의 이식 대상을 모두 옮겼고 화면·진행을 대조했습니다. 일부 미션의 자연 완주, 소리·물리 화면, 번역 문장은 확인 전입니다. 커스텀 맵 편집(Edit)은 소스에 들어갔고 위 주소에는 아직 올리지 않았습니다. 멀티플레이·게임 종료·해상도 설정은 웹 범위에서 제외합니다. |
| **elecpj** — Electron | **플레이 가능(개발 중).** 개발 실행과 Windows·리눅스 x64 ZIP에서 싱글플레이·스커미시·Edit·LAN 전투를 할 수 있고, 게임 없이 도는 Node.js 서버도 있습니다. 맥(Apple Silicon) ZIP은 메뉴·미션·Edit·내장 서버까지 확인했고 LAN 전투는 아직입니다. Windows·리눅스 ARM64에서는 아직 실행하지 않았습니다. | 게임 코어는 webpj와 같은 코드이고 저장 파일·로컬 서버·LAN 패킷은 cpppj 형식과 대조했습니다. LAN 전투 시작과 재접속은 cpppj 세 창의 기록을 재생해 상태가 일치하고, cpppj·dotnetpj와의 교차 접속도 한 PC에서 확인했습니다. 다른 네트워크의 참가자도 받는 서버를 만들었지만 실제로는 아직 확인하지 않았고, 메타 화면에서 시작하는 전투는 PC 두 대가 있어야 확인할 수 있습니다. |

## 기능별 반영 현황

✅ 완료 · ◐ 일부 · ✕ 아직 · — 해당 판본의 범위 밖

| 기능 | cpppj | dotnetpj | webpj | elecpj |
| --- | --- | --- | --- | --- |
| 싱글플레이 미션(캠페인·튜토리얼·데모) | ✅ | ◐ 진입·진행 가능, 완주 확인 전 | ✅ | ✅ |
| Edit·시나리오 편집 | ✅ | ✅ 맵·시나리오 편집, Test Battle | ✅ 파일을 불러오고 내려받음(다음 배포부터) | ◐ 사용 가능, 유닛·다리 배치는 사용자 확인 남음 |
| 스커미시 | ✅ | ◐ 설정·시작·적 AI 동작, 전투·승패 확인 전 | ✅ | ✅ |
| TCP/IP 로컬 멀티플레이(서버 IP 주소 입력 포함) | ✅ | ◐ cpppj·elecpj 상대 전투·재접속과 Windows·리눅스 사이의 메타 전투까지, 실물 PC 두 대 확인 남음 | — | ◐ 전투·재접속·교차 접속과 Windows·리눅스 사이의 메타 전투까지, 실물 PC 두 대 확인 남음 |
| 6개 언어(영어·한국어·일본어·독일어·프랑스어·스페인어) | ✅ | ✅ 문장 검수 전 | ✅ | ✅ |
| 5단계 난이도(숨은 난이도 해금 포함) | ✅ | ✅ 실제 미션 결과로 해금되는 화면은 확인 전 | ✅ | ✅ |
| 와이드 해상도·전체화면·FSR | ✅ FSR 1.0·3.1, 다른 GPU·4K 확인 전 | ✅ 물리 화면·4K 확인 전 | ✅ 창 크기 맞춤(설정은 범위 밖) | ◐ FSR 1.0·AA 구현, 다른 GPU·다중 모니터 확인 남음 |
| 그래픽 API 선택(Vulkan·DirectX 12) | — | ✅ Vulkan(기본)·DirectX 12, 다른 GPU·ARM64 확인 전 | — | — |
| 사용자 폴더 저장·로그·Reset All | ✅ | ✅ | ✅ 브라우저 저장소 | ✅ |
| 공통 모드 API 모딩 | ✅ QuickJS | ✅ QuickJS | ✅ 기준 구현 | ✅ |
| 출력 프레임 기본/향상 | ✅ | ✅ | 기본만(향상 잠금) | 기본만(향상 잠금) |
| 튜토리얼 다음 단계 안내 | ✅ | ◐ 화면비별 표시와 배포판 확인, 전체화면·후반 확인 남음 | ✅ | ✅ |
| 길게 눌러 오른쪽 클릭 | ✅ 조각 회전 대체는 보류 | ✅ 조각 회전 대체는 보류 | ✅ 조각 회전 버튼 포함 | ✅ 조각 회전 버튼 포함 |
| 생산 덱 최소 2열(유닛 24개 초과) | ✅ | ✅ 편집 화면·LAN에서 확인, 미션 덱은 확인 전 | ✅ | ✅ |
| 첫 실행 인트로 영상(영어·독일어, 다른 언어는 영어 영상) | ✅ | ✅ | — | ✅ 맥 실행 확인 전 |
| 최종 승리 엔딩 | ✅ | ✅ 자연 완주 확인 전 | ✅ | ✅ |
| 향상된 에셋(그래픽 에셋 업스케일링) | ✅ dotnetpj 에셋 공유 | ✅ 두 배 크기 그림, 옵션에서 선택 | — | ✅ dotnetpj 에셋 공유 |
| 새 캠페인 "Twisted Tide"(터렛 디펜스 6스테이지) | ✅ 난이도 체감은 사용자 확인 전 | ✅ 난이도 체감은 사용자 확인 전 | ✅ 난이도 체감은 사용자 확인 전 | ✅ 난이도 체감은 사용자 확인 전 |
| 개선된 적 AI(어려움·아주 어려움) | ✅ | ✅ | ✅ | ✅ |
| 로컬 MCP(AI 도구로 게임 조작·캡처) | ✅ | ✅ | ✅ WebMCP | ✅ WebMCP |
| 앱으로 설치·오프라인 실행(PWA) | — | — | ✅ 실제 휴대 기기 확인 전 | — |

## 남은 일

- **cpppj:** 자동으로 할 수 있는 일은 마쳤습니다. 큰 해상도는 FSR 3.1로 확대하며(쓸 수 없으면 FSR 1.0) 옵션 「업스케일링 방법」에서 바꿀 수 있습니다. 사용자 확인(자연 완주·실물 LAN·물리 화면/소리·번역 문장·개선된 AI와의 대전)이 남았습니다. CD 10.72 실행 복원·한국어 선명도·조각 회전의 길게 누르기 대체는 보류입니다.
- **dotnetpj:** 리눅스 x64는 메뉴·미션·전투·LAN 방 열기·인트로 영상·모드가 동작하는 것을 WSL에서 확인했고, 실제 그래픽 카드와 스피커를 쓰는 리눅스 PC에서의 확인이 남았습니다. 맥 실행도 남았습니다. 옵션 「업스케일링 방법」에서 FSR 3.1, FSR 1.0, DLSS 4.5 중에 고를 수 있습니다. DLSS는 Windows x64와 NVIDIA RTX GPU에서만 나오고, 리눅스용은 미뤘습니다. 저장소에는 NVIDIA SDK가 없으므로 직접 빌드할 때 DLSS를 넣으려면 `dotnetpj\fetch-dlss.ps1`을 한 번 실행해 필요한 파일을 받습니다([설명](dotnetpj/third_party/nvidia-dlss/README.ko.md)). 사용자 확인(미션 완주, 배포판 플레이, 번역 문장, 실물 LAN)도 남았습니다.
- **webpj:** 자동으로 할 수 있는 일은 마쳤습니다. 새 공개 배포와 사용자 확인(일부 미션 완주·번역 문장·물리 화면/소리·실물 터치)이 남았습니다.
- **elecpj:** 자동으로 할 수 있는 일은 거의 마쳤습니다. 다른 네트워크 접속, FSR의 다른 GPU·다중 모니터, 맥의 LAN 전투, Windows·리눅스 ARM64 실행, 유닛·다리 편집과 플레이의 사용자 확인이 남았습니다.

## 최근 공통 수정

- **적 AI(2026-12-24~26, 네 판본):** 적 AI도 스톰 파워가 모자라면 유닛을 생산하지 못하게 했고, 어려움·아주 어려움에는 개선된 AI를 넣었습니다. 개선된 AI가 더 잘 이기는지는 아직 입증되지 않았습니다.
- **문서와 자료(2026-12-26):** [모드 개발 문서](moddev/README.md)와 [게임 도움말](helps/index.html)을 한국어·영어·일본어로 추가했습니다. 원본 게임 폴더는 저장소에서 빼고, 빌드와 배포판 생성에 필요한 인트로 영상은 `cpppj/assets/MOVIE/`, 편집 맵은 `assets/original-maps/`에 옮겨 담았습니다.
- **5단계 난이도(2026-12-21, 네 판본):** 쉬움·보통·어려움에 아주 쉬움·아주 어려움을 더했습니다. 두 난이도는 숨겨져 있다가 정해진 캠페인 결과(앞쪽 캠페인 패배·Final Confrontation 클리어)로 영구히 열리고 Reset All로 다시 닫힙니다. 어려운 쪽은 간헐천의 스톰 파워를 줄이고 적 AI의 시작 자금과 자원채취 유닛을 늘립니다.
- **유닛 생산 비용(2026-12-21, 네 판본):** Sun disc Thrower를 300 → 200 SP, Stone Tower를 400 → 300 SP로 낮췄습니다. 값은 기존 유닛 정의 파일(`.type`)의 비용으로 관리합니다.
- **멀티플레이 알려진 버그(2026-12-21~22, cpppj → elecpj·dotnetpj):** 원격 화면의 애시드 바리케이드 회전, 벌프가 내려놓은 크리스털의 SP 지급, 호스트 종료 때 요새 기록 보존, 원격 HP 표시를 실제 두 참가자 접속에서 확인해 고치거나 현행 미재현으로 판정했습니다.
- **글꼴과 터치 입력(2026-12-21~26):** 한국어·일본어 화면의 글꼴을 굵은 글씨에서 일반 굵기로 바꾸고 일본어 글꼴은 네 판본 모두 Noto Sans JP로 맞췄으며, 터치 화면에서 조각을 회전하는 버튼을 더했습니다(webpj·elecpj).

# 프로젝트 구성과 개발 목표

`cpppj`는 **① 10.78 싱글플레이 복원 → ② Windows 10/11 안정 구동(DirectDraw 오류 수정 포함) → ③ TCP/IP 로컬 네트워크 멀티플레이(서버 IP 주소·포트 입력 포함)·Outpost → ④~⑮ 추가 요구사항** 순서로 진행합니다. 추가 요구사항은 다음과 같습니다.

- **4차:** 로컬 MCP(dotnetpj 분석을 위한 모든 게임 조작·화면 캡처·소리 포함 녹화)와 와이드(16:9) 해상도 지원. 최대 1280×720이며 세로는 화면비에 따라 800·960·1024까지(그래픽 크기 스케일 조정은 불필요)
- **5차:** 설정·캠페인 진행 저장을 사용자 홈의 `Saved Games\Netstorm\Saves\`로 옮기고, 게임이 자동으로 만드는 모든 파일·폴더를 `Saved Games\Netstorm\` 아래로 옮겨 관리자 권한 없이 쓸 수 없는 위치에 설치해도 동작하게 합니다. 커스텀 맵은 기존 폴더와 `Saved Games\Netstorm\CustomMaps\` 양쪽에서 불러오고(Edit에서 새로 만든 맵은 후자에 저장), Edit 맵 목록에 스크롤을 넣고 표시 개수 제한을 없앱니다.
- **6차:** 한국어 지원
- **7차:** 오류/예외 처리와 로깅 공통 구조. 비정상 종료 직전의 상세 로그를 `Saved Games\Netstorm\logs\yyyyMMddHHmmss.log`에 남깁니다.
- **8차:** 메인 메뉴 Options의 안티앨리어싱과 FSR 1.0 선택(기본 꺼짐). FSR 지원 환경에서는 1920×1080·2560×1440·3840×2160을 고를 수 있고, 이때 FSR을 자동으로 켜서 실질 1280×720 화면을 목표 해상도로 업스케일합니다.
- **9차:** Edit에서 맵·구성요소 배치뿐 아니라 시나리오 자체(플레이어 초기 자본·테크, 적 구성·동맹 등)를 화면에서 편집하는 전용 UI, 새 맵을 만들 때 기본 `.english` 파일 자동 생성(`.english` 없이 Test Battle에 들어가면 종료되는 문제 수정)
- **10차:** 원본 10.78에 알려져 있던 버그의 확인과 수정
- **11차:** 난이도 5단계(아주 쉬움·쉬움·보통·어려움·아주 어려움, 기본 보통). 쉬움·아주 쉬움은 적 AI의 다리 건설·유닛 생성 주기를 2배·4배로 늘리고 자원채취 유닛을 줄이며(아주 쉬움은 간헐천 스톰 파워 최대량도 4000으로 늘림), 어려움·아주 어려움은 간헐천 최대량을 2000으로 줄이고 적 AI에 시작 자금(+1000·+2000)과 자원채취 유닛 1개를 더합니다(아주 어려움은 주기도 2배 빠름). 아주 쉬움·아주 어려움은 목록에 숨겨져 있다가 정해진 캠페인 결과로 영구히 열립니다.
- **12차:** 스커미시 모드. 멀티플레이처럼 무작위로 배치된 섬에서 원하는 수의 AI와 난이도·동맹·금지 유닛을 정해 플레이합니다.
- **13차:** 기타 언어 지원(일본어)
- **14차:** QuickJS 엔진 탑재(연동 범위는 추후 결정 — 2026-11-29 사용자 결정으로 공통 모드 API 기반 모딩까지 진행)
- **15차:** 설정 초기화. Options 맨 아래 Reset All을 다시 한번 확인받은 뒤 `options.cfg`를 비롯한 설정과 게임 진행을 모두 초기화하고 게임을 종료합니다.
- **20차:** 개선된 컴퓨터 인공지능. 기존 AI는 그대로 두고, 어려움·아주 어려움 난이도의 적 AI(와 테스트용 아군 AI)가 개선 전략을 씁니다. 지금 싸우는 표적과 별개로 유리한 위치까지 다리를 전진시키고, 이미 충분히 공격받는 표적에 대한 중복 투자를 줄이며, 워크샾·신전·사제를 우선하되 전력이 열세이거나 손실이 크면 물러나고, 붙잡힌 자기 사제의 구출을 먼저 노립니다. (2026-12-24 네 판본 반영. 기존 AI보다 더 잘 이기는지는 자동 플레이 표본에서 아직 입증되지 않았습니다.)
- **22차:** 커스텀 맵 새 포맷 `nsmap`. 지도와 여섯 언어의 시나리오를 파일 하나에 담고, 게임 안에서 메시지와 번역을 고칩니다. 네 판본이 같은 파일을 씁니다([만드는 방법](docs/formats/nsmap.md)).
- **23차:** webpj의 커스텀 맵. 맵 목록 없이 `nsmap` 파일을 불러와 편집하고, 저장하면 파일을 내려받습니다.

`cpppj`는10.78 대상1~15차 구현을 마감했습니다(14차는 엔진 탑재에 더해 2026-11-29 사용자 결정의 모딩 CP-MOD-1~5까지1396~1429에서 마쳤습니다).13차는 일본어 UI·공식43본문·도움말128주제(1362)에 이어 사용자 결정으로 독일어·프랑스어·스페인어(1392~1394)까지 넓혔고, 60/120프레임 목표는 출력 프레임 기본/향상(1390)으로 대체했습니다. 2026-11-28 AGENTS 해상도 변경에 맞춰4·8차를1384에서 다시 반영했습니다. 자연 완주·전체 동일성·실물 LAN/다른 환경은 사용자 확인입니다. Windows 전용(x86-64 대상, Windows11 ARM 고려)이며 공식 서버 접속은 복원하지 않습니다. CD10.72는 메뉴 이후 보류를 유지합니다.

`dotnetpj`는 C# + MonoGame 기반입니다. 처음에는 이미 있던 근사 구현에 `cpppj`가 검증한 부분을 조각별로 옮기는 방식(2026-10-16 이식 계획)이었으나, 기존 구현이 원본과 다른 곳이 많아 2026-10-28에 계획을 다시 세웠습니다. 기존 근사 구현은 2026-11-22에 제거했고, 유일한 실행 경로 `Netstorm.Game`이 cpppj 구조(8비트 화면·Gump UI·월드 세션)를 그대로 옮긴 `Netstorm.Client`를 사용하며, cpppj 실행 파일을 같은 입력의 비교 기준으로 씁니다. 2026-11-15에 cpppj 소스 전체와 대조해 남은 작업을 R4~R11 단계의 체크 목록으로 다시 정리했습니다. 원본과 완전히 같은 동작을 먼저 구현한 뒤 cpppj의 4~15차 목표를 후순위 요구사항으로 반영합니다. 14차는 사용자 결정(2026-11-23)에 따라 QuickJS 위에 webpj와 같은 공통 모드 API를 제공합니다(2026-12-25 완료). Windows 실행 파일 이름은 `Netstorm.exe`입니다. GUI 리눅스(x86-64)·맥(애플실리콘) 지원(저장 위치는 `$HOME/.netstorm/`)은 후순위입니다. 화면 출력은 범용성을 위해 Vulkan을 우선하고 DirectX 12도 지원하며, dotnetpj에서만 Options의 「그래픽 모드」로 고릅니다. 16~18차는 dotnetpj에서 먼저 만들었으며, 2026-12-30 결정에 따라 16차(FSR 3.1)와 18차는 cpppj에도 적용합니다. 내용은 다음과 같습니다. 16차는 DLSS 4.5·FSR 3.1을 검토해 가능하면 적용합니다(Options에 FSR(기본)/DLSS를 고르는 ‘업스케일링 방법’을 두어 1280 초과 해상도에서 적용하고, DLSS 프레임 보간은 쓰지 않으며, DLSS를 쓸 수 없는 환경에서는 이 항목을 숨김). 17차는 18차를 위한 이미지 업스케일링 도구(게임 콘텐츠가 아님)이고, 18차는 실행 중 확대가 아니라 그래픽 에셋 자체를 업스케일링한 묶음을 원본 에셋과 함께 배포해 Options의 「향상된 에셋 사용」으로 고르게 하는 것입니다(cpppj·elecpj도 포함, webpj는 제외). 최종 요구사항에는 전체화면·16:9/16:10/4:3 화면비와 영어·한국어를 비롯한 6개 언어 지원이 포함됩니다. 애니메이션은 원본 수준을 먼저 복원한 뒤 사용자 결정(2026-11-29)에 따른 출력 프레임 기본/향상을 반영합니다.

`webpj`는 HTML + JavaScript 기반입니다. 원본과 같은 동작을 목표로 `cpppj`의 싱글플레이 범위를 파일 단위로 옮기며, 고정한 cpppj 기준 판을 옮긴 뒤 이후 변경은 따로 판정해 재반영합니다. 커스텀 맵(Edit)은 파일을 불러오고 내려받는 방식으로 지원합니다. User Made Campaigns·멀티플레이, 웹 환경에 맞지 않는 기능(게임 종료, 해상도·전체화면 설정 등)은 제외하며, 필요한 에셋은 `webpj/www/` 안으로 복사해 사용합니다(웹에서 뺀 기능은 같은 소스를 쓰는 `elecpj`가 맡습니다). cpppj의 4~15차 목표 가운데 웹에 해당하는 것(4차는 WebMCP, 5차는 localStorage, 7차는 브라우저 console 출력, 15차는 게임 종료 대신 다시 로딩, 12차 스커미시 포함)이 후순위 요구사항이며 8차·9차는 제외합니다. 14차는 브라우저가 JS를 지원하므로 QuickJS를 탑재하지 않고, 사용자 결정(2026-11-23)에 따라 dotnetpj·cpppj와 공유할 공통 모드 API의 기준 구현을 맡습니다. 출력 프레임은 원본 기준 ‘기본’만 쓰고 ‘향상’은 잠급니다. dotnetpj의 18차(향상된 에셋)는 포함하지 않습니다.

`elecpj`는 Electron 기반이며 2026-12-01에 신설했습니다. webpj의 게임 소스(`webpj/www`)를 그대로 공유하고, 맵 목록과 파일 저장이 있는 커스텀 맵(Edit)·LAN 멀티플레이(로컬 서버 내장)·게임 종료·해상도/전체화면·파일 저장/로그·업스케일링과 dotnetpj 18차의 향상된 에셋(dotnetpj가 만든 에셋 묶음을 공유)을 `elecpj/` 전용 코드로 더합니다. `webpj/www`에는 elecpj 전용 코드를 두지 않으며, 공유 소스를 고치면 두 프로젝트의 검사를 모두 통과해야 합니다. Edit·멀티플레이는 cpppj를 분석해 만들고(디컴파일 분석 불필요) 설정·진행·커스텀 맵·로그는 cpppj 방식의 파일로 저장합니다(Windows는 cpppj와 같은 `%USERPROFILE%\Saved Games\Netstorm\`·같은 형식, 리눅스·맥은 `$HOME/.netstorm/`). 멀티플레이는 TCP/IP 로컬 네트워크를 기본으로 하되 2026-12-26 사용자 결정에 따라 다른 네트워크의 참가자도 받습니다. TCP가 어려우면 외부 서버 없이 로컬 네트워크에서만 동작하는 대체 통신으로 elecpj끼리의 대전을 목표로 합니다. 19차로 게임과 따로 실행하는 Node.js 서버 스크립트도 만들었습니다. Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)용 배포 스크립트를 만들고(맥은 ad-hoc 서명), 렌더러와 모드 실행 환경에는 Node.js API를 노출하지 않으며 자동 업데이트·충돌 보고 업로드 같은 외부 접속 기능은 쓰지 않습니다. 인계 문서는 webpj와 같은 [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md)이고 커밋 코드는 WB입니다.

| 경로 | 용도 |
| --- | --- |
| `cpppj/` | C++20·Win32 기반 복원판과 검사 (주력). 인트로 영상(`assets/MOVIE/`)도 여기에 있고 dotnetpj·elecpj가 함께 사용 |
| `dotnetpj/` | C#·MonoGame 복각판(창·입력은 MonoGame DesktopGL, 화면 출력은 Vulkan·DirectX 12)과 검사 |
| `webpj/` | HTML + JavaScript 웹 복각판(`www/`), 정적 웹 서버, 검사·자산 준비 도구 |
| `elecpj/` | Electron 판(webpj 게임 소스 공유, 메인 프로세스·preload·렌더러 진입·패키징·Windows/리눅스/맥 배포 스크립트·검사·이식 대응표) |
| `assets/game-data/` | 복각 게임용 그래픽·지도·미션·음악·효과음 데이터 |
| `assets/enhanced/` | 원본 그래픽을 업스케일링한 고해상도 자산과 제작 기록(메뉴 타이틀 RGB, 두 배 크기 그림 묶음 `pack-2x`) |
| `assets/lang/` | 공통 번역 자료(한국어·일본어·독일어·프랑스어·스페인어 번역표와 미션/도움말 본문). 네 판본이 사용한다. |
| `fonts/` | 한국어 표시용 갈무리11(Galmuri11), 일본어·기타 언어용 Noto Sans 계열 글꼴. dotnetpj는 갈무리11(한국어)과 Noto Sans JP(일본어)를 외부 `fonts/`로 배포한다. |
| `docs/` | 분석·복원 근거, 빌드·플레이·검증 문서 |
| `moddev/`, `helps/` | 모드 개발 문서(튜토리얼·API)와 일반 사용자용 게임 도움말. 한국어·영어·일본어 |
| `tools/`, `analyzeManager/` | 정적 분석·원본 관찰·검증 도구 |
| `originals/`, `originalCD/` | 분석용 원본 10.78 및 CD판 10.72 자료. 2026-12-26부터 Git에 포함하지 않으므로 필요한 사람이 따로 준비합니다. 네 판본의 빌드와 배포판 생성에는 필요 없고, 원본 실행 파일이나 CD판이 꼭 필요한 일부 시험은 파일이 없으면 건너뜁니다. |
| `originalPatches/` | 10.37 → 10.62 패치(NSP1062). 2026-12-26부터 Git에 포함하지 않습니다. 비교용 원본 10.37 자료(`original1037/`)는 2026-12-03 저장소에서 제거했으며 분석 결과 문서만 남아 있습니다 |
| `extracted/` | 정밀 디컴파일 결과와 빌드·검사 원시 로그. Git에 포함하지 않아 작업한 PC에만 있습니다. |
| `screenShots/`, `playingVideos/`, `originalFanGame/` | 스크린샷·녹화·팬게임 참고 자료. 대용량 영상과 팬게임 코드는 Git에 포함하지 않아 PC마다 없을 수 있습니다. |

한국어 건물·유닛 이름은 [공통 명칭 규칙](docs/korean-unit-names.md)을 따릅니다. 사제·신전·다리·발사기·간헐천·제단·거주 구역(Residence)·고갈된(Empty)은 번역할 수 있으며, 나머지는 워크샾·제네레이터처럼 영어 발음을 한글로 표기합니다. cpppj의 번역표(`xlat.korean` 625항목)와 dotnetpj의 메뉴·유닛 제목(공유 이름표 55개)이 같은 명칭을 씁니다. cpppj와 webpj는 메뉴·도움말과 미션 대본까지 한국어로 옮겼고(전체 문장 검수는 사용자 확인 대상), dotnetpj도 한국어 화면과 미션 본문을 연결했습니다.

작업 전 [AGENTS.md](AGENTS.md)와 각 프로젝트의 인수인계([cpppj·공통](LEFT_JOBS.md), [dotnetpj](LEFT_JOBS.dotnetpj.md), [webpj·elecpj](LEFT_JOBS.webpj.md))를 확인합니다. 원본·별도 창 실행 조건은 [실행 확인 규칙](docs/execution-confirmation.md)을 따릅니다. 분석용 원본 파일은 보호하며, 게임 데이터의 변경은 `assets/game-data/`에서 관리합니다.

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

Windows 10/11, CMake 4.2 이상, Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구가 필요합니다. Win32 API를 직접 사용하는 Windows 전용 빌드입니다. 프로젝트 루트에서 실행합니다.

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
.\cpppj\build\bin\Release\Netstorm.exe --run assets/game-data --window
```

`--run <게임 데이터 폴더>`는 C++ 복원판을 실행합니다(원본 게임을 실행하지 않습니다). `--mission <미션 키>`를 붙이면 메뉴를 거치지 않고 해당 미션의 브리핑으로 들어갑니다(예: `--mission Tutorial1`, 캠페인 1-1은 `--mission TheWarBegins`). `--view fonts`, `--view types`, `--view TEST01`은 글꼴·타입·미션 검사 장면입니다. 인자 없이 실행하면 GUI 메인 메뉴를 표시하며, `--help`는 빌드 정보와 사용할 수 있는 옵션을 표시합니다. 언어는 Options > Language에서 고르거나 `--set currentLanguage=korean`(또는 `japanese`·`german`·`french`·`spanish`)을 붙여 시작합니다. `--mcp`를 붙이면 게임이 로컬 MCP 서버(stdio)로 실행되며, 등록 방법과 도구 목록은 [MCP 기록](docs/exe/cpp-mcp-server-20261106.md)을 봅니다. 건설·생산·다리·채취/운반·전투와 공통 전략 AI의 자동 실행이 연결돼 있으며, 모든 미션의 자연 완주와 원본 동일성의 전체 검증은 사용자 확인 대상입니다. 빌드 절차는 [C++ 빌드](docs/cpp-build.md), 실제 최신 연결 상태는 [인수인계](LEFT_JOBS.md)를 참고하세요.

## 배포판 압축파일 만들기와 실행

배포용 압축파일은 아래 스크립트로 만듭니다. 실행 파일·Visual C++ 런타임·게임 데이터·한국어/일본어/독일어/프랑스어/스페인어 번역·외부 글꼴/라이선스·QuickJS/FSR 라이선스·실행 배치 파일을 포함합니다. 저장 위치를 생략하면 입력받고 빈 값이면 취소합니다. 구성과 옵션은 [C++ 빌드7절](docs/cpp-build.md)을 따릅니다. 게임 데이터는 `originals/`가 있으면 거기서, 없으면 저장소의 `assets/`에서 읽습니다.

받는 PC에서는 압축을 풀고 `Netstorm.exe` 또는 `Netstorm-SavedMode.bat`(저장된 화면 모드), `Netstorm.bat`(창 모드 강제)을 실행합니다. 설정·진행·캡처 등은 `%USERPROFILE%\Saved Games\Netstorm\`에 저장되므로 설치 폴더가 읽기 전용이어도 됩니다. 설정/진행 초기화는 Options의 Reset All을 사용합니다.

최신 배포 ZIP은 1615(2,230항목)입니다. 모든 항목을 원천과 대조했고, 압축을 푼 배포본에서 커스텀 맵·스커미시·화면 옵션을 확인했습니다. Windows 11과 다른 PC 환경은 사용자 확인입니다. [최신 배포 근거](docs/release-20270103.md).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 D:\dist\NetstormReborn-cpppj.zip
```

# C# + MonoGame 판 빌드와 실행 (dotnetpj, 개발 중)

아래 명령은 프로젝트 루트(`NetstormReborn`)에서 실행합니다. 게임 본체는 C# / MonoGame DesktopGL(창·입력·소리)이고 화면 출력은 Vulkan(기본) 또는 DirectX 12이며, 대상 프레임워크는 `net10.0`입니다. 실행 프로젝트는 `Netstorm.Game`(출력 `Netstorm.exe`)이며 현재는 메뉴·캠페인·튜토리얼·스커미시·Edit까지 플레이할 수 있고, 알려진 결함과 남은 일은 위 진행상황을 참고합니다.

Windows 빌드에는 .NET 10 SDK와 함께 CMake 4.2 이상, Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구가 필요합니다. CMake가 PATH에 없으면 Visual Studio에 든 것을 씁니다. Smacker 영상 디코더는 기존 상류 C 소스에서 별도 `NetstormSmacker.dll`로 자동 빌드하며, 게시 출력에는 대응 소스·LGPL 라이선스도 포함합니다. 게임 실행 사용자에게 CMake/컴파일러는 필요하지 않습니다. 수동 디코더 빌드와 검증 범위는 [DN 1.247 기록](docs/dotnet-canon-1247-20261129.md)을 참고합니다.

영어·독일어 인트로도 빌드/게시/ZIP에 포함합니다. `englishintro2x.smk`·`germanintro2x.smk`는 기본적으로 저장소의 `cpppj/assets/MOVIE`에서 읽습니다(`assets/game-data/MOVIE`에 두 파일을 두면 그쪽을 먼저 씁니다). 다른 원천은 `dotnet build ... -p:MovieSourceDirectory="D:\NetstormMedia"` 또는 배포 스크립트의 `-MovieSourceDirectory "D:\NetstormMedia"`로 지정합니다. 완성된 `-PublishDir`에는 두 영상과 디코더의 대응 소스·라이선스가 있어야 합니다.

## 배포판 폴더와 디스크 정리

배포판은 저장소 루트의 `dist/`에 만듭니다(Git 제외). `clean.bat`은 이 폴더와 예전 배포판, 시험용 빌드 산출물을 지워 용량을 확보합니다. 지우기 전에 목록과 크기를 보이고 확인을 받습니다. [사용법](docs/clean-bat.md).

```powershell
.\clean.bat
```

## 준비

- **.NET 10 SDK**를 설치하고 `dotnet --version`으로 확인합니다. `dotnetpj/global.json`은 10.0.100 이상인 .NET 10 SDK의 최신 기능 버전을 허용합니다.
- 첫 빌드·배포 시 NuGet 패키지와 대상 OS의 런타임을 내려받을 인터넷 연결이 필요합니다.
- 저장소의 `assets/game-data/`와 외부 갈무리11의 일반/굵은 TTF와 `fonts/Galmuri11-LICENSE.txt`, Noto Sans JP의 `fonts/NotoSansJP-VariableFont_wght.ttf`와 `fonts/NotoSansJP-License.txt`를 함께 체크아웃합니다. 데이터·글꼴은 빌드·배포 출력에 자동으로 복사됩니다.
- 현재 실행/검증 대상은 **Windows 10/11 x64**이며 리눅스·맥 GUI 지원은 후순위입니다. Vulkan 또는 DirectX 12를 지원하는 그래픽 드라이버가 필요합니다. 메인 메뉴 Options ▸ Graphics Mode(한국어 「그래픽 모드」)에서 고르며(`options.cfg`의 `graphicsApi`, 기본 Vulkan, 바꾸면 게임이 다시 실행됩니다) 둘 다 초기화하지 못하면 OpenGL로 실행하고 안내합니다.

dotnetpj의 빌드와 실행은 독립된 `assets/game-data/`를 사용하며 원본 실행 파일이 필요하지 않습니다. `originals/`는 저장소에 없는 분석용 자료입니다. 자산의 구성과 이관 기록은 [게임 데이터](assets/README.md)를 참고합니다.

## 개발용 빌드와 실행

```sh
dotnet restore dotnetpj/Netstorm.sln
dotnet build dotnetpj/Netstorm.sln -c Release --no-restore
dotnet test dotnetpj/Netstorm.sln -c Release --no-build
dotnet run --project dotnetpj/src/Netstorm.Game -c Release --no-build -- --window --set "currentLanguage=english"
```

처음에는 OS 언어를 따르고, 메인 메뉴 Options ▸ Language에서 여섯 언어 중 하나로 바꿀 수 있습니다(`--set "currentLanguage=english"`로 지정할 수도 있습니다). 한국어는 외부에 배치한 갈무리11, 일본어는 Noto Sans JP 글꼴로 출력합니다. 설정·진행은 사용자 루트의 `Saves/options.cfg`(Windows `%USERPROFILE%\Saved Games\Netstorm\Saves\`, Linux `$HOME/.netstorm/Saves/`)에 쓰며 설치 경로는 읽기만 합니다. 빌드 결과는 `dotnetpj/src/Netstorm.Game/bin/Release/net10.0/`에 생성됩니다. 일반 빌드는 빌드한 OS용 실행 파일을 만들며, 다른 OS용 바이너리는 아래의 `-r` 옵션으로 만듭니다.

## 런타임을 포함한 배포용 바이너리

게임 프로젝트에 `dotnet publish`를 실행합니다. 다음 명령은 Windows PowerShell과 Linux 셸에서 모두 사용할 수 있으며, Linux에서도 Windows exe를 만들 수 있습니다.

```sh
dotnet publish dotnetpj/src/Netstorm.Game/Netstorm.Game.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64
```

| 대상 | 출력 폴더 | 실행 파일 |
| --- | --- | --- |
| Windows 10/11 x64 | `dist/win-x64/` | `Netstorm.exe` |

`--self-contained true`는 .NET 런타임까지 포함하므로 실행할 PC에 .NET SDK나 런타임을 따로 설치할 필요가 없습니다. SDL2·OpenAL 네이티브 라이브러리, Vulkan·DirectX 12 바인딩(Vortice)과 셰이더 컴파일러(shaderc), `fonts/`, `game-data/`도 출력에 포함됩니다. 실행 파일은 함께 생성된 DLL·런타임 파일·글꼴·게임 데이터를 사용하므로 **출력 폴더 전체를 복사해 배포**합니다. 그래픽 드라이버와 Linux GUI 환경 등 OS의 실행 환경은 별도로 필요합니다.

실행할 PC에 .NET 10 런타임이 이미 설치되어 있다면 더 작은 배포물을 만들 수 있습니다. 위 명령의 `--self-contained true`를 `--self-contained false`로 바꾸고, 출력 폴더도 `dist/win-x64-fdd` 또는 `dist/linux-x64-fdd`처럼 구분합니다.

배포용 압축파일(zip)은 다음 스크립트로 만듭니다. 저장 위치를 생략하면 실행 중에 입력받고, 빈 값을 입력하면 취소합니다. 기본은 받는 PC에 .NET 10 런타임을 미리 설치하는 방식이며, `-SelfContained`를 붙이면 런타임까지 포함합니다. 임시 폴더에 게시하므로 저장소에 `dist/`를 남기지 않습니다. ZIP에는 cpppj Release로 빌드한 로컬 멀티플레이 서버 `R.exe`도 함께 들어갑니다(`-ServerExe`로 위치 지정, `-WithoutServer`로 제외, [서버 사용법](docs/dotnet-server-usage.md)). DLSS 파일이 없으면 ZIP을 만들지 않고 멈춥니다. 먼저 `dotnetpj\fetch-dlss.ps1`로 받거나, DLSS 없이 만들려면 `-WithoutDlss`를 붙입니다.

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
    NotoSansJP-VariableFont_wght.ttf
    NotoSansJP-License.txt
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

Linux에서 실행(WSL에서 메뉴·미션·전투·인트로 영상·모드를 확인했습니다. 인트로 영상과 모드는 `cmake`·`gcc`·`g++`가 있는 Linux에서 빌드해야 들어갑니다):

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

# 웹 판 실행 (HTML + JavaScript)

Node.js 22.13 이상(22.x 계열) 또는 24 이상이 필요합니다. 빌드·검사 도구는 `npm --prefix webpj ci`로 설치합니다. 필요한 에셋은 `webpj/www/data/`에 커밋돼 있습니다. 프로젝트 루트에서 다음 명령으로 정적 웹 서버를 시작한 뒤 브라우저에서 `http://localhost:9803/`을 엽니다.

```sh
npm --prefix webpj start
```

ESLint 검사는 `npm --prefix webpj run lint`, 운영 번들은 `npm --prefix webpj run build`, 개발 번들은 `npm --prefix webpj run build:dev`로 만듭니다. webpack은 생성 전에 전체 ESLint 검사를 기다리며 오류나 경고가 있으면 기존 번들을 보존하고 실패합니다. 자동 갱신과 직접 webpack 호출에도 같은 검사가 적용됩니다. [설정·기존 코드 예외 관리](docs/webpj-eslint-20261127.md)를 참조합니다.

`https://`나 `localhost`로 열면 브라우저에서 앱으로 설치할 수 있고, 한 번 연 뒤에는 네트워크 없이도 실행됩니다. 미션 음악은 처음 들을 때 받습니다. 배포한 폴더에서 직접 고칠 수 있는 파일은 `dist/homepage.js`뿐입니다([PWA](docs/webpj-pwa-3081-20261231.md)).

웹 언어는 Options ▸ Language에서 English/Korean/Japanese/German/French/Spanish를 고르고 저장할 수 있습니다. 일본어 글꼴은 Google Fonts CDN을 사용하며 적재에 실패하면 영어로 계속합니다. 독일어·프랑스어·스페인어는 원본 비트맵 글리프를 써서 추가 글꼴이나 외부 접속이 없습니다([6개 언어](docs/webpj-six-languages-20261129.md)). [일본어 지원/검증](docs/webpj-japanese-browser-support-20261127.md)·[외부 접속 경계](docs/webpj-external-access-20261105.md#9-일본어-google-fonts-경계-2026-11-27-wb04-e1412). Options에는 모드 관리(공통 모드 API v0.1.0, 기본 꺼짐)와 설정/진행 JSON 복사·불러오기 행이 있습니다([모드 사용법](docs/webpj-mod-options-20261128.md)·[JSON](docs/game-user-followups-20261128.md)).

자동 검사는 `npm --prefix webpj test`로 실행합니다. `assets/game-data/`의 원본 자료나 `assets/lang/`의 공통 번역이 바뀌면 `npm --prefix webpj run prepare-assets`로 `webpj/www/data/`를 다시 만들고, `npm --prefix webpj run check-assets`로 복사본을 점검합니다. 개발용 주소 인자로 `?lang=ko`(한국어)·`?lang=ja`(일본어)·`?lang=de`·`?lang=fr`·`?lang=es`, `?mute`(소리 끄기), `?aspect=16:9`(화면비)를 조합할 수 있고, `?map=savetheisland`는 게임 규칙 없이 지형만 보여 주는 개발용 화면입니다.

# Electron 판 실행 (elecpj, 개발 중)

webpj와 같은 Node.js(22.13 이상 22.x 또는 24 이상)가 필요하며, webpj의 webpack·ESLint를 빌려 쓰므로 webpj 의존성을 먼저 설치합니다. Electron 창 실행은 AGENTS.md의 별도 창 실행 확인 규칙을 따릅니다.

```powershell
npm --prefix webpj ci
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj start
```

창 없이 도는 검사는 `npm --prefix elecpj test`·`run lint`·`run port-map`·`run boundaries`이고, 실제 창을 띄우는 `run test:shell`·`test:quit`·`test:display`는 같은 실행 확인 규칙을 따릅니다. 설정·진행·로그는 Windows `%USERPROFILE%\Saved Games\Netstorm\`, 리눅스·맥 `$HOME/.netstorm/` 아래에 저장하고 Electron 자체 프로필도 그 아래 `ElectronProfile`에 둡니다. Electron은 45.5.0입니다. Windows 배포 ZIP은 `elecpj\package-windows-x64.bat`·`elecpj\package-windows-arm64.bat`에 파일명까지 포함한 저장 경로를 인수로 주거나 입력해 만들며(빈 값은 취소, 같은 이름의 파일은 보존하고 실패), 압축을 풀면 Node.js 설치 없이 `Netstorm.exe`로 바로 실행됩니다. x64는 압축 해제 뒤 실제 실행을, ARM64는 정적 검사만 마쳤습니다. 리눅스 ZIP은 `elecpj/package-linux-x64.sh`·`elecpj/package-linux-arm64.sh`로 같은 규칙에 따라 만들며(Python 3.9 이상 필요, `zip` 명령은 불필요), 압축을 풀면 `Netstorm`으로 바로 실행됩니다. x64는 WSLg와 Debian(Wayland·X11)에서 압축 해제 뒤 실행을 확인했고(사용자 이름공간이 막혀 setuid 도우미가 필요한 환경에서 공백 있는 폴더에 풀었다면 `run-netstorm.sh`가 안내하는 대로 폴더를 옮기거나 도우미를 시스템 경로에 설치합니다), ARM64 실기기 실행과 맥 배포 스크립트의 macOS 실행은 아직입니다(EL-11). LAN을 직접 확인하는 순서는 [LAN 확인 절차](docs/elecpj-lan-user-check-20261222.md)에 있습니다(같은 PC에서 두 개를 띄우면 참가자 게임 포트를 바꿔야 합니다). [elecpj 사용법](elecpj/README.md)

# 주요 문서

- [cpppj·공통 인수인계](LEFT_JOBS.md) / [dotnetpj 인수인계](LEFT_JOBS.dotnetpj.md) / [webpj·elecpj 인수인계](LEFT_JOBS.webpj.md): 최신 상태와 앞으로 할 작업. 지난 단위의 상세 이력은 [LEFT_JOBS.old.md](LEFT_JOBS.old.md)(cpppj·공통), [LEFT_JOBS.dotnetpj.old.md](LEFT_JOBS.dotnetpj.old.md)(dotnetpj), [LEFT_JOBS.webpj.old.md](LEFT_JOBS.webpj.old.md)(webpj·elecpj)에 있습니다.
- [cpppj M8 최종 배포 관문 보고](docs/exe/cpp-m8-final-gate-1327-20261122.md): 제품 1326 기준 빌드·ZIP·배포본 실행·외부 접속 감사 결과(이전 제품 1310 기준은 [1311 보고](docs/exe/cpp-m8-final-gate-1310-20261114.md))
- [해상도 정책](docs/resolution-policy-1280-20261128.md): AGENTS 4·8차 변경(화면비별 1280 폭 상한·FSR 출력)의 세 프로젝트 공통 기준과 cpppj 1384 근거
- [공통 모드 API v0](docs/netstorm-common-mod-api-v0-20261128.md): webpj가 기준 구현하고 cpppj(1396~1429 완료)·dotnetpj가 QuickJS로 따르는 14차 모딩 계약([cpppj 계획](docs/exe/cpp-modding-plan-20261129.md)). MOD 개발 문서는 [moddev](moddev/README.md)(튜토리얼과 API, 한국어·영어·일본어)이며 dotnetpj·elecpj 배포판에도 들어 있음
- [게임 도움말](helps/index.html): 게임 소개, 플레이 방법, 유닛 설명(한국어·영어·일본어)
- [elecpj 계획](docs/elecpj-plan-20261201.md): Electron 판의 AGENTS 요구 정리·폴더 구조·EL 단계와 결정 대기. 명령과 실행 구조는 [elecpj/README.md](elecpj/README.md)
- [6개 언어 확장](docs/language-expansion-20261129.md): 원본 CD/10.78 번역 조사 결과와 독일어·프랑스어·스페인어 공통 번역 자료, cpppj 1392~1394 근거
- `tools/port_inventory.py`: cpppj 소스 대비 dotnetpj·webpj의 남은 이식량을 영역별로 집계하는 도구(`python -X utf8 tools/port_inventory.py`). 두 인수인계의 단계별 남은 양 표를 다시 만들 때 씁니다.
- [TODO.md](TODO.md): cpppj·dotnetpj·webpj/elecpj의 목표 프롬프트(각 인수인계의 작업을 끝까지 진행하는 지시와 건너뛸 검사)
- [C++ 복원 로드맵](docs/cpp-roadmap.md) / [실제 플레이 복원 계획](docs/cpp-playable-plan.md): 개발 단계와 복원 계획
- [cpppj → dotnetpj 이식 계획](docs/dotnet-cpp-port-plan-20261016.md): 이식 단위(W 번호)와 근거 목록. 현행 순서(R0~R11)와 단계별 체크 목록은 [dotnetpj 인수인계](LEFT_JOBS.dotnetpj.md) 1절이 우선합니다.
- [게임 데이터](assets/README.md): 자산 구성·출처·빌드 포함 방식
- [원본 실행·별도 창 확인 규칙](docs/execution-confirmation.md): AI 작업의 실행 조건

# License

MIT License
Copyright (c) 2026 HJOW
