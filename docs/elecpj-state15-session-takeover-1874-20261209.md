# elecpj EL-9e3c1a: State15 서버 인수를 제품 Session 경로로 연결 (E1874, 2026-12-09)

Written for: 웹·elecpj 인계 담당자(재접속 제품 배선을 이어 맡을 사람). 이 문서는 EL-9e3c1a 한 단위의 근거와 검증을 남긴다.

## 1. 범위

- 대상 체크: EL-9e3c1a(재접속 결정 뒤 State15 서버 인수 본문을 제품 Session 경로에 둔다). 완료 기준은 동기 State15 Run과 미설치·callback 중·반납 뒤 거부가 CPP와 같고, 주입 대신 Session 경로를 쓰는 것이다.
- 사용자 커밋 `322d1a9c6`(형식 밖)에 들어 있던 감시·후보 선택 조립의 시각 계약 수정(`NetstormNetworkClient.time()`, 주석 `WB04-E1874`)은 이 단위 번호에 맞춰 닫는다.
- 이 단위 밖: 원격 요청 게시(EL-9e3c1b), 거절 Tell(c), 세션 반납(d), 출하 복구 장치(e), 복구 캡처(f), Yes 복귀 입력(g), 입력 뒤 Poll(h), 두 Client 판정(i)은 뒤 단위다.

## 2. CPP 근거

| 원문 | 위치 | 내용 |
| --- | --- | --- |
| `RawCampaignSessionLogin::TakeServer` | `cpppj/src/client/RawCampaignSessionLogin.inc:353` | 수신 callback 중 거부 → `Server takeover` 로그 → saved=true → registry `CloseAll` → `processState.Server=true` → `assetState.Boss=true` → `clearStatus(1,0,0)` → `serve(gameServerPort)` → `connect("zlocal,*")` → 63h/1/8 + subscriber 송신 → 미로그인 참여자 flags 정리 → `pool.RebuildServer` → `timer.Run(true)` → 시계 3DWORD reset과 Revision 증가 → `state.Request(16)` → GameTicks 복구 |
| hooks.takeServer | `RawCampaignSessionLogin.inc:161` | `TakeServer()`에 연결 |
| `RawCampaignSession::TakeServerForState` | `cpppj/src/client/RawCampaignSession.cpp:4268` | loaded·login·callback 관문 뒤 `blocks[3][0]=15`, `state->Run()` |
| case 15 | `cpppj/src/o/RawLocalMissionState.cpp:100` | `hooks_.takeServer` 호출 후 break |
| `RunBody` 즉시 요청 소비 | `cpppj/src/o/RawLocalMissionState.cpp:116` | 같은 Run 안에서 즉시 요청을 한 번 더 처리한다 |
| `login.clearStatus` | `cpppj/src/client/CampaignClientServices.cpp:166` | `MessageBoard.Warnings()->Remove(kind,player,parameter)`(새 안내 없음) |

## 3. 구현

- `webpj/www/core/raw-campaign-session-login-front.js`: `takeServer()` 추가(CPP TakeServer 순서 그대로), `#stateHooks()`에 `takeServer` 연결, `resetClockSynchronization` import.
- `webpj/www/core/raw-campaign-session.js`: `takeServerForState()` 추가. 미설치·Login 없음·callback 중이면 거부, 상태를 15로 두고 `login.state.run()`을 부른다. 반납 뒤에는 기존 `#live()`가 거부한다.
- `webpj/www/netstorm.js`: `_campaignLoginServices()`에 `clearStatus`를 추가했다. 웹 MessageBoard의 `remove(kind, player, parameter)`를 쓴다(`webpj/www/ui/client-warnings.js`). elecpj 로그인도 이 목록을 펼쳐 쓰므로 같이 받는다.
- `elecpj/src/network/netstorm-lan-reconnect.js`: 재접속 모듈의 서버 인수 갈래가 `world.session().takeServerForState()`를 직접 부른다. `devices.takeServerRun` 주입은 삭제했다. 헤더 주석도 맞췄다.

## 4. 판정과 대체 결정

- **포트 읽기 1회:** CPP는 connect 때 `gameServerPort`를 다시 읽는다. 웹 내부 전송의 `connect(address)`는 포트를 쓰지 않으므로 같은 설정값을 한 번 읽어 serve와 connect에 같이 쓴다.
- **`processState.Server` 확인 생략:** 원문의 `if (!Server) assertion("server")`는 바로 앞에서 Server를 켜므로 실행되지 않는 방어 경로다.
- **State8 연결 함수 미사용:** `#connect()`는 State8 계약(current[0]=8, 저장 주소 미지원)을 요구한다. TakeServer는 State8 본문이 아니므로 전송의 `connect`를 직접 부른다.
- **clearStatus 연결:** 제품 `status`가 `warnings().battleStatus`에 연결된 것과 같은 객체의 `remove`를 쓴다. 기존 웹에서는 State15에 도달하지 않아 이 장치가 쓰인 적이 없다(재접속 경로에서만 옴), 웹 게임 흐름 변화는 없다.
- **상태 결과:** 웹 RunBody는 원문과 같다. Run 뒤 `old=15`, `phase=16`, `current=0`, `immediate=0`이다. 즉시 16은 같은 Run에서 확정 단계로 올라가고, 16 몸체는 아무 일도 하지 않아 다음 Poll에서만 소비된다.

## 5. 검증

- 웹 신설 `webpj/tests/raw-campaign-session-state15.test.mjs` 4건: CPP 순서(로그→closeAll→정리→설정→serve→connect→63h), 서버·Boss·저장 표식·flags(0x102/0x702), 시계 3DWORD 초기화 뒤 GameTicks 복구, Revision +1, 즉시 16 확정 상태, callback 중 거부(상태 무변경), 반납 뒤 거부, 미설치 Session 거부. 결과 4/4.
- 웹 집중 6파일 184/184(`raw-campaign-session`, `raw-campaign-session-login-front`, `raw-campaign-session-state15`, `raw-campaign-session-load`, `elecpj-separation`, `bundle-fresh`).
- elecpj 재접속 시험 `lan-battle-reconnect.test.mjs` 4/4. 끊긴 서버 시험은 Session 메서드를 감싸 호출을 기록하고 원래 State15를 그대로 실행한다. 기존 기대 `current[0]=15`는 실제 Run 결과로 바꿨다(§4 상태 결과). 살아 있는 연결 시험은 Session 호출이 있으면 실패하도록 감시했다.
- elecpj 집중 4파일 24/24(`general-battle-session-login-front`, `saved-state-delete-transaction`, `product-lan-recovery`, `lan-battle-reconnect`).
- 정기 전체 회귀(E1874 차례): Electron 전체 3114/3114(실패 0·취소 0·건너뜀 0·todo 0, 약 9분). 웹 Node26 전체 7,192/7,192(실패 0·취소 0·건너뜀 0·todo 0, 약 6.5분; 시험 수는 E1870 차례 7,188에서 이번 신설 4건이 더해진 값).
- 린트: webpj `npm run lint`(max-warnings 0) 통과, elecpj `npm run lint` 통과.
- 빌드: webpj 번들 6,073,992바이트(한도 9.9MB 통과), elecpj 번들 빌드 통과(Git 제외).
- 대응표: elecpj `port-map` 226행 원천 일치. 경계: `elecpj/HOST_BOUNDARIES.json` 갱신. 직접 throw는 28곳/14파일로 그대로이고, `raw-campaign-session-login-front.js`·`netstorm.js`의 줄 번호와 해시만 바뀌었다(표지 내용 변화 없음).

## 6. 남은 것

- 이 단위의 검사는 한 프로세스의 두 Client(주입 관찰 장치 없음)까지다. 실제 두 창의 재접속은 EL-9e3c2에서 확인한다.
- 재접속 제품 배선 나머지: b~i(위 §1 목록). 특히 Yes 복귀 입력(g)과 출하 복구 장치(e)가 남아 실제 사용자 흐름은 아직 연결되지 않았다.
