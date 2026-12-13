# E2219 — LAN72 입력 직전의 연결 완료 알림과 제한 시간 조회

E2218의 Canonical Remote72는 Capture0 offset801339103에서 입력 직전2 offset801339106까지 두 밀리초 조회를 기록한다. JS의 실패 메시지 `호출801339104, 요청4, 관측1`에서 consumed는 이미 소비한 수다. 따라서 JS도 한 밀리초는 소비했으며 부족한 조회는 한 번이다. E2218의 ‘두 조회 차이’라는 표현은 ‘C++ 두 조회 중 JS에서 한 조회 누락’으로 구체화한다.

기존 선택 Native 호출자 관측기에 `NETSTORM_CALLERS_PHASE=0`을 추가했다. STATE/FRAME을 함께 지정해야 하며 같은 프레임의 Capture 뒤0에서 열고 입력 직전2에서 닫는다. 기본값2→1·기존 제목 후반·명시 LIMIT 접두는 유지한다. 관측은 게임 시각·상태·난수·수신을 수정하거나 추가 시각을 조회하지 않는다. C++ 제품/원본 파일은 변경하지 않았다.

새 도구 `elecpj/tools/capture-cpp-lan-callers.py`는 기존 ScenePeer의 실제 세 고유 Client·MCP 입력·새 포트·격리 사용자 루트·정상 종료를 재사용한다. 출력은 저장소 extracted 하위 새 디렉터리에만 생성하며 실패/종료와 관측 파일 해시를 보존한다. 공격·포획·희생·승리/편집 배치는 하지 않는다.

HJOW-Athlon에서 VS18 2026 x64로 `extracted/e2219-before-input-vs18` 관측 실행본을 새로 빌드하고, `extracted/e2219-before-input-live`의 실제 세 창을 Host/Join까지만 실행했다. 실행본 SHA-256은 `8c0fb6f4ea1034cad94ce5beaffdd276f4a2ba6b4e61738a8d727edeecf05523`이다. 실제 네 포트는51910~51913이며 세 종료 코드0, 관측 모두 정상 마감이다. 이전 E2215 실행본/자료는 보존했다.

72프레임0→2의 실제 스택은 다음과 같다.

| 역할 | 조회 | 실제 호출자 |
| --- | --- | --- |
| Host | 1 | `LanBattleLobby::Poll+0xab`의 pending 연결 제한 시간 검사 |
| Peer | 1 | `LanBattleLobby::Poll+0x5bd`의 연결/시작 deadline 검사 |
| Remote | 첫1 | `LocalTcpTransport::CompleteConnection` → `Notify(type1)` → `RawPacketDispatch::Dispatch` → 같은 Prepare hook의 현재 시각 |
| Remote | 다음1 | `LanBattleLobby::Poll+0x5bd`의 연결/시작 deadline 검사 |

Remote의 두 반환값은 모두183979800ms였지만 서로 다른 실제 호출이다. 첫 호출은 사용자 패킷 본문이 아니라 MOD 합의를 마친 TCP의 Native 연결 완료1 알림을 분배할 때 `connection.received`를 갱신하는 경로다. 두 번째는 일반 대기실 제한 시간 조회다. JS에도 같은 Native 알림/시각 hook은 있으므로 호출 자체를 임의 추가할 문제가 아니며, 실제 연결 완료·MOD 합의·분배가 원래 프레임 위치에서 실행되는지 이어서 대조해야 한다.

`cpp-lan-before-input-e2219` fixture는 원시 스택 세 파일·실제 MAP에서 도달한 기호19행(이미지 밖 경계 포함)·원래 Host/Join MCP 세 입력·선택0/2 프레임·전체 시각/프레임/MCP 출처 해시·실행본/MAP/관측 소스 해시를 보존한다. 별도 실행의 값을 Canonical 시간 테이프에 섞지 않는다. 과거 제목/메뉴/Fort/Host70과 새 관측 집중 검사는 Node26·Node22 각8/8(112.8605ms / 150.4055ms)이다. Electron lint·대응표228행·공유 경계57파일/직접 throw28곳도 통과했다.

Canonical 각 전체 프레임 표의 원시 해시를 확인해72의 조회 수1/1/2가 새 관측과 같음을 검증했다. 같은70 캡처의 벽시계는 Host274662.064·Peer274673.033·Remote274684.041이다. 역할별 같은 프레임 번호를 교대로 실행한 것을 실제 전역 시각 순서로 간주할 수 없다. 성공 범위는 여전히 E2218 Capture72까지633경계이며 원래 전송·전체 Session/슬롯/장기 전역·픽셀 일치는 미완료다.

정기 전체 회귀 결과와 다음 주기는 아래에 기록한다.

Electron 정기 전체는3,371/3,371(278,910.1901ms), 실패/취소/skip/todo0이다(`extracted/e2219-electron-full.log`). E2217~E2219 세 비회귀 단위 뒤의 전체 성공이며 집중8건과 구분한다.

추가 읽기 계산에서 Remote72 캡처274684.067 직전/해당 시각에 있는 각 역할의 마지막 캡처는 Host1641(274684.058), Peer858(274684.063), Remote72(274684.067)다. 각6프레임부터라면1,636·853·67프레임이며, Host의 원래 Start1669(274684.467)는 그 뒤에 온다. 이는 전역 순서 재생의 범위 계산이고 해당 구간 전송·전체 상태의 성공 판정은 아니다(`extracted/e2219-global-order-plan.json`).

웹 Node22(v22.23.3) 정기 전체도7,349/7,349(344,214.3274ms), 실패/취소/skip/todo0으로 통과했다(`extracted/e2219-web22-full.log`). Electron 전체와 순차 실행했다. 후반의 raw-campaign-session-load 검사도 정상 완료했다. E2219 뒤 주기는 Electron0/3·웹 Node26 2/4·웹 Node22 0/8이다. 다음 비회귀2단위 뒤 웹 Node26,3단위 뒤 Electron,8단위 뒤 웹 Node22 전체를 순차 실행한다. 최종 Electron/Web 배포용 번들과 공유 웹 소스는 바꾸지 않았다.
