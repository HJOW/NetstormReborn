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
| `--user-data <폴더>` | 서버 작업 폴더·로그를 둘 사용자 루트 | Windows `%USERPROFILE%\Saved Games\Netstorm`, 리눅스·맥 `$HOME/.netstorm`(환경 변수 `NETSTORM_USER_DATA`가 있으면 그 값) |
| `--setup <파일>` | 원본 `setup.cfg` | 배포판 `resources/data/d/setup.cfg`, 저장소 `webpj/www/data/d/setup.cfg` |
| `--templates <폴더>` | 서버 템플릿(`server/*.server`)의 상위 폴더 | 배포판 `resources`, 저장소 `cpppj/assets` |
| `--help` | 도움말 | — |

`--port`와 `--broadcast-port`는 서로 달라야 한다. Client(cpppj `Netstorm.exe`·dotnetpj·elecpj)의 `rootServerBasePort`·`rootServerBroadcastPort` 설정과 같은 값을 쓴다.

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
- 실제 교차: `CROSS_ROOT=node`로 `elecpj/tools/smoke-meta-cpp-cross.mjs`가 R.exe 대신 이 서버를 띄운다([E2987](elecpj-standalone-server-2987-20261223.md)).

2026-12-23 E2987에서 추가. 2026-12-25 E3014에서 배포판 실행을 더함.
