# 시나리오 공통 입력 모달(E1623, EL-8e3a)

## 구현과 범위

cpppj `SaveFortNameDialog::ShowScenarioInput`와 `RawMenuControls::ShowScenarioInputDialog`/같은 파생 Handle의 `68a9545e25b148e5d4910fe532c9ec4009be8702`를 Electron 전용 입력 경로에 연결했다. 새 `ScenarioInputDialog`는 기존 실제 `SaveFortNameDialog`의 두 버튼·가상 Handle을 사용하며 단일/다중 줄의 기하·화면 clamp·표시바이트 상한을 이식한다.

`ClientFortNameDialog`의 같은 실제 문자 저장소·슬라이더·장식/배경·돌 버튼·혼합 글꼴 출력·클립보드·수명 장치에서 명시 `parts.scenario`를 선택할 수 있다. 이 모드의 `openScenario({title, initial, maximum, multiline})`는 표시 부호화한 초기값을 실제 TextEntry 버퍼에 설치한다. 파일/이름 장치 대신 실제 `accept(표시바이트문자열)`·`cancel()`만 요구한다. 이름 입력은 원래 `open`과 장치를 유지한다.

Scenario 수락은 원문처럼256바이트 scratch를 쓰지 않고 실제 버퍼 전체 문자열을 전달한다. 거부 콜백이면 같은 입력을 유지한다. 다중 줄 Enter는 개행만 하며 실제 OK 버튼에서 확정한다. 원본 숫자/이름 창의 Enter 동작은 그대로다. 생성 실패와 초기 표시 실패도 자신이 만든 모달·자식·문자/슬라이더를 반납한다.

화면의 controller/페이지/입력 분배·지연 콜백·맵/World identity·실제 저장 재열기는 EL-8e3b 후속이다. 이 단위의 모달을 아직 Edit 메뉴에 노출한 것은 아니다. 실제 게임 창/목표 수행은 필요하지 않으며 앱이 사용하는 실제 Client Gump를 창 없는 검사에 설치한다.

## 검사

집중9/9(24.872초)은 새 Scenario5건과 기존 이름 모달4건이다. 다음을 실제 문자/돌 버튼/가상 Draw와 함께 확인했다.

- 단일/다중 줄의 최소/최대 화면 clamp·기하·VT/명령·할당 순서·입력 상한.
- 300바이트 초기값의 전체 수락 전달, 거부 뒤 같은 버퍼로 재시도·성공 시 반납.
- 실제 키로 편집·다중 줄 Enter 개행·OK/Cancel 마우스 누름/뗌, 한글 표시 바이트의 Shift+Insert 붙여넣기.
- 표시 불가 초기값/생성 실패의 현재 모달0·원래 Root 등록 수 복원.
- 기존 NewFort/Save as의 문자 입력/확정·중복/빈 이름·취소 불가·파일 실패 재시도·부분 생성 실패.

첫 검사에서 초기 `SetText`가 커서를 끝에 두는 원문 동작을 전체 선택으로 기대한 부분은 실제 Ctrl+Backspace 입력으로 고쳤다. 별도 클립보드 시험 장치도 반환 문자열 대신 원래 출력 BYTE 배열을 채우는 계약으로 고쳤다. 제품 로직을 기대에 맞춰 바꾸지 않았다.

lint·제품/호스트 빌드(79.635초/9.112초)·대응표210행(todo147/port38/partial3)·웹 경계57파일/직접throw29곳·15파일과 Electron 전체390/390(381.770초, `elecpj/out/e1623-tests-full.log`)를통과했다. 실패·취소·미실행0이다. Electron 번들은6,163,554바이트(Git 제외)이고 공유 웹 소스/번들5,916,017바이트는 변경하지 않았다. 다음 정기 웹은 E1624 Node26→Node22다. 원본/CD·AGENTS.md·README 개요와 다른 세션의 dotnetpj 변경은 건드리지 않았다.
