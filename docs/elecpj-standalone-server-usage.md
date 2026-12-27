# elecpj 단독 로컬 서버 사용법 (AGENTS 19차, R.exe 대체)

`elecpj/server/netstorm-server.cjs`는 cpppj `R.exe`(로컬 루트 서버)의 역할을 Electron 없이 **Node.js만으로** 단독 실행한다.
게임 창을 띄우지 않으며, elecpj가 LAN에서 서버를 못 찾았을 때 앱 안에서 띄우는 내장 서버와 **같은 본체**(`elecpj/src/root/`, 번들 `elecpj/app/dist/root-host.cjs`)를 쓴다.

## 배포판에서 실행

배포 ZIP을 풀면 게임 실행 파일 옆에 `run-server.bat`(Windows) 또는 `run-server.sh`(리눅스·맥)가 있다. [Node.js](https://nodejs.org) 22.13 이상을 설치한 뒤 이 파일을 실행하면 된다. 아래 인자를 그대로 붙일 수 있다(예: `run-server.bat --port 6900`). 번들은 이미 들어 있어 아래 "준비"가 필요 없다.

## 저장소·소스코드 배포판에서 준비

- Node.js `^22.13.0 || >=24.0.0`(elecpj `package.json`의 `engines`).
- 서버 번들 만들기(한 번, 소스를 바꾼 뒤에도):

```powershell
npm --prefix elecpj run build:host
```

## 실행

```powershell
node elecpj/server/netstorm-server.cjs
```

또는 `npm --prefix elecpj run server`. 인자를 주려면 `npm --prefix elecpj run server -- --port 6800`처럼 `--` 뒤에 쓴다.

| 인자 | 뜻 | 기본값 |
| --- | --- | --- |
| `--port <1~65535>` | 루트 서버 TCP/UDP 포트(`rootServerBasePort`) | 6800(원본 `d/setup.cfg`) |
| `--broadcast-port <1~65535>` | LAN 서버 검색 UDP 포트(`rootServerBroadcastPort`) | 8998(원본 `d/setup.cfg`) |
| `--allow-remote <0\|1>` | 다른 네트워크(공인 IPv4) 참가자를 받을지. 이 실행에만 적용한다 | `options.cfg`의 `rootAllowRemoteConnections`, 없으면 1(받음) |
| `--stop-with-stdin <0\|1>` | 표준 입력이 닫히면 서버도 끝낼지. 다른 프로그램이 서버를 실행할 때 쓴다 | 0 |
| `--user-data <폴더>` | 서버 작업 폴더·로그를 둘 사용자 루트 | Windows `%USERPROFILE%\Saved Games\Netstorm`, 리눅스·맥 `$HOME/.netstorm`(환경 변수 `NETSTORM_USER_DATA`가 있으면 그 값) |
| `--setup <파일>` | 원본 `setup.cfg` | 배포판 `resources/data/d/setup.cfg`, 저장소 `webpj/www/data/d/setup.cfg` |
| `--templates <폴더>` | 서버 템플릿(`server/*.server`)의 상위 폴더 | 배포판 `resources`, 저장소 `cpppj/assets` |
| `--help` | 도움말 | — |

`--port`와 `--broadcast-port`는 서로 달라야 한다. Client(cpppj `Netstorm.exe`·dotnetpj·elecpj)의 `rootServerBasePort`·`rootServerBroadcastPort` 설정과 같은 값을 쓴다.

## 다른 네트워크의 참가자 받기

이 서버와 elecpj 내장 서버는 기본으로 다른 네트워크의 참가자도 받는다. 중계 서버는 없으며, 참가자가 서버 주소로 직접 접속한다.

**서버를 여는 사람**

1. 서버 PC의 방화벽에서 TCP 6800(또는 `--port` 값)을 연다. 공유기를 쓰면 같은 포트를 서버 PC로 전달(포트 포워딩)한다.
2. 참가자에게 공인 IPv4 주소와 포트를 알려 준다. 검색용 UDP 8998은 같은 네트워크에서만 쓰므로 밖으로 열 필요가 없다.
3. 자기도 전투를 만들 생각이면 게임에서 Multiplayer → Connect → **Connect to Multiplayer Server**로 자기 서버 주소를 직접 입력해 들어간다. 검색(Find Multiplayer Server)으로 들어가서 만든 전투는 같은 네트워크 참가자만 받는다.

**참가하는 사람**

1. Multiplayer → Connect → **Connect to Multiplayer Server**에서 `203.0.113.20:6800`처럼 숫자 IPv4와 포트를 입력한다. 도메인 이름은 쓸 수 없다.
2. 전투를 만드는 사람은 자기 PC의 TCP 6799(`gameServerPort`)도 방화벽과 공유기에서 연다. 전투는 서버를 거치지 않고 참가자가 방장에게 직접 접속한다.

공유기 뒤의 방장은 서버에 사설 주소로 보일 수 있고, 그러면 다른 네트워크의 참가자가 그 전투에 닿지 못한다. 이때는 공인 주소로 바로 닿는 쪽이 방장을 맡는다.

**끄기:** 이번 실행만 끄려면 `--allow-remote 0`을 붙인다. 항상 끄려면 `<사용자 루트>/Saves/options.cfg`에 `rootAllowRemoteConnections=0`을 적는다. 내장 서버도 이 값을 따르며 다음 서버 시작부터 적용된다. 서버 로그의 `RemoteConnections=1`(받음)·`RemoteConnections=0`(같은 네트워크만)으로 확인한다.

**주의:** 통신은 암호화되지 않고 참가자를 확인하는 절차도 없다. 포트를 인터넷에 열면 주소를 아는 누구나 접속을 시도할 수 있으니, 쓰지 않을 때는 서버를 끄거나 포트를 닫는다.

cpppj `R.exe`는 같은 키를 쓰지만 기본값이 반대(0, 받지 않음)다. 받으려면 `rootAllowRemoteConnections=1`을 직접 적어야 한다([1562](exe/cpp-remote-root-server-1562-20261224.md)).

## 끝내기

콘솔에서 `stop`(또는 `quit`)을 입력하거나 Ctrl+C. 서버가 접속을 정리하고 포트를 반납한 뒤 종료 코드 0으로 끝난다.
시작에 실패하면 종료 코드 1, 인자 오류면 2다.

## 만드는 파일

- `<사용자 루트>/logs/yyyyMMddHHmmss.log`: 서버 상세 기록(AGENTS 7차 이름 규칙).
- `<사용자 루트>/Server/session-*/`: 실행 동안만 쓰는 임시 작업 폴더(`d/setup.cfg`·`d/user.cfg` 사본). 정상 종료 때 자기 파일만 지우고 반납한다.
- 같은 OS 사용자의 서버 존재 IPC(내장 서버와 같은 규칙). 이미 elecpj 앱이 내장 서버를 띄웠거나 다른 프로그램이 같은 포트를 쓰면 시작에 실패한다.

설치 폴더나 원본 파일은 쓰지 않는다.

## 확인 기록

- 단위 시험 `elecpj/tests/standalone-server.test.mjs`: 인자 해석, 실제 시작(지정 포트) → `stop` → 종료 코드 0·로그·작업 폴더 반납.
- 단위 시험 `elecpj/tests/remote-peer-policy.test.mjs`: 원격 참가자 허용의 켬/끔, 설정 우선순위, 전투 인계([E3028](elecpj-remote-participants-3028-20261226.md)).
- 실제 교차: `CROSS_ROOT=node`로 `elecpj/tools/smoke-meta-cpp-cross.mjs`가 R.exe 대신 이 서버를 띄운다([E2987](elecpj-standalone-server-2987-20261223.md)).

2026-12-23 E2987에서 추가. 2026-12-25 E3014에서 배포판 실행을, 2026-12-26 E3028에서 다른 네트워크 참가자 받기를 더함.
