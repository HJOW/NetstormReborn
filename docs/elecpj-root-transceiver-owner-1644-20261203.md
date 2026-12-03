# E1644 — R 전송 소유자·생성·기본 반납

EL-9a2g2의 `TransceiverTransport.cpp/.h`(`9971c3cd9b0a7ef5f52a0cbe5e2511054357004a`)에서 현재 Node/소켓 소유·생성/공개·이전·기본 반납 API를 `elecpj/src/root/transceiver-transport.js`로 옮겼다. 생성자는 같은 ConnectionState/NetworkState/등록표와 선택 장치만 빌리고 IO를 하지 않는다. 실제 Node socket factory는 메인에서 주입한다. 렌더러에 Node API를 노출하지 않는다.

새 socket은 실제 listen/connect가 끝난 뒤 두 별도 FullTime 캡처→선택 peer 조회→ff 버퍼 할당→재사용하지 않는 DWORD token 순으로 Node에 들어간다. UDP512·listener8/수락4096·현재 sender와 flags24를 구별한다. 일반 번호는 생성 앞에서 선택하고 Node 공개 뒤 실제 open을 판정한다. 실패 TCP도 선택 번호를 반환하되 토큰/별칭을 반납한다. wildcard/IPv4/server TCP·UDP만 지원하며 IPX/SPX는 명시 거부한다.

Node 비동기 생성 중에는 같은 빈 번호를 중복 공개하지 않게 생성 API를 직렬화한다. 이 재진입은 명시 거부하며 일반 callback/현재 getter를 성공값으로 대체하지 않는다. 실제 소켓 열기/시각/할당이 실패하면 그 소켓을 닫고 외곽 대여/생성 관문을 반납한다. 생성 실패 앞의 시각·등록 효과는 되돌리지 않는다.

Detach는 옛 Node/버퍼/별칭을 두고 socket 닫기 권한만 옮긴다. CCh는 flags444/두 시각/4096·첫 peer 구성 뒤 별도 두 번째 peer 조회/flags54를 실행한다. sender/timeout/writeLimit은 같은 현재 Node를 고친다. 2번 종료는 현재 실제 등록을 통해 깊이/retired/최외곽 수거를 거친다. 최종 dispose는 callback 복귀 뒤 사용자 callback 없이 자기 별칭/소켓만 닫고 pendingCount는 보존한다.

이 단위는 기본 unbuffered 반납이다. buffered flush는 선택 시 미연결 오류를 내며 실제 Send 단위에서 교체한다. ReceiveOne/Send/Flush/Pump와 실제 서버 owner/앱 기동은 후속이다. 대응표의 전체 TransceiverTransport는 partial로 유지한다.

실제 루프백 집중6/6(1.298초)·Electron 전체490/490(661.262초)·lint·정기 웹 Node26 7,143/7,143(1188.013초)이 통과했다. 생성 무IO/장치 누락·두 시각/버퍼·pending 최초/개수·실제 TCP/UDP·CCh 실제 핸들 이전/peer·2번 종료/깊이/반납·실제 접속 거부·번호 반환/token 비재사용·wildcard/legacy 거부·시각/버퍼 실패·비동기 생성 재진입/활동 중 dispose 거부·미연결 buffered 소멸을 검사했다. 전체는 실패·취소·미실행0이다. 게임 창/외부 서버/DNS는 실행하지 않았다.

첫 집중 검사는 async listen의 거부를 동기 throws로 기대해 실패했다. 시험을 await rejects로 고친 최종6건은 미처리 Promise 없이 종료했다. 증거는 Git 제외 `elecpj/out/e1644-focused*.log`, `e1644-lint.log`, `e1644-electron-full.log`, `e1644-web-node26-full.log`다. 웹 소스/번들은 변경하지 않았다.
