# E1698 — 연결 실행 장부와 실제 수신기 진입 (완료)

PacketExecutionLedger.cpp/.h(base 9580902335535eccdfbb32b25b04b32f8f108d2a)의 고정128세대와 UINT64 포화 계수를 Electron 모듈로 이식했다. 토큰 재사용도 새 세대이며 닫힘/거부/장치 반납/World 인계 뒤 기존 기록을 지우지 않는다. 최초 거부63/64BYTE·입장 완료·타입별 queued/dispatched·선택 고정 F 주소·guest 진입 API·unbound 직접 진입·invalid/dropped/overflow를 보존한다. JS 계수는 BigInt/BigUint64Array이며 read는 외부 변경을 차단하는 독립 사본이다. 보고 JSON/guest 런타임 실제 연결은 후속 제품 결합 범위다.

SocketPacketDispatch는 웹 공통 RawPacketDispatch/RawPacketFrame의 검증/등록/집합 처리를 상속·사용한다. 즉시/직접 진입만 실제 수신기 호출 직전에 기록하며 Canonical.invoke에서는 중복 기록하지 않는다. 수신 예외에도 시도는 남고 depth/pin은 복구한다. record가 표를 바꾸면 현재 F를 선택하고 payload 변경 뒤 타입을 다시 추론하지 않는다. LocalTcpTransport는 이 분배기로 옮겨 같은0x87 초기 등록/접속 통지 수신기를 유지한다. Node Track 뒤 공개 전에 최초 장부/세대를 발급하며 초기 패킷 보관 성공·Native1 직전·실제 close/최종 반납을 기록한다. 기존 Node의 장부는 rebindHooks로 교체되지 않는다. NULL 직접 호출은 원문처럼 생성 당시 분배기의 Client 장부를 쓴다.

실제 CPP console 도구는 공개 장부와 RawPacketDispatch를 실행하고 PacketExecutionDiagnostics의 전체 보고9개를 채집했다. 빈 장부/같은 token의 다른 경로/기록/최초 거부/무효 입력·guest/unbound/즉시·직접·NULL 호출/예외·NULL F/128슬롯/초과를 JS에서 같은 입력으로 대조했다. fixture SHA e68fd3358174181856fb20c3676eb61d12ce6ce3e63a2b127fd32ed1719afef4, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. MSVC19.52/VisualStudio18 2026 x64다. 원본 게임과 게임 창은 실행하지 않는다. 생성은 tools/native-packet-execution-oracle CMake와 packet-execution-oracle.mjs EXE 새TSV다.

집중11/11(1.2880762초)·관련34/34·lint·대응표/경계 검사를 통과했다. 실제 두 OS 소켓/MessageChannel에서 초기 패킷 보관·Native1·수신·hook 인계·close 뒤 기록도 확인했다. 첫 신규 TCP 검사는 초기 패킷과 명시 패킷을 같은 TYPE로 보내 두 번 호출하면서 한 번을 기다린 입력 오류였다. 초기 패킷을 별도 heartbeat 타입으로 분리해 두 경계를 구별했으며 제품 처리/CPP 기대값은 바꾸지 않았다. native 도구의 enum namespace 오타도 빌드 단계에서 바로 교정했다.

이번은 사용자 지시의 3단위 중 두 번째다. 전체 Electron은 E1699 뒤 실행하고 정기 웹은 E1700 Node26이다. 소켓 지연 FIFO/MOD 입장/이름 조회·개별 bind·backlog/실제 게임 결합은 남으며 LocalTcpTransport 행은 partial을 유지한다. 웹 공통 소스/번들·원본/CD·다른 세션 DN 파일은 수정하지 않았다. Git 제외 근거는 elecpj/out/e1698-{focused-first,focused-final,related,lint,checks,native-build,native-build-final,oracle}.log다.
