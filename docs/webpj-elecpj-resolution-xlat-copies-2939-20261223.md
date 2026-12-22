# 해상도 번역의 웹 사본 재생성과 한국어 행 보충 — WB04-E2939

대상: `WB-L13-06`. DN 2.370(`379cace76`)이 공통 번역 `assets/lang` 다섯 언어에 1280×960~3840×3072 해상도 11행을 더했으나 웹 사본과 자산 매니페스트를 다시 만들지 않아 `check-assets`가 exit1이었다.

## 한 일

- `npm --prefix webpj run prepare-assets`로 `webpj/www/data`의 일본어·독일어·프랑스어·스페인어 `xlat.*`와 `manifest.json`을 다시 만들었다(511개 파일).
- 한국어 웹 번역표 `webpj/translations/xlat.korean`에는 해상도 행이 하나도 없었다(영어 원문 `1280 by 720` 표시). 공통 한국어 번역표의 21개 행(`640 by 480` ~ `3840 by 3072`)을 같은 값으로 옮기고 `www/data/d/xlat.korean`을 다시 만들었다.

## elecpj 해상도 하위 메뉴 판정

- 라벨은 `display.resolutions`가 `폭 by 높이`로 만들고, 펼침 메뉴의 `buildPopupItems`가 `translate`를 모든 하위 항목에 적용한다.
- 실제 배포 번역표(`www/data/d/xlat.*`)에서 일반 7개·업스케일 12개, 모두 19개 크기를 조회했다. 영어는 원문 `by`, 한국어·일본어는 `×`, 독일어 `mal`, 프랑스어 `par`, 스페인어 `por`이며 번역 누락은 없다.
- `elecpj/tests/display-modes.test.mjs`에 다섯 번역 언어의 19개 라벨 검사를 더했다(5/5).
- 웹에는 해상도 메뉴가 없어 화면은 바뀌지 않는다. 원본 비교 모드의 `640 by 480` 등 세 행은 한국어에서 `×` 표기가 된다.

## 검증

- `check-assets` exit0.
- webpj `assets`·`korean`·`korean-ingame`·`korean-gameplay-xlat`·`korean-production-chat-xlat`·`korean-mission`·`bundle-fresh` 검사 60/60.
- elecpj `display-modes` 5/5, 해당 파일 ESLint 통과.
- 웹 번들 입력은 바뀌지 않아 다시 만들지 않았다. 게임·창은 실행하지 않았다.
