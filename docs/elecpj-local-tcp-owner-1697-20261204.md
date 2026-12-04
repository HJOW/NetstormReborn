# E1697 — Client TCP의 실제 현재 노드·분배·수명 (완료)

src/network/local-tcp-transport.js는 cpppj LocalTcpTransport.cpp base 9580902335535eccdfbb32b25b04b32f8f108d2a의 일반 TCP owner를 실제 LanSocketPort에 연결한다. 같은 Player9/현재 server/장기 Registry/등록표를 빌리고 생성은 소켓·시계·파일을 실행하지 않는다. 같은 물리 PacketConnection/현재 token을 보존하며 초기 received/heartbeat는 원문처럼 두 번 따로 읽는다.

현재 slot의 준비 비영은 새 주소/포트/초기 packet 검사보다 먼저 재사용한다. 새 connect는 실제 OS 완료 뒤 Node를 만들고 현재 슬롯을 공개한 다음 초기 packet을 복제한다. 빈 C++ span은 JS null로 전달한다. OS 실패는 원래 오류 번호/false이며 기존 칸을 먼저 지우지 않는다. CPP TCP16 주소와 하위 R client flag4는 host adapter에서 분리한다. b/legacy mode를 실행하지 않으며 상위 주소는 AF_INET/TCP20BYTE로 정규화한다.

pending→owner 재배치와 Native 진단 뒤 현재 token 선택·일반 aggregate 초기화/Native 전체 송신 초기화를 구별하고 수신 접두는 보존한다. 단일 observer0/집합 내부 observer·송신 observer1·현재 Player gate/콜백 뒤 현재 칸 재조회·방향1 기록을 같은 분배기에 연결한다. pending 한 번→정상0..21 반복과 정상 번호만 Flush를 유지한다.

callback 대여/connection.depth 뒤에만 같은 close/free를 실행한다. 소켓 논리 close를 hook보다 먼저 요청하고 retired 물리는 외곽 Poll 뒤 수거한다. hooks 인계는 같은 Node/소켓/버퍼를 유지한다. 최종 dispose는 자기 모든 세대/alias만 반납한다. host write 완료를 아직 소비하지 않았으면 수신 분배를 미뤄 송신 잔량 재초기화 순서를 지킨다. 준비 시점은 MessagePort 플랫폼 적응이며 C++ syscall의 즉시성과 같다고 세지 않는다.

집중7/7(CPP11관측 포함)·연관30/30(2.1655912초)·lint 통과다. 실제 Node MessageChannel/TCP 왕복·pending/물리·Player/폐기 gate·observer close·수신 중 close/중첩 Poll 거부·hook 교체·기존 Editor backend 재사용·OS bind/접속 실패·WORD 범위를 확인했다. 게임 성공/로그인 flag는 쓰지 않는다.

CPP11관측은 실제 Adopting/현재 Registry/Assign/Native Assign/Close/overflow/Rebind·공통 buffered callback이다. 실제 Winsock TCP 소켓을 만들되 접속/게임은 실행하지 않고 지정 bookkeeping 상태를 배치했다. public Node/표/현재 객체 정체성·callback 순서/depth/flags·시계/오류·partial output/수신 접두를 대조한다. OS port/opaque token 숫자는 정규화하고 native ready/stream syscall 동일성으로 세지 않는다. 실제 스트림 왕복은 JS 소켓 집중 검사다.

Fixture SHA f91acf1feeb3acc78ac9f253aee1bc7485710193c8c26a7abab23fe25dafca20, CPP 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73이다. MSVC19.52/VisualStudio18 2026 x64이며 probe LF/fixture BYTE를 속성으로 고정했다. 생성은 CMake tools/native-tcp-owner-oracle와 tcp-owner-oracle.mjs EXE 새TSV다.

최초 집중 검사에서 CPP TCP 주소의 R client flag 변환과 빈 span/빈 배열의 NULL 차이를 교정했다. 테스트의 Editor 정리 API명/두 초기화 clock4회·가변 길이 등록(4는 최소가 아닌 정확한 길이) 입력도 원문에 맞췄다. 기대 wire/CPP fixture는 바꾸지 않았다.

남음: ConnectionExecution·지연 FIFO, MOD 입장/고정 정책/대기 제한/World 인계, hostname 첫 IPv4·개별 bind/Client backlog31, MissionNetwork/MetaConnectionRuntime/Composite·실제 게임 Client 결합. 이 단위는 일반 TCP 기반 완료이고 LocalTcpTransport 전체는 partial이다. 사용자 지시대로 집중/연관/lint로 마감하며 다음 Electron 전체는 E1699, 웹 정기는 E1700이다. E1696 묶음751/웹26·22 뒤 별도 변경이다.

Git 제외 근거: elecpj/out/e1697-focused-{first,second,third,fourth,cpp}.log, e1697-related.log, e1697-lint.log, e1697-native-build-final.log, e1697-oracle.log. 원본/CD/웹 소스·번들·다른 세션 DN 변경은 수정하지 않았다.
