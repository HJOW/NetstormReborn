# E1849 EL-9e1e 두 앱 Start — State7~10·두 월드 Ready·완료 제품 기준

2026-12-09, HJOW-Athlon. EL-9e1e의 제품 시작 기준과 EL-9c4b3b Start·State7 인계 / EL-9c4a 상위 제품 합의를 닫았다. 직전 단위는 [E1848 MOD 전투](docs/elecpj-mod-lan-battle-1848-20261209.md)다.

## 구현과 범위

- 제품 코드 변경은 없다. `elecpj/tests/netstorm-general-battle-start.test.mjs`에 두 Native 제품 Client의 실제 Start/ACK 검사를 추가했다.
- 같은 실제 메뉴 입력으로 Host/Join을 선택하고 대기실 입장·명단 2명 합의를 양쪽에서 확인한 뒤 Host Start로 두 쪽 `pendingLanBattle`을 만든다.
- `poll()` 뒤 양쪽 요청 소비와 서로 다른 일반 World 준비·`connecting`을 확인한다(State7 인계).
- 실제 로그인/타이머만으로 양쪽 `localConnectionReady`까지 진행하며 `phase/current/next`를 매 단계 기록한다. Ready 합성·직접 성공 쓰기가 없다.
- 양쪽 완료는 같은 월드를 HUD에 묶고 실제 전체 저장 976바이트를 남긴다.

## 검증

- 신규 검사 1건 포함 해당 파일 17/17 통과. 관측된 전이는 양쪽 동일 `6/0/7 → 8/0/9 → 10/0/10 → 14/0/0`이다. 6/0/7은 State6 대기에서 다음 7 예약, 8/0/9는 State8에서 다음 9, 10/0/10은 State10, 14/0/0은 Ready다.
- 양쪽 `playerKnown=1`, `resourcePoolBits` 동일(같은 전투 seed 공유), 완료 뒤 같은 월드 유지·`connecting=false`·사용자 입력 존재·`worldBound`·완료 세션 일치를 양쪽에서 확인했다.
- 실제 전체 저장은 양쪽 경로에 976바이트로 존재한다. 반납은 장면 `finish`가 두 앱 모두 정리하며 정리 실패가 있으면 검사 실패로 전파된다.
- elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1850·웹 Node26 E1851·Node22 E1855)다.

## 다음 단위

E1850 Electron 전체 회귀 뒤 E1849 이후 제품 입력 caller(c4b2)·메타 Source·저장 마감(e2c)·복구(e3)로 진행한다. 실제 개발/배포 두 창 실물과 사용자 교차 확인은 EL-9e/9g에 남는다.
