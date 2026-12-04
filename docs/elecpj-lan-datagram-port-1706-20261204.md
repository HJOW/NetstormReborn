# E1706 — renderer UDP 완료·폴링 어댑터 (완료)

EL-9b6b를 b1 renderer 어댑터와 b2 현재12/Registry owner로 나눴다. 이 단위는 b1이다. `LanSocketPort.openDatagram(port)`는 같은 보호 MessagePort의 실제 bind 완료 뒤 `PortUdpSocket`을 만든다. TCP의 바이트 큐와 분리하여 수신 대여 하나·완료 데이터그램 하나만 보관하고 한 번의 `receiveDatagram`에 한 패킷만 복사한다. source는 OS recvfrom의 network-endian20BYTE이며 빈 패킷도 실제 주소를 갱신한다. 미완료/미도착0은 caller의 버퍼와 주소를 보존한다.

`send`/`sendTo`는 실제 main/OS 송신 callback의 길이/실패를 기다리는 Promise다. 최초 입력/목적지를 소유 복사하고 caller의 후속 변경이나 buffer detach가 완료 길이 검증을 바꾸지 않게 원래 길이도 고정한다. 원문 연결 없는 send의10039와 이전 OS 오류 수명을 유지한다. close는 같은 문서의 opaque 소켓만 반납하고, 문서 종료는 미완료 read를 성공으로 바꾸지 않고 장치의 후속 호출에 종료 원인을 남긴다. renderer와 모드에 Node API/소켓 객체/fd를 공개하지 않는다.

## 수신 오류의 물리 바이트

CPP `LocalUdpTransport::ReceiveOne`은4096BYTE recvfrom 입력을 재사용하고 오류 통지에도 같은 버퍼 앞부분을 사용한다. E1705 host는 오류 시 빈 bytes만 반환했으므로 b1에서 `udpRead`의 실제10040(짧은 출력)일 때 OS가 덮은 전체 출력 접두도 반환하게 보완했다. 정상 수신·미도착·다른 오류는 기존 폭을 유지한다. 어댑터는 이 바이트를 caller 버퍼에 복사하지만 실패 시 갱신하지 않은 source를 임의 주소로 바꾸지 않는다. 기존 main 집중 검사에도 실제 짧은 수신의 `[1,2]` 접두 단언을 추가했다.

## 검증

실제 Node MessageChannel/OS UDP 집중6/6과 main UDP·TCP 포트/수명·preload·Root UDP/Select를 합친 연관39/39(3.2625616초)를 통과했다. 실제 송수신/소유 복사·주소/경계·빈 패킷·10040 접두/후속 오류·물리4096BYTE·10039·잘못된 범위/외부 주소 거부·개별 close·문서 종료의 미완료 read를 확인했다. 기록은 Git 제외 `elecpj/out/e1706-focused.log`다.

lint와 제품 renderer/host 빌드를 통과했다(`elecpj/out/e1706-lint.log`, `e1706-build.log`). renderer webpack69.904초·host14.762초다. E1705의 Electron801 전체에는 이 단위가 포함되지 않으며 다음3단위 묶음 전체는 E1708이다. 정기 웹 차례도 E1708(Node26)이다. 웹 소스/번들은 변경하지 않았다.

## 남은 연결

실제 현재12/공유 Registry·등록표·observer/수신/지연/종료와 CPP 관측은 EL-9b6b2(E1707), 앱 내장 Root 공지 수신/검색·문서 교체/reload/종료의 실제 창은 EL-9b6c다. 어댑터만으로 `LocalUdpTransport.cpp` 대응표를 port로 올리지 않는다.

후속 E1707: 실제 CPP UDP13관측에 맞춰 Client 직접 send는10057, 오류10040의 source는 실제 송신자 보존, 송신 상한은 선언WORD65535로 교정했다. Root 기본 계약은 유지하며 해당 단위의 과거 검사 결과는 위 기록대로 보존한다. [현행 근거](elecpj-local-udp-owner-1707-20261204.md).
