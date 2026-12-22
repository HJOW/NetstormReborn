# elecpj 애시드 바리케이드·아크 스파이어 좌표 검색 결함 수정과 원격 회전 검증 (E2931, 2026-12-22)

HJOW-Athlon에서 EL-10-03(NB15 원격 애시드 바리케이드 회전)을 실제 두 창으로 검사하다가 **게임을 중단시키는 제품 결함**을 찾아 고쳤다. 고친 뒤에는 호스트와 원격 Client 모두 두 시설이 회전했다.

## 결함

두 번째 애시드 바리케이드가 같은 축에 놓이면 첫 시설의 주기 처리에서 예외가 났다.

```
RangeError: 다이스 삭제의 현재 typed 조회 TYPE 범위
  RawDaisDeletion.findTypeAtPoint ← findTypeAt ← RawArcSpire.collect ← RawAcidFence.attack
```

원인은 `webpj/www/core/raw-surface-storage.js`의 장기 기본 Regular 훅 두 곳(아크 스파이어·애시드 바리케이드, E1832 추가)이 좌표 검색 `find(x, y, type)`를 SID 기준 `RawDaisDeletion.findTypeAt(pool, hash, types, source, type)`에 연결한 것이다. x를 SID로, y를 TYPE으로 해석했다.

- y ≥ 188: `RangeError`가 나고 게임이 메인 메뉴 상태로 중단됐다(호스트·원격 모두). 완공 중이던 시설도 진행하지 못했다.
- y < 188: 예외 없이 엉뚱한 칸을 검색해 **이웃을 찾지 못했다**(연결·회전·공격 없음).

`usesNativeTransmissionDevices()` 경로는 elecpj(`nativeClientDevices` 기본 true, LAN 가능 호스트)의 LAN 전투뿐 아니라 단독 미션에도 쓰인다. 웹 배포(webpj)는 LAN 제공이 없어 Session 훅(`world.find`)을 쓰므로 영향이 없었다. 두 훅을 점 기준 `findTypeAtPoint`로 바꿨다(같은 파일의 보호막 훅과 같은 형식).

## 회귀 시험

`elecpj/tests/bridge-defense-regular.test.mjs`의 `장기 애시드 바리케이드 이웃 점 조회 y=100·215`. 수정 전에는 두 건 모두 실패(TYPE 자리에 y가 들어감), 수정 후 통과한다. 기존 CPP 대조 fixture는 이웃이 없는 한 시설만 다뤄 이 결선을 검사하지 못했다.

## 실제 두 창 — `extracted/el10-acid-2931l`

`smoke-lan-battle-start.mjs`에 `NETSTORM_LAN_TEST_ACID=1`을 추가했다. 상대 창의 실제 `SendBucks` 두 번 → Host 사제 메뉴로 Rain Temple·Rain Workshop 건설 → 워크샾에서 Rain Generator(`rainBattery`)·Acid Barricade(`rainFence`)를 생산해 두 시설을 같은 X축에 배치한다. 기술 145·76은 브리핑 `GetTechnology` 단추와 같은 지급 경로(`learnNewTechnology`)로 Host에 시험 준비했다. 건설·생산·송금·배치 판정은 제품이 했다.

| 시설 | 위치 | HP | Host 관측 프레임 | 원격 관측 프레임 |
| --- | --- | --- | --- | --- |
| 15283 | (131,218) | 700 | 0·1·2·3 | 0·1·2·3 |
| 15284 | (134,218) | 700 | 0·1·2·3 | 0·1·2·3 |

두 앱 콘솔 오류·페이지 오류 0. 수정 전 실행(`el10-acid-2931k`)의 콘솔에는 위 `RangeError`와 `Regular failure ... TYPE145`가 남아 있다. 적 공격·피해·포획·승리는 수행하지 않았다.

같은 도구에서 확인한 시험 조작 주의: 상대 창의 `SendBucks`는 그 창을 앞으로 가져온 뒤에야 처리됐고, 창 전환 직후 첫 우클릭은 포커스 처리에 먹힐 수 있어 도구가 최대 세 번 다시 누른다.

## 검증

- `node --test elecpj/tests/bridge-defense-regular.test.mjs` 통과, webpj·elecpj lint 통과, 두 번들 빌드 성공(webpj 번들 6.17MB/한도 9.9MB).
- 전체 회귀는 정기 주기에서 확인한다.
