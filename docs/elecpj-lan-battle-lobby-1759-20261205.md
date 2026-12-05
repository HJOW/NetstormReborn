# E1759 — 실제 LAN 대기실 TCP/MOD·명단·시작 합의

EL-9c4a2의 LanBattleLobby를 실제 LocalTcpTransport·별도 연결표/포트와 같은 Player1620BYTE·장기 owner·벽시계/Client 실행 장부에 연결했다. E1758의 wire/불변 광고 경로를 사용한다. 제품 LAN 선택/로비 화면·메인 메뉴 노출·두 앱 GUI·Native 전투 인계는 c4b/c3c4b~c와9d~e에 남긴다. 2026-12-05 사용자 요청에 따라 이 단위의 검증·문서·커밋을 마친 뒤 목표를 일시 중지한다.

## 실제 제어와 반납

생성은 소켓/시계를 실행하지 않고 실제 Player/강한 수명/MessagePort 채널만 빌린다. Host/Join은 이름/포트/ID를 검사한 뒤 전용 registry/TCP를 만든다. 게임의 Player flags·Ready·loaded·World/State는 쓰지 않는다. 제어는 현재 실제 token의 직접 가상 송신이며 Native 게임 Player gate와 구별한다. 클라이언트는 실제 OS 접속과 선택 MOD 합의 뒤에만 Join을 보낸다.

빈 MOD도 명시할 수 있고 고정 원문·신뢰 API/수학 구성과 host 전투 ID를 입장 단계에서 합의한다. 불일치는 고정 원인 코드로 거부하며 Native 연결/guest 실행을 합성하지 않는다. 개별 경고와 fatal을 분리하고 같은 host가 다음 정상 구성을 기다리며 Client 장부도 이어 쓴다.

고유 슬롯/ID·32BYTE 이름/30BYTE 주소를 원문15+71×N Zone으로 작성한다. 최대8명의583BYTE를512BYTE로 자르지 않는다. 자기/각 상대의 실제 광고 게임 포트를 불변 경로에 고정하고 client의 자기 listen과 host 대상 포트를 구별한다. 실제 모든 ACK와 송신 잔량0 뒤에만 요청을 한 번 인계하며, 이미 합의한 요청은 제어 연결을 닫아도 보존한다.

대기 이탈은 명단을 갱신하고 ACK 전 이탈은 fatal이다. 미가입 pending/접속30초·시작20초는 원문 벽시각으로 판정한다. 잘못된 역할/명단/전투 ID/광고 포트는 해당 연결만 닫고 ACK/전투 인계로 진행하지 않는다. 공개 명단/경로는 caller가 바꿀 수 없는 값 뷰다.

CPP 동기 OS 호출은 JS에서 실제 Promise 완료까지 빌린다. 준비 중 취소/종료는 늦게 열린 listener/socket까지 닫고 최종 OS 반납을 기다린 뒤 장기 owner를 놓는다. Poll/callback 중 최종 반납은 막고 종료 재호출은 같은 Promise를 반환한다. 채널은 상위 Client 소유로 남기며 자기 소켓만 닫는다.

## 독립 CPP 관측

수정 없는 LanBattleLobby.cpp/LanBattleRoutes.cpp를 직접 컴파일해 현재 실제 CPP 라이브러리/DLL과 링크했다. 공개 Host/Join/Start/Poll/Close/TakeBattle과 자기 loopback TCP만 실행하며 GUI/게임·원본 실행 파일·guest entry는 실행하지 않는다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

12사례/86상태/98행은 단독 host·완료 후 close, 기본/빈/활성 MOD의 두 끝, 중복 ID·MOD 버전/목록 거부 후 정상 입장, 대기/ACK 전 이탈·시작 기한과 최대8명을 포함한다. 상태/오류·명단/전체 Zone·서버 주소/서로 다른 광고 포트·고정 MOD 구성·한 번 요청과 각 actor의 Player1,620BYTE 전체, 모든 발급 세대의 장부/타입별 uint64 계수·거부/닫힘/guest 진입을 대조한다.

OS가 배정한 제어 listen 포트는 명시 입력으로 기록하고 JS 재생 때 새 실제 포트로 대응한다. 그 입력을 보관하는 client serverAddress의2/3번 BYTE만 바꾼다. Player/게임/장부·힙·다른 주소/포트/실패 마스크는 없다. 동기/IPC의 거부 수신·반납 시점 차이는 실패한 대기실의 공개 Close를 양쪽에서 실제 호출하고 host의 닫힘이 확인된 rejected-closed 체크포인트로 고정했다. 임의 대기나 성공/closed 비트 변경으로 맞추지 않았다.

초안을 먼저 대조한 뒤 새 JSONL을 wx로 동결했다. SHA-256은 8caced219b7e926e43ec0b2ef21e524148de89b0f4e9817f3e36a08d0d7e831f다. JSON은 실제 CPP/헤더·라이브러리/EXE/DLL·공통 원문/신뢰 자료·probe/collector/CMake와 재생 입력 해시를 보존한다. checkout은 원시 BYTE/LF를 고정한다.

```powershell
cmake -S elecpj/tools/lan-battle-lobby-oracle -B elecpj/out/e1759-lobby -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1759-lobby --config Release
node elecpj/tools/lan-battle-lobby-oracle.mjs elecpj/out/e1759-lobby/Release/lan-battle-lobby-oracle.exe 새JSONL
node --test elecpj/tests/lan-battle-lobby.test.mjs elecpj/tests/lan-battle-lobby-cpp.test.mjs
```

## 검증과 마감

추가 실제 Node OS/MessagePort 검사는 생성/이름/포트, 구성 합의/버전 거부 뒤 정상 입장, 9번째 거부·8명의 전체 ACK, pending/접속/시작 timeout, 잘못된 Join·Welcome 뒤 잘못된 Roster/Start 전투 ID와0/변경 광고 포트의 ACK 전 거부, 변경 없는 Player/Native/guest 값, 완료 요청과 listen 중 종료·같은 포트 재사용을 포함한다.

집중17/17(3.2291356초), Node22 집중17/17(3.4910575초), 기존 TCP/MOD·장부/wire·Fort 선택/이름/Connect·대응표/경계·웹/EL 분리 관련71/71(14.3475713초)와 lint·최종 전체 빌드52.843/11.244초를 통과했다. 제품 선택 caller는 아직 연결하지 않아 Electron 번들은6,398,653BYTE다. 공유 웹 소스는 바꾸지 않았다. 최근 웹 전체는 E1756 Node26 7,171/7,171·E1752 Node22 7,171/7,171이며 다음 웹 Node26/22 전체는 E1760이다.

정기 Electron 전체 **1,032/1,032**(365.4174203초)을 통과했다. 실패·취소·미실행·todo0이며 다음 Electron 전체는 E1762다. 이 단위 검증을 마감하고 인수인계/커밋 후 사용자 요청대로 목표를 일시 중지한다.

대응표의 LanBattleLobby는 port이며 전체211행 port100/adapt25/partial4/todo69/skip12/-1(mp는 port19/adapt3/partial2/todo50)이다. 공유 경계57파일/직접 throw29곳·15파일은 유지한다. 제어 백엔드 a1/a2는 완료했지만 상위 c4a의 제품 두 앱 확인은 c4b GUI 뒤 마감한다. 재개 지점은 E1760 LAN 선택/주소 복귀·로비 화면/실제 앱 수명이며 c3c4b~c·메타/전투/복구는 남는다. 실제 GUI·공격/포획/희생/승리는 수행하지 않았다. 다른 채팅의 DN 작업은 보존했다.

Git 제외 로그는 elecpj/out/e1759-{cpp-configure,cpp-build,focused-draft,cpp-draft-compare,focused,node22,related,lint,build,electron-full}.log다. 검증 마감 뒤 인수인계와 이 단위를 커밋하고 사용자 요청대로 목표를 일시 중지한다.
