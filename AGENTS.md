* 이 프로젝트의 목적은 원 개발사가 1997년 지원을 중단하여 Abandonware 가 된 원본 게임의 복각완료판 (cpppj)
  을 더 개선하여
  윈도우 10, 11 및 GUI 환경의 리눅스에서 동작하는 게임 빌드를 만들고, 여러 언어 (영어, 한국어가 1차 목표) 를 지원하도록 수정하여, 게임을 되살리는 것이다. 
  게임 내 그래픽과 사운드는 기존 게임의 사운드, 그래픽, 애니메이션 등 거의 모든 요소를 가능한 한 최대한 모방하는 것으로 한다.
  (리눅스 지원 및 멀티플레이 요소 구현은 우선순위가 낮다. 그외 사항들은 이 프로젝트의 궁극적인 목표에 해당한다.)
* 프로젝트 결과물은 풀스크린 모드 및 화면비 16:9, 16:10, 4:3 를 지원해야 한다. 
  (본래 게임에서는 4:3 해상도만 지원했었다.)
  기존 게임은 요소마다 애니메이션 프레임이 달랐던 것으로 추정된다.
  복각 게임도 기존 게임 수준의 프레임으로 먼저 만든다. 이후 60, 120프레임을 지원하도록 수정한다.
  (화면 갱신 속도 및 애니메이션의 품질을 뜻함.)
* 복각 게임 개발은 네 가지 버전으로 진행한다.
  cpppj    - C++ , 기존 게임을 C++ 코드로 최대한 똑같이 복원하는 것이 1차 목표이다. 10.78 버전 기준으로 복원하도록 한다.
                (단 멀티플레이어 및 Outpust 구현은 2차 목표보다 후순위이다. 참고로 Outpust 는 멀티플레이어 내에서만 사용된다. 그리고 추후 CD판 10.72 버전 복원도 필요할 수 있으니 문서화 시 10.72 관련 내용도 기록한다.)
             이후 윈도우10, 11에서 오류 없이 실행 가능한 수준으로 만들고 (2차 목표, 전체화면 DirectDraw 오류도 이 때 수정되어야 함. 10.72 는 윈도우10에서 아예 구동이 안되는데, 차후 10.72 작업 시 이 해결방안 또한 문서화한다.)
             이후 멀티플레이어 쪽을 구현한다. 다만 로컬 네트워크 (TCP/IP) 가 아닌 멀티플레이어 서버 접속 시에도 IP 주소를 입력받아야 한다. (기존 멀티플레이 서버가 닫혔으므로. 그리고 IP 주소 입력 시 포트번호도 같이 입력받을 수 있도록 한다. 이 사항은 3차 목표이며, Outpust 구현을 포함하여 기존 게임 모든 기능과 코드 복원 필요)
             이후 추가 요구사항을 반영한다. (4~8차 목표.)
                 4차 - 로컬 MCP 추가 작업 및 와이드 해상도 지원 작업 진행 
                       로컬 MCP
                          로컬 MCP 를 추가하는 이유는 1차로 dotnetpj 개발을 위해 게임 분석에 활용하기 위해서이다. 로컬 MCP를 통해 게임 내에서 모든 조작, 화면 캡처 및 녹화(사운드 포함) 이 가능하여야 한다.
                          로컬 MCP 를 추가하는 이유 2차는 AI작업 및 AI기반 인공지능 구현 가능성 확인을 위해서이다. 게임 조작 컨트롤을 MCP도구로 이용 가능하여야 하고, 다리나 유닛을 덱에서 클릭해 선택했을 때, 현재 마우스 커서의 지도상 위치 기준 그 주변에서 해당 다리나 유닛을 배치 가능한 좌표들을 조회하는 MCP도구도 구현되어야 한다. AI가 MCP도구를 이용해 게임을 플레이할 수 있어야 한다.
                          또한, 게임 중 메시지 창이 떠 있는지 확인/조회하는 MCP도구도 제공되어야 한다. 이 메시지 창으로 인해 게임이 일시정지되었는지, 이 안에서 누를 수 있는 버튼은 어떤 것이 있는지의 정보도 같이 제공되어야 한다. 
                          그리고 메시지 창에서 특정 버튼을 클릭 처리하는 MCP도구도 제공되어야 한다.
                       와이드 해상도 지원
                          와이드 해상도는 16:9 비율의 해상도를 의미한다. 최대 1280 * 720 (세로는 화면비에 따라 800, 960, 1024) 해상도까지 지원하는 것을 목표로 한다. (이 단계까지는 해상도 지원만 하며, 그래픽 크기 스케일을 조정할 필요는 없다.)
                 5차 - 설정 및 캠페인 진행 상황 저장 디렉토리를 OS 사용자 홈 디렉토리 내부로 이동 (Windows 기준 %USERPROFILE%\Saved Games\Netstorm\Saves\ 에 저장)
                       커스텀 맵 (Edit 기능으로 작성한 맵) 은 기존 디렉토리와 사용자 홈 디렉토리 내부 (Windows 기준 %USERPROFILE%\Saved Games\Netstorm\CustomMaps\ ) 둘 다 불러오되, Edit 메뉴에서 신규 작성한 맵은 사용자 홈 디렉토리 내부 (Windows 기준 %USERPROFILE%\Saved Games\Netstorm\CustomMaps\ ) 에 저장하도록 한다.
                       추가로, 메인 메뉴에서 Edit 선택 시 나타나는 커스텀 맵 목록에 스크롤을 도입하고 출력 갯수 제한을 무제한으로 변경한다.
                       이 사항은 단순히 저장 디렉토리를 변경하는 것이 아니다. 게임을 관리자 권한 없이는 파일 수정이 안되는 곳에 설치했을 때에도 게임이 정상 동작하도록 하기 위한 것이기도 하다. 게임 구동 시 자동 생성되어야 하는 모든 파일과 디렉토리가 %USERPROFILE%\Saved Games\Netstorm\ 하위로 들어가야 하며, 해당 파일을 읽는 코드도 그에 맞게 수정되어야 한다.
                 6차 - 한국어 지원 작업
                 7차 - 오류/예외 처리 및 로깅 공통 구조 마련
                        작업 미비로 연결 안된 경우 등 게임 비정상 종료가 발생하더라도 종료 직전 로그를 상세히 출력할 수 있는 구조 마련
                        로그 경로는 %USERPROFILE%\Saved Games\Netstorm\logs 로 한다.
                        로그 파일명 규칙은 yyyyMMddHHmmss.log 구조로 한다. (예: 20261110141502.log)
                        로그에는 오류 원인을 추적하기에 충분한 정보가 담겨야 한다.
                 8차 - 안티앨리어싱 및 FSR 1.0 선택사항으로 추가
                       메인 메뉴 - Options 에서 안티앨리어싱 및 FSR 1.0 을 선택적으로 켤 수 있도록 기능 추가 (기본값으로는 꺼져 있어야 함)
                       게임 내에 해당 기능 적용
                       (FSR 은 FidelityFX 의 Super Resolution 기능으로 https://github.com/GPUOpen-Effects/FidelityFX-FSR 참고, 해상도 업스케일링 기능 사용)
                       FSR 1.0 지원 가능한 환경에서는 옵션 내 해상도 목록에서 1920 * 1080, 2560 * 1440 및 3840 * 2160 또한 지원되어야 한다. 
                       (이 두 해상도 사용 시 FSR 1.0 이 자동으로 켜지도록 하며, 이 경우 실질 해상도는 1280 * 720 으로 하며 이를 FSR 로 업스케일링하여 목표 해상도를 구현한다.)
                 9차 - 커스텀 맵 에디터 (메인 메뉴 - Edit 선택 시) 에서 맵과 구성요소 (유닛 등) 배치 뿐만 아니라 시나리오 자체를
                       수정할 수 있는 기능 구현
                       english 파일이 없는 상태에서 Test Battle 진입 시 게임이 튕기는 문제 수정
                       (새 맵 생성 시 english 파일 기본 컨텐츠로 자동 생성)
                       편집 모드 전용 별도의 UI를 마련하여, 편집 모드인 경우 시나리오 구성 (플레이어 초기 자본과 테크, 적 구성과 동맹 등) 을 화면 내에서 편집할 수 있도록 새 기능을 구현해야 함
                 10차 - 기존 게임에서 알려져 있던 버그 수정
                       10.78 에 다음 버그가 있다고 함. 이를 확인 및 수정.
                          Mission Bug Where the game would suddenly crash after an hour of game play on replenishing geyser spawn maps. This bug was the result of an AI update which expanded geyser connection capability but neglected to change the parameter in all incidents.
                          Bug that allowed players to exploit the Emboss offset System and move there text further back than it was intended.
                          The bug where workshop production slots dint display.
                          Bug in Even Geyser Mode such that the player in the bottom corner will no longer receive geysers last.
                          A issue where putting too much text in the chat bar would result in a game crash.
                          The AI bug where it would fail to see it found a temple and repeated create a temple.
                          A Bug in the Editor that caused existing fort files to be open when in fact a new file should have been created  A message now appears relaying that the file exist. 
                          User Made Campaign Bug that was preventing User Made Campaigns from showing up under the User Made Campaign Menu.
                          Bug that if player guild tags exceeded maximum length right clicking them caused the client to crash.
                          A Bug in Single Player Missions that would result in a crash because of a invalid player side.
                          A bug in the demo where severely hurting a AI workshop would result in a crash.
                          A bug that caused you to instantly quit out of a game if you were typing when Battlemaster launched.
                          Fixed Floating Point Round up Issue with Cids that was causing a edge suck when it shouldn't.
                          Bug that allowed you to load multiplayer forts in a single player editor
                          Client Acid barricade bug that was causing barricades not to spin.
                          Client Side Pickup bug that caused clients not to register the bulf picking up crystals correctly.
                          Client Side Drop bug that caused the Clients not to register the bulfs dropping crystals correctly.
                          Bulf Bug where if your bulf had a nugget he could pick up a priest and the priest would transform into another nugget.
                          Bulf bug where if you dropped a storm crystal then went to a storm power processor you wouldn't receive 200 sp.
                          Bug where you select the priest, yet a item you weregoing to build remains attached to the cursor.
                          Selection Bug Where you could have a collector selected,then click on a item on the build menu and drop the item only to find the collected selected but not useable, or unselectable withoutsome forceful persuasion.
                          Issue where pressing the P or R key and the F key caused Netstorm to crash.
                          A rare island generation crash.
                          Long campaign names cause game to crash.
                          Sun Cannon range display doesn't match firing arc.
                          Thunder cannon shoots forever at units directly in front of it.
                          Random crash on construction caused by air targeting changes.
                          Too many geysers when playing multiple games in a row.
                          Adjusted starting geyser formula which was incorrect due to an error.
                          Fort data (including stats) is lost when host crashes before all forts are loaded.
                          Fort stays logged into zone after resetting Netstorm for resolution change.
                          Crash caused by Ice Cannons attacking units adjacent to a Workshop or Temple.
                          Ice Tower islands not destroyed properly in the editor. 
                          Unit health incorrectly appearing to reset to full on client-side. Especially Whirlibases.
                 11차 - 난이도 조절 기능 구현
                        메인 메뉴 - 옵션 선택 후 나오는 옵션 메뉴 내에 난이도 설정을 추가.
                        난이도는 아주 쉬움, 쉬움, 보통, 어려움, 아주 어려움 5가지를 구현.
                        기본값은 보통.
                        보통 선택 시 으로 현행과 동일.
                        아주 쉬움 선택 시, 
                            게임 내에서 적 인공지능의 다리 건설, 유닛 생성 컨트롤 주기가 4배 늘어나야 하고 (느려져야 한다는 뜻), 적 인공지능이 (스톰파워가 충분할 때) 생산하는 자원채취 유닛 수가 절반으로 감소 (단 최소 1 보장) 한다. 
                            게임 내에서 간헐천이 기본 제공하는 스톰 파워 (돈) 최대량이 4000 (기존 3000) 으로 변경.
                            또한 플레이어 및 동맹이 스톰파워(돈)을 2000 더 가지고 시작한다. 아군 동맹 인공지능 자체를 향상된 인공지능으로 사용한다.
                        쉬움 선택 시, 
                            게임 내에서 적 인공지능의 다리 건설, 유닛 생성 컨트롤 주기가 2배 늘어나야 하고 (느려져야 한다는 뜻), 적 인공지능이 (스톰파워가 충분할 때) 생산하는 자원채취 유닛 수가 2/3 으로 감소 (단 최소 1 보장) 한다.
                            또한 플레이어 및 동맹이 스톰파워(돈)을 1000 더 가지고 시작한다.
                        어려움 선택 시, 
                            게임 내에서 간헐천이 기본 제공하는 스톰 파워 (돈) 최대량이 2000 (기존 3000) 으로 변경. 그리고 적 인공지능이 스톰파워(돈) 1000 을 더 가지고 시작한다.
                            또한 적 인공지능이 자원채위 유닛을 하나 더 생산한다. 적 인공지능 자체를 향상된 인공지능으로 사용한다.
                        아주 어려움 선택 시, 
                            게임 내에서 간헐천이 기본 제공하는 스톰 파워 (돈) 최대량이 2000 (기존 3000) 으로 변경되고, 게임 내에서 적 인공지능의 다리 건설, 유닛 생성 컨트롤 주기가 2배 빨라져야 한다. 그리고 적 인공지능이 스톰파워(돈) 2000 을 더 가지고 시작한다.
                            또한 적 인공지능이 자원채위 유닛을 둘 더 생산한다. 적 인공지능 자체를 향상된 인공지능으로 사용한다.
                        아주 쉬움과 아주 어려움 난이도는 숨겨져 있어야 한다. (난이도 선택 목록에서 나타나면 안 됨)
                        사용자가 캠페인 Final Confrontation 을 보통 또는 어려움 난이도로 한번이라도 클리어했다면
                        아주 어려움 난이도 숨김이 해제되도록 한다. (영구적. 단 설정 초기화 시 같이 초기화.)
                        사용자가 캠페인 The War Begins! 또는 Master of Whirligigs 또는 Save the Islands! 을 
                        쉬움 또는 보통 난이도로 플레이해 패배 시 아주 쉬움 난이도 숨김이 해제되도록 한다.
                        (영구적. 단 설정 초기화 시 같이 초기화.)
                 12차 - 스커미시 모드 구현.
                        스커미시 게임은 임의의 섬 배치 (멀티플레이어 게임처럼) 환경에서 적 인공지능과 플레이하는 게임이다. 사용자가 원하는 수의 적 인공지능과 동맹 설정하여 즐길 수 있어야 한다.
                        메인 메뉴 - 캠페인 선택 시 나오는 캠페인 메뉴 내에 스커미시 (Skrimish) 추가.
                        스커미시 선택 시 별도 UI (자체 구현 필요) 로, 적 인공지능 수와 금지 유닛 (선택 사항, 최대 5개, Outpost 도 선택 가능) 선택 받아야 함.
                        적 인공지능은 개별로 난이도 (옵션에서 설정한 난이도 대신 스커미시 게임에 적용) 와 동맹 또한 이 화면에서 선택받아야 함
                        시작 및 취소 버튼이 있어야 함. 취소 선택 시 캠페인 메뉴로 돌아가야 함.
                        시작 버튼 클릭 시 로딩 후 바로 게임 시작. 섬 배치와 간헐천은 멀티플레이어 게임처럼 랜덤 배치.
                 13차 - 기타 언어 지원 (일본어 - 추후 추가 예정)
                 14차 - QuickJS 지원 (https://github.com/quickjs-ng/quickjs) 
                        - 일단 QuickJS 엔진 탑재만 하고, 어느정도까지 연동할 지는 추후 고민
                 15차 - 설정 초기화 기능 구현
                        메인 메뉴 - Option 선택 - Option 메뉴 최하단에 설정 초기화 (Reset All) 선택지 제공
                        이 선택지 클릭 시, 실제로 설정 초기화 여부를 다시 한번 확인 받아야 한다.
                        그래도 설정 초기화하기로 한 경우, options.cfg 를 비롯하여 설정과 게임 진행상황을 모두 초기화 후
                        게임을 종료한다.
                 16차 - DLSS 4.5 및 FSR 3.1 도입 검토 및 가능 시 적용 (FSR 1.0 은 기본 지원)
                        참고 자료 1 : https://github.com/NVIDIA/DLSS
                        참고 자료 2 : https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK
                        (도입이 가능하다면) 메인 메뉴 - 옵션 내에 "업스케일링 방법" 항목이 추가되어, 이 "업스케일링 방법" 선택지 내에 FSR 1.0, FSR 3.1 혹은 DLSS 중에 선택하도록 하며 FSR 3.1 (단 3.1 사용 불가 시 1.0) 을 기본값으로 한다. 업스케일링이 동작하는 해상도 (1280 초과 해상도) 에서 선택한 해상도 업스케일링 방식이 동작한다. DLSS 의 프레임 보간 기능은 사용하지 않는다. 사용이 불가능한 선택지는 아예 노출시키지 않는다. 기존 저장된 설정과 달리 지금 사용이 불가능해진 경우는 기본값 (FSR 1.0) 으로 설정을 자동으로 변경한다.
                 17차 - 이미지 업스케일링 도구 개발 (18차 작업을 위한 도구일 뿐 게임 컨텐츠는 아님)
                 18차 - 게임의 그래픽 에셋 업스케일링. 
                        게임 런타임 중 업스케일링하는 게 아닌 에셋 자체를 업스케일링해 선명한 그래픽 제공
                        업스케일링하기 전의 에셋도 포함하여 플레이어가 업스케일링된 에셋 사용여부를 선택할 수 있도록 개발 (메인 메뉴 - 옵션에서 "향상된 에셋 사용" 여부를 선택 가능하도록 개발.)
                 20차 - 개선된 컴퓨터 인공지능 개발
                        기존 구현된 컴퓨터 인공지능은, 자원 채취를 위해서는 다리 건설을 하지만, 정작 상대방의 공격을 위해서 다리를 건설하는 경우가 드묾.
                        이로 인해, 아군 인공지능 AI 방식으로 테스트를 진행해도 끝나지 않거나 아주 오랜 시간이 걸리는 문제가 있음.
                        인공지능 개선 방법을 구상 후 실제로 개선 (단 기존 인공지능도 보존)
                        어려움 이상의 난이도에서 이 개선된 인공지능을 적 인공지능으로 적용.
                        테스트 시 아군 인공지능 또한 이 개선된 인공지능 사용.
                 21차 - 새 싱글 플레이 캠페인 "Twisted Tide" 구현
                        메인 메뉴 - 캠페인 클릭 시 나오는 캠페인 창에 Twisted Tide 추가 (맨 아래에 배치, 그 바로 위에 구분선 배치)
                        Twisted Tide 캠페인에는 소속 스테이지 6개가 포함되나, 규칙은 모두 동일하다.
                            기본적으로 Twisted Tide 캠페인 스테이지들은 터렛 디펜스 룰을 가진 게임이다. 각 스테이지마다 적의 접근 경로 (다리) 와 웨이브 수, 등장하는 적 구성이 달라진다.
                            스테이지를 선택해 게임에 들어가면, 지도 상단 일정 부분이 가려지고 그 쪽으로 카메라가 가지 않는다. 그리고 지도 상단으로부터 다리가 뻗어나와 플레이어의 섬까지 연결되어 있다.
                            이 다리는 하얀색 (강화됨, 부서지지 않음) 상태로 주어진다. 다리는 플레이어의 섬까지 연결되어 있으며, 바로 그 근방에 플레이어의 신전 (레인 타입) 이 배치되어 있다.
                            플레이어의 섬에는 이미 신전 (레인 신전) 이 건설되어 있으며, 워크샾이 모든 종류별로 1기씩 건설되어 있다. (크기가 충분히 큰 섬을 선정해야 함.) 사제는 주어지지 않는다.
                            게임이 시작되면 플레이어는 스톰파워 2000 (난이도 보통 기준, 쉬움 2500 아주 쉬움 3000 어려움 1500  아주 어려움 1000) 을 받는다.
                            게임이 시작되자마자 화면 상단 중앙에 카운트다운 180초 (3분) 이 진행된다. 카운트다운이 끝나면 첫 번째 웨이브가 시작된다.
                            웨이브가 시작되면 지도 상단 가려진 부분에서 다리를 통해 적 유닛들이 플레이어의 신전을 향해 이동하기 시작한다.
                              (적 유닛은 이 게임 내에서 존재하는 이동형 유닛 그래픽을 활용하되 일부 왜곡하여 괴상하게 표현한다. 단 사제는 사용하지 않는다.)
                              (웨이브 진행 정도에 따라 등장하는 적의 종류와 수를 조절하여 난이도를 조절한다.)
                            적 유닛이 플레이어의 신전에 닿으면 적 유닛이 그자리에서 파괴되며 플레이어의 신전에 대미지를 준다. (연소 효과 필요)
                            플레이어의 신전이 파괴되면 패배 처리한다.
                            웨이브에서 등장하는 모든 적이 파괴되었다면, 화면 상단 중앙에 카운트다운 30초를 적용한다. 카운트다운이 끝나면 다음 웨이브가 시작된다.
                            이와 같이 해당 스테이지의 모든 웨이브가 끝날 때까지 반복된다. 모든 웨이브가 끝나도 살아남았다면 승리하게 된다.
                            승리 시 단순 메시지만 출력하는 게 아닌, 플레이 시간과 파괴한 적 유닛 수를 승리 메시지 창 안에 출력한다.
                            Twisted Tide 캠페인에서는 Arc Spire 의 가격이 2배로 비싸지며, Acid Barricade, Crystal Crab 는 사용할 수 없다.
                            Twisted Tide 캠페인 내에서, 플레이어는 자신이 소유한 건물형 유닛을 마우스 오른쪽 버튼으로 클릭하여 (혹은 클릭한 채로 오래 누르고 있어) 컨텍스트 메뉴를 띄운 후 해당 유닛을 업그레이드 (최대 10레벨까지, 건설 직후는 1레벨) 할 수 있다. 1레벨 업그레이드 가격은 건설가격과 동일하며 이후 1레벨 당 20%씩 복리로 비싸진다. 업그레이드 시 HP와 공격력이 20%씩 복리 증가하고, 사정거리가 10% 증가 (단리, 3레벨까지만 증가) 한다. 또한 업그레이드 완료 시 HP를 100% 회복한다. Arc Spire 는 업그레이드 시 공격력 증가량을 5% 단리로만 적용한다.
                        Twisted Tide 캠페인에는 소속 스테이지를 6개를 둔다.
                            스테이지 6개 중 1번째 스테이지는 10개의 웨이브로 구성하며, 경로 (플레이어 섬까지 연결된 다리) 를 어느정도 구불구불하지만 짧게, 난이도를 다소 쉽게 적용한다.
                            2번째 스테이지는 20개의 웨이브로 구성하며, 경로 (플레이어 섬까지 연결된 다리) 를 구불구불하며 1번째 스테이지의 2배 길이로 구성하며, 
                            난이도는 10번째 웨이브부터 다소 어려움을 느끼도록 구성한다.
                            3번째 스테이지는 40개의 웨이브로 길게 구성하며, 경로를 적당히 굽은 정도로 1번째 스테이지의 3배 길이로 구성하며, 난이도는 서서히 어려워지는 적당한 구성으로 준비한다.
                            4번째 스테이지는 30개의 웨이브로 구성하며, 경로를 2갈래로 나뉘어 (적 유닛들도 2갈래로 나뉘어 이동) 플레이어의 신전 근처에서 한 경로로 합쳐지게 구성한다. 각 경로 당 1번째 스테이지의 2배 정도의 길이로 구성한다. 난이도는 약간 쉽게 구성한다.
                            5번째 스테이지는 20개의 웨이브로 구성하며, 경로는 거의 일직선으로 1번째 스테이지 경로 길이보다 약간 짧게 구성한다. 난이도를 쉽게 구성한다. (그래도 경로가 짧아 플레이어가 이로 인해 어려움을 느낄 것이다.)
                            6번째 스테이지는 40개의 웨이브로 길게 구성하며, 경로를 4갈래로 나뉘어 (적 유닛들도 4갈래로 나뉘어 이동) 플레이어의 신전 근처에서 한 경로로 합쳐지게 구성한다. 각 경로 당 1번째 스테이지의 2배 정도의 길이로 구성한다. 난이도는 서서히 어려워지는 적당한 구성으로 준비한다.
                        메인 메뉴 - 캠페인 - Twisted Tide 클릭 시, 스테이지 선택 화면이 나타나야 한다. 기존 캠페인처럼 클리어 표시도 지원되어야 한다.
                        각 스테이지에는 적당한 이름의 스테이지 이름과 스토리가 필요하다.
                 22차 - 커스텀 맵 새 포맷 구현
                        기존 커스텀 맵 개발 시, fort 파일과 각 언어별 (.english) 파일이 생성되어
                        지도 정보는 fort 파일에, 시나리오 정보 (플레이어 및 동맹 구성, 메시지 내용 등) 는
                        각 언어별 파일에 들어가고 있다.
                        이를 대신할 새 포맷 (nsmap) 을 개발한다.
                        파일 하나에 지도 정보와 각 언어별 정보를 모두 포함한다. (이 때 중복 문제도 해결한다. 이전에는 언어별 시나리오 파일이 따로 있어서, 언어와 관계없이 공통되는 내용도 파일마다 따로 들어갔었다.)
                        파일 경로는 동일한 곳을 사용한다.
                        커스텀 맵 이름이 중복 (기존 포맷 맵과 새 포맷 맵이 같이 있는 경우) 되는 경우, 기존 포맷 쪽을 불러오지 않도록 구현한다.

             cpppj 는 Windows 10/11 대상으로 개발한다. 
             (x86-64, AMD64 플랫폼 대상으로 개발하되, ARM 플랫폼용 Windows 11 지원도 고려한다.)

  dotnetpj - C# + MonoGame 기반으로 개발. cpppj 완성 후 이를 분석하여 개발.
             dotnetpj 또한 일단은 기존 게임과 완전히 동일하게 동작하는 것을 목표로 개발 후, 요구사항을 반영한다.
             cpppj 의 3~18차 및 20~22차 목표 내용이 dotnetpj 후순위 요구사항에도 포함된다.
             리눅스 (x86-64), 맥 (애플실리콘)용 개발은 후순위이다.
             (리눅스와 맥의 경우 설정 및 캠페인, 로그 저장 경로에서 %USERPROFILE% 자리에 $HOME/.netstorm 을 대신 사용한다.)
             Vulkan 및 DirectX 12 지원 (범용성을 위해 Vulkan 우선 진행, 이후 DirectX 12 지원 추가)
             소스코드 배포판 생성 스크립트도 bat/sh로 개발하여야 한다. 이 때 소스코드 배포판 내에는 dotnetpj 빌드에 필요한 소스코드와 에셋, 문서만 포함하여야 하며, 바이너리와 기존게임 및 타 서브프로젝트 전용파일이 포함되어서는 안 된다.
             
  webpj - html + javascript 기반으로 개발. cpppj 완성 후 이를 분석하여 개발.
          dotnetpj 또한 일단은 기존 게임과 완전히 동일하게 동작하는 것을 목표로 개발 후, 요구사항을 반영한다.
          (단, 멀티플레이 기능 구현은 제외한다. 그리고 웹 환경과 맞지 않는 기능은 제외한다. 예를 들면 게임 종료, 옵션 내에서 해상도 설정이나 전체화면 모드 등.)
          웹 플랫폼 특성상 화면 내부를 1회 클릭하지 않으면 사운드 재생 등이 불가능하므로, 메인 메뉴 화면을 보이기 전 "클릭하여 시작" 화면을 도입한다.
          에셋이 필요한 경우 webpj/www 내부로 에셋을 복사해 사용한다.
          cpppj 의 4~15차 및 20차, 21차 목표 내용이 webpj 후순위 요구사항에도 포함된다. 
          (단 7차의 경우 로그를 파일로 저장하는 대신 브라우저 console 출력, 4차의 경우 WebMCP로 구현해야 하고, 5차의 경우 localStorage 를 대신 이용해야 하며, 14차는 플랫폼 자체가 JS를 지원하여 QuickJS 엔진을 쓸 이유가 없고, 8차, 9차는 webpj 작업에서 제외. 15차의 경우 게임을 종료하는 대신 게임을 사용 해제 후 다시 로딩해야 한다.)
          elecpj 와 같이 작업하여야 한다. 작업 시 elecpj 에 버그가 발생하지 않도록 유의하여야 한다.
          dotnetpj 의 18차 작업은 webpj 에는 포함되지 않는다.
          배포판 zip 생성 스크립트도 bat, sh 로 개발하여야 한다. 이 때 파일 생성 경로를 입력받아야 하는 것은 물론, 전체 / 축소 (번들 안된 js 와 debug.html 제외) 여부를 선택받아야 한다.
          커스텀 맵 (Edit) 기능은 22차 목표 전까지는 구현하지 않는다.
     23차 - webpj 용 커스텀 맵 기능
           커스텀 맵 (Edit) 기능을 넣되 로컬 파일 액세스가 불가능하므로, 사용 가능한 커스텀 맵 목록 화면은 구현하지 않는다. 메인 메뉴에서 Edit 메뉴 클릭 시, 3가지 선택지 (맵 생성, 맵 불러오기, 취소) 를 제공한다. 맵 불러오기 버튼은 실제로는 input type="file" 로 구현하여 nsmap 파일을 불러올 수 있도록 한다. (기존 fort 파일은 미지원)
           맵 생성 혹은 맵 불러오기하면, cpppj 나 dotnetpj 처럼 커스텀 맵 편집 화면으로 넘어간다. 이 화면에서 "저장"을 제외한 모든 기능을 webpj 또한 지원하여야 한다. 맵 저장 시에는 파일 다운로드 창을 띄워 새로 생성된 파일을 제공한다.
  elecpj - Electron 기반으로 개발. webpj 의 소스를 공유하여 개발한다.
           webpj 에서는 빠진 멀티플레이, 게임 종료, 해상도 설정, 전체화면 모드를 추가로 개발한다. 커스텀 맵 (Edit) 기능 또한 온전히 들어간다.
           Edit 와 멀티플레이는 cpppj 를 분석하여 개발한다. (디컴파일 소스 분석은 필요하지 않다.)
           elecpj 전용 소스와 빌드 산출물은 프로젝트 최상위 경로의 elecpj 디렉토리에 둔다.
           webpj/www 에는 elecpj 전용 코드를 두지 않으며, webpj 배포물에 elecpj 전용 코드가 포함되어서는 안 된다.
           webpj 와 같이 작업하여야 한다. 공유 소스를 수정할 때에는 webpj 와 elecpj 양쪽의 검사를 모두 통과해야 하며,
           webpj 에서 버그가 발생하거나 webpj 의 기존 동작이 바뀌지 않도록 유의하여야 한다.
           cpppj 의 4~15차 목표는 다음과 같이 적용한다.
             4차  - 로컬 MCP 는 webpj 의 WebMCP 방식을 사용한다.
                    electron-mcp-server (https://github.com/ohah/electron-mcp-server) 사용을 검토한다.
                    와이드 해상도는 cpppj 와 같다.
             5차, 7차, 9차, 15차 - cpppj 방식을 사용한다.
                   (설정, 진행 상황, 커스텀 맵, 로그는 파일로 저장하고, 15차 설정 초기화 후에는 게임을 종료한다.)
                   리눅스와 맥에서는 %USERPROFILE%\Saved Games\Netstorm 자리에 $HOME/.netstorm 을 사용한다.
                   Windows 에서는 cpppj 와 같은 경로를 사용하므로, 같은 파일 (options.cfg, 커스텀 맵 등) 은 cpppj 와 같은 형식으로 읽고 써야 한다.
             8차  - FSR 1.0 (WebGL2 등으로 셰이더 이식) 또는 이에 준하는 해상도 업스케일링을 구현한다.
                   기본값은 꺼짐이며, 옵션에서 사용 여부를 선택할 수 있어야 한다.
                   해상도 목록은 cpppj 와 같다. (실질 해상도 최대 1280 * 720 / 800 / 960 / 1024.
                   1920 * 1080, 2560 * 1440, 3840 * 2160 선택 시 실질 1280 * 720 을 업스케일링하며, 이 때 업스케일링은 자동으로 켜진다.)
                   안티앨리어싱은 후순위로 한다.
             10차 - webpj 에서 제외됐던 멀티플레이, Edit 관련 버그도 대상에 포함한다.
             14차 - webpj 의 JS 모드 API 를 그대로 사용하며, QuickJS 엔진은 사용하지 않는다.
             19차 - cpppj 의 R.exe 서버 역할을 대신할 수 있는 node.js 기반 서버 개발 (별도의 js 스크립트로, 따로 단독 실행할 수 있도록 구현)
             3, 6, 11, 12, 13차, 18차, 20차, 21차, 22차 목표 내용이 포함되며 그 외에도 webpj 에 있는 목표는 모두 포함된다.
           메인 메뉴 진입 전 "클릭하여 시작" 화면은 webpj 와 같이 유지한다.
           글꼴은 CDN 을 사용하지 않고 배포판 내 fonts 디렉토리의 파일만 사용한다. (맥은 Netstorm.app/Contents/Resources/fonts)
           멀티플레이는 TCP/IP 기반 로컬 네트워크만 구현한다.
           로컬 서버 (cpppj 의 R.exe 에 해당) 도 elecpj 안에 구현하여, 모든 대상 OS 에서 별도 실행 파일 없이 서버를 열 수 있어야 한다.
           TCP 사용이 어려운 경우 TCP 를 대체할 통신 방식을 구현한다. 이 경우에도 외부 서버 (중계, 시그널링 등) 없이 로컬 네트워크 안에서만 동작해야 하며,
           cpppj 와 dotnetpj 와의 호환성 깨짐은 감수하고 elecpj 끼리의 멀티플레이를 목표로 한다.
           Electron 의 자동 업데이트, 충돌 보고 업로드 등 외부에 접속하는 기능은 사용하지 않는다.
           렌더러와 모드 실행 환경에는 Node.js API 를 직접 노출하지 않는다.
           배포판 생성 스크립트 (Windows 는 bat, 리눅스와 맥은 sh) 를 Windows (x86-64, ARM64), 리눅스 (x86-64, ARM64), 맥 (애플실리콘) 용으로 만든다.
           스크립트의 매개변수, 저장 위치 입력, 빈 값 입력 시 취소, 압축 해제 후 바로 실행 가능 규칙은 cpppj, dotnetpj 의 배포판 스크립트 규칙과 같다.
           (맥 배포판 스크립트는 macOS 에서 실행하는 것을 전제로 하며, 공증 없이 ad-hoc 서명만 한다.)
           소스코드 배포판 생성 스크립트도 bat/sh로 개발하여야 한다. 이 때 소스코드 배포판 내에는 elecpj 빌드에 필요한 소스코드와 에셋, 문서만 포함하여야 하며, 바이너리와 기존게임 및 타 서브프로젝트 전용파일이 포함되어서는 안 된다.
           elecpj 를 실제 창으로 띄우는 시험에도 "별도 창이 뜨는 작업" 실행 확인 규칙을 적용한다.
  threepj - dotnet, monogame 기반인 것은 dotnetpj 과 동일하나, 게임을 3D로 다시 만드는 프로젝트이다.
            cpppj, wepbj 등 기존 2D 프로젝트와 그래픽의 분위기가 근접하도록 에셋을 제작한다. 유닛 개별의 특징을 최대한 살리도록 한다.
            마우스 휠 버튼은 맵 이동 대신 카메라의 보는 방향을 바꾸는 데 사용한다. 마우스 휠을 돌리는 동작은 카메라의 높이를 바꾸는 데 사용한다.
            게임 내 사정거리, 사정범위 개념은 기존 게임처럼 x, y 좌표로만 따진다. 다음 공격 차례 선정, 공격 경로 중간에 방어형 유닛이 배치됨에 따라 발생하는 공격 차례 변경 또한 x, y 좌표로만 따진다. 썬 바리케이트, 에이시드 바리케이트, 아크 스파이어와 같이 2개 이상의 유닛이 일직선으로 배열되어 발생하는 방어선 또한 x, y 좌표로만 따지고 z 좌표 범위는 무제한으로 친다. (단 썬 바리케이트의 그래픽상 방어막 표시는 두 유닛 간의 선으로 표현한다.)
            게임에 등장하는 방어형 유닛의, 점유중인 땅/섬 공간 뿐만 아니라 유닛의 화면상의 높이까지 방어 범위에 포함하는 특징은 threepj 에는 적용하지 않는다.
            사운드는 기존 게임의 것을 그대로 사용한다.
            Vulkan API 를 사용한다. FSR 3.1 및 DLSS 4 를 지원한다.
  moddev - 모드 개발 문서 세트 (게임 개발 서브프로젝트가 아니다.)
           모드 개발 문서는 한국어, 영어, 일본어 3개 언어를 지원해야 하며, md판과 html판을 각각 준비한다. (html판의 경우 css, 이미지 등의 에셋 포함 가능)
           또한, 튜토리얼 문서 (여러 예제를 단계별로 따라서 구현하는 방식을 안내) 와 API 문서를 따로 준비한다.
           각 서브프로젝트 (cpppj, dotnetpj, webpj, elecpj) 별로 다르게 구현해야 하는 사항을 특히 주의한다.
           dotnetpj, elecpj 배포판 빌드 시 포함되어야 한다.
  helps  - 게임 도움말 문서 세트 (게임 개발 서브프로젝트가 아니다.)
           게임 도움말 문서는 한국어, 영어, 일본어 3개 언어를 지원해야 하며, html판으로 준비한다. (html판의 경우 css, 이미지 등의 에셋 포함 가능)
           일반 사용자 등을 대상으로 게임 소개와 플레이 방법을 친절히 안내하는 것이 목적이며,
           게임 내 등장하는 유닛들의 상세한 소개를 이미지를 포함하여 소개하는 내용도 포함된다.
           배포판 빌드 시 포함되지 않는다.
* cpppj, dotnetpj, elecpj 모두, Windows 용 게임 실행 파일의 이름은 Netstorm.exe 로 생성되어야 한다.
  게임 실행 파일의 아이콘 또한 기존 게임의 실행 파일 아이콘과 동일하여야 한다.
* 기존 게임 실행 파일의 아이콘이 webpj 및 elecpj 의 favicon 으로 탑재되어야 한다.
* 멀티플레이어의 로컬 서버 접속 기능을 제외한, 외부 도메인이나 IP 에 접속하는 기능 (클라이언트 유효성 검사 기능 등) 은 모두 찾아 따로 문서화하여야 하며,
  특히 클라이언트 유효성 검사 기능은 비활성화하여야 한다. (해당 서버 도메인이 서비스 종료하였기 때문에 의미가 없어졌다.)
* cpppj, dotnetpj 의 경우 Netstorm.exe 외 실행파일에 대해서는 그 실행 파일에 대한 사용법을 별도로 문서화하여야 한다.
* 새 버전 (cpppj, dotnetpj, webpj, elecpj) 모두 버전 표기는 11.01 으로 한다. 
  메인 메뉴에서 Credits 메뉴 클릭 시, NetStorm Credits 목록에서 항목이 3개 (기존 : 2개) 가 나와야 하며,
  새로 추가되는 항목은 "Netstorm 11.01 Patch Credits" 으로 한다.
  해당 항목 선택 시 다른 Credits 메시지 창과 동일한 Credits 메시지 창이 나오되, 
  제목은 "NetStorm 11.01 Patch Credits" 으로 하고, 내용에는 HJOW 개발, AI 사용에 대한 내용을 기재한다.
  11.01 카피라이트는 Copyright 2026 HJOW 로 표기한다.
* 프롬프트의 응답과, 새로 만드는 코드의 주석은 한국어로 작성하며, 새로 만드는 문서와 코드들은 UTF-8 인코딩을 사용해야 한다.
* 한국어를 위한 글꼴이 필요한 경우 fonts 경로상에 있는 Galmuri 11 글꼴을 사용한다. 한국어를 지원하는 비트맵 글꼴이다.
  일본어 및 기타 언어를 위한 글꼴을 위해 fonts 경로에 다른 글꼴도 넣었다.
  글꼴 파일은 게임 실행 파일에 내장되서는 안 되고, 배포판 내 별도 디렉토리에 위치해야 한다. 
  (게임 실행 파일과 동일 경로 내 fonts 디렉토리를 두어 그 안에 글꼴 파일들을 배치하여 사용하도록 한다. 단 webpj 의 경우 Google Fonts CDN 을 대신 이용하여야 한다. elecpj 의 경우 fonts 디렉토리 내에 있는 웹폰트를 사용한다.)
* 새로 만드는 코드 내 네임스페이스, 상수, 함수, 구조체, 클래스, 멤버함수, 멤버변수, 반복문에는 모두 주석으로 설명이 달려야 한다.
  이 때, 주석은 한국어로 작성하며, 해당 네임스페이스, 상수, 함수, 클래스, 멤버함수, 반복문의 설명과 사용법이 주 내용이 되어야 하고, 이 것이 언제 및 왜 추가/수정됐는지 대한 내용은 주 내용 뒤에 들어가야 한다. 이 사항은 cpppj, dotnetpj, webpj, elecpj 모두 해당된다.
* 작업 전, 해당 문서
       cpppj 및 공통 부분 - LEFT_JOBS.md
       dotnetpj - LEFT_JOBS.dotnetpj.md
       webpj / elecpj - LEFT_JOBS.webpj.md
       threepj - LEFT_JOBS.threepj.md
  를 읽어 인수인계 사항이 있는지 확인한다.
* 작업 도중 중단 요청이 있었거나, 인수인계 자료를 작성하라는 요구가 들어온 경우 
  cpppj 및 공통 사항 - LEFT_JOBS.md 에 작성한다.
  dotnetpj - LEFT_JOBS.dotnetpj.md 에 작성한다.
  webpj / elecpj - LEFT_JOBS.webpj.md 에 작성한다.
  threepj - LEFT_JOBS.threepj.md 에 작성한다.
* 사용자가 LEFT_JOBS.md , LEFT_JOBS.dotnetpj.md, LEFT_JOBS.webpj.md, LEFT_JOBS.threepj.md 문서 정리를 요청한 경우, 다음 사항은 반드시 진행해야 한다.
  1. 이미 만료된 내용은 old 문서 ( 예: LEFT_JOBS.dotnetpj.md 의 old 문서는 LEFT_JOBS.dotnetpj.old.md ) 로 옮긴다.
     자세히 쓸 필요가 없어진 내용도 old 문서로 상세 내용을 옮긴 뒤 원 문서에는 요약만 남긴다.
  2. 이미 완료되었으나 문서 상에서 아직 완료로 표시 안된 사항이 있는지 점검해 필요 시 수정한다.
  3. 해당 작업 단위가 너무 큰 경우 세부 단위로 분할한다.
* cpppj 및 dotnetpj 모두 각각, 배포판 압축파일 생성용 스크립트 (bat 혹은 ps1으로 작성) 를 만들어야 한다.
  이 스크립트 실행 시 매개변수 입력이 안된 경우, 사용자에게 배포판 압축파일 저장 위치 (파일명 포함) 를 입력 받는다. (매개변수 입력된 경우, 매개변수 값을 배포판 압축파일 저장 위치로 사용한다.)
  빈 값 입력 시 취소로 간주하여 종료한다.
  실제 저장위치 입력 시, 해당 위치 및 파일명으로 압축 파일을 생성해야 하는데,
  이 압축파일 안에는 실제 게임 실행파일은 물론, 실행에 필요한 에셋 파일들이 모두 포함되어야 한다.
  이 압축파일을 그대로 다른 사용자에게 배포했을 때 다른 사용자가 압축 해제 후 게임을 실행할 수 있어야 한다. (단 닷넷 런타임은 각 사용자가 따로, 미리 설치한다고 가정한다.)
* 작업 완료 후, LEFT_JOBS.md / LEFT_JOBS.dotnetpj.md / LEFT_JOBS.webpj.md / LEFT_JOBS.threepj.md 에서 해당 작업 완료 항목을 제거하거나 작업 완료했음을 명시한다.
* 프로젝트 진행상황 요약을 요청받은 경우, cpppj 와 dotnetpj, webpj, elecpj 프로젝트를 각각, 게임 실행 및 플레이 가능여부와, 기존 게임과의 유사성 (동일성) 두 가지 기준으로 평가하여
  어느 정도까지 진행되었는지를 응답한다.
* 이 문서 (AGENTS.md) 는 절대 수정하지 않는다. 수정이 필요한 경우 개발자(사용자) 에게 요청한다.
* 프로젝트 루트 경로 상의 README.md 의 "개요" 단락 내용도 절대 수정하지 않는다. 단 README.en.md 의 "Overview" 단락의 경우 README.md 의 "개요" 단락 내용을 번역해야 하므로 수정이 가능하다.
* 기존 게임 (originals 디렉토리 및 그 하위의 모든 파일, originalCD 디렉토리 및 그 하위의 모든 파일) 파일 또한 절대 수정 및 삭제하지 않는다.
  해당 디렉토리 내에 파일 생성은 가능하다.
  options.cfg 와 fullScreenStateFile.dat 는 수정, 삭제 가능하다. (기존 게임 구동 시 자동 생성되거나, 옵션 설정 변경 시 수정되는 파일)
  수정,삭제가 필요한 경우 사용자(개발자) 에게 요청한다.
  사용자(개발자)가 명시적으로 해당 디렉토리 내 파일 수정/삭제를 허용한다고 한 경우 또한 예외적으로 작업이 가능하다.
* 원본 게임 자동 탐험 프로그램(analyzeManager)을 이용하면서 실제 게임 구동이 필요하거나 작업 중 별도 창이 뜨는 작업 시, 
  실행 전에 개발자(사용자)에게 실행 목적과 필요성을 설명하고 명시적인 확인을 받은 후 진행해야 한다.
  이 규칙은 CLI/MCP의 start_session, mcp_smoke.py --live, 테스트를 위한 원본 또는 복사본 직접 실행에 모두 적용한다.
  일반적인 작업 진행 지시나 이전 실행 이력만으로는 새로운 게임 실행이 허용되었다고 간주해서는 안 된다.
  게임을 구동하지 않는 빌드, 정적 분석, 단위 테스트, MCP 프로토콜 검사는 이 실행 확인 대상에 포함하지 않는다.
  실제 게임 구동이 허용된 경우 해당 작업단계 완료까지 허용 상태를 유지한다.
  위 규칙은 특정 시스템에서는 예외를 적용한다.
  - 다음 IP주소 및 호스트명에 해당하는 시스템에서는 개발자(사용자) 에게 실제 게임 구동 확인을 받지 않아도 되며, 별도 창이 뜨는 작업도 확인 없이 가능하다.
    시스템 1 - IP : 10.0.0.15     HOSTNAME : vm-debian-codex
    시스템 2 - IP : 10.0.0.17     HOSTNAME : VM-W11-Codex
    시스템 3 - IP : 192.168.0.94  HOSTNAME : HJOW-Athlon
  - 사용자(개발자)가, 기존 게임 수동 컨트롤 방식 혹은 기존 게임 플레이 녹화 분석 방식으로 분석 진행을 직접 요청한 경우 
    해당 작업 단계에서는 실제 게임 구동 확인을 받지 않아도 된다.
* cpppj 작업 및 기존 게임 디컴파일 소스 분석이 필요한 경우, LEFT_JOBS.md 문서를 참고하여, 마지막 디컴파일한 PC 호스트명을 확인해 현재의 PC가 맞는지 확인한다. 맞지 않으면 디컴파일을 다시 진행한 후 작업해야 한다.
  (dotnetpj, webpj, elecpj 의 경우 디컴파일 소스 분석이 필요하지 않다.)
* 디컴파일 소스 변경 시 작업 내역 문서 및 LEFT_JOBS.md 에 마지막 디컴파일을 수행한 PC 호스트명을 명시/갱신하여야 한다.
* git 히스토리를 읽거나 원격 저장소에서 pull 하는 건 가능하나, 원격 저장소에 push 해서는 안 된다.
* 작업 단위가 하나 완료되면 인수인계 문서 작성을 완료한 후 git 에 커밋을 수행한다.
  커밋 메시지는 YYYYMMDD-NN PJ MSG 형식으로 작성한다. 
  YYYYMMDD 에는 커밋한 날짜를 넣고, NN 자리에는 번호를 넣는다.
  PJ 자리에는 해당 프로젝트 코드 (dotnetpj 의 경우 DN, cpppj 의 경우 CP, webpj 혹은 elecpj 의 경우 WB, threepj 의 경우 TP, 모두 해당하지 않거나 공통사항인 경우 CM 으로 입력한다.)
  MSG 자리에는 1줄로 요약된 작업 내용을 넣는다.
  (예: 20261014-01 실제 지형과 섬 목록 및 썬 디스크 애니메이션과 신전 룬 복원 검증)
* 게임 내 건물과 유닛의 이름을 한국어로 표현할 때, 사제 (Priest) 와 신전 (Temple), 다리 (Bridge), 발사기 (Thrower), 간헐천 (Geyser), 제단 (Altar), Residence (거주 구역), Empty (고갈된) 은 번역을 해도 되나
  그 외의 경우는 영어 발음을 한국어로 표현 (예: Workshop --> 워크샾, Generator --> 제네레이터) 한다.
  (이유가 있는데, 예를 들면 판타지 세계관에서 Generator 를 제네레이터로 번역하면 "발전"의 "전" 글자가 전기를 뜻하므로, 이 세계관에서는 맞지 않는 의미가 된다.)
  발음 표현이 모호한 경우는 다음과 같이 정한다.
  - Whirlibase   : 훨리베이스
  - Whirligig    : 훨리기그
  - Vander Tower : 반더 타워
* 배포판을 만들어 테스트 시 dist 디렉토리에 생성한다.
* 도움말과 게임 내 팁 내용에서 NetstormHQ 관련 내용은 삭제하여야 한다. 
  (NetstormHQ 홈페이지와 도메인이 없어져 접속이 불가능)
  기술지원 관련 도움말 내용에서는 https://github.com/HJOW/NetstormReborn 주소를 안내한다.

  