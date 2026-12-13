# LAN 입력의 실제 비동기 준비와 같은 프레임 유지 (E2212)

C++ `UberLan.inc::StartLanLobby`는 Host 선택 안에서 실제 대기실을 만들고 Unix 초와 Subscriber로 시드를 만든 뒤 입력 단계로 돌아온다. Electron은 MOD 구성 고정·보호 MessagePort·OS TCP 준비를 비동기로 진행하므로, 기존 입력 프레임은 이 준비가 끝나기 전에 연결 감시·주변음·렌더링으로 진행할 수 있었다. E2199 원래 기록의 Host 동작70에는 이 입력 안의 Unix 조회가 먼저 있으며, 준비를 기다리지 않은 탐색은 해당 위치에서 밀리초 조회를 요청해 엄격한 테이프가 거부했다. 시계 기록을 건너뛰거나 반환값을 채우지 않았다.

실제 `NetstormLanLobbyUi`의 현재 준비 Promise를 `NetstormNetworkClient`와 기본 NOP의 `input.pending` 확장으로 빌린다. 조회 때문에 UI·채널·소켓을 새로 만들지 않는다. 앱은 실제 입력을 소비한 뒤 이 완료를 기다리고 같은 캡처의 입력 뒤쪽부터 한 번만 재개한다. Capture·State Poll·Sound·패킷·Guide·입력을 다시 실행하지 않는다. 준비 중에는 기존 출력만 유지하며 추가 Renderer/난수 소비를 하지 않는다. 앱/Client/시계/Canvas/세대뿐 아니라 입력을 소비한 World도 같아야 뒤쪽을 실행한다. 다른 World로 바뀐 늦은 입력은 반납한다.

같은 Fort 재생 드라이버도 실제 입력 준비만 기다리도록 비동기화했다. 기존 세 역할의 제목·이름35·확인42·연속 Fort 재생은 같은 시각/RNG/상태/소비 위치를 유지한다. 준비 성공이나 네트워크 ACK·Ready를 합성하지 않는다. 준비 실패의 원래 Back 표시와 실제 OS 반납은 기존 LAN owner가 결정한다.

집중 검사는 실제 고정 프레임 실행기에 지연 장치를 붙여 대기 중 캡처/입력/Guide가 한 번이고 추가 렌더가 없으며 완료 뒤쪽이 한 번임을 확인한다. World 교체 시 이전 뒤쪽은 실행되지 않는다. 실제 보호 MessagePort/OS TCP 대기실 검사는 `input.pending`이 같은 Host 준비 Promise이고 완료 후 null로 돌아오는 것을 확인하며 기존 두 Client 가입·ACK/drain·반납도 계속 검증한다.

Node26 Runtime/제목/입력 기록8/8(81,876.3071ms), Node22 같은8/8(85,018.1643ms)이 통과했다. Node26 비동기 프레임/입력/음향45/45(2,121.7029ms)와 실제 LAN/비동기27/27(9,980.9956ms), Node22 합친 관련55/55(12,954.4968ms)도 통과했다. 양쪽 lint/build와 Electron 대응표228행·공유 경계57파일/직접 throw28곳, 웹 대응표/분리/번들10/10(58,683.8342ms)·session 표식2/2(63.6095ms)가 통과했다. 웹 커밋 번들은6,139,188바이트, Git 제외 Electron 번들은7,878,549바이트다.

HJOW-Athlon의 새 격리 `extracted/e2212-multiplayer-lobby/{Host,Peer}/사용자 자료`에서 실제 두 개발 창을 실행했다. 원문 옵션·취소, Host/Join 두 명단, 상대 이탈·재가입, 호스트 종료 뒤 실패 표시와 같은 포트 재호스트의10개 관측 및 정상 종료를 통과했다. 두 창의 페이지/콘솔 오류·외부 접속은 모두0이다. Chromium 시작/시계 원점5/5(10.4초)도 통과했다. 전체 회귀 차수는 이번에 도래하지 않아 최근 성공을 유지하며 완료 뒤 Electron2/3·웹 Node26 3/4·Node22 1/8이다. 다음 구현 단위 뒤 Electron과 웹 Node26 전체를 순차 실행한다.

**범위:** Connect63/Host·Join70 이후의 같은 실행 전체 재생은 다음 단위다. 탐색에서 Connect63 뒤 호스트의 경계69까지 시계가 맞았지만 정식 세 역할 완료로 세지 않는다. Native 대기실 Poll의 slot2/slot4 순서, 전체 Session/50바이트 슬롯·장기 전역·다른 Factory/상태·픽셀 일치도 아직 미완료다.
