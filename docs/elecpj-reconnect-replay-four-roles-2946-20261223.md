# E2946 LAN 재접속 `remote2` 재기동 재생 — 중간 인계 (2026-12-23, EL-9-85 미완료)

사용자 요청으로 여기서 중단했다. EL-9-85는 **미완료**다.

## 결과

| 구분 | 결과 |
|------|------|
| 기본 재생 e2918·e2924·e2937 | 3/3 통과 |
| 확장 재생(`NETSTORM_REPLAY_RECONNECT=1`, e2937) | **실패** — `remote2` 프레임 7(복구 질문 `Yes`를 누른 프레임)의 게임 시각이 다르다 |
| 확장 재생의 host·peer | `remote2` 연결 전 시점에서는 두 역할의 `reconnected` 관측까지 통과했다 |
| 관련 단위 검사(프레임 순서·재생 입력·시작·재접속) | 62/62 |

Electron 정기 전체 회귀는 돌리지 않았다.

## 발견한 문제

1. **복구 질문 창이 벽시각을 읽지 않았다(제품, 고침).** CPP는 시작 복구 질문을 `HtmlWindowFactory::Show`로 띄우며 내용이 있으면 벽시각을 한 번 읽어 마지막 닫기 시각에 쓴다. elecpj의 `netstorm-startup-ui.js` `tell`은 `TellWindow`를 직접 만들어 이 조회가 없었다. 조회 한 번을 더해 `remote2`의 첫 메뉴 프레임이 통과한다. 읽은 값을 창의 마지막 닫기 시각에 저장하지는 않는다. CPP 호출자는 `elecpj/tools/lan-scene-oracle`의 `LAN_SCENE_RECORD_TITLE_CALLERS` 빌드로 확인했다(시작~첫 2단계 경계의 `remote2` 조회 13회 중 12번째).
2. **재접속 프로세스는 저장 옵션의 `intro`를 따른다(시험 하네스, 고침).** `remote2`는 `options.cfg`의 `intro="1"`을 읽어 인트로 상태를 건너뛴다(시각 조회 5회 차이). 부팅 인자가 없으면 저장 옵션을 쓰게 했다.
3. **`Yes` 뒤 저장 복구 읽기가 거부된다(시험 하네스, 미해결).** 재생 하네스의 호스트에 `createLanRecovery`가 없어 `requestLanBattleReconnect`가 `{remote:false, rejected:true}`(`missingNativeCheckpoint`)를 돌려준다. 그래서 다음 단계가 0이고 게임 시각이 C++와 다르다(기대 게임 시각 1018005.11, 실제 1018005.105). 제품은 `host.lanRecovery`(메인 IPC)로 `createRemoteLanRecovery`를 연결하므로 제품의 거부가 아니라 하네스 결선 누락이다.
4. **하네스에 복구 읽기를 연결하면 더 앞에서 갈라진다(원인 미확인).** `host.createLanRecovery`에 `ClientLanRecovery`(`readLegacy`·`readImage`는 실제 reader)를 연결해 보니 `remote2 menu 0`의 시각 조회가 1회 모자랐다(99225725, 기대 99225726). 복구 질문 창이 뜨지 않았을 가능성이 있으나 확인하지 않았다. 이 결선은 저장소에 남기지 않았다.

## 이번에 남긴 코드

- `cpp-lan-frame-order.mjs`: 끝난 역할(`endedRoles`)은 다음 관측이 없으면 일정에서 뺀다.
- `pack-cpp-lan-socket-fixture.py`·`cpp-lan-socket-input.mjs`: `remote2`의 시작 복구 저장(`!state.dat`, `!state.dat.lan`)을 fixture에 넣고 읽는다.
- 관측 비교 도구 8종: `reconnected` 시점 이름을 받는다.
- `cpp-runtime-crt-start.test.mjs`: 시작·제목·메뉴·Fort 설치를 함수로 나누고, 확장 재생에서 원격 앱 반납·`remote2` 재기동·복구 질문 `Yes` 입력을 재생한다. 확장 재생은 `NETSTORM_REPLAY_RECONNECT=1`에서만 돈다.

## 재개 순서

1. 문제 4의 원인을 확인한다(`startup-state-check.js`가 복구 저장을 어느 reader로 읽고 창을 띄우는지, `createLanRecovery`를 넣었을 때 `tell`이 불리는지).
2. 하네스에 복구 읽기를 연결해 `Yes` 뒤 저장 읽기가 받아들여지는지 보고, `remote2`의 `reconnected` 관측까지 잇는다.
3. 통과하면 확장 재생을 기본 재생으로 올리고 Electron 정기 전체 회귀를 돌린다.

확장 재생 실행:

```powershell
$env:NETSTORM_REPLAY_RECONNECT='1'; node --test --test-name-pattern e2937 elecpj/tests/cpp-runtime-crt-start.test.mjs; Remove-Item Env:NETSTORM_REPLAY_RECONNECT
```
