# elecpj 메타 두 창 관측·결함 수정 (E2775, 2026-12-18)

## 목적

실제 Electron 두 창(같은 PC, 같은 내장 서버)으로 메타의 참가자 표시·항해·전투 좌석 참가·이탈을 관측하고, 여기서 드러난 결함을 고친다.
도구는 `elecpj/tools/smoke-meta-two.mjs`이다. 사용자 자료·Chromium 프로필·서버 존재 자료는 결과 폴더 아래로 격리하며, 두 Client는 서로 다른 게임 포트(6799/6999)를 쓴다.

```powershell
node elecpj/tools/smoke-meta-two.mjs extracted/<새 폴더>
```

## 발견한 결함과 수정

| 증상 | 원인 | 수정 |
| --- | --- | --- |
| Peer에서 `TCP 엄격한 네 필드 IPv4 필요`, 참가자 주소(+0x1a0) 44바이트가 비어 있음 | 서버가 보내는 0x7b 참가자 주소 수신기(cpppj `InstallClientPacketDefaults`의 004b4790)를 Electron이 등록하지 않음 | `client-meta-peer-address.js`를 더하고 메타 연결·캠페인 전송 두 곳에서 등록 |
| 전투 이탈 질문의 "Yes"를 눌러도 참가 상태(7/3)가 남음 | 대화창 단추 이름 `ChalSailPos`를 Electron이 처리하지 않음 | `editor-runtime`이 메타 모드에서 `ChalSailPos`·`ChalSailJoinBattle`·`ChalForceJoinBattle`·`ChalJoinBattleNoWarning`·`DecendToChalLevel`·`MetaRefresh`를 cpppj와 같은 두 인자로 입력 큐에 올림 |
| 영역 확인창 Yes(`DecendToChalLevel`)와 `MetaRefresh`의 소비자 없음 | `0x020000a4`·`0x020000c6` 미연결 | `client-meta-descend.js`(cpppj `DescendToZone` 순서)와 `refreshMetaZones()` 연결 |
| `currentNativeBattleSource()`의 메타 분기와 `ViewMeta`의 Descend가 명시 오류 | EL-9-18 미구현 | 메타 런타임/편집 전송을 Source로 선택하고 `ViewMeta`는 Fort 하강 스냅샷 뒤 State19를 예약(World 없으면 기존처럼 거부) |
| 메타에서 천둥 번쩍임이 미복원 함수 오류를 던짐 | cpppj도 미복원(00479650) | 공유 웹 소스에서 한 번만 안내하고 건너뜀 |

## 두 창 관측 (수정 뒤, 종료 코드 0·콘솔 오류 0·외부 요청 0)

- 두 창이 메타에 들어가 서로를 "Players in Zone"에서 본다.
- Peer가 빈 바다로 항해하면 Host 화면에 Peer의 섬이 그 위치에 나타난다.
- Host가 전투 7의 좌석 2, Peer가 좌석 3에 참가하고 서로의 참가 상태를 본다.
- 빈 바다를 눌러 나온 이탈 질문의 Yes 뒤 참가 상태가 0/0으로 돌아가고 상대 화면에도 반영된다.
- Peer 창을 닫으면 Host의 참가자 목록에서 빠진다.

root 서버의 존 표에는 존 1개만 있어 영역 표지가 없으며, 따라서 하강은 두 창에서 재현하지 않았다. 하강 순서는 `elecpj/tests/client-meta-descend.test.mjs`의 가짜 UI 시험으로 고정한다.

## 검사

- Electron 집중 시험 86/86(메타 상태·제품 전투 입력·메타 연결·전송·네트워크 Client) + 새 하강 시험, `lint`·`build`·`port-map`·`boundaries`(갱신) 통과.
- 웹 `lint`·`build`·전체 `test` 7,413/7,413(Node 26, 공유 소스 `netstorm.js` 변경).

## Electron 정기 전체 회귀 E2773 실패 기록

소스 `75649003c`에서 3,924/3,925(실패 1, `extracted/e2773-electron-full.log`). 실패는 `lan-battle-reconnect.test.mjs`의 "세 Client 원격 입장"(자금/`gameTicks` 비교 불일치)이며 단독 재실행 1회와 3회 반복이 모두 통과해 부하에 따른 시점 흔들림으로 판정한다. 이 실행은 정기 회귀 완료로 세지 않으며 다시 전체를 돌린다.
