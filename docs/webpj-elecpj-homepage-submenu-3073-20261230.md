# webpj·elecpj E3073 — homepage.js 2차 메뉴 (2026-12-30)

작업 PC HJOW-Athlon. [계약](webpj-homepage-submenu-accessibility-contract-20261230.md) A의 WB-HOME-3이다. `homepage.js`의 나머지 사용법은 [E3071](webpj-elecpj-homepage-3071-20261230.md)에 있다.

## 쓰는 법

`addButton`에 `onClick` 대신 `items`를 준다. 누르면 옵션·도움말과 같은 메뉴가 열린다.

```js
menu.addButton({ id: 'community', label: { english: 'Community', korean: '커뮤니티' }, items: [
    { label: { english: 'Notice', korean: '공지' }, onClick() { window.open('notice.html'); } },
    { separator: true },
    { label: 'Links', items: [{ label: 'GitHub', onClick() { window.open('https://github.com/HJOW/NetstormReborn'); } }] },
] });
```

| 항목 | 뜻 |
| --- | --- |
| `label`, `onClick` | 문구와 누를 때 실행할 함수. 메뉴가 닫힌 뒤 실행한다 |
| `items` | 하위 메뉴. `onClick`과 함께 쓸 수 없고 5단계까지다 |
| `separator: true` | 구분선. 메뉴 맨 앞이나 다른 구분선 바로 뒤에는 나오지 않는다 |
| `checked`, `enabled` | 파란 점과 누를 수 있는지. 값이나 함수이며 메뉴를 열 때마다 읽는다 |

한 메뉴에는 항목을 40개까지 넣는다. 정의가 틀리면 버튼을 추가하지 않고 몇 번째 항목인지 콘솔에 남긴다.

## 바뀐 것

- `homepage-menu.js`: 항목 검사, 펼침 메뉴 형식으로 바꾸기, 고른 항목 실행. 문구의 `~`는 게임 글자 서식으로 읽히지 않고 그대로 나온다.
- `netstorm.js`: 펼침 메뉴를 여는 뒷부분을 `_showPopup`으로 나눠 옵션·도움말과 함께 쓴다.
- `main-menu.js`: 추가한 버튼에도 펼침 메뉴의 기준점을 준다.
- 기본 템플릿 두 개: 사용법과 주석 예시를 하나씩 더했다. 여전히 아무 메뉴도 추가하지 않는다.

## 확인

| 확인 | 결과 |
| --- | --- |
| `homepage-menu.test.mjs` | 10/10(새 시험 2건: 항목 만들기·실행, 잘못된 정의) |
| `popup`·`main-menu`·`main-menu-knowledge` 시험 | 통과 |
| 실제 Chromium `homepage.spec.js` | 8/8(새 시험 1건: 2차·3차 메뉴, 체크, 비활성, 바깥 클릭과 ESC, 항목 오류, 화면 안에 있는지) |
| Electron 실제 창 `smoke-homepage.mjs` | 통과. E3071의 검사용 배포 폴더에 새 번들을 덮어 확인했다. ZIP은 새로 만들지 않았다 |

전체 회귀는 다시 돌리지 않았다.
