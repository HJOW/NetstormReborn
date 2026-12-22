# 왼쪽 길게 누르기 → 오른쪽 클릭(LPRC) 공통 계약 — 2026-12-06 사용자 요구

**상태: CP-LPRC-1~4(단위1450~1456) 완료(2026-12-07). 순수 판정·설정·6개 언어 Options와 입력 변환을 구현·검사했고(2.4~2.6절), 월드12·UI/회귀6·편집3·메타3, 실제 입력24사례를 대조했다(2.7절). dotnetpj·webpj·elecpj는 미착수.** 이 문서는 네 판본이 따를 확정 계약과 등록 시점의 코드 대응 위치를 적는다. DN·WB·EL은 아래 설정 키·라벨·이동 허용치·UI 제외 목록·검사 사례를 따른다. 작업 체크는 [LEFT_JOBS.md 0.13](../LEFT_JOBS.md#long-press-right-click)·[LEFT_JOBS.dotnetpj.md 0.8](../LEFT_JOBS.dotnetpj.md#long-press-right-click)·[LEFT_JOBS.webpj.md 0.10](../LEFT_JOBS.webpj.md#long-press-right-click)에 있다. 조각 회전 대체(D11)는 계속 보류다.

## 1. 요구와 사용자 결정

**요청(2026-12-06).** 마우스 오른쪽 버튼을 쓸 수 없는 환경(터치스크린, 제스처 지원 브라우저 등)을 위해 마우스 왼쪽 버튼을 오래 누르고 있으면 오른쪽 버튼을 누른 것과 똑같이 처리한다. 선택 기능이지만 기본으로 켜져 있고 옵션에서 조절한다. 기준은 기본 1.5초이며 0.5초 단위로 조절한다. 대상은 오른쪽 클릭이 가능한 모든 대상(모든 유닛, 사제, 신전, 워크샾, 제단, 다리, 거주 구역, 에지 팜, 간헐천, 스톰 크리스탈, 비석 등)이다. cpppj·dotnetpj·webpj·elecpj 모두에 적용한다. 에지 팜(Edge Farm)은 섬 가장자리에 풀숲으로 그려지는 객체로, 오른쪽 클릭 정보 창에 `Edge Farm`으로 표시된다(원본 자료 이름 `edgeFarm`, 2026-12-06 사용자 설명).

**같은 날 등록 대화에서 정한 사항.**

| 항목 | 결정 |
| --- | --- |
| 대상 | ① 월드(편집 모드·메타맵 포함) 객체의 오른쪽 클릭(객체 메뉴 등) ② UI의 오른쪽 클릭(버튼 도움말·생산 메뉴 아이콘 정보 등). ③ 조각(다리 등)을 든 상태의 오른쪽 클릭 회전은 길게 누르기로 바꾸지 않고 **다른 대체 방안을 고안**한다([5절](#d11), D11 — 2026-12-06 사용자 지시로 보류, 사용자가 나중에 결정해 알려 준다). |
| 기준 시간 | **1.0~3.0초, 0.5초 단위**(1.0·1.5·2.0·2.5·3.0), 기본 1.5초. |
| 켜짐 | 기본 켜짐. 끌 수 있다. |
| 옵션 위치 | **메인 메뉴 Options에만** 둔다. 게임 중 ESC Options에는 두지 않는다(난이도와 같은 배치). |
| 왼쪽 동작 시점 | 오른쪽 대상 위의 왼쪽 누름은 판정 동안 보류하고, 뗄 때(또는 끌기를 시작할 때) 왼쪽 동작을 실행하는 **지연을 수용**한다. 기능이 켜져 있으면 마우스 사용자에게도 적용되며, 끄면 원본처럼 누르는 즉시 실행한다. |

**지연이 필요한 이유.** 원본은 월드 객체를 왼쪽으로 누르는 순간 선택·이동 명령·편집 취득을 실행한다(cpppj `cpppj/src/client/UserInput.cpp:71~99`). 그 뒤에 오른쪽 누름을 만들어 넣으면 이미 선택 모드(InputMode≠0)이므로 객체 메뉴 대신 선택 해제가 실행된다(`UserInput.cpp:65`). 왼쪽 누름을 먼저 보내고 나중에 오른쪽을 더하는 방식으로는 "오른쪽과 똑같은 처리"가 되지 않는다.

## 2. 공통 계약

### 2.1 설정과 메뉴

- **키(제안, CP-LPRC-1에서 확정).** `longPressRightClick`: 0 꺼짐·1 켜짐, 누락이나 그 밖의 값은 1. `longPressRightClickMs`: 1000·1500·2000·2500·3000, 누락·범위 밖·500의 배수가 아닌 값은 1500.
- **저장.** cpppj·dotnetpj·elecpj는 같은 `options.cfg` 형식을 쓴다. elecpj는 Windows에서 cpppj와 같은 파일을 공유하므로 키 이름과 값 해석이 같아야 한다. webpj는 `netstorm.settings`(localStorage)의 같은 키를 쓴다. 설정 JSON 복사/불러오기(webpj E1487)는 새 키를 받아들이고, 키가 없는 옛 JSON은 기본값으로 읽는다.
- **기본값.** 기본값을 파일에 미리 쓰지 않는다(누락이면 기본값). Reset All 뒤 다시 실행하면 켜짐·1.5초다.
- **메뉴.** 메인 메뉴 Options에 토글 1행(라벨 제안 `Long Press Right Click`)과 하위 메뉴 1행(라벨 제안 `Long Press Time`, 하위 5행 `1.0 sec`~`3.0 sec` 중 현재값에 체크)을 둔다. 기존 토글·음량/난이도 하위 메뉴와 같은 형식이다. 게임 중 ESC Options에는 넣지 않는다. 6개 언어 번역을 함께 넣는다(공통 번역표 `assets/lang/<언어>/xlat.*`, 웹 `webpj/www/data/d/xlat.*`; 한국어 제안 `길게 눌러 오른쪽 클릭`·`길게 누르기 시간`·`1.0초`).
- **적용 시점.** 바꾼 값은 다음 왼쪽 누름부터 적용한다. 이미 진행 중인 판정에는 영향이 없다.

### 2.2 변환 규칙

1. **물리 포인터 입력에만 적용한다.** cpppj 창 메시지, dotnetpj `PumpMouse`, 웹 Pointer Events가 대상이다. MOD API 합성 클릭, 자동화·검사 스크립트, MCP·live-probe 입력, elecpj가 직접 큐에 넣는 사건은 변환하지 않는다.
2. **보류 조건.** 왼쪽 누름 순간 다음을 모두 만족하면 보류한다. 기능 켜짐, 다른 마우스 버튼이 눌려 있지 않음, 조각을 들고 있지 않음(커서 드롭 미리보기 비활성), 누름 좌표가 오른쪽 대상 위. 하나라도 아니면 원본처럼 즉시 전달한다.
3. **오른쪽 대상.** 그 좌표에서 그 순간 오른쪽 누름이 실제로 동작을 일으키는 대상이다.
   - 월드: 일반 미션·편집 모드에서 오른쪽 누름 경로의 Pick(Ctrl 강제 포함)이 유효 객체를 돌려주는 경우다. 유닛·사제·신전·워크샾·제단·다리·거주 구역·에지 팜(섬 가장자리 풀숲, 정보 창 `Edge Farm`)·간헐천·스톰 크리스탈·비석 등이 여기에 든다. 멀티플레이 메타맵의 오른쪽 누름 대상 객체도 포함한다.
   - UI: 도움말 문자열이 있는 버튼(GumpHelp), rightEvent를 실제로 처리하는 버튼(생산 메뉴 아이콘 등), 오른쪽 태그가 있는 스크롤 텍스트.
   - 빈 땅과 오른쪽 동작이 없는 UI는 대상이 아니다(왼쪽 즉시 전달).
   - 판정은 부작용 없는 조회여야 한다. 강조·선택·소리·난수 소비·큐 사건·진단 로그를 만들지 않는다.
   - 누르고 있는 동안 의미가 있는 UI(자동 반복 버튼, 슬라이더, 스크롤 막대 끌기, 텍스트 입력)는 대상이어도 원래 동작을 우선할지 CP-LPRC-1에서 목록으로 정한다. 권고는 원래 동작 우선(변환 제외)이다.
4. **보류 뒤 세 경우.**
   - (가) 기준 시간 전에 뗌: 보류한 왼쪽 누름(누름 좌표·수정 키 그대로)과 뗌을 차례로 넣는다. 짧은 클릭의 결과는 원본과 같고 실행 시점만 뗄 때로 늦어진다.
   - (나) 기준 시간 전에 이동 허용치(논리 화면 픽셀, CP-LPRC-1에서 확정; 제안 8픽셀) 초과, 다른 버튼 누름, 창 비활성·포인터 취소, 일시정지/모달 전환: 보류한 왼쪽 누름을 그 즉시 넣고 이후 사건은 원래대로 처리한다(끌기·뗌 유지).
   - (다) 기준 시간 도달: 누름 좌표·수정 키로 오른쪽 누름과 뗌을 넣고, 뒤따르는 왼쪽 뗌은 삼킨다. 그 사이 포인터 이동은 커서 갱신에만 쓴다.
5. **폴링 일치.** 실제 버튼 상태를 직접 읽는 경로(버튼 캡처, 포인터 경계, 가장자리 스크롤 등)는 큐에 전달된 상태와 어긋나면 안 된다. 보류 중과 (다) 뒤 물리적으로 뗄 때까지는 왼쪽이 눌리지 않은 것으로 보고하고, (나)로 왼쪽 누름을 넣은 뒤에는 눌린 것으로 보고한다.
6. **시간 측정.** 실제 경과 시간(단조 시계)으로 잰다. 프레임 속도·출력 프레임 기본/향상·게임 일시정지와 무관하다. 포인터가 멈춰 있으면 입력 사건이 오지 않으므로(Windows 창 메시지·웹 Pointer Events) 게임 루프나 타이머에서 기준 시간 도달을 확인한다.
7. **꺼짐은 원본과 같다.** 기능을 끄면 사건 순서와 시점이 지금과 같아야 한다(회귀 기준). 켜져 있어도 오른쪽 대상이 아닌 누름은 지연하지 않는다.
8. **범위.** 로컬 입력 변환일 뿐이며 LAN 패킷·저장·진행 형식은 바뀌지 않는다.
9. **표시.** 진행 표시(원형 게이지 등)나 진동은 요구하지 않는다. 넣으려면 별도로 결정한다.

### 2.3 플랫폼별 주의

- **Windows(cpppj·dotnetpj).** 터치와 펜은 기본적으로 왼쪽 마우스 메시지로 승격되어 같은 경로를 탄다. Windows 자체의 '길게 눌러 오른쪽 클릭'(터치/펜 press-and-hold) 제스처가 켜져 있으면 이중 처리나 지연이 생길 수 있다. 실제 동작을 측정하고, 필요하면 게임 창에서 그 제스처를 끈다(후보: 창 속성 `MicrosoftTabletPenServiceProperty`에 `TABLET_DISABLE_PRESSANDHOLD`; 측정 뒤 결정).
- **dotnetpj(MonoGame DesktopGL/SDL).** 마우스는 프레임마다 상태를 읽어 비교하므로 한 프레임 안의 누름·뗌을 놓치는 기존 한계는 그대로다(새 문제 아님). SDL의 터치→마우스 합성 동작도 측정한다.
- **웹(webpj·elecpj).** 기존 `contextmenu` 차단(`webpj/www/netstorm.js:4160`)과 Canvas `touchAction='none'`(`netstorm.js:4042`)을 유지한다. 모바일 브라우저의 길게 누르기 기본 동작(문맥 메뉴·텍스트 선택·확대경·iOS 콜아웃)이 게임 변환과 겹치지 않는지 측정하고, 필요하면 Canvas에 `-webkit-touch-callout: none`·`user-select: none`을 적용한다. `isPrimary`가 아닌 두 번째 손가락은 변환에 쓰지 않는다. `pointercancel`(현재 release를 넣지 않음, `netstorm.js:4318~4323`)은 (나)로 처리한다.

### 2.4 CP-LPRC-1 확정값(2026-12-06, 단위1450)

네 판본이 따를 값이다. 구현 기준은 cpppj `cpppj/src/client/LongPressRightClick.h/.cpp`(순수 값 해석·판정, 창·게임 비의존)이고 검사는 `cpppj/tests/LongPressRightClickTests.cpp`(7사례, `netstorm_long_press_tests`)이다.

| 항목 | 확정값 |
| --- | --- |
| 설정 키 | `longPressRightClick`(0 꺼짐·1 켜짐, **누락·그 밖의 값은 켜짐**), `longPressRightClickMs`(1000·1500·2000·2500·3000, 누락·범위 밖·500의 배수가 아닌 값은 1500). 기본값은 파일에 미리 쓰지 않는다. |
| 이동 허용치 | **8 논리 화면 픽셀**(누름 좌표에서 가로·세로 각각). 넘으면 (나)로 취소하고 보류한 왼쪽 누름을 즉시 넣는다. 논리 좌표라서 해상도·확대(FSR·창 크기)와 무관하다. 웹은 CSS 픽셀이 아닌 게임 논리 좌표로 환산해 비교한다. |
| 메뉴 라벨(영어 키) | 토글 `Long Press Right Click`, 하위 메뉴 `Long Press Time`, 선택지 `1.0 sec`·`1.5 sec`·`2.0 sec`·`2.5 sec`·`3.0 sec`(현재값에 체크). 6개 언어 번역은 2.5절 표(공통 xlat에 이미 반영, CP-LPRC-2). |
| 보류 판정(순서) | ① 설정 켜짐 ② 물리 입력 ③ 다른 마우스 버튼 안 눌림 ④ 조각을 들지 않음(D11) ⑤ 다른 Gump가 포인터를 캡처 중이 아님 ⑥ 좌표 종류. 하나라도 아니면 원본처럼 즉시 전달한다. |
| 월드·메타 대상 | 모달이 없고 정지가 아닐 때, **선택 모드(InputMode≠0)이면 지도 안 어디서나** 대상이다(오른쪽 누름이 선택 해제/취소이므로 `UserInput.cpp:65`, `ClientMetaPointerInput.cpp:82`). 일반 모드(0)에서는 Ctrl 강제를 반영한 `Pick`이 유효 객체를 돌려줄 때만 대상이다(편집 모드 포함). 메타맵은 추가로 빈 바다에서 항해 메뉴가 열리는 상태가 대상이다. 지도 밖·빈 땅(일반 모드)은 대상이 아니다. |
| UI 대상 | 좌표 아래 Gump(루트 직계 PickGump 결과에서 부모 방향)에 **도움말 문자열(+7c, `SetHelpWord`)이 있는 비활성 아닌 노드**, 또는 오른쪽 태그(`kRightTag`) 스크롤 텍스트가 있을 때만 대상이다. 모달 안의 UI는 계속 판정하고, 정지 중에도 UI는 판정한다(도움말은 정지와 무관). |
| UI 변환 제외 | 슬라이더·스크롤 막대 끌기·텍스트 입력 칸은 오른쪽 동작이 있어도 변환하지 않는다(누르는 동안 의미가 있다). 자동 반복 버튼은 도움말이 없으면 대상이 아니라서 별도 제외 표가 필요 없다(도움말이 있는 반복 버튼은 길게 누르면 도움말이 열리고 반복은 일어나지 않는다). 비즉시 버튼(눌린 채 캡처 후 뗄 때 실행)은 제외하지 않는다. |
| 조각 든 상태 | 변환하지 않는다(오른쪽 클릭은 회전). UI 위에서도 마찬가지다. 대체 방안은 D11. |
| 합성 입력 | MOD·스크립트·MCP·live-probe가 큐에 넣는 입력(`Client::inspectPoll`, `ModInputBoundary`, `app/main.cpp` 스크립트)은 변환하지 않는다. 변환 지점은 창 메시지(`Client::HandleMessage`의 WM_LBUTTON*)와 물리 폴링(`Client::Poll`) 두 곳뿐이다. |
| 폴링 경로 | 물리 왼쪽 상태를 직접 읽는 곳은 `Client::Poll`(`GetAsyncKeyState`) 하나다. 보류 중과 (다) 뒤 뗄 때까지는 왼쪽이 눌리지 않은 것으로 보고하고, (나) 이후에는 눌린 것으로 보고한다. 소비처는 `GumpPointerBoundary`(포인터 경계·창 밖 release), `ButtonGump` 캡처, 가장자리 스크롤, 카메라 패닝(가운데), 모드 입력 폴링이다. |
| 시간 측정 | 단조 벽시계(`Client::WallSeconds` 계열이 아닌 별도 `steady_clock`)로 잰다. 게임 시계·일시정지·출력 프레임과 무관하다. 멈춘 포인터에서도 도달하도록 프레임 입력 단계(`UberGump::Input`)에서 한 번씩 확인한다. |
| Windows 터치/펜 | 터치·펜은 왼쪽 마우스 메시지로 승격되어 같은 경로를 탄다. Windows 자체 길게 누르기(우클릭 합성)가 이중 동작하지 않도록 게임 창에 `MicrosoftTabletPenServiceProperty`=`TABLET_DISABLE_PRESSANDHOLD`를 설정한다(CP-LPRC-3). 실제 터치 장치에서의 체감은 사용자 확인이다. |
| 표시 | 진행 표시·진동은 넣지 않는다(요구 없음). |

판정 사실 구조(`LongPressFacts`)와 사유(`LongPressReason`)는 DN·WB가 같은 이름의 값 객체로 옮기면 사례 7개를 그대로 이식할 수 있다. 사실을 모으는 부작용 없는 조회(Pick·PickGump·도움말 유무)는 판본마다 구현이 다르다.

### 2.5 CP-LPRC-2 확정값(2026-12-06, 단위1451) — 설정·메인 Options

| 항목 | 확정값 |
| --- | --- |
| 번역(공통 xlat 7키) | 한국어 `길게 눌러 오른쪽 클릭`·`길게 누르기 시간`·`1.0초`~`3.0초`, 일본어 `長押しで右クリック`·`長押し時間`·`1.0秒`~`3.0秒`, 독일어 `Langer Druck = Rechtsklick`·`Dauer des langen Drucks`·`1.0 Sek.`~`3.0 Sek.`, 프랑스어 `Appui long = clic droit`·`Durée de l'appui long`·`1.0 s`~`3.0 s`, 스페인어 `Pulsación larga = clic derecho`·`Duración de la pulsación larga`·`1.0 s`~`3.0 s`. 영어는 키 그대로다. 유럽 3개 언어 소수점은 쉼표가 메뉴 명령 인자와 섞이지 않게 점을 쓴다. 파일: `assets/lang/<언어>/xlat.<언어>`(유럽은 `european-overrides.json`에 직접 번역을 넣고 `tools/build_european_languages.py --write`로 생성), 웹 복사본은 `node webpj/tools/prepare-assets.js`로 갱신한다. |
| 메뉴 위치·형식 | 메인 Options에서 `Anti-Aliasing`(있으면)/`Tell Tips at Startup` 바로 뒤, `Pause` 행 앞에 토글 체크 행 1개와 `Long Press Time` 하위 메뉴(5개 체크 행)를 둔다. 게임 중 ESC Options에는 없다. |
| Tell 명령 | 토글 행은 `Patch1101.SetLongPress(<선택하면 저장할 다음 값 0 또는 1>)`, 시간 행은 `Patch1101.SetLongPressMs(<밀리초>)`를 보낸다. 일반 `Toggle(key)` 행(반전 저장)을 쓰지 않는 이유는 기본이 켜짐인데 설정 누락을 0으로 읽는 기존 방식이 체크를 거꾸로 보이게 하기 때문이다. 직접 Tell도 같은 해석이며 선택지 밖·부호·공백·선행 0은 소비 없이 거부한다. |
| 저장·기본값 | 선택했을 때만 `longPressRightClick`·`longPressRightClickMs`를 `options.cfg`에 저장한다. 시작 때 기본값을 쓰지 않는다. 누락·무효 값은 읽을 때 정규화한다(켜짐·1500). Reset All 뒤 켜짐·1.5초다. |
| 보조 Options | CD/호스트 보조 Options(`UberGump.cpp` `popup_=="options"`)에는 넣지 않는다. 그 메뉴에는 Difficulty·Language·Frame Output도 없고 CD 10.72 실행 복원은 D1 보류다. 재개하면 같은 두 Tell 명령으로 행을 더한다. |

### 2.6 CP-LPRC-3 입력 변환 계약(2026-12-06, 단위1452)

cpppj 구현·검사·제한은 [CP1452](exe/cpp-long-press-input-1452-20261206.md)에 있다. CP-LPRC-4의 대상별 실제 입력 검증은 아래2.7절에서 완료했다.

- 상태기계는 최초 좌표·수정 키·기한을 고정한다. 짧게 뗌은 왼쪽 누름/뗌, 취소는 왼쪽 누름 즉시 전달, 만료는 오른쪽 누름/뗌과 뒤 왼쪽 뗌 소비다. 변환 전후 왼쪽 폴링의 누름/지난 누름을 숨기고, 취소 뒤에는 다시 보류하지 않는다.
- UI 조회는 최상위 UI/모달 내부의 **자식 우선** 적중을 검사한다. 2.4절의 최상위 Pick 결과만 부모 방향으로 보는 초기 설명을 보완한다. 비활성 버튼·Slider/화살표/손잡이·문자 입력은 제외하며 생산 항목은 원래 입력 관문/이미지 적중, 오른쪽 태그는 실제 글자 조각 적중까지 읽는다. 조회가 입력/명령을 실행해서는 안 된다.
- 누름 중 월드·모달·팝업·정지·선택 모드·UI 토큰/생성 일련번호가 바뀌면 취소한다. 설정 변경은 다음 누름부터 적용한다. 창 크기/DPI 변경·포커스/캡처 상실도 취소다.
- 설정 문자열 전체가 부호 없는 정수일 때만 정규화 함수에 전달한다. 빈 값·부호·공백·뒤 글자·넘침은 기본값으로 읽는다. 예: `0`은 꺼짐, `0bad`는 기본 켜짐이다. 기존 원문 정수 파서의 앞부분 숫자 해석은 새 두 설정에 사용하지 않는다.
- 순수17사례와 실제 UI12사례는 각 프로젝트가 이식할 수 있는 검사 기준이다. 각 판본의 실제 물리 입력·대상별 GUI 검증은 별도로 완료해야 한다. D11 보류는 유지한다.

### 2.7 CP-LPRC-4 실제 입력 기준(2026-12-07, 단위1453~1456)

cpppj는 월드12종(사제·일반 유닛·신전·워크샾·제네레이터·거주 구역·다리·에지 팜·간헐천·제단·비석·크리스탈), UI3종(예산·생산 아이콘·Chat Helper)과 회귀3종(짧은 클릭·12픽셀 이동 취소·꺼짐), 편집3종(사제·워크샾·다리), 실제 TCP 메타3종(바다 항해·챌린지 링·참가자 섬)을 확인했다. 실제 우클릭과 왼쪽1.7초 누름의 현재 대상/메뉴가 같으며 정식9프로세스 정상 종료0이다. UI/메타는 제목·명령/라벨, 월드는 SID/종류도 비교했고 메타는 대상 SID·명령 인자까지 일치했다.

근거: [월드1453](exe/cpp-long-press-world-1453-20261206.md)·[UI/회귀1454](exe/cpp-long-press-ui-1454-20261206.md)·[편집1455](exe/cpp-long-press-editor-1455-20261206.md)·[메타/최종1456](exe/cpp-long-press-meta-1456-20261207.md). 재실행 도구는 `tools/testing/cpp-long-press-check.py`·`cpp-long-press-meta-check.py`다. MCP/CLI는 사전 진입·관측에만 쓰고 측정 마우스는 물리 입력이었다. 메타는 같은 PC의 실제 R/TCP 검사이며 두 PC LAN·실물 터치/펜을 대신하지 않는다.

메타 링의 일반 우클릭은 전투 AI 전용 이름 장치에 의존해 종료되던 기존 결선을 함께 고쳤다. 메타 기본 이름은 전투 Load/AI/Factory 레벨 없이 같은 현재 Pool/TYPE·언어/번역·80BYTE 설정 치환을 사용해야 한다. DN-CP1456-1·WB/EL-CP1456-1의 이식/대조 완료 기준을 따른다. 이 수정이 길게 누르기를 다른 입력으로 우회하는 근거가 되어서는 안 된다.

## 3. 등록 시점의 대응 위치(2026-12-06 조사)

줄 번호는 등록 시점 기준이다. 착수 때 다시 확인한다.

| 관심사 | cpppj | dotnetpj | webpj·elecpj |
| --- | --- | --- | --- |
| 물리 입력 → 큐 | `cpppj/src/client/ClientMain.cpp:1519~1536`(창 메시지 → `input_.Push`) | `dotnetpj/src/Netstorm.Game/ClientHostGame.cs:1097~1131` `PumpMouse`/`PushButton`(프레임 폴링, `_previousMouse`) → `Netstorm.Client/Host/HostInputMapper.cs:81~95` | `webpj/www/netstorm.js:4144~4167` `_bindEvents`, `_onPointerDown` 4275~4296, `_onPointerUp` 4306~4315, `_onPointerCancel` 4318~4323, `platform/browser-mouse-events.js` |
| 물리 상태 폴링 | `client/GumpPointerBoundary.cpp:35·41`, `client/ClientMods.cpp:40`, ButtonGump 캡처 | `ClientHostGame.cs:1135~1156` `Poll`(→ `HostInputMapper.PhysicalPoll`), `Netstorm.Client/Gump/ButtonGump.cs:231`, `ScrollGump.cs:177`, `ClientHostGame.EdgeScroll.cs:45~50` | `platform/browser-input-poll.js`(`pointer.buttons`), `ui/gump-pointer-boundary.js:47~54` |
| 월드 오른쪽 → 객체 메뉴 | `client/UserInput.cpp:64~70`, `client/UberGump.cpp:1553` `OpenObjectMenu` | **미이식(R6).** `ClientHostGame.UserPick.cs:17` `PickNativeWorldObject`는 있고 `HostSession.ObjectMenuInfo.cs`는 정보 부분만 있다. | `core/campaign-user-input.js:51~64` → `netstorm.js:2403~2413`(`ui/client-production-panel.js:97~101`). elecpj 편집기는 `campaign-user-input.js:56~58` → `elecpj/src/editor/netstorm-editor-ui.js:30` |
| 메타맵 오른쪽 | `client/ClientMetaPointerInput.cpp:82~86` | 미이식(R11) | 웹 제외. elecpj `ClientMetaPointerInput`은 대응표 todo(EL-9d) |
| UI 도움말 | `client/GumpHelp.cpp:25` | `Netstorm.Client/Gump/GumpHelp.cs:54~62`(생산 HUD 결선 `ClientHostGame.ProductionDeck.cs:87`) | `ui/gump-help.js:23~31` |
| UI rightEvent | `client/ButtonGump.cpp:130` | `ButtonGump.cs:208`(0x02000012 수신자는 아직 없음) | `ui/button-gump.js:28·84` |
| 오른쪽 태그 텍스트 | `client/ScrollingTextGumpWidgets.cpp:190` | `ScrollingTextGumpWidgets.cs:147` | `ui/scrolling-text-gump-widgets.js:194` |
| 조각 회전(변환 제외, D11) | `client/RawCampaignCursor.cpp:178~185`(왼쪽=즉시 배치, 오른쪽·←/→=회전) | `Netstorm.Client/Host/HostSession.Cursor.cs:280~292` | `core/raw-campaign-cursor.js:144~148` |
| 누르는 동안 의미 있는 UI | `ButtonGump.cpp:134~137`(비즉시 버튼 캡처) | `ButtonGump.cs:231` 캡처 폴링, `ScrollGump.cs:177` | `ui/button-gump.js:11`(첫 0.4초·반복 0.05초), `ui/slider.js` |
| Options 메뉴 | `client/RawGameMenus.cpp:107` `Options()`(난이도 하위 메뉴 138~141행 형식). 메인 팝업은 `UberGump.cpp:1347~1349`(`resetAllOption=true`), ESC 제외 예는 `UberGump.cpp:1374` `compatibilityDifficulty.clear()`, CD/호스트 보조 Options는 `UberGump.cpp:1513~` | `Netstorm.Client/Host/HostPopupMenu.cs:77~176` `OpenOptions`(토글 `ParentAscii`, 하위 `TakeChild`/`ChildChecked`/`ParentSubmenu` 122~130·150~159). 새 키는 `GetOr(키, 기본)`로 읽는다(`Get`은 키가 없으면 예외) | `ui/option-menus.js:73~97` `buildOptionsItems`(토글 25행). 게임 중 `ui/raw-game-menus.js`에는 넣지 않는다 |
| 설정 저장 | 키 상수·정규화·Tell 해석 예: `client/FrameRateOption.h` | `Netstorm.Client/Host/HostStartupScene.cs`(`OverlayUserOptions` 103~152, `SaveOptions` 179~190), `HostOptionsFile.cs` | `platform/settings.js:26~55` `SETTING_DEFINITIONS`, JSON 검증 `platform/settings-transfer.js:17~34`(모르는 키 거부), `platform/reset-storage.js`. elecpj `elecpj/src/host/options-codec.js`(웹 정의 키 이름을 그대로 cfg에 쓰고 모르는 키는 보존)·`elecpj/main/options-file-store.js` |
| 변환하지 않을 합성 입력 | `client/ModInputBoundary.cpp:166`, `app/main.cpp:819`(스크립트 right) | `Netstorm.Client/Automation/UiScript.cs:289~290` | elecpj `src/network/client-login-window-presenter.js:39`, `src/editor/netstorm-editor-name-ui.js:125` |
| 기존 시험 | — | — | 웹 단위 `browser-mouse-events`·`browser-input-poll`·`gump-pointer-boundary`·`campaign-user-input-left`·`button-gump`·`raw-campaign-cursor`·`client-object-menu-open`·`settings-transfer`·`reset-all`, e2e `mission-unit-menu.spec.js`·`budget-help.spec.js`(오른쪽 도움말)·`mission-rotation-key.spec.js`·`object-menu-variants.spec.js`, elecpj `options-file-store.test.mjs`(모르는 키 보존) |

등록 조사 시점에는 길게 누르기·터치 전용 처리가 네 판본 모두 없었다(2026-12-06 `git grep -i 'long.\?press'`, DN `TouchPanel`·`hold`, 웹 `touchstart` 확인).

## 4. 작업 단위

세부 완료 기준은 각 인계 문서에 있다. 착수 순서는 CP-LPRC-1(계약 확정) → CP-LPRC-2~4 → DN·WB·EL이다. 조각 회전 대체(CP-LPRC-5·DN-LPRC-4·WB-LPRC-4)는 D11이 사용자 지시로 보류 중이므로 사용자가 결정을 알려 준 뒤에 한다.

| ID | 내용 |
| --- | --- |
| CP-LPRC-1 | 오른쪽 대상 판정 조사·계약 확정(키·라벨·이동 허용치·UI 제외 목록·Windows 제스처 측정) |
| CP-LPRC-2 | 설정·메인 Options(6개 언어, Reset All·누락·잘못된 값) |
| CP-LPRC-3 | 입력 변환(보류·(가)~(다)·폴링 일치·조각 제외·합성 입력 제외) |
| CP-LPRC-4 | 검증과 DN/WB/EL 계약 기록 |
| CP-LPRC-5·DN-LPRC-4·WB-LPRC-4 | 조각 회전 대체(D11 보류 — 사용자 결정 통보 뒤, elecpj는 웹 공유) |
| DN-LPRC-1~3 | 설정·메인 Options / 입력 변환·UI 대상 / 월드·메타 대상 검증(R6·R11 뒤) |
| WB-LPRC-1~3 | 설정·메인 Options·JSON / Pointer Events 변환 / 단위·e2e·기준선 불변 |
| EL-LPRC-1~2 | `options.cfg` cpppj 교차 호환 / Electron 전용 경로·실제 창 |

<a id="d11"></a>

## 5. D11 조각 회전 대체 방안(보류 — 사용자가 나중에 결정)

**2026-12-22 갱신: webpj·elecpj는 결정·구현했다.** 다리·회전 가능한 유닛을 집은 동안 우측 하단의 둥근 회전 버튼 하나(한 번에 한 번 회전)로 정했고 두 판본에만 반영한다([E2933](webpj-elecpj-rotate-button-2933-20261222.md)). cpppj·dotnetpj는 아래 보류 상태 그대로다.

**2026-12-06 사용자 지시: 보류.** 사용자가 나중에 결정해 알려 줄 때까지 방안을 고르거나 구현하지 않는다. 아래 후보와 권고는 그때 참고할 자료로만 둔다. 결정을 통보받으면 이 절과 세 인계 문서의 D11을 갱신한 뒤 CP-LPRC-5·DN-LPRC-4·WB-LPRC-4를 연다.

**배경.** 조각을 든 동안 원본은 왼쪽 누름이면 즉시 배치하고, 오른쪽 누름이면 회전한다(`rotmode`에 따라 방향이 바뀜). ←/→ 키도 회전한다. 터치만 쓰는 환경에는 회전 수단이 없다. 또 터치에는 hover가 없어 조각 미리보기를 목적지에 먼저 맞출 수 없고, 누르는 자리에 바로 배치된다. 대체 방안은 이 점도 함께 고려해 정한다.

| 후보 | 내용 | 장단점 |
| --- | --- | --- |
| R-A 회전 버튼(권고) | 조각을 든 동안만 화면에 반시계·시계 회전 버튼을 표시한다. | 모든 입력 장치에서 동작하고 원본 동작을 바꾸지 않는다. 원본 UI와 어울리는 새 그림·위치(화면비·HUD 겹침)·6개 언어 도움말을 정해야 한다. |
| R-B 같은 칸 다시 누르기 | 조각을 든 상태에서 그 조각을 집은 HUD 칸(생산 메뉴 아이콘·다리 칸)을 다시 누르면 `rotmode` 방향으로 회전한다. | 새 그림이 없다. 원본의 같은 칸 재클릭 동작을 확인해야 하고 그 동작이 바뀐다. |
| R-C 두 손가락 탭 | 터치 전용으로 두 번째 손가락 탭을 회전으로 쓴다. | 웹은 Pointer Events로 쉽다. cpppj·dotnetpj는 Windows 터치/SDL 터치 사건이 더 필요하고, 펜·단일 터치 장치에서는 쓸 수 없다. |
| (제외) 조각 위 길게 누르기 | 길게 누르면 회전, 짧게 누르면 뗄 때 배치. | 원본 배치 시점이 바뀌므로 2026-12-06 결정에서 제외했다. |

결정되면 네 판본 공통 완료 기준은 다음과 같다. 정한 방안으로 터치만으로 회전할 수 있다. 오른쪽 클릭·←/→ 키의 원본 회전과 `rotmode` 방향은 그대로 동작한다. 회전 뒤 배치 결과(모양·위치·비용)가 같은 회전의 오른쪽 클릭 결과와 같다.

## 6. 검증과 사용자 확인

- **자동 검사.** 판정 순수 함수(대상·비대상·조각·다른 버튼·이동 허용치·시간 경계), 꺼짐일 때 원본 사건열 불변, 짧은 클릭 결과 동일(선택·이동·편집 취득·버튼), 길게 누른 결과가 오른쪽 클릭과 동일(객체 메뉴 종류별·도움말·rightEvent), 설정 정규화·저장·Reset All·JSON 복사.
- **실제 GUI(AGENTS 실행 확인 규칙 적용).** 월드 객체 종류별 길게 누르기 → 객체 메뉴, UI 도움말, 짧은 클릭 회귀, 꺼짐일 때 원본 동작.
- **사용자 확인.** 실물 터치스크린·펜·모바일 브라우저(Android Chrome·iOS Safari) 체감, Windows 길게 누르기 설정 조합.

## 7. 등록 기록

2026-12-06 사용자 요청으로 등록했다(문서만, 구현·게임 실행 없음). 대응 위치는 cpppj를 직접 읽고 dotnetpj·webpj/elecpj는 탐색 에이전트 조사 결과를 핵심 줄 grep으로 다시 확인했다.

같은 날 후속(사용자 설명·지시): 에지 팜(Edge Farm)을 대상 예시에 명시했고, D11 조각 회전 대체 방안을 결정 대기에서 보류로 바꿨다.

2026-12-06 단위1450(CP-LPRC-1): 2.4절의 값을 확정하고 순수 판정·정규화를 구현했다. 입력 경로(`Client::HandleMessage`→`InputQueue`, `Client::Poll`, `UberGump::Input/Event`)와 월드·UI 오른쪽 경로(`UserInput.cpp`, `GumpHelp.cpp`, `ButtonGump.cpp`, `ClientMetaPointerInput.cpp`)를 직접 읽어 판정 사실을 정했다. 게임은 실행하지 않았다.
