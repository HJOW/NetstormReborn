# E2950 참가자 이탈 뒤 호스트 안내의 CPP 두 창 대조 (EL-9-70, 2026-12-23)

[E2934](elecpj-lan-korean-leave-2934-20261222.md)는 Electron 두 창에서 참가자가 게임을 끝낸 뒤 호스트에 60초 동안 안내(MessageGump)·대화창이 없음을 봤지만, cpppj가 같은지 확인하지 못했다. 같은 장면을 cpppj 두 창에서 관측했다.

## 실행

- cpppj 개발 빌드 `cpppj/build/bin/Release/Netstorm.exe`(2026-12-21), 게임 자료 `originals`, 영어, 창 모드, 실제 시계.
- 기존 MCP 드라이버 `tools/cpp_lan_opponent.py`의 `Peer`로 호스트(`LocalHost`)·참가자(`OpponentBot`)를 각각 격리 사용자 루트로 띄워 로비 → Start Battle → 전투(로그인14·PlayerKnown) → 약 4초 진행.
- 참가자를 정상 종료(`netstorm_quit`, 종료 코드0)하고 호스트를 5·30·60초에 보고·화면으로 관측했다. 임시 스크립트와 결과는 `extracted/el970_cpp.py`·`extracted/el970-cpp-1/`(Git 제외)에 있다.

## 결과

| 시점 | 호스트 화면 | 보고 |
| --- | --- | --- |
| 전투 직후 | 우상단 `Game started!` | `page battle`, 모달 노드168 |
| 이탈 뒤 5·30·60초 | 안내·대화창 없음, 전투 계속 | `page battle`, 모달 노드167(`Game started!` 소멸), MessageGump 0, 참가자 Player 기록 변화 없음 |

호스트는 종료 코드0으로 끝났다. **cpppj도 참가자가 정상 종료한 뒤 호스트에 이탈 안내를 띄우지 않는다.** elecpj(E2934)와 같으므로 안내를 이식할 것이 없다.

## 범위

- 비정상 종료(프로세스 강제 종료)의 무응답 안내(`not responding`·`has disconnected`)는 이 대조 범위가 아니다. 서버 인수 장면은 EL-9-80~86·E2947에서 같은 입력 재생으로 맞췄다.
- 한국어 화면은 E2934(Electron)에서 봤다. cpppj 한국어 두 창은 이 판정에 필요하지 않아 돌리지 않았다.
