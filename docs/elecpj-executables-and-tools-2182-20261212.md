# Electron 실행 파일과 개발 도구 사용법 (E2182)

## 배포 게임

Windows ZIP은 전체를 새 폴더에 압축 해제하고 `Netstorm.exe`를 실행한다. 동봉된 `resources`, `fonts`, DLL과 고지 파일을 함께 둔다. Windows x64 실제 배포 폴더 `extracted/e2128-packages/build-6cqenj/Netstorm-win32-x64`를 재귀 확인했을 때 `.exe`는 `Netstorm.exe` 하나였다. LAN 서버는 게임 안에 있어 별도 R.exe를 실행하지 않는다. 이 확인은 해당 Windows x64 배포본에 대한 것이며 다른 OS·아키텍처의 실제 실행 확인을 대신하지 않는다.

Windows 사용자 파일은 Saved Games의 `Netstorm` 아래에 저장한다. 독립 개발 검사에서는 `NETSTORM_USER_DATA`에 새 절대 경로를 지정해 실제 사용자 설정과 분리한다. 내장 서버의 존재 조회까지 분리하는 검사는 `NETSTORM_ROOT_PRESENCE_DATA`도 별도로 지정한다. 실제 창을 여는 명령은 AGENTS.md의 확인 규칙과 호스트 예외를 따른다.

## 개발 저장소에서 실행

저장소 루트에서 웹과 Electron 의존성을 설치하고 `npm --prefix webpj run build`, `npm --prefix elecpj run build`를 순서대로 실행한다. `npm --prefix elecpj start`는 개발 게임 창을 연다. 배포 폴더 생성은 `node elecpj/tools/package.mjs --platform win32 --arch x64`이며 다른 대상과 출력 경로는 [README](../elecpj/README.md#패키지-폴더-만들기)를 따른다. Windows ZIP은 `elecpj\package-windows-x64.bat "H:\배포\Netstorm-x64.zip"` 또는 `package-windows-arm64.bat`을 사용한다. 인수 없이 실행하면 출력 파일을 묻고 빈 입력은 취소한다.

창을 열지 않는 기본 검사는 `npm --prefix elecpj test`, `npm --prefix elecpj run lint`, `npm --prefix elecpj run port-map`, `npm --prefix elecpj run boundaries`다. 실제 게임 창을 쓰는 검사와 전체 회귀는 다른 검사와 겹치지 않게 실행한다. 검사 결과 폴더는 새 경로를 지정하고, 사용자의 기존 폴더를 지우거나 덮어쓰지 않는다.

## 단독 로컬 서버(AGENTS 19차, E2987)

`node elecpj/server/netstorm-server.cjs [--port 6800] [--broadcast-port 8998] [--allow-remote <0|1>] [--user-data <폴더>]`(또는 `npm --prefix elecpj run server`)로 cpppj `R.exe` 역할의 로컬 서버를 Electron 없이 띄운다. 게임 내장 서버와 같은 본체(`src/root`, 번들 `app/dist/root-host.cjs` — 먼저 `npm --prefix elecpj run build:host`)이며 LAN 모드만 연다. 기본으로 다른 네트워크 참가자도 받으며 `--allow-remote 0`으로 끈다(E3028). 끝내기는 콘솔 `stop`/`quit` 또는 Ctrl+C(종료 코드 0). 인자·경로·로그는 [사용법](elecpj-standalone-server-usage.md). 배포본 포함은 D-EL-10 결정 뒤 EL-15-06이다.

## 주요 검사 도구

| 도구 | 용도와 호출 |
| --- | --- |
| `smoke-native-checkpoint.mjs` | Windows의 새 배포판 두 창: `node elecpj/tools/smoke-native-checkpoint.mjs <배포폴더> <새결과폴더> <host·bot프로필부모>`. 실제 정상 시작·64h·현재/체크포인트/디스크/재읽기와 원본 프로필 보존을 확인한다. 마지막에 `early-present`/`early-absent`를 주면 실제 부분 적재 호스트 상실도 검사한다. [정상](elecpj-native-checkpoint-2879-20261221.md) · [상실](elecpj-native-partial-loss-2880-20261222.md) |
| `smoke-state-inspection.mjs` | `node elecpj/tools/smoke-state-inspection.mjs <배포폴더> <새결과폴더> <CPP부분적재host/user프로필> [Fort이름]`으로 실제 부분 파일/영한 질문/No·Yes Apply와 현재 Core·입력 보존을 확인한다. 정상 양끝 재접속 완료는 별도다. [사용법](elecpj-state-inspection-2870-20261221.md) |
| `smoke-piece-list-packaged.mjs` | `node elecpj/tools/smoke-piece-list-packaged.mjs <압축 해제 폴더> <새 결과 폴더>`로 실제 개발자 HTML 명령·파일·영어/한국어·실패/재시도·정상 종료를 확인한다. 출력은 각 격리 사용자 Cache다. [명령 사용법](elecpj-help-list-2863-20261221.md) |
| `smoke-lan-battle-start.mjs` | 두 실제 창의 LAN 대기실·시작·종료: `node elecpj/tools/smoke-lan-battle-start.mjs extracted/새결과`. 배포본은 `NETSTORM_LAN_EXECUTABLE`, 필요 시 `NETSTORM_LAN_PEER_EXECUTABLE`에 실행 파일을 지정한다. |
| `smoke-editor-existing-ice.mjs` | 기존 맵 관찰: `node elecpj/tools/smoke-editor-existing-ice.mjs extracted/새결과 TEST02`. `--delete` 및 저장·재열기 옵션은 [NB33 기록](elecpj-editor-ice-delete-fix-2172-20261212.md)을 따른다. 사용자가 직접 확인하기로 한 편집기 유닛·다리 배치는 자동 시험하지 않는다. |
| `smoke-permission-policy.mjs`, `smoke-navigation-policy.mjs`, `smoke-csp-policy.mjs` | 새 결과 폴더를 인수로 받는 실제 창 보안 검사다. 외부 링크는 관찰 대체 장치로 확인한다. [권한·탐색](elecpj-navigation-permission-2178-20261212.md) · [CSP](elecpj-content-security-policy-2177-20261212.md) |
| `smoke-mod-sp.mjs` | `node elecpj/tools/smoke-mod-sp.mjs extracted/새결과`로 모드와 캠페인 1-1의 이벤트 수명을 검사한다. `--web`은 웹 검사다. |
| `smoke-moddev-examples.mjs` | `node elecpj/tools/smoke-moddev-examples.mjs <압축 해제한 배포폴더> extracted/새결과`로 배포판에 든 모드 튜토리얼 예제 세 개를 두 번째 훈련에서 실행한다. 실제 창을 띄운다. |
| `measure-packaged-exit.mjs` | `node elecpj/tools/measure-packaged-exit.mjs <압축 해제한 배포폴더> extracted/새결과 [횟수]`로 배포판을 되풀이해 켜고 끄며 종료 시간을 잰다. 실제 창을 띄운다. |
| `compare-fsr-glsl.mjs` | `node elecpj/tools/compare-fsr-glsl.mjs extracted/새결과 electron`으로 고정 화면 GPU 출력을 비교한다. 수치와 한계는 해당 결과 기록을 확인한다. |
| `netstorm-mcp-server.cjs` | 개발 저장소의 표준 입출력 MCP 서버다. 지정한 로컬 CDP 포트·게임을 먼저 준비하고 `NETSTORM_MCP_PORT`를 같은 값으로 설정한다. [시작과 사용법](elecpj-mcp-local-2025-20261212.md) · [게임 도구](elecpj-mcp-agent-2027-20261212.md) |
| `*-oracle.mjs`, `*-probe.cpp` | C++ 관측기와 같은 입력을 비교하는 개발 도구다. 각 파일 맨 위의 사용법과 해당 단위 문서를 확인하고 빌드·결과 경로를 분리한다. 게임 배포 파일이 아니다. |

다른 도구의 명시된 인수는 저장소 루트에서 `rg -n '^// 사용:|^# 사용:' elecpj/tools`로 찾을 수 있다. 도구마다 결과 파일·입력·기본값이 다르므로 사용법이 없는 도구를 공통 인수로 실행하지 않는다. 결과에 사용자 자료나 기존 맵이 필요한 경우 복사·격리 정책과 해당 문서를 먼저 확인한다.
