# E1639 — UDP·Select와 동일 소켓 소유권 이전

EL-9a2c2의 `SocketDevice` 나머지 API를 메인 전용 `elecpj/main/root-socket-device.js`에 연결했다. 근거는 cpppj `SocketDevice.cpp/.h`의 `344cf3393dc0bb06f0a80916b62e8a4ea69c6160`이다. 실제 Node IPv4 UDP와 E1638 TCP를 사용한다. 서버 owner·패킷 분배·렌더러 IPC·LAN 로비는 후속이다.

UDP는 wildcard bind와 broadcast 옵션을 실제 OS에 전달하고 첫 bind 실패 뒤 reuseAddr로 한 번 재시도한다. 시작 취소와 늦은 OS 이벤트는 같은 record만 정리한다. 현재 20BYTE source·데이터그램 경계·빈 데이터그램·짧은 수신 버퍼의 WSAEMSGSIZE·LAN 송신 제한을 보존한다. 송신은 입력/주소를 복사하고 실제 OS callback의 길이/오류를 await한다. TCP가 아닌 장치의 `send`는 목적지 누락 오류10039를 반환한다. UDP 선행 큐는 1,024개/1MiB로 한정하고 초과한 새 패킷을 버린다. TCP처럼 UDP를 pause해 신뢰성 있는 통신으로 바꾸지 않는다.

`select`는 원문의 read/write/error 세64칸 접두를 받아 실제 현재 Node 준비 이벤트를 기다린다. 중복·순서·사용하지 않는 tail을 유지하고, 오류/무효/빈 집합은 -1이다. 대기 중 close는 같은 record의 이벤트로 깨우며 이전은 같은 토큰을 유지한다. Select 자체가 장치의 flags/lastError를 갱신하지 않는다. OS fd/포인터는 공개하지 않으며 E1638의 안전 정수 토큰에 해당하는 현재 실제 소켓을 사용한다.

`detach`는 native 객체·선행 큐·토큰을 복제하지 않고 닫기 권한만 새 장치에 옮긴다. 이전 owner의 flags/error/peer는 남고 핸들만 무효다. 새 CCh의 `prepareTransferredStream`은 flags444/error0/peer0, `finishTransferredStream`은 실제 peer 조회 성공 뒤 flags54를 쓴다. `closeNative`는 open/선택500ms 관문과 실제 close를 실행하며 다른 부모/연결표를 반납하지 않는다.

Node에는 프로세스 전역 WSAGetLastError가 없어 Native close는 현재 장치에서 마지막으로 관측한 오류를 보존한다. Node는 준비/송신을 이벤트로 제공하므로 OS select/recvfrom 구조체 ABI의 일치를 주장하지 않는다. UDP 비동기 송신과 bind/broadcast 규칙은 [공식 dgram 문서](https://nodejs.org/api/dgram.html), TCP의 drain/end/close는 [공식 net 문서](https://nodejs.org/api/net.html)를 확인했다. 시작 중 detach는 명시 오류다. 실제 원문 부모가 이전하는 수락 완료 스트림에는 이 제한이 적용되지 않는다.

실제 루프백 집중17/17(2.297초), lint 통과. 새9건은 UDP 양방향 BYTE/한글 응답·소유 복사·현재 source/포트·패킷 경계·빈 패킷·짧은 출력/다음 패킷·외부/비IPv4 거부·무효/비UDP 관문·bind 실패/재시도·시작 취소/재사용·Select 즉시/도착/시간 만료·중복/tail·무효/닫힘/64상한·TCP/UDP 같은 핸들 이전·선행/후행 BYTE·EOF·CCh 플래그·Native500ms·실제 접속 거부 오류 집합을 검사했다. 기존 TCP8건도 함께 통과했다. 게임 창·원격 서버·DNS는 실행하지 않았다.

첫 집중 검사에서 Windows의 reuseAddr 재bind 실패가10048이 아닌10013으로 반환됐다. 실제 OS 실패를10048로 덮지 않고 두 유효한 bind 충돌 결과를 허용하도록 시험을 교정했다. 교정 후17건은 실패·취소·미실행0으로 종료했다. Electron 전체464/464(485.275초), lint와 대응표210행(todo136·partial3·port44·skip12·adapt14·제외1)·웹 경계57파일/직접throw29곳도 통과했다. 전체 회귀에 다음 E1640용 초안/새8건은 포함하지 않았다.

증거는 Git 제외 `elecpj/out/e1639-focused.log`, `e1639-lint.log`, `e1639-electron-full.log`다. 웹 소스/번들은 변경하지 않았다. 다음 E1640에서 NetworkPump 초안을 cpppj와 대조·검증하고 정기 웹 Node26→Node22 전체 회귀를 수행한다.
