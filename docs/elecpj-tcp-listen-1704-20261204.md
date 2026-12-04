# E1704 — Client 개별 bind/backlog31 (완료)

LocalTcpTransport.cpp::Listen/StopListening의 개별 IPv4 bind/기존 리스너 재사용/오류/기존 peer 수명을 이식했다. Owner는 기존 listener가 있으면 이름/포트를 재해석하기 전에 반환한다. 새 bind는 엄격한 네 숫자 필드의 wildcard 또는 loopback/RFC1918/link-local만 허용하고 leading zero는 원문처럼 숫자로 해석한 뒤 정규화한다. 실제 OS bind/포트 충돌 실패는 대응 Winsock 코드로 남기며 listener를 성공으로 공개하지 않는다.

고정 listenClient MessagePort 연산은 포트와 IPv4 네 BYTE만 받아 main에서 Client backlog31로 연결한다. caller가 임의 Node listen 옵션을 지정할 수 없다. RootSocketDevice.listen의 기본 인수는 기존 wildcard/backlog4이며 Client가 선택한 bind/31만 명시 전달한다. 실제 Node Server.listen을 그대로 실행하면서 인자를 관측한 검사로 Root 기본4/Client31을 구별했다. [Node 공식 문서](https://nodejs.org/api/net.html#serverlistenoptions-callback)의 backlog는 OS가 적용하는 대기열 요청값이므로 커널의 실제 수용 개수가 항상31이라고 세지 않는다.

StopListening은 새 수락만 중단하고 이미 반환한 peer/현재 Registry Node를 보존한다. 실제 loopback에서 listener 반납 뒤 같은 peer로5BYTE를 수신했다. 다른 Root TCP/UDP/Select/동일 핸들 이전 검사도 유지했다. Source 바이트/게임 성공 flag를 써서 bind/접속 성공을 만들지 않는다.

CPP console은 실제 Client Listen의 wildcard/loopback/기존 listener 관문/leading zero/public 거부/잘못된 숫자/0포트/미할당 사설 주소/중복 bind/accepted peer 유지9관측을 채집했다(기존 listener 관문은 loopback 사례에 포함). 실제 OS 포트 숫자는 존재 여부로 정규화하고 예외 여부/공개 상태/마지막 오류/기존 peer를 대조했다. 미할당 주소10.254.253.252의10049는 실행 PC의 OS bind 결과다. Fixture SHA 7766e2218e694f7833628d0f72d651efefd145ee5e0248e71a852e847ef9065b, CPP 본문 SHA b0a7ee830fe455c8bef16bee4b9fce7b2bef54c1f8df9c8a18347b44d7a72729, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. 기준9580902335535eccdfbb32b25b04b32f8f108d2a, MSVC19.52/VisualStudio18 2026 x64다. tools/native-tcp-listen-oracle CMake와 tcp-listen-oracle.mjs EXE 새TSV로 재생성한다. 게임/원본 게임 창은 실행하지 않는다.

집중32/32(3.3867827초, CPP9 포함)·관련87/87(7.2591854초)·lint를 통과했다. 기존 Root 기본 bind/오류/취소/실제 송수신/UDP/Select/핸들 이전도 포함한다. 정기 웹 Node26 7,143/7,143(1069.2177814초)→Node22 7,143/7,143(667.9759999초)을 순차 통과했으며 각각 실패/취소/미실행0이다. 검사 중 대상 소스/번들을 고정했고 검증 종료 뒤 고정은 해제했다. 대응표210행(port85/adapt21/partial4/todo87/skip12/-1)·경계57파일/직접 throw29곳·15파일 검사도 통과했다. Electron 전체는 사용자 지시의3단위 주기대로 이번에 반복하지 않고 다음 E1705다.

2026-12-04 사용자 요청에 따라 E1704 정기 검사/문서 반영/로컬 커밋을 마친 뒤 goal을 일시 중지한다. 전체 목표는 미완료다. 재개 지점 E1705 EL-9b6 UDP 탐색 전송에는 착수하지 않았다. 이후 EL-9b7 MissionNetwork/MetaConnectionRuntime/복합 전송→EL-9b5d3 실제 게임 Client 생성/수명 연결 순서다. 다음 Electron 전체는 E1705, 다음 웹 전체는 E1708 Node26·E1712 Node26→Node22다. 실제 게임 Client 생성/수명 연결은 MissionNetwork/MetaConnectionRuntime/복합 전송 뒤이며 LocalTcpTransport 전체 행은 partial을 유지한다. 원본/CD·웹 공통 소스/번들·다른 세션 DN 변경은 수정하지 않았다.

Git 제외 근거: elecpj/out/e1704-{native-build,oracle,focused-first,focused-cpp,related-first,related-final,lint,checks,web-node26,web-node22}.log.
