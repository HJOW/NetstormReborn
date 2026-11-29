# Native/guest 진입 보존 장부

`packet_execution`은 `Netstorm.exe`의 전체 `netstorm_report`에 포함되는 Client 수명의 읽기 전용 JSON이다. World·로비·MOD runner가 종료돼도 기록을 지우지 않는다. 짧은 camera-only 보고에서는 큰 진단을 생략한다. 별도 MCP 설정/초기화 명령은 없다.

## 창 없는 검사 실행 파일

```powershell
cpppj/build/bin/Release/netstorm_packet_execution_tests.exe
cpppj/build/bin/Release/netstorm_packet_execution_tests.exe --list
cpppj/build/bin/Release/netstorm_packet_execution_tests.exe --filter PacketExecution
```

이 보조 EXE는 고정 장부와 제품의 실제 패킷 분배·지연 큐·Client 반납/JSON 직렬화를 검사한다. 게임 창을 열거나 사용자 게임 상태를 주입하지 않는다. 실제 loopback TCP 입장 검사는 기존 `netstorm_mod_lan_admission_tests.exe`, 실제 QuickJS runner 검사는 `netstorm_mod_session_tests.exe`를 사용한다. `--list`·`--filter`는 공통 검사 실행기의 옵션이다.

## 보고 해석

- `version=1`, `capacity=128`, `typeCount=138`이다. 타입1..137을 지원하며0은 알려지지 않은 타입이다.
- `nodes`는 발급 순서의 접속 장부다. `generation`은 이 Client에서 고유하며 `token` 재사용과 구별한다. `channel`은 `lobby`·`game`·`meta`다. TCP 노드만 이 장부에 생성하며 UDP/내부 전송 전체의 접속 추적으로 확대 해석하지 않는다.
- `admissionRequired`, `admissionReady`, `rejected`, `closed`는 각각의 사실을 보존한다. 뒤의 닫힘이 앞의 진입을 지우지 않는다. 최초 `rejectionCode`·`rejectionId`도 남는다.
- `nativeConnect`는 Native type1 분배 **시도**다. `connectPacketStored`는 초기 패킷의 실제 복제 게시 누계이며, 타입63h 보증이나 receiver 큐 게시가 아니다.
- `queued`는 지연 ring 게시 완료, `dispatched`는 실제 선택 F 진입 시도다. 예외/재시도도 진입 계수에 남는다. `queuedByType`·`dispatchedByType`은 선택 타입별 양수 항목 목록이며 payload 변경 뒤의 타입을 추정하지 않는다. 마지막 고정F는 `lastQueuedEntry`·`lastDispatchedEntry`다.
- 연결이 없는 직접 호출은 `unboundDispatched`·`unboundByType`·`lastUnboundEntry`로 구별한다. 이 값은 transport가 같은 Client 장부를 제공하는 직접 경로의 범위다.
- `guestCreateEntered`·`guestRegisterEntered`·`guestStartEntered`는 실제 게임 MOD runner의 runtime 생성 시도·등록·sessionStart 진입 누계다. 별도 비실행 패키지/AST 검증기의 생성 횟수가 아니다. 다음 전투/새 runner도 같은 Client 누계에 더한다.
- `dropped`, `invalid`, `overflow` 중 손실이 있으면 그 보고만으로 실행 부재를 주장할 수 없다. 용량 초과는 예전 접속을 덮지 않으며 새 프로세스는 새 장부를 가진다.

실제 불일치 검증은 새 거부 세대의 Native1/전체 queued·dispatched0과 cleanup 뒤 유지, 예상 거부 코드/ID, 정상 상대가 계속 입장하는지를 함께 확인한다. 새 복구 프로세스의 guest 세 계수는 절대0을 확인한다. 이미 정상 VM이 있는 호스트는 실패 시도 전후 증가량0을 비교한다. 현재 `active=0`이나 해당 패킷의 로그 부재만으로 대신하지 않는다.

[구현/원본 경계/검증 근거](../exe/cpp-packet-execution-1424-20261130.md)·[실제 TCP 봇 사용법](cpp-lan-opponent-guide.md).
