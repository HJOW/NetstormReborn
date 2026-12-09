# E1875 — 전체 보내기(All) 무동작: 정적 asksend 토큰 해석 (WB-SENDALL-1~2)

2026-12-10, HJOW-Athlon. 사용자 제보 “전체 보내기가 동작하지 않는다”(webpj)를 재현하고 고쳤다. **웹 이식 결함**이며 cpppj와 원본에는 없는 증상이다([CP1458](exe/cpp-sendall-1458-20261210.md)). 공통 계약은 [user-reports](user-reports-sendall-ai-energy-20261210.md) 2절이다.

## 원인

미션에서 Players ▸ 상대 ▸ Send Money 의 다섯 항목 중 **All 만 명령이 다르다.** `RawPlayerMenu.sendMoney`(원본·cpppj와 같음)는 미션이면 All 항목을 `SendAllBucks2`(0x0200012b)가 아니라 `Tell`(0x02000095)로 만들고, 인자에 정적 토큰 `0x005cad98`(현재 문자열 `asksend(<대상>)`)을 싣는다.

- cpppj는 `CampaignObjectMenuClient::StaticText`에서 두 정적 토큰(`0x005cad98`·`0x005cae00`)을 Player 메뉴의 버퍼로 해석한다.
- 웹은 `ClientPlayerMenu.textParameter`를 만들어 두었지만 **호출하는 곳이 없었다.** `Tell` 처리는 채팅 문자열 고리만 조회해 빈 이름이 됐고, 콘솔에 `Netstorm: TELL cannot find "".` 경고만 남고 확인 창이 열리지 않았다.

고정 300/700/1000·X 입력은 금액 명령을 직접 올리므로 영향이 없었다. 스커미시도 같은 미션 분기라 같은 증상이었다. 계약 2.2의 후보 1~4(Yes 단추·`canAfford`·`money()`·입력 허용 목록)는 원인이 아니다. 확인 창이 열리기 전에 끊겼다.

## 재현(수정 전)

실제 Chromium, TheWarBegins 영어. 메뉴를 클릭해 All 을 누르면 입력 큐에 `[0x02000095, x, 0x005cad98]`이 올라가고, 확인 창 없이 위 경고가 남으며 SP 3000 이 그대로였다.

## 수정

| 파일 | 내용 |
| --- | --- |
| `webpj/www/ui/client-player-menu.js` | `staticText(token)`: 두 정적 토큰이면 현재 문자열, 아니면 `undefined` |
| `webpj/www/ui/client-production-menu.js` | World 연결 때의 Player 메뉴를 `playerStaticText`로 제공 |
| `webpj/www/ui/client-production-assembly.js`·`client-production-panel.js` | 패널의 `playerStaticText` 접근자(첫 수정에서 이 층이 빠져 e2e 3건이 실패했다) |
| `webpj/www/netstorm.js` | 게임 메뉴 명령의 문자열 조회가 정적 토큰을 먼저 해석 |

객체 우클릭 메뉴의 Player 하위 메뉴도 같은 `Tell` 경로를 쓰므로 함께 고쳐진다.

## 검증

- `tests/send-all-money.test.mjs`: SP 0·0.75·1·775·1234.75·3000 × AI 지갑/연결 Player(사람 대상, 11바이트 0x6c 패킷), 정적 토큰 두 개와 그 밖의 값.
- 고정 300/700/1000·X 입력은 기존 `command-inputs`(원본 관측 888행)·`e2e/send-money-dialog.spec.js`가 담당한다.
- `e2e/send-all-money.spec.js` 3/3: 영어·한국어 TheWarBegins, 영어 스커미시에서 메뉴 클릭 → All → No(전송 없음) → All → Yes(SP 정수 부분 전액이 AI 지갑으로, SP 잔여 0, 콘솔 오류/경고 0).
- 사람 대상의 실제 두 Client 송금은 웹 범위 밖(LAN 없음)이라 실행하지 않았다. Electron 실제 창은 EL-SENDALL-1.
- 전체 회귀 결과는 [LEFT_JOBS.webpj.md](../LEFT_JOBS.webpj.md) 0.1절 표에 기록한다.
