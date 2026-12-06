# E1786 일반 접속 대기의 Canvas 합성과 원시 입력

2026-12-06, `EL-9e1c2d2b2b2b2a` 완료. 일반 명령 소비·중단/복귀·메뉴 Start 자동 소비는 b2b2b2b에 남는다. E1784의 실제 HTML을 기존 메뉴 Canvas에 표시하고 실제 돌 버튼의 raw 입력과 Gump Cleanup/Idle을 연결했다.

## 연결

기존 `GumpCollection`·원문 CRT DrawSort·GumpDraw/PixelTarget·HTML Fit/Move·버튼/입력 큐를 사용했다. 별도 버튼/본문/좌표 모형을 만들지 않는다. `ClientLoginWindowPresenter`는 기존 MainMenu의 표시·모달 인터페이스를 실제 Native HTML owner에 연결하는 호스트 어댑터다. CPP 원문 몸체/frozen fixture는 바꾸지 않았다.

- 같은 현재 트리의 Native UI16BYTE 항목을 원래 순서로 수집하고 signed 깊이·float32 x/y·동률 교환을 보존하는 기존 정렬기로 정렬한다. 같은 실제 클립/픽셀 장치로 각 가상 Draw를 호출한다. 기존 메뉴 배경 위에 합성하며 메뉴 뒤 버튼의 누름은 막는다.
- MCP/검사의 controlPoint도 실제 Native 돌 버튼 라벨·현재 경계를 읽는다. DOM 누름/뗌은 같은40칸 raw 큐에 넣고 Native DOM 예약 경로가 활성화됐으면 중복하지 않는다. 실제 Gump가 만든 Cancel/Start 명령 머리는 후속 일반 상태 부모에 남긴다.
- 초기 cf570이 끝낸 배치를 다시 실행하지 않는다. 화면/지도 영역이 바뀔 때만 같은 Native Move(Push→가상 Attach)로 Fit/중앙 배치를 요청한다. serial/HTML 인스턴스는 유지한다.
- 접속 대기 중 World 입력기/Kernel을 열지 않고 실제 Gump의 원시 입력만 전달한다. Gump Cleanup/Idle은 공유 프레임의 원래 위치에서 수행하며, 창 반납 때 자기 메뉴 슬롯만 제거한다. 웹의 미주입 기본 경로는 그대로다.

## 검증

Node 장면은 실제 제품 App/World/보호 파일/MessagePort/main TCP·대기실 요청과 실제 Native HTML/메뉴·픽셀·입력을 사용한다. GUI Run 루프·Player/Ready/상태 성공 값을 대신 쓰지 않았다.

- 새 집중2/2(4.5526314초): 실제 메뉴 합성/Cancel 좌표와 raw→Gump→같은 LeaveBattle3 예약, 상태 블록 불변·명령 보류·원래 Idle에서 HTML 반납, 메뉴 뒤 버튼 차단,1024×768/1280×720/1280×800 Native 재배치·픽셀/같은 serial.
- 기존 창/제품 Ready·실제 저장/정상 종료 포함 관련 Electron98/98(32.1506554초), 웹 비동기 프레임/Gump 수집/CRT 정렬/메뉴/마우스52/52(4.3089697초), 양쪽 lint 통과.
- 최초 resize는 연결된 창을 Push 없이 다시 Attach하여 순환 링크 검사가 거부했다. 원문 Move를 사용해 교정했으며 순환 검사를 약화하지 않았다.
- Node22 v22.23.5 집중12/12(16.9407463초) 통과. 양쪽 운영/호스트 빌드 성공. 웹 번들5,928,584BYTE(Git 추적), Electron6,846,219BYTE(Git 제외). 정기 Electron 전체1,484/1,484(407.932333초)도 실패·취소·건너뜀·todo0으로 통과했다. 다음 Electron 전체는 E1789, 웹 Node26/22는 E1788/1792다. Chromium 고정 시각4/4(1.9분)도 통과했다. 세 화면비0픽셀·90/130프레임 덤프 허용 밖 차이0이다. 실제 AudioContext의 표준 none sink만 선택했으며 청취 검증으로 합산하지 않는다. 웹 번들 신선도1/1(68.29084초)도 통과했다. 대응표212행 원천 일치·경계57파일/직접 throw29곳·15파일을 유지한다.

## 남은 범위

현재 Cancel/Start는 실제 Native Gump에서 같은 큐에 예약되며 게임 상태를 성공처럼 직접 바꾸지 않는다. b2b2b2b에서 일반 명령 소비·Native 중단/저장 삭제·State6 복귀/다음 시작의 전송 반납, 실제 메뉴 Poll의 Start 자동 소비와 destination7의 Promise 보존을 연결한다. UI/제품 두 앱 Start·왕복과 CPP의 대기 화면 실물 비교는 c3/e에서 마감한다. LAN 모드/메타·checkpoint 관찰/복구도 후속 범위다. 공격/포획·희생·승리는 사용자 제한을 유지한다.
