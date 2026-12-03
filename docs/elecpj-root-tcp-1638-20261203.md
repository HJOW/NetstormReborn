# E1638 — 메인 프로세스 TCP 소켓과 실제 루프백

EL-9a2c1의 TCP 소켓 수명·준비·읽기·송신·주소·닫기를 `elecpj/main/root-socket-device.js`로 옮겼다. 근거는 cpppj `SocketDevice.cpp/.h`의 `344cf3393dc0bb06f0a80916b62e8a4ea69c6160`이다. 실제 Node net 소켓을 사용하며 생성자에서는 I/O를 하지 않는다. 렌더러·preload·IPC·앱 서버에는 아직 연결하지 않았고 native Socket/Server나 내부 표를 외부로 내보내지 않는다.

숫자 IPv4/20BYTE 주소와 LAN 범위를 먼저 검사한다. 실제 wildcard IPv4/backlog4 listen 완료 뒤 open을 확정하고, c/TCP·b 비동기 시작·n NODELAY와 실제 접속 완료를 구별한다. 접속 거부·바인드 충돌·무효 소켓·would-block은 Winsock 번호로 표현하고 성공 호출이 이전 오류를 임의로 지우지 않게 했다. 핸들은 실제 Node 객체에 대응하는 안전 정수 토큰이며 OS fd/포인터로 주장하지 않는다. 실제 로컬/peer 주소를 복사하고 wildcard 주소를 임의의 LAN IP로 치환하지 않는다.

Node 이벤트는 BYTE·준비·EOF·오류만 보관한다. 패킷 분배는 후속 Root Pump가 담당한다. 수신 큐는 256KiB 이상에서 pause, 128KiB 미만에서 resume하며 호출자가 요청한 폭만 소비하고 나머지와 출력 tail을 보존한다. 송신 입력은 소유 복사한다. Node write가 false를 반환해도 이미 수락한 BYTE이므로 그 길이를 반환하고, 다음 호출을 drain까지 0/error10035로 대기시켜 중복 송신을 막는다. 이 비동기 어댑터 동작과 listener close의 자식 수명은 [Node net 문서](https://nodejs.org/api/net.html)를 확인했다.

논리 close는 즉시 핸들을 반납한다. 아직 게시하지 않은 수락 큐는 닫되 이미 반환한 자식은 독립적으로 살아 있다. listener의 실제 close 완료를 자식보다 먼저 기다리지 않는다. stream은 수락한 송신을 먼저 배출하고, 읽지 않는 상대 때문에 반납이 무한히 늦어지지 않도록 5초 후 destroy하는 상한을 둔다. 취소한 listen/connect의 늦은 이벤트가 재사용한 장치를 성공 처리하거나 닫지 못하도록 같은 record를 확인한다. `waitClosed()`는 소유 장치를 모두 닫은 뒤 실제 OS 반납을 기다리는 용도다.

실제 TCP 집중 검사 8/8(최종 0.689초), Electron 전체 455/455(361.069초), lint가 통과했다. 실패·취소·미실행은 모두 0이다. 실제 루프백에서 양방향 BYTE/한글 응답·입력 복사·수신 tail·OS 포트/peer·비동기 시작과 준비·blocking/nonblocking 접속 거부·바인드 실패/재시도·listener 종료 후 자식 왕복·실제 backpressure/drain·1MiB 송신 직후 닫기/EOF·취소 후 재사용·읽지 않는 상대에 대한 반납 기한을 확인했다. 게임 창·외부 서버·DNS 조회는 실행하지 않았다.

첫 검사에서는 fixture의 listener cleanup이 별도 자식 cleanup보다 먼저 실제 종료를 기다려 멈췄다. 소유 장치를 하나의 목록에 넣고 전부 닫은 뒤 함께 기다리도록 fixture를 고쳤다. 읽지 않는 상대 검사에서 큰 write 뒤 준비가 반드시 0이라는 기대도 OS의 커널/Node 큐 분배에 의존해 한 번 실패했다. 실제 자원 반납 기한을 검증하도록 교정했다. 최종 실행은 깨끗이 종료했다. 5초 강제 반납 분기가 이번 Windows 관측에서 반드시 선택됐다고 주장하지 않는다.

대응표의 SocketDevice는 TCP 부분을 구현한 `partial`이다. UDP·64칸 Select·Detach/PrepareTransferredStream/Finish·Native close는 E1639, 실제 OS 어댑터/이름 장치·Root 전송/패킷·최종 서버 owner와 앱 기동은 후속이다. 원본 전체 SocketDevice나 LAN 게임 완성으로 세지 않는다. 웹 소스와 운영 번들은 바꾸지 않았으며 정기 웹 최신은 E1636 Node26 7,143/7,143·E1632 Node22 7,143/7,143이다. 다음 정기는 E1640 Node26→Node22다.

마감 메타데이터 변경 후 대응표는 210행(todo136·adapt13·port44·partial4·skip12·제외1)으로 원천과 일치했고, 웹 경계 표지57파일·직접 throw29곳/15파일도 일치했다. 관련 검사5/5(2.627초)와 diff 공백 검사를 통과했다. 증거는 `elecpj/out/e1638-tcp-focused*.log`, `e1638-lint-final.log`, `e1638-electron-full.log`, `e1638-port-map-final.log`, `e1638-boundaries-final.log`, `e1638-metadata-final.log`다.

2026-12-03 사용자가 현재 단위 마감 후 목표 일시 중지를 요청했다. E1638 문서·로컬 커밋까지만 완료하고 E1639에 착수하지 않는다. 준비 중 작성한 `elecpj/src/root/network-pump.js`는 E1640용 미추적·미검증 초안으로 그대로 보존한다. lint만 확인했으며 이번 455건에 포함된 구현이나 완료 작업으로 세지 않는다. 재개 시 초안과 cpppj NetworkPump를 다시 대조하고 집중 검사·전체 검사·문서/대응표 반영을 별도 단위로 수행한다.
