# EL-9-64 Gump serial 36 차이의 처음 단계 판정(E2891)

HJOW-Athlon, 소스 `e8dfd118d`. 기존 E2568 진단 복사본의 메뉴 관측에 노드별 `종류:id:serial` 목록만 추가해(`extracted/e2890-menu-obs.test.mjs`, 진단 때만 `elecpj/tests`에 임시 배치 후 삭제, 제품 소스·fixture 무변경) 같은 E2396 입력의 첫 메뉴(host)를 다시 관측했고 CPP E2568 메뉴 보고(`extracted/e2568-cpp-menu/host/menu.tsv`)와 대조했다. 실제 창은 실행하지 않았다.

## 관측 값

| 항목 | CPP(E2568 메뉴) | JS(첫 메뉴) | 차 |
| --- | --- | --- | --- |
| 첫 살아 있는 Gump(Uber 루트) serial | 187(분할선 첫째 188에서 역산) | 169 | 18 |
| HUD 분할선 3개 | 188·189·190 | 170·171·172 | 18 |
| NSInfo 루트 | 200 | 182 | 18 |
| 살아 있는 Gump 수(count) / 마지막 serial | 185 / 371 | 167 / 335 | 18 / 36 |
| 메인 메뉴 부모 | serial 355 | 해당 노드 종류 없음 | — |

두 쪽 모두 살아 있는 Gump의 serial이 처음부터 끝까지 **빈틈없이 연속**이다(CPP 187~371=185개, JS 169~335=167개). Fort 단계에서는 살아 있는 수가 둘 다 201이고 serial만 556/592로 36 차이이며, 메뉴→이름 창→Fort의 serial 증가량(+221)은 둘이 같다. 즉 증가 구간에는 차이가 없고 **메뉴 이전/메뉴 시점에 이미 생긴 36이 그대로 따라온다.**

## 판정

36은 둘로 나뉜다.

1. **첫 살아 있는 노드 이전의 18**: Uber 루트 이전에 CPP는 186번, JS는 168번의 Gump 생성이 있었고 그 노드는 모두 반납됐다(시작 구간의 일시 Gump). 18개의 정체는 이 관측으로 판정하지 못했다(CPP 생성 순서 관측 필요).
2. **메뉴 시점 살아 있는 18개**: CPP의 살아 있는 구간 마지막이 메인 메뉴 부모 serial 355부터 371까지 정확히 17개(부모1+Stone 버튼8+배경8, `RawButtonControls`가 부모와 버튼을 생성하고 Stone은 배경을 하나씩 가진다)이고, 그 앞 비메뉴 구간이 CPP 187~354=168개, JS 169~335=167개다. 따라서 18=메뉴 17+비메뉴 1이다. 웹 메뉴는 `MainMenuScreen`이라는 별도 UI이며 등록부에 메인 메뉴 부모/버튼 노드를 만들지 않는다. 비메뉴 1개는 어느 노드인지 미판정이다.

원인은 LAN 코드가 아니라 **메인 메뉴·시작 구간이 Gump 등록부를 CPP와 다르게 쓰는 설계 차이**다(결함으로 보고 수정 항목 EL-9-74에 등록). serial 임의 보정·성공 주입은 하지 않았다.

## 정체 확정(소스 대조, E2892)

CPP 새 수집 없이 소스 대조만으로 18개의 정체가 정해졌다.

- `RawButtonControls::SetControls(..., mainMenuParent=true)`는 먼저 `Clear`로 새 root Gump 1개를 만들고(비메뉴 1개의 정체=이 root, serial 354), 메인 부모 1개(355), Stone 버튼 8개와 그 배경 8개(356~371)를 만든다. 18개 = root1 + 부모1 + Stone8 + 배경8이다. JS 등록부에는 이 root/부모/메뉴 Stone 노드가 없다(JS의 `StoneButtonGumpNode` 9개는 HUD 플레이어 버튼8+채팅1이다).
- 비메뉴 구간은 CPP 187~353(167개)과 JS 169~335(167개)로 **노드 수가 같다**. 따라서 차이는 메인 메뉴 묶음 18개와, 시작 구간에서 State 3이 두 번 실행되며(재생 로그 `State 3` 2회, 사이에 State 39/40/41) 첫 번째 묶음이 만들어졌다가 반납된 18개뿐이다.
- 웹 앱은 `_enterMainMenu()`에서 `MainMenuScreen`을 처음 한 번만 만들고 등록부 노드를 만들지 않는다(`webpj/www/netstorm.js` `_enterMainMenu`).

## CPP 생성 순서 직접 추적(E2893)

소스 수정 없이 관측 CMake의 복사본(`extracted/gump-trace-oracle`, 제품 소스 무변경)에 `GumpCreate.cpp` 사본을 더해 `GumpCreate::Construct`마다 `serial·command·너비·높이·flags`를 파일로 남기는 임시 관측 빌드(`extracted/gump-trace-build/Release/Netstorm.exe`)를 만들고(정적 라이브러리의 같은 객체를 대체), HJOW-Athlon에서 `NETSTORM_USER_DATA`를 격리해 단일 창을 12초 실행한 뒤 내가 시작한 프로세스만 종료했다. 추적 [371줄](elecpj-cpp-gump-create-trace-2893-20261222.txt)의 마지막 serial은 E2568 메뉴 보고의 371과 일치한다. 공격·포획·희생 없음.

추적에서 읽은 CPP 생성 순서(serial):

| 구간 | serial | 내용(호출 주소를 링크 맵으로 이름 변환한 결과) |
| --- | --- | --- |
| 첫 root | 1 | `UberGump` 생성자 → `RawButtonControls::Impl` → `GumpCreate::InitializeRoot` |
| 첫 메뉴 묶음 | 2~18 (17개) | `UberGump` 생성자 → `Compose` → `SetControls`: 부모 2, Stone 3·5·…·17 + 배경(73×18) 4·6·…·18 |
| 첫 HUD | 19~185 (167개) | `CleanupNativeStateWorld` → `RawUberRootControls::Replace` → `UberRootGump::Construct`: Uber 19, 분할선 20~22 … 채팅 창·스크롤 썸 185 |
| 인트로 영상 노드 | 186 | `InstallIntroNativeState`(State 39) → `RawMovieControls::Open` |
| 둘째 HUD | 187~353 (167개) | 같은 Replace 경로: Uber 187, 분할선 188~190 — JS 169~335와 노드 수·순서가 같음 |
| 배경 GIF Gump | 354 | 둘째 Uber 루트 생성 안의 `EnsureHudFactories` → `BackgroundGifGump::Construct` |
| 둘째 메뉴 묶음(살아 있음) | 355~371 (17개) | `Event` → `Tell` → `TryTell` → `Compose` → `SetControls`: 부모 355, Stone 356·358·…·370 + 배경 357·…·371 |

JS 등록부는 root 1 + 일시 HUD 167(=168개 반납)과 살아 있는 HUD 167뿐이다. 따라서 JS에 없는 것은 **첫 메뉴 묶음 17 + 인트로 영상 노드 1 + 배경 GIF Gump 1 + 둘째 메뉴 묶음 17 = 36**이며 살아 있는 차이는 354~371의 18개다. 네 가지 모두 **웹이 의도적으로 등록부 밖에 둔 호스트 표시**다: 메인 메뉴(`MainMenuScreen` 별도 UI), 인트로 영상(`RawMovieControls`는 D-EL-2의 인트로 제외 결정으로 [exclude-host]), 배경 GIF(웹은 메뉴 배경을 Canvas로 직접 그림).

## 판정과 결정 필요(EL-9-74)

serial 36 차이는 LAN 로직의 결함이 아니라 위 호스트 표시를 등록부에 두지 않은 설계의 결과다. 다음 중 하나를 사용자가 정해야 EL-9-74를 진행할 수 있다(어느 쪽도 임의 serial 보정은 아니다).

1. **등록부 그림자 노드 도입**: 웹/Electron이 호스트 표시를 그대로 쓰되, 같은 시점(앱 시작·State 39·HUD 설치·Tell)에 CPP와 같은 종류/크기의 Gump를 등록부에 실제로 만들고 같은 시점에 반납한다(그리기·입력 비개입). 인트로 영상 노드는 D-EL-2(인트로 제외)와 충돌하므로 영상을 재생하지 않는 빈 영상 Gump를 둘지 정해야 한다. 변경 범위: `UberGump` 생성/Tell 경로와 HUD 설치, 웹 번들·port-map 관문.
2. **구조 차이로 문서화하고 재생 기대를 분리**: 위 36을 호스트 제외 UI의 알려진 구조 차이로 기록하고, EL-9-51 재생은 그 36을 제외한 상대 serial로 비교한다. 이후 비교 검사의 기준이 바뀌므로 비교 약화 여부를 사용자가 승인해야 한다.

**권장: 1번**(비교 기준을 약화하지 않고, 실제 Session/Form 번호가 CPP와 같아진다). 결정 전에는 다른 항목을 진행한다.
