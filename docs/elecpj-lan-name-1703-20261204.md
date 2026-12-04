# E1703 — 실제 OS 첫 IPv4 이름 조회 (완료)

LanIpv4Name.cpp/.h와 Client ConnectNew/ConnectPeerText의 hostname 경계를 이식했다. main/lan-name-resolver.js는 빈 이름/79UTF-8 BYTE 초과/NUL을 OS 호출 전에 거부하고 OS의 첫 IPv4 하나만 LAN 범위로 검사한다. 뒤의 다른 사설 후보를 찾아 선택 순서를 바꾸지 않는다. Node의 family4/all:false/order:verbatim을 사용하며 OS hosts/시스템 조회를 거치는 플랫폼 적응이다. 별도 DNS 서버나 DNS resolve4 경로는 만들지 않는다. 관련 API/반환 순서와 OS 조회 방식은 [Node 공식 문서](https://nodejs.org/api/dns.html#dnspromiseslookuphostname-options)를 확인했다. Node getaddrinfo와 C++ gethostbyname의 OS별 별칭 해석 전체를 동일하다고 세지 않고 현재 고정15입력으로 대조했다.

같은 문서 MessagePort의 고정 resolveName 연산은 이름 문자열만 받아 복사한 IPv4 네 BYTE 또는 대응 오류 번호만 반환한다. Node/DNS 객체/옵션/서버 지정은 renderer에 전달하지 않는다. 기존 현재 소켓 준비 비영 재사용은 이름/포트/초기 packet을 읽기 전에 수행한다. 잘못된 숫자 축약/숫자 문자열은 DNS 이름으로 재해석하지 않고 엄격한 네 필드 parser로 거부한다. hostname은 먼저 조회하고 성공 뒤 포트를 검사하여 원문의 LastError 갱신 순서를 보존한다. 이름 조회 실패는 기존 Node/복제를 보존하고 false이며 외부 첫 주소는10013/LAN 거부다. PeerText의 tcp,·쉼표·콜론·첫 NUL 처리는 재사용 뒤 기존 순서를 유지한다.

CPP console은 실제 ResolveLanIpv4Name/gethostbyname을15입력에 호출했다. 빈/80BYTE/NUL/한글81BYTE, localhost, loopback/사설/link-local 경계·public/wildcard/broadcast 숫자 문자열이다. 프로그램은 TCP/UDP 접속이나 게임을 실행하지 않는다. Node 실제 OS 결과의 주소4BYTE/오류를 전체 대조했다. Fixture SHA 67f5a36a1ef311ad4973e7036a8aa71e6afad1904ad3aaeb2497db2d6f5a66d3, CPP 본문 SHA f766f59d1bec2e3404383c698896b8a3969e326aecafc97ff262c69a0c0bc4c0, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. 기준 체크아웃9580902335535eccdfbb32b25b04b32f8f108d2a(해당 파일 마지막 변경8f8a9f2219a6bd45b9f7ca47bc928b36829b3e40), MSVC19.52/VisualStudio18 2026 x64다. tools/native-lan-name-oracle CMake와 lan-name-oracle.mjs EXE 새TSV로 관측을 재생성한다.

집중13/13(1.2977473초)·관련67/67(2.6346577초)·lint·대응표/경계 검사를 통과했다. 실제 MessageChannel/Node TCP에서 localhost/peer 접두 조회→접속→7BYTE 송수신과 이전 OS 오류의 성공 이름 조회 후0 갱신을 확인했다. 실패 입력/숫자 축약/이름 성공 뒤 포트 실패 순서는 Player/현재 표/clock/초기 복제를 바꾸지 않는다. E1702 묶음 Electron789 뒤 변경이며 사용자 지시대로 다음 전체는 E1705, 정기 웹은 E1704 Node26→Node22다. 웹 공통 소스/번들은 수정하지 않았다.

bind/backlog31·실제 게임 Client/MissionNetwork/Meta/로비 결합은 남으며 LocalTcpTransport 전체는 partial이다. 새 이름 조회의 OS resolver 경계는 [별도 접속 기록](elecpj-lan-name-external-access-1703-20261204.md)에 명시했다. 원본/CD·다른 세션 DN 파일은 수정하지 않았다.

Git 제외 근거: elecpj/out/e1703-{native-build,oracle,focused-first,related,lint,checks}.log.
