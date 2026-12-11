# 세 Native Client 재접속 소켓 범위 — E1984

세 Client의 실제 대기실·호스트 종료·선출·원격 재입장·최종 반납 동안 세 문서의 `LanSocketSession`이 받은 소켓 생성·종료 요청 종류를 읽기 전용으로 기록한다. 실제 `listenClient`, `connect` 또는 `beginConnect`, `close`가 있었고 `udpOpen`은 없었다. 정상 제품 요청은 수정하거나 생략하지 않는다. 기존 실제 TCP 점유·재bind 검사도 유지한다. 이 확인은 직접 TCP 대기실 경로에 한정하며, 별도 메타 서버 탐색 경로의 UDP 수명까지 입증하지 않는다.

별도의 실제 OS UDP·복합 전송 검사 `lan-datagram-port.test.mjs`와 `composite-mission-transport.test.mjs`는 함께 15/15 통과했다. 이 검사에는 실제 TCP·UDP를 같은 조정자로 World 간 인계하는 경로, UDP 완료 전 Session pin 및 host 문서 반납이 포함된다. 메타 UDP가 실제 세 Client 복구에 상속되는 통합 장면은 별도로 확인해야 한다.

Node26·Node22 세 Client 집중 각 1/1, Node26 재접속 파일 전체 23/23과 Electron lint가 통과했다.
