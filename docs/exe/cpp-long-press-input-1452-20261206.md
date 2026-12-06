# 길게 눌러 오른쪽 클릭 입력 변환 — CP1452 / CP-LPRC-3

2026-12-06, HJOW-Athlon. 마지막 디컴파일 PC는 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. [공통 계약](../long-press-right-click-20261206.md)의 CP-LPRC-3 구현 단위다. CP-LPRC-4의 대상별 실제 입력 검증과 D11 조각 회전 대체 보류를 구별한다.

## 구현

- `LongPressTracker`는 누름 보류, 짧은 클릭의 왼쪽 누름/뗌 복원, 가로·세로 각각 8논리픽셀 초과 이동/다른 버튼/문맥 변경 취소, 기한의 오른쪽 누름/뗌과 뒤 왼쪽 뗌 소비를 담당한다. 수정 키와 최초 좌표를 보존하며 변환 후에는 물리적으로 뗄 때까지 왼쪽 폴링을 숨긴다.
- `Client::HandleMessage`의 물리 WM_LBUTTON 경로에만 연결했다. `Client::Poll`은 보류/변환 중 왼쪽 누름과 지난 누름 비트를 숨긴다. 기존 MCP·MOD·UI script의 입력 FIFO와 `inspectPoll`은 변환하지 않는다. 꺼짐일 때는 대상 조회를 생략하고 원래 시점에 사건을 넣는다.
- `UberGump::Input`에서 매 프레임 `UpdateLongPress`를 호출한다. `steady_clock`을 사용해 게임 정지·출력 모드·고정 검사 게임 시계에 의존하지 않는다. 밀린 창 메시지는 `GetMessageTime`과 현재 DWORD 시각의 차이를 단조 시계에 반영하므로 처리 지연을 누른 시간으로 오인하지 않는다.
- 누름 동안 월드·메타·모달·팝업·정지·선택 모드·UI 토큰/생성 일련번호가 바뀌면 변환을 취소한다. 창 밖에서 뗌 메시지를 놓쳐 폴링으로 처리한 경우 늦은 뗌 메시지도 중복 전달하지 않는다. 포커스/캡처 상실·크기/DPI 변경도 취소한다.
- 월드는 기존 `GameWorld::Pick`의 Ctrl 강제 조건을 공유한다. 메타는 기존 픽셀 선택기와 challenge/known/참가자 항해 조건을 읽는다. 조각 미리보기를 든 동안은 변환하지 않는다.
- UI는 최상위 UI/현재 모달 내부를 자식 우선으로 조회한다. 부모 도움말만 검사하면 생산 HUD 아이콘을 빠뜨리므로 실제 자식 적중까지 본다. 비활성 버튼, Slider·화살표·손잡이, 문자 입력 칸은 제외한다. 스크롤 텍스트는 실제 오른쪽 태그 조각을, 생산 항목은 `InventoryItemGump::RightTarget`의 기존 입력 관문과 투명 이미지 적중을 사용한다. 조회는 선택·생산·명령·도움말 열기를 실행하지 않는다.
- 게임 창에 `MicrosoftTabletPenServiceProperty=TABLET_DISABLE_PRESSANDHOLD(1)`을 설정하고 창 소멸 시 반납한다. Windows 자체의 우클릭 합성이 게임 변환과 중복되지 않게 한다.
- 설정은 문자열 전체를 정수로 읽어 메뉴와 입력이 같은 값을 사용하게 했다. 원문 `ConfigInterface::ReadInt`의 반환은 존재 여부가 아닌 값 변경 여부이므로 설정 `0`의 존재 확인에 쓰지 않는다. 무효 문자열/넘침은 누락처럼 기본 켜짐·1500ms다. 누름 때 읽은 설정은 그 누름이 끝날 때까지 고정한다.

## 검증과 한계

- Release `NetstormCpp`·`NetstormRoot`·집중 검사 대상 빌드 종료 0.
- `netstorm_long_press_tests`: 17/17. 다섯 기한의 경계, 짧은 클릭, 꺼짐 사건열, 수정 키/좌표 보존, 이동 허용치·극단 좌표, 취소, 폴링 일치, 합성 입력·조각·UI 제외, 무효 설정 문자열을 검사했다.
- `netstorm_long_press_ui_tests`: 12/12. 실제 UI 도움말 문자열/비활성 버튼/자식 배경과 조회 부작용 없음, 원래 버튼의 짧은 클릭, 생산 항목 입력 관문/이미지 적중, 기존 원본132행 및 실제 자산/트리/버튼 회귀를 확인했다. fixture는 수정하지 않았다.
- `netstorm_main_popup_tests`: 178/178. 새 `RawMenuControls_LongPressToOriginalHelpMenu`에서 변환된 오른쪽 사건열을 기존 완전한 Help 장치에 전달해 실제 메뉴·음향·주제 명령을 확인했으며, 기존 메뉴/설정 회귀도 통과했다. 별도 집중 실행1/1은 이178개에 포함된다.
- 최초 컴파일 실패(태그 조회 선언이 다른 클래스에 들어감)는 선언 위치를 고쳤다. 최초 UI 검사 실패는 Help 장치에 필요한 훅이 빠진 검사 조립과 전용 Help를 설치하지 않은 조립의 메뉴 기대였으며, 조회 검사와 완전한 기존 Help 장치 검사를 분리했다. 원시 기록은 `extracted/cpp-long-press-1452-*.log`다.
- 실제 GUI의 MCP 부팅/브리핑 보고를 읽었으나 물리 누름은 실행하지 못했다. 자체 창의 전경화 뒤에도 `GetForegroundWindow()==NULL`이 반복되어 안전하게 중단했다. CP-LPRC-4의 객체 종류별 길게 누르기·편집·메타맵 검증을 완료로 세지 않는다. 사용자에게 데스크톱 접근 상태 확인을 요청했다. 관련 원시는 Git 제외 `extracted/lprc-1452-probe/`에 있다.
- 보호 원본·AGENTS.md·기존 fixture·README 개요를 수정하지 않았으며 실제 Saved Games 대신 검사 전용 사용자 폴더를 사용했다. 물리 터치/펜·Windows 제스처 조합은 기존 사용자 확인 항목이다.

제품 SHA-256: `Netstorm.exe` `9db132b14197aac5238eda37d7b95403cc35bff67ca4dd699bce488d05041b4b`, `R.exe` `480879ebbb0906f85d751a343d27d28623fe81f294e54117ce749cd550865117`. 최신 ZIP1431에는 이번 변경이 없다.
