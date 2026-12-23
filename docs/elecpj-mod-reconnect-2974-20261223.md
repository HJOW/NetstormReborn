# E2974 MOD 켬 재접속(고정 사본·오류 중지 유지) 실제 두 창 확인과 LAN 참가자 MOD 시계 역행 결함 수정 (EL-9-14·15 일부, 2026-12-23)

## 결론

- **결함 수정(공유 웹 소스):** LAN 참가자(owner2)의 MOD가 전투 시작 직후 `commandResult: invalidArgument: 모드 게임 시계가 이전 경계보다 작습니다.`로 오류 중지됐다(`extracted/lan-mod-fault-1` modInitial: Peer `faultedIds=["lan.tcp-probe"]`, 관리 설정 자동 비활성). LAN 시각 동기화가 Native 게임 시각을 되돌리는데 웹 `ModGameHost.snapshot()`이 원시 `time().game`을 그대로 공개했기 때문이다. cpppj는 `ClientMods`의 `ModGameClock`이 세션마다 0부터, 뒤로 간 관측은 이전 공개 값을 유지하도록 보정한다. 같은 보정을 `webpj/www/modding/mod-game-host.js`에 넣었다(`#observeGameSeconds`, 진단 `clockHeldObservations`). 단독 미션은 시각이 뒤로 가지 않아 동작이 같다. 시험 `webpj/tests/mod-game-host.test.mjs` 1건 추가(보정 제거 시 실패 변형 확인).
- **EL-9-14 일부:** CPP `tools/cpp_mod_frozen_recovery.py`(E2973 재확인 통과)와 같은 두 사례를 elecpj 실제 두 창에서 같은 판정으로 통과했다. 불일치 구성 복구의 거절 진단(CPP `cpp_mod_mismatch_recovery.py`)은 남는다.
- **EL-9-15 일부:** 복구 뒤 MOD 실행(removed: 고정 사본 1개 실행)·오류 중지 유지(fault: 새 VM 없음)를 관측했다. MOD 종료·반납 시점 관측은 남는다.

## 장치

`NETSTORM_LAN_TEST_MOD=fault|removed node elecpj/tools/smoke-lan-battle-start.mjs <새 결과 폴더>`(인수·재기동·복구 흐름을 함께 켠다). 두 앱의 관리 저장소에 공용 검사 MOD(`shared/modding/lan-v1/examples/tcp-probe.nsmod.json`, fault는 owner1이 공개 tick 30번째에 오류를 던지는 사본)를 설치·활성화하고 LAN 전투에 들어간다. 이 흐름은 호스트(owner1)를 강제 종료·참가자 인수·원래 호스트 재기동·복구 Yes로 잇기 때문에, CPP 사례의 owner2 대신 재기동하는 owner1에 오류/삭제를 만든다. 관측은 `lanBattleContext().modBattle.diagnostics()`(전투 ID·구성 SHA·seed·오류 목록)·`sessionPackages().length`(실행 중 고정 사본 수, CPP `mod_diag.active` 대응)·관리 저장소 `list()`다.

| 사례 | 판정(CPP와 같은 기준) | 결과 |
| --- | --- | --- |
| fault (`lan-mod-fault-2`) | 호스트만 오류 중지(호스트 faulted·실행0, 참가자 faulted 없음·실행1), 오류가 다음 설정을 끄고 다시 켜도 현재 오류 VM은 되살지 않음, 복구 뒤 같은 전투 ID·구성 SHA·seed와 오류 목록 유지·실행0·다음 활성 설정 보존, 인수한 참가자는 계속 실행 | 통과 |
| removed (`lan-mod-removed-1`) | 호스트가 다음 설정을 끄고 삭제해도 현재 고정 사본은 실행1, 복구 뒤 같은 전투 ID·구성 SHA·seed·실행1, 삭제한 설치를 되살리지 않음 | 통과 |

두 사례 모두 두 앱 오류·외부 접속 0, 종료 뒤 대기실·게임 포트 재bind 성공.

## 검사

- 웹: lint, 운영 빌드(번들 6,182,638바이트, 같은 커밋), `mod-*`·`port-map`·`port-map-session`·`elecpj-separation`·`bundle-fresh` 105/105.
- Electron: lint(전체), 운영 빌드, `*mod*` 50/50, `netstorm-general-battle-start`·`lan-battle-reconnect` 47/47, 호스트 경계 일치(56파일·직접 throw 28곳/15파일), `port-map` 원천 일치.

## 정기 전체 회귀 (E2975)

E2971~E2974의 4개 비회귀 단위로 Electron(3단위)·웹 Node26(4단위)이 도래했다. 소스 `10bfd9e6a`(20261223-61)에서 실제 창 시험과 겹치지 않게 순차 실행했다.

| 검사 | 결과 | 시간 |
| --- | --- | --- |
| 웹 전체 `npm --prefix webpj test`(Node 26.13.0) | 7,533/7,533(E2974 시험 1건 추가), 실패·취소·skip·todo 0 | 216초 |
| Electron 전체 `npm --prefix elecpj test`(Node 26.13.0) | 4,075/4,075, 실패·취소·skip·todo 0 | 1,376초 |
