# E1705 — LAN Client의 보호 MessagePort UDP 세션 (완료)

`cpppj/src/client/LocalUdpTransport.cpp`(`5756ffd5f`)의 OS 경계를 읽고 `elecpj/main/lan-socket-session.js`에 고정 UDP 연산을 연결했다. `udpOpen`은 wildcard bind와 첫 시도부터 주소 재사용, 실패 뒤 재시도를 선택한다. `udpRead`는 한 데이터그램과 실제 송신자 network-endian 20BYTE를 반환하며, 빈 데이터그램과 미도착은 source 유무로 구별한다. `udpSendTo`는 LAN IPv4/255.255.255.255 브로드캐스트로만 실제 전송한다. `udpWrite`는 연결하지 않은 UDP의 원문 send 실패(10039)를 그대로 돌려준다. 상태/닫기는 기존 세션 수명을 공유한다.

## 플랫폼 대응

- 실제 OS 구현은 기존 `RootSocketDevice`의 `node:dgram`을 재사용한다. Root의 기본 첫 시도는 주소 재사용 꺼짐이고, Client만 새 인수 `reuseInitially=true`로 켠다. Node는 bind 실패 객체를 재사용할 수 없어 첫 객체를 실제로 닫고 같은 옵션으로 새 객체를 만들어 한 번 더 시도한다.
- Node는 bind 전 `setBroadcast`를 허용하지 않으므로 실제 bind 완료 직후 켜고, 그 성공 뒤에만 renderer에 소켓을 공개한다. 실패/준비 취소는 같은 OS 자원을 반납한다. blocking/nonblocking 전환은 Node 이벤트/송신 완료 callback 경계로 대응한다.
- 데이터그램 송수신 요청의 물리 상한은4096이다. 원문의 선언 길이·4096 미만 검증과 observer/receiver 처리는 다음 UDP owner 단위에서 한다. 여기서는 패킷 내용을 게임 성공 값으로 해석하지 않는다.
- 64개 소켓/진행 요청 상한과 문서별 opaque ID는 TCP와 공유한다. 연산별 정확한 키·바이트 폭·소켓 종류·주소/프로토콜을 OS 진입 전에 검사한다. renderer와 모드에 Node API·소켓 객체·경로·fd를 공개하지 않는다. `udpOpen`의 포트0은 원문 WORD 범위와 OS 시험을 위해 허용하며 실제 배정 포트만 응답한다.

## 검사

실제 Node MessageChannel과 OS UDP로 집중7/7, 기존 TCP 포트/수명·preload·Root TCP/UDP/Select를 합친 연관42/42를 통과했다. 확인한 것은 양방향 원문 BYTE와 한글 회신·송신자 주소·빈 패킷·짧은 버퍼10040 뒤 다음 패킷·연결 없는 send10039·브로드캐스트 실제 송신 완료·공유 bind·충돌 시 두 번의 실제 생성/OS 오류·문서별 반납·포트 재개방·준비 중 취소·범위/교차 종류 거부다. 브로드캐스트 수신/서버 탐색의 실제 앱 결합은 이 단계의 완료 주장에 포함하지 않는다.

첫 충돌 검사에서 `[true]` 한 번만 관측되어 Client의 초기 재사용 옵션과 재시도 횟수가 혼동된 결함을 찾았다. 시도 횟수를 따로 두어 실제 `[true,true]` 두 번과 최종 Winsock 오류를 관측했다. Root 기존 UDP 충돌·취소 검사도 다시 통과했다. 최종 lint를 통과했다.

E1703~E1705 묶음 Electron 전체801/801(600.7847619초, 실패·취소·미실행0)을 통과했다. Git 제외 전체 기록은 `elecpj/out/e1705-electron-full.log`다. 이 실행을 다른 단위의 추가 전체 횟수로 중복 합산하지 않는다. 웹 소스/번들은 변경하지 않았고 정기 웹 차례는 E1708(Node26)이다. 다른 채팅의 DN 작업은 stage하지 않는다.

## 남은 연결

현재 단위는 host OS/MessagePort adapter다. renderer 동기 폴링 adapter·현재 Registry 슬롯12·지연 FIFO·observer/receiver·LocalAddress·앱 내장 Root 탐색은 EL-9b6b/c에 남는다. `LocalUdpTransport` 대응표는 이 단위만으로 port로 올리지 않는다. 전체 LAN 로비·전투 완료로도 판정하지 않는다.

후속 E1707: 실제 CPP UDP13관측에 맞춰 Client 직접 send는10057, 오류10040의 source는 실제 송신자 보존, 송신 상한은 선언WORD65535로 교정했다. Root 기본 계약은 유지하며 해당 단위의 과거 검사 결과는 위 기록대로 보존한다. [현행 근거](elecpj-local-udp-owner-1707-20261204.md).
