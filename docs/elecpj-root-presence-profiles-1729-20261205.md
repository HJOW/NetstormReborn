# E1729 독립 프로필의 내장 Root 존재 조회

서로 다른 `NETSTORM_USER_DATA`를 쓰는 두 실행본도 같은 OS 사용자의 내장 Root를 찾도록 존재 IPC의 위치를 저장 프로필과 분리했다. 기본 존재 위치는 OS 표준 Saved Games/Netstorm(Windows) 또는 홈의 `.netstorm`(Linux/macOS) 아래 `Server/Presence`다. 게임 프로필의 설정·로그·서버 작업 파일은 기존 지정 루트에 남는다. 조회와 등록이 같은 `ROOT_PRESENCE_DATA_ROOT`를 사용하고, 실제 worker 수명과 고정 존재 프로토콜은 E1727~E1728을 유지한다.

검사에서는 `NETSTORM_ROOT_PRESENCE_DATA`로 두 앱의 공통 IPC만 새 결과 폴더 아래로 격리한다. 이 값은 main 시작 환경에서만 해석하며 렌더러의 존재 요청에는 경로 인수가 없다. `smoke-lan-port.mjs`와 `smoke-local-root.mjs`도 실제 사용자 폴더의 등록을 건드리지 않도록 이 재정의를 전달한다. 새 서버 실행 파일이나 외부 접속은 추가하지 않았다.

집중/관련32검사, Electron lint·운영 빌드·대응표211행·경계 검사·`git diff --check`가 통과했다. Windows의 이동한 Saved Games, Linux/macOS 홈, 명시 검사 경로·잘못된 환경값과 서로 다른 프로필의 실제 두 worker/독립 반납을 확인했다.

## 실제 두 창

HJOW-Athlon(192.168.0.94, AGENTS 실행 확인 예외)에서 메인 메뉴까지 진입하고 제한된 제품 `localRoot` API만 사용했다. 두 Windows 표시 창의 실제 핸들과 renderer의 Node 미노출을 확인했으며 메뉴 화면도 직접 확인했다. 공격·포획·희생·미션 승리나 LAN 전투 검증으로 세지 않는다.

- 개발: `elecpj/out/e1729-presence-development/report.json`, ok:true. TCP52881/52882·UDP58218/58219. 시작 전 두 조회 false, 첫 worker 뒤 두 조회 true와 두 번째 프로필의 서버 파일 미생성, 두 worker 중 하나를 종료해도 true, 마지막 종료 뒤 false. 재시작 후 첫 앱 Game Quit·두 번째 실제 창 닫기의 종료0·TCP 반납·공통 IPC 부재·renderer 오류0을 확인했다.
- 새 x64 배포: `elecpj/out/e1729-presence-package/build-1JUMZA/Netstorm-win32-x64/Netstorm.exe`. 패키지/아이콘/자산 검증과 `elecpj/out/e1729-presence-packaged/report.json` ok:true. TCP53377/53378·UDP53759/53760. 같은 존재/종료 순서와 두 앱 Game Quit의 종료0·포트/IPC 반납을 확인했다. 당시 도구의 마지막 단계 이름은 `presence-window-close`였으나 배포 실행은 두 번째도 Game Quit이다. 이후 보고 이름을 실제 경로에 따라 나누었으며 제품 동작은 바꾸지 않았다.

재현 명령은 `$env:NETSTORM_LAN_PRESENCE='1'; node elecpj/tools/smoke-lan-port.mjs <새 결과 폴더>`다. 배포 검사는 `NETSTORM_LAN_EXECUTABLE`에 해당 Netstorm.exe의 절대 경로를 지정한다. 실제 창 실행에는 AGENTS의 확인/예외 규칙을 적용한다.

정기 Electron 전체 회귀 **916/916**, 397.336354초·종료0(`elecpj/out/e1729-full.log`)이 통과했다. 실패·취소·미실행·todo0이다. 다음 정기 Electron 전체는 E1732다. 웹 소스/번들은 변경하지 않았고 최신 웹 전체는 E1728의 Node26/22 각7,146이다. 검색34/35의 실제 재송신·만료와 공통 State 확정/프레임은 미완료다. 기존 RawLocalMissionState의 동기 부모에 비동기 검색 Promise를 바로 연결하면 조기 확정되므로, 다음 단위에서 기다림/수명 경계를 먼저 잇는다. Unix IPC의 대상 OS 실행과 EL-5a1b 종료 지연의 원인 확정도 남는다. 이번 정상 종료만으로 종료 지연을 해결했다고 판정하지 않는다.
