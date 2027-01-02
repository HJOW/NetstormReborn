# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

**현재 상태(2027-01-03, E3097까지).** E3097은 난이도 배율과 스커미시 시작 섬이다([기록](docs/ai-cadence-1615-20270102.md)). elecpj E3097 배포본(Windows·Linux, x64·ARM64)을 만들어 x64 두 개를 실행해 확인했다. webpj 배포본도 E3097(전체판·축소판)이다([배포 기록](docs/release-20270103.md)). elecpj 맥(Apple Silicon) 배포본도 E3097로 만들었고([기록](docs/release-20270103.md#elecpj-mac)) 창을 띄우는 실행 확인만 남았다(EL-MAC-05). 아래 문장은 E3096까지의 설명이다. 맥에서 처음으로 시험·배포·실행을 마치고 커스텀 맵 편집과 앱 아이콘의 맥 결함을 고쳤다([E3096](docs/elecpj-macos-3096-20270102.md)). 아래에 "배포하지 않음"이라고 적힌 E3088~E3095의 변경이 모두 들어 있다. 공개 웹 사이트에 올리는 것은 사용자가 한다. 시나리오 편집과 스커미시 설정이 웹 기반 창으로 바뀌었다([E3095](docs/web-setup-panels-e3095-20270101.md)). 화면이 느리면 폭발이 남은 채 "Twisted Tide"의 패배 창이 뜨던 결함을 고쳤다([E3094](docs/keep-island-results-endless-dn2524-cp1612-20270101.md), 전체 회귀는 다시 돌리지 않고 관련 시험만 통과, 배포하지 않음). "Twisted Tide"에 승패 창의 실적, 패배 연출, 무한 모드 스테이지를 넣었다([E3093](docs/keep-island-results-endless-e3093-20270101.md), 배포하지 않음). 23차 웹 커스텀 맵이 끝났다. 네 판본이 서로의 맵을 열고 오프라인에서도 만들 수 있다([E3092](docs/webpj-custom-map-finish-3092-20270101.md), 소스에만 있고 배포하지 않음). 웹 커스텀 맵에 저장하지 않은 변경을 묻는 창을 넣고 편집 화면을 Test Battle까지 확인했다([E3091](docs/webpj-map-editor-play-3091-20270101.md), 배포하지 않음). 웹의 메인 메뉴에 Edit가 생겨 새 맵을 만들거나 `nsmap` 파일을 불러와 편집하고, 저장하면 파일을 내려받는다([E3090](docs/webpj-edit-menu-3090-20270101.md), 소스에만 있고 배포하지 않음). 편집 모듈 100개를 두 판본이 함께 쓰는 `webpj/www/editor`로 옮겼다([E3089](docs/webpj-shared-editor-3089-20270101.md), 동작 변화 없음). 웹과 함께 쓸 수 있게 elecpj 편집기에서 LAN을 나눴다([E3088](docs/elecpj-solo-editor-3088-20270101.md), 동작 변화 없음). elecpj 편집기의 저장 창에서 입력 칸이 창 밖으로 나오던 결함을 고쳤다([E3087](docs/fort-name-window-20270101.md)). E3086과 E3087은 새 배포 ZIP 네 개(Windows·Linux x64·ARM64)에 들어 있다([배포 기록](docs/release-20270101.md), ARM64는 실행하지 않음). elecpj의 Edit 맵 목록을 검색과 화살표 페이지 버튼이 있는 새 창으로 바꿨다([E3086](docs/elecpj-map-list-3086-20270101.md)). 웹 판을 앱으로 설치하고 네트워크 없이 실행할 수 있게 했다([E3081](docs/webpj-pwa-3081-20261231.md), [0.27](#web-pwa)). elecpj 번들은 그때 바이트까지 그대로였다. elecpj 배포 ZIP 네 개(Windows·Linux x64·ARM64)를 E3085로 새로 만들어 `dist/`에 두었다([배포 기록](docs/nsmap-release-20261231.md), ARM64는 실행하지 않음). 커스텀 맵 `nsmap`(E3084)이 들어 있다. 21차에 난이도별 시작 자금, Arc Spire 업그레이드, 6번째 웨이브부터의 난이도 심화, 업그레이드 비용을 넣은 회수 금액을 넣었다([E3080](docs/keep-island-balance-e3080-20261230.md)). 희생 의식과 대기실의 음악이 그 상황이 끝날 때까지 이어진다. elecpj는 메뉴에서 바로 메타로 들어가면 대기 곡이 나오지 않던 것도 고쳤다([E3079](docs/scene-music-1600-e3079-20261230.md), CM-AUD-1). 최종 코드 전체는 webpj 7,671건, elecpj 4,165건, 실패 0이다(E3080과 [옛 자료 값 정리](docs/keep-island-balance-dn2514-cp1601-20261230.md) 뒤). 이 수정이 든 [배포 ZIP 여섯 개](docs/scene-music-1600-e3079-20261230.md)(웹 전체·축소, elecpj Windows·Linux x64·ARM64)를 만들었고 ARM64는 실행하지 않았다. 같은 날 소스 점검에서 주석만 보완했다([점검 기록](docs/source-audit-20261230.md)). 21차 공중 적이 좌우로 퍼져 나오게 하고([E3078](docs/keep-island-air-spread-e3078-dn2513-20261230.md), 사용자 요청) 붉은 다리의 잘못 고른 조각을 고쳤다([E3077](docs/keep-island-bridge-e3077-dn2512-20261230.md), 사용자 제보). 21차 유닛 업그레이드를 새 정책(최고 10레벨, 20% 복리, 사정거리 10%씩 3레벨까지)으로 바꿨다([E3076](docs/keep-island-upgrade-e3076-dn2511-20261230.md)). 웹의 메인 메뉴와 도움말을 키보드와 스크린 리더로 쓸 수 있게 했다([E3074](docs/webpj-menu-accessibility-3074-20261230.md)). 업데이트·기술 지원 팁을 지우고 메인 메뉴 도움말에 "지식"을 넣었다([E3072](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md)). 번들 밖의 `homepage.js`로 메인 메뉴에 버튼을 더하거나 클릭을 바꿀 수 있게 했다([E3071](docs/webpj-elecpj-homepage-3071-20261230.md)). 21차 캠페인의 플레이 의견 여섯 가지(출현 간격, 승리 창, 길 옆 건물 때문에 멈추는 적, 간헐천 2배, 도착 폭발, Arc Spire 가격)를 반영했다([E3070](docs/keep-island-fixes-e3070-dn2509-20261230.md)). 21차 캠페인의 적 경로를 다리 조각을 이은 모양으로 바꿨다([E3069](docs/keep-island-path-e3069-dn2508-20261229.md)). 21차 캠페인의 적을 3배로 늘리고 많은 웨이브는 세 조로 나눴으며, 웨이브마다 적 HP를 6%씩 더하고, 적의 경로를 약해지지 않는 검붉은 다리로 바꾸고, 썬 워크샾을 레벨 III으로 시작하게 하고, 이름을 "Twisted Tide"로 바꿨다([E3068](docs/keep-island-tide-e3068-dn2507-20261229.md)). 업그레이드한 유닛이 늘어난 사거리를 끝까지 쓰게 고치고, 메뉴 행을 워크샾과 같은 모양으로, 캠페인의 한국어 이름을 「뒤틀린 물결」로 바꿨다([E3067](docs/dotnet-canon-2505-20261229.md)). 21차 캠페인에서 공격 시설과 제네레이터를 레벨 3까지 업그레이드할 수 있다([E3066](docs/webpj-elecpj-keep-island-upgrade-3066-20261229.md)). 21차 캠페인의 시작 자금을 1000으로, 간헐천을 멀리, 경로를 2배로 바꿨다([E3065](docs/webpj-elecpj-keep-island-tuning-3065-20261229.md)). 개선 AI의 사제가 위험한 채집·건설을 피하고 신전 곁에 머문다([E3064](docs/webpj-elecpj-ai-priest-safety-3064-20261229.md)). MCP에 메시지 창 조회·클릭과 플레이 조회를 더하고, 웹 한국어 번역표에 빠져 있던 184개 항목을 채웠다([E3063](docs/webpj-elecpj-mcp-dialog-view-3063-20261229.md)). 건설 메뉴·전투 안내·채팅 도우미에 남아 있던 영어를 다섯 언어 표에 보충했다([E3062](docs/build-menu-translation-3062-20261229.md), cpppj·DN과 같은 표). 21차 새 캠페인을 webpj·elecpj에 구현했다([E3055](docs/webpj-keep-your-island-3055-20261229.md), [E3058](docs/elecpj-keep-your-island-3058-20261229.md)). 간헐천 아랫부분이 잘려 보이던 제보는 E3061에서 고쳤다([근거](docs/webpj-keep-island-geyser-3061-20261229.md)). webpj는 브라우저에서 플레이할 수 있고 고정 cpppj 기준선의 이식 잔여가 0이다. elecpj는 개발 실행과 Windows x64·Linux x64 ZIP에서 싱글플레이·편집·LAN 전투·단독 서버가 동작하고, 첫 실행 인트로 영상도 여섯 언어에서 나온다([E3035](docs/elecpj-intro-movie-3035-20261226.md), 네 언어의 영어 영상은 [E3036](docs/originals-free-build-20261227.md)). 2026-12-26 사용자 결정인 [다른 네트워크 참가자 받기](#el-remote-players)는 구현했고(E3028) 실제 다른 네트워크의 확인이 남았다. cpppj 1580까지의 변경은 [모두 반영했다](#cpp-1577-1580)(E3027·E3029). 영어 대체 재생용 네 언어 [자막과 실제 창 검증](docs/elecpj-intro-subtitles-20261228.md)은 E3047에서 마쳤다. 사용자·다른 장치 확인이 남았다. 이번 정리 전 전문은 [E3034 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034)에 있다.

**목적 변경(2026-12-27 사용자).** 프로젝트의 주 목적이 원본 복각에서 버그 수정·경험 개선·새 콘텐츠 추가로 바뀌었다([공통 기준](LEFT_JOBS.md#project-purpose)). webpj의 복각은 사실상 끝났고 캠페인 스테이지 플레이도 마쳤다는 사용자 판단에 따라, 원본과의 동일성만을 위한 새 작업은 만들지 않는다. 지금 등록된 버그·개선 작업은 아래 표가 전부이고, 새 콘텐츠는 정해진 항목이 아직 없다. elecpj는 웹 소스를 공유하므로 같은 기준을 쓰며, 멀티플레이의 두 PC 확인은 그대로 남는다. dotnetpj에서 드러난 [체감 차이](LEFT_JOBS.dotnetpj.md#dn-experience)가 웹에도 있는지는 확인하지 않았다. FSR 3.1은 dotnetpj 전용이다. E3037은 프랑스어·스페인어·일본어에서 유닛 정보 창이 비던 번역표 결함을 고쳤다([근거](docs/dotnet-canon-2486-20261227.md)).

| 구분 | 할 일 | 자세히 |
| --- | --- | --- |
| 앞선 작업(2027-01-01, 완료) | **[23차 webpj용 커스텀 맵](#web-custom-map)(WB-CMAP-1~6).** 웹의 Edit에서 맵 생성·`nsmap` 불러오기·취소를 고르고, 저장은 파일 내려받기로 한다. 첫 단위(편집기에서 LAN 나누기)는 [E3088](docs/elecpj-solo-editor-3088-20270101.md)에서, 공유 모듈 옮기기는 [E3089](docs/webpj-shared-editor-3089-20270101.md)에서, 맵 생성과 불러오기는 [E3090](docs/webpj-edit-menu-3090-20270101.md)에서, 편집 화면과 Test Battle 확인은 [E3091](docs/webpj-map-editor-play-3091-20270101.md)에서, 교차 확인과 도움말은 [E3092](docs/webpj-custom-map-finish-3092-20270101.md)에서 끝났다. 웹 배포본은 아직 만들지 않았다 | [0.30](#web-custom-map) |
| **다음 작업** | 등록된 구현 작업은 없다. [모든 행동의 난이도 배율과 시작 섬](#wb-aicad)은 [E3097](docs/ai-cadence-1615-20270102.md)에서 끝났다. 시나리오 편집과 스커미시 설정의 웹 기반 창([WB-PANEL](#web-panels))은 [E3095](docs/web-setup-panels-e3095-20270101.md)에서 끝났고 배포본에도 들어 있다([배포 기록](docs/release-20270102.md)). 함께 등록한 21차 캠페인의 승패 창 실적·패배 연출과 무한 모드([WB-KYIS-17·18](#keep-your-island))는 [E3093](docs/keep-island-results-endless-e3093-20270101.md)에서 끝났다 | [공통 등록](LEFT_JOBS.md#kyis-results-endless) |
| 앞선 작업(2027-01-01, 완료) | **[커스텀 맵 목록 창 개편](#editor-map-list)(EL-MAPLIST-1~2, elecpj만)이 [E3086](docs/elecpj-map-list-3086-20270101.md)에서 끝났다.** 일본어에서 맵이 편집기로 열리지 않던 결함도 고쳤다. 전체 회귀와 배포본도 E3087에서 끝났다([배포 기록](docs/release-20270101.md)) | [0.29](#editor-map-list) |
| 앞선 작업(2026-12-31 등록, 완료) | **[22차 커스텀 맵 새 포맷 `nsmap`](#nsmap)은 elecpj 구현이 [E3084](docs/elecpj-nsmap-3084-20261231.md)에서 끝났다(EL-NSMAP-1~4).** 배포본(EL-NSMAP-5)도 E3085에서 끝났다([배포 기록](docs/nsmap-release-20261231.md)). webpj는 제외다. 다음 단위 번호는 E3094다. 2026-12-31 요청인 웹 앱(PWA) 설정은 [E3081](docs/webpj-pwa-3081-20261231.md)에서 끝났고(Firefox 확인은 E3082, `homepage.js`가 빠져 실패하던 `smoke.spec.js` 수정은 E3083) 실제 기기 확인(UV-8)만 남았다. 웹 배포 ZIP은 사용자 결정으로 아직 만들지 않았다. [WB-KYIS-16·EL-KYIS-05 21차 추가 조정](#keep-your-island)은 E3080에서 끝났다. 붉은 다리는 사용자가 그대로 두기로 정했다([CM-KYIS-17](LEFT_JOBS.md#keep-your-island-balance-3)). 그 앞에 등록된 webpj의 두 작업은 끝났다: `homepage.js` 2차 메뉴([E3073](docs/webpj-elecpj-homepage-submenu-3073-20261230.md)), 메인 메뉴·도움말의 웹 접근성([E3074](docs/webpj-menu-accessibility-3074-20261230.md)) — [0.26](#web-menu-a11y). 앞서 등록한 2026-12-30의 메인 메뉴 추가 요구(팁 삭제·"지식"·`homepage.js`)는 E3071·E3072에서 마쳤다. 남은 것은 사용자·장치 확인이다 | [0.25](#main-menu-additions)·[사용자 개입](#user-needed) |
| 지금 이 PC에서 할 수 있는 일 | **자동으로 할 수 있는 새 작업은 없다.** 작은 것으로 가끔 실패하는 시험의 기준 정하기(WB-E2E-PLAY-1, [E3095](docs/web-setup-panels-e3095-20270101.md))가 있다. 21차 새 캠페인 [WB-KYIS·EL-KYIS](#keep-your-island)의 첫 구현은 E3058에서 마쳤다. [EL-SUB](#el-sub)는 E3047에서 완료했다. 실제 창 종료 지연은 재발할 때 원인을 판별한다(EL-5-01). Linux x64는 [E3041](docs/elecpj-linux-3041-20261228.md)에서 끝나 사람 확인만 남았다. 정기 회귀는 0.1절을 따른다 | [진행 순서](#next) |
| 사용자가 할 일 | 21차 캠페인 체감과 완주([WB-KYIS-07](#keep-your-island)), 웹 직접 플레이(UV-1), Electron 편집·LAN·미션 확인(UV-2), 문장 검수(UV-3), 최종 엔딩(UV-6), 어려움 이상 개선 AI 상대(WB-AI20-02·EL-AI20-02) | [사용자 개입](#user-needed) |
| 장치가 필요한 일 | 물리 모니터·소리·터치(UV-4), PC 두 대·다른 네트워크·다른 GPU·Windows/Linux ARM64·Linux 실행, 맥의 LAN과 소리(UV-5) | [0.13](#verification-bundles) |
| 보류(지시가 있을 때까지 착수하지 않음) | EL-9-89 채팅 줄 18픽셀, WB-AI20-03(= cpppj CP-AIDEF-1), 16차 | [보류 목록](#on-hold) |

<a id="user-decisions-20261226"></a>

**계속 유효한 2026-12-26 사용자 결정 네 가지**([공통 기록](LEFT_JOBS.md#user-decisions-20261226)). 현행 AGENTS.md는 `837956303`(2026-12-30, 21차 시작 자금과 Arc Spire 업그레이드 → [WB-KYIS-16](#keep-your-island))이다. 그 앞은 `b35b045a9`(배포판은 `dist`에 생성), `69e76d135`(업그레이드 정책 → WB-KYIS-13), `32d55af05`(2026-12-29, 21차 이름 변경)이고 그 앞이 `a9fee3170`(21차 유닛 업그레이드 → [WB-KYIS-09](#keep-your-island))이다. `2645d9333`의 변경은 네트워크 조항을 바꾸지 않았다. 원격 접속은 일반 LAN 범위에 대한 구체적 승인 예외로 보존하고, 대기실까지 임의로 확대하지 않는다.

1. "elecpj LAN 서버가 다른 네트워크 참가자도 받음." → D-EL-11을 닫고 [EL-RMT-01~08](#el-remote-players)을 등록했다. 구현은 [E3028](docs/elecpj-remote-participants-3028-20261226.md)에서 마쳤고, 대기실은 같은 네트워크만 받기로 확정했다(EL-RMT-08). 실제 다른 네트워크 확인(EL-RMT-07)이 남았다.
2. "18픽셀 차이 맞추는 건 보류." → [EL-9-89](#el-9d)를 [보류](#on-hold)로 옮겼다.
3. "일본어 글꼴은 NotoSansJP 를 사용해야 함." → webpj(CDN Noto Sans JP, `www/assets/japanese-asset-config.js`)와 elecpj(`fonts/NotoSansJP-VariableFont_wght.ttf`, `src/platform/game-platform.js` 43행)는 이미 그렇게 쓴다. 바꿀 것이 없다. [공통](LEFT_JOBS.md#japanese-font)
4. 첫 실행 인트로 언어: 처음에는 "일단 보류"였고, 같은 날 "영어판과 독일어판은 기존 그대로, 그외 언어는 영어판으로"로 정했다 → 공통 [D14](LEFT_JOBS.md#d14-intro-language). elecpj는 E3036에서 적용했고 webpj는 인트로 영상이 없다(E1202 제외).

<a id="resume-check"></a>

**재개 전 확인.**

- **정기 전체 회귀:** 최신 결과와 다음 차수는 0.1절 표만 따른다. 세는 규칙은 0.5절 5번이다.
- **미해결 원인:** ① E2805 웹 Node26 첫 실행에서 `webpj/tests/path-search.test.mjs`가 852초 동안 끝나지 않아 중단됐다. 그 뒤 회차에서는 재발하지 않았다. 재발하면 `npm test`의 `--test-force-exit`를 뺀 실행과 비교한다([E2805](docs/webpj-elecpj-regression-2805-20261219.md)). ② E2636 Electron 전체 첫 실행의 MCP 첫 페이지 빈 목록(7.4절 EL-7). ③ `cpp-runtime-title`의 Connect70 시험이 전체 부하 때 한 번 실패했다(E2927 무렵, 단독 3/3). 2026-12-26 E3035의 전체 회귀에서도 한 번 재발했고 단독과 다음 전체 실행에서는 통과했다. 이 시험만 실제 소켓을 열며, 다음에 실패하면 제품이 띄운 안내 문구가 실패 메시지에 나온다.
- **유지되는 제한:** 편집기의 유닛·다리 실제 배치 시험은 사용자 지시로 하지 않는다(EL-8-03·04, UV-2). 실제 창은 `NETSTORM_USER_DATA`를 격리한다([D13](LEFT_JOBS.md#decisions)). `extracted/` 미러·초안의 junction(`LinkType`)을 확인한다. 정기 전체 회귀 중에는 추적 소스 변경·번들 빌드·다른 전체 회귀·실제 창 실행을 겹치지 않는다.
- **교차 도구:** 구현 간 LAN 교차는 `elecpj/tools/smoke-lan-cross.mjs`·`cpp-lan-side.py`, 메타 cpppj 교차는 `smoke-meta-cpp-cross.mjs`(`CROSS_CASE`, 단독 Node 서버는 `CROSS_ROOT=node`), 메타 DN 교차는 `smoke-meta-dn-cross.mjs`다. DN용 선택지 목록은 [0.21](#mp-server-ip)에 있다. CPP 쪽은 Git 제외 Release `Netstorm.exe`·`R.exe`를 쓰므로 결과에 제품 번호를 적는다(현재 소스 1579). 참가한 DN의 워크샾 배치(`CROSS_DN_BUILD=1`·`CROSS_DN_WORKSHOP=1`)는 누른 뒤 건물이 생겼는지 보고 다음 자리로 간다(2026-12-28). 이때 `CROSS_BUILD`를 함께 켜면 신전을 두 번 지으려다 실패하니 켜지 않는다.
- **Linux 확인:** 2026-12-27 사용자가 WSL을 재설정해 `Ubuntu-26.04`가 다시 시작한다. Linux x64는 이 PC의 작업 대상이다([EL-LNX](#el-lnx), [환경과 절차](#wsl-linux)).

**구조(2026-12-15 재편).** 남은 체크는 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(예 `EL-9-01`·`M4-03`)을 쓰고 검증은 [0.13 검증 묶음](#verification-bundles)(EV·WV·UV)으로 묶는다. 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 찾는다.

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** 위 표 → [재개 전 확인](#resume-check) → 0.1 현재 값·[다음 작업](#next) → [0.13 검증 묶음](#verification-bundles) → [7절 Electron 진행판](#elecpj) → 0.5 작업 절차.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-26 E3035)

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 시작 그림·클릭하여 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로와 스커미시, 최종 승리 엔딩이 동작한다. 생산·건설·주문·승패 흐름·진행 저장, 길게 눌러 오른쪽 클릭과 조각 회전 버튼, 5단계 난이도, 어려움 이상의 개선 AI(E3011·E3012)를 쓸 수 있다. | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 웹 기능에 더해 해상도/전체화면, FSR 1.0·안티앨리어싱, 향상된 에셋(E3015·E3016), Edit·Test Battle·시나리오 편집, 사용자 제작 미션(E3020), 내장 서버·LAN 대기실·전투·희생 보상·재접속, 메타 검색과 서버 IP·포트 직접 접속(E3007), 단독 Node 서버(E2987·E3014), 로컬 MCP가 동작한다. Linux x64 ZIP은 E2938까지, 맥(Apple Silicon) ZIP은 E3096에서 실행했고 Windows·Linux ARM64는 실행하지 않았다. | 게임 코어는 웹 판정을 공유하고 파일·패킷·저장 자료는 CPP와 대조했다. LAN 시작·재접속은 CPP 세 창의 같은 입력 재생과 Session·객체 풀·난수까지 일치하고(E2895~E2978), 메타 기하·투영 float도 비트까지 일치한다(E3003·E3006). cpppj·dotnetpj와 한 PC에서 두 방향으로 교차했다. PC 두 대의 메타 전투·다른 GPU·사용자 확인이 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **LAN 검증 층(7.4절 EL-9):** 모듈 port·CPP/Node 대조, 한 프로세스 두/세 제품 Client 검사, CPP 같은 입력 재생, 실제 두 창 관측, 구현 간 교차를 구분한다. 한 층의 일치를 다른 층으로 확대하지 않는다. [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [두 창 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [두 창 재접속](docs/elecpj-packaged-resume-2020-20261212.md)

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | 최신 소스·ZIP 1593/11.01, 기본 전체 5,590/5,590([1593](docs/cpp-canon-1593-20261230.md)). WB/EL 반영 판정은 [3.6](#cpp-1577-1580). 웹 대응표 기준선은 제품1579 `f99bf84d7`(E3029), 오라클 기준선은 제품1313 `225553df`다. |
| 웹 대응표 | 1,196행·대상1,032(port300·session732)·제외164·partial/todo0·오류0. 기준선 뒤 편집기 제외 1개(2026-12-28 E3050 `port-map` exit0). |
| Electron 대응표 | 239행: port140·adapt47·partial38·todo0·skip13·제외1, 원천과 일치(2026-12-26 E3035). 이 검사는 원천 행만 보고 cpppj 변경이 반영됐는지는 보지 않는다. |
| 번들·자료 | 웹 커밋 번들6,324,558바이트(E3081, 웹 소스와 같은 커밋이라 신선함, 한도9.9MB). 서비스 워커의 판 번호도 `npm run build`가 함께 갱신하며 `npm run check-pwa`로 본다. `check-assets` 통과(2026-12-31). 웹 fixture manifest1,353항목. Electron renderer·host 번들은 Git 제외다. |
| 공유 경계 | 56파일·직접 throw28곳/15파일(2026-12-26 `boundaries`). 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| 전체: Electron 맥 E3096(2027-01-02, Node 24) | 4,201건 가운데 4,196 통과, 5 제외(Windows 전용 4·원본 EXE 1), 실패 0. Node 24의 `node --test`가 결과를 빠뜨려 파일마다 직접 실행했다. [기록](docs/elecpj-macos-3096-20270102.md) | — |
| 정기 전체: Electron E3096(2027-01-02, HJOW-Athlon, Node 26, 사용자 요청) | 4,201/4,201, 취소·skip 0, 617초(재생 9개 분리). 커밋 `6485fbd0a`. lint·대응표·경계 통과, 사용자 저장 폴더 불변. 실제 창 확인은 하지 않았다. 그 앞은 E3095 4,199건([기록](docs/web-setup-panels-e3095-20270101.md)) | 0/3 |
| 정기 전체: 웹 Node26 E3095(2027-01-01) | 7,709건, 취소·제외 0. 첫 실행의 2건 실패(새 모듈의 대응표 미등록)를 고치고 그 시험들을 다시 돌렸다. `check-assets`·lint·`check-pwa`·`check-bundle` 통과. [기록](docs/web-setup-panels-e3095-20270101.md). 그 앞은 E3093 7,708건 | 0/4 |
| 정기 전체: 웹 Node22 E3072(2026-12-30) | 7,653/7,653, 289초, 실패·취소·제외 0. 사용자 요청으로 실행. [실행 기록](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md). 그 앞은 E3060 7,616 | 0/8 |
| 고정 시각 L2/L3 E1912 | 기존 메뉴·L2 9/9·허용 AI·튜토리얼 L3 5/5·캠페인16개 시작·대기16/16(WB-LPRC-3a). E1876의 기존 실패9건은 E1881~E1884에서 원인/허용 범위 집중 재생으로 마감. E3027에서 AI가 나오는 넷(1-1 AI 12,000프레임, 1-4·2-4 대기, 2-2·3-4 대기)을 다시 맞췄다 | 전 구간 재실행 아님 |
| 단위별 집중 검사 | 단위마다 필요한 집중/연관·lint/build·번들 일치·대응표/경계를 확인했다. 수치는 단위 문서에 있다 | — |

차수는 각 묶음의 마지막 성공 뒤에 끝난 비회귀 단위를 센 값이다. 실패하거나 중단한 첫 실행은 정기 완료로 합산하지 않는다.

<a id="next"></a>

#### 다음 작업

**2026-12-24 사용자 지시(유지): 캠페인 완주나 플레이가 필요한 확인(자연 승리·완주·최종 엔딩 등)은 모두 연기하고 사용자가 직접 플레이한다.** 아래 순서만 자율로 진행한다.

- **실행 확인 기준:** 실제 게임·원본·cpppj·Electron 창을 띄우는 검증은 AGENTS 예외 호스트(vm-debian-codex·VM-W11-Codex·HJOW-Athlon)에서는 자율로, 그 밖의 PC에서는 실행 목적·필요성을 설명해 사용자 확인을 받은 뒤 진행한다(`NETSTORM_USER_DATA` 격리는 어디서나 필수).
- **정기 전체 회귀:** 0.1절 표가 도래하면 아래 단계 사이에 끼운다. 회귀만 한 단위와 주기 정정은 세지 않는다(0.5절).
- 막히면 사유를 해당 체크에 기록하고 다음 번호로 넘어간다.

**[21차 캠페인 "Twisted Tide"](#keep-your-island)의 첫 구현과 자동 확인은 끝났다(2026-12-29, E3055~E3058).** 2026-12-30의 추가 조정(WB-KYIS-16·EL-KYIS-05)도 E3080에서 끝나 사용자의 플레이가 남았다. 2026-12-29에 등록한 두 공통 작업([MCP 메시지 창 도구](#mcp-dialog-play), [개선 AI의 사제 안전](#ai-priest-safety))도 끝났다.

2026-12-30에 등록한 [메인 메뉴 추가 요구](#main-menu-additions)도 E3071·E3072에서 모두 끝났다.

2026-12-31에 등록한 [22차 커스텀 맵 새 포맷 `nsmap`](#nsmap)은 elecpj 배포본까지 끝났다.

2027-01-01에 등록한 [23차 webpj용 커스텀 맵](#web-custom-map)은 E3088~E3092에서 모두 끝났다.

**2027-01-01에 새로 등록한 네 가지가 모두 끝났다.** 승패 창 실적·패배 연출(WB-KYIS-17)과 무한 모드(WB-KYIS-18)는 [E3093](docs/keep-island-results-endless-e3093-20270101.md)에서 끝났고, [웹 기반 설정 창](#web-panels)(WB-PANEL-1~4·EL-PANEL-1)은 [E3095](docs/web-setup-panels-e3095-20270101.md)에서 끝났다. 네 가지는 [공통 등록](LEFT_JOBS.md#kyis-results-endless)에 모았다. 이 순서는 에이전트의 제안이고 사용자가 바꿀 수 있다.

<a id="next-elecpj"></a>

**elecpj 재개 순서**

1. **[EL-SUB 인트로 번역 자막](#el-sub) 완료.** 공통 자료 E3045, 표시·배포 E3046, 여섯 언어 두 해상도의 실제 창 E3047.
2. **EL-5-01 종료 지연 관찰.** 다른 실제 창 검증 때 종료 시간·프로세스 생존을 함께 기록한다. 지연이 재발하면 측정 도구로 원인을 구분한다. 미재현을 이유로 닫지 않으며 반복 종료 시험만을 계속할 필요는 없다. [EL-5](#el-5)
3. **두 컴퓨터의 메타 전투(끝남).** 시작·교차·복귀(EL-9-65·88·82)는 [E3043](docs/elecpj-meta-two-pc-3043-20261228.md), 복구·입력 중 시작(EL-9-13·EL-CP1518-1)은 [E3044](docs/elecpj-external-dictionary-3044-20261228.md)에서 Windows와 WSL로 확인했다. 원격 EL-RMT-07은 서로 다른 네트워크가 따로 필요하다.
4. **EL-RMT-08 완료.** 메타를 거치지 않는 대기실은 같은 네트워크만 받는다(2026-12-28 사용자 결정).
5. **Linux x64는 [E3041](docs/elecpj-linux-3041-20261228.md)에서 자동으로 할 수 있는 확인을 마쳤다.** 남은 것은 사람이 듣는 소리와 한글 입력기다([EL-LNX-03](#el-lnx)).
6. **정기 회귀는 0.1절 차수에 맞춰 수행.** Electron·웹 전체는 E3035에서 완료했다. ARM64 확인은 해당 장치가 있을 때 한다. 맥은 [E3096](docs/elecpj-macos-3096-20270102.md)에서 확인했다.

메타 안내 EL-CP1579-01·EL-RMT-01~06·EL-MODDEV-1은 완료했다. E3031의 macOS 패키지 실물 확인은 [E3096](docs/elecpj-macos-3096-20270102.md)에서 끝났다.

<a id="next-webpj"></a>

**webpj 재개 기준.** 남은 자동 구현은 [23차 커스텀 맵](#web-custom-map)뿐이다. [WB-KYIS-16](#keep-your-island)은 E3080에서 끝났다. 캠페인의 첫 구현은 E3057에서 끝났다. WB-CP1577-01~04·WB-CP1579-01(E3027), WB-PMAP-01(E3029), 정기 전체(E3030)는 끝났다. 다음 회귀는 0.1절 차수에 따른다. 공유 소스를 새로 바꾸면 양쪽 집중/연관 검사·lint/build·대응표·분리/번들 신선도를 함께 확인한다. 사용자 직접 플레이·번역·물리 환경 확인은 아래 묶음에 남긴다.

<a id="on-hold"></a>

**보류 목록** (사용자 지시가 있을 때까지 착수하지 않는다)

- **EL-9-89 메타 채팅 줄 단추 아래 18픽셀** — 2026-12-26 사용자 결정으로 보류. 조사 결과는 [C 묶음](#el-9d)에 있다.
- **WB-AI20-03 방어·초반 경제 개선** — cpppj `CP-AIDEF-1`(2026-12-24 사용자 답 "나중에 결정")을 따른다. 자율로 할 일이 없다. [개선 AI](#cpp-ai20-1571)
- **16차** — webpj·elecpj는 대상이 아니다(dotnetpj, 2026-12-30부터 FSR 3.1은 cpppj도). 그중 FSR 3.1은 2026-12-27에 dotnetpj의 확정 작업이 됐고 DLSS 4.5는 2027-01-02에 dotnetpj의 작업 대상이 됐다.

<a id="user-needed"></a>

**사용자 개입이 필요한 항목** (자동 검사 결과로 완료 처리하지 않는다)

- **결정**
  - 메타 장면에서 **원본이 번역하지 않는 문구**(전투 옵션 이름·값 다수, NSInfo `Main Server`·`Game Type`·`Excluded:` 등)를 11.01에서 번역할지 — 네 판본 공통 결정이다(E2961, 현재 원본대로 영어).
  - 기본값 유지 중인 선택(D-EL-1 elecpj 번들 Git 미추적·Credits AI 문구) — 바꾸고 싶을 때만 지시하면 된다.
- **사용자 확인 묶음**(한 번의 세션에서 처리, 절차와 완료 기준은 [0.13](#verification-bundles) 표)
  - UV-1 웹 직접 플레이 — 21차 캠페인 여섯 스테이지(WB-KYIS-07, 새 배포본이나 로컬 실행), 공개 배포 주소에서 튜토리얼 후반(M4-01·02)·사제 훈련 ‘비밀’(M4-04)을 한국어로 진행하며 중간 안내(M4-05)와 제보 2건([0.11](#user-reports-20261210))을 본다(첫 방문 시작 순서 WB-UC-02는 E2936 자동 확인 완료). 알려 줄 것: 미션별 완료 창·다음 미션 해제·저장과 지적. [M4](#wb-m4) · [3.5](#wb-user-checks)
  - UV-2 Electron 직접 확인 — 편집기 유닛·다리 배치와 저장/재열기(EL-8-03·04, 2026-12-12 지시), [절차](docs/elecpj-lan-user-check-20261222.md)(EL-9-40, E2936)대로 두 elecpj 실행본 LAN 전투(EL-9-41)와 승패 한국어 안내(EL-9-84), 전체화면 시작 구간 실제 커서(E2811), 자연 교전의 원격 HP 막대(EL-10-07 잔여). 알려 줄 것: 배치·재열기와 LAN 입장·Start·전투·재접속 결과. [EL-8](#el-8b3b2) · [EL-9](#el-9g)
  - UV-3 문장 검수 — 한국어 문장·용어(M4-06)와 독일어·프랑스어·스페인어 모국어 검수(WB-L13-01~03), 일본어 LAN 문구(WB-L13-05). 네 언어의 LAN 27문구(E2807)는 AI가 작성했다. 알려 줄 것: 언어별 지적 목록. [3.9](#web-language-expansion)
  - UV-4 물리 표시·음향 — 120Hz급 모니터(60Hz 측정은 E3051)·모니터 이동/OS 배율·와이드 전투 육안·청취(M5-01~04), 실물 터치의 길게 누르기·회전 버튼(M5-05), Electron 다중 모니터 재실행(EL-5-02)·다른 DPI/두 번째 모니터(EL-6-07). 알려 줄 것: 측정·확인 기록(현재 DISPLAY1 하나). [M5](#wb-m5) · [EL-5](#el-5) · [EL-6](#el-6)
  - UV-5 다른 장치 — 다른 GPU 픽셀·성능(EL-6-03·05), 같은 LAN의 다른 PC 이름(EL-9-33), 다른 네트워크의 두 PC 접속(EL-RMT-07), Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02), 맥의 LAN 전투와 소리·한글 입력기(EL-MAC-04). 알려 줄 것: 장치별 실행·측정 결과. [EL-11](#el-11)
  - UV-6 최종 미션 자연 엔딩 — Final Confrontation을 직접 승리해 엔딩·메뉴 복귀·저장을 확인한다(EL-END-02, 웹도 같이 가능). 알려 줄 것: 화면·입력·저장 결과와 지적. [절차](docs/elecpj-final-ending-2798-20261218.md)
  - UV-7 실제 스크린 리더 — 웹의 시작 화면·메인 메뉴·옵션·도움말·지식 창을 NVDA 등으로 들어 본다([0.26](#web-menu-a11y)). 알려 줄 것: 쓴 프로그램과 브라우저, 읽지 않거나 이상하게 읽는 곳.
  - UV-8 웹 앱(PWA) 실제 기기 — 새 웹 배포본을 공개 주소에 올린 뒤 휴대 기기와 PC에서 앱으로 설치하고, 네트워크를 끊어 실행해 본다. [0.27](#web-pwa)
  - 개선 AI 상대 — 어려움 이상 난이도로 웹(WB-AI20-02)과 Electron(EL-AI20-02)에서 직접 겨룬다. [개선 AI](#cpp-ai20-1571)
- **cpppj 1585:** 스톰파워 숫자의 굵기 변경은 해당이 없다. 이 숫자를 원본 굵은 글꼴 파일로 그린다(코드 확인).
- **자료**
  - 10차 NB 자료 미확정14건(3.7절 10차) — 재현 자료·제보.
  - 지도·지형 회전2/3의 실제 원본 저장 사례(4절) — 해당 fort 자료.
- **지난 결정(유지):** 2026-12-24 밤 답 — D-EL-10(배포 ZIP·소스 배포판에 스크립트와 bat/sh 실행기, 사용자가 설치한 Node.js로 실행), D-ENH-1·2(유닛·건물·GIF는 AI, 지형·초상은 MMPX, 기본 꺼짐), dotnetpj 14차 착수 — 는 모두 구현을 마쳤다. D11 조각 회전은 webpj·elecpj만 회전 버튼으로 끝냈고 cpppj·dotnetpj 적용 지시는 없다. [DN 기록](LEFT_JOBS.dotnetpj.md#user-decisions-20261224) · [7.5](#el-decisions)

**재개 시 유지할 조건**

- 실제 공격·사제 포획/희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로 진행할 수 있다. 그 외 스테이지의 해당 검사는 사용자 직접 플레이로 남긴다. 단순 진입·일정 시간 대기·생산·건설 검사는 진행한다.
- **2026-12-12 사용자 지시:** 커스텀 맵 편집기에서 유닛이나 다리를 배치하는 검사는 건너뛰고 사용자가 직접 확인한다. 이 제한은 일반 게임의 생산·건설 시험이나 편집기의 다른 조작을 일괄 금지하지 않는다. 해당 검사를 완료했다고 표시하지 않는다.
- Git 상태·현재 테스트/커밋 번호·자료 경로를 다시 확인한다. 원본/CD·기존 fixture·다른 채팅 DN 변경은 보존하고 push하지 않는다. `extracted/`·`webpj/extracted/`의 조사 자료·오라클은 Git 제외로 유지한다.
- 실제 OS 완료·소유권·종료를 확인하고 임의 성공값/flag로 대체하지 않는다. 다른 채팅의 TCP 점유 충돌은 OS 오류/점유 상태를 기록한 뒤 새 임시 포트로 재시험하며 그 채팅 프로세스는 종료하지 않는다.
- 전체 회귀와 실제 창 검사는 순차 실행한다. 호스트 번들을 읽는 집중 검사도 renderer build의 clean과 순차 실행한다(E1890의 모듈 부재2건 교정). 집중/연관·lint는 변경 단위마다, 정기 전체는 Electron3단위·웹 Node26 4단위/Node22 8단위 주기(0.5절)다. 중단/실패 검사를 정기 통과로 합산하지 않는다.
- **임시 미러·초안:** `extracted/`의 초안·미러는 Git 제외 임시 자료이며 영속 배포 자료가 아니다(2026-12-17 인계의 미반영 초안은 EL-9-56·58~63에서 적용). 일부 디렉터리는 실제 소스에 연결된 junction이므로 쓰거나 복사하기 전에 그 파일과 모든 상위 경로의 `LinkType`을 확인한다(E2388 혼합 소스 중단).
- `thewarbegins.fort`는 캠페인1-1이고 `tutorial1`의 Fort는 `BridgeTheGap`이다. [식별 근거](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

완료 묶음은 [2절](#done-summary), 단위별 수치·실패/교정·이전 보관본 목록은 [E3034 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034)에 있다. 완료한 재개 항목은 새 작업처럼 반복하지 않는다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-26 재검사에서도 고정 기준선(제품1579 `f99bf84d7`) 대상의 partial/todo는 **0단위 / 0줄**이다(대응표 오류0). 기준선 이후 CPP 변경은3.6절에서 따로 판정한다. 튜토리얼 조건 안내·출력 프레임·모딩·[길게 눌러 오른쪽 클릭](#long-press-right-click)(조각 회전은 회전 버튼, E2933)·[생산 덱 최소2열](#wb-el-deck-columns)·[최종 엔딩](#final-campaign-ending)은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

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
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·12·15차와 13차6개 언어 구현·자동 검증 끝, 11차는 최신5단계 E2821 완료, 8·9차 웹 제외 → elecpj, DN 18차 향상된 에셋과 EL 19차 단독 Node 서버도 웹 제외 → elecpj EL-14·EL-15) | 0 / 0 | 4차 와이드 종합(=M5-03·04)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 문장 사람 확인 |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

웹 대응표 기준선 `f99bf84d7`(제품1579, E3029)의 대상1,032단위는 **port 이상100%(port300·session732), partial/todo0**이다. 제외164행은 멀티80·Edit42·호스트41·구판1이고 Electron 대응표(239행)가 맡는다. Electron 대응표에는 cpppj root57단위와 웹에서 port지만 LAN 분기가 남은 분할 단위도 들어 있다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이며 오라클 일치를 뜻하지 않는다(`oracle`0). 영역별 집계는 `tools/port_inventory.py`로 낸다. [판정 근거](docs/webpj-port-map-session-20261123.md) · [E3000](docs/webpj-rebaseline-1555-3000-20261224.md)

### 0.4 기준선과 자료

- **대응표 기준선**은 cpppj 제품1579 `f99bf84d7`(E3029), **오라클 기준선**(`ORACLE_BASELINE`)은 제품1313(11.01) `225553df`다. 이후 변경은3.6절에서 판정한다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은E1488에서 추가했다. 별도 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외; 옛 위치 복원 뒤2026-12-04 E1663에서 해시와 고정 시각 검사를 확인했다).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,353항목(구 AI 비교 입력6 포함, E2237 원본 fixture2개 추적 보완, E2383 C++ BYTE 문자열 자료·E2663 채팅 관측 등록)을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. `webpj/www`에 모듈을 새로 추가/분리했으면 Electron 작업 중에도 웹 대응표의 모듈 완전성을 집중 검사한다(E1792의 E1789 동맹 모듈 누락 교정). webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다. **cpppj·elecpj를 실제로 실행할 때(오라클·탐색·smoke 포함)는 먼저 `NETSTORM_USER_DATA`를 `extracted/` 아래 새 경로로 지정해** 실제 사용자 `%USERPROFILE%\Saved Games\Netstorm`(CustomMaps·Editor 카탈로그·`Saves/options.cfg`)을 쓰지 않는다(E2050 첫 cpppj 탐색이 격리 없이 실행돼 434파일·Editor 카탈로그를 만들고 options.cfg를 다시 썼다, [LEFT_JOBS.md D13](LEFT_JOBS.md#decisions)).
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다. **새 남은 항목은 체크 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(다음 빈 번호)으로 등록하고, 검증은 [0.13](#verification-bundles)의 해당 묶음(없으면 새 묶음)에 추가한다. 더 쪼개야 하면 하위 단계를 만들지 말고 같은 깊이의 새 번호 항목으로 나눈다(2026-12-15 재편 규칙).**
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). 최신 결과와 다음 정기 차수는 0.1절 표에서만 갱신한다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** 각 주기는 각각의 마지막 성공 이후 완료한 비회귀 작업 단위만 센다. 다른 프로젝트나 다른 Node 버전의 전체 회귀만 수행한 단위와 그 회귀 결과 기록·커밋은 어느 주기의 작업 횟수에도 포함하지 않는다(2026-12-12 사용자 지시). 회귀와 실질 구현·분석을 함께 끝낸 단위는 해당 구현·분석을 한 번만 센다. 주기 규칙만 정정하는 인수인계 기록도 작업 횟수에서 제외한다. 기존 이력은 이 기준으로 재계산하고 다음 차수는 고정 E번호 대신 남은 작업 수로 표시한다. HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
6. `webpj/www` 소스를 바꾼 단위는 `npm --prefix webpj run lint`를 통과시킨 뒤 `npm --prefix webpj run build`로 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage한다(번들 Git 추적, `tests/bundle-fresh.test.mjs`). 공유 소스를 바꿨다면 `npm --prefix elecpj run build`도 성공해야 한다(elecpj 번들은 Git 제외). 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. 시작 순서는 로딩(게임 제목 없음, E2815) → 시작 그림 세 장 → ‘클릭하여 시작’ → 메인 메뉴다(E2812, 2026-12-20 사용자 요청; AGENTS의 ‘메인 메뉴 전 클릭하여 시작’은 유지). [시작 순서](docs/webpj-start-title-before-click-2812-20261220.md) · [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 웹은 실제 Chrome 탭의 원본 아이콘 확인과 웹/공통 ICO 바이트·원본 PE 동일(E894), elecpj는 favicon·Windows 창 아이콘의 응답 바이트·창16/32픽셀 차이0(EL-11e)이다. 실행 파일 PE 아이콘은E1523 EL-11a다. [웹 근거](docs/webpj-favicon-20261119.md) · [Electron](docs/elecpj-icons-20261201.md)

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="wb-el-deck-columns"></a>

- **생산 덱 최소2열(2026-12-12 공통 사용자 결정, 완료 E2053~E2062):** 유닛 항목 24개 초과 시 최소2열(네 판본 공통 의도적 차이, cpppj1465). WB-DECKCOL-1·EL-DECKCOL-1이며 공유 `inventory-gump.js`의 `minimumTwoColumns`(유닛 덱만)와 Electron 편집 다리 칸 동기화(`syncBridgeSlots`)를 유지한다. [공통 규칙](docs/production-deck-columns-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) · [일반 게임](docs/elecpj-solo-login-deck-2062-20261212.md)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다(E896, [구현·검증](docs/webpj-korean-galmuri11-20261117.md)). 12px 설계 격자, 숫자·영문·공백은 원본 비트맵 글리프, 한글 기준선 `max(원본, 배율×11)`, 굵은 글꼴에 없는 8,271자는 일반 갈무리11 대체, 게임 안 글자는 브라우저 글꼴 설정과 무관한 고정 크기다(E1244·E1254·E1259~E1261·E1288, [12px 격자](docs/webpj-korean-glyph-grid-20261123.md)). 전역 번역 누락 재점검은 E1485에서 했다(사람 문장 검수 완료를 뜻하지 않음, [근거](docs/webpj-global-korean-audit-20261128.md)).

- **사용자 결정:** 굵기는 보통체 유지(2026-11-23), 고해상도 글자 층 미도입(2026-11-24). cpppj와 다르게 둔 점은 근거 문서에 있다. elecpj는 같은 코드·같은 글꼴 파일을 쓰되 글꼴을 배포판 `fonts` 폴더에서 읽으며, 일본어도 웹의 Google Fonts 대신 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf`를 쓴다(E1508, 7.5절 D-EL-4). **2026-12-26 사용자 결정 "일본어 글꼴은 NotoSansJP"는 두 판본 모두 이미 충족한다.** [공통](LEFT_JOBS.md#japanese-font)

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**완료(WB-TUT-1~4, E1386~E1389).** 공식 Tutorial1~6/40단계의 다음 조건을 우측 하단에 표시하며 진행/승패를 바꾸지 않는다. 39키는 6개 언어 모두에 있다. 후반 목표 수행은 사용자 확인으로 남긴다. [공통 계약](docs/tutorial-objectives-porting-20261127.md) · [검증](docs/webpj-tutorial-objective-verification-20261127.md)

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**완료(E1503).** 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 바꿨다. 기본이 유일한 유효 모드이며 원본10.78 내부75 기준 일정을 유지하고, 향상은 잠금 문구와 비활성 행으로 표시한다(설정·백업·직접 Tell 우회 차단). 물리 주사율별 결과는 M5-01(옛 M5-a)이다. [공통 계약](LEFT_JOBS.md#output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md)

<a id="long-press-right-click"></a>

### 0.10 길게 눌러 오른쪽 클릭·회전 버튼 — 구현 완료, 실물 확인 남음

**2026-12-06 사용자 요청(네 판본 공통).** 오른쪽 버튼을 쓸 수 없는 환경(터치스크린 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 기본 켜짐, 기준 기본1.5초·0.5초 단위1.0~3.0초이며 설정은 메인 메뉴 Options에만 둔다(게임 중 Options 제외). 대상은 ① 월드(편집 포함, elecpj는 메타맵도) 객체 ② UI 오른쪽 클릭이고, ③ 조각을 든 상태의 회전은 변환하지 않고, webpj·elecpj는 우측 하단 회전 버튼으로 대체한다(D11, 2026-12-22 사용자 결정·E2933, [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)). 오른쪽 대상 위 왼쪽 누름은 판정 동안 보류했다가 뗄 때 실행한다(사용자 수용). 확정값(키 `longPressRightClick`·`longPressRightClickMs`·이동 허용치8논리픽셀 등)과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절에 있다.

- **WB-LPRC-1~4·EL-LPRC-1~3 완료(E1906~E1924·E2771·E2933·E2944).** 웹 Pointer Events, Electron 설정 교차·편집/메타·직접 큐를 연결했고 오른쪽 아래 회전 버튼도 새 Windows x64 ZIP에서 확인했다. WebMCP/MOD 합성 입력은 변환하지 않는다. 실물 터치·펜은 M5-05(UV-4)로 남긴다. [공통 계약](docs/long-press-right-click-20261206.md)·[회전 버튼](docs/webpj-elecpj-rotate-button-2933-20261222.md)·[배포본 확인](docs/webpj-elecpj-rotate-distribution-2944-20261223.md)

<a id="user-reports-20261210"></a>

### 0.11 사용자 제보 2건 — 전체 보내기·AI 에너지 부족 위치 건설 (WB·EL, 2026-12-10 등록, E1875~E1884 완료)

**2026-12-10 사용자 제보(webpj에서 확인, 완료 E1875~E1884).** ① 스톰파워 "전체 보내기"(All) 미동작(정적 토큰 `0x005cad98` 미해석) ② 적 AI가 에너지 공급원이 부족한 위치에 건설. 두 건과 MOD SP·L3 재생 구간(WB-SENDALL·AIPOW·MODSP·L3-1, EL-SENDALL-1·EL-AIPOW)을 고치고 Electron 실제 창까지 확인했다. [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md) · [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [Electron 확인](docs/elecpj-user-reports-1877-20261210.md) · cpppj [CP-SENDALL·AIPOW](LEFT_JOBS.md#user-reports-20261210)·[DN 0.9](LEFT_JOBS.dotnetpj.md#user-reports-20261210). 원문은 [E2931 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2931) 0.11절.

- 남은 한계: 사용자 제보 장면 자체는 재현하지 않았다(E1876 기록). 2026-12-11 사용자가 웹에서 직접 확인하기로 했다(결과를 받으면 새 단위로 판정한다). CP1460·1461 에너지 검사로 AI 결정론 결과가 원본과 달라지는 것은 승인된 차이로 기록한다(공통 계약). WB-L3-1에서 자동 재생하지 않은 튜토리얼 후반(공격/포획·희생·승리)은 3.1절 M4 사용자 확인이다.

### 0.12 사용자 제보 — 왼쪽 덱 하단 외관 차이 (2026-12-14)

- [x] **EL-DECK-VISUAL-1은 dotnetpj 결함으로 판정·DN에서 수정(2026-12-14), WB·EL 코드 변경 없음.** 문제가 보인 창은 병행 중이던 DN 시험 실행이었다([DN-DECK-VISUAL-1·2](LEFT_JOBS.dotnetpj.md#dn-deck-visual), [분석 문서](docs/elecpj-hud-minimap-diagnosis-2289-20261214.md#dn-finding)). 67h HUD 재생성 뒤 다시 도킹하지 않는 것은 cpppj `InstallHud`와 같아 결함으로 두지 않는다(실제 67h 화면 대조는 안 함).

<a id="verification-bundles"></a>

### 0.13 검증 묶음과 새 작업 ID (2026-12-15 E2320 뒤 정리)

남은 체크는 **깊이 2단계**(상위 `EL-n`·`M4`·`WB-…` 또는 M5 목록 → 작업 항목)와 **평면 ID `<상위 ID>-NN`**(상위마다 두 자리 일련번호, 다음 빈 번호로 추가)으로 적는다. 항목 표지는 [구현]·[검증]·[판정]·[문서]·[사용자]·[장치]이고, 검증은 아래 묶음에 모아 **같은 실행 환경·도구·입력으로 한 번에** 확인한다. 결함이 나오면 해당 항목에서 고치고(구현 단위로 셈) 같은 묶음 입력으로 다시 확인한다. 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 찾는다.

**자율 검증 묶음(EV: elecpj, WV: webpj)**

| 묶음 | 포함 항목 | 한 번에 할 절차(도구) | 완료 기준 | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| EV-18 인트로 자막 | EL-SUB-03 완료 E3047 | 여섯 언어로 첫 실행과 메뉴 재생을 대조한다. 640×480(하단 80픽셀)과 와이드 화면에서 두 줄 표시와 음성 동기화, 건너뛰기·자연 종료·재재생을 확인한다 | 네 언어에서 대사 구간에만 자막이 나오고 잘림·영상 겹침·종료 후 잔상이 없다. 영어·독일어는 자막이 없다 | EL-SUB-01·02 | 자율 |
| EV-5 실제 elecpj 두 창 잔여 | EL-5-01 | 개발/배포 실행본(`packaged-test-session.mjs`·`native-test-window.mjs`)의 모든 종료 시간을 기록하고, 지연이 다시 나면 실제 OS 생존/창 반납·CDP 해제 전후로 원인을 나눈다 | [E3054](docs/elecpj-exit-timing-3054-20261228.md)의 5초 기록과 실제 종료 사건으로 원인 구분 | 없음 | 자율 |
EV-16 원격 참가자의 로컬 교차 회귀는 E3028, EV-17 메타 안내는 E3029, WV-5 AI 자금 재관측은 E3027에서 완료했다. 절차와 완료 기준은 [E3034 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034) 0.13절에 보관했다.

메타 두 앱 묶음 EV-4는 EL-9-89 보류(2026-12-26)로 남은 자율 항목이 없다. 두 컴퓨터가 필요한 항목은 [elecpj 재개 순서](#next-elecpj) 3번에 있다.

**끝난 자율 묶음**(정의·절차 원문은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026)과 그 앞 보관본 0.13절): EV-1~3 같은 입력 재생·조합·재접속 · EV-6 cpppj 교차 · EV-7 멀티 버그 · EV-8 대응표 판정 · EV-9 FSR(이 PC AMD) · EV-10 Linux(E2938) · EV-11 원본 편집기 관측 · EV-12 보안 재감사 · EV-13 엔딩 · EV-14 향상된 에셋 Windows x64(E3015·E3016) · EV-15 단독 Node 서버(E2987~E3014) · WV-1 DN–WB 모드 적합성 · WV-2 공유 엔딩 · WV-3 스커미시 시작 섬 · WV-4 NetstormHQ(E2989).

다시 쓸 도구:
- 같은 입력 재생: 수집 `capture-cpp-lan-scene.py`·`cpp_remote_income.py`, 포장 `pack-cpp-lan-socket-fixture.py`, 재생 `elecpj/tests/cpp-runtime-crt-start.test.mjs`, 재접속 자료 `fixtures/cpp-lan-socket-input-e2937`.
- 다른 GPU의 FSR 대조(EL-6-03·05): `elecpj/tools/fsr-image-oracle`·`compare-fsr-image.py`·`probe-fsr-gather.mjs`·`smoke-fsr-mission-frames.mjs`([E2760](docs/elecpj-fsr-scenes-2760-20261218.md)).
- 보안 재확인: `smoke-csp-policy.mjs`·`smoke-navigation-policy.mjs`·`smoke-permission-policy.mjs`. 새 IPC·권한·외부 접속이 바뀌면 그 부분만 돌린다(EL-RMT 뒤에도 해당).

**사용자 확인 묶음(UV: 사용자·물리 장치, 자동 검사로 완료 처리하지 않음)**

| 묶음 | 포함 항목 | 한 번의 세션에서 할 일 | 알려 줄 결과(완료 기준) | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| UV-1 웹 직접 플레이 | WB-KYIS-07·M4-01·02·04·05·0.11 제보 2건(WB-UC-02는 E2936 자동 확인 완료) | 공개 배포 주소에서 한국어로 튜토리얼 후반·사제 훈련 ‘비밀’을 진행하며 중간 안내를 보고, 전체 보내기·AI 건설 위치를 확인한다(첫 방문의 시작 화면도 실기기에서 함께 본다) | 미션별 완료 창·다음 미션 해제·저장, 화면·지적 목록 | 없음 | 사용자 |
| UV-2 Electron 직접 확인 | EL-8-03·04·EL-9-41·84 | 편집기에서 유닛·다리를 배치해 저장/재열기하고, [EL-9-40 절차](docs/elecpj-lan-user-check-20261222.md)로 두 elecpj 실행본 LAN 입장·Start·전투(승패 한국어 안내 포함)·재접속을 하고, 전체화면 시작 구간에서 실제 마우스 커서를 움직여 본다. 자연 교전의 원격 HP 막대(EL-10-07 잔여)와 사용자 제작 미션의 목표 달성(E3020)도 본다 | 배치·재열기 결과와 LAN 확인 결과·지적 | 없음(EL-9-40 절차는 E2936 완료) | 사용자 |
| UV-3 문장 검수 | M4-06·WB-L13-01~03·05 | 한국어 문장·용어, 독일어·프랑스어·스페인어 문장과 일본어 LAN 문구를 모국어 화자가 검수한다 | 언어별 지적 목록(반영은 새 단위) | 없음 | 사용자 |
| UV-4 물리 표시·음향 | M5-01~05·EL-5-02·EL-6-07 | 120Hz급 실제 모니터(60Hz 기본 출력·시계 측정은 E3051)·두 번째 모니터·OS 배율·스피커·실물 터치 기기 앞에서 웹 기본 표시/속도·모니터 이동·와이드 전투·청취·길게 누르기와 회전 버튼, Electron 다중 모니터 재실행·다른 DPI 선택/복구를 확인한다 | 측정·확인 기록 | 없음 | 사용자·물리 장치 |
| UV-5 다른 장치 | EL-6-03·05·EL-9-33·EL-11-01·02·06·07·EL-RMT-07 | 다른 GPU에서 FSR 대조·성능, 같은 LAN의 이름 있는 다른 PC에서 Player 메뉴 이름 입력, Windows/Linux ARM64와 macOS Apple Silicon에서 패키징·압축 해제 실행, Linux x64에서 향상된 에셋·단독 서버 실행, 서로 다른 네트워크의 두 PC에서 접속·전투 | 장치별 실행·측정 결과 | EL-9-33은 EL-9-32 | 사용자·장치 |
| UV-6 최종 미션 자연 엔딩 | EL-END-02(Electron)·웹 자연 완주 확인 | 실제 Final Confrontation을 승리해 메시지 확인 → 엔딩 → 종료 후 메뉴 이동·저장 재실행을 승인된11.01 흐름으로 확인한다(원본과의 완전 일치 불필요). Electron 절차는 [E2798](docs/elecpj-final-ending-2798-20261218.md) | 각 제품의 자연 완주·표시/복귀·진행 보존 기록 | 없음(WB-END-01·EL-END-01 완료) | 사용자 |

<a id="final-campaign-ending"></a>

### 0.14 최종 미션 승리 후 엔딩 — webpj·elecpj(WB-END·EL-END, 2026-12-18 사용자 결정 반영)

**webpj/elecpj 구현·자동 검증 완료(E2797~E2799), 사용자 자연 완주만 남음.** 사용자가 원본10.78과 달라도 `Final Confrontation 승리 → 승리/미션 종료 메시지 확인 → 게임 화면 전체 엔딩 → 엔딩 종료 → 메인 메뉴 이동`을 네 판본에 적용하기로 결정했다(승인된 의도적 차이, [공통 결정·완료 기준](docs/final-campaign-ending-1473-20261218.md)·[CP-END-1~3](LEFT_JOBS.md#final-campaign-ending)). 원본 연출 확인은 선행 조건이 아니며, 이식 잔여0·일반 승패·1-1 승리는 최종 엔딩 완료의 근거가 아니다. EL 상위 진행률에 따로 세지 않는다.

- 완료: WB-END-01 공유 엔딩 흐름(E2797, `core/final-campaign-ending.js`·`netstorm.js` 결선·`d/victory.gif`; 일반 미션·실패·중단·재시작·스커미시/LAN에는 적용하지 않고 완료 진행을 보존) · WB-END-02 영어/한국어 × 세 화면비 Chromium 검증과 양쪽 전체 검사(WV-2, E2797·E2799) · EL-END-01 개발·새 Windows x64 ZIP 적용·저장/재실행(EV-13, E2798, 판정 입력으로 만든 승리). [공유](docs/webpj-final-campaign-ending-2797-20261218.md) · [Electron](docs/elecpj-final-ending-2798-20261218.md)
- [ ] **EL-END-02 Electron 자연 완주·11.01 엔딩 확인 [사용자, UV-6].** 실제 최종 승리 뒤 메시지 확인 → 게임 화면 전체 엔딩 → 종료 후 메인 메뉴 이동·완료 저장을 확인한다. 원본10.78/10.72와의 완전 일치는 완료 조건이 아니며 결과 주입/이전1-1 승리는 자연 완주를 대신하지 않는다. **선행(EL-END-01) 완료. 사용자가 최종 미션을 직접 승리해야 하며(AI 자동 승리는 1-1~1-5·스커미시만 허용) [확인 절차](docs/elecpj-final-ending-2798-20261218.md)를 준비했다.**

<a id="multiplayer-cancel-return"></a>

### 0.15 멀티플레이어 선택 화면 취소 복귀 — Electron 전용(2026-12-18 사용자 제보 등록)

**EL-9-66·67 완료(E2796, 2026-12-18).** Multiplayer 선택 화면의 Cancel이 `LeaveBattle(2,2)`를 거쳐 정상 메인 메뉴(State3)와 버튼 입력을 복원하고, LAN 선택·대기실의 한글 `취소` 단추 누락(Native HTML 확장 문자 분기)도 고쳤다(영어·한국어 × 개발/새 ZIP). cpppj(CP1479·1480)·dotnetpj(2.334)도 마쳤다. [E2796](docs/elecpj-multiplayer-cancel-2796-20261218.md) · [공통 요구](LEFT_JOBS.md#multiplayer-cancel-return)·[DN](LEFT_JOBS.dotnetpj.md#multiplayer-cancel-return).

<a id="difficulty-system-change"></a>

### 0.16 난이도 체계 변경(webpj·elecpj, 2026-12-20 사용자 요청) — 완료 E2817~E2824

- [x] **WB-DIFF-01·WB-DIFF-1·2·03·EL-DIFF-1.** 5단계(기본 보통) 수치·적 AI/간헐천, 양 끝 난이도 숨김과 공식 결과 해금·Reset All, cpppj 호환 `options.cfg`, 새 Windows x64 ZIP 4회 실행, 실제 1-3 패배 뒤 아주 쉬움 해금(아주 어려움 해금은 최종 미션 자연 완주라 UV-6). [공통 표](LEFT_JOBS.md#difficulty-system-change) · [공통 계약](docs/difficulty-contract-20261221.md) · [해금](docs/webpj-difficulty-unlock-2820-20261221.md) · [Electron](docs/elecpj-difficulty-package-2821-20261221.md)
- [x] **WB-DIFF-4·EL-DIFF-2 2026-12-27 추가 정책.** E3038에서 끝났다. 아주 어려움 적 채취 +2, 쉬움/아주 쉬움의 플레이어·동맹 +1000/+2000, 아주 쉬움 동맹의 개선 AI를 메인 옵션 기준으로 적용했다. 튜토리얼 1~6의 플레이어 가산은 뺐다. 2026-12-27 사용자 결정으로 E3039에서 튜토리얼 1~6의 동맹·적 AI 시작 자금도 뺐다([근거](docs/difficulty-tutorial-money-20261227.md)). 실제 Electron 창에서 다섯 난이도의 1-1과 스커미시 값을 확인했다. 남은 것은 다음 배포 ZIP의 확인이다. [근거](docs/dotnet-difficulty-2487-20261227.md)
- [x] <a id="wb-aicad"></a>**WB-AICAD-1 모든 행동에 난이도 배율(webpj·elecpj, 2027-01-02 사용자 제보).** E3097 완료([기록](docs/ai-cadence-1615-20270102.md)). 워크샾 간격은 보통 23~31초, 쉬움 46~61초다. 고치기 전에는 배율이 `ai-difficulty.js`의 세 값에만 걸리고 `raw-ai-deployment.js`·`raw-ai-priest-actions.js`·`raw-ai-bridge-planning.js`·`raw-ai-object-notice.js`의 고정 대기에는 걸리지 않는다. 다리 간격은 보통 2.3초, 쉬움 4.3초이나 워크샾 건설 시점은 거의 같다. 인공지능끼리 주기를 나눠 쓰지는 않는다. 측정 도구는 `webpj/tools/ai-cadence-telemetry.cjs`다. [점검 기록](docs/ai-cadence-audit-20270102.md)·[공통 완료 기준](LEFT_JOBS.md#ai-cadence-20270102)
- [x] **WB-SKISLE-1 스커미시 시작 섬 후보 정리(webpj·elecpj).** E3097 완료. 자료 묶음에서 쓰지 않는 fort 다섯 개도 뺐다. `skirmish-setup.js`의 후보 표에 신전이나 워크샾을 놓을 수 없는 섬이 있다. 공통 CM-SKISLE-1의 표를 그대로 쓴다.
- [x] **WB-DIFF-5·EL-DIFF-3 CPP1590 최종 대조·새 배포판.** 코드 대조는 E3040, 두 ZIP의 자금·채취·동맹 AI·튜토리얼 1~6 제외·숨김/저장/Reset All 확인은 [E3042](docs/elecpj-server-address-3042-20261228.md)에서 끝났다. 근거: [최종 계약](docs/difficulty-contract-20261221.md)·[CPP1590](docs/testing/cpp-difficulty-1590-20261227.md).
- 범위 구분: 한국어·일본어 글꼴의 일반 굵기 변경은 cpppj·dotnetpj만, 소스 전면 재점검과 DirectX 12/Vulkan 전환은 dotnetpj만 대상이다([DN 0.15](LEFT_JOBS.dotnetpj.md#next-user-requests-20261220)). webpj·elecpj의 글꼴은 현행을 유지한다.

<a id="unit-production-cost-change"></a>

### 0.17 특정 유닛의 생산 비용 변경(추가 요청 5번, webpj·elecpj, 2026-12-21) — 완료 E2827·E2829

- [x] **WB-COST-1·EL-COST-1.** Sun disc Thrower 300 → 200 SP, Stone Tower 400 → 300 SP(공통 일반 TYPE의 cost). 웹 운영 번들과 새 Windows x64 ZIP에서 199/200/201·299/300/301의 부족 거부·실제 완공·정확 차감과 정보창 값을 확인했다. [공통 요구](LEFT_JOBS.md#unit-production-cost-change) · [계약](docs/unit-production-cost-contract-20261221.md) · [웹](docs/webpj-unit-production-cost-2827-20261221.md) · [Electron](docs/elecpj-unit-production-cost-2829-20261221.md)

<a id="ai-production-funds"></a>

### 0.18 사용자 요청 — 적 AI의 스톰파워 부족 생산 조사(webpj·elecpj, 2026-12-21) — 완료 E2844~E2854

- [x] **WB-AIPROD-1·2·EL-AIPROD-1·2.** 최종 배치의 현재 자기 예산 관문, 업그레이드 중복 청구 차단·수신 때 재검사와 재시도(E2844~E2854). 1-1~1-5를 웹 8,000프레임, 1-5를 새 Electron ZIP 8,000프레임 돌려 모든 AI 지갑에 음수가 없음을 확인했다(E3013). [공통 요구](LEFT_JOBS.md#ai-production-funds) · [조사](docs/webpj-elecpj-ai-funds-audit-2844-20261221.md) · [최종 배치](docs/webpj-elecpj-ai-budget-2845-20261221.md) · [E3013](docs/webpj-elecpj-ai-wallet-3013-20261225.md)
- 2026-12-26 cpppj 1577과 코드를 견주어 남은 차이 세 가지를 찾았다 → [WB-CP1577-01~04](#cpp-1577-1580). 네 항목 모두 E3027에서 마쳤다.

<a id="dist-scripts-20261223"></a>

### 0.19 사용자 요구 — 배포 스크립트(webpj·elecpj, 2026-12-23 AGENTS `d606a6e16`) — 완료

**완료(E2941·E2942).** 저장 위치는 인수 또는 입력으로 받고 빈 값은 취소한다(배포 스크립트 공통 규칙). 19차 단독 서버도 소스 배포 목록에 들어 있다(EL-15-06, E3014). 체크 원문은 [E2985 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261223-through-e2985) 0.19절.

- [x] **WB-ZIPPKG-1 webpj 배포 ZIP bat/sh(E2941).** `webpj/package-webpj.{bat,ps1,sh}` — 생성 경로 입력, 전체/축소(번들하지 않은 js·`debug.html` 제외) 선택, elecpj 전용 코드0, 두 방식 ZIP의 압축 해제 실행. [단위 문서](docs/webpj-package-zip-2941-20261223.md)
- [x] **EL-SRCPKG-1 elecpj 소스코드 배포 bat/sh(E2942).** `elecpj/package-source-elecpj.{bat,ps1,sh}`·`source-package.list` — 빌드에 필요한 소스(공유 webpj 소스 포함)·에셋·문서만 담고, 배포본만으로 새 폴더 빌드 성공·제외 대상0. [단위 문서](docs/elecpj-source-package-2942-20261223.md)

<a id="netstormhq-removal"></a>

### 0.20 AGENTS 공통 요구 — NetstormHQ 안내 삭제·기술지원 주소(webpj·elecpj, 2026-12-23 AGENTS `be500b44d`·`5d55114df`)

도움말과 게임 내 팁에서 NetstormHQ 관련 내용을 지우고 기술지원 도움말에는 `https://github.com/HJOW/NetstormReborn`을 안내한다(네 판본 공통, cpppj 1555·DN 2.401과 같은 규칙).

- [x] **WB-HQ-1·EL-HQ-1 완료(E2989).** 파일을 읽을 때 바꾸며(`webpj/www/assets/retired-site-text.js`, 제품 모드만·원본 비교 모드는 원본 유지), 6개 언어 도움말·팁·기술 도움말의 NetstormHQ 0건을 웹 시험과 Electron 실제 창에서 확인했다. 원본·공통 번역 파일은 바꾸지 않는다. [E2989](docs/webpj-retired-site-text-2989-20261224.md)
- cpppj 1579가 고친 "마지막 절" 경계는 웹에도 반영했다(E3027).

<a id="mp-server-ip"></a>
### 0.21 AGENTS 3차 — 멀티플레이어 서버 IP·포트 접속과 다른 네트워크 참가자(elecpj 전용)

- [x] **EL-MPIP-1 서버 주소(IP·포트) 입력 완료(E3007).** LAN 선택 창의 직접 접속 단추·입력창, `options.cfg` `multiplayerServerAddress`, 15초 기한, 실패 안내를 cpppj 1561·DN 2.439와 같게 넣고 단독 Node 서버·cpppj `R.exe`에 실제로 접속했다. 공인 주소 접속은 E3028에서 열었다. 선택 메뉴는 E3023에서 cpppj처럼 세로로 바꿨다. [E3007](docs/elecpj-direct-server-3007-20261224.md) · [E3023](docs/elecpj-lan-choice-menu-3023-20261225.md)
- [x] **D-EL-11 결정(2026-12-26 사용자): "elecpj LAN 서버가 다른 네트워크 참가자도 받음."** 구현은 아래 EL-RMT(E3028)다. AGENTS의 "외부 서버(중계, 시그널링 등) 없이"는 그대로 지킨다. 참가자가 서버 주소로 직접 접속하는 방식만 쓴다.

<a id="el-remote-players"></a>

- [ ] **EL-RMT 다른 네트워크 참가자 받기(2026-12-26 사용자 결정, 구현 완료·실제 확인 남음).** 주소를 직접 입력한 메타 접속과 그 메타의 전투, 내장·단독 서버의 TCP 수락과 로그인이 공인 IPv4(첫 숫자 1~223)를 받는다. UDP 검색·이름 조회·관리 소켓·LAN 대기실은 같은 네트워크만이다. 기본은 받음이고 내장 서버는 `options.cfg`의 `rootAllowRemoteConnections=0`, 단독 서버는 `--allow-remote 0`으로 끈다. cpppj `R.exe`의 기본은 받지 않음이라 다르다. cpppj·dotnetpj의 대기실도 공인 주소를 쓰지 않는다([DN](LEFT_JOBS.dotnetpj.md#mp-server-ip)). 전투가 원격 참가자를 받으려면 방장도 주소 입력으로 메타에 들어와야 한다. [E3028](docs/elecpj-remote-participants-3028-20261226.md)
  - [x] **EL-RMT-01 참가자 쪽 직접 접속** — 직접 접속에서만 공인 IPv4로 나간다. 검색으로 접속하면 같은 네트워크 한정으로 돌아간다.
  - [x] **EL-RMT-02 서버 쪽 수락** — `peerAddressAllowed`(`elecpj/main/root-socket-device.js`)와 로그인 관문이 cpppj `RootRemotePeerTests.cpp`와 같은 판정을 쓴다.
  - [x] **EL-RMT-03 설정과 기본값** — 값이 없으면 받음, 0이면 받지 않음. 시작 로그에 `RemoteConnections=1|0`을 남긴다.
  - [x] **EL-RMT-04 전투 직접 연결** — 전투가 메타의 TCP 전송을 넘겨받아 정책도 이어진다. 일반 LAN 전투는 같은 네트워크 한정이다.
  - [x] **EL-RMT-05 자동 시험과 교차 회귀** — 새 `remote-peer-policy.test.mjs`를 포함한 집중 634/634와 EV-16.
  - [x] **EL-RMT-06 사용법과 외부 접속 문서** — [단독 서버 사용법](docs/elecpj-standalone-server-usage.md)·`elecpj/README.md`·[실행 파일](docs/elecpj-executables-and-tools-2182-20261212.md)·[외부 접속](docs/elecpj-external-access-2179-20261212.md).
  - [ ] **EL-RMT-07 실제 다른 네트워크 확인** [사용자·장치] — 완료 기준: 서로 다른 네트워크의 두 PC에서 로그인·메타 진입·전투 시작까지의 관측 기록. 공유기 뒤의 방장은 사설 주소가 전달돼 닿지 않을 수 있으며 중계 서버는 두지 않는다. UV-5.
  - [x] **EL-RMT-08 대기실 Host의 범위** — 2026-12-28 사용자 답 “같은 네트워크만 허용하는 현행 유지”. 메타 서버를 거치지 않는 LAN 대기실에 적용한다. `remote-peer-policy`·`lan-battle-lobby` 34/34 통과.
- [x] **EL-LAN-BRIDGEDECAY-1 LAN 전투 다리 붕괴** — 공유 세션 `RawCampaignSession.load()`가 LAN에서도 결선함을 코드로 확인했다(수정 불필요, 2026-12-24).

**`elecpj/tools/smoke-lan-cross.mjs`의 DN 선택지**(결과는 DN 단위 2.416~2.435): `CROSS_DN_BUILD`·`CROSS_DN_UPGRADE`·`CROSS_DN_SALVAGE`·`CROSS_DN_START_SHOTS`, `CROSS_PRESTART_LOSS`+`CROSS_SEED_FORT`, `CROSS_DN_CARRIER`(벌프 Drop/Pickup), `CROSS_DN_SPELL`(주문 Cast), `CROSS_DN_RECHARGE`, `CROSS_DN_OBJECTS`·`CROSS_DN_MOVE_TYPE`·`CROSS_DN_GOLEM`·`CROSS_DN_GEYSER_SP`(DN 서버 검사 전용), `CROSS_ACID_HOST`(`NETSTORM_LAN_TEST_ACID=1`과 함께), `CROSS_DN_TYPE_AT_START`, `CROSS_DN_TRACE`. 메타 DN 교차 `smoke-meta-dn-cross.mjs`는 `DN_PICKS`(오른쪽 클릭·ESC)·`DN_CASE=sail-error`(추방 → 재착석 25h)를 받는다.
<a id="keep-your-island"></a>

### 0.22 21차 캠페인 "Twisted Tide"(webpj·elecpj, 2026-12-29 사용자 요청) — 구현과 추가 조정 완료(E3080), 사용자 플레이 남음

규칙과 수치는 [공통 계약](docs/keep-your-island-sacred-contract-20261229.md), 공통 자료는 [CM-KYIS](LEFT_JOBS.md#keep-your-island)를 따른다. webpj는 번들 결과물이 늘지 않아 포함하고(사용자 확인), elecpj는 조건 없이 포함한다. 공유 소스는 `webpj/www`에 둔다.

- [x] **WB-KYIS webpj와 공유 소스** — 2026-12-29 [E3055](docs/webpj-keep-your-island-3055-20261229.md). 연결 지점과 고친 문제, 확인 결과가 있다.
  - [x] **WB-KYIS-01 자료와 캠페인 창.** 공통 자료를 `webpj/www/data`에 넣고 구분선·스테이지 선택·순서 잠금·클리어 표시를 만든다. 완료 기준: 여섯 언어에서 열리고 localStorage 저장과 Reset All이 맞다.
  - [x] **WB-KYIS-02 시작 배치와 가려진 구역.** 신전·워크샾 4기·간헐천·강화 다리를 놓고 사제 없이 시작한다. 위쪽 구역의 카메라·미니맵·건설·사격을 막는다. 완료 기준: 시작 직후 승패가 나지 않고 난이도와 관계없이 2000 SP다.
  - [x] **WB-KYIS-03 웨이브 진행.** 180초·30초 카운트다운, ESC 메뉴의 바로 시작, 승리·패배, 승리 창의 플레이 시간과 파괴 수를 만든다. 완료 기준: 일시 정지와 마지막 웨이브를 포함한 단위 시험이 통과한다.
  - [x] **WB-KYIS-04 적.** 지상은 정해진 경로, 공중은 직선으로 움직인다. 개체별 HP 배율, 신전 피해와 연소 효과, 처치 수입 25%, 왜곡 표시를 만든다. 완료 기준: 플레이어가 다리를 이어도 적의 경로가 같고, 플레이어의 같은 유닛 HP는 변하지 않는다.
  - [x] **WB-KYIS-05 사용 제한과 가격.** 주문·애시드 바리케이드·효과 없는 유닛을 막고 아크 스파이어를 800 SP로 한다. 완료 기준: 다른 캠페인과 스커미시의 가격·목록은 그대로다.
  - [x] **WB-KYIS-06 검증.** 여섯 스테이지를 시험용 시간 단축으로 끝까지 돌린다. 번들 결과물이 하나이고 9.9MB 이하인지, 기존 캠페인 검사가 그대로 통과하는지 확인한다. 결과: 여섯 스테이지 완주·누수 없음, 웹 Node 26 전체 7,615/7,615, 번들 6,252,548바이트.
  - [x] **WB-KYIS-17 승패 창의 실적과 패배 연출(2027-01-01 사용자 요청, webpj·elecpj).** [E3093](docs/keep-island-results-endless-e3093-20270101.md) 완료. 규칙은 [공통 계약 3.3절](docs/keep-your-island-sacred-contract-20261229.md#results-endless), 완료 기준은 [공통 등록](LEFT_JOBS.md#kyis-results-endless). 고칠 곳: `core/keep-island-waves.js`(승패 순간의 금액 고정), `core/keep-island-world.js`(신전 파괴와 결과 알림 사이의 연출), `core/keep-island-text.js`(자리표시). 선행: CM-KYIS-18.
  - [x] **WB-KYIS-18 무한 모드 스테이지(2027-01-01 사용자 요청, webpj·elecpj).** [E3093](docs/keep-island-results-endless-e3093-20270101.md) 완료. 난이도 체감은 WB-KYIS-07과 함께 사용자가 본다. 규칙과 완료 기준은 WB-KYIS-17과 같은 곳. 웹 자료 목록(`tools/prepare-assets.js`)에 일곱째 대본을 더한다. 선행: CM-KYIS-19, WB-KYIS-17.
  - [x] **WB-KYIS-19 폭발이 끝난 뒤에 패배 창 띄우기(webpj·elecpj).** [E3094](docs/keep-island-results-endless-dn2524-cp1612-20270101.md) 완료. 1.2초만 기다리던 것을, 폭발 객체가 사라질 때까지(한도 8초) 기다리게 했다. 네 판본이 같다.
  - [x] **EL-KYIS-06 elecpj 실제 창 확인.** [E3093](docs/keep-island-results-endless-e3093-20270101.md) 완료. 패배 연출, 실적, 무한 모드와 최고 기록의 `options.cfg` 저장. 선행: WB-KYIS-18.
  - [x] **WB-KYIS-16 추가 조정 네 가지(2026-12-30 AGENTS `837956303`과 사용자 요청, webpj·elecpj).** [E3080](docs/keep-island-balance-e3080-20261230.md) 완료. 규칙은 [공통 계약 3.2절](docs/keep-your-island-sacred-contract-20261229.md#balance-3), 완료 기준은 [공통 등록](LEFT_JOBS.md#keep-your-island-balance-3)을 따른다. 선행: CM-KYIS-16(같은 커밋).
    - [x] **16-01 시작 자금과 웨이브 HP.** `core/keep-island-setup.js`의 대본 머리말이 난이도에 맞는 자금을 쓰게 하고, `keepIslandWaveHp`에 6번째 웨이브부터의 증가율을 넣는다.
    - [x] **16-02 회수 금액.** `core/squid-reward.js`의 `salvageRefund`에 유닛별로 낸 업그레이드 비용을 더하는 선택 장치를 두고 이 캠페인만 연결한다. 메뉴와 지급이 같은 본문을 쓴다. 워크샾은 이미 규칙대로다(썬 워크샾 레벨 III 600, 나머지 250).
    - [x] **16-03 Arc Spire.** 메뉴 대상에 넣고 HP와 공격력 배율을 나눈다. `core/raw-campaign-session-arc-spire.js`의 피해와 연결 거리가 업그레이드 배율을 거치게 하고, 두 스파이어 중 낮은 레벨을 쓴다.
    - [x] **16-04 확인.** 집중 시험, 자료 사본·번들 갱신, 실제 화면 확인. 여섯 스테이지가 오류 없이 진행되는지 본다.
  - [x] **WB-KYIS-15 공중 적의 퍼진 등장(2026-12-30 사용자 요청, webpj·elecpj).** [E3078](docs/keep-island-air-spread-e3078-dn2513-20261230.md) 완료. 폭은 `stages.json`의 `spawn.airSpread`다.
  - [x] **WB-KYIS-14 붉은 다리의 이음새(2026-12-30 사용자 제보, webpj·elecpj).** [E3077](docs/keep-island-bridge-e3077-dn2512-20261230.md) 완료.
  - [x] **WB-KYIS-13 업그레이드 정책 변경(2026-12-30 AGENTS 변경, webpj·elecpj).** [E3076](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. 규칙은 [공통 계약 3.1절](docs/keep-your-island-sacred-contract-20261229.md), 순서는 [공통 기록](LEFT_JOBS.md#keep-your-island-upgrade-2).
  - [x] **WB-KYIS-12 플레이 의견 여섯 가지(2026-12-30 사용자 요청, webpj·elecpj).** [E3070](docs/keep-island-fixes-e3070-dn2509-20261230.md) 완료. 난이도 체감은 WB-KYIS-07에서 본다.
  - [x] **WB-KYIS-11 조각을 이은 모양의 경로(2026-12-29 사용자 요청, webpj·elecpj).** [E3069](docs/keep-island-path-e3069-dn2508-20261229.md) 완료.
  - [x] **WB-KYIS-10 적 3배·웨이브별 HP 보너스·검붉은 최상위 다리·썬 워크샾 레벨 III·이름 "Twisted Tide"(2026-12-29 사용자 요청, webpj·elecpj).** [E3068](docs/keep-island-tide-e3068-dn2507-20261229.md) 완료.
  - [x] **WB-KYIS-09 유닛 업그레이드(2026-12-29 AGENTS 추가).** [E3066](docs/webpj-elecpj-keep-island-upgrade-3066-20261229.md) 완료, 사거리 끝과 메뉴 모양은 [E3067](docs/dotnet-canon-2505-20261229.md)에서 고쳤다. 규칙은 [공통 계약 3.1절](docs/keep-your-island-sacred-contract-20261229.md). 선행: CM-KYIS-07.
    - [x] **09-01 규칙과 수치.** 유닛별 레벨, 가격, HP·공격력·사정거리·에너지 범위, 4초 동안 동작 정지. 완료 기준: 단위 시험에서 2·3레벨의 값이 120%·140%이고 끝나면 HP가 가득 차며, 같은 종류의 다른 유닛·적·다른 캠페인의 값이 그대로다. 진행 중 파괴·회수·미션 종료에도 남는 것이 없다.
    - [x] **09-02 메뉴와 표시.** 오른쪽 클릭과 길게 누르기로 고르고, 워크샾과 같은 어두워짐 효과를 쓴다. 완료 기준: 브라우저에서 공격 시설과 제네레이터를 3레벨까지 올리고, 돈이 모자라거나 진행 중이거나 3레벨이거나 Arc Spire면 고를 수 없다. 전후 그림이 같고 사정거리 표시가 새 값과 맞는다.
  - [x] **WB-KYIS-08 2026-12-29 사용자 조정 반영(webpj·elecpj).** [E3065](docs/webpj-elecpj-keep-island-tuning-3065-20261229.md) 완료. 시작 자금 1000, 먼 간헐천, 경로 2배. 내용과 완료 기준은 [CM-KYIS-04·05](LEFT_JOBS.md#keep-your-island-tuning). WB-AISAFE-1 다음에 한다.
  - [ ] **WB-KYIS-07 체감과 완주** [사용자] — 방어선을 직접 지어 여섯 스테이지를 플레이하고 난이도 흐름과 처치 수입을 본다. 완료 기준: 스테이지별 의견 또는 승인. UV-1.
- [x] **EL-KYIS elecpj** — 2026-12-29 [E3058](docs/elecpj-keep-your-island-3058-20261229.md).
  - [x] **EL-KYIS-01 저장과 배포.** 완료 값을 `options.cfg`에 저장하고 자료를 배포판과 `source-package.list`에 넣는다. 완료 기준: cpppj가 같은 `options.cfg`를 저장한 뒤에도 완료 값이 남는지 확인한다.
  - [x] **EL-KYIS-05 추가 조정 확인.** [E3080](docs/keep-island-balance-e3080-20261230.md) 완료. elecpj 번들을 새로 만들고 실제 창에서 시작 자금, Arc Spire 업그레이드, 업그레이드한 유닛의 회수 금액을 본다. 선행: WB-KYIS-16.
  - [x] **EL-KYIS-04 새 업그레이드 정책 확인.** [E3076](docs/keep-island-upgrade-e3076-dn2511-20261230.md) 완료. 실제 창에서 10레벨까지 올렸다.
  - [x] **EL-KYIS-03 유닛 업그레이드 확인.** E3066 완료. 완료 기준: 실제 창에서 WB-KYIS-09와 같이 동작하고 MCP 조회에 새 메뉴가 나온다. 선행: WB-KYIS-09.
  - [x] **EL-KYIS-02 실제 창 확인.** 와이드 해상도의 카운트다운 위치와 가려진 구역, 향상된 에셋을 켠 상태의 적 표시, MCP 조작을 확인한다. Windows x64와 Linux x64(E3060) 배포본에서도 통과했다.

<a id="mcp-dialog-play"></a>

### 0.23 MCP 메시지 창 도구와 AI 플레이용 조회(webpj·elecpj, 2026-12-29 AGENTS 4차 변경) — 완료(E3063)

[공통 계약](docs/mcp-dialog-play-contract-20261229.md)과 [cpppj 항목](LEFT_JOBS.md#mcp-dialog-play)을 따른다. 도구 이름과 응답 형식은 cpppj에서 확정한 것을 쓴다. 공유 구현은 `webpj/www/platform/agent-view.js`다. 결과는 [E3063](docs/webpj-elecpj-mcp-dialog-view-3063-20261229.md)에 있다.

- [x] **WB-MCP-2 webpj.**
  - [x] **WB-MCP-2-01 메시지 창 조회와 버튼 누르기.** `netstorm_dialog`와 `netstorm_dialog_click`을 더한다. 완료 기준: 게임을 멈추는 창과 멈추지 않는 창에서 값이 화면과 같고, 한국어·영어에서 버튼을 눌러 창이 닫힌다. 잘못된 요청은 아무것도 누르지 않는다.
  - [x] **WB-MCP-2-02 플레이용 상태 조회.** `netstorm_view`를 더한다. 기존 `netstorm_get_state`의 응답은 바꾸지 않는다. 완료 기준: 1-1에서 도구만으로 창 닫기·워크샾 건설·골렘 생산·채집·다리 놓기를 마친다. 번들은 9.9MB 이하다.
- [x] **EL-MCP-2 elecpj.** 완료 기준: 같은 이름의 메서드가 실제 창에서 동작하고, Edit 창과 LAN 창도 조회된다. LAN 전투에서 상대에게만 보이는 정보가 나오지 않는다. 선행: WB-MCP-2.

<a id="ai-priest-safety"></a>

### 0.24 개선 AI의 사제 안전(webpj·elecpj, 2026-12-29 사용자 요청) — 완료(E3064)

[공통 계약](docs/ai-priest-safety-contract-20261229.md)과 [cpppj 항목](LEFT_JOBS.md#ai-priest-safety)을 따른다. 보류 중인 WB-AI20-03(= CP-AIDEF-1)과는 별개다.

- [x] **WB-AISAFE-1 cpppj 변경 이식.** [E3064](docs/webpj-elecpj-ai-priest-safety-3064-20261229.md) 완료. 대상은 `ai-improved-strategy.js`·`ai-improved-director.js`·`raw-campaign-session-ai-improved.js`와 사제 이동 연결이다. 완료 기준: cpppj 헤더와 수치를 대조하는 시험을 포함해 계약의 단위 시험이 통과하고, 보통 난이도와 데모의 결과가 변경 전과 같다. 선행: CP-AISAFE-1~3.
- [x] **EL-AISAFE-1 elecpj 확인.** E3064 완료. 완료 기준: 공유 소스로 싱글플레이에 적용되고, 편집 전투와 LAN은 기존 AI를 그대로 쓴다. 선행: WB-AISAFE-1.

<a id="main-menu-additions"></a>

### 0.25 메인 메뉴 추가 요구 — 팁 삭제·도움말의 "지식"·homepage.js(webpj·elecpj, 2026-12-30 사용자 요청) — 완료(E3071·E3072)

요구, 규칙, 완료 기준은 [공통 계약](docs/main-menu-additions-contract-20261230.md)이 기준이다. ①·②는 [cpppj 항목](LEFT_JOBS.md#main-menu-additions)을 따르고 ③은 webpj·elecpj에만 있다. ①·②를 옮기기 전에 [1593 기록](docs/cpp-canon-1593-20261230.md)의 "다른 판본이 알아야 할 것"을 본다.

- [x] **① 업데이트·기술 지원 팁 삭제** — E3072 완료.
  - [x] **WB-TIP-1 webpj.** [E3072](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md) 완료. `webpj/www/assets/retired-site-text.js`에서 `tip0`을 지우고 뒤 번호를 하나씩 당긴다. 마지막 팁은 옛 번호 39에도 남긴다. 완료 기준: 여섯 언어에서 서로 다른 팁이 39개이고 새 저장소의 첫 팁이 F2 다리 연결 팁이다. 결과가 cpppj와 같고, 원본 비교 모드는 그대로다. 선행: CP-TIP-1.
  - [x] **EL-TIP-1 elecpj.** [E3072](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md) 완료. 완료 기준: 공유 소스로 같은 결과가 나오고 실제 창의 첫 팁을 확인한다. 선행: WB-TIP-1.
- [x] **② 도움말 메뉴의 "지식"** — E3072 완료.
  - [x] **WB-KNOW-1 미션 없이 여는 지식 창.** [E3072](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md) 완료. 공유 장치를 고치는 대신 이 창 전용 화면 트리를 만들었다. 메뉴 글자 장치를 미션 전에도 만들 수 있게 하고, 지식 카드를 메인 메뉴의 대화상자로 감싼다. 완료 기준: 미션에 들어간 적이 없는 상태와 미션에서 돌아온 상태에서 모든 유닛이 활성으로 나오고, 미션 안 F6은 변경 전과 같다. 선행: CP-KNOW-1.
  - [x] **WB-KNOW-2 도움말 메뉴 연결과 화면 확인.** [E3072](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md) 완료. `buildHelpItems`의 "일반 도움말" 바로 아래에 "지식"을 넣는다. 원본 비교 모드에는 넣지 않는다. 완료 기준: 실제 브라우저의 4:3과 와이드에서 바깥 클릭과 ESC로 닫히고 뒤의 버튼은 눌리지 않는다. 카드에서 유닛 도움말로 갔다가 돌아온다. 선행: WB-KNOW-1.
  - [x] **EL-KNOW-1 elecpj.** [E3072](docs/webpj-elecpj-main-menu-knowledge-3072-20261230.md) 완료. 완료 기준: "기술 도움말"이 있는 메뉴에서도 "일반 도움말" 바로 아래에 나오고, 실제 창에서 WB-KNOW-2와 같이 동작한다. 편집기와 LAN에서 메인 메뉴로 돌아온 뒤에도 열린다. 선행: WB-KNOW-2.
- [x] **③ `homepage.js`** — E3071 완료.
  - [x] **WB-HOME-1 메인 메뉴 확장 기능.** [E3071](docs/webpj-elecpj-homepage-3071-20261230.md) 완료. 버튼 추가, 기존 버튼의 클릭 바꾸기, 현재 언어 조회를 게임이 제공한다. 완료 기준: 시험용 스크립트로 세 기능이 동작하고, 스크립트 오류가 게임을 멈추지 않으며, 아무것도 하지 않으면 메뉴 화면이 변경 전과 같다.
  - [x] **WB-HOME-2 기본 템플릿과 불러오기.** [E3071](docs/webpj-elecpj-homepage-3071-20261230.md) 완료. `webpj/www/dist/homepage.js`에 버튼 추가와 클릭 바꾸기 자리만 마련한 템플릿을 둔다. **실제로 추가하거나 바꾸는 메뉴는 없다.** webpack의 폴더 비우기에서 이 파일을 뺀다. 완료 기준: 빌드 뒤에도 파일이 남고 번들에는 들어가지 않는다. 파일이 없으면 404 로그만 남고 게임이 정상 동작한다. 배포 ZIP 전체·축소판에 들어 있다. 선행: WB-HOME-1.
  - [x] **EL-HOME-1 elecpj.** [E3071](docs/webpj-elecpj-homepage-3071-20261230.md) 완료. 소스 배포판은 파일이 들어 있는 것까지 보았고 다시 빌드하지는 않았다. 원본을 `elecpj/app/homepage.js`에 두고 빌드할 때 `app/dist`로 복사한다. 템플릿 내용은 webpj와 같은 방식이고 역시 메뉴를 바꾸지 않는다. 완료 기준: 개발 실행과 배포판에서 불러오고, 파일이 없어도 정상 동작한다. 소스 배포판에서 다시 빌드해도 들어간다. webpj에 elecpj 전용 코드가 없고 외부 접속 제한이 그대로다. 선행: WB-HOME-1.

<a id="web-menu-a11y"></a>

### 0.26 homepage.js 2차 메뉴와 메인 메뉴·도움말 웹 접근성(webpj, 2026-12-30 사용자 요청) — 완료(E3073·E3074)

요구, 범위, 완료 기준은 [계약](docs/webpj-homepage-submenu-accessibility-contract-20261230.md)이 기준이다. 접근성은 사용자가 **메인 메뉴와 도움말 화면까지**로 정했다.

- [x] **WB-HOME-3 homepage.js 2차 메뉴.** [E3073](docs/webpj-elecpj-homepage-submenu-3073-20261230.md) 완료(웹 전체 회귀는 E3074에서 함께 통과). 추가한 버튼에서 옵션·도움말과 같은 메뉴를 열고 항목마다 이벤트를 준다. 완료 기준: 2차·3차 메뉴, 체크, 비활성, 구분선, 언어별 문구가 실제 브라우저에서 동작하고 기존 메뉴는 그대로다. 공유 코드이므로 elecpj에서도 확인한다.
- [x] **WB-A11Y-1 메인 메뉴 버튼과 페이지.** [E3074](docs/webpj-menu-accessibility-3074-20261230.md) 완료. 언어 표시, 캔버스 이름, 버튼의 이름·역할·키보드·초점 표시. 완료 기준: 키보드만으로 시작해 모든 버튼을 누를 수 있고, 마우스 조작과 화면은 변경 전과 같다.
- [x] **WB-A11Y-2 펼침 메뉴.** [E3074](docs/webpj-menu-accessibility-3074-20261230.md) 완료. 옵션·도움말·`homepage.js` 메뉴의 방향키 이동과 체크·비활성·하위 메뉴 상태. 완료 기준: 닫으면 열었던 버튼으로 초점이 돌아간다. 선행: WB-A11Y-1, WB-HOME-3.
- [x] **WB-A11Y-3 도움말 창과 지식 창.** [E3074](docs/webpj-menu-accessibility-3074-20261230.md) 완료. 본문 글자, 링크, 단추, 유닛 버튼. 완료 기준: 키보드만으로 링크를 따라가고 뒤로 돌아오며, 스크롤 밖의 링크도 초점을 받으면 보인다. 선행: WB-A11Y-2.
- [x] **WB-A11Y-4 확인과 남은 항목 기록.** [E3074](docs/webpj-menu-accessibility-3074-20261230.md) 완료. 완료 기준: 여섯 언어의 접근성 트리를 자동으로 확인하고, 색 대비와 누르는 영역을 재서 남는 미준수 항목을 적는다. 실제 스크린 리더 확인은 사용자 몫이다. 선행: WB-A11Y-3.
- [x] **WB-E2E-1 오래 실패해 온 e2e 정리.** [E3075](docs/webpj-pointer-reentry-e2e-3075-20261230.md) 완료. 제품은 정상이고 테스트가 낡은 것이었다. E1910부터 게임이 주 포인터만 받는데 테스트가 만든 사건에 `isPrimary`가 없었다. 테스트를 고치고 실제 마우스 테스트를 더했다.
- [ ] **[사용자] UV-7 실제 스크린 리더 확인.** NVDA 등으로 시작 화면 → 메인 메뉴 → 옵션 → 도움말 → 지식 창을 들어 본다. 자동 검사는 이름·역할·상태까지만 확인했다.

<a id="web-pwa"></a>

### 0.27 웹 앱(PWA) 설치와 오프라인 실행(webpj, 2026-12-31 사용자 요청) — 완료(E3081)

규칙과 배포할 때 주의할 점은 [E3081 기록](docs/webpj-pwa-3081-20261231.md)이 기준이다. elecpj에는 적용하지 않는다.

- [x] **WB-PWA-1 매니페스트·아이콘·서비스 워커.** 완료. 한 번 연 뒤 서버 없이 메뉴와 미션이 실행되고, 새 판은 게임을 시작하기 전에 적용된다. 미션 음악 약 108MB만 처음 쓸 때 받는다.
- **작업할 때.** `webpj/www`의 소스나 자료를 고치면 `npm --prefix webpj run build`가 `www/service-worker.js`도 바꾼다. 함께 커밋한다. e2e는 워커를 막고 돌며 `e2e/pwa.spec.js`만 켠다.
- [ ] **[사용자] UV-8 실제 기기 확인.** 커스텀 맵의 파일 불러오기·내려받기(Safari와 휴대폰)도 함께 본다. 새 웹 배포본을 공개 주소에 올린 뒤 휴대 기기와 PC에서 앱으로 설치하고, 네트워크를 끊어 실행해 본다. Firefox의 오프라인 실행과 갱신은 [E3082](docs/webpj-pwa-3081-20261231.md#firefox)에서 확인했고, Safari는 확인하지 못했다. 선행: 새 웹 배포 ZIP.

<a id="nsmap"></a>

### 0.28 22차 커스텀 맵 새 포맷 `nsmap`(elecpj, 2026-12-31 AGENTS 변경과 사용자 결정) — 완료, 웹은 23차([0.30](#web-custom-map))

[공통 계약](docs/nsmap-contract-20261231.md)과 [cpppj 항목](LEFT_JOBS.md#nsmap)을 따른다. 지도와 여섯 언어의 시나리오를 `이름.nsmap` 하나에 담고, 모든 메시지와 번역을 편집하는 화면을 더한다. cpppj 구현은 [1602](docs/cpp-canon-1602-20261231.md)·[1603](docs/cpp-canon-1603-20261231.md)에서 끝났다. 옮기기 전에 1603의 "다른 판본이 알아야 할 것"을 읽고, 시험은 [공통 표본](shared/nsmap/README.md)을 쓴다. 22차에서 webpj는 범위 밖이었다. 웹의 커스텀 맵은 그 뒤 추가된 23차([0.30](#web-custom-map))에서 한다.

- [x] **EL-NSMAP-1 읽기·쓰기·문구 바꾸기와 기존 맵 변환.** [E3084](docs/elecpj-nsmap-3084-20261231.md) 완료. 전용 코드는 `elecpj/src/editor`에 둔다. 완료 기준: 공통 표본과 원본 433개의 결과가 cpppj와 같다. 선행: CM-NSMAP-1, CP-NSMAP-2.
- [x] **EL-NSMAP-2 파일 장치·목록·저장·Test Battle과 사용자 제작 캠페인.** [E3084](docs/elecpj-nsmap-3084-20261231.md) 완료. 파일은 메인 프로세스(`elecpj/main`의 편집 작업 공간)가 읽고 쓴다. 완료 기준: 계약 4절의 동작이 cpppj와 같고, 렌더러에 Node.js API가 드러나지 않으며, 공식 캠페인·스커미시·Twisted Tide·LAN이 전과 같다. 선행: EL-NSMAP-1, CP-NSMAP-4.
- [x] **EL-NSMAP-3 메시지·번역 편집 화면.** [E3084](docs/elecpj-nsmap-3084-20261231.md) 완료. 언어 선택, 메시지 목록, 문구 편집, 메시지·버튼 추가와 삭제. 완료 기준: 여섯 언어에서 화면과 저장 결과가 cpppj와 같다. 선행: EL-NSMAP-2, CP-NSMAP-6.
- [x] **EL-NSMAP-4 실제 창과 교차 확인.** [E3084](docs/elecpj-nsmap-3084-20261231.md) 완료. cpppj와 서로 연 맵 8개가 같다. 완료 기준: 계약 7절의 5·6번을 확인하고 cpppj가 저장한 맵을 열어 다시 저장해도 내용이 같다. dotnetpj와의 교차 확인은 DN-NSMAP-4에서 한다. 공유 소스를 고쳤으면 webpj와 elecpj 검사를 모두 통과하고, webpj 배포물에 `nsmap` 코드가 없다. 선행: EL-NSMAP-3.
- [x] **EL-NSMAP-5 배포본과 문서.** E3085([배포 기록](docs/nsmap-release-20261231.md)) 완료. ARM64와 macOS는 실행하지 않았다. 완료 기준: 압축을 푼 Windows x64와 WSL의 Linux x64 배포본에서 만들기·저장·Test Battle을 확인하고 소스 배포판도 빌드된다. ARM64와 macOS는 장치가 있을 때 확인한다. 선행: EL-NSMAP-4, DN-NSMAP-4.

<a id="editor-map-list"></a>

### 0.29 커스텀 맵 목록 창 개편(elecpj, 2027-01-01 사용자 요청) — 완료, webpj 제외

[공통 계약](docs/editor-map-list-contract-20270101.md)과 [cpppj 항목](LEFT_JOBS.md#editor-map-list)을 따른다. Edit의 맵 목록을 한 줄에 하나로 바꾸고, 화살표 페이지 버튼과 검색을 넣는다. 전용 코드는 `elecpj/`에 두고 `webpj/www`에는 넣지 않는다. 공유 소스를 고치게 되면 webpj의 동작이 그대로인지 양쪽 검사로 확인한다.

- [x] **EL-MAPLIST-1 거르기·페이지 계산과 전용 창.** [E3086](docs/elecpj-map-list-3086-20270101.md) 완료. 연결할 곳은 `elecpj/src/platform/editor-catalog.js`이고, 창은 새 맵 이름 창(`client-fort-name-dialog.js`)의 부품으로 만든다. 완료 기준: 공통 표본의 결과가 cpppj와 같고 계약 6절의 1~7번을 지킨다. `tell-map-menus.js`와 `menu-columns.js`는 멀티플레이 저장 요새 목록이 계속 쓴다. 선행: CP-MAPLIST-2.
- [x] **EL-MAPLIST-2 WebMCP와 실제 창 확인.** [E3086](docs/elecpj-map-list-3086-20270101.md) 완료. 관련 시험만 돌렸고 전체 회귀는 하지 않았다. 완료 기준: 계약 6절의 8번과 여섯 언어·네 해상도의 실제 Electron 창. 이 창을 누르던 `smoke-editor-menus.mjs` 같은 도구를 고친다. webpj와 elecpj의 검사를 모두 통과한다. 선행: EL-MAPLIST-1, CP-MAPLIST-3.

<a id="web-custom-map"></a>

### 0.30 23차 webpj용 커스텀 맵(2027-01-01 등록) — 완료(E3088~E3092), 배포와 실제 기기 확인 남음

요구, 동작, 위험, 완료 기준은 [공통 계약](docs/webpj-custom-map-contract-20270101.md)이 기준이다. Edit를 누르면 맵 생성·맵 불러오기·취소를 고르고, 편집 화면은 elecpj와 같으며, 저장은 `nsmap` 파일을 내려받는다. 맵 목록 화면과 `.fort`는 대상이 아니다. 계약 4절의 네 가지는 2027-01-01에 사용자가 권장안으로 정했다.

- [x] **WB-CMAP-1 elecpj 편집기에서 단독 편집과 LAN 나누기.** [E3088](docs/elecpj-solo-editor-3088-20270101.md) 완료. 대상은 `netstorm-editor-state.js`·`netstorm-editor-install.js`·`netstorm-editor-main-menu.js`·`editor-runtime.js`와 이들이 부르는 `client-packet-sources.js`·`startup-recovery-read.js`·`native-fort-state.js`다. LAN 기능은 `elecpj`에서 주입한다. 완료 기준: 단독 편집 쪽 모듈이 `elecpj/src/network`를 정적으로 import하지 않는다. elecpj의 편집·일반 요새·LAN 대기실·전투·재접속이 전과 같고 elecpj 전체 회귀와 실제 창 확인이 통과한다.
- [x] **WB-CMAP-2 공유 모듈을 `webpj/www`로 옮기기.** [E3089](docs/webpj-shared-editor-3089-20270101.md) 완료. elecpj는 옮긴 모듈을 import한다. 맵 목록 창과 메인 프로세스 파일 장치는 elecpj에 남긴다. 대응표, 웹 경계 기록, 소스 배포 목록, 분리 검사도 맞춘다. 완료 기준: 웹의 화면과 동작은 그대로이고 두 판본의 전체 회귀가 통과한다. 선행: WB-CMAP-1.
- [x] **WB-CMAP-3 메모리 파일 장치.** [E3090](docs/webpj-edit-menu-3090-20270101.md) 완료. elecpj `editor-files.js`와 같은 동기 모양으로 만든다. 완료 기준: 공통 표본(`shared/nsmap`)과 편집 맵 저장소 시험이 elecpj와 같은 결과를 낸다. 선행: WB-CMAP-2.
- [x] **WB-CMAP-4 메인 메뉴의 세 선택지와 파일 불러오기.** [E3090](docs/webpj-edit-menu-3090-20270101.md) 완료. Chromium과 설치된 Firefox에서 파일 선택 창이 열린다. Safari와 휴대폰은 확인하지 않았다. 캔버스 메뉴의 누름에서 파일 선택 창이 열리는지 먼저 확인한다. 완료 기준: 계약 3절의 맵 생성·불러오기·열 수 없는 파일이 여섯 언어에서 된다. 선행: WB-CMAP-3.
- [x] **WB-CMAP-5 편집 화면, 내려받기 저장, Test Battle.** [E3091](docs/webpj-map-editor-play-3091-20270101.md) 완료. 전투에서 메인 메뉴로 바로 나오면 맵을 잃던 길도 막았다. 저장할 때의 내려받기와 편집 나가기 창(`LeaveEditMode`)의 여섯 언어는 [E3090](docs/webpj-edit-menu-3090-20270101.md)에서 먼저 넣었다. 나머지는 탭을 닫을 때의 경고, 시나리오 편집과 배치, 다른 이름으로 저장, Test Battle을 다녀온 뒤 맵이 그대로인지의 확인이었다. 완료 기준: 계약 3절의 나머지와 6절의 1·4·5번. 선행: WB-CMAP-4.
- [x] **WB-CMAP-6 교차 확인과 마무리.** [E3092](docs/webpj-custom-map-finish-3092-20270101.md) 완료. Safari와 실제 휴대폰은 배포한 뒤 UV-8과 함께 사용자가 본다. 세 판본과 서로 열기, 크롬·Firefox·설치한 웹 앱, WebMCP 창 조회, 도움말 세 언어와 `docs/formats/nsmap.md`의 웹 안내, 번들 크기. 완료 기준: 계약 6절 전부. 전체 회귀와 웹 배포 ZIP의 시점은 사용자에게 묻는다. 선행: WB-CMAP-5.

<a id="web-panels"></a>

### 0.31 시나리오 편집과 스커미시 설정의 웹 기반 창(webpj·elecpj, 2027-01-01 사용자 요청) — 완료(E3095)

요구, 화면 구성, 위험, 완료 기준은 [공통 계약](docs/web-setup-panels-contract-20270101.md)이 기준이다. 값을 다루는 부분은 그대로 두고 화면만 바꾼다. 소스는 `webpj/www`에 두고 두 판본이 함께 쓴다. cpppj와 dotnetpj는 대상이 아니다.

- [x] **WB-PANEL-1 공통 창.** [E3095](docs/web-setup-panels-e3095-20270101.md) 완료. 배경, 포커스, 닫기 확인, 게임 입력 막기, 좁은 화면, 접근성, WebMCP 조회와 누르기. 설정 복사 창과 모드 창이 쓰는 처리를 모은다. 완료 기준: 두 기존 창의 동작이 전과 같고, 한글 조합 입력이 게임에 새지 않는다.
- [x] **WB-PANEL-2 스커미시 설정.** [E3095](docs/web-setup-panels-e3095-20270101.md) 완료. 값이 단순해 공통 창을 먼저 검증하기 좋다. 완료 기준: 계약 5절과 7절의 1·4. 선행: WB-PANEL-1.
- [x] **WB-PANEL-3 시나리오의 기본·플레이어·유닛·인공지능·동맹.** [E3095](docs/web-setup-panels-e3095-20270101.md) 완료. 완료 기준: 지금 화면의 해당 항목을 모두 고칠 수 있고 같은 입력이면 저장 결과가 같다. 선행: WB-PANEL-1, WB-CMAP-6.
- [x] **WB-PANEL-4 메시지와 번역.** [E3095](docs/web-setup-panels-e3095-20270101.md) 완료. 조건별 목록, 본문과 단추, 미리보기, 두 언어 나란히 보기. 완료 기준: 계약 4절과 7절의 1~3. 선행: WB-PANEL-3.
- [x] **EL-PANEL-1 elecpj 확인.** [E3095](docs/web-setup-panels-e3095-20270101.md) 완료. 다섯 해상도와 전체화면·업스케일링, 지금 화면을 누르던 도구 수정, 저장 파일이 cpppj·dotnetpj에서 열리는지. 완료 기준: 계약 7절 전부. 선행: WB-PANEL-2, WB-PANEL-4.
- [ ] **WB-E2E-PLAY-1 가끔 실패하는 스커미시 진행 시험의 기준.** `webpj/e2e/skirmish-play.spec.js`는 무작위 섬에서 1분 동안 AI의 다리가 50개를 넘기를 기대한다. 변경 전 커밋에서도 절반쯤 실패한다. 섬을 고정하거나 기준을 낮추되, AI가 멈춘 것을 놓치지 않아야 한다.

## 1. 범위와 유지되는 결정

- **범위.** webpj는 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외하며(커스텀 맵 편집은 [23차](#web-custom-map)로 범위에 들어왔다), 그중 AGENTS가 정한 것은 elecpj가 맡는다(7절). 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다(EL-2c 확장 지점도 미등록이면 같은 오류라 웹 동작은 그대로). 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(번들 Git 추적, `www` 폴더를 그대로 배포). 번들 없는 디버그 페이지는 `www/debug.html`이다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다. **`webpj/www`는 elecpj를 import하지 않는다**(`webpj/tests/elecpj-separation.test.mjs`).
- **시간·입력·수명.** ‘클릭하여 시작’ 입력에서 오디오를 활성화하고, 그 앞 시작 그림 중의 입력은 남은 그림만 건너뛴다(E2812). 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락은 영어로 대체하고(6개 언어) 미션 문구는 cpppj 확정본을 기본으로 삼는다.
- **외부 링크.** Tell/도움말의 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다(elecpj는 같은 세 프로토콜만 OS 기본 프로그램으로 연다). [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(3-3·3-4는 2026-12-07 사용자 보고)와 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 2026-12-27에는 캠페인 스테이지 플레이를 모두 마쳤다고 알렸다(3-2·3-5 포함, 저장 기록은 없음). 사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 후속 검증에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다(elecpj 포함).

<a id="done-summary"></a>

## 2. 완료 범위 요약

단위별 상세·이전 보관본 목록은 [E3034 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034) 2절에 있다. 웹 이식 잔여 0은 사용자 자연 완주·전체 음향/외관 동일성을 뜻하지 않는다.

| 묶음 | 완료 범위·대표 근거 |
| --- | --- |
| 웹 기반·월드·Session·화면·게임 진행 | WB00~E1505. [L2/고정 시각](docs/webpj-fixed-time-mode-20261123.md)·[미션 흐름](docs/webpj-mission-outcome-flow-20261121.md) |
| Electron 셸·저장·Edit·LAN·MCP | E1506~E2062. [계획](docs/elecpj-plan-20261201.md)·[두 창 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md)·[MCP](docs/elecpj-mcp-local-2025-20261212.md) |
| FSR/AA·Linux·같은 입력 재생·보안 | E2065~E2795. [FSR](docs/elecpj-fsr-product-2123-20261212.md)·[전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md)·[재감사](docs/elecpj-security-reaudit-2791-20261218.md) |
| 사용자 요구·버그·메타·교차·AI·배포 | E2796~E3026. [난이도](docs/webpj-difficulty-unlock-2820-20261221.md)·[재접속](docs/elecpj-reconnect-remote2-restart-2947-20261223.md)·[Node 서버](docs/elecpj-standalone-server-2987-20261223.md)·[개선 AI](docs/webpj-elecpj-ai-improved-20261224.md) |
| 최신 후속·문서·배포본 확인 | E3027~E3035. [인트로 영상](docs/elecpj-intro-movie-3035-20261226.md)·[AI 자금](docs/webpj-ai-funds-3027-20261226.md)·[원격 참가자](docs/elecpj-remote-participants-3028-20261226.md)·[제품1579 기준선](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md)·[moddev](docs/elecpj-moddev-package-3031-20261226.md)·[종료 시간/소스 배포 빌드](docs/elecpj-exit-delay-packaged-3032-20261226.md)·[DN 배포본 교차](docs/elecpj-dn-packaged-lan-3033-20261226.md) |

정기 회귀의 최신 결과와 다음 차수는 **0.1절 표만** 갱신한다.

## 3. webpj 남은 작업과 실행 순서

### 3.0 개발 방식

Tutorial1 하나를 Load→Start→표시→입력→진행까지 먼저 확인하고 전체 34경로로 넓혔다. cpppj 클래스 단위로 기존 시험을 옮기고 원본 x86 fixture를 직접 읽는다. 플랫폼 경계는 대응표의 `adapt`로 판정한다. 생성 표는 생성 도구의 `--check`로 대조한다.

### 3.1 단계별 항목 목록

단계 안에서 선행 조건을 따라 위에서부터 진행한다. 막힌 사유를 기록하고 다음 항목으로 간다. 여러 독립 작업을 묶은 항목은 `- [ ]` 세부 단위로 나누고 세부마다 완료 기준을 적는다(세부 단위는 머리 수에 넣지 않는다).

4-D 조립 85/85·5-A 렌더러 46/46·5-B HUD/카메라 13/13·5-C 화면 허브 6/6·6 입력/경제 10/10·7 전투/AI 7/7은 완료했다. 완료 체크·단위별 근거는 [E3034 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034) 3.1절과 그 앞 보관본에 있다. 아래에는 남은 M4만 유지한다.

#### 8 미션 수명·안내·대본·소리·채팅·도움말 (8/9)

완료한 체크: 대본·대화창(E1263)·소리 본체(E1261)·음악(E1258)·글자·설정·그림(E1261)·적응 fixture(E1263)·도움말·Tell(E1197~E1240)·동영상(E1202 웹 제외)·미션 수명(E1085~E1161). 실제 청취 판정은 사용자 확인 범위이다.

- [ ] **M4**<a id="wb-m4"></a> — 일반 31 + 데모 3경로의 진입·진행·저장과 한국어 미션 문구를 확인한다. 자연 완주는 1절의 사용자 확인 범위다.
  - 완료: 31개 미션 연속 시작(E1121·E1157), 장시간 진행과 서비스 연결(E1122~E1124·E1158), 데모 진행·재시작(E1125), 시계 정지 누수(E1132~E1133), 몽키 시험(E1128·E1134·E1165), 승패 뒤 흐름과 진행 저장·다음 미션 해제(E1152·E1161), 한국어31미션 첫 안내 줄폭(E1430). [모든 미션 시작](docs/webpj-all-missions-start-20261120.md) · [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md)
  - 2026-12-28 [E3048 실제 실행](docs/webpj-elecpj-mission-check-3048-20261228.md) — 웹과 Electron에서 각 31개 미션 진입, 캠페인 16개 대기, 튜토리얼 생산·건설 허용 구간을 확인했다. E3049에서 튜토리얼 1~6의 플레이어·동맹·적 자금 가산 제외도 확인했다. Electron 1-1은 아군 AI가 31,700프레임에 승리해 저장·재실행 후 1-2 해제를 확인했고, 1-3·1-5도 아군 AI로 각각 12,000프레임 생산을 관찰했다. 웹 실전 검사의 단가·난이도·미리보기 판정을 교정했다. 다른 미션의 공격·포획·희생·승리 후반은 이번 사용자 지시로 건너뛴다.
  - 완료(자연 승패·저장): 자동 승리·저장 1-1·1-2·1-5(E1394·E1369·E1371)·스커미시(E1439), 사용자 실제 완주 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(2026-11-29~12-07 보고, 재실행 후 저장·오라클 대조 없음), 사제 훈련 ‘비밀’ 제외8개(2026-12-01)와 1·2단계 기록 보완(E1505), 한국어 자동 점검(E1430·E1462·E1485). [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련](docs/webpj-priest-training-progress-20261201.md)
  - [ ] **M4-01 Tutorial2·3 후반** [사용자] — E1883이 고정 시각 L3 재생을 Tutorial2 4900·Tutorial3 3000프레임까지로 줄여 Tutorial2 4920 이후 회수·5400 승리와 Tutorial3 3150 이후 적 섬 무기 배치·공격·포획·승리·Tutorial4 해제를 넘겼다([범위표](docs/webpj-l3-tutorial-policy-1883-20261210.md)). 완료 기준: 두 미션의 완료 창·다음 미션 해제 기록. UV-1.
  - [ ] **M4-02 Tutorial4~6 후반** [사용자] — Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후의 공격·포획·희생·승리(E1884 Tutorial6 L3는 건설6100·생산5600까지). 완료 기준: 세 미션의 완료 창·다음 미션 해제 기록. UV-1.
  - [x] **M4-03 캠페인3-2·3-5** [사용자] — 2026-12-27 사용자가 캠페인 스테이지 플레이를 마쳤다고 알렸다. 미션별 저장·다음 미션 해제 기록은 전달받지 않았다.
  - [ ] **M4-04 사제 훈련 마지막 ‘비밀’ 스테이지** [사용자] — 완료 기준: 자연 완주·완료 기록 확인(9개 중 마지막). UV-1.
  - [ ] **M4-05 한국어 중간 안내 실제 화면** [사용자] — 미션 본문 줄 나눔 포함. 완료 기준: 안내별 화면 확인 기록과 지적 반영. UV-1. [E3052](docs/webpj-korean-guide-3052-20261228.md)에서 로컬 Chromium 9개 미션의 18개 창(중간·종료 7개 포함)을 실제 진행으로 확인했다. 200줄의 표시 폭과 단추 34개를 대조했다. 1-5는 아군 AI로 20초·120초 안내와 패배를 봤다. 나머지 조건부 안내와 공개 배포판의 사용자 확인은 남았다.
  - [ ] **M4-06 한국어 문장·용어 사람 검수** [사용자] — 3.7절 6차. 완료 기준: 지적 목록과 반영 단위 기록. UV-3.

### 3.2 실행 순서와 남은 마일스톤

M1 → 4-D L2 → M2 → M3 → M4 → M5 순으로 진행했다. 9단계(M5)는 원본 시계를 유지하며 [기본 출력·향상 잠금](#web-output-frame-quality), 성능·메모리, 브라우저/GUI Linux와 정적 배포를 검증한다. 숫자 60/120 선택 검증은 2026-11-29 사용자 결정으로 대체했다.

**M5 완료(자동 검증 범위):** 네 브라우저 하위 경로 배포·새로고침·캐시(E945·E1395·E1394), Linux GUI 세 화면비·저장·모드(E1397·E1402·E1468·E1484), 시계·메모리(E1403·E1404·E1435), 와이드 승리·화면비 복귀·성능 52.6~54.9FPS·고DPI·1280 논리 상한(E1443·E1449~E1462·E1488). 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.2절.

<a id="wb-m5"></a>

**M5 남음(물리 환경·사람 확인):**
- [ ] **M5-01 물리 주사율별 기본 표시** (M5-a) [장치] — 실제 60/120Hz 등 모니터에서 기본 모드의 표시·게임/음향 속도를 측정하고 향상이 잠겨 있는지 확인한다. 완료 기준: 물리 표시 환경의 측정 기록(원격 32Hz·headless·Xvfb 결과로 대체하지 않음, E1460). UV-4. **60Hz 측정 완료.** Windows 콘솔의 실제 Chromium 창에서 4:3과 16:9 각각 20초 동안 1,201프레임을 처리했다. 기본 선택·향상 잠금, 게임 시계와 Web Audio 진행을 확인했다. 이 모니터의 열거 목록은 최고 75Hz라 120Hz급 측정이 남았다. [E3051 측정 기록](docs/webpj-monitor-60hz-3051-20261228.md)
- [ ] **M5-02 물리 모니터 이동·OS 배율 변경** (M5-b) [장치] — 완료 기준: 사용자 확인 기록(E1461·E1462는 브라우저 배율 변경까지). UV-4.
- [ ] **M5-03 와이드 전투 육안** (M5-c1) [사용자] — 모든 교전의 16:9 표시. 완료 기준: 사용자 확인 기록. UV-4.
- [ ] **M5-04 효과음·음악·위치음향 청취** (M5-c2) [사용자] — 완료 기준: 사용자 확인 기록. UV-4.
- [ ] **M5-05 실물 터치 기기의 길게 누르기·회전 버튼** [장치] — 길게 눌러 오른쪽 클릭(E1906~E1921)과 조각 회전 버튼(E2933)은 Pointer Events 변환과 Chromium 터치 에뮬레이션(`hasTouch`)까지 확인했다. 완료 기준: 실물 터치스크린·펜·모바일 브라우저에서 길게 누르기의 우클릭 동작과 회전 버튼(표시·회전·숨김)을 사용자가 확인한 기록. UV-4.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남긴다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs` 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 웹은 고정 시각 모드(`?fixed=25`, `stepFixedFrames`)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`, L3는 `e2e/l3-*.spec.js`와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다.

과거 M1 원래크기 비교에는 `screen-compare.mjs --historical-title-size`를 명시한다(E1544). 기본 headless/제품은 E1541 높이 확대를 유지하며 과거 그림의 일치를 현행 확대 메뉴 전체 동일성으로 세지 않는다. [사용법·검증](docs/webpj-historical-menu-oracle-20261202.md)

### 3.4 cpppj 현황과 기준선 관계

cpppj 최신 소스는 1579, 최신 ZIP·전체 회귀는 1580이다. 웹 대응표 기준선은 제품1579, 오라클 기준선은 제품1313이며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **기준선 뒤 CP 변경 판정(웹·Electron 소비 완료):** CP1446~1471 길게 누르기·사용자 제보·생산 덱·운반체/사제 현재 권한·UDP 공유/메타 삭제/영역 읽기, CP1472 시작 화면·Edit 장부 이동([3.6](#el-cp1472)), CP1476~1478 최종 엔딩(웹② E2797, Electron 공유), CP1479 멀티 취소 복귀(웹 제외, Electron E2796, 행 base 기록만 EL-8-07), CP1480·1481 기록(제품 변경 없음). 항목별 원문은 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816) 3.4절과 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 3.4·3.6절. [엔딩](docs/final-campaign-ending-1101-contract.md) · [생산 덱](docs/production-deck-columns-20261212.md) · [길게 누르기](docs/long-press-right-click-20261206.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

<a id="wb-user-checks"></a>

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4-05·M4-06, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-01~04(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [x] **WB-UC-01 도움말·안내 마나 아이콘(E1336) 대조** — 원본 10.78을 실행해 여섯 유닛의 도움말을 비교했고 아이콘 픽셀이 모두 같다. 함께 본 F6 지식 창에서 아직 없는 유닛이 붉게 나오던 결함을 고쳤다([E3059](docs/webpj-original-help-compare-3059-20261229.md)).
- WB-UC-02 시작 화면의 배포본 처음 방문은 E2936에서 닫았다: 공개 배포 주소를 새 프로필(headless Chromium, 한국어)로 열어 로딩(제목 없음) → 시작 그림 → 클릭하여 시작 → 메뉴를 오류 없이 확인했다(근거는 Git 제외 `extracted/wb-uc-02/`와 이 줄, 단위 문서 없음). 실기기 눈 확인은 UV-1 중 함께 본다.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴은 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 갈무리11 woff2(일반·굵은)는 공개 데이터 `www/data/fonts`에서 직접 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 공통 글꼴 줄의 ‘webpj는 Google Fonts CDN’ 문구에 맞춘 변경 단위는 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

<a id="cpp-recent-1546"></a>

**최근 변경의 판정 요약.** cpppj 1483~1580 가운데 이식 대상은 모두 반영했다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, LAN·Edit 변경은 웹에서 ①이라도 elecpj 판정을 단위 문서에 따로 적는다.

| cpppj | 내용 | WB/EL 상태 |
| --- | --- | --- |
| 1467~1546 | 운반체/사제 현재 권한·UDP 공유·시작 화면·Edit 장부·최종 엔딩·BYTE HP·건설 실패·메타 등 | 완료. [변경표](docs/cpp-recent-changes-handoff-20261221.md) · [분류](docs/webpj-elecpj-cp1546-audit-2836-20261221.md) · [행 base](docs/webpj-cp1546-row-base-2940-20261223.md) |
| 1547·1548 | 자기 서버 루프백 접속, 검색 진행 창 | 완료(EL-CP1547-1 [E2986](docs/elecpj-self-server-loopback-2986-20261223.md), 진행 창은 E2968이 먼저) |
| 1549~1554 | 메타 master 부재, 메뉴 끝 단독 `%`, 결과 Continue, 개인 fort 배포 제외, 번역·스커미시 시작 6언어 | 완료(EL-CP1549-1·WB/EL-CP1550-1·EL-CP1551-1·EL-CP1552-1·WB/EL-CP1554-1). [E2992](docs/webpj-elecpj-cpp-end-1550-1554-2992-20261224.md) · [E2993](docs/elecpj-cpp-end-1549-1552-2993-20261224.md) · [E2995](docs/elecpj-cpp-end-1550-1554-screens-2995-20261224.md) · [E2997](docs/elecpj-meta-master-leave-2997-20261224.md) · [E2998](docs/elecpj-lan-retreat-continue-2998-20261224.md) |
| 1555 | NetstormHQ 안내 삭제 | 완료(E2989). 원본 비교 모드의 웹과 cpppj 제품은 도움말 표시가 다르다 |
| 1560·1561 | 서버 IP·포트 직접 접속 | 완료(E3007) |
| 1562 | 원격 참가자 수락 설정 | 완료(E3028). 실제 다른 네트워크 확인만 남음 → [EL-RMT-07](#el-remote-players) |
| 1563~1566 | 메타→전투 로그인 경합, LAN 희생 훅·랭크, 메시지 종류 | 완료(E3008~E3010·E3018). [7.4절](#cpp-stage3-1568) |
| 1569~1572 | 20차 개선 AI | 완료(E3011·E3012). [7.4절](#cpp-ai20-1571) |
| 1576·1580 | MSVC 호환·회귀·배포 | 이식 대상 아님 |
| 1577 | AI 자금 재차감 | 완료(E3027) → WB-CP1577 |
| 1578 | 제단 표시 필터·사제 해방 배치·희생 기한 | 이미 같음: E3024·E1269와 `sacrificeTooEarly`(`raw-campaign-session-carrier-input.js`, E3017). 자연 희생·해방의 화면은 사용자 확인 |
| 1579 | 로딩 글꼴, 안내 창 위치와 Esc, 지원 문구 | 로딩 글꼴은 cpppj의 ANSI 변환 문제라 해당 없음. 지원 문구는 완료(E3027), 안내 창은 이미 같음(E3029) |

<a id="cpp-1577-1580"></a>

**완료한 최신 후속(2026-12-26).**

| ID | 결과·근거 |
| --- | --- |
| WB-CP1577-01~04 | 표시 SP의 지갑 재가산 제거·수집자 사전 비용 검사·실제 비용 업그레이드·모든 AI 지갑 재관측 완료. 구 AI L3는 옛 오라클 조건과 제품 규칙을 구별해 다시 일치시켰다. [E3027](docs/webpj-ai-funds-3027-20261226.md) |
| WB-CP1579-01 | 지원 문구가 마지막 절인 경우·끝 줄바꿈 없음·반복 적용 경계 완료. [E3027](docs/webpj-ai-funds-3027-20261226.md) |
| EL-CP1579-01 | 메타 안내의 지도 중심·Esc 닫기·다음 Esc 메뉴를 실제 창으로 확인, 수정 불필요. [E3029](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md) |
| WB-PMAP-01·WB-AI20-04 | 변경 30행 판정·개선 AI/희생 새 단위 3개 등록·Electron 17행 base 갱신. 웹 기준선은 제품1579다. [E3029](docs/webpj-elecpj-rebaseline-1579-3029-20261226.md) |

착수 전 코드의 결함 설명·완료 기준은 [E3034 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034) 3.6절에 보존했다. 다음은 장치 확인 잔여다.

- [x] **EL-CP1518-1 메타→전투의 준비 Core.** 웹①, EL②. 수정은 E2857에서, 입력 중 시작·전투 진입·입력 정리·정상 종료의 실제 확인은 [E3044](docs/elecpj-external-dictionary-3044-20261228.md)에서 끝났다. [CPP 근거](docs/testing/cpp-native-core-1518-20261221.md) · [E2857](docs/elecpj-prepared-meta-core-2857-20261221.md)
- <a id="cpp-end-1557"></a><a id="el-cp1472"></a>**지난 판정 원문:** 1547~1557 전달 항목은 [E3026 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3026) 3.6절, 1483~1546은 [E2985 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261223-through-e2985)·[E2931 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261222-through-wb04-e2931), 1472 시작 화면·Edit 장부 이동은 [웹 판정](docs/webpj-cp1472-startup-audit-2523-20261216.md)·[Electron 검증](docs/elecpj-editor-relocation-2510-20261216.md), 그 앞은 [E2805 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261219-through-wb04-e2805) 3.6절에 있다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료, AGENTS 4차 2차 이유(AI 작업)의 배치 가능 좌표 조회 도구는 E2949([WB/EL-MCP-1](#mcp-placement)). **2026-12-29 추가 MCP 요구는 미구현([WB-MCP-2](#mcp-dialog-play)).** 와이드 전투 종합 확인은 M5-03·04. [해상도](docs/resolution-policy-1280-20261128.md) |
| 5 | localStorage 설정·진행 저장·오류 대응·Reset All 완료. 실제 승리의 완료값 저장·새로고침·다음 미션 해제(E1394·E1369·E1371)와 사제 훈련 완료 키 보완(E1505) 확인. |
| 6 | 메뉴·Tell·도움말·대본·게임 안 문구·글자 품질·M2 오라클·첫 안내 줄폭·고DPI·전역 누락 점검(E1485)까지 구현. 중간 안내 실제 화면과 사람 검수가 남았다(M4). Electron 멀티플레이 화면 문구는 E2806, Edit 메뉴 문구 누락은 E2841/EL-8-08에서 보완했다. |
| 7 | 초기화·적재·프레임·이벤트·화면 관찰·오디오 오류를 console에 보고하고 프레임 예외 뒤 계속 진행(E862·E944·E1338). 남은 일 없음. |
| 8·9 | 웹 범위 제외(AA/FSR, Edit 시나리오 편집) → elecpj EL-6·EL-8. 시나리오 편집은 23차에서 웹에도 넣는다 |
| 10 | NB 34개 대조(E1455): 웹 수정 7·자료 필요 10·미재현 4·웹 제외 13. 자료 미확정 14건은 사용자 제보/재현 자료 범위, 웹 제외 13건 중 멀티·Edit 관련은 elecpj EL-10. [개별 판정](docs/webpj-known-bugs-scope-audit-20261127.md) |
| 11 | 종전 쉬움/보통/어려움 계산·연결·Options·실제 예약 배율(E1418)·채취 유닛 절반(E1436)·미션 중 변경 차단(E1487) 완료. **최신 5단계 수치·숨김/해금은 웹·공유 E2820, Electron 파일/새 ZIP E2821 완료다.** [기존 난이도](docs/webpj-skirmish-difficulty-20261121.md) |
| 12 | 스커미시 UI·무작위 섬·간헐천·AI 진행·패배·아군 AI 승리(E1439)·Outpost 연결(E1434·E1447·E1448) 완료. 시작 섬 후보2개 제외와 유지20개 지면 검사는 E2840 완료했다([WB-SKM-01](#wb-skm)). [규칙](docs/webpj-skirmish-setup-20261120.md) · [Outpost](docs/webpj-outpost-construction-close-20261127.md) |
| 13 | 6개 언어 구현·브라우저 검증 완료(E1410·E1412·E1504), 네 언어 LAN 27문구 추가(E2807). 모국어 문장 교정은 3.9절 사람 확인. |
| 14 | QuickJS 불필요. webpj가 공통 모드 API 기준 구현이다(아래). |
| 15 | Reset All 확인 창·확정 가드와 모드 저장 키 삭제(E863·E1251·E1480·E1483), JSON 두 행(E1487) 완료. |
| DN 16~18 | 16차 DLSS/FSR 3.1과 17차 업스케일링 도구는 웹 대상이 아니다(16차 FSR 3.1과 18차는 2026-12-30부터 cpppj도 대상). **18차 향상된 에셋은 AGENTS `d8598ed8a`에 따라 webpj 제외, elecpj 포함([EL-14](#el-14)).** 웹 배포물·번들·`webpj/www/data`·`prepare-assets` 결과에 향상 자산·옵션 행·저장 키·코드가 들어가지 않음을 EL-14-01 분리 검사로 지킨다. 기존 공통 메뉴 타이틀 RGB(CP1442·E1603 `titleMenu2x.bmp`)는 18차 이전 개선이라 웹에서 현행을 유지한다. |
| 21 | 새 캠페인 "Twisted Tide". 웹·Electron 모두 포함(2026-12-29 사용자 확인), 착수 전 → [0.22](#keep-your-island) |
| 22 | elecpj에서 완료 → [0.28](#nsmap). 웹은 23차에서 같은 형식을 쓴다 |
| 23 | webpj용 커스텀 맵. 진행 중(2/6) → [0.30](#web-custom-map) |
| EL 19 | elecpj 전용 차수(AGENTS `4d40ffaef`): cpppj `R.exe` 대용 단독 Node.js 서버는 웹 대상이 아니다 → [EL-15](#el-15). 스크립트·서버 번들이 webpj 배포물에 들어가지 않음을 EL-15-07로 확인한다. |

<a id="mcp-placement"></a>

- [x] **WB/EL-MCP-1 배치 가능 좌표 조회 WebMCP 도구** (AGENTS 4차 2차 이유, 2026-12-23 `6ba6b1d58`) **완료(E2949).** 웹 `netstorm_placement_candidates`·elecpj 같은 이름 메서드가 덱에서 집은 다리·유닛의 커서 주변 배치 가능 좌표를 돌려준다(게임 조작은 기존 `netstorm_input`, `webpj/www/platform/webmcp-tools.js` elecpj 공유). 실제 1-1 월드에서 조회 좌표 배치 성공·상태 불변을 시험했다(웹 3·elecpj 2). 실제 창 호출은 다음 실제 창 묶음에서 함께 본다. [E2949](docs/webpj-elecpj-mcp-placement-2949-20261223.md)

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[예제](shared/modding/v0/examples/session-observer.nsmod.json). WB 쪽 공개 계약·이름 정렬·모드 로드·관리 화면은 E1471~E1483에서 끝났다([근거](docs/webpj-mod-session-math-20261128.md) · [사용법](docs/webpj-mod-options-20261128.md)). cpppj는 CP-MOD-1~5를 끝냈고([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)), DN도 MOD-1~5c를 완료했다(2.454~2.459)([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)). CP1431의 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. elecpj는 같은 모드 실행기(sandbox iframe·Worker)를 쓰며 Node API를 노출하지 않는다.
- [x] **WB-MOD 공통 적합성 시험(WB-MOD-01·02, 2026-12-25 완료).** 같은 모드 패키지를 webpj·cpppj·dotnetpj에서 돌려 등록·사건 출력, 수학 285벡터의 비트, 난수 표본, 유니코드·한도 결과가 모두 같음을 확인했다. [적합성 입력](shared/modding/v0/conformance/README.md) · [DN 2.454](docs/dotnet-canon-2454-20261225.md) · [DN 2.455](docs/dotnet-canon-2455-20261225.md)
- <a id="el-moddev"></a>**EL-MODDEV-1 완료(E3031).** `moddev` 세 언어 튜토리얼/API md·html판을 네 Windows/Linux ZIP과 소스 배포판에 포함했다. 문서 25개·링크 120개, Windows x64의 세 예제 실행을 확인했고 소스 배포본 새 폴더 빌드도 E3032에서 확인했다. Linux ZIP은 Windows에서 패키징 도구를 직접 호출해 만든 것이므로 Linux 실행 확인을 뜻하지 않는다. macOS 실제 패키징/서명·압축 해제 실행 때 문서도 함께 확인한다(EL-11-06·07, UV-5). [E3031](docs/elecpj-moddev-package-3031-20261226.md)·[E3032](docs/elecpj-exit-delay-packaged-3032-20261226.md)

<a id="wb-skm"></a>

- [x] **WB-SKM-01 스커미시 시작 섬 후보 2건 판정(E2840).** 지지 지면이 없는 `sh3_n_2`4·`tnron51`4를 실제 공유 월드에서 재현해 제외했고(CPP1504와 같은 20후보, 공개 fort10·자산511) 남은 후보의 사제 지면/이동 가능을 확인했다. [근거](docs/webpj-elecpj-skirmish-ground-2840-20261221.md)

### 3.8 원본 관측 연결 이월

완료: 입력·장치(E1269)·렌더러·음악(E1263)·채팅 허브(E1169~E1175)·점 명령/HTML(E1192, HTML `$Input=`은 웹 범위 밖). 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336). [원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**구현·자동 검증 완료.** 영어·한국어·일본어·독일어·프랑스어·스페인어 6개 언어를 지원하며, CP1392~1394의 원천 조사·공통 확정본을 `webpj/www` 공개 자산으로 썼다. 선택·자동 감지·저장, 메뉴/Tell·도움말·미션·11.01 UI·조건 안내39키, 악센트·합자 등 원본 비트맵 글리프를 확인했다. [웹 결과](docs/webpj-six-languages-20261129.md) · [공통 원천](docs/language-expansion-20261129.md)

- [ ] **WB-L13 신규3개 언어 사람 확인** — 모국어 문장 교정과 중간 안내·자연 플레이 화면. 영어 대체나 CP/DN 검증으로 대신하지 않는다. 완료 기준: 언어별 검수 결과와 지적 반영 단위가 기록된다.
  - [x] **WB-L13-07 중간 안내 실측과 스페인어 단추 교정(E3053).** 웹 세 언어에서 1-5·3-3·사제 훈련 2·8의 창 33개(시간 안내 15개)의 문구와 단추를 확인했다. 스페인어 훈련 7의 명령형 강세와 훈련 8의 속성 단추 둘을 교정했다. 웹·Electron에서 훈련 8의 선택 직전까지 대조했다. [실행·교정 기록](docs/webpj-european-guides-3053-20261228.md)
  - [ ] **WB-L13-01 독일어** [사용자] — UV-3.
  - [ ] **WB-L13-02 프랑스어** [사용자] — UV-3.
  - [ ] **WB-L13-03 스페인어** [사용자] — UV-3. E3053에서 훈련 단추 세 개의 표기를 교정했다. 모국어 검수와 지적 반영이 남았다.
  - **공통1508:** 단축키 없는 `View Netstorm Knowledge` 번역을 다섯 언어 자산에 추가했다. 웹/Electron 공개 자산과 각 언어 값·경계 검사는 통과했다([근거](docs/language-knowledge-menu-1508-20261221.md)).
  - 완료: WB-L13-04 독일어 `Quit` 계열 오역 교정(공통1506, [근거](docs/language-german-quit-1506-20261221.md)) · WB-L13-06 해상도 번역의 웹 사본 재생성과 한국어 웹 번역표의 해상도 21행 보충(E2939, `check-assets` exit0, [근거](docs/webpj-elecpj-resolution-xlat-copies-2939-20261223.md)).
  - [ ] **WB-L13-05 일본어 LAN 전용 27문구** [사용자] — E2807에서 AI가 작성했다(독일어·프랑스어·스페인어의 같은 문구는 WB-L13-01~03에서 함께 본다). 완료 기준: 검수 결과와 지적 반영 기록. UV-3.

## 4. 남은 차이와 검증 한계

영역별 서술 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 4절에 있다.

| 영역 | 남은 확인 |
| --- | --- |
| 지도·지형 | 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증(합성 검사는 별도). [근거](docs/webpj-terrain-residual-audit-20261128.md) |
| 시작 화면 | 의도적 차이(2026-12-20 사용자 요청): 로딩 → 시작 그림 세 장 → ‘클릭하여 시작’ → 메뉴 순서(E2812), 로딩 화면에 게임 제목 없음(E2815). ‘클릭하여 시작’과 이 로딩 화면은 webpj·elecpj 자체 화면이다. 배포본 확인은 WB-UC-02(E2936 자동)·EL-11-09(E2935)에서 끝났고 실기기 눈 확인은 UV-1이다. |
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
npm --prefix webpj run check-pwa   # 서비스 워커 판 번호와 PWA 아이콘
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
- Electron 전체는 CPP LAN 재생(`tests/cpp-runtime-crt-start.test.mjs`)을 포함한다. 한 번에 돌린 E3034는 1,210초, 아홉 재생을 네 개씩 따로 띄운 E3035는 550초였다(Node 26). 시험을 나눠 돌릴 때의 시험 수 합산 방법은 [E2814](docs/webpj-elecpj-regression-2814-20261220.md)를 따른다.
- `webpj/node_modules`가 오래되면(예: 2026-11-28 추가된 `ses`·`@stdlib/*`·`@endo/*` 누락) webpj·elecpj 빌드가 모두 실패한다. `npm --prefix webpj install`로 잠금 파일 기준 의존성을 맞춘다(E1506에서 DESKTOP-HJOW 보충).
- [이식 대응표 사용법](docs/webpj-port-map-20261106.md) · [실행 자산](docs/runtime-resources.md) · [형식 목록](docs/formats/README.md) · [공유 명칭](assets/unit-names.korean.json) · [cpppj 소스 지도](cpppj/SOURCE_MAP.md) · [외부 접속 정책](docs/webpj-external-access-20261105.md) · [elecpj README](elecpj/README.md)

<a id="elecpj"></a>

## 7. elecpj — Electron 판 (2026-12-01 신설)

webpj 소스를 공유하고 웹에서 뺀 커스텀 맵(Edit)·LAN 멀티플레이·게임 종료·해상도/전체화면·파일 저장·로그·업스케일링, 그리고 dotnetpj 18차의 향상된 에셋(EL-14), AGENTS 19차 단독 Node.js 서버(EL-15)를 더한 데스크톱 판이다. 대상은 Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)이다. 요구 사항 원문은 AGENTS.md elecpj 항목(`5920ad91b` 신설, `3d4fe4701`·`29286ba26`·`309ffd034`·`d8598ed8a`·`d606a6e16`·`6ba6b1d58`·`4d40ffaef` 보완), 설계 근거·위험·검증은 [elecpj 계획](docs/elecpj-plan-20261201.md), 폴더와 명령은 [elecpj/README.md](elecpj/README.md)에 있다.

### 7.1 AGENTS 요구 요약

- **공유·분리:** webpj 소스를 공유한다. 전용 소스·빌드 산출물은 `elecpj/`에 두고, `webpj/www`에는 elecpj 코드를 두지 않으며 webpj 배포물에 포함하지 않는다. 공유 소스 수정은 양쪽 검사를 모두 통과해야 하고 webpj 동작이 바뀌면 안 된다. Edit·멀티는 cpppj를 분석해 이식한다(디컴파일 불필요).
- **차수별 적용:** 4차 로컬 MCP는 webpj의 WebMCP 방식을 쓰고 electron-mcp-server 사용을 검토한다(`29286ba26`; WebMCP 미지원 시 사용은 사용자 지시로 확정, D-EL-3). 4차의 2차 이유(AI 작업·AI 기반 인공지능 가능성)로 덱에서 집은 다리·유닛의 배치 가능 좌표 조회 도구를 둔다(`6ba6b1d58`, [WB/EL-MCP-1](#mcp-placement) E2949 완료). 와이드 해상도는 cpppj와 같다. 5·7·9·15차는 cpppj 방식(설정·진행·커스텀 맵·로그 파일 저장, 초기화 후 종료)이고 리눅스·맥은 `$HOME/.netstorm`, Windows는 cpppj와 같은 경로라 같은 파일(options.cfg·커스텀 맵 등)을 cpppj와 같은 형식으로 읽고 쓴다. 8차는 FSR 1.0(WebGL2 등 셰이더 이식) 또는 준하는 업스케일링으로 기본 꺼짐·옵션 선택이며, 해상도 목록은 cpppj와 같다(실질 최대 1280×720·800·960·1024, 1920×1080·2560×1440·3840×2160 선택 시 실질 1280×720을 자동 업스케일). 안티앨리어싱은 후순위. 10차는 멀티·Edit 관련 버그 포함. 14차는 webpj JS 모드 API(QuickJS 없음). 19차는 cpppj `R.exe` 서버 역할을 대신하는 node.js 기반 서버를 별도 js 스크립트로 단독 실행할 수 있게 만든다(`4d40ffaef`, [EL-15](#el-15)). 그 밖의 webpj 기능(6·11·12·13차 포함)은 모두 포함.
- **화면·글꼴·아이콘:** “클릭하여 시작” 화면은 유지한다. 글꼴은 CDN 없이 배포판 `fonts`(맥 `Netstorm.app/Contents/Resources/fonts`)만 쓴다(AGENTS `309ffd034` 공통 글꼴 줄도 같은 내용: webpj는 Google Fonts CDN, elecpj는 fonts의 웹폰트, 7.5절 D-EL-4). 원본 실행 파일 아이콘을 favicon으로 탑재한다(`3d4fe4701`).
- **멀티:** AGENTS의 일반 범위는 TCP/IP 로컬 네트워크다. 3차(`6d57c7d72`)로 서버 IP·포트 입력이 포함됐고, **2026-12-26 사용자 명시 예외로 메타 서버가 다른 네트워크 참가자도 받는다**(E3028, [EL-RMT](#el-remote-players)). 로컬 서버(cpppj `R.exe`)도 elecpj 안에 구현해 모든 OS에서 별도 실행 파일 없이 열고(EL-9a·b), Electron 없이 띄우는 js 스크립트는 19차(EL-15)다. 외부 서버(중계·시그널링)는 쓰지 않는다. TCP가 어려울 때만 대체 통신(로컬 네트워크, elecpj끼리).
- **보안·외부 접속:** 자동 업데이트·충돌 보고 업로드 등 외부 접속 기능을 쓰지 않고, 렌더러·모드 실행 환경에 Node.js API를 직접 노출하지 않는다. 로컬 서버 접속 외 외부 접속 기능은 문서화한다(공통 규칙, EL-12c).
- **배포:** Windows bat, 리눅스·맥 sh. 매개변수·저장 위치 입력·빈 값 취소·압축 해제 후 실행 규칙은 cpppj/dotnetpj와 같다. 맥 스크립트는 macOS에서 실행하고 공증 없이 ad-hoc 서명. Windows 실행 파일은 `Netstorm.exe`, 아이콘은 원본과 같다. 버전 표기 11.01. 소스코드 배포판 bat/sh는 elecpj 빌드에 필요한 소스·에셋·문서만 담는다(`d606a6e16`, [EL-SRCPKG-1](#dist-scripts-20261223) E2942 완료).
- **실행 확인:** elecpj를 실제 창으로 띄우는 시험은 AGENTS “별도 창이 뜨는 작업” 확인 규칙을 적용한다.
- **공통 규칙(`3d4fe4701`):** 새 코드 주석 규칙, 작업 전 이 문서 읽기, 진행 요약(실행·플레이/동일성), 디컴파일 분석 불필요가 elecpj에도 적용된다.
- **2026-12-20 난이도 변경:** AGENTS 11차의 5단계 수치·양 끝 난이도 숨김/조건부 영구 해금·Reset All 초기화를 webpj와 공유하고, 저장 파일은 cpppj와 호환시킨다. 공유 구현·웹 검증은 E2820, [EL-DIFF-1](#difficulty-system-change) 파일/새 배포 검증은 E2821 완료다.
- **2026-12-22 18차 향상된 에셋(`d8598ed8a`):** dotnetpj 18차(에셋 자체를 업스케일링한 묶음, 원본 에셋도 함께 배포, Options 「향상된 에셋 사용」)가 elecpj에도 포함되고 webpj에는 포함되지 않는다. 17차 업스케일링 도구는 dotnetpj 전용이므로 elecpj는 DN이 만든 공용 묶음과 공용 `options.cfg` 키를 쓴다. [EL-14](#el-14) · [계획](docs/enhanced-assets-plan-20261222.md)
- **2026-12-23 AGENTS 변경(`6ba6b1d58`·`d606a6e16`·`be500b44d`·`5d55114df`·`4d40ffaef`):** 4차 MCP 2차 이유의 배치 가능 좌표 조회 도구(WB/EL-MCP-1, E2949 완료), elecpj 소스코드 배포판 bat/sh(EL-SRCPKG-1, E2942 완료), 도움말·게임 내 팁의 NetstormHQ 내용 삭제와 기술지원 도움말의 `https://github.com/HJOW/NetstormReborn` 안내(공통, [0.20](#netstormhq-removal) WB-HQ-1·EL-HQ-1), 19차 cpppj `R.exe` 서버 역할을 대신하는 node.js 기반 서버를 별도 js 스크립트로 단독 실행(elecpj 전용, [EL-15](#el-15)).

### 7.2 구조와 공유 원칙(EL-0, E1506)

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 239행:** mp98·edit42·host41·legacy1·root57. 상태는 port140·adapt42·partial38·todo0·skip18·제외1이고 partial은 mp36·edit2다(2026-12-26). 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다. 행 base가 최신인지는 보지 않으므로 새 cpppj 변경은 3.6절처럼 따로 판정한다. [E2693](docs/elecpj-meta-port-map-2693-20261217.md)
- **공유 편집 모듈(E3089):** 커스텀 맵 편집의 본체는 `webpj/www/editor`에 있다. elecpj에는 LAN·일반 요새·메타(`src/editor/netstorm-editor-state.js`, `src/platform/editor-runtime.js`), 맵 목록 창, 메인 프로세스 파일 장치가 남는다. 웹의 연결은 `webpj/www/platform/web-editor.js`와 `memory-map-files.js`다(E3090). 편집 동작의 시험은 아직 `elecpj/tests`에 있으므로 이 폴더를 고치면 두 판본의 검사를 모두 돌린다.
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 새 IPC·권한·외부 접속이 바뀌면 그 부분만 다시 본다(EL-RMT가 여기에 해당한다). 상위 체크는 **12/18**이다. EL-0~EL-4·EL-7·EL-10·EL-12~EL-15·EL-SUB를 마쳤고 EL-5·6·8·9·11·LNX가 남았다. EL-RMT(0.21절)는 상위 수에 세지 않는다.

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 기본 완료 E1519~1522, a1a 진단 기준선 E1718; 종료 지연 원인 EL-5-01·다중 모니터 EL-5-02 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 일부(FSR 1.0·고해상도12개·안티앨리어싱·AMD C++ 대조·성능 완료; 다른 GPU 픽셀·성능·다중 모니터 EL-6-03·05·07 장치 확인 남음) |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | **완료(E2021~E2028, WebMCP 미지원 → electron-mcp-server)** |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(구현·cpppj 교차·원본 대조·대응표·한국어 문구 완료; 유닛·다리 배치 사용자 확인 EL-8-03·04만 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(서버·전송·대기실·전투·저장·재접속·메타·교차 접속 완료). 남은 것: 다른 네트워크의 실제 접속 확인 [EL-RMT-07](#el-remote-players), 다른 PC EL-9-33, 사용자 EL-9-41·84. EL-9-89는 보류 |
| EL-10 | 10차 멀티·Edit 관련 버그 | **완료(E2152~E2931, 13건 판정; 배포본·자연 교전·다른 PC 확인은 해당 EL-9/UV 항목)** |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525, Linux x64 c1 E2185·새 ZIP/이름공간/아이콘 EL-11-03~05 E2351·공백 경로 EL-11-08과 최신 ZIP 재확인 EL-11-10 E2938, 새 Windows x64 배포본 EL-11-09 E2935 완료; Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02) 실제 실행 남음, 맥(EL-11-06·07)은 E3096 완료 — c3a·d1 코드는 E2270 사용자 지정 선착수) |
| EL-12 | 보안·CSP·외부 접속 문서 | **완료**(최종 재감사 E2791; 이후 새 IPC·권한·외부 접속이 바뀌면 그 부분만 재확인) |
| EL-13 | 문서·사용법 | **완료(E1722·E2182~E2183, README·실행 파일/도구 사용법·기술 도움말)** |
| EL-14 | 18차 향상된 에셋(DN 공용 묶음 소비, webpj 제외) | 개발 완료(E2960·E3015·E3016), Linux 실행 확인(EL-14-05)도 2026-12-27 완료 |
| EL-15 | 19차 단독 Node.js 서버(cpppj `R.exe` 대용, webpj 제외) | 개발·배포 완료(E2987·E3001·E3014), Linux 실행 확인(EL-15-09)도 2026-12-27 완료 |
| [EL-SUB](#el-sub) | 인트로 번역 자막 | **완료** · E3045~E3047. [검증](docs/elecpj-intro-subtitles-20261228.md) |
| [EL-KYIS](#keep-your-island) | 21차 새 캠페인(webpj와 공유) | 완료(E3055~E3058), 체감·완주는 사용자 |
| [EL-NSMAP](#nsmap) | 22차 커스텀 맵 새 포맷(webpj 제외) | 완료(E3084·E3085). ARM64·macOS 실행만 장치가 있을 때 |
| [EL-MAPLIST](#editor-map-list) | 커스텀 맵 목록 창 개편(webpj 제외) | 완료(E3086). 전체 회귀·배포본 완료([배포 기록](docs/release-20270101.md)) |

### 7.4 단계별 체크

<a id="el-sub"></a>

- [x] **EL-SUB 인트로 번역 자막(2026-12-28 사용자 요청, elecpj 전용).**
  - [x] **EL-SUB-01 [구현] 공통 자막 제작.** `cpppj/assets/MOVIE/englishintro2x.smk`에서 사람의 음성을 받아쓰고 대사별 시작·종료 프레임을 기록한다. 한국어·일본어·프랑스어·스페인어 번역을 [공통 JSON](assets/intro-subtitles.json)에 담고 소스 배포 목록에 추가했다. 실행판은 EL-SUB-02의 번들로 포함한다. [E3045](docs/elecpj-intro-subtitles-20261228.md)
  - [x] **EL-SUB-02 [구현] 언어 선택과 표시.** [D14](LEFT_JOBS.md#d14-intro-language)에 따라 네 언어에서 영어 영상을 대신 재생할 때만 선택한 언어의 자막을 표시한다. 영어·독일어와 사용자가 넣은 해당 언어 영상은 자막 없이 재생한다. [intro-movie.js](elecpj/src/platform/intro-movie.js)의 실제 표시 프레임에 맞춰 640×320 영상 바로 아래 검은 여백에 최대 두 줄을 가운데 정렬한다. [E3046](docs/elecpj-intro-subtitles-20261228.md)
  - [x] **EL-SUB-03 [검증] 화면과 음성 동기화.** [EV-18](#verification-bundles) 6개 언어 × 640×480·1280×720 통과. 실제 음성 시계와 화면 70표본의 차이는 최대 26.54ms. 24회 정상 종료(141~2,332ms), EL-5-01 미재현. [E3047](docs/elecpj-intro-subtitles-20261228.md)

완료 세부의 연결 위치·검사 수치·이전 ID는 [E3034 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034) 7.4절에 보존했다. 진행판 7.3절과 아래 미완료 항목만 현행 작업 목록으로 쓴다.


끝난 세부 체크의 연결·검증 전문은 날짜별 보관본 7.4절(최근 [E2756](LEFT_JOBS.webpj.old.md#archive-webpj-20261217-through-wb04-e2756)·[E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425), 전체 목록은 0.1절 [완료 이력 요약](#e951-e1081))에 있고, 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문이 있다. **2026-12-15 E2320 뒤 정리부터 체크 목록은 최대 2단계**(상위 `EL-n` → 작업 항목 `EL-n-NN`)이고 그 아래는 설명 bullet 1단계만 둔다. 상위마다 ‘완료(…)’ 요약 줄과 남은 작업 항목을 두며(끝난 세부를 부모의 ‘완료:’ 줄로 모으는 2026-12-08 사용자 결정의 연장), 항목 끝 표지와 묶음 ID(EV·UV)는 [0.13](#verification-bundles), 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)를 따른다. 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-ORIG-1<a id="el-orig-1"></a> 원본 폴더 없는 새 체크아웃의 편집 맵 원천(E3036).** 2026-12-26 사용자 결정으로 원본 지도·본문·서버 목록 1,017개를 `assets/original-maps/d`에 담았다. `legacySourceRoot`와 소스 배포판 스크립트가 이 자리를 먼저 읽는다. 원본 폴더 없는 복사본에서 빌드, 소스 ZIP, 배포 ZIP(지도 1,016개 바이트 일치)을 만들었고, 그 배포본과 개발 실행의 Edit 창 검사가 종료 0이다. [근거](docs/originals-free-build-20261227.md)
- [x] **EL-ORIG-2 원본 폴더 없이 도는 시험(2026-12-27, D15 ②).** 원본 없는 새 체크아웃에서 webpj 7,577건과 elecpj 4,137건이 실패 0이다. elecpj 시험은 `elecpj/tests/original-input.mjs`의 `originalInputUrl`이나 `assets/original-maps`·`assets/game-data`를 읽고, webpj 시험은 `assets/game-data`를 읽는다. 원본 `Netstorm.exe`와 CD판이 필요한 두 건만 파일이 없을 때 건너뛴다. 새 시험도 `originals/`를 직접 읽지 않는다. 새 체크아웃에서 줄바꿈이 바뀌어 해시 대조가 깨지던 관측 자료 36개는 `.gitattributes`에서 LF로 고정했다. 해시로 대조하는 텍스트 자료를 더할 때는 같은 고정이 필요하다. [근거](docs/originals-free-build-20261227.md)
- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후57, E2237 이후 현재56)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5<a id="el-5"></a> 해상도·전체화면·종료.** 완료 기준: 종료·해상도 목록·전체화면 확인과 전체화면 재실행 오류 없음.
  - [ ] **EL-5-01 창 반납 뒤 간헐 종료 지연 원인** (EL-5a1b) [검증] E3041에서 Windows·Linux의 종료 여덟 가지와 두 OS에 나눈 LAN 전투의 종료(160·257ms)도 지연이 없었다. E2981에서 개발 종료 47회·배포본 3회 모두 0.4초 안이라 미재현이다. [E2981](docs/elecpj-exit-delay-audit-2981-20261223.md) — E1715 첫 개발/E1717 첫 배포의30초 초과와 E1762 배포 peer 약20초 지연의 원인은 미확정이다(E1718~E1721 실제 창·E1992 새 배포 두 차례 약148~182ms 종료0으로 재현 없음). 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 기한 연장·강제 종료·미재현만으로 완료하지 않고 다른 채팅 프로세스를 종료하지 않는다. 완료 기준: 새 지연의 원인 구분 기록(LAN 실물 검증 마감 전 재감사). EV-5. [E1762](docs/elecpj-multiplayer-menu-1762-20261205.md) · [E1992](docs/elecpj-packaged-lan-start-1992-20261212.md) 2026-12-26 E3028·E3029의 실제 창 실행도 모두 종료0이고 잰 한 번은 185ms였다. 배포본을 24회 껐을 때도 94~294ms로 지연이 없었다([E3032](docs/elecpj-exit-delay-packaged-3032-20261226.md)). dotnetpj 배포본과의 LAN 전투 뒤 종료 7회도 182~429ms였다([E3033](docs/elecpj-dn-packaged-lan-3033-20261226.md)). 원인을 찾은 것은 아니어서 열어 둔다. [E3054](docs/elecpj-exit-timing-3054-20261228.md)에서 과거 E1718의 지연 구간에 Windows 메모리 관측 사건 한 건을 찾았다. 원인 확정 근거는 부족하다. 다음에 지연되면 `measure-packaged-exit.mjs`의 5초 기록에서 페이지·CDP·OS exit·도구 반환과 자기 프로세스의 창·핸들 수·스레드 수·전용 메모리를 대조한다. 2026-12-29 새 배포본을 40회 껐을 때도 98~210ms로 지연이 없었다([E3059](docs/webpj-original-help-compare-3059-20261229.md)). CPU·디스크 부하를 걸면 24회가 897~2,512ms로 약 12배 느려졌지만 20~30초는 재현되지 않았다. 다음 지연 때는 CPU·디스크 사용률도 함께 남긴다.
  - [ ] **EL-5-02 다중 모니터·재실행** (EL-5c3) [장치] — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록(현재 DISPLAY1 하나). UV-4.
- [ ] **EL-6<a id="el-6"></a> 업스케일링(8차)·안티앨리어싱(후순위).** 완료 기준: FSR 1.0 또는 준하는 방식(WebGL2 표시 경로·EASU/RCAS 이식, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경 선택 차단)의 옵션·자동 전환·미지원 처리 검사와 화면 확인, 안티앨리어싱 옵션(기본 꺼짐)과 화면 확인.
  - [ ] **EL-6-03 다른 물리 GPU 픽셀 대조** (EL-6a1b8b3) [장치] — 완료 기준: 다른 GPU 장치의 같은 대조 기록. UV-5.
  - [ ] **EL-6-05 다른 GPU/기기 성능** (EL-6a1b9b) [장치] — 완료 기준: 다른 장치의 같은 측정 기록. UV-5.
  - [ ] **EL-6-07 다른 DPI·다중 모니터 선택/복구** (EL-6a3d2) [장치] — 완료 기준: 실제 다른 배율·두 번째 모니터에서 선택/복구 확인 기록. UV-4.
- [x] **EL-7 4차 MCP(E2021~E2028).** WebMCP는 Electron 45.5.0 실제 앱에서 출처 격리 부족으로 미지원 판정(EL-7a, E2021)해 D-EL-3대로 [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 고정 로컬 설치·Netstorm 전용 포트/페이지 제한으로 연결했고(EL-7b, 대상 조회 경계 E2022·연결 E2025), 명시 MCP 모드의 게임 도구5·마우스/키 입력·Canvas PNG·소리 포함 WebM 녹화와 게임 반납·재초기화를 실제 창에서 확인했다(EL-7c, E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법·검증](docs/elecpj-mcp-local-2025-20261212.md) · [녹화](docs/elecpj-mcp-recording-2028-20261212.md)
  - 미해결 관측(E2636): Electron 정기 전체 첫 실행에서 `netstorm-mcp-server.test.mjs`의 첫 `list_pages`가 빈 목록이었다(단독 1/1 통과). E2641이 실패 메시지에 요청 경로·시각·응답 완료 여부를 더했고 그 뒤 E2814까지의 Electron 전체에서 이 시험의 재발이 없다(E2773·E2805 첫 실행 실패는 다른 시험). 재발하면 그 진단으로 원인을 판정해 새 항목(EL-7-01)으로 등록한다(EL-7 완료 상태는 유지). [E2636](docs/elecpj-electron-regression-failure-2636-20261217.md) · [E2641](docs/elecpj-mcp-regression-diagnostic-2641-20261217.md)
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀, 새 맵 생성과 섬·다리 배치 조작.
  - [ ] **EL-8-03 편집 중 유닛·다리 배치** (EL-8b3b2c) [사용자] — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’)의 편집 Session 입력과 Save as 재열기. 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 완료 기준: 사용자 확인 기록. UV-2.
  - [ ] **EL-8-04 새 맵 다리 배치·저장/재열기** (EL-8b4e) [사용자] — 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 기존 맵의 다리 이동/삭제 검사는 E1597~E1601·E1609이고, 중단된 E2079 탐색은 완료가 아니다. 완료 기준: 사용자 확인 기록. UV-2.
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - [x] **EL-9-13 메타 UDP 상속 복구 수명·반납.** 메타에서 시작한 전투의 참가자를 강제 종료하고 다시 켜 같은 전투로 복구했다. 검색 UDP는 남지 않고 게임 포트도 반납됐다. [E3044](docs/elecpj-external-dictionary-3044-20261228.md)
  - <a id="el-9d"></a>**C. 메타 장면(옛 EL-9d·EL-9e1c1b, 구현 뒤 EV-4).** 완료 기준: 실제 로컬 TCP 메타 장면의 전환·표시·입력. 배정13행(E2197)은 구현 완료가 아니며 착수 때 실제 호출 관계를 다시 확인한다.
  - [ ] **EL-9-89 메타 채팅 줄 돌 단추 아래 1줄(18픽셀)** [보류 — 2026-12-26 사용자 결정, 지시 전에는 착수하지 않음] — 링 착석 뒤 어떤 Gump도 덮지 않는 y767·(175,766)의 18픽셀에서 cpppj는 앞 화면 색이 비치고 elecpj는 검정이다. cpppj 값은 도킹 전 프레임의 잔상으로 보이며, 맞추려면 elecpj가 지도 밖 백버퍼를 지우지 않아야 한다. 단추·바탕의 크기와 외곽선은 같다. [E2984](docs/elecpj-meta-ring-cpp-2984-20261223.md) · [E2993](docs/elecpj-cpp-end-1549-1552-2993-20261224.md)
  - [x] **EL-9-65 메타 시작 인계.** Windows와 WSL을 두 컴퓨터로 써서 방장의 시작 단추, 두 앱의 전투 진입과 메타 World 반납을 확인하고 결함 세 가지를 고쳤다. [E3043](docs/elecpj-meta-two-pc-3043-20261228.md)
  - [x] **EL-9-82 전투 뒤 메타 복귀.** 닫은 전투의 기록 장치를 계속 부르던 결함을 고쳤고, 두 앱이 퇴각 뒤 같은 서버의 메타에 다시 들어갔다. [E3043](docs/elecpj-meta-two-pc-3043-20261228.md)
  - <a id="el-9e4"></a>**E. 실제 두 창 잔여·검색(옛 EL-9e4·EL-9c3a, EV-5).** 완료 기준: 개발/배포 두 실행본의 관측·판정 기록(별도 창 실행 확인 규칙, 공격/포획·희생·승리 검사는 사용자 제한을 따른다).
  - [ ] **EL-9-33 실제 다른 PC 이름** (EL-9e4c6b2) [장치] — 완료 기준: 같은 LAN의 다른 PC 이름으로 Player 메뉴 입력이 동작한 두 창 관측. UV-5.
  - [ ] **EL-9-84 LAN 전투 종료(승패) 안내의 한국어 표시** [사용자] — EL-9-70에서 분리. 사제 포획·희생이 있어야 나오므로 자동 시험에서 건너뛴다(사용자 제한). 완료 기준: 두 실행본 LAN 전투의 승패 안내 한국어 화면 확인 기록과 누락 보완. UV-2.
  - <a id="el-9g"></a>**F. 판정·교차 접속·사용자 확인(옛 EL-9f·EL-9g, EV-8·EV-6·UV-2).** 교차 접속은 추가 확인이다(D-EL-6 서버 UDP 첫 bind 공유, CP1446~1447 반영 완료).
  - [x] **EL-9-88 메타 링 전투 Start 교차.** 두 컴퓨터에서 elecpj끼리, elecpj와 dotnetpj(양방향), elecpj 방장과 cpppj 참가자가 같은 링에서 전투를 시작했다. [E3043](docs/elecpj-meta-two-pc-3043-20261228.md)
  - [x] <a id="el-9-91"></a>**EL-9-91 전투 결과 창 뒤의 배경.** cpppj처럼 제목·승리·패배 그림을 깐다. 제목은 실제 창에서 확인했고 승리·패배 그림은 실제 승패가 필요해 사용자 확인으로 남는다. [E3044](docs/elecpj-external-dictionary-3044-20261228.md)
  - [x] **EL-9-92 맞춤법 사전의 외부 내려받기.** 첫 실행 때 Chromium이 구글 서버에서 사전을 받던 것을 없앴다. 개발 실행과 새 Windows ZIP에서 원격 접속 0. [E3044](docs/elecpj-external-dictionary-3044-20261228.md)
  - [ ] **EL-9-41 두 elecpj 실행본 LAN 전투 확인** (EL-9g1b) [사용자] — 완료 기준: 사용자 확인 결과와 지적 반영 단위 기록. UV-2. [절차](docs/elecpj-lan-user-check-20261222.md)
- [x] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 13건 모두 판정·기록해 닫았다(2026-12-22 정리에서 상위 완료 표시).
- [ ] <a id="cpp-ai20-1571"></a>**20차 개선 AI(cpppj 1571·1572, 이식 완료 E3011·E3012·E3025).** 어려움 이상의 적 AI와 시험용 아군 AI만 개선 전략을 쓰고 편집·LAN은 기존 전략이다. 공유 웹 소스라 elecpj 전용 코드는 없다(WB-AI20-01·05·EL-AI20-01). cpppj 헤더의 가중치를 읽어 대조하는 시험이 있어 값이 바뀌면 먼저 실패한다. `installAllyAi`를 쓰는 도구의 아군 전개는 E3011 전과 다르며, 옛 오라클과 견주는 두 도구만 `allyPolicy: 'legacy'`로 고정했다. [cpppj 1571](docs/exe/cpp-ai-improved-1571-20261224.md) · [E3011·E3012](docs/webpj-elecpj-ai-improved-20261224.md)
  - [x] **사제 안전 개선(2026-12-29 등록)** E3064 → [WB-AISAFE-1·EL-AISAFE-1](#ai-priest-safety).
  - [ ] **WB-AI20-02 실제 브라우저에서 상대하기** [사용자] — 어려움과 아주 어려움에서 Chromium 1-1·스커미시의 양쪽 전략과 적 행동 주기를 확인했다([E3050 실제 전투](docs/webpj-elecpj-ai-test-battle-3050-20261228.md)). 완료 기준: 어려움/아주 어려움으로 직접 겨룬 결과.
  - [ ] **EL-AI20-02 Electron에서 상대하기** [사용자] — 아군 AI로 어려움·아주 어려움의 싱글 1-1과 스커미시를 진행했다. 편집 전투 확인은 EL-AI20-03에서 마쳤다. 남은 기준은 사용자가 두 모드에서 어려움 이상 적과 직접 겨룬 결과다.
  - [x] **EL-AI20-03 편집기 Test Battle의 기존 전략 유지.** 실제 TEST01에서 아주 어려움일 때 두 AI가 개선 전략을 쓰던 문제를 고쳤다. 모드 1·편집 플래그 0에서도 두 AI의 기존 전략을 확인했다. [E3050 실제 전투](docs/webpj-elecpj-ai-test-battle-3050-20261228.md)
  - [ ] **WB-AI20-03 방어·초반 경제 개선** [보류] — cpppj [CP-AIDEF-1](LEFT_JOBS.md)(2026-12-24 사용자 답 "나중에 결정")을 따른다. 자율로 할 일이 없다. cpppj 전략이 바뀌면 `ai-improved-strategy.js`와 `raw-campaign-session-ai-improved.js`에 같은 변경을 옮긴다.
  - **WB-AI20-04 완료(E3029).** 개선 AI·대전 희생의 cpppj 새 파일 6개를 세 단위로 대응표에 등록하고 임시 `WEB_ONLY` 표시를 제거했다. [WB-PMAP-01](#cpp-1577-1580)
- <a id="cpp-stage3-1568"></a>**cpppj 3차 마감(1560~1568) 전달 — 구현 반영 완료.** 원격 참가자 수락(EL-RMT-02·03)도 E3028에서 끝났다. 실제 두 PC 시작·실물 네트워크와 아래 미관측 화면은 UV-2·UV-5로 남긴다.
  - 확인하지 못한 화면(E3017~E3019): 계급 상승 안내, 제단 업그레이드·스톰 파워 보상 선택, 길드 가입 신청·승인·탈퇴·해산. 두 대 PC나 사용자 LAN 확인(UV-2·UV-5) 때 함께 본다.
- **cpppj 1577~1579 후속(elecpj에도 적용):** 공유 소스 AI 자금 WB-CP1577-01~04·지원 문구 WB-CP1579-01과 메타 안내 창 EL-CP1579-01을 모두 마쳤다(E3027·E3029). 체크는 [3.6](#cpp-1577-1580)에 있다.
- [ ] **EL-11<a id="el-11"></a> 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - <a id="wsl-linux"></a>**WSL 검증 환경(2026-12-27 갱신, HJOW-Athlon).** `Ubuntu-26.04`(WSL2·WSLg)를 쓴다. Node v24.24.0·.NET 10·필요한 라이브러리는 관리자 권한 없이 `~/netstorm-linux`에만 풀었고 `. ~/netstorm-linux/env.sh`로 켠다. 창 실행은 예외 호스트라 자율이되 `NETSTORM_USER_DATA`는 격리한다. `env.sh`를 켜지 않으면 Windows `npm`이 잡힌다. `/mnt/h`에서 `npm ci`하면 Windows `node_modules`를 덮으므로 커밋 상태를 ext4(`~/`)에 복제해 `npm ci` 뒤 `./elecpj/package-linux-x64.sh`로 패키징·압축 해제한다(`/mnt/*`는 Linux 권한을 유지하지 않음). 이름공간 제한은 기본 없음(`user.max_user_namespaces=55597`)이라 `wsl -u root`의 시험용 이름공간 안에서만 재현한다(하네스 `extracted/e2938-wsl/harness/`, Git 제외). [기록](docs/elecpj-wsl-linux-2938-20261222.md)
  - [ ] **EL-11-01 Windows ARM64 실제 실행** (EL-11b3) [장치] — 완료 기준: ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인. UV-5.
  - [ ] **EL-11-02 리눅스 ARM64 실제 실행** (EL-11c2) [장치] — E2185에서 ZIP 생성·AArch64 ELF·무결성을 확인했다. 완료 기준: ARM64 장치의 압축 해제 실행 기록과 elecpj README의 Linux ARM64 사용법 보탬. UV-5.
  - [x] **EL-11-06 맥 패키징/서명** (EL-11d1) — [E3096](docs/elecpj-macos-3096-20270102.md) 완료. E2270 스크립트(11.01 표시 버전, 맥 번들의 버전·아이콘·arm64 검증, 대역 검사5/5·합성 번들1/1)를 macOS에서 실행한다. 완료 기준: 매개변수·저장 위치 입력·빈 값 취소·ZIP 생성, ad-hoc 서명과 외장 글꼴/아이콘 경로 확인. UV-5.
  - [x] **EL-11-07 맥 압축 해제 실행** (EL-11d2) — [E3096](docs/elecpj-macos-3096-20270102.md) 완료. 완료 기준: Apple Silicon에서 메뉴·미션·저장·정상 종료, 앱 아이콘 실제 표시 확인. UV-5.
- [ ] **EL-MAC<a id="el-mac"></a> 맥(Apple Silicon).** 메뉴·미션·편집·내장 서버·전체화면·종료를 확인했다. [E3096](docs/elecpj-macos-3096-20270102.md) 시험은 `TMPDIR=/private/tmp`로 실행하고, Node 24면 파일마다 직접 실행해 수를 센다. 완료 기준: 아래 항목이 모두 끝난다.
  - [x] **EL-MAC-01 커스텀 맵 편집.** 대소문자만 다른 경로를 거부해 맵을 열고 저장하지 못하던 결함을 고쳤다.
  - [x] **EL-MAC-02 시험의 Windows 전제.** LAN 재생 자료의 줄바꿈, 임시 폴더, 호스트 이름, 안티앨리어싱 비교 장치를 고쳤다.
  - [x] **EL-MAC-03 앱 아이콘.** 깨져 보이던 `icon.icns`를 다시 만들었다.
  - [ ] **EL-MAC-04 맥의 LAN과 소리.** [사용자] 다른 컴퓨터와의 전투, 들리는 소리, 한글 입력기. macOS가 1,472바이트를 넘는 UDP 브로드캐스트를 거부하므로 방 찾기와 대기실을 먼저 본다. 완료 기준: 사용자가 세 가지를 확인한다.
  - [ ] **EL-MAC-05 E3097 맥 배포본의 실행 확인.** ZIP은 만들었고 서명·구조·자료는 확인했다([기록](docs/release-20270103.md#elecpj-mac)). 이 맥은 예외 호스트가 아니므로 사용자 허락을 받고 창을 띄운다. 완료 기준: 압축 해제본에서 메뉴·1-1 진입·저장·정상 종료가 통과한다(`tools/smoke-package.mjs`).
- [ ] **EL-LNX<a id="el-lnx"></a> Linux x64(2026-12-27 사용자 지시로 작업 대상, WSL).** 배포 ZIP에서 메뉴·미션·편집·LAN 전투와 재접속·모드·전체화면·종료가 동작하고, 자동 시험은 시험용 브라우저가 없는 3건만 실패한다. [E3041](docs/elecpj-linux-3041-20261228.md) · [앞선 확인](docs/linux-wsl-check-20261227.md) 완료 기준: 아래 항목이 모두 끝난다.
  - [x] **EL-LNX-01 화면 단추의 글꼴.** 글꼴 목록 끝에 갈무리11을 더해 여섯 언어의 단추 글자가 보인다. Windows 모양은 그대로다. [E3041](docs/elecpj-linux-3041-20261228.md)
  - [x] **EL-LNX-02 GPU가 없을 때의 안내.** FSR 행이 꺼진 채 흐리게 보이고 1920×1080 이상은 목록에 나오지 않는다. [E3041](docs/elecpj-linux-3041-20261228.md)
  - [ ] **EL-LNX-03 소리와 실제 창 조작.** [사용자] 전체화면·해상도 변경·종료와 오디오 장치 열기는 확인했다([E3041](docs/elecpj-linux-3041-20261228.md)). 들리는 소리와 실제 Linux 데스크톱의 한글 입력기가 남았다. 완료 기준: 사용자가 두 가지를 확인한다.
  - [x] **EL-LNX-04 편집·LAN·모드.** 배포본에서 편집기 저장과 다시 열기, Linux가 연 방에 Windows가 들어간 전투, 모드 예제 세 개를 확인했다. [E3041](docs/elecpj-linux-3041-20261228.md)
  - [x] **EL-LNX-05 LAN 재접속 저장의 경로.** `/`로 시작하는 경로를 완성된 이름으로 보게 고쳤고, 방장이 강제 종료된 전투에 다시 들어갔다. 같은 종류의 서버 파일 경로(`rootservers.dat` 등)도 고쳤다. [E3041](docs/elecpj-linux-3041-20261228.md)
  - [x] **EL-LNX-06 자동 시험의 나머지 실패.** 시험의 Windows 전제를 고쳤다. 남은 3건은 Playwright 시험용 브라우저가 WSL에 없는 것이고, `cpp-runtime-crt-start`는 멈추는 것이 아니라 오래 걸리는 시험이다. [E3041](docs/elecpj-linux-3041-20261228.md)
  - [x] **EL-LNX-07 서버 자신의 주소.** Linux·Mac에서 연 서버가 `127.0.0.1`을 자기 주소로 골라 다른 컴퓨터의 참가자를 거절하던 것을 고쳤다. [E3042](docs/elecpj-server-address-3042-20261228.md)
- [x] **EL-12 보안·외부 접속(E2175~E2179, 최종 재감사 E2791).** CSP(실제 모드 iframe·Worker·캠페인 중 위반0, 인라인/eval 허용 제약 기록)·탐색/새 창·네 권한·외부 접속 문서와 <a id="el-12d"></a>최종 재감사(EL-12-01). 남은 기능이 새 IPC·권한·외부 접속을 바꾸면 그 부분만 재확인한다. [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [권한](docs/elecpj-permission-origin-2175-20261212.md) · [외부 접속](docs/elecpj-external-access-2179-20261212.md) · [재감사](docs/elecpj-security-reaudit-2791-20261218.md)
- [x] **EL-13 문서·기술 도움말(E1722·E2182~E2183).** EL-13a 실행 파일·도구 사용법(E2182; Windows x64 배포의 실행 파일은 `Netstorm.exe` 하나이고 로컬 서버는 게임에 내장, 개발·패키징·검사 도구) · EL-13b elecpj README 현행화(E1722; 현재 단계 줄은 README 최신화 때 갱신) · EL-13c TechnicalHelp2의 앱 내부 기술 도움말 대체(E2183; 영어·한국어 메인/미션 메뉴, 대응표 두 행 adapt, 웹 기존 메뉴 불변). 맥 ZIP 사용법은 E2270에서 README에 넣었고(macOS 실행 확인은 EL-11-06·07), Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다. [사용법](docs/elecpj-executables-and-tools-2182-20261212.md) · [기술 도움말](docs/elecpj-technical-help-2183-20261212.md) · [README](elecpj/README.md)
- [x] **EL-14<a id="el-14"></a> 18차 향상된 에셋(2026-12-22 AGENTS `d8598ed8a` 등록).** dotnetpj 18차를 elecpj에 적용한다. 업스케일링 도구(17차)는 DN 전용이므로 DN이 만든 공용 묶음(`assets/enhanced/` 아래, manifest SHA 고정)과 공용 `options.cfg` 키를 그대로 쓰고, 원본 에셋도 함께 배포한다. webpj에는 넣지 않는다(AGENTS). 설계·위험 전문은 [계획](docs/enhanced-assets-plan-20261222.md), DN 진행은 [DN 3.6](LEFT_JOBS.dotnetpj.md#dotnet-asset-upscaling). 완료 기준: Options 「향상된 에셋 사용」의 켜기/끄기·저장·복구, 꺼짐의 기존 화면 불변, 켜짐의 대표 장면 대조, 모든 OS 패키지 동봉, webpj 배포물·번들 불변.
  - [x] **EL-14-05 Linux x64 배포본의 두 상태 실행(2026-12-27, WSL).** 압축 해제본에서 `smoke-enhanced-assets.mjs`가 통과했다(1920×1080, 꺼짐·켜짐·재시작 복원). WSL에는 쓸 수 있는 GPU가 없어 CPU로 그리는 WebGL2(`--enable-unsafe-swiftshader`)를 켜고 확인했다. 켜지 않으면 확대 없이 1280×720으로 표시되어 두 상태의 화면이 같다. 실제 GPU의 Linux는 보지 않았다. [기록](docs/linux-wsl-check-20261227.md)
- [x] **EL-15<a id="el-15"></a> AGENTS 19차 — 단독 실행 Node.js 서버(cpppj `R.exe` 대용, 2026-12-23 AGENTS `4d40ffaef`).** `elecpj/server/netstorm-server.cjs`가 내장 서버와 같은 본체(`elecpj/src/root/`)를 Electron 없이 띄운다. webpj 배포물에는 들어가지 않는다. 완료 기준: 세 판본 Client 접속, 정상 종료·포트 반납, 배포판·소스 배포판 포함과 각 OS 실행.
  - [x] **EL-15-09 Linux 배포본의 단독 서버 실제 실행(2026-12-27, WSL).** 압축 해제본의 `./run-server.sh`가 포트 6800·검색 포트 8998로 시작하고 `stop`에 종료 0, 두 포트가 모두 반납됐다. [기록](docs/linux-wsl-check-20261227.md)
<a id="el-single-play-check"></a>
- [x] **EL-SPV-1 Electron 실제 창 싱글플레이 승리·진행 저장 확인(2026-12-11 사용자 결정 등록, 상위 수에 세지 않음).** 개발 실행(EL-SPV-1a E2132)과 새 Windows x64 ZIP 압축 해제본(EL-SPV-1b E2134)에서 각각 새 격리 데이터의 1-1 아군 AI 자연 승리·`Saves/options.cfg` 완료값·별도 프로세스 재시작·실제 1-2 브리핑을 확인했다. 기본 자금·기술·난이도·규칙을 유지했다(E2131 아군 AI 시작 보존 확인). [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) · [ZIP](docs/elecpj-packaged-ally-victory-2134-20261212.md)
- **사용자 추가 요구 EL-LPRC-1~3(2026-12-06 등록, 상위 수에 세지 않음, EL-LPRC-1·2 완료 E1922~E1924·E2771, EL-LPRC-3 회전 버튼 실제 창 E2944).** 체크와 완료 기준은 [0.10](#long-press-right-click)에 있다. 웹 공유 입력 변환(WB-LPRC-2)·회전 버튼(WB-LPRC-4) 위에서 `options.cfg` 교차 호환과 편집기·메타맵·실제 창 경로를 확인한다.


<a id="el-edit-first-load"></a><a id="el-8b3b2"></a><a id="el-9e3c1-progress"></a><a id="el-mp-unassigned"></a><a id="el-9e3c1i"></a><a id="el-9-nsinfo"></a><a id="el-9-reconnect"></a><a id="el-9e1c"></a><a id="el-9c3c"></a><a id="el-9-90"></a><a id="el-9-devhelp"></a><a id="el-9c3a"></a><a id="el-9f"></a><a id="el-10b"></a>

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **2026-12-12 공통 사용자 결정: 생산 덱 유닛24개 초과 최소2열.** 네 판본 공통이며 원본과의 의도적 차이다. 웹·Electron은 [WB-DECKCOL-1·EL-DECKCOL-1](#wb-el-deck-columns)로 E2053~E2062에 완료했다. [공통 규칙](docs/production-deck-columns-20261212.md)
- **완료·확정된 지난 결정(경과는 [E2816 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261220-through-wb04-e2816)·[E1828 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828) 7.5절):** 2026-12-11 결정 3건([EL-SPV-1](#el-single-play-check) 등록·완료, EL-8b3a2b2c 두 창 검사와 함께 닫음, 길게 누르기 착수 순서) · EL-10b7 완료 기준(로컬 서버로 재현, “해당 없음” 판정도 완료, E2173) · D-EL-2 인트로 영상 제외는 2026-12-26 사용자 지시로 해제하고 [E3035](docs/elecpj-intro-movie-3035-20261226.md)에서 구현(웹 E1202 제외는 유지) · D-EL-3 WebMCP 미지원 시 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)(E1515 지시, EL-7 E2021~E2028, [근거](docs/elecpj-webmcp-fallback-20261201.md)) · D-EL-5 첫 Edit 로딩창 우선(E1604~E1606, 두 열 목록은 원본 배치, [근거](#el-edit-first-load)) · AGENTS 남은 줄 해소(공통 규칙 대상에 elecpj 포함 `3d4fe4701`, ‘Netstorm.exe 외 실행 파일 사용법’은 cpppj·dotnetpj만 — elecpj는 로컬 서버 내장, 19차 단독 서버 스크립트의 사용법은 EL-15-05).
- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Electron E1721 정책을 유지했고 사용자 결정에 따라 CPP도 CP1446~1447에서 같게 고쳤다. 수정된 양쪽 실행본의 교차 실물 검사(EL-9-38·39)는 E2965에서 끝났다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가했다**(`port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, `[web-split]`, mp todo). LAN 재접속 분기는 EL-9 B 묶음(EL-9-11~16)에서 판정해 E2978에 행을 port로 닫았다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다. 2026-12-26 "일본어 글꼴은 NotoSansJP" 결정과도 맞는다.
- **D-EL-8·9 확정(2026-12-21 사용자 답변, E2826).** Capture는 **현행 WebM 저장 유지**, CreateHelpList는 **Electron에도 이식**한다. 두 선택은 더 이상 사용자 결정 대기가 아니다. HTML 구현은 EL-9-71, 기존 Capture 명령의 실제 창/파일 확인 누락은 EL-9-72로 추적한다. [결정/완료 기준](docs/elecpj-capture-helplist-decisions-2826-20261221.md) Capture 실제 검증은 E2855·HTML 이식/새 ZIP은 E2863에서 완료했다.
- **D11(공통): 조각 회전 대체 방안.** webpj·elecpj는 2026-12-22 우측 하단 회전 버튼으로 결정·구현했다(E2933, [0.10](#long-press-right-click)). cpppj·dotnetpj는 적용 지시가 없다. 후보 자료는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11), 결정 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)에 있다.
- **D-EL-10 확정(2026-12-24 사용자 결정):** 단독 서버는 배포 ZIP과 소스 배포판에 스크립트와 bat/sh 실행기를 넣고 사용자가 설치한 Node.js(`^22.13.0 || >=24.0.0`)로 실행한다. E3014에서 구현했다.
- **D-EL-11 확정(2026-12-26 사용자 결정): "elecpj LAN 서버가 다른 네트워크 참가자도 받음."** 구현은 E3028([EL-RMT](#el-remote-players))이다. 중계·시그널링 서버는 두지 않는다. cpppj `R.exe`의 기본값(받지 않음)과 달라진다.
- **EL-9-89 보류(2026-12-26 사용자 결정).** 채팅 줄 18픽셀은 맞추지 않은 채 둔다. [보류 목록](#on-hold)
- **D14(공통) 완료(E3036).** 원본 영상이 없는 네 언어도 elecpj에서 영어 영상을 재생한다. [D14](LEFT_JOBS.md#d14-intro-language)

## 8. 정리 기록

**2026-12-26 E3034 뒤 문서 정리 완료.** 정리 전 [원문 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034)을 바이트·SHA-256과 함께 보관했다.

- 끝난 자율 순서, 완료한 EV-16·EV-17·WV-5, cpppj 1577·1579의 착수 전 설명과 Electron 단계별 완료 경과를 보관본으로 줄였다.
- 0.1 제목 E3026 → E3034, 0.2~0.4의 제품1555/대상1,029 → 제품1579/대상1,032, “DN MOD-1만 완료”와 “cpppj 후속이 남음”을 바로잡았다. 기준선·오라클·행별 base는 구별한다.
- 모드 문서 동봉·소스 배포본 빌드와 실제 실행의 확인 범위를 구별했다. 미재현 종료 지연, 사용자 플레이·편집 배치, 두 PC·실물 장치, 원격 대기실 범위는 그대로 남겼다.
- AGENTS 최신 변경을 확인하고 이전 원격 접속·웹 글꼴 등 구체적 사용자 결정은 보존했다. 기능 범위를 이번 문서 정리에서 바꾸지 않았다.

이번 작업은 문서만 수정했다. 대응표·경계·자산/링크를 정적으로 확인했고 전체 회귀·게임 실행·번들 빌드는 하지 않았다. 정기 회귀 차수는 비회귀 제품/분석 단위 기준이므로 이번 공통 문서 정리를 WB 차수에 더하지 않는다. 이전 정리 기록·보관본 색인은 [E3034 전문 8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261226-through-e3034)에 있다.
