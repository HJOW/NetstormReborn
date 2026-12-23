# E2987 단독 실행 Node.js 서버(AGENTS 19차, EL-15-01~05·07)

2026-12-23, 작업 PC HJOW-Athlon(실행 확인 예외 호스트).

## 결론

`elecpj/server/netstorm-server.cjs`로 cpppj `R.exe` 역할의 로컬 서버를 Electron 없이 `node`로 단독 실행한다.
게임 내장 서버와 같은 본체·worker·사용자 자료 규칙을 그대로 쓰므로 새 서버 코드는 없고, Electron이 정하던 경로와 동기 경고 창만 이 스크립트가 콘솔로 대신한다.
cpppj `Netstorm.exe`와 elecpj Client가 이 서버를 LAN 검색으로 찾아(36) 메타(33)에 들어가 같은 링에 앉았다. 사용법은 [단독 서버 사용법](elecpj-standalone-server-usage.md).

## 구성

- 재사용: `main/local-root-service.js`(임시 `Server/session-*/d/setup.cfg·user.cfg`, 존재 IPC, 반납) → `root-worker-controller.js`(worker_threads) → `root-server-worker.js` → `app/dist/root-host.cjs`(`src/root` 60모듈 번들). 이 경로에는 `require('electron')`이 없다.
- 새 진입(`server/netstorm-server.cjs`):
  - 인자 `--port`(기본 6800)·`--broadcast-port`(기본 8998, 원본 `d/setup.cfg` 값 — [network-ports](exe/network-ports.md))·`--user-data`·`--setup`·`--templates`·`--help`. 범위 밖·소수·중복 포트·모르는 인자는 시작 전에 거부(종료 코드 2).
  - 사용자 루트는 `main/app-paths.js` `userDataRoot()`(AGENTS 5차: `NETSTORM_USER_DATA` → Windows Saved Games → `$HOME/.netstorm`), 존재 IPC 위치는 내장 서버와 같은 규칙(`rootPresenceRoot`).
  - `setup.cfg`는 저장소 `webpj/www/data/d/setup.cfg`(또는 스크립트 옆 `../data/d/`), 서버 템플릿은 `cpppj/assets/server`(또는 `../resources/server`)를 찾는다. 서버 번들이 없으면 `build:host` 안내 뒤 종료 코드 1.
  - worker 동기 경고는 콘솔에 남기고 바로 복귀, 상태 변화는 한 줄씩 출력.
  - 종료: 표준 입력 `stop`/`quit`/`exit`, SIGINT/SIGTERM(Windows SIGBREAK, 그 밖 SIGHUP) → `LocalRootService.stop()`(worker 종료·소켓 반납·자기 세션 파일만 삭제) → 종료 코드 0. 서버가 스스로 멈추거나 실패해도 같은 정리를 거친다.
  - LAN 모드만 연다(내장 서버와 같은 `['Netstorm','lan']`). 비 LAN(인터넷 메타) 모드는 AGENTS의 "로컬 네트워크만" 범위 밖이라 두지 않았다.
- `package.json` `"server"` 스크립트, `eslint.config.cjs`에 `server/**/*.cjs` Node 환경, `elecpj/README.md`·[실행 파일·도구 사용법](elecpj-executables-and-tools-2182-20261212.md)·[외부 접속](elecpj-external-access-2179-20261212.md)에 한 단락씩.
- `elecpj/tools/smoke-meta-cpp-cross.mjs`: `CROSS_ROOT=node`면 R.exe 대신 이 서버를 같은 포트로 띄운다.

## 확인

| 확인 | 결과 |
| --- | --- |
| `elecpj/tests/standalone-server.test.mjs` | 2/2: 인자 해석(기본·거부 6가지), 실제 시작(18990) → `stop` → 종료 0·`logs/yyyyMMddHHmmss.log`·`Server/` 비움 |
| 손 실행(격리 사용자 폴더, 18970/18971) | `준비 완료` 0.5초, `stop` 뒤 `stopped`·종료 0 |
| 이중 기동(같은 포트, 같은/다른 사용자 루트) | 둘째가 `로컬 Root TCP listener를 열지 못했습니다`로 `failed` → 종료 코드 1, 첫 서버는 계속 동작·정상 종료 |
| 교차(`CROSS_CASE=ring-seat CROSS_RING_SERVER=cpp CROSS_ROOT=node CROSS_RING_READY=1 CROSS_CPP_RING=297,178`, `extracted/el15-node-ring`) | 서버 pid 하나가 TCP 18760 LISTENING·UDP 18761. elecpj `…34,35,36,26,27,28,29,33`, CPP `…34,35,36,26,27,28,29,33`, 메타 참가자 `ElecMeta`·`CppMeta`, 같은 링 7에 둘 다 착석·양쪽 준비 표시가 두 화면에 같음, 오류 0 |
| `webpj/tests/elecpj-separation.test.mjs` | 2/2(webpj 배포물에 `elecpj/` 코드 없음 — 새 파일은 `elecpj/server/`) |
| `npm --prefix elecpj run boundaries` | 통과(웹 경계 56파일 그대로) |

## 남은 것

- **EL-15-06 배포판·소스 배포판 포함:** D-EL-10(배포본에서의 실행 방식) 결정 대기. 패키징 배치에서는 `setup.cfg`가 `resources/data/d`, 템플릿이 `resources/server`, 번들이 `app.asar` 안이라 스크립트의 후보 경로를 그 결정에 맞춰야 한다.
- **EL-15-08 dotnetpj Client 접속(새 세부):** DN은 메타 검색 예약(`ClientHostGame.MenuMultiplayer.cs` `RequestNativeLocalServerSelection`)을 제품·CLI에서 부르지 않는다(2.397부터 Connect는 LAN 대기실). DN 쪽에 CPP `test-local-server-search` 같은 시험 입력이 생겨야 단독 서버 메타 진입을 볼 수 있다.

## 정기 웹 Node26 전체 회귀 (E2988)

E2983·E2984·E2986·E2987의 4개 비회귀 단위로 도래했다(E2985 Electron 회귀는 세지 않음). 소스 `ab08b1447`(20261223-80)에서 `npm --prefix webpj test`(Node v26.13.0): 7,534/7,534, 실패·취소·skip·todo 0, 217초.
