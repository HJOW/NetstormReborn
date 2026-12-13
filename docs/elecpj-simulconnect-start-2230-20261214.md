# E2230 — 초기 simulconnect 해석과 새 실행 Start 접두

실제 C++ ClientMain.cpp의 옵션 해석은 기존 bool을 기본값으로 signed int simulconnect를 읽고 비0이면 true를 쓴다. JS는 gameServerPort 이후 이 항목을 읽지 않아 일반 State7에서 게임 포트 listener를 건너뛰었다. 같은 ClientLocalStateGlobals bool에 원래 누락 보존/비0 해석을 연결했다. 별도 listener 구현이나 임의 성공값은 추가하지 않았다.

새 검사는0/1/-1/0과 누락 보존, CRT 난수 불변·채널 미생성을 확인한다. E2229 원문 초기 설정/CLI·실제 시각/IO/행동을 사용하는 새 전체 앱 접두는 세 실제 Client의 제목·메뉴·Fort/Connect·Host/Join과 원래 Start1671 입력을 진행해 Host1672까지2,456 전역 작업/7,983 경계를 대조한다. 시각 double 비트·게임/CRT 난수·Native State·시각 소비 위치와 선택 완료 프레임의 모든 실제 소켓 API를 검사한다. 실제 보호 MessagePort를 쓰되 OS TCP를 재개통하지 않으며 이후 IO는 미소비로 남긴다. E2226의 다른 실행 검사는 그대로 유지한다.

집중/연관 Node26과 Node22 각70/70(31,387.1458ms / 49,004.9287ms), 새 앱 재생 각1/1(42,279.4424ms / 34,751.9903ms)이 통과했다. 첫 Node22 연관 검사도 성공했으나 빌드와 겹쳐 최종 판정에서 제외하고 빌드 후 다시 실행한 결과를 기록했다. 최종 lint/build·대응표228행·공유 경계57파일/직접 throw28곳이 통과했고 Electron 제외 번들은7,892,410바이트다. 공유 웹 소스/번들은 변경하지 않았다.

HJOW-Athlon 예외 호스트에서 새 격리 경로로 실제 셸·한국어 기본 메뉴/Tutorial1 Ready·자산/음향/worker/저장/재실행, 두 창 대기실17관측, 두 창 Start/Ready7관측·5초 유지·각976바이트 저장·정상 종료/포트 반납이 통과했다. 검사 보고서의 errors/consoleErrors/외부 접속은0이다. 공격·사제 포획/희생·승리·편집 배치는 하지 않았다. 근거는 extracted/e2230-shell, e2230-multiplayer-lobby, e2230-lan-battle-start다.

Client 전역 bool 변경이므로 예정 차수보다 먼저 Electron 전체를 실행했다.3,425/3,425,265,908.3143ms, 실패/취소/skip/todo0이다. 이후 주기는 Electron0/3·웹 Node26 1/4·Node22 3/8이다. 다음 비회귀3단위 뒤 Electron/웹 Node26,5단위 뒤 웹 Node22를 순차 실행한다.

더 긴 탐색은 완료가 아니다. 처음에는 Peer892에서 socket/connect로 들어갔지만 C++는 socket/listen을 요구했다. simulconnect 해석 뒤 올바른 listen을 선택했으나 첫 API가 C++212806700보다2조회 늦은212806702 위치에서 요청된다. 원래 캡처0은212806696이다. 이 차이와 일반 Login/Ready 이후 Renderer/전체 상태는 별도 미완료로 남긴다. 호출자/실제 순서를 확인하며 시각을 건너뛰거나 추가하지 않는다.
