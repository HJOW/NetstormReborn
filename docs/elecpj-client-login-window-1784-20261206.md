# E1784 일반 로그인 실제 HTML 진행 창

2026-12-06, `EL-9e1c2d2b2b2a` 완료. 상위 b2b2는 완료하지 않는다. 일반 전투 준비 API의 안내·타이머·섬 생성 본문을 실제 Client Gump에 연결했다. 중단 명령 소비, 완료 HUD/입력·표시, 메뉴 Start 자동 소비는 b2b2b에 남는다.

## 근거와 구현

CPP `RawMenuHtml.inc`(마지막 변경 `4edec13c531303dc1c51d3a91e33bf1cf7022f60`), `RawMenuLoading.inc`(`aba685cf9dd1b061061bfb02f46c06a89d4b42fa`), `UberGump.cpp`(`d46d19343b6a1a0138f8dcfd700a2e707c997c7a`)의 10.78 경로를 읽었다. `RawMenuControls.cpp`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)의 닫힘 경계도 대조했다. 기존 웹의 원문 HTML 부모·Fit·Metadata·Factory·cf570와 글자/돌 버튼/모달·Gump 수명 처리기를 그대로 사용하며 CPP나 frozen fixture를 수정하지 않았다.

- `ClientLoginWindow`는 새 HUD의 같은 글자·버퍼·팔레트와 `HtmlWindowGumpNode`를 사용한다. 기본 생성자가 발급한 serial을 현재 등록표에서 조회하며, 삭제 예약 노드는 재사용하지 않는다. 부모·본문·돌 버튼·스크롤 자식을 실제 트리에 부착하고 현재 픽셀 출력기를 연결했다.
- cf570의 신규 생성 뒤 다시 갱신, 기존 transient 갱신, 메타 처리 뒤 같은 버퍼 재조회와 updateDepth 증가/감소를 보존한다. 일반 닫기는 Kill만 예약하며, Login 서비스의 CloseMissionLoading/CloseHtmlSerial은 Kill 뒤 각 transientSerial/loginProgressSerial도0으로 지운다. 다른 serial은 보존한다. 원래 Cleanup 위치에서 인스턴스 감소·OnExit 큐·기본 소멸/한 번의 scalar 반납을 수행한다. 생성 실패의 미부착 자식도 최종 반납한다.
- CPP `DialogScriptCode`와 같은 앞단 고정 이름→송금→Fort→Mission→Knowledge→일반 표 순서를 사용한다. Cancel/LeaveBattle는 실제 `0x020000c5`, Start는 `0x020000f5`다. 같은 40칸 입력 큐와 기존 문자열 고리로 예약한다. 원문 메타의 문자열 인자에 포함된 LF를 임의로 지우지 않는다.
- HTML은 두 번 파싱하고 현재 설정 치환·조건·그림 호환·배경 전역·스크립트 명령을 연결했다. 표시 경계에서만 원문 BYTE와 Unicode를 변환한다. `ClientScrollingText.fitHeight`는 같은 실제 다중 줄 처리기의 높이 계산만 공개한다.
- 일반 준비 부모는 앞단 정리 뒤 새 HUD를 빌려 창 소유자를 만든다. Session 진행·타이머·현재 loginProgressSerial·프레임 벽시각·Creating Islands를 같은 창에 연결하고, State8 외부 진행도 같은 owner로 보낸다. Editor owner는 World/Root보다 먼저 창을 반납한다.

일반 접속 본문에서 사용하지 않는 링크·목록/입력/Zsend 전용 HTML 조립은 여기서 구현 완료로 합산하지 않는다. 선택 시 미연결 오류가 드러나며, 실제 부분 창을 성공으로 바꾸거나 Ready/known을 직접 쓰지 않는다. 미션/웹의 기존 TellWindow 경로는 유지한다.

## 검증

별도 게임 창이나 Run 루프를 실행하지 않았다. 실제 App/Client·글꼴·Gump·픽셀 처리기, 실제 main MessagePort/TCP·보호 사용자 임시 파일을 사용했다.

- 새 집중5: serial/모달/본문·버튼 교체·지연 반납/재생성, 실제 Start/OnExit/Timeout 큐, 한국어 BYTE/긴 본문 줄바꿈/픽셀 출력, 선택된 미연결 메타의 부분 실패 반납, 실제 로그인 서비스의 프레임 벽시각/serial.
- 제품 준비3: 실제 대기실의 소유 Zone/next7·State7/8/전송·새 World, 실제 OS listener bind 실패의 부분 상태/반납, next7 없는 거부. 기존 검사를 확장해 같은 실제 HTML 인스턴스/serial·Canvas 진행 창 대체와 종료 뒤 인스턴스0도 확인했다.
- 최종 serial 보완 뒤 Node26 관련31/31(집중8 포함,19.691411초), Node22 v22.23.5 집중8/8(8.4566254초). 웹 HTML/Fit/Metadata/Factory·본문/글자/Gump85/85(8.6090394초)와 양쪽 lint 통과.
- 정기 웹 전체는 Node26 v26.13.0에서7,177/7,177(414.7717362초), Node22 v22.23.5에서7,177/7,177(515.8075494초) 통과. 두 회귀는 순차 실행했으며 실패·취소·건너뜀·todo0이다. 현재 설치된22계열은 v22.23.5다.
- Electron 대응표212행(분류/상태 수 유지)·공유 경계57파일·직접 throw29곳/15파일, 웹 번들 신선도1/1(61.3592526초) 통과. Electron 전체는 E1783 정기 차수를 유지하며 다음은 E1786이다.
- 양쪽 운영 번들/호스트 빌드 통과. 웹 번들5,928,378BYTE는 Git에 포함하고 Electron 번들6,840,525BYTE는 기존 제외 규칙을 유지한다. 새 공유 메서드는 기존 계산기의 공개 위임이며 웹의 호출/프레임 경로를 바꾸지 않았다. 새 GUI/고정 시각 실행은 없고 최신 E1774 결과를 유지한다.

시험 초기에는 HUD 글자/버퍼 준비 전 호출을 정상처럼 취급하지 않아 실패했다. 실제 제품 HUD 생성 이후의 시험 장면으로 교정했다. 잘못된 OnExit 메타 형식, 삭제 후 null 계약, 원문 인자의 LF와 실제 GumpPixelTarget 계약도 제품 의미에 맞게 시험을 교정했다. 추가 소스 재검토에서 CPP RawMenuControls.cpp:793/796의 Kill 뒤 serial0 쓰기도 보완했다. 실행기를 성공 대체로 바꾸지 않았다.

## 남은 범위

b2b2b에서 접속 대기 중 실제 입력 프레임의 Cancel/Start 소비, Native 중단 상태/저장 삭제, 실제 로그인 Poll9/10과 완료 HUD/입력/표시와 대기 중 실제 화면 합성, 메뉴 Poll 자동 Start를 연결한다. 새 창의 버튼 큐 시험은 실제 메뉴 Start/전투 완주를 뜻하지 않는다. 개발/배포 두 앱 Start·왕복은 c3/e에서 확인하며 공격/포획·희생·승리는 사용자 허용 범위를 유지한다. e2c/3 저장 관찰/복구·메타 기본표도 남는다.
