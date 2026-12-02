# 최근 저장 질문의 서식·Html 부품 — WB04-E1595

cpppj `UberEditor.inc`(452b8a9d4122f8104060daeb6d202a639041b463)의 EditorStartupStateHooks 번역/버튼256BYTE/본문8192BYTE·cf550→cf270(text,0,width,height)를 두 Electron 전용 UI 모듈로 옮겼다. 기존 `checkStartupState`의 reader/시각/옵션/엄격한 경과분 판정은 그대로다.

`startup-text-format.js`는 실제 두 인자 종류/순서, %%, 상수 폭·정밀도·부호·왼쪽/0 채움과 끝 NUL 공간을 보존한다. 고정소수점은 기존 CRT의17자리 가수/다음 자리 올림을 사용한다. Byte 제한은 UTF-16 글자 수가 아닌 cpppj와 같은 DisplayTextCodec 표시 부호화로 검사하므로 한글4BYTE도 포함한다. 다른 종류/인자 개수·동적 폭·미완성 서식은 명시 거부한다.

현재 HJOW-Athlon Windows10의 `msvcrt.dll` `_snprintf`를 ctypes로 호출해 float32→double 입력/여섯 서식의102행 참조를 독립 수집했다. `elecpj/tools/oracle-startup-text.py`와 `tests/fixtures/startup-text-msvcrt-20261202.tsv[.json]`에 수집기·DLL/자료 해시·호스트·LF 규칙을 기록했다. 이 자료는 **현재 Windows CRT 참조이며 원본 게임 PE 오라클이 아니다.** 102행의 정밀도·폭·부호/음의0·반올림 출력이 일치한다. 기존 원본390관측의 판정/부분 효과도 함께 통과했다.

`makeNetstormStartupUi`는 선택될 때만 같은 앱의 현재 번역/Html 부품·자원·메뉴를 빌린다. `TellWindow`/같은 Html 파서·돌 단추·실제 대화 명령 경로를 쓰고 별도 MessageBox/게임 정지·World를 만들지 않는다. 생성만 한 미선택 장치는 자원/파일을 요구하지 않는다.

Node26 관련6/6(3.150초, `elecpj/out/e1595-related.log`)·Node22 같은6/6(3.897초, `elecpj/out/e1595-node22-related.log`)을 통과했다. 실제 사용자 파일 reader의 최근 기록으로 질문/두 단추를 만들고 No를 누르면 창을 먼저 닫고 다음 실제 입력 큐에서 파일만 삭제했다. Native 다섯 블록/World 없음·정지 상태를 보존했고 Yes는 원문 StateReconnect 명령을 갖는다. 이 시험은 No 부품 연결이며 Yes 재접속을 실행한 것이 아니다.

`render-startup-ui.mjs`로 같은 실제 메뉴 자원/8비트 표면을 기존 PNG 작성기에 넘겨 `elecpj/out/e1595-startup-question.png`를 만들고 글자·1.5분·두 단추·프레임 배치를 육안 확인했다. 이 단계는 Node 렌더링이며 실제 게임 창을 열지 않았다. 최초 수집 자료 해시는 Windows CRLF와 시험의 LF 정규화가 달라 실패했고 수집기가 자료/메타를 함께 LF로 쓰게 고쳤다. 렌더 도구의 없는 pngjs 가정도 제거하고 저장소의 기존 이미지 작성기를 재사용했다. 최종 lint·renderer/host 빌드도 통과했다.

이 UI 부품은 아직 제품의 Native State1/3에 자동 연결하지 않았다. 다음 단위에서 같은 부모의 hooks/최근 저장 reader에 붙이고 설치 완료 때 새 질문을 지우지 않도록 창 수명을 연결해야 한다. Yes 재접속/LAN 복구·결과 음악/잠금은 계속 후속이다. 웹 소스/번들은 변경하지 않는다.

Electron 전체324/324(148.963초, `elecpj/out/e1595-electron-tests.log`)을 통과했다. 대응표210행/경계57파일·직접throw29곳/15파일도 유지한다. 새 UI 부품은 제품 진입점에서 아직 호출하지 않아 운영 번들은E1594와 같은6,092,693바이트이고 웹 번들은5,910,539바이트다. 다음 정기 웹 전체는E1596 Node26이다.
