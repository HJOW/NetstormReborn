# E2289 — 덱 중앙 미니맵 현상 분석

<a id="dn-finding"></a>

## 정정 — 제보 화면은 dotnetpj (2026-12-14 후속 확인)

아래 E2289 분석은 제보 화면을 Electron 판으로 가정했으나, **사용자가 본 창은 dotnetpj였다.** 사용자가 문제를 다시 본 직후 창의 프로세스를 확인하니 `dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe --window ... --ui-script extracted/dn-a1-2181-f3/steps.tsv`였고, 병행 중인 DN 작업이 시험용으로 띄운 것이었다. 창 제목 `NetStorm Multiplayer Game "SecretWorkshop" owner: Not Registered`, 오른쪽 위 `☰ Menu` 단추 없음(webpj·elecpj에는 있음), 같은 실행의 `mission160.bmp`·`closed.bmp`에 남은 덱 모양이 모두 일치한다. Electron 자동 검사는 게임 창을 띄우지 않는다.

원인은 DN의 메뉴 미션 경로에 전체 HUD의 최초 도킹(HUD 모드3)이 빠진 것이다. 2026-12-14에 DN에서 고쳤고, 수정 후 덱 영역은 cpppj 캡처와 차이0픽셀이다. 확인 범위와 남은 항목은 [DN-DECK-VISUAL-1·2](../LEFT_JOBS.dotnetpj.md#dn-deck-visual)에 있다. 창 제목이 미션용 문구가 아닌 점은 따로 확인하지 않았다.

아래의 Electron 관찰(강제 재생성 때의 배치, 로딩 중 임시 HUD)은 사실로 남지만 사용자 제보의 원인은 아니다. `## 다음 수정 작업`의 항목은 이 제보의 작업으로는 진행하지 않는다. 단독 재생성 뒤 다시 도킹하지 않는 동작은 cpppj `UberHud.inc`의 조건(첫 World 대여만 모드3)과 코드상 같다.

사용자는 Electron 회귀 중 게임 창의 왼쪽 덱에서 미니맵이 화면 중앙에 있었고 아래에 이상한 이미지가 보였다고 제보했다. 아래 진단 화면의 **미니맵 위치는 같지만 아래쪽은 다른 이미지**였다고 사용자가 확인했다. 이후 다시 나타났을 때는 **튜토리얼 1의 첫 미션 안내창이 뜬 뒤**였으며, 아래 이미지는 **메인 메뉴 뒷배경처럼 보였다**고 추가 확인했다. 이는 사용자 관찰이며 당시 이미지 원본이나 픽셀을 확보한 것은 아니다.

이후 사용자가 첨부한 `problem.png`에는 창 제목 `NetStorm Multiplayer Game "SecretWorkshop" owner: Not Registered`, 안내창 `Buildings, Part 2`, 왼쪽 중간의 검은 미니맵과 그 아래 섬 그림이 보인다. 제목의 `SecretWorkshop`은 프로젝트의 [튜토리얼 2 설정](../webpj/www/data/d/Tutorial2.korean)에서 `loadFort`로 지정되며 튜토리얼 1의 `BridgeTheGap`과 다르다. 따라서 이 캡처는 앞서 사용자가 말한 튜토리얼 1 장면과 별도로 기록한다. 제목만으로 실행 파일 종류나 미션 플래그를 확정하지 않는다. 첨부 이미지는 대화에서 육안 확인했으나 지정된 `C:\Users\BUZZ\Desktop\problem.png`는 이 작업 환경에서 열리지 않아 원본 픽셀 분석이나 저장소 사본은 수행하지 못했다.

## cpppj와 화면 비교

기존 1024×768 TheWarBegins 장면의 cpppj 캡처 `extracted/cpp-m8-1327/entries/mission-/TheWarBegins/ingame.png`와 Electron 캡처 `extracted/e2279-native-pin-confirm/scene.png`는 정상 게임 화면에서 덱 경계가 x=80 부근이고 미니맵은 왼쪽 맨 아래에 있다. Electron의 정상 실제 노드 값은 구분선 `(0,688,80,5)`, 미니맵 `(0,693,80,75)`다. 두 캡처는 실행 시점이 달라 지도 안 색·점의 차이를 픽셀 동등성 결함으로 판단하지 않는다. 원본 스크린샷 `screenShots/The War Begins! - Started.png`도 정상 미니맵이 하단에 있는 참고 자료다.

## 재현과 원인 범위

HJOW-Athlon의 새 격리 사용자 루트로 실제 Electron 캠페인 1-1에 들어간 뒤, 조사 목적으로 실행 중인 HUD의 `recreateForState()`를 **직접 호출**했다. 이는 실제 패킷 수신을 자연 재현한 시험이 아니다. 재생성 후 3프레임의 값은 구분선 `(0,400,80,5)`, 미니맵 `(0,405,80,363)`이었고 실제 창에서 미니맵이 덱 중앙으로 이동했다. 이어 같은 HUD에서 `dockForWorld()`와 refresh를 직접 호출하자 구분선 `(0,688,80,5)`, 미니맵 `(0,693,80,75)`로 돌아왔다. 오류·외부 HTTP 요청은 0이다. 화면과 수치는 Git 제외 `extracted/e2289-hud-redock-observe/before.png`, `after.png`, `redocked.png`, `report.json`에 있다.

추가 제보 뒤 실제 Electron 튜토리얼 1을 새 격리 루트로 시작하며 프레임별 상태를 읽었다. 프레임 4는 `connecting=true`, `worldBound=false`에서 구분선 y=400·미니맵 y=405/높이363이었고, 프레임 5는 준비 완료 뒤 y=693/높이75였다. 프레임 9에는 튜토리얼 `MORE` 안내가 나타났다. 이 실행은 오류·외부 HTTP 요청 없이 종료했으며 `extracted/e2289-tutorial-transitions/report.json`과 `frame-4.png`·`frame-5.png`에 보존했다. 프레임 4의 실제 화면은 시작 로딩 이미지가 HUD를 가리므로, **중앙 미니맵과 이상 이미지가 노출된 사용자의 화면을 이 자연 실행에서 재현한 것은 아니다.** 앞선 별도 튜토리얼 진입 시도는 캠페인용 `Play Mission` 버튼을 기다리는 잘못된 검사 때문에 종료됐으며 성공으로 세지 않는다.

코드상 원인은 두 단계 배치의 **임시 생성 상태가 표시될 수 있는 수명 경계와 재생성 후 도킹 누락 가능 경로**다. [Uber 루트 생성](../webpj/www/ui/uber-root-gump.js#L92)은 구분선을 y=400에 두고, [HUD 재생성](../webpj/www/ui/client-uber-hud.js#L122)은 새 루트를 만든 후 도킹 완료 상태를 해제한다. 정상 도킹은 [dockForWorld](../webpj/www/ui/client-uber-hud.js#L130)가 수행한다. 튜토리얼을 포함한 State 정리는 [새 HUD를 먼저 생성](../webpj/www/core/netstorm-state-world.js#L58)하고, 준비된 미션 World의 [후속 프레임](../webpj/www/netstorm.js#L4901)에서 World 연결과 도킹을 수행한다. 따라서 둘 사이에 중간 크기의 HUD가 실제로 존재한다. 이 상태가 사용자가 본 창에서 화면에 노출된 정확한 표시 경로와 조건은 미확인이다.

별도로 [Electron 67h HUD 재생성](../elecpj/src/network/netstorm-network-client.js#L109)의 기본 경로는 재생성만 호출하며 이 자리에서 도킹을 호출하지 않는다. [67h 옵션 수신](../webpj/www/core/raw-mission-client-packets.js#L123)은 전투·**비미션**·저장 상태에서 이 재생성을 선택한다. 튜토리얼 1 진입 제보를 이 67h 분기로 설명할 수는 없으며, 두 진입 경로를 별도로 확인해야 한다.

높이 363은 단순히 미니맵을 위로 이동하는 것에 그치지 않는다. 미니맵 내부 원본 비트맵은 128×128이고 [그리기](../webpj/www/ui/raw-minimap-controls.js#L103)는 실제 비트맵 범위만 복사하므로, 확대된 노드의 나머지 하단을 미니맵 픽셀로 채우지 않는다. 이 불일치는 아래 영역의 빈 화면이나 이전 표시가 보일 수 있는 구체적인 경로이지만, 사용자가 본 **특정 이미지의 출처**는 아직 재현·확인하지 못했다.

사용자 첨부 화면은 검은 미니맵 영역 아래에 다른 섬 배경이 이어져, 직접 확인한 128픽셀 비트맵보다 큰 임시 HUD의 하단이 덮이지 않는 현상과 시각적으로 부합한다. 창 테두리를 포함한 이미지이므로 이 관찰만으로 정확한 게임 내부 좌표·픽셀 출처를 확정하지 않는다.

메인 메뉴 배경처럼 보였다는 제보에 대해, 공유 화면 표면의 [Client Screen 복사](../webpj/www/netstorm.js#L1184)는 갱신한 사각형에서만 메뉴 RGB 레이어를 지우고, [미션 출력](../webpj/www/netstorm.js#L5071)은 현재 dirty 영역을 표시한다. 따라서 메인 메뉴→튜토리얼 전환과 임시 HUD의 미도색 하단이 겹치는 상황에서 이전 메뉴 픽셀·RGB 레이어·캔버스의 어느 단계가 남는지 추적할 근거가 있다. 현재까지 정상 자연 진입 캡처와 재생성 강제 캡처는 그 메뉴 이미지 잔상을 보여 주지 않았으므로, 이 경로를 확정 원인으로 판정하지 않는다. 첫 안내창이 이미 표시된 후의 HUD 세대·도킹 여부와 영역 갱신도 함께 관찰해야 한다.

cpppj도 [UberRootGump](../cpppj/src/client/UberRootGump.cpp)의 초기 구분선과 [HUD 재생성](../cpppj/src/client/RawUberRootControls.cpp#L77)을 사용하므로, y=400 생성 자체를 Electron만의 차이라고 단정할 수 없다. cpppj의 [InstallHud](../cpppj/src/client/UberHud.inc#L113)는 현재 World와 미니맵 대여 상태에 따라 첫 도킹과 재결합을 구별한다. 같은 67h/재접속·월드 수명 조건의 cpppj 실제 화면 및 자동 복귀 여부는 아직 직접 대조하지 않았다.

## 다음 수정 작업

1. 튜토리얼 1의 첫 안내창 표시 전후와 튜토리얼 2 `SecretWorkshop`의 `Buildings, Part 2` 안내에서 실제 프레임을 녹화하며 비동기 로딩·HUD 세대·World 연결·도킹 및 화면 표시 순서를 관측한다. 아래 영역의 DIB·색 번호 표면·메뉴 RGB 레이어·Canvas를 같은 좌표에서 대조해 메인 메뉴 잔상 여부와 출처를 확인한다. 별도로 Electron 일반 전투/재접속의 67h 수신과 HUD·World 세대, 도킹 상태, 구분선·미니맵 크기 및 아래 영역의 픽셀 변화를 자연 관측한다. 같은 조건의 cpppj도 함께 관측한다.
2. 살아 있는 World에서 HUD 재생성 뒤 필요한 도킹·미니맵 World 재결합·팔레트/dirty 및 전체 화면 갱신을 해당 실제 수명에서 복구한다. 일반 시작, 미션, 편집, 메타, World 없는 준비/실패와 중복 Ready에 임의의 도킹을 추가하지 않도록 기존 C++ 동작과 구별한다.
3. 1024×768과 1280×720 이상에서 재생성 직후·다음 프레임·재접속 완료의 덱 위치, 미니맵 내용, 덱 하단과 채팅 영역을 비교한다. 재생성 전후 및 미연결·반납·오류 수명을 자동 검사하고 공유 소스 변경에 필요한 webpj·elecpj 양쪽 관문을 실행한다. 사용자가 직접 본 다른 이미지의 원인과 재현은 별도로 닫는다.
