# CPP1424 cleanup 이후 Native/guest 진입 계수

2026-11-30 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. CP-MOD-5b3b의 관측 기반 단위다. 원본/디컴파일 파일 변경과 재디컴파일는 없다. 제품1424/11.01의 Release 빌드·최종 집중79/79·실제 MOD/off 두 쌍의 TCP/MCP를 확인했다. 이 기반을 전체 실제 불일치 관문 완료로 세지 않는다. EXE SHA-256은 `483cf75857424405a5572fc0258f9ea641f5e4509d962d2b7c61eaf13ac42d9f`다.

## 필요한 증거

`raw_packets`는 type1과 receiver 진입을 모두 기록하지 않는다. World/runner가 cleanup된 뒤의 `active=0`은 이전 실행 부재를 증명하지 못한다. 별도 로비 registry의 token도 다음 로비에서 재사용된다. 따라서 Client 수명의 고정 장부가 발급하는 접속 세대를 사용한다.

`ClientConnectionGlobals`는 최초128접속·138타입의 고정 장부 하나를 마련한다. 각 TCP Node는 Track 성공 뒤 공개 전에 장부/생성 세대를 고정한다. 토큰과 별개로 로비/게임/메타·incoming·합의 필요/완료·최초 거부 코드/ID·닫힘을 보존한다. 삭제/reset 입구는 없다. 용량 초과는 기존 기록을 덮지 않고 dropped, 잘못된 입력은 invalid, 포화는 overflow를 남긴다. 이 손실이 있는 보고로 실행 부재를 주장하지 않는다.

| 계수 | 실제 기록 경계 / 의미 |
| --- | --- |
| nativeConnect | Notify의 Native type1 분배 직전. 필터/NULL F/후속 예외를 포함한 시도이며 배송 완료가 아님 |
| connectPacketStored | 원래 초기 패킷 복제/registry 게시가 정상 완료된 뒤. 타입을 보증하지 않는 전체 보관 누계이며 receiver 큐와 구별 |
| queued | 원래 지연 Entry를 ring에 게시하고 write 위치를 옮긴 뒤 |
| dispatched | 저장F 또는 실제 즉시/직접 receiver 호출 직전. 예외도 남고 선두 재시도는 별도 진입 |
| guestCreateEntered | 실제 검증 패키지의 ModRuntime 생성 시도 직전 |
| guestRegisterEntered | 실제 Register 직전. guest 모듈 평가는 이 안에서 시작함 |
| guestStartEntered | 생존 모드의 실제 sessionStart dispatch 직전 |
| unboundDispatched | 실제 연결 없는 직접 호출의 진입. 타입별 누계를 별도로 보존 |

타입별 배열은 payload 변경 뒤의 `packet[1]`이 아니라 이미 선택한 receiver 타입을 사용한다. 지연 Entry는 원래 선택한 F의 nativeEntry와 장부/세대만 함께 보존한다. 새 Runtime/lease/World pin을 추가하지 않는다. Canonical::Invoke에 중복 계수를 넣지 않는다. NULL 연결은 역참조하지 않는다. 기록은 고정 메모리만 쓰고 콜백/OS·시계·RNG를 호출하지 않는다. JSON 할당은 전체 MCP 보고의 `packet_execution` 직렬화에서만 수행한다.

## 원본 대조

- `extracted/refined/originals/Netstorm.c:174652`의004df010은 ring 게시/쓰기 위치 전진을 끝낸다. NULL F와 즉시 호출의 반환0을 큐 성공으로 세지 않는다.
- 같은 원문174975 부근의004df5e0은 저장 F/sender/주소/버퍼를 사용한다. 배송 시 현재 G 재조회나 Validate/observer를 더하지 않는다. 예외 뒤 주소/깊이 복구와 선두 보존은 기존 구현 그대로다.
- 같은 원문178304의004e2f00은 Native1에서 보관 버퍼를 send→free→0한다. 초기 복제는 그보다 먼저 일어나므로 admission 거부 뒤에도 보관 누계1과 receiver 진입0이 함께 성립할 수 있다.
- `ModRuntime.cpp`의 생성자는 원문만 보관하고 Register에서 실제 모듈을 평가한다. 생성 시도까지 별도 기록하므로 실패한 생성도 VM 부재로 숨기지 않는다.

## 검증/재개

Release 첫 전체 빌드는 성공했다. 집중 첫79개에서 새 runner 검사2개가 잘못된 fixture 미션 식별자로 실패했다. 실제 계약의 `session-2`로 고친 두 번째 검사에서 남은1개는 허용되지 않은 종료 사유 `test`로 실패했다. 실제 허용값 `leave`로 고쳐 세 번째 runner17/17이 통과했다. 제품 코드 수정 없이 검사 입력만 교정했다. 장부/실제 분배19·입장23·로비10·runner17·MCP10의 **최종79/79**다. 로그 `extracted/cpp-packet-execution-1424/`의 build1~3·각 tests1 및 runner tests2~3에 최초 실패도 보존한다. 실제 게임 MCP는 같은 출력 루트의 `mod-live`·`off-live`에서 확인했다.

다음5b3b2에서는 실제 로비와 다른 진짜 전투에 대한 기존 ID 복구의 네 구성 차이를 재현한다. 새 거부 세대의 Native1/전체 receiver queued·dispatched0과 cleanup 뒤 보존을 확인한다. 새 복구 프로세스의 guest 생성/등록/시작은 절대0, 이미 VM이 있는 B host는 시도 전후 증가0으로 검사한다. 호스트가 정상 상대를 계속 받을 수 있는지도 대조한다.

관문에서 전체 receiver0은 **새 거부 TCP 세대 안의 모든 F**를 뜻한다. 이미 동작하는 다른 TCP/UDP/내부 끝점 전체의 F 부재를 뜻하지 않는다. 현재 unbound는 같은 장부를 전달한 직접 경로의 범위이며 다른 wrapper 전체를 포괄하는 전역 부재 증거로 쓰지 않는다. 실제 게임의 정상 상대 대조는 B의 기존 ID 복구이며 새 ID 중도 참가를 추가하지 않는다(D9).

## 실제 MCP와 완료 범위

- MOD 켜짐/setup.cfg 기본simul=1과 MOD 꺼짐/명시simul=0의 실제 두 게임 쌍이 모두 시작·동일 초기 월드/참가자·정상 종료를 통과했다. MOD 쌍은 기존 probe의 합의 seed/RNG·실제 사제 선택도 확인했다. 네 프로세스 모두 종료0이다.
- 각 실제 `name-prompt.tsv`는 node0·guest 생성/등록/시작0, `roster.tsv`는 node1·guest0이다. 전투 보고는 node2이며 닫힌 로비 node의 Native1/F 진입 기록이 남는다. 새 게임 node의 Native1 시도는1이고 실제 queued/dispatched도 양수다.
- MOD 켜짐의 두 Client 모두 guest 생성/등록/시작1/1/1이며, 꺼짐은 게임 중에도0/0/0이다. 네 Client의 dropped/invalid0·overflow=false를 확인했다. 이 양수 대조는 실제 계측 경계가 연결됐음을 보여 준다.
- 원본/CD/보호3,232파일과 격리 실행 자료1,393파일은 SHA-256 불변이다. 실제 게임을 모두 종료한 뒤 인계한다.
- 독립 검토는 위 TCP 세대/guest 범위에서 추가 결함을 찾지 못했다. 비TCP wrapper 전체를 통한 전역 F 부재로 확대할 수 없다는 제한을 문서화했다. 이번 단위는 실제 게임의 네 불일치를 실행한 결과가 아니며5b3b2는 남아 있다.

[기계 판독 근거](../../cpppj/packet-execution-1424.json)·[검사 EXE/보고 사용법](../testing/cpp-packet-execution-guide.md).

변경31파일의 엄격 UTF-8/후행 공백, 문서 상대 링크197개와 LEFT_JOBS.md의 CRLF를 확인했다. 전체 diff 공백 검사도 통과했다.
