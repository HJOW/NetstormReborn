# elecpj 전체화면: 메인 메뉴 전 마우스 커서 정지 교정 (E2811, 2026-12-20)

## 증상

사용자 제보: elecpj를 전체화면 모드로 실행하면 메인 메뉴가 나오기 전까지 마우스를 움직여도 커서가 움직이지 않는다.

## 원인

- 전체화면 기본 화면 비트(`workingFullScreenFlags`)는 소프트웨어 커서(64)를 포함한다. 이때 OS 커서는 숨기고 `elecpj/src/platform/software-cursor.js`가 만든 캔버스 층이 커서를 그린다.
- 층의 위치는 공유 `netstorm.js`가 `_applyCursor()`를 부를 때만 바뀌었다. 프레임 루프는 `mainMenu` 상태에서만 이를 부르고, Canvas의 `pointermove` 처리는 좌표만 기록한다.
- 따라서 자산 적재 직후 한 번 그린 커서가 로딩·"클릭하여 시작"·시작 제목 그림 동안 그 자리에 남았다. webpj는 CSS 커서를 쓰므로 해당하지 않는다.

## 수정

`software-cursor.js`가 층을 붙일 때 루트의 `pointermove`(캡처 단계)·`pointerleave`를 직접 듣고 층을 옮긴다. 반납(`dispose`) 때 두 리스너를 뗀다.

- 주 포인터만 따라간다(`isPrimary === false` 무시).
- 창 밖으로 나가면 숨긴다. Native 제목의 커서 숨김(`presentation.cursorVisible(false)`)은 이동으로 풀리지 않는다.
- 공유 `webpj/www` 소스·번들·대응표 base는 바꾸지 않았다(elecpj 전용 모듈만 수정).

## 검증 (HJOW-Athlon, `NETSTORM_USER_DATA` 격리)

개발 실행(`electron elecpj`, 전체화면 flags 235)에서 CDP 포인터 이동 (200,150)→(500,400) 뒤 커서 층의 `left/top`을 읽었다.

| 장면 | 수정 전 | 수정 후 |
| --- | --- | --- |
| 로딩(`?startwait=8000`) | 따로 재지 않음 | (190,144)→(490,394) |
| 클릭하여 시작 | (661,677) 고정 | (190,144)→(490,394) |
| 시작 제목 그림(`?title=1`) | 따로 재지 않음 | (190,144)→(490,394) |
| 메인 메뉴 | (190,144)→(490,394) | (190,144)→(490,394) |

- 집중 시험: `software-cursor`(새 사례 1개 포함)·`netstorm-native-title` 7/7.
- 연관 시험: `cpp-runtime-initial-start`·`socket-title`·`title` 통과, `cpp-runtime-crt-start` 15/15(3개씩·4개씩 나눠 실행). 첫 실행은 파일 전체에 건 550초 제한이 4번째 사례를 끊어 나머지를 나눠 다시 돌렸다.
- `npm run lint`·`run port-map`·`run boundaries`·`run build` 통과.
- 정기 전체 회귀는 이번 차례가 아니다.

## 남은 확인

- 자동 입력으로 관측했다. 실제 마우스 조작과 배포 ZIP 실행은 확인하지 않았다(배포본은 다시 패키징해야 반영된다).
- 소프트웨어 커서는 renderer가 그리므로 시작 중 긴 동기 작업이 있으면 그동안은 멈출 수 있다. 별도로 측정하지 않았다.
