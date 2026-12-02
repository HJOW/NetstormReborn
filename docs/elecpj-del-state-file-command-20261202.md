# DelStateFile 제품 입력 — WB04-E1594

cpppj `UberGump.cpp`(44e79e4dcee7f1ccf80dd601468a740628e3255d)의 일반 입력020000ac 분기를 같은 실제 앱의 입력 큐에 연결했다. `saved-state-delete-command.js`는 수정 비트 제거·뗌 소비·누름의 실제 삭제만 선택하고 삭제 반환값을 원문처럼 무시한다. 다음 State 요청·World 생성/반납을 추가하지 않는다.

실제 대화 명령 진입점의 DelStateFile은 즉시 파일을 지우지 않고 같은40칸 큐에 예약한다. 메뉴는 World가 없으므로 입력 단계에서 큐 머리의 삭제 사건만 처리한다. 다른 사건 앞을 추월하지 않고 DOM 모드 패널/Native 이름 모달 우선을 지킨다. 뗌은 파일 owner/사용자 경로를 선택하기 전에 소비한다. 편집 World에서는 기존 입력 루프가 먼저 꺼낸 사건을 Guide/Tutorial·Gump에 전달한 뒤 실제 삭제 부모를 선택한다.

장기 NetstormEditorState의 실행 메서드는 E1593의 같은 Client RawFileName 고리/고정 SavedStateFile 장치를 사용한다. 최초 메뉴에서 명령을 받아도 Native 상태 블록을 초기화하거나 가짜 Session/World를 만들지 않는다. 그 뒤 ReadFort도 같은 owner/고리를 재사용한다.

Node26 집중2/2(12.577초, `elecpj/out/e1594-focused-verified.log`)에서 실제 app/IPC·World 없는 큐 예약/파일 지연·앞선 사건/모드 패널·뗌/누락 장치·파일 부재·Native 이름 모달 우선과 실제 편집 World의 입력 처리를 확인했다. 두 경로 모두 Native 다섯 블록은 그대로이며 편집 World·loaded·팔레트·현재 Fort 이름도 그대로다.

최근 저장 질문의 번역/서식/실제 창과 Yes 재접속은 후속이다. 이 단위는 No가 사용할 제품 명령을 연결한 것이며 질문 UI·재접속 전체 완료를 뜻하지 않는다.

최종 Electron 전체320/320(250.515초, `elecpj/out/e1594-electron-tests.log`)·Node22 관련26/26(216.108초, `elecpj/out/e1594-node22-focused.log`)을 통과했다. lint·renderer/host 빌드, 대응표210행/경계57파일·직접throw29곳/15파일과 웹 분리2/2(5.455초, `extracted/webpj-e1594-separation.log`)도 통과했다. 웹 소스/번들은 그대로5,910,539바이트이고 Electron 번들은6,092,693바이트다. 정기 웹 전체는 E1592 Node26/22 각7,121건이며 다음 정기는E1596/E1600이다.

실제 창은 `elecpj/out/e1594-live-command/report.json`이다. HJOW-Athlon 예외를 적용하고 별도 UserData만 썼다. E1593의 실제 제한 API 반환0/-1/-1/0·readonly/주변 파일 보존을 재확인한 뒤 Canvas 클릭으로 메뉴에 들어갔다. 실제 대화 명령 진입점 `_runDialogCommand`에 DelStateFile을 전달했고 같은 호출 안에서는 명령020000ac가 큐 머리에 있으며 파일이 존재했다. 다음 자연 프레임이 삭제한 뒤 Native 다섯 블록 전체가 같고 World/Guide가 없으며 phase0·next0도 그대로였다. 원래 웹 초기 메뉴의 phase0을3/4로 가장하지 않는다. 이 단계는 No 질문 단추를 누른 시험이 아니다. 실제 질문 UI는 후속이다. 메뉴/환영 화면을 육안 확인했으며 페이지/console오류0·요청98·외부HTTP0·process/require 비노출이다.
