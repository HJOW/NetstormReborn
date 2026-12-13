# 실제 앱의 초기 시계 선행 조회 제거 (E2200)

같은 C++ 입력을 JS 앱에 연결하는 **b8b2b1 시작 Runtime·원점 준비**를 진행해 초기 시각 호출 차이를 수정했다. E2199 최종 세 기록을 실제 `Netstorm._initializeClientRuntime`의 `ClientTimeSource`에 공급하면, SP 초기화의 첫 Unix 조회 뒤 JS가 바로 밀리초를 요구했다. 원본은 그 사이 OS 창 준비의 메시지 펌프 두 호출 뒤 원점 설정을 시작한다. 두 펌프를 바깥 드라이버가 소비해도, JS `ClientFrameClock` 생성자의 임시 원점 조회와 이후 `prepareOrigin`의 원점 조회가 중복되어 다음 Unix 조회 위치에서 다시 실패했다. 세 기록 모두 같은 차이였다.

실제 `Netstorm.init`은 `deferClockOrigin:true`로 임시 시계를 생성하도록 고쳤다. `ClientFrameClock`의 `deferOrigin:true`는 비고정 모드에서 OS 밀리초를 읽지 않고, 화면/자산 준비 뒤 기존 `prepareOrigin`이 원점을 설정한다. 준비 전 캡처는 시각을 소비하지 않고 거부하며, 취소된 준비는 재시도할 수 있다. 독립 장면의 기존 생성 원점과 고정 모드의 원점·네 시작 틱·첫0.125초 규칙은 유지한다. 새 선택은 불리언으로만 받는다.

실제 JS Runtime의 SP/시계 준비를 C++ 세 기록과 다시 대조했다. 초기 SP의 Unix 조회 한 번만 Runtime에서 소비하고, C++ OS 펌프 두 호출은 드라이버에서 명시적으로 소비한다. 실제 JS `prepareOrigin`이 이후 원래 조회 순서를 그대로 소비해 최초 캡처까지 완료한다. 그때 JS의 game/CRT 난수 상태는 각 C++ 첫 주루프 갱신 전 관측과 모두 같다. 시드·SP·완료·ACK를 직접 설정하지 않았다. 임의의 시각 반환이나 성공값으로 실패를 숨기지 않았다.

원시 첫 실패·두 번째 실패·수정 뒤 결과는 `extracted/e2200-runtime-clock-first.jsonl`·`e2200-origin-clock-first.jsonl`·`e2200-runtime-clock-fixed.jsonl`이다. 준비 뒤 첫 주루프까지 바로 이어 붙인 탐색은 추가 OS 조회 위치에서 멈췄다(`e2200-first-frame-fixed.log`). 이 탐색을 전체 앱 시작/패킷 재생 성공으로 기록하지 않는다. 전체 Native 송수신·세 Session 덤프 생성은 다음 b8b2b2다.

검증 결과:

- Node26/Node22 Runtime·프레임·시각·공유 시계 집중 각23/23. 준비 전 무조회/캡처 거절·취소/재시도, 고정 시작, 실제 세 C++ SP 난수와 원점 호출을 확인했다.
- 웹 대응표·session·Electron 분리·번들 신선도12/12, 최종 대응표7/7. `ClientMain.cpp` 기존 행에 근거만 추가하고 base/status는 유지했다.
- 양쪽 lint/build 통과. 웹 번들은6,129,141바이트로 같은 커밋에 포함한다. Electron 번들은 Git 제외이며 새 빌드를 사용했다. 공유 경계는57파일/직접throw28곳·15파일로 유지하고 `netstorm.js` 해시를 갱신했다. Electron 대응표228행 원천 일치다.
- Chromium 실제 비고정 epoch/첫delta·Tutorial1 안내 정지, 준비 중destroy/재초기화·이전 결과 폐기, index/debug 시작5/5. 고정 시작360프레임·9초와 두 실행 덤프 재현1/1.
- HJOW-Athlon 예외에서 `extracted/e2200-electron-shell/UserData`로 실제 Electron 창을 실행했다. 실제 시작 클릭·타이틀·메뉴·Tutorial1 브리핑/Ready·샌드박스 모드·음향·외장 글꼴·GIF 캡처 검사가 통과했다. 보고서 `ok:true`, page/console 오류0·외부HTTP(S)0·새 APPDATA 폴더0이다. 공격·포획·희생·승리·편집 배치를 하지 않았다. 실제 사용자 저장 폴더·원본/CD는 변경하지 않았다.

전체 회귀 주기는 Electron2/3·웹 Node26 3/4·Node22 5/8이다. 다음 비회귀 단위 뒤 Electron·웹 Node26 전체를 순차 실행한다. 이번 변경은 실제 앱 부팅의 시계 순서 수정이며 전체 LAN 동일성 판정이나 b8 전체 완료를 뜻하지 않는다.
