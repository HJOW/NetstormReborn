# E3001 — 단독 Node 서버에 dotnetpj Client 접속(EL-15-08) (2026-12-24)

작업 PC HJOW-Athlon(실행 확인 예외 호스트). 코드 변경 없음, 관측 단위.

## 배경

E2987은 19차 단독 Node.js 서버(`elecpj/server/netstorm-server.cjs`)에 cpppj·elecpj Client 접속을 확인했고, dotnetpj는 제품 메뉴가 메타 검색에 닿지 않아(2.397 뒤 Connect는 LAN 대기실) EL-15-08로 남겼다. DN 2.412가 시험 전용 `--ui-script` 단계 `script-command test-local-server-search,local`(cpppj CLI `test-local-server-search local`과 같음)을 더해 선행이 풀렸다.

## 실행(`extracted/el-1508`, Git 제외)

1. `npm --prefix elecpj run build:host` 뒤 `node elecpj/server/netstorm-server.cjs --user-data extracted/el-1508/server`(기본 포트 6800·검색 UDP 8998). 준비 완료 로그와 6800 TCP·8998 UDP 대기 확인.
2. DN 개발 빌드(`dotnetpj/src/Netstorm.Game/bin/Release/net10.0`, 2.415 기준 새 빌드)를 격리 `NETSTORM_USER_DATA`·창 모드·실제 시계·음소거로 실행: `Multiplayer` → 이름 `DnNode` → Enter → `script-command test-local-server-search,local` → 800·1500프레임 화면 저장.
3. 서버 표준 입력 `stop`으로 정지.

## 결과

| 항목 | 결과 |
| --- | --- |
| DN 검색·발견 | 검색 뒤 서버를 발견해 메타 `Serenisphere` 환영 창, `Players in Zone 1`에 `DnNode`, `DnNode is present` |
| R.exe 자기 실행 | 없음(실행 뒤 `R.exe` 프로세스 0) — 접속한 서버가 Node 서버임 |
| 서버 기록 | `Login by "DnNode"[…],10.78,PIRATE.` → DN 종료 때 `Logout by "DnNode"…: disconnect` |
| DN 종료 | 종료 코드 0 |
| 서버 정지 | `stopping` → `stopped` → `서버를 종료했습니다.`, 6800·8998 반납(netstat 0행) |

## 판정

EL-15-08 완료: DN Client의 발견·로그인·메타 진입과 서버 정지·포트 반납을 기록했다. 세 판본(cpppj·elecpj·dotnetpj) Client 모두 단독 Node 서버에 접속한다. EL-15에서 남은 것은 배포 포함(EL-15-06, D-EL-10 결정 대기)뿐이다.
