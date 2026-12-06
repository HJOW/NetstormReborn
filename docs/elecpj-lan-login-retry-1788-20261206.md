# E1788 일반 LAN 로그인 재시도의 비동기 Poll

2026-12-06, `EL-9e1c3a` 완료. 두 Client의 제품 메뉴 Start를 검사하면서 찾은 State9→즉시8의 비동기 OS 접속 누락을 교정했다. 다음 c3b는 지연 FIFO의 Native 로그인 고정 수신기, c3c는 실제 두 World의 전체 Ready/왕복이다.

## 원인과 수정

CPP `RawLocalMissionState`의 State9는 상대 서버 연결이 없으면 State9를 확정한 뒤 즉시8로 재접속한다. Electron에서는 TCP Connect가 Promise인데, 제품 Session의 기존 동기 Poll이 이를 선택해 ‘동기상태에비동기부모’로 중단됐다. 첫 Start가 상대 listener보다 빠른 실제 두 Client에서 재현했다.

공유 Session에 `pollLocalConnectionStateAsync()`를 추가해 기존 공통 `RawLocalMissionState.pollAsync`를 사용한다. 실제 Local/Front/Session을 대기 전후 검사하며, State9 확정→현재8 접속 대기→실제 OS 완료→State8 확정/next9 순서를 보존한다. Editor Poll은 자신이 게시한 같은 일반 World의8/9/10/13/14만 선택한다. #polling 수명을 OS 완료까지 유지해 중첩 Poll·World/Client 종료를 막는다. 실제 next3의 메뉴 복귀도 같은 Native 정리 부모가 맡긴다. 웹은 기존 동기 메서드와 호출 순서를 유지한다.

## 실제 OS 검사

실제 제품 App/Native 일반 Fort·보호 MessagePort/main TCP·두 고유 subscriber를 만들고 메뉴 Connect→Host/Join→Start/ACK를 사용한다. Host가 아직 Fort에 있는 동안 Peer의 Start를 먼저 실행해 실제 게임 listener 부재/접속 실패를 보장한다. 그 상태에서 실제 재시도 Promise·현재8/phase9/next0·재진입/반납 거부를 확인한다. Host Start가 실제 listener를 연 뒤 같은 Peer의 다음 재시도로 TCP9가 열리고 실제 Login10에 도달한다. Ready/Player 성공 값을 직접 쓰거나 소켓 응답을 대신 만들지 않는다.

집중1/1,9.1439751초와 관련 Electron55/55,47.8102258초가 통과했다. 웹 Session/비동기 상태58/58,69.8396396초·Node22 v22.23.5 집중1/1,7.7466011초와 양쪽 lint가 통과했다. 웹 빌드79.946초(5,928,906BYTE), Electron 렌더러54.037초/host12.913초 빌드도 성공했다(6,851,182BYTE). 정기 웹 Node26 v26.13.0 전체7,177/7,177도919.5706638초에 통과했다. 실패·취소·건너뜀·todo0이다. 번들 신선도 검사도 이 전체 회귀에 포함된다. 다음 정기는 Electron E1789, 웹 Node26/22 E1792다. 대응표212행 원천 일치·공유 경계57파일/직접 throw29곳·15파일을 유지하며, 검토한 공유 Session 해시 한 행만 갱신했다.

첫 재시도 검사에서 대기 중 phase를8로 기대했으나 원문은 먼저9를 확정하므로9가 맞다. 검사를 교정하고 assertion 실패 때에도 이미 시작한 OS Promise를 finally에서 기다리도록 했다. 해당 최초 실패의 자기 테스트 프로세스만 종료했으며 다른 실행 프로세스는 건드리지 않았다.

## 다음 경계

전체 두 Ready까지 진행한 조사에서는 실제 TCP 지연 FIFO가 Session closure 등록에 대해 ‘지연 receiver의 장기 고정본문 전환 미완료’를 거부했다. 기존 고정 F/수명 검사를 약화하지 않았다. `NativeLoginPacketReceivers.cpp`의14F/15행과 현재 Session 본문 연결을 c3b에서 구현한 뒤 두 Ready 시험을 복원한다. 67h는 CPP의 장기 Client 본문을 대여하므로 `ClientMetaPacketReceivers::ReceiveClientMetaBattleOptions`도 준비해야 한다. c3a의 검사는 실제 TCP 접속/로그인10까지이며 전체 전투 완료로 합산하지 않는다.

JoinTestBattle/ViewMeta의 Native 현재7/Source와 메타 장면은 c4b2/c1b/9d, MOD·개발/배포 두 앱 Start·복구는 후속이다. 실제 GUI·공격/포획·희생·승리는 이번 시험에 포함하지 않았다. 원본 게임/CD·frozen fixture와 웹 기본 경로는 보존했다.
