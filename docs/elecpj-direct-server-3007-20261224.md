# E3007 — elecpj 멀티플레이어 서버 IP·포트 직접 접속(EL-MPIP-1) (2026-12-24)

작업 PC HJOW-Athlon(실행 확인 예외 호스트). AGENTS 3차(`3ab4e9c36`)와 elecpj의 3차 포함(`6d57c7d72`)에 따라 cpppj CP1561·dotnetpj 2.439의 직접 접속을 같은 진입 위치·입력 형식·`options.cfg` 키·문구로 옮겼다. 모두 elecpj 전용 소스(`elecpj/src`)이며 webpj 배포물에는 들어가지 않는다. webpj 공유 파일은 한국어 번역표 한 곳(`webpj/translations/xlat.korean`, 여섯 문구 추가)만 바꿨다.

## 사용법

Multiplayer → Multiplayer Options의 `접속!`(Connect) → `로컬 TCP/IP 전투` 선택 창에 단추 둘이 더해졌다.

- **Connect to Multiplayer Server**(Connect,7): `Multiplayer Server IPv4[:port]?` 입력창. 포트를 생략하면 `rootServerBasePort`. 마지막 유효 주소를 정규화해 `options.cfg`의 `multiplayerServerAddress`(cpppj·dotnetpj와 같은 키, `netstorm.lan` 저장 묶음)에 쓰고 다음 입력창 초기값으로 보인다. 확정은 Connect,8로 큐에 넣어 입력창이 닫힌 뒤 State19를 예약한다.
- **Find Multiplayer Server**(Connect,9): 기존 UDP 검색·필요 시 내장 서버. 남은 직접 접속 선택을 지운다.
- 형식 오류는 저장·접속하지 않고 LAN 창 자리에 `Invalid server address…` 안내를 띄우며, 그 OK(Connect,7)가 거부한 입력을 채운 입력창을 다시 연다. 입력창 취소는 LAN 선택 창으로 돌아간다.
- State19가 검색(34)을 요청하는 자리에서 같은 36 블록에 주소(+8)·포트(+0x30)를 쓰고 36을 요청한다. 거부(26 실패)는 38 대신 20→3, 연결 뒤 무응답은 요청마다 15초(메타 Poll에서 검사)로 같은 경로, 로그인 응답(28)에서 기한을 지운다. State4 메뉴 공개 뒤 `Multiplayer server connection failed…`를 한 번 띄운다.

## D-EL-11과 주소 정책

elecpj의 TCP는 렌더러(`local-tcp-transport.js`)와 main(`lan-socket-session.js`) 두 곳에서 루프백·사설·링크 로컬만 허용한다. AGENTS elecpj 절의 "멀티플레이는 TCP/IP 기반 로컬 네트워크만 구현한다"의 해석(D-EL-11, 사용자 확인 대기)이 정해지기 전이라 **이 정책을 바꾸지 않았다.** 입력 해석은 cpppj처럼 유니캐스트 IPv4 전체를 받지만, 공인 주소는 전송 정책에서 거부돼 접속 실패 안내로 끝난다. 사용자가 공인 주소 허용으로 답하면 두 정책에 직접 접속 전송 한정 허용(cpppj `AllowRemotePeers`)을 더하면 된다.

## 구현

| 파일 | 내용 |
| --- | --- |
| `src/network/direct-meta-server.js`(새) | `parseMultiplayerServerAddress`, `DirectMetaServer`(선택·15초 기한·실패 안내·36 쓰기) |
| `src/network/meta-login-state.js`·`local-server-connection-state.js` | `direct` 장치: 20 문구, 26 실패 → 20, 36 진행 문구(없으면 원문 경로) |
| `src/network/meta-connection-runtime.js`·`netstorm-network-client.js` | Client 수명의 `directMeta()`, 접속마다 기한, 20/28, Poll 기한 검사 |
| `src/editor/netstorm-editor-state.js` | State19 요청 분기, State4 공개 뒤 실패 안내 |
| `src/editor/netstorm-lan-choice.js`·`netstorm-multiplayer-fort-ui.js`·`client-fort-name-dialog.js` | 단추 7·9, `notice`, 입력창 meta 모드·초기값 |
| `src/host/options-codec.js`·`src/platform/network-client.js` | `multiplayerServerAddress` 읽기·쓰기 |

cpppj·dotnetpj와 다른 점: 선택 창은 세로 `$Menu`가 아니라 `$Button` 여섯 개다. 이 창의 HTML 공장(`ClientLoginWindow`)에는 `$Menu` 장치(`beginMenu`·`menuText`)가 없어 실제 앱에서도 예외가 났다(시험으로 확인). 1024 폭에서 여섯 단추가 창 폭을 넓혀 한 줄에 들어간다. 좁은 해상도에서 넘치면 `$Menu` 장치 결선이 후속이다.

## 검증

- 단위: `tests/direct-meta-server.test.mjs` 5건(해석·상태·36·20/26). 관련 기존 시험 17파일 174건 통과(LAN 선택·대기실 시험의 단추 목록 기대값과 범위 밖 인자 7→10만 갱신). `multiplayer-korean` 5건(새 `tr(...)` 문구 한글 확인), webpj 한국어·언어 시험, `check-assets`, `port-map` 통과. `npm run build`(eslint 포함) 통과 — 그 과정에서 `tools/smoke-lan-cross.mjs`의 미사용 변수 4개(DN 2.435 때 남김)를 지웠다.
- 실제 창(`elecpj/tools/smoke-direct-server.mjs`, 격리 `NETSTORM_USER_DATA`, 한국어, scratchpad `mpip/e*`):

| 사례 | 결과 |
| --- | --- |
| node: 단독 Node 서버, 입력 포트 27580(설정 기본 포트 27630) | 메타 33(세레니스피어) 진입, 종료 뒤 `netstorm.lan` = `multiplayerServerAddress: 127.0.0.1:27580`, 재실행 입력창 초기값 같음 |
| root: cpppj `R.exe`(DN 2.436 ZIP 동봉본) | 메타 33 진입, R 로그 `Login by "DirectElec"…(127.0.0.1)` |
| udp: Find Multiplayer Server | 메타 33 진입(회귀 없음) |
| refused / timeout | 메인 메뉴 한국어 실패 안내(무응답은 15초 뒤) |
| invalid(…:70000) | 안내 → OK로 같은 입력 → 취소로 LAN 선택 창, 저장값 없음 |

- 페이지 오류·외부 요청 0. DN 2.439가 같은 Node 서버에 IP:포트로 들어간 것과 합쳐 서버 쪽 호환을 확인했다. 한계: 모든 주소가 loopback이며 같은 LAN의 다른 PC·공인 주소(D-EL-11)는 확인하지 않았다. 직접 접속 뒤 전투 시작은 기존 메타 교차(EV-4)와 같은 경로라 다시 하지 않았다.
