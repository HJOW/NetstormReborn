# E1646 — R 수신/수락과 실제 owner 접합

EL-9a2g3b의 `TransceiverReceive.cpp`(`d1e53e49c64d089a8e531d531e17434d7130d83e`)를 `elecpj/src/root/transceiver-receive.js`로 옮기고 `RootTransceiverTransport.receiveOne()`에 연결했다. 수락은 같은 실제 private Adopt/Node/현재 pending 표를 사용한다. 연결 실패/NULL·미완성 sentinel·실제 빌린 packet 반환을 구별한다. 게임/서버 앱 전체 기동은 후속이다.

listener는 현재 signed pendingCount<31 동안 실제 Accept→현재 수락 capacity/두 시각/버퍼→음수 sender 등록을 실행한다. 실제 Node의 listener 종류와 하위 socket이 상속한 bit80은 구별한다. Adopt 실패는 받은 socket을 닫고 원문 앞선 효과/외곽 대여를 보존한다.

일반 수신은 현재 delayed/닫힘/실패·최초 status/1번 통지·peer 조회, UDP 전체 데이터그램 또는 TCP 부분4BYTE 헤더/본문 순서다. 논리 bufferSize와 실제 input 길이를 따로 검사하고 완성 뒤 부분 길이를0으로 쓴다. 폐기7f/80·검증 실패는 sentinel이며 observer/실제 handler를 만들지 않는다. observer 뒤 현재 헤더/수명·버퍼를 다시 읽고 E1645 async 분배가 끝날 때까지 같은 guard/Node를 보유한다. dispatch=false도 observer와 현재 길이는 처리한다.

제어 통지도 실제 같은 등록/원문 BYTE0/최초2번 bit10을 사용하며 await 동안 깊이를 유지한다. status/제어/close의 flags는 원문 unsigned DWORD로 보존해 bit31이 있어도 음수 JS 값으로 남기지 않는다. 기본 Root에는 실제 지연 FIFO가 없으므로 delayed 선택은 명시 거부한다.

집중9건과 기존 owner6·async 분배5의 통합20/20(0.504초), 최종 Receive9+Send 부모8의17/17(0.349초)·lint, Electron 전체512/512(453.870초)가 통과했다. 전체는 실패·취소·미실행0이다. TCP2+2+1·UDP 길이/크기·폐기/검증·observer 뒤 길이/view·await 수명·pending 상한/Adopt 실패·delayed/실패/닫힘을 검사했다. 실제 OS 루프백3건은 UDP 현재 source/async 수신·기록, TCP2+2+1/EOF, 공개 ReceiveOne의 listener→같은 Adopt/pending→async 수신→2번 종료/반납이다.

전체512는 같은 작업본의 아직 class에 연결하지 않은 Send 부모8건을 포함하며 별도 단위로 마감한다. 첫 부모 집중에서 로그 이벤트의 level 열을 message 열로 잘못 읽은2개 assertion을 고쳤고 최종9건은 모두 통과했다. 게임/원격 서버/DNS를 실행한 증거로 세지 않는다. 웹 소스/번들은 변경하지 않았다. 증거는 Git 제외 `elecpj/out/e1646-focused*.log`, `e1646-integration-focused.log`, `e1646-1647-focused-final.log`, `e1646-1647-lint-final.log`, `e1646-electron-full.log`다.

대응표의 Receive는 port이며 Transport 전체는 Send/Flush/Pump가 남아 partial이다. 다음은 class 송신 API와 buffered 소멸 접합이다.
