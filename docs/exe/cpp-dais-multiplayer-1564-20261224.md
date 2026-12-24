# LAN 희생 후반 결선 — CP1564

2026-12-24 HJOW-Athlon. 마지막 정밀 디컴파일 PC도 HJOW-Athlon이며 기존 정밀 원문을 읽었다. 원문/원본/fixture를 수정하거나 재생성하지 않았다. **CM-DAIS-MP-1의 코드 판정·결선과 집중 검사를 완료했다. 실제 LAN 두 참가자의 희생 실행은 다음1565에 남는다. 3차 전체 완료가 아니다.**

## 원문 의미와 구현

- `RawCampaignRitual.inc`의 `multiplayerStatus`는 원문 `00448fd0`이며 기존 `BattleGate().TeamFinished()`의 현재 판정을 0/1로 반환한다. 현재 battle/missionPost/ScriptBreak/서버9, subscriber/관전자/양방향 동맹/사제 상태를 읽는다. 예전 독립 fixture의3 같은 임의 상수를 연결하지 않았다.
- `00449b30`의 사망 안내는 원래 제단 WORD의 사제 owner와 현재 Dais owner를 구별한다. 로컬 사망은 `MultiplayerPriestDead(현재owner색,현재이름,TeamFinished)`이고, 제삼자는 `MultiplayerOtherPriestDead(원래색,원래이름,현재색,현재이름)`이다. `0048f550`은 실제 Player 번호의 하위BYTE이고 `004cef50`의 색은1~8 각각 `~l/~r/~w/~u/~s/~y/~d/~a`, 기본 `~q`다. 기존 Stormpower/Upgrade 안내도 유지한다.
- 새 `DaisSacrificeTell`은 현재9 Player의32BYTE NUL 이름과 원문256BYTE 서식을 사용한다. 원문 표시 바이트는 기존 UTF-8 Tell 진입에서만 변환하며 실제 기존 번역 섹션을 연다.
- `localSpecial(0)`은 원문 `0044fa00(0)` 전체다. 현재 Core+4 rank를 최대값에 맞춰 증가·제한한 뒤 Chat 랭크 접두를 갱신한다. 최대값 `004c6c20`은 현재 `005411cc` TYPE의 B/C 프레임 개수 곱-1이다. 조건에 따른 최대값/Core 재조회도 유지했다.
- 인수0은 현재 기술 부모의 flags14(4 또는10h) 내용물을 실제 finder/Destroy로 제거한다. `004923a0`처럼 한 번 캡처한 현재 부모에서 종류WORD를 확인하고 없으면 기존 contained 생성자를 호출한다. 기본 TYPE는 `0054126c`/`00541174`/`00541258`(기본133/71/128)과 `00470a90(subscriber%3)`의 `00541184/188/18c`(75/76/77)다. 워크샾 TYPE로 대체하지 않았다.
- 현재 rank를 다시 읽어 `NewRank(rank+1)` Tell → 실제 Battle/Fort snapshot `004bfac0` → 기존 복구 저장 `004b54e0` 순서를 실행한다. 비영 인수는 rank/접두 뒤 반환한다. 최대 rank에 도달해도 인수0의 재구성·저장은 실행한다.

실제 Session은 같은 CoreData/Player/기술 부모·contained·factory·Chat/Tell·snapshot/복구 writer를 재사용한다. 기존 시작 완료 전 복구 게시 차단도 유지한다. wire/fort 형식과 원문 `RawDaisRegular` 본체/fixture는 변경하지 않았다. CD10.72의 `0045ef80` 대응은 문서 대조만 기록하며 실행 복원은 보류D1이다.

## 검증

Release NetstormCpp/NetstormRoot/집중 대상 빌드 종료0. 새 안내/상태/랭크7사례, 실제 Session 기술 재구성1사례와 기존 인접16사례, 합계 **24/24·실패 체크0**이다. 실제 Session은 선택한 Player의 rank2→3, 기존 windBattery 제거, 기본 기술4개 생성, 접두1회와 NewRank(4), 실제 snapshot/후속 복구 호출의 정상 반환을 확인했다. Guide를 생성하지 않은 미션 Session이므로 현재 Mission0·기존 missionPost 복구 자연 반환을 사용했다. 이 검사를 LAN 복구 파일 작성 성공으로 세지 않는다.

처음 실제 Session 검사는 생산의 getTeleportTechFree 기본 설정 장치 누락, 다음은 현재 Mission getter 누락으로 각각1실패였다. 테스트에 실제 기본값0과 Guide 없는 현재 Mission0을 제공한 뒤 통과했다. 제품에 빈 성공을 넣거나 기존 단언/fixture를 바꾸지 않았다. 원시 실패도 보존했다.

최종 집중 검사는 새 `NETSTORM_USER_DATA` 아래서 실행했고 보호 해시가 불변이다. [결과 JSON](../testing/cpp-dais-multiplayer-1564-20261224-results.json). 원시는 Git 제외 `extracted/evidence/cpppj/dais-multiplayer-1564-focus*`다.

`netstorm_dais_multiplayer_tests.exe`는 게임 배포판에 넣지 않는 콘솔 검사다. 인수 없음은24사례 전체, `--list`는 목록, `--filter <부분 이름>`은 해당 사례를 실행한다.

```powershell
cpppj/build/bin/Release/netstorm_dais_multiplayer_tests.exe
```

제품 Netstorm.exe SHA-256 `59f02683b1faa9126236d0c62ba59b1e8c2b349226f511f2ba42bc394405ade4`, R.exe `9092a2b14d3d83b3ade4886e6a1ec2b34ea8c0f21e3e50074860c7f833ffdc5b`다. 최신 ZIP1557은 아직 새 제품을 담지 않았다. 다음은 시험 준비한 실제 두 참가자 LAN 희생(사망 안내/랭크·종료 없음) → 현행 전체 CTest → 최종 배포와 3차 요구별 감사다. 자연 포획/승리/실물 LAN은 사용자 확인 범위를 유지한다.
