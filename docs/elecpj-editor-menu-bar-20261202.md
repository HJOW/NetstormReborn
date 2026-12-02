# 원본 편집 Game/Edit 메뉴막대 — WB04-E1590

cpppj RawGameMenus.cpp(9f11e3f597c65d226eda443b4d88e40178bafb13)의 Editor Game/Edit 본문을 `EditorGameMenus`로 연결한다. Game은 Test Battle/Main Menu/승급 금지와 현재 Battle·메타 관문/Quit 순서를, Edit는 Save as 인자1·Add Island·다리 Cracked0/Normal1/Hard2 하위 순서를 보존한다. View/Options/Players와 가로 메뉴/원문 검산은 기존 공통 부모를 사용한다. 실제 현재 denyAscend 상자를 빌리며 모드 값을 합성하지 않는다.

같은 ClientGameMenuBar 작성기에 선택적 호스트 부모와 실제 Editor 비트를 연결했다. 기본 웹의 Editor/Cheat는0과 기존 부모를 유지한다. Electron 전용 구현은 elecpj에만 있다. 실제 연결된 Save as와 Quit만 편집 행에서 활성화하고, 미연결 Test Battle/Main Menu/섬·다리·시나리오는 아직 실행하지 않는다. 일반 View/Options의 기존 가용성은 유지한다.

메뉴가 World 입력 처리 중 예약한 NewFort도 같은 루프에서 실행해야 하므로, 공유 입력 루프에는 선택적 명령 실행 함수 경계를 추가했다. 현재 사건을 먼저 꺼낸 뒤 선택한 실제 부모를 실행하며 이벤트를 재예약하지 않는다. 같은 Name UI는 World 전 프레임과 실제 월드 명령 두 경계를 지원한다. 기본 웹은 선택 함수가 없어 기존 Guide/Gump/World 입력을 유지한다.

원본 PE `cpppj/tests/fixtures/game-menus-x86.tsv`의 지원 Editor Game/Edit216관측 전체가 토큰·문자열/숫자 인자·번역/행/하위/꺼내기 trace와 일치했다. LAN 이탈을 선택한 분기는 외부 부모 미연결 오류로 명시하며 원문 접두를 남긴다. 공통 RawGameMenuBar 원본510관측과 같은 실제 앱/보호 IPC 메뉴막대/Native NewFort 처리 포함 관련23/23(47.779초, `elecpj/out/e1590-menus-final.log`)을 통과했다. 현재 Game/Edit/View/Options/About와 저장/섬/다리 하위, 메뉴 명령의 월드 입력 소비·실제 이름 창/취소도 검사했다.

양쪽lint를 통과했다. 양쪽 운영 renderer/host 빌드와 Node22 관련23/23(128.950초, `e1590-node22-focused.log`)도 통과했다. Chromium 웹 기본 ESC/화면 메뉴와 Tutorial1 L2는2/2(42.7초, `extracted/webpj-e1590-l2-menu.log`)다. 웹 번들5,909,683바이트·Electron6,081,225바이트다.

실제 Electron 창(`HJOW-Athlon`, 실행 확인 예외)은 `elecpj/out/e1590-live-menus/report.json`에 기록했다. 실제 목록 TEST01 선택→화면 메뉴 버튼→Edit→Save as... 마우스 선택→실제 이름 창/키 입력→LiveSavedCopy 저장/대기→저장본 재열기/대기다. 편집 메뉴·다리 하위 구성과 활성 Save as를 화면으로 확인했다. 세 단계 editor1·loaded/worldBound true·프레임348/532/607이며 저장 직후 같은 World·재열기 뒤 새 World다. 페이지/console오류0·renderer요청367·외부HTTP0·process/require 비노출이다. 최초 Save as 선택은 명령 직접 호출로 대체하지 않았다. 재열기의 ReadFort 호출은 E1589와 같은 제품 경계를 사용한다.

최종 Electron 전체310/310(172.763초, `elecpj/out/e1590-electron-tests.log`)을 통과했다. 편집 종료/State3·Test Battle·섬/다리 행동·Scenario UI는 후속이다.
