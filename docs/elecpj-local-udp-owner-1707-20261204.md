# E1707 — Client UDP의 현재12·등록표·수신/반납 (완료)

`LocalUdpTransport.cpp/.h` 기준 `5756ffd5ff23335839974c3c6f2b2aacd7b35618`을 `src/network/local-udp-transport.js`에 이식했다. 같은 Player9·현재 server·Registry/등록표와 실제 상위 hooks를 빌리며 생성은 시계/OS/게임 성공 값을 실행하지 않는다. 실제 bind 뒤 새 Node에 시계를 두 번 읽고 현재12를 공개한다. 교체된 옛 Node·지연/깊이가 남은 Node는 외곽 수거/최종 반납까지 보유한다. OS bind 실패는 원문처럼 현재12만0으로 쓰고 옛 물리를 재사용하지 않는다.

## 수신·송신·수명

- 원문의4096BYTE 입력을 처음에만ff로 채우고, 실제 recvfrom이 덮은 바이트와 송신자20BYTE를 재사용한다. 짧은 헤더는 이번 순회를 멈추는 sentinel이고,0/4096이상/선언과 실제 크기 불일치는 같은 버전 바이트의2번 통지로 연결한다. 폐기 검증7fh/80h는 observer/실제 수신기 전에 제외한다.
- 단일 observer0과 집합 내부의 기록/observer/수신 순서, 원문 시계·heartbeat, 저장된 receiver/source를 쓰는 지연 FIFO를 공유 분배기에 연결했다. 현재 hooks를 바꿔도 Node/같은 FIFO/깊이/주소는 유지한다.
- mutable 송신만 observer1을 실행하고 그 뒤 현재 선언WORD를 읽는다. 실제 송신 완료 뒤 성공/실패 경로 모두 방향1을 기록한다.2번 수신기가 없으면 UDP 실패에서 임의 종료를 만들지 않는다.
- MessagePort의 OS 완료는 비동기이므로 `send`/`sendMutable`/`broadcast`는 실제 완료를 기다리는 Promise다. Registry 가상 송신은 같은 Promise를 owner가 보유하며 최종 dispose가 진행 중 bind/송신/닫힘을 기다린다. 공유 Registry의 다른 backend/옛 세대는 지우지 않는다. 실제 게임 성공/로그인/검색 값을 쓰지 않는다.
- `localAddress()`는 고정 main 연산이 실제 `os.hostname()`을 기존 E1703 OS 첫IPv4 resolver로 조회한다. 숫자 목적지는 LAN/loopback/link-local/전역 브로드캐스트만 허용한다. 첫 주소가 허용 범위 밖이면 후순위 후보를 대신 선택하지 않는다. OS resolver의 외부 접속 가능성은 [E1703 기록](elecpj-lan-name-external-access-1703-20261204.md)과 같다.

## 실제 CPP 관측으로 교정한 adapter

`udp-owner-probe.cpp`는 제품 소스를 바꾸지 않고 같은 실제 CPP owner/Winsock 루프백·현재 socket/Registry를 사용한다. CMake 도구는 별도 `elecpj/out/e1707-native`에 빌드한다. 도구 생성/실행은 게임 창을 띄우지 않는다. 생성자·Open·정상/짧은/잘못된 길이/4096/4097 수신·폐기 검증·직접 send·깊이 대여 close·일반/4097/65535 broadcast의13행을 수집했다.

세 adapter 차이를 이 근거로 교정했다. Client recvfrom의10040에서도 실제 송신자 주소가 남는다. 수신4096과 달리 송신은 선언WORD까지 허용하며4097 broadcast는 실제 성공하고65535는 OS10040으로 실패한다. 연결 없는 Client send는10057이다. E1705~E1706에서 임시로 적용했던 Root 계약10039/수신 오류 주소0/송신4096 상한을 Client 계약으로 고쳤다. `RootSocketDevice` 기본 인수는 기존 R 계약을 유지하며 Root TCP/UDP 검사도 함께 통과시킨다. Node가 제공하지 않는 연결 없는 직접 UDP send 진단은 Client 선택 인수10057로 대응한다. OS 송신 callback 성공으로 가장하지 않는다.

첫 확장 검사에서 실패 시 `publishConnect(12,0)`가 웹 성공 공개 API의0토큰 거부에 걸렸다. 원문 UDP 실패의 직접0 store를 같은 실제 cleanup 표에 적용해 교정했다. 검사 teardown도 오류 시 포트/세션을 반드시 반납하게 바꿨다. 두 미종료 진단 프로세스는 명령줄/PID를 확인해 이 검사의 자식만 중단했으며 다른 채팅의 프로세스/변경은 보존했다. 실패/중단 실행은 통과로 세지 않는다.

## 검증

실제 CPP13행과 JS 상태/효과가 모두 일치한다. OS 임의 포트와 소켓 토큰 숫자만 정규화하며 IPv4·프로토콜·flags·두 초기 시계·수신 시계·depth·오류·observer/기록/수신/close/free 순서는 그대로 대조한다. fixture SHA-256은 `8a6ef1ede927021a970c843d189674c3ec104f0dce9a9359d2d44558080bf622`다. 소스/라이브러리 입력 해시는 옆 JSON에 기록하고 LF/fixture 바이트는 `.gitattributes`로 고정한다.

owner 집중9/9(0.4475868초), UDP/MessagePort/이름 조회·Client TCP/MOD 입장·Root TCP/UDP/Select 연관81/81(4.1512676초)을 통과했다. 실제 집합 내부 순서·observer에서 close·중첩 Poll 거부·bind 실패 후 옛 물리 보존·지연 receiver/source 복원·공유 표 세대/준비 취소·자기 hostname 조회도 확인했다. 최종 lint·제품 renderer/host 빌드(68.297초/10.280초)를 통과했다. 관측 probe를 LF로 정규화해 재빌드·재수집한13행도 바이트 동일이며, 신규 fixture 메타데이터의 입력 SHA를 갱신하고 집중9/9(0.4540918초)을 다시 통과했다. 기록은 Git 제외 `elecpj/out/e1707-owner-final.log`, `e1707-related-final.log`, `e1707-lint-final.log`, `e1707-build.log`와 CMake/관측 로그다.

`LocalUdpTransport.cpp` 대응표는 todo에서 partial로 올린다. owner 라이브러리/실제 소켓은 연결했지만 내장 Root 공지·서버 탐색의 실제 앱 결합(EL-9b6c)과 실제 Client 수명(EL-9b5d3)이 남았다. 다음 단위는 E1708 앱 결합이며 E1706~E1708 Electron 전체·정기 웹 Node26도 그때 수행한다. 웹 소스/번들·원본/CD·다른 채팅 DN 변경은 수정하지 않았다.
