# E1643 — R 전송 노드·외곽 대여·패킷 내부 정책

EL-9a2의 `TransceiverInternals.h`(`d1e53e49c64d089a8e531d531e17434d7130d83e`)를 `elecpj/src/root/transceiver-internals.js`로 옮겼다. 같은 공유 PacketConnection을 쓰되 Node마다 독립 연결/주소/읽기·쓰기 버퍼를 갖는다. 최초 token/논리 크기/수락 크기/timeout 예외/수신 부분 길이는0, 예약 offset4·집합 경계0·signed writeLimit100000과 listener/소멸/반납 상태를 보존한다. 실제 socket/ff 할당/두 시계 캡처와 표 공개는 Transport owner 후속이다.

`RootTransceiverCallGuard`는 실제 owner의 현재 activeCalls를 올리고 정상/예외/await를 포함한 finally의 명시 release에서 내린다. 마지막 대여가 복귀했을 때만 현재 owner의 collect를 호출한다. JS에 자동 소멸자가 없어 release는 멱등이며 CPP의 RAII 종료 위치를 호출자가 명시한다. `needRootTransceiver`는 선택된 callback만 요구한다.

헤더 helper는 최소4BYTE 물리를 확인하고 BYTE0·주변 저장소를 보존해 타입/하위 WORD만 쓴다. 폐기 검증은 단일7f/80 또는 현재 선언 집합 내부의7f/80을 차단한다. 짧은 헤더·내부 길이/꼬리·중첩 집합은 명시 거부하며 선언 뒤의 후행 저장소는 읽지 않는다. 첫 폐기에서 복귀하면 뒤의 손상/중첩 경로를 앞당겨 검사하지 않는다.

집중5/5(1.025초)에서 독립 초기 상태·view/원문 헤더 폭·단일/집합/후행/첫 폐기·손상 입력 불변·중첩/예외/await 대여와 최종 현재 수거·선택 장치 누락을 확인했다. 실제 OS/CPP 실행/앱 서버 증거로 세지 않는다. E1642와 같은 고정 작업본의 Electron484/484(524.488초)·lint가 통과했고 실패·취소·미실행0이다. 대응표는 내부 계약을 port로 판정한다(210행/todo133·partial3·port46·skip12·adapt15·제외1). 이 단위는 헤더의 내부 계약이며 실제 TransceiverTransport/Receive/Send가 연결된 완료와 구별한다.

웹 소스/번들은 변경하지 않았다. 증거는 Git 제외 `elecpj/out/e1643-focused.log`, `e1643-lint.log`, `e1642-1643-electron-full.log`다. 다음 Transport owner에서 같은 Node·guard·헤더·폐기 helper를 재사용한다. E1640 Node22는 계속 실행 중인 별도 검사다.
