# E1856 EL-9e1c2c4b2 제품 입력 caller — JoinTestBattle·ViewMeta Guide/Gump 등록과 실제 Source/서버 인계

2026-12-09, HJOW-Athlon. EL-9e1c2c4b2(제품 입력/메타 요청)의 입력 caller 절반을 닫았다. 직전 단위는 [E1855 웹 Node22 전체 회귀](docs/webpj-full-regression-1855-20261209.md)다.

## 구현과 범위

- `elecpj/src/platform/editor-runtime.js` — `input.command`에 JoinTestBattle(0x0200002b)·ViewMeta(0x02000013) 분기를 등록했다. 기존 분기와 같은 Guide/tutorial→Gump route 우선이며, 통과한 사건만 제품 장치로 넘긴다. 반환값을 버리던 기존 클로저 관행과 달리 Join/ViewMeta는 제품 결과를 그대로 돌려준다(뗌 소비·이름 거부 판정에 필요).
- `elecpj/src/editor/netstorm-editor-state.js`
  - `currentNativeBattleSource()` — CPP `UberGump::CurrentNativeBattleSource`의 제품 선택이다. 현재 캠페인 월드의 실제 전송이 있고 그 네트워크에 실제 TCP가 있으면 `{network, meta, device}`를 그대로 쓴다. 에디터 meta/전송 대체는 EL-9d에 없으므로 그 밖에는 명시 오류다.
  - `joinTestBattleInput(event)` — CPP `UberGump::Event`의 JoinTestBattle 분기다. 실제 `network.testBattleInput`(선행 전체 저장·이름 관문·40BYTE 지역·직접1bh·phase29/current7)에 제품 Source 선택을 연결한다.
  - `viewMetaInput(event)` — CPP 동 Event의 ViewMeta 분기다. 실제 NsInfo 서버 목록 수·잘못된 서버 안내(19번 진단＋curServer 0)·낮은 WORD 지역 Descend를 연결한다. Descend의 실제 메타 부모는 EL-9d다.
- `elecpj/src/network/netstorm-network-client.js` + `native-join-test-battle.js`
  - 제품 메뉴에 `dispatchNativeBattleStart(source, direct)`를 두었다. CPP `UberGump::DispatchNativeBattleStart`의 인계점으로, 고정 Source 정체성(객체·network·device, 직접 실행 구분)을 검증하고 실제 State 부모·월드 생성 합성 없이 EL-9d 인계를 명시 오류로 기록한다.

## 검증

- 신규 `elecpj/tests/product-test-battle-input.test.mjs` 8/8. 실제 Fort 무월드 장면과 단독 LAN 대기실 Start 월드에서 확인했다.
  - 분기 연결 2건·기존 부모 보존(0x0200002a null), 뗌 무효과(저장·이름·Source 미선택·난수 보존).
  - 거부 이름: 실제 전체 저장(0x46) 뒤 이름 관문에서 멈추고 Source 미선택·상태 보존.
  - 허용 이름 NoWorld: 저장·phase29·current7 뒤 실제 Source 부재(`실제 TCP/Meta Source 미연결`)를 기록한다.
  - LAN 월드: 실제 TCP 전송에서 제품 Source 선택이 실물(`device` 동일·`network.tcp` 실재)을 돌려주고, 실물 Source 인계는 고정 정체성 검증을 통과한 뒤 실제 State 부모 인계에서만 멈춘다.
  - ViewMeta 뗌 소비·잘못된 서버 실제 안내＋curServer 0·유효 서버 Descend의 메타 부모 부재 기록.
- 연관 회귀: `netstorm-network-client`＋`native-join-test-battle` 35/35, `netstorm-editor-state`＋`netstorm-general-battle-start` 43/43. elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다.

## 다음 단위

E1857 실제 두 창 전투·메타 Source(c1b)·저장 마감(e2c)·복구(e3). ViewMeta Descend와 Join Run의 실제 State 부모·월드 본체는 EL-9d/c4c에서 닫는다.
