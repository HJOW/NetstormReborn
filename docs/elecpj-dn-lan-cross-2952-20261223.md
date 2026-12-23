# E2952 dotnetpj ↔ elecpj LAN 교차 접속 첫 확인 (2026-12-23)

사용자 지시(2026-12-23 목표): 멀티플레이어 구현·시험에서 dotnetpj와 elecpj의 호환성에 유의한다. 지금까지 DN은 cpppj와의 대기실 호환(DN 2.399)을, elecpj는 CPP 같은 입력 재생과 elecpj끼리의 두 창을 확인했지만 **DN과 elecpj를 직접 붙여 본 적은 없었다.** 한 PC에서 두 방향을 처음 돌렸다.

## 실행

- elecpj 개발 실행(현재 소스로 `npm --prefix elecpj run build`, 영어, 격리 사용자 루트·Chromium 프로필), DN 개발 빌드 Release(일반 실행·실제 시계, `--window 800x600 --mute-audio`, 격리 `NETSTORM_USER_DATA`).
- 세 포트(대기실·elecpj 게임·DN 게임)는 비어 있는 것을 골라 서로 다르게 했다. DN 참가자는 한 PC 시험 옵션 `--test-peer-port <elecpj 게임 포트>`를 썼다(DN 2.384).
- 조작: elecpj는 기존 두 창 시험 도구(`elecpj/tools/smoke-lan-battle-start.mjs`)의 실제 메뉴 클릭 함수, DN은 `--ui-follow` 실제 입력 큐 클릭. 임시 스크립트는 `extracted/cross-dn-elec.mjs`(Git 제외; `CROSS_ROLE=elec-host|dn-host`)다.

## 결과

| 방향 | 대기실 | 전투 시작 | 종료 |
| --- | --- | --- | --- |
| elecpj 호스트 ← DN 참가자 | 양쪽 명단 2명 | elecpj phase14·Ready·owner>0, 호스트 Player 기록 owner2 플래그 0x43(Ready). DN 화면 `Host is present`·`dnguest is present`·`Game started!` | DN `quit` 종료 0, elecpj 정상 종료, elecpj 오류·console 오류 0 |
| DN 호스트 ← elecpj 참가자 | 양쪽 명단 2명 | elecpj phase14·Ready. DN 화면 `dnhost is present`·`Peer is present`·`Game started!` | 같음 |

화면: [elecpj 호스트(왼쪽)·DN 참가자](elecpj-dn-lan-cross-elechost-2952.png) · [DN 호스트(왼쪽)·elecpj 참가자](elecpj-dn-lan-cross-dnhost-2952.png)

## 관찰(판정 보류)

- 전투 시작 8초 뒤 화면에서 DN은 두 참가자의 `… is present` 안내를 띄우고 elecpj는 `Game started!`만 보였다. cpppj 두 창(E2950)의 호스트 화면도 `Game started!`만 보였다. 표시 시간 차이일 수 있어 원인은 판정하지 않았다(DN 쪽 항목으로 등록).

## 확인하지 않은 것

- elecpj 서버 아래 DN 참가자의 생산(워크샾 생산·유닛 배치). 나머지 장면은 E2953~E2959에서 확인했다.
- 별도 PC 두 대, 한국어 화면.

## E2953 전투 중 건설의 교차 전달 (2026-12-23)

같은 스크립트에 `CROSS_BUILD=1`을 더해 신전 건설이 다른 구현에 전달되는지 봤다(`extracted/cross-5`·`cross-6`).

| 장면 | 결과 |
| --- | --- |
| DN 호스트(서버)가 바람 신전을 지음 | DN SP 6500→1500. elecpj 참가자 월드에 TYPE 123 신전(SID 15265, 좌표 126,207·132,205)이 새로 생기고 그 섬의 표면이 신전 테마(TYPE 121)로 바뀜 |
| elecpj 참가자가 바람 신전을 지음(서버는 DN) | 참가자 쪽 예측 객체(SID 120) 뒤 DN 서버가 만든 신전 SID 15267이 같은 좌표(130,55)에 생기고 건설 완료(HP 5000), 참가자 SP 6500→1500 |
| elecpj 호스트가 신전을 지음(DN 참가자) | elecpj 쪽 완공·SP 1500. DN 쪽은 LAN 전투 월드를 덤프할 장치가 없어(`session-dump`는 단일 미션 월드만) 객체 대조를 못 했다 |

참가자 예측 SID(120)가 서버 SID로 바뀌는 것은 elecpj끼리에서도 같은 정상 흐름이다(그때 두 창 도구는 상대 앱에 같은 SID가 보일 때까지 기다려 예측 객체를 세지 않았다). 이번 스크립트는 상대 대신 자기 자신을 비교 대상으로 넘겨 예측 객체를 먼저 잡았고, 완공 대기에서 기한 초과로 끝났다 — 제품 차이가 아니라 시험 도우미 사용 오류다.

## E2954 구현 간 서버 인수·재접속 (2026-12-23)

`CROSS_TAKEOVER=1`로 호스트를 강제 종료하고 다른 구현의 참가자가 서버를 넘겨받은 뒤, 종료한 쪽을 같은 사용자 루트로 다시 띄워 시작 복구 질문 `Yes`로 들어오게 했다(`extracted/cross-8`·`cross-11`).

| 장면 | 결과 |
| --- | --- |
| elecpj 호스트 강제 종료 → DN 참가자 | DN이 종료 없이 전투 계속(인수) |
| elecpj 호스트 재실행 → 질문 → `Yes` → **DN 서버**에 재접속 | elecpj phase14·Ready, `LanClient`, owner1, SP 6500, 사제 SID·좌표 복원. DN 화면에 `Host is present` |
| DN 호스트 강제 종료 → elecpj 참가자 | elecpj가 같은 World로 `LanHost`·리스너·phase14·Ready(인수) |
| DN 호스트 재실행(`startupStateCheck=1`) → 질문 → `Yes` → **elecpj 서버**에 재접속 | elecpj Player 기록 owner1 플래그 0x43(활성·Ready), DN 전투 화면 진행, 20초 뒤에도 DN 종료 없음 |

두 앱 모두 오류·console 오류 없이 정상 종료했다. [DN 질문·재접속·elecpj 화면](elecpj-dn-lan-cross-resume-2954.png)

한 PC 시험 조건: DN 재실행에도 `--test-peer-port <elecpj 게임 포트>`가 필요하다(DN 2.403과 같은 이유). 스크립트의 결함 두 가지(DN 강제 종료의 종료 코드가 null인 경우, 인수 판정 표식 `__lanTakeoverWorld`)는 고친 뒤 돌렸다.

## E2955 구현 간 채팅과 채팅 중계 결함 수정 (2026-12-23)

`CROSS_CHAT=1`(Enter로 채팅 입력을 연 뒤 글·Enter)로 elecpj 호스트와 DN 참가자가 한 줄씩 보냈다. 처음에는 **DN 참가자의 채팅을 받은 elecpj 호스트가 `웹 제외: 다른 subscriber로의 LAN 채팅 중계` 오류로 멈췄다.**

### 원인 (공유 웹 코어, elecpj 제품 결함)

1. **중계 미구현.** 서버는 받은 41h 채팅의 수신자 목록을 돌며 자기 몫은 표시하고 다른 참가자 몫은 그 참가자에게 다시 보낸다(cpppj `RawChatRelay.cpp`의 player→channel→connected→send). 웹 이식은 이 분기를 "웹 제외"로 막아 두었고 elecpj도 채우지 않았다. DN은 전체 채팅의 수신자에 자기 자신도 넣으므로 서버가 중계해야 한다. elecpj끼리 두 명이면 참가자 채팅의 수신자가 호스트뿐이라 드러나지 않았지만, 세 명 이상 전투에서 참가자가 전체 채팅을 보내도 같은 오류가 났을 경로다.
2. **고정본문 수신기 덮어쓰기.** 중계를 넣자 다음 41h가 지연 분배에서 `지연 receiver의 장기 고정본문 전환 미완료:0x41`로 멈췄다. cpppj `RegisterChatPacket`은 Client가 설치한 장기 고정본문(42dc90)이 있으면 metadata를 검증하고 그 F를 다시 붙인 뒤 끝내는데, JS `registerChatPacket`은 이 분기 없이 Session 수신기로 덮어썼다.

### 수정

- `webpj/www/ui/raw-chat-relay.js`: 다른 수신자는 `hooks.player`가 있으면 원문대로 중계하고, 없으면(webpj 단일 미션) 예전처럼 거부한다. `registerChatPacket`에 cpppj baseline 분기(42dc90 고정본문 유지·metadata 검증)를 옮겼다.
- `webpj/www/core/client-chat-packet-receiver.js`: Client 고정본문 수신기에 cpppj `ClientChatPacketReceiver.cpp`와 같은 player/channel/connected/send 장치를 더했다.
- `webpj/www/core/raw-campaign-session-login-front.js`: 고정본문이 없는 분배표용 Session 수신기에도 같은 중계 장치를 더했다(cpppj `ChatDevices`).

webpj 단일 미션의 채팅도 이제 cpppj처럼 Client 고정본문 수신기(같은 `_receiveCampaignChat`)로 받는다.

### 확인

| 확인 | 결과 |
| --- | --- |
| 교차 채팅(elecpj 호스트 ↔ DN 참가자, `extracted/cross-19`) | 두 화면 모두 `Host> elecpjhello`·`dnguest> dnhello`, 오류 없음 |
| 새 시험 `webpj/tests/raw-chat-relay-forward.test.mjs` | 중계 대상·닫힌 연결·자기 몫 없음·웹 거부·고정본문 유지·metadata 불일치 거부·단독 분배표 등록 7건 |
| 관련 웹 시험(채팅·패킷 분배·로그인 앞단·세션 적재·전송) | 통과 |

## E2958 구현 간 송금 (2026-12-23)

`CROSS_MONEY=1`로 두 방향 송금을 실제 메뉴로 했다(`extracted/cross-m7`).

| 순서 | 조작 | elecpj 호스트 SP | DN 참가자 SP(elecpj 월드) | 안내 |
| --- | --- | --- | --- | --- |
| 시작 | — | 6500 | 6500 | — |
| elecpj → DN | elecpj 게임 메뉴 Players → `dnguest` → 플레이어 창 `Send Money >` → `Send 300` | 6200 | 6800(DN 화면도 6800) | DN `Host sent you 300 Storm Power` |
| DN → elecpj | DN F9 플레이어 목록 → 호스트 → `Send Money >` → `Send 700` | 6900 | 6100(DN 화면도 6100) | elecpj `dnguest sent you 700 Storm Power` |

[화면](elecpj-dn-lan-money-2958.png)(왼쪽 elecpj, 오른쪽 DN). 두 앱 모두 오류 없이 정상 종료했다.

## E2959 상대 서버 아래의 건설·생산 (2026-12-23)

참가자가 건설·생산하면 서버가 받아 서버 SID로 만들어 돌려준다. 그래서 참가자 화면에서 **서버 SID(15000 이상)로 완료**되면 상대 구현의 서버가 그 요청을 처리했다는 뜻이다(시험 스크립트의 객체 조회는 참가자 예측 SID를 빼도록 고쳤다).

| 장면 | 결과 |
| --- | --- |
| DN 서버 아래 elecpj 참가자: 신전 → 워크샾 건설 → 유닛 생산 → 배치(`CROSS_ROLE=dn-host CROSS_PRODUCE=1`, `extracted/cross-p2`) | 신전·워크샾(TYPE 85, SID 15258) 완공, 생산 TYPE 77이 덱에 들어오고 배치 뒤 서버 SID 15261로 완료(HP 700), SP 300 |
| elecpj 서버 아래 DN 참가자: 바람 신전(`CROSS_DN_BUILD=1`, `extracted/cross-b1`) | elecpj 월드에 DN 소유 TYPE 123 신전 SID 15284가 생겨 완공, elecpj 쪽 DN SP 1500 |

남은 것: elecpj 서버 아래 **DN 참가자의 워크샾 생산·배치**(DN 사제 위치가 건설 뒤 바뀌어 화면을 보며 좌표를 정해야 해 이번에 하지 않았다). 교차 스크립트는 E2962에서 정식 도구가 됐다.

## E2962 교차 시험 정식 도구 (2026-12-23)

임시 스크립트를 `elecpj/tools/smoke-lan-cross.mjs`(elecpj 보조 함수는 `smoke-lan-battle-start.mjs`에서 쓰는 것만 가져옴, lint 통과)와 `elecpj/tools/cpp-lan-side.py`(cpppj MCP 드라이버)로 옮겼다. DN 실행 파일은 기본 DN 개발 빌드이며 `NETSTORM_CROSS_DN_EXE`로 바꿀 수 있다.

```powershell
$env:CROSS_ROLE='elec-host'; $env:CROSS_CHAT='1'; node elecpj/tools/smoke-lan-cross.mjs extracted/<새 폴더>
```

역할 `elec-host`·`dn-host`·`elec-host-cpp`·`cpp-host`, 장면 `CROSS_BUILD`·`CROSS_TAKEOVER`·`CROSS_CHAT`·`CROSS_MONEY`·`CROSS_PRODUCE`(dn-host)·`CROSS_DN_BUILD`(elec-host). 정식 도구로 `elec-host`+채팅과 `cpp-host`를 다시 돌려 통과했다(`extracted/cross-tool-1`·`-2`). 실제 창을 띄우므로 AGENTS 실행 확인 규칙을 따른다.
