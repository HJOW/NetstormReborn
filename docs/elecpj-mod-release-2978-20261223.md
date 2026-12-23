# E2978 복구 뒤 MOD 실행·종료 확인과 `UberReconnect.inc` 대응표 최종 판정 (EL-9-15·16, 2026-12-23)

## 결론

- **EL-9-15 완료:** MOD 켬 LAN 전투에서 호스트를 강제 종료·참가자 인수·원래 호스트 재기동·복구 Yes로 되돌린 뒤(`NETSTORM_LAN_TEST_MOD=removed`), 복구한 앱의 고정 사본 MOD가 실행되고(E2974), 그 앱이 실제 게임 메뉴 Quit Game → Quit로 끝내면 **프로세스가 종료 코드 0**으로 끝나며 남은 참가자(인수한 호스트)의 MOD는 계속 실행(고정 사본 1, disposed 아님)된다(`extracted/lan-mod-removed-3`). 오류 중지 유지는 `fault` 사례(E2974·E2976 재확인). 이 LAN 전투의 게임 메뉴에는 "Quit Game"만 있어 복구 앱의 종료는 앱 종료다. 남은 쪽의 이탈 안내는 60초 안에 보이지 않았는데, 이는 참가자 이탈 뒤 호스트 안내가 없는 CPP 동작과 같다(EL-9-70, E2950).
- **EL-9-16 완료:** Electron 대응표 `cpppj/src/client/UberReconnect.inc` 행을 partial → **port**로 판정했다(base `452b8a9d4` 뒤 cpppj 변경 없음). 근거: 같은 입력 재생의 Session 전체·프레임 경계·지형·GameAux·Registry 차이0(EL-9-11·12·85·86), 실제 두 창 냉시작 재접속(E2951), MOD 켬 재접속 고정 사본·오류 유지·불일치 거절과 복구 거절 안내(EL-9-14), 복구 뒤 MOD 실행·종료(EL-9-15). 남은 EL-9-13(메타 UDP 상속 복구)은 메타 경로 전투가 전제라 두 대 PC 확인이며 코드 이식 잔여가 아니다. 대응표는 port 125·partial 46이 됐다(`port-map` 원천 일치).

## 장치 변경

`elecpj/tools/smoke-lan-battle-start.mjs`의 `removed` 사례 끝에 복구 앱의 실제 메뉴 종료와 종료 코드·남은 참가자 MOD 상태 확인을 더했다. 첫 회차(`lan-mod-removed-2`)는 종료 뒤 닫힌 창을 다시 읽으려다 실패했다(도구 교정).

## 검사

elecpj lint(도구), `port-map` 원천 일치. 제품·공유 소스 변경 없음.
