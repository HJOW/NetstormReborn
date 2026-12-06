# 길게 눌러 오른쪽 클릭 설정·메인 Options — 단위1451 (CP-LPRC-2)

2026-12-06, HJOW-Athlon(마지막 디컴파일 PC 변경 없음, 원문 변경·재디컴파일 없음). 공통 계약은 [long-press-right-click-20261206.md](../long-press-right-click-20261206.md)(2.4·2.5절)다. 입력 변환은 CP-LPRC-3에서 하며 이 단위는 설정과 메뉴만 연결한다(저장된 값을 아직 읽는 소비자는 없다).

## 구현

- `LongPressRightClick.h/.cpp`: `ParseLongPressEnabledTarget`·`ParseLongPressMsTarget`(`Patch1101.SetLongPress(0|1)`·`Patch1101.SetLongPressMs(1000…3000)`, 정확한 형식만 인정)와 `LongPressTimeLabel`(`1.5 sec` 번역 키).
- `RawGameMenus.h/.cpp`: 훅 `compatibilityLongPress`(토글 한 행)·`compatibilityLongPressTimes`(하위 메뉴 다섯 행). 비어 있으면 원문 메뉴를 그대로 둔다. 메인 Options에서 Anti-Aliasing 뒤·Pause 앞에 둔다.
- `UberGump.cpp`: 메인 Options 훅에만 채우고 게임 중 ESC Options는 비운다. 선택은 `SetInt`로 저장하며 시작 때 기본값을 쓰지 않는다. 누락·무효 값은 읽을 때 정규화(켜짐·1500).
- 번역 7키: 공통 xlat 한국어·일본어, 유럽 3개 언어는 `european-overrides.json` + `tools/build_european_languages.py --write`. webpj 복사본은 `prepare-assets`로 갱신했다(`check-assets` 일치, 관련 webpj 검사 58건 통과).

## 검증

- 집중: `netstorm_long_press_tests` 9건, `netstorm_campaign_game_menu_tests` 11건, `netstorm_korean_text_tests` 53건, `netstorm_main_popup_tests` 177건 통과(실패 0).
- 실제 GUI(`--run assets/game-data --window --ui-script`, 임시 사용자 데이터 폴더): 새 설정에서 토글 체크·시간 1.5초 체크 → 토글 끔(체크 해제)·2.5초 선택 → 재실행(한국어)에서 끔·2.5초 유지. `longPressRightClick=7`·`longPressRightClickMs=1234` 같은 무효 값은 켜짐·1.5초로 표시. 일본어·독일어·프랑스어·스페인어 라벨 표시 확인. ESC Options에는 없다(코드에서 비움).
- Reset All 뒤 기본값: 실제 Reset All은 `options.cfg`를 지우므로 새 사용자 폴더(누락)에서의 켜짐·1.5초 표시로 대신 확인했다.
- 산출물: `extracted/lprc-1451/`(Git 제외).
