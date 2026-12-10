# E1887 — 복구 세션 반납과 늦은 저장 게시 차단

2026-12-11, HJOW-Athlon. `EL-9e3c1d`를 사용자 목표 재개 뒤 첫 단위로 진행했다. 선행 HEAD는 `787dfa682`이며 원본/CD·기존 fixture·다른 판본 소스는 수정하지 않았다. 게임 창은 실행하지 않았다.

## 구현과 CPP 대조

`RawCampaignSession.cpp:6453`의 `RetireRecovery`처럼 공유 Session의 `retireRecovery()`가 현재 `services.recoverySession.retire()`를 호출한다. lease 없는 웹 미션에서는 부작용이 없다. 소멸자는 Runtime 배송 중 반납 관문을 통과한 뒤 전송·자식 정리보다 먼저 lease를 닫는다(`:4343`). 소멸 후 API 호출은 기존 외곽 수명 관문으로 거절한다.

`UberReconnect.inc:10`과 `UberEditor.inc:135`에 따라 저장 삭제는 현재 Session 반납 → 검증된 Prepared 사본 해제 → 원문 파일명 고리 → Native/기록 삭제 순서다. 제품 Client는 기록 거래 장치 유무에 관계없이 반납과 사본 해제를 수행하고, Editor의 Client 없는 직접 삭제도 현재 Session을 먼저 반납한다. 재접속 조립에 있던 앞선 `clearPrepared` 호출을 제거해 삭제 거래에서 순서를 소유한다.

`UberGump.cpp:571·610·652`의 MOD 종료 뒤 반납은 공유 앱의 World 전체 이탈·MOD 최종 소멸·종료 요청과 Electron 플랫폼 최종 종료에 연결했다. State 정리(`RetireWorldForState`)는 Native 저장·자식 정리 뒤 `retireNetstormStateWorld`에서 lease를 닫는다. 전체 World 이탈과 State Runtime 반납의 위치를 구별해 State 정리가 선택하는 앞선 저장을 막지 않는다.

Electron의 독립 메타 World는 아직 구현 전이다(EL-9d). 현재 실제 제품의 단일 `_campaignWorld` 소유자에 연결했으며, 별도 가짜 메타 세션은 만들지 않았다. 메타가 별도 소유자를 도입하면 동일한 반납 계약을 연결해야 한다. `UberReconnect.inc`는 출하 장치·캡처·입력·Poll·전체 복원(e~i)이 남아 partial을 유지한다. 웹 `RawCampaignSession` base도 CP1456 메타 이름 판정까지 유지한다.

## 검증

실제 제품 앱·Native World·복구 lease·임시 사용자 파일·TCP를 사용한 Node 검사이며 창 관측 결과가 아니다.

| 검사 | 결과 |
| --- | --- |
| Session 외곽·웹/Electron 분리 | 8/8 |
| 재접속·Editor·저장 거래 연관 4파일 | 20/20 |
| 최종 종료·State 정리·lease·삭제 거래 6파일 | 36/36 |
| 웹·Electron lint | 통과 |
| 웹·Electron 대응표와 공유 경계 | 오류0, 1,160/226행·56경계 파일·직접 throw28곳/14파일 |
| 웹·Electron 제품/host 빌드 | 통과 |

삭제 거래 검사는 `retire → clear → format → path → remove` 순서를 관찰한다. 제품 전투가 실제 저장한 뒤 삭제할 때 lease가 이미 반납됐는지 삭제 장치 진입에서 확인하고, 삭제 전에 빌린 hooks를 다시 실행해 Native·기록 파일 재생성 없음과 refresh 거절을 확인했다. State Runtime 정리·World 전체 이탈·Client 종료도 실제 lease와 MOD 종료 순서를 각각 관찰했다. 기존 lease 검사는 반납 뒤 미완료 저장의 완료 게시 거절을 포함한다.

번들 신선도 첫 실행은 웹 빌드와 겹쳐 빌드 전 사본(6,075,324바이트)을 읽어 실패했다. 제품 빌드 완료 뒤 재검사1/1(72,458.7994ms)이 통과해 현재 파일과 재빌드 결과의 바이트 일치를 확인했다. 새 제품 웹 번들은6,075,582바이트, Electron 번들은7,023,136바이트다. 로그는 `extracted/*retire*-1887.log`이며 Git 제외다. 정기 전체 회귀 차례는 아직 Electron E1889·웹 Node26 E1890·Node22 E1891이다. 실제 창 재접속·상태 복원은 EL-9e3c2에 남긴다. 다음 단위는 출하 복구 장치 `EL-9e3c1e`다.
