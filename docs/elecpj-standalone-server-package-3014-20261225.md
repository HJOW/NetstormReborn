# E3014 — 단독 Node 서버의 배포판 포함(EL-15-06) (2026-12-25)

작업 PC HJOW-Athlon. 2026-12-24 사용자 결정(D-EL-10)대로 배포 ZIP과 소스코드 배포판에 단독 서버 스크립트와 실행 도우미를 넣었다. 실행에는 사용자가 설치한 Node.js(22.13 이상)를 쓴다.

## 배치

| 파일 | 위치 |
| --- | --- |
| `netstorm-server.cjs` | `resources/app/server/`(맥은 `Netstorm.app/Contents/Resources/app/server/`) |
| `run-server.bat`(Windows) / `run-server.sh`(리눅스·맥) | 게임 실행 파일 옆(맥은 `Netstorm.app` 옆) |

실행 도우미는 배포판 위치를 먼저 찾고, 없으면 자기 폴더의 스크립트(저장소·소스 배포판의 `elecpj/server/`)를 쓴다. Node.js가 없으면 설치 주소를 알리고 종료 코드 1로 끝난다. 서버는 배포판의 `resources/data/d/setup.cfg`와 `resources/server/*.server`를 찾는다. Node 버전이 낮으면 시작하지 않는다.

`package.mjs`는 다섯 대상 모두에 두 파일을 넣고 소스와 바이트가 같은지 확인한다. Linux ZIP은 `run-server.sh`에 실행 권한을 준다. `source-package.list`에 `elecpj/server`를 더했다(그 전 소스 배포판에는 서버 스크립트가 빠져 있었다).

## 확인

- 새 시험 2건: 지원 Node 버전 경계, 배포 배치를 흉내 낸 공백 경로 폴더에서 실행 도우미로 시작 → `stop` → 종료 0. 기존 단독 서버 시험 2건과 맥 번들 시험 통과, lint 0.
- Windows x64 ZIP(315,177,883바이트)을 공백·한글 폴더에 풀어 `run-server.bat` 실행: 준비 → `stop` → 종료 0, 포트 잔류 0, 사용자 폴더에 로그만 남음.
- 같은 ZIP의 게임 실행은 [E3013](webpj-elecpj-ai-wallet-3013-20261225.md)의 1-5 자동 플레이로 확인했다.
- 소스 배포 ZIP(6,418파일)을 풀어 `npm ci` 두 번 → `npm --prefix elecpj run build` → `elecpj\server\run-server.bat` 시작·종료 0.
- Linux x64·arm64, Windows ARM64 패키지는 이 PC에서 만들어 구성만 확인했다. Linux x64 ZIP의 실행 권한은 0755, Git Bash에서 `run-server.sh --help`가 배포판 스크립트를 찾는다.

## 확인하지 못한 것

- **Linux 실제 실행.** 이 PC의 WSL `Ubuntu-26.04`는 가상 디스크 파일이 없어 시작하지 않는다(`ERROR_PATH_NOT_FOUND`, 등록만 남아 있음). 리눅스 장치나 복구한 WSL에서 압축 해제본의 `run-server.sh`를 확인해야 한다.
- 맥 패키지는 macOS에서만 만들 수 있다(UV-5).
