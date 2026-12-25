# EL E3028 — elecpj 멀티플레이 서버가 다른 네트워크의 참가자도 받음 (2026-12-26)

작업 PC HJOW-Athlon. 2026-12-26 사용자 결정 "elecpj LAN 서버가 다른 네트워크 참가자도 받음"의 구현이다(EL-RMT-01~06). 주소 판정은 [cpppj 1562](exe/cpp-remote-root-server-1562-20261224.md)와 같다.

## 지금 동작

| 연결 | 다른 네트워크(공인 IPv4) |
| --- | --- |
| Connect to Multiplayer Server로 주소를 직접 입력 | 접속한다 |
| 내장 서버와 단독 Node 서버의 TCP 접속·로그인 | 받는다(기본). 끌 수 있다 |
| 직접 접속한 메타에서 시작한 전투(게임 포트 6799) | 접속하고 받는다 |
| Find Multiplayer Server(검색)로 들어간 메타와 그 전투 | 같은 네트워크만 |
| 메인 메뉴의 LAN 대기실 | 같은 네트워크만([EL-RMT-08](../LEFT_JOBS.webpj.md#el-remote-players)의 사용자 답을 기다린다) |
| UDP 검색·공지, 이름으로 주소 찾기 | 같은 네트워크만 |

받는 주소는 첫 숫자가 1~223인 IPv4다. 0으로 시작하는 주소, 멀티캐스트, 브로드캐스트, IPv6는 어느 설정에서도 거부한다.

**끄는 방법.** 내장 서버는 `options.cfg`에 `rootAllowRemoteConnections=0`을 적는다. 단독 서버는 `--allow-remote 0`을 준다. 서버 시작 로그에 `RemoteConnections=1` 또는 `0`이 남는다. 열어야 할 포트와 공유기 설정은 [단독 서버 사용법](elecpj-standalone-server-usage.md)에 있다.

cpppj `R.exe`는 같은 키를 쓰지만 기본값이 0(받지 않음)이다. 사용자 결정에 따른 차이다.

## 구현

- 주소 판정은 main의 `root-socket-device.js` `peerAddressAllowed`가 한다. 수락한 자식 소켓과 넘겨받은 소켓이 같은 정책을 물려받는다.
- 렌더러가 소켓 메시지에 `remote: true`를 붙인 TCP 접속·대기에만 공인 주소를 허용한다. 붙이지 않은 요청과 UDP는 전과 같다.
- 메타 접속(`meta-connection-runtime.js`)이 직접 접속일 때만 정책을 켜고, 검색 접속이면 다시 끈다. 전투는 메타의 TCP 전송을 그대로 넘겨받아 같은 정책을 쓴다. 그래서 `composite-mission-transport.js`는 고치지 않았다.
- 로그인 관문(`login-request.js`)도 같은 판정을 쓴다. 끄면 원본처럼 서버와 앞 두 숫자가 같은 주소만 받는다.

## 확인

| 실제 창 확인 | 서버 | 결과 |
| --- | --- | --- |
| elecpj 주소 직접 입력, 재실행 뒤 주소 유지 | 단독 Node | 메타 진입 |
| elecpj 주소 직접 입력 | cpppj `R.exe` 1580 | 메타 진입 |
| elecpj 검색 | 단독 Node | 메타 진입 |
| elecpj 검색 | cpppj `R.exe` | 메타 진입 |
| cpppj 1580 검색 | elecpj 내장 서버 | 서로 보임 |
| cpppj 1580과 elecpj가 링에 착석 | 단독 Node | 서로 보임 |
| dotnetpj와 elecpj, elecpj 퇴장 뒤 재접속 | 단독 Node | 로그인·퇴장·재로그인, dotnetpj 종료 0 |

- 새 시험 `remote-peer-policy.test.mjs` 9건: 203.0.113.20 수락, 224.0.0.1·0.x·255.x 거부, 설정을 껐을 때 같은 네트워크만, UDP는 두 설정에서 그대로.
- 서버·소켓·LAN·메타 집중 시험 634/634, lint, 대응표, 경계 검사 통과. 보안 확인 세 가지(CSP·이동·권한) 통과.
- 정기 전체 회귀는 이 단위에서 돌리지 않았다.

**확인하지 못한 것.** 위 실행은 모두 한 PC(루프백과 사설 주소)다. 공인 주소의 판정은 시험에서 상대 주소를 바꿔 넣어 확인했고, 실제로 다른 네트워크에서 접속하지는 않았다([EL-RMT-07](../LEFT_JOBS.webpj.md#el-remote-players)).

## 알려진 제한

- 전투가 원격 참가자를 받으려면 방장도 Connect to Multiplayer Server로 메타에 들어와야 한다. cpppj와 같다.
- 공유기 뒤의 방장은 사설 주소가 상대에게 전달돼 접속되지 않을 수 있다. 중계 서버는 두지 않는다.
