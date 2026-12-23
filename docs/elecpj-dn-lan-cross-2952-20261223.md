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

- 전투 안의 건설·생산·채팅·송금, 접속 끊김·서버 인수·재접속을 서로 다른 구현끼리 하는 것.
- 별도 PC 두 대, 한국어 화면.
