# E2933 — 터치 화면용 조각 회전 버튼(webpj·elecpj, WB-LPRC-4) (2026-12-22)

## 사용자 결정

2026-12-22 사용자 지시: 다리나 회전 가능한 유닛을 마우스(터치)로 집은 동안 화면 우측 하단에 동그란 "회전" 버튼을 보이고, 누르면 집은 대상을 한 번 회전시킨다. 배치하거나 취소하면 버튼은 사라진다. **webpj·elecpj에만 반영한다**(cpppj·dotnetpj는 바꾸지 않는다). 보류였던 D11의 webpj/elecpj 몫이 이것으로 정해졌다.

## 동작

- **표시 조건:** 커서에 조각을 집었고(`lockDepth` 0, 미리보기 있음) 그 타입이 회전에 따라 모양이 바뀌는 타입(패턴 표 보유: 섬 조각·다리·섬/받침·발사 방향이 있는 유닛)일 때. 대화창·모드 창·숫자 입력창·최종 엔딩 중에는 숨긴다.
- **한 번 누르기:** 마우스 오른쪽 클릭과 같은 회전이다(`rotmode` 방향 설정 반영, `rotatepiece.wav` 재생). 오른쪽 클릭·←/→ 키는 그대로다.
- **위치:** Canvas 우측 하단, 지름 72px, 오른쪽 16px·아래 40px(맨 아래 안내 문구를 가리지 않는 높이). 전체화면·크기 변경 시 함께 옮긴다.
- **문구:** 한국어 `회전`, 영어 `Rotate`, 일본어 `回転`, 독일어 `Drehen`, 프랑스어 `Pivoter`, 스페인어 `Girar`. 표에 없는 언어는 영어다.

## 구현

| 위치 | 내용 |
| --- | --- |
| `webpj/www/ui/rotate-button.js` | 새 DOM 버튼(`RotateButton`). 버튼 위 포인터는 Canvas 배치 입력이 되지 않는다. |
| `webpj/www/core/raw-canon-type.js` | `canonTypeRotates(type, patternTypes)` |
| `webpj/www/core/raw-campaign-session.js` | `heldPieceRotates()` |
| `webpj/www/netstorm.js` | 생산 HUD 도킹 때 생성, 입력 프레임 뒤 표시 갱신, 배치·크기·해제 연결 |
| `webpj/www/core/netstorm-state-world.js` | 상태 월드 정리(Electron 편집기 경로)에서 함께 제거 |

## 검사

- `webpj/tests/rotate-button.test.mjs` 3/3: 회전 가능 타입 판정, 버튼 위치·표시·클릭, 언어 대체.
- `webpj/e2e/rotate-button.spec.js` 2/2 (Chromium 화면 없는 실행, `hasTouch`): Tutorial1에서 다리를 탭으로 집으면 버튼 표시, 탭마다 방향 +2, 취소(ESC) 뒤 숨김, 회전한 다리를 탭으로 배치하면 숨김, 페이지 오류 0.
- 가짜 `this`를 쓰는 입력 프레임 시험 58개: `elecpj/tests/netstorm-editor-ui.test.mjs`의 "DOM 버튼 1개" 단언을 2개로 고친 뒤 통과.
- webpj·elecpj lint, 양쪽 빌드, 웹 번들 6.18MB(한도 9.9MB).

## 하지 않은 것

- 실물 터치 기기·펜·모바일 브라우저 체감은 사용자 확인(UV)이다.
- Electron 실제 창에서의 버튼 표시 화면 확인은 하지 않았다(공유 소스·빌드·편집기 정리 시험까지).
- 정기 전체 회귀는 이 단위에서 돌리지 않았다.
