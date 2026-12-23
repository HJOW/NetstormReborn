# E2984 메타 링 착석 뒤 PlayerInfo 단추의 CPP 대조(EL-9-46 완료)

2026-12-23, 작업 PC HJOW-Athlon(실행 확인 예외 호스트). 개발 실행 · 영어(elecpj `CROSS_LANGUAGE=1`) · 실제 창 · 같은 PC.

## 결론

같은 메타 링(전투 7)에 cpppj `Netstorm.exe`와 elecpj가 함께 앉은 상태를 **두 순서**(elecpj가 먼저 앉아 Battlemaster / CPP가 먼저 앉아 Battlemaster)로 만들고,
두 화면의 NSInfo PlayerInfo 패널과 준비 단추 입력을 대조했다. 같은 상태의 단추 그림과 패널 배치가 픽셀 일치하고, 양쪽 준비 입력이 두 화면에 똑같이 반영됐다.
Electron 대응표 `HudPlayerButtonDraw`·`NativeNsInfoInput` 행을 port로 판정하고 EL-9-46을 닫는다(`HudNsInfoMeta`는 E2979에서 port).

## 방법

`elecpj/tools/smoke-meta-cpp-cross.mjs`에 `CROSS_CASE=ring-seat`를 더했다.

- elec-server-first처럼 elecpj 내장 서버 메타에 CPP가 CLI 검색으로 들어온 뒤, elecpj는 가장 작은 번호 링의 왼쪽 좌석(링 원점 −80,+5)에 앉는다.
- CPP는 예약 입력으로 환영 창 `OK`(650프레임) → 보정 화면(1000) → `CROSS_CPP_RING=x,y` 좌석 클릭(1100) → 착석 화면(1400·1700·2000)을 남긴다. elecpj도 같은 시점 화면을 남긴다.
- `CROSS_RING_ORDER=cpp-first`: CPP 착석 첫 화면 뒤에 elecpj가 앉아 CPP가 Battlemaster가 된다. ring-seat의 CPP는 `passedDiags=1`로 띄운다
  (없으면 CPP가 먼저 앉을 때 원본 `You Have Not Passed the Diagnostics` 창이 뜨고 Battlemaster가 되지 못한다 — 원본 동작).
- `CROSS_RING_READY=1`: 두 쪽이 앉은 뒤 CPP는 1550프레임에 자기 행 준비 단추(Battlemaster면 첫 행 y45, 아니면 BATTLEMASTER 표시 뒤 둘째 행 y80)를, elecpj는 `ownPanel`로 찾은 자기 준비 단추를 누른다.
- `CROSS_RING_SERVER=cpp`(CPP `R.exe`를 서버로), `CROSS_RING_CLOSE=1`(마지막 화면 뒤 elecpj만 닫고 CPP 생존 관찰), `CROSS_RING_FRAMES`(CPP 총 프레임) 변형도 있다.

### 좌표를 정한 방법

CPP 11.01의 메타 로컬 검색은 CLI 스크립트의 `test-local-server-search`로만 열린다. 실제 UI의 `Connect!`(Server: Find Local Server)는 11.01의 `Local TCP/IP Battle` 대기실로 가고,
`--mcp` 모드는 그 검색을 허용하지 않는다(`elecpj/tools/meta-ring-cpp-harness.mjs`로 CPP MCP와 elecpj를 함께 띄워 확인). 그래서 CPP 착석은 예약 입력이며 좌표는 보정 실행으로 정했다.

- 앞선 두 실행(E2979)의 CPP 메타 화면은 링 위치가 하강 중 몇 픽셀 차만 있어 메타 배치가 실행마다 같다.
- 보정 실행(`extracted/meta-ring-cal-1`)에서 CPP 화면 = elecpj 화면 + (−130, +20)이 두 링으로 맞았다. elecpj가 앉은 링 7(elecpj 화면 원점 347,153)의 오른쪽 좌석은 CPP 화면 (297,178)이다.

## 결과

| 실행 | 순서 | 결과 |
| --- | --- | --- |
| `meta-ring-seat-1` | elecpj 먼저 | 두 화면 모두 같은 링에 두 참가자. CPP 참가자 시점 = elecpj끼리의 참가자 시점(E2969 `Peer-peer-join`): 행 y45/80, 사이 빨간 `BATTLEMASTER`, 채팅 줄 `BATTLE :` |
| `meta-ring-seat-3` | CPP 먼저 | Battlemaster 시점은 CPP·elecpj 모두 행 y45/87, 표시 없음 |
| `meta-ring-ready-1` | elecpj 먼저 + 준비 | elecpj 준비 값 0→1, CPP 화면에도 두 행 준비 공 표시 |
| `meta-ring-ready-2` | CPP 먼저 + 준비 | 같은 결과(역할만 바뀜) |

같은 시점끼리 픽셀 대조(`ready-1` elecpj Battlemaster ↔ `ready-2` CPP Battlemaster, `ready-1` CPP 참가자 ↔ `ready-2` elecpj 참가자):

- 머리(`Main Server`·`Players in Battle (Zone 1)`)·행 사이(BATTLEMASTER 자리)·`BATTLEMASTER` 글자: 차이 0.
- 같은 상태(0x2000 없음·준비)인 둘째 행의 준비 단추+표적 열(x0~39): 차이 0(x39부터 방패색만 다름).
- 첫 행 차이 70픽셀은 좌석색이다: 준비 단추 채움은 참가자 +0x64의 0x2000이면 좌석별 색(`0x5accfc+slot*4`), 아니면 회색(cpppj `HudNsInfoMeta.cpp` 125행). 왼쪽 좌석은 흰색, 오른쪽 좌석은 초록이다.
- E2979에서 본 CppMeta 행의 성 모양 아이콘은 CPP를 `passedDiags` 없이 띄운 실행에만 있고(두 구현 화면 모두), `passedDiags=1`이면 두 화면 모두 없다 — 참가자 자료 차이다.

## 함께 본 것

- **CPP 예외 1회(CP 인계):** `meta-ring-seat-1`에서 CPP가 `--frames` 끝(2100)과 elecpj(서버) 종료가 겹친 순간 `CS 참가자40기록 물리 범위`(`ClientChallengeGlobals::Participant`)로 종료 코드 1. 같은 조건의 `meta-ring-close-elec`, 프레임을 늘려 종료만 본 `meta-ring-close2-elec`(CPP State 3→4로 Fort 복귀·생존), R.exe 서버에서 elecpj만 떠난 `meta-ring-close2-cpp`(CPP 메타 유지)에서는 재현되지 않았다. [LEFT_JOBS.md CP-METARING-1](../LEFT_JOBS.md).
- **채팅 줄 돌 단추 아래 1줄(EL-9-89 새 항목):** 메타 화면 왼쪽 아래 채팅 줄 단추(`StoneButtonGumpNode` 175,753~193,768) 영역에서 elecpj만 y767(x175~191)과 (175,766)이 검정이다(CPP는 외곽선 색·무늬). 외곽선 계획은 cpppj `PlanButtonDraw`와 같아(아래선 bottom−2) 원인은 그 아래 바탕이나 지우기 쪽으로 보인다. 18픽셀.

## 남은 것

- EL-9-89(위 1줄 차이)의 원인 판정과 수정.
- 메타 링 전투 Start는 여전히 두 대 PC가 필요하다(EL-9-88, E2969).

## 정기 Electron 전체 회귀 (E2985)

E2981·E2983·E2984의 3개 비회귀 단위로 도래했다(E2982 Node26 회귀는 세지 않음). 소스 `f18b6b1ab`(20261223-74)에서 실제 창 시험과 겹치지 않게 실행: Electron 전체 4,075/4,075, 실패·취소·skip·todo 0, 1,218초.
