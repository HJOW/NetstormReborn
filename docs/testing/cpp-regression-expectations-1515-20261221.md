# 벌룬·룬 검사 계약 교정 (1515)

HJOW-Athlon에서 CP-REG-3의 건설 소유권 집중 대상에 남은 두 실패를 판정했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. 제품 소스·원본·fixture는 수정하지 않았다.

## 판정과 변경

`ClientBalloon_NonFrameEventRequiresActualCarrierRuntime`은 일반 사건2가 옛 미연결 예외를 던질 것으로 기대했다. 현재 `RawSurfaceBalloon.cpp`는 실제 `CarrierRegular().Handle`을 호출하며 그 부모 `ResourceDamageableRegular`는 피해/건설 사건 이외의 payload를 원문496e70대로 반환한다. 검사를 `ClientBalloon_NonFrameEventUsesCurrentCarrierParent`로 바꿨다. 유한 payload와 NaN 비트 보존을 확인하고, 현재 `GameAux`의 실제 피해 사건은 필요한 장치가 없어 명시 오류로 거부되는지도 확인한다. 프레임 불변·World 미대여 단언은 유지했다.

`rawRunePostPop_real_pop_construction_complete_and_304`는 실제 Rune 생성·Pop·건설 완료·Repop과 사건304 예약을 검사하지만 PATCH Activate가 요구하는 송신 경계가 빠졌다. 첫 실행은 `현재Squid Pop의실제전송미연결`로 실패했다. 선택된 송신 SID/플래그를 기록하는 관측 장치를 연결하고 PATCH의 순서가 `{rune,10}`(최초 abstract) → `{rune,9}`(완료 Repop)인지 단언했다. CD에서는 해당 PATCH 송신이 없음을 확인한다. 기존 HP·공간 해제/등록·완료음·장부·예약 시각/횟수·Kernel 단언은 그대로다. 빈 성공 callback이나 제품의 미연결 거부 완화는 추가하지 않았다.

## 검증

교정 전 두 사례는 각각 실패체크1개로 재현했다. 교정 후 벌룬9사례·룬2사례가 통과했고 `netstorm_construction_owner_tests` 전체 **657/657·실패체크0·종료0**을 확인했다. Release 제품/주 검사 빌드가 종료0이며 주 검사 실행 파일의 룬2/2도 통과했다. 원본·fixture 등 보호2,817파일의 SHA-256이1514의 불변 장부와 동일했다. [결과 JSON·원시 로그 해시](cpp-regression-expectations-1515-20261221-results.json)에 기록했다. 1514의 전체 CTest 5,484사례·77실패사례·237실패체크는 당시 기준으로 유지하며 이번 집중 결과로 전수 통과를 주장하지 않는다.

원시 자료는 `extracted/cpp-regression-expectations-1515/`에 보존한다. 실제 게임/GUI·사제 포획/희생·특정 적 공격·승리 시험은 실행하지 않았다. CP-REG-3의 나머지 Pop·사제·건설 실패는 계속 남는다.

## 멀티 시작 입력의 준비 조건

우선 항목 CP-MPBUG-1은 기존1498 두 시도에서 실제 활성 입력이 성립하지 않아 미판정이다. `RawMenuControls.cpp`의 `raw_chat_input`은 제어문자의 TSV 혼입을 피하려고 문자열 바이트를 **16진수**로 보고한다. 과거 임시 probe의 `testpending` 직접 부분문자열 비교는 실제 입력 성공을 판정할 수 없다. 후속 probe는 16진수를 복호화해 입력 바이트와 활성 Console을 확인하고 메타 수신 또는 같은 State7을 연결해야 한다. 이 발견을 NB12 재현/미재현으로 세지 않는다.
