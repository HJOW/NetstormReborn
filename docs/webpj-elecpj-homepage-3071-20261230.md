# webpj·elecpj E3071 — 메인 메뉴를 바꾸는 homepage.js (2026-12-30)

작업 PC HJOW-Athlon. [공통 계약](main-menu-additions-contract-20261230.md) C의 WB-HOME-1·2와 EL-HOME-1이다.

## 쓰는 법

번들 밖의 `homepage.js`가 전역 `window.netstormHomepage = { setup(menu) { … } }` 하나를 정한다. 게임은 메인 메뉴를 만들 때 `setup`을 한 번 부른다. 파일이 늦게 도착하면 도착했을 때 부른다.

| 기능 | 뜻 |
| --- | --- |
| `menu.language` | 현재 언어 이름(`english`·`korean`·`japanese`·`german`·`french`·`spanish`) |
| `menu.addButton({ id, label, row, onClick })` | 버튼 추가. `label`은 문구나 `{ 언어: 문구 }`(없는 언어는 영어), `row`는 1(윗줄)·2(아랫줄, 기본) |
| `menu.overrideButton(이름, 함수)` | 기존 버튼의 클릭 변경. 함수가 받는 `runDefault`를 부르면 원래 동작을 실행한다 |

두 함수는 되돌리는 함수를 돌려준다. 버튼 이름은 언어와 상관없이 영어(`Campaign`, `Help` 등)다. 추가한 버튼은 그 줄의 끝에 붙고, 문구가 길면 모든 버튼의 폭이 함께 넓어진다.

**파일 위치.** webpj는 `webpj/www/dist/homepage.js`(Git 추적)다. elecpj는 원본이 `elecpj/app/homepage.js`이고 빌드가 `app/dist/homepage.js`로 복사한다. 배포판에서는 `resources/app/app/dist/homepage.js`다. 두 파일 모두 자리만 마련한 템플릿이며 아무 메뉴도 추가하거나 바꾸지 않는다.

## 바뀐 것

- 새 모듈 `webpj/www/ui/homepage-menu.js`: 설정 읽기, 정의 검사, 오류 처리. 두 판본이 공유한다.
- `main-menu.js`: 추가한 버튼을 받아 배치한다. 추가한 것이 없으면 배치는 전과 같다.
- `netstorm.js`: 메뉴를 만들 때 연결하고, 버튼의 원래 동작을 `_runMenuCommand`로 나눴다. 원본 비교 모드에서는 연결하지 않는다.
- `index.html`·`debug.html`·`elecpj/app/index.html`: 번들과 따로 불러온다. 없거나 늦어도 게임 시작을 막지 않는다.
- webpj webpack의 폴더 비우기에서 `homepage.js`를 뺐다. elecpj webpack은 원본을 같은 바이트로 복사하고, 배포 검사가 두 파일이 같은지 본다.

## 만드는 동안 고친 결함

elecpj 빌드가 복사한 `homepage.js`까지 최소화해 주석과 자리를 모두 지웠다(37바이트). 이미 처리한 자산으로 표시해 막고 `structure.test.mjs`에 확인을 넣었다.

## 확인

| 확인 | 결과 |
| --- | --- |
| `homepage-menu.test.mjs`와 메뉴·외부 접속·분리 시험 | 42/42 |
| 실제 Chromium `homepage.spec.js` | 8/8. 기본 템플릿, 번들과 디버그 페이지의 추가·변경, 한국어, 늦은 도착, 파일 없음(404 로그 하나), 문법 오류 |
| webpj 배포 ZIP 전체·축소 | 둘 다 `dist/homepage.js`가 들어 있다 |
| elecpj 새 Windows x64 ZIP의 실제 창(`tools/smoke-homepage.mjs`) | 기본 템플릿, 추가·변경, 파일 없음 모두 통과. 스크립트에서 Node API가 보이지 않는다 |
| elecpj 소스 배포판 | `elecpj/app/homepage.js`가 들어 있다 |

## 알아 둘 점

- elecpj의 `homepage.js`는 게임 본체와 같은 화면 권한으로 실행된다. 설정과 저장 자료에도 닿으므로 믿을 수 있는 코드만 넣는다. 외부 접속 제한(CSP)은 바꾸지 않았다.
- 화면 폭에 맞춘 줄바꿈은 없다. 한 줄에 버튼을 많이 넣으면 화면을 벗어난다.
- 소스 배포판에서 다시 빌드하는 것과 Linux·macOS 배포판은 실행하지 않았다. 빌드 설정은 같다.
