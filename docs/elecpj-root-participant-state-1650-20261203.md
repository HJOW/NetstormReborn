# E1650 — R 참가자188BYTE 초기화

EL-9a3b의 `ParticipantState.cpp`(`41e91d11e09ef2651afe8ec05fd9eae6727bee34`)를 `elecpj/src/root/participant-state.js`로 옮겼다. Client Player의180BYTE와 구별하며 실제188BYTE view의 지정 필드만 쓴다. id/subscriber→이름→현재 CRT clock→0필드→identity6/core10→flags→position8→0필드 순서를 유지한다.

NULL 이름은 첫BYTE만0으로 만들고 기존 tail을 보존한다. 문자열은 UTF-8, wire 이름은 raw BYTE로 첫NUL까지만 선택한다. 최대39BYTE+NUL40과 제거 문자13종의 겹침 이동을 유지한다. flags는 원문의1b00 마스크/강제1/200 제거를 쓴다. 현재 clock은 선택 시점의 주입 host 장치이며 미연결을 임의0으로 만들지 않는다. 실제 OS 시계 연결은 최종 서버 owner 후속이다.

`tools/root-participant-probe.cpp`가 현재 CPP 생성자를 직접 링크해 NULL/빈 이름·13종 제거·한글UTF-8·상위BYTE·39/40BYTE·첫NUL과6종flags·두id를 교차한96관측을 수집했다. 게임/GUI/소켓을 실행한 근거로 세지 않는다. clock DWORD는 관측값을 JS 장치에 공급하고 결과188BYTE 전체·오류/clock 선택 횟수를 비교했다. fixture의 JSON에는 CPP/probe/TSV SHA-256·MSVC14.52 x64·호스트 HJOW-Athlon을 기록했다.

집중4/4와 등록 포함8/8(0.331초), lint, 고정 작업본 Electron527/527(652.827초)이 통과했다. 주변 view·NULL tail·현재 clock callback의 입력 변경·크기/이름/장치/고정 입력 실패의 부분 쓰기도 검사했다. 실패·취소·미실행0이다. 이 전체는 E1648~E1650 공통 작업본이며 후속 라우팅/로그인을 포함하지 않는다.

재수집은 MSVC x64의 `/std:c++20 /EHsc /utf-8 /Icpppj/src`로 probe와 `cpppj/src/root/ParticipantState.cpp`를 함께 컴파일한 콘솔 실행 결과를 새 TSV에 저장한다. 기존 fixture를 덮어쓰지 않고 전체 비교 뒤 별도 날짜로 보관한다. 증거는 Git 제외 `elecpj/out/e1650-participant-probe.exe`, `e1650-participant-cpp.tsv`, `e1649-1650-focused.log`, `e1648-1650-lint.log`, `e1648-1650-electron-full.log`다. 웹 소스/번들은 변경하지 않았다.
