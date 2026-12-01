# 실제 앱 편집 UI·입력·커서·HUD 연결 — WB04-E1583

`makeNetstormEditorUi`가 실제 Netstorm 앱에 게시된 같은 World의 checkpoint를 최종 UI 부모에 연결한다. 기존 Native Gump·입력 큐·생산 HUD를 사용하며 선택/운반 입력, 커서 효과·표시 글꼴, 팔레트·카메라 후처리를 같은 실제 Session에 구성한다. 미션 Login/Guide 준비 상태를 만들어 넣지 않는다.

공유 `withCampaignUiInstallation`은 정상 설치된 World/Pool/현재 Session을 확인한 뒤 동기 callback과 후처리 동안만 커서·선택/운반 입력 구성을 허용한다. `loaded`와 프레임 관문은 열지 않는다. 중첩·비동기 반환을 거부하고 예외/정상 반환 뒤 권한을 반납한다. UI 준비 뒤 실제 `RawLocalMissionState` 공통 ret의 36DWORD 증빙을 확인하고 기존 최종 수신 등록·loaded 공개를 실행한다. 이후 실제 생산 유지/HUD·미니맵과 GameMenuButton을 연결한다.

E1580의 중복 `installationReady()`는 제거하고 이미 존재하는 Session `loaded` getter를 사용한다. 보통 캠페인 경로는 기존 관문을 유지한다. E1582 실제 앱/보호 IPC 설치 장면은 재사용 support로 분리했다.

신규3건은 실제 기존 TEST01·신규 맵의 checkpoint부터 최종 UI/State 공개·실제 앱 전체 반납까지 검사한다. UI 중단·중첩·비동기/다음 job의 접근 거부도 확인한다. DOM 경계는 실제 GameMenuButton의 부착/속성/반납만 관측하는 장치를 사용한다. 실제 앱의 World·입력·Gump·커서·생산 계산은 기존 본문을 실행한다. 실제 창/DOM 플레이를 실행한 결과로 세지 않는다.

Node26 신규3/3(12.349초, `elecpj/out/e1583-ui-first.log`)과 관련7/7(10.817초, `e1583-scope-first.log`), Node22 관련16/16(40.264초, `e1583-node22-focused.log`)이 통과했다. Electron 전체285/285(159.492초, `e1583-electron-tests.log`)·양쪽 lint/빌드·Electron 대응표210행/경계57파일도 통과했다. 실패/취소/미실행0이다. 운영 웹 번들5,908,613BYTE·Electron 번들5,928,789BYTE다. 웹 정기 전체는 다음E1584 Node26→Node22에서 실행한다.

제품 목록 명령·Native State 프레임 드라이버·편집 전용 입력/섬/다리와 질문 UI/재접속·Guide 미션 요청은 후속이다. 이 단위를 제품 편집 기능 전체 완료로 표시하지 않는다.
