# Host70의 실제 버튼 기한/Unix 호출자 판정 (E2215)

E2214 `6ad791534`의 첫 Host70 차이를 cpppj 제품1465 `e2b0cf431`의 실제 실행으로 판정했다. 제품/원본/CD·기존 E2199/E2209 fixture는 변경하지 않았다. 이 관측은 별도 실행이며 기존 전체 시간 기록에 합치지 않는다.

선택적 `LAN_SCENE_RECORD_TITLE_CALLERS` 관측기에 `NETSTORM_CALLERS_FRAME`과 `NETSTORM_CALLERS_LIMIT`를 추가했다. Native STATE를 고른 경우 해당 실제 프레임의2 경계에서 기록을 열고, LIMIT를 지정하면 그 수의 접두만 기록한다. 지정하지 않은 기존 첫 Native2→1/제목 후반과128건 가드는 유지한다. 시각/난수/프레임을 새로 읽거나 진행하지 않는다. 접두 기록을 닫은 뒤에도 전체 시간/프레임 관측과 게임은 계속 정상 진행한다. 프레임70의 표시 대기에110,000건 넘는 조회가 있어 전체 프레임을128건 관측에 넣는 방식은 사용하지 않았다.

VS18 x64의 새 `extracted/e2215-host-callers-vs18` 관측 실행본을 빌드했다. HJOW-Athlon의 새 `extracted/e2215-host-callers-live/host/UserData`에서 STATE6·FRAME70·LIMIT3과 원래 ScenePeer의 메뉴/이름/Connect/Host 동작을 실제 실행했다. Host 요청 응답82−wait12=실제 동작70이며 정상 종료0이다. 실행본 SHA-256은 `31927a53fa2bcea4551139c391d2c48136a7de8a66da1a1028c35cab0082c4dd`다.

| 순번 | 원래 기록 위치 | 종류 | 실제 호출자 |
| --- | --- | --- | --- |
| 1 | 87159796 | milliseconds | GumpInput::Route → ButtonGump::Handle → ResetDeadlines+0x2a → Client::WallSeconds |
| 2 | 87159797 | milliseconds | 같은 입력 → ResetDeadlines+0x59 → Client::WallSeconds |
| 3 | 87159798 | Unix seconds | UberGump::Input → MultiplayerOptionsEvent → StartLanLobby → ClientUnixSeconds |

두 밀리초 값은 같아도 서로 다른 실제 조회다. C++ `ButtonGump::ResetDeadlines`의0.4/0.05초 두 예약에 해당한다. 원래 Host 프레임2 경계는87159795, 종료1은87269908이다. 보관한3조회는 입력 접두이며 전체 프레임 종료까지의 기록이 아니다. 첫 Unix가 두 호출 앞서 실행된 E2214와 직접 연결되는 원인이 확인됐다. 현재 Electron LAN의 `TellWindow`/`StoneButton` 클릭은 이 실제 Native 버튼의 기한/캡처/Idle 부모를 거치지 않는다.

`cpp-lan-host-callers-e2215`에 원문3조회·실제 도달18링커 기호·선택 MCP 요청/응답과 manifest를 보관했다. manifest는 실행본/MAP/관측 소스·전체 원래 MCP/시간/프레임 파일 해시·선택 경계·정상 종료를 추적한다. 기존 자료는 덮지 않았고 대형 전체 파일을 다시 복제하지 않았다.

새/기존 호출자 집중은 Node26 6/6(124.1326ms), Node22 6/6(147.9494ms), Electron lint·대응표228행·공유 경계57파일/직접 throw28곳이 통과했다. 제품 JS와 양쪽 번들은 변경하지 않았다. 최근 정기 전체 성공은 E2213 Electron3,363/3,363·웹 Node26 7,349/7,349, E2211 웹 Node22 7,347/7,347이다. 완료 뒤 비회귀 주기는 Electron2/3·웹 Node26 2/4·Node22 4/8이며 다음 구현 뒤 Electron 전체를 실행한다.

**남은 구현:** LAN 선택 HTML/돌 버튼을 같은 Client의 Native 노드·기한·캡처·Idle·명령/수명 부모에 연결해야 한다. 기록 위치를 맞추려고 두 시각을 따로 읽어 채우거나 임의 성공 상태를 만들지 않는다. 그 뒤 Host/Join70과 이후 전송의 같은 실행 재생, 전체 Session/50바이트 슬롯·장기 전역 비교를 계속한다. 전체 UI/픽셀·Factory/다른 상태 일치도 여전히 미완료다.
