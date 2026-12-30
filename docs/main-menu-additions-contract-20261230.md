# 메인 메뉴 추가 요구 — 팁 삭제, 도움말의 "지식", homepage.js (공통 계약)

2026-12-30 사용자 요청으로 등록했다. C는 [E3071](webpj-elecpj-homepage-3071-20261230.md)에서, A와 B는 cpppj [1593](cpp-canon-1593-20261230.md), webpj·elecpj [E3072](webpj-elecpj-main-menu-knowledge-3072-20261230.md), dotnetpj [2.510](dotnet-canon-2510-20261230.md)에서 구현했다. 판본별 항목은 [cpppj·공통](../LEFT_JOBS.md#main-menu-additions), [dotnetpj](../LEFT_JOBS.dotnetpj.md#main-menu-additions), [webpj·elecpj](../LEFT_JOBS.webpj.md#main-menu-additions)에 있다.

| 작업 | cpppj | dotnetpj | webpj | elecpj |
| --- | --- | --- | --- | --- |
| A. 업데이트·기술 지원 팁 삭제 | 대상 | 대상 | 대상 | 대상 |
| B. 도움말 메뉴의 "지식" | 대상 | 대상 | 대상 | 대상 |
| C. `homepage.js` | — | — | 대상 | 대상 |

진행 순서는 사용자 지시로 C를 먼저 하고 A → B로 이어 간다. A와 B는 cpppj → dotnetpj → webpj·elecpj 순서로 한다. 아래에서 "사용자"라고 적지 않은 세부는 코드를 읽고 에이전트가 정한 것이다.

## A. 업데이트·기술 지원 팁 삭제

**요구(사용자).** 처음 실행하거나 접속할 때 뜨는 팁 가운데 "업데이트와 기술 지원: https://github.com/HJOW/NetstormReborn" 팁을 지운다.

**지금 상태.** 팁은 `tell.<언어>`의 `[TipList]`에 있는 `tip0`~`tip39` 40개다. 대상은 여섯 언어 모두 `tip0`이다. 원문은 NetstormHQ 방문을 권하는 글이고, 파일을 읽을 때 아래 코드가 지금 문구로 바꾼다.

- cpppj: `cpppj/src/client/RetiredSiteText.cpp`
- dotnetpj: `dotnetpj/src/Netstorm.Assets/RetiredSiteText.cs`. `StartupTips.cs`에도 같은 문구가 있는데 지금은 시험만 쓴다
- webpj·elecpj: `webpj/www/assets/retired-site-text.js`

**규칙.**

1. `tip0`을 지우고 `tip1`~`tip39`를 `tip0`~`tip38`로 당긴다. 줄만 지우면 번호 0에 팁이 없어, 첫 실행에서 "더 이상 팁이 없습니다!"가 나온다.
2. 마지막 팁의 번호 초기화 명령(`<$Config,tipNumber=0>`)은 그대로 둔다. 이 팁은 옛 번호 39에도 한 번 더 둔다. 이전 판본이 저장한 39번으로 시작해도 처음으로 돌아가게 하기 위해서다(1593에서 추가).
3. 원본·번역 파일은 고치지 않고 읽는 단계에서 처리한다. 이미 고친 내용에 다시 적용해도 결과가 같아야 한다.
4. 도움말 목차와 기술 지원 화면의 GitHub 주소는 남긴다(AGENTS.md의 기술 지원 안내 요구).
5. webpj의 원본 비교 모드는 지금처럼 원문을 그대로 쓴다.

**완료 기준.** 여섯 언어에서 서로 다른 팁이 39개이고(번호는 0~39, 38과 39가 같다) 지원 주소가 든 팁이 없다. 새 설정으로 시작하면 F2 다리 연결 팁이 먼저 나온다. 이전·다음 팁과 마지막 팁 뒤의 처음으로 돌아가기가 동작한다. 세 구현의 결과가 같다.

## B. 도움말 메뉴의 "지식"

**요구(사용자).**

1. 메인 메뉴 → 도움말의 하위 메뉴에서 "일반 도움말"과 "버전" 사이에 "지식"(Knowledge)을 넣는다.
2. 누르면 메인 메뉴 화면 위에 지식 창이 뜬다. 게임 중 F6으로 여는 창과 같다.
3. 창 바깥을 누르면 닫힌다.
4. 미션 안과 달리, 메인 메뉴에서 연 지식 창은 **모든 유닛을 활성으로** 표시한다.

**규칙.**

- 위치는 네 판본 모두 "일반 도움말" 바로 아래다. cpppj·dotnetpj·elecpj에 있는 "기술 도움말"은 그 뒤에 온다.
- 번역 키는 이미 있는 `Knowledge`를 쓴다. 다섯 번역표에 모두 있다(한국어 "지식").
- 카드 배치·정렬·그림은 F6 창의 코드를 그대로 쓴다. 미션 없이 여는 조회만 새로 만든다: 보유는 항상 참, 금지 유닛 없음, 생산 중 없음. 목록에서 빼는 유닛은 F6과 같다.
- 미션 안의 F6과 게임 메뉴의 지식 보기는 바꾸지 않는다.
- ESC로도 닫힌다. 바깥을 누른 그 클릭이 뒤에 있는 메인 메뉴 버튼을 누르면 안 된다.
- 카드를 누르면 F6 창처럼 그 유닛의 도움말이 열린다. 첫 화면에서 "뒤로"를 누르면 메인 메뉴의 지식 창으로 돌아간다.
- webpj의 원본 비교 모드(`originalComparison`)에는 이 행을 넣지 않는다.

**판본별로 확인한 것.**

| 판본 | 고칠 곳과 주의할 점 |
| --- | --- |
| cpppj | 메뉴 행은 `UberGump::OpenMainMenuPopup`, 창은 `RawMenuControls::OpenKnowledge`다. 지금은 Session이 있어야 열리고, 명령 처리도 `world_`가 있을 때만 연다. 바깥 누름은 `RequestClosePopups`로 이어지지만, 그보다 먼저 메인 메뉴 버튼이 누름을 받을 수 있어 막아야 한다. 1593에서 카드를 모달 하나로 묶어 해결했다 |
| dotnetpj | 메뉴 행은 `HostPopupMenu.OpenHelp`, 창은 `HostHtmlMenus.OpenKnowledge`다. `ClientHostGame.DispatchNativeKnowledgeCommand`는 세션이 없으면 아무것도 하지 않는다. 바깥 누름(`OutsidePress`)의 주의점은 cpppj와 같다 |
| webpj·elecpj | 메뉴 행은 `option-menus.js`의 `buildHelpItems`다. 메인 메뉴는 Gump 루트를 그리지 않고 입력도 넘기지 않는다. 지식 카드를 메인 메뉴의 대화상자로 감싼다(`elecpj/src/editor/netstorm-editor-name-ui.js`가 같은 방식의 예다). 메뉴 글자 장치는 첫 미션 때 만들어지므로 미션 전에도 만들 수 있게 한다. 공유 코드는 `webpj/www`에 둔다 |

메뉴 행이 하나 늘어나므로 도움말 메뉴를 좌표나 줄 번호로 누르는 시험과 도구를 함께 고친다.

**완료 기준.** 여섯 언어에서 행이 정해진 자리에 나온다. 한 번도 미션에 들어가지 않은 상태와 미션에서 돌아온 상태에서 모두 열리고, 모든 유닛이 밝게 나온다. 바깥 클릭과 ESC로 닫히고 뒤의 버튼은 눌리지 않는다. 카드에서 도움말로 갔다가 돌아온다. 미션 안의 F6은 전과 같이 보유하지 않은 유닛을 어둡게 보인다. 4:3과 와이드에서 창이 화면 안에 들어온다.

## C. `homepage.js` (webpj·elecpj)

**요구(사용자).**

1. webpj를 게임 홈페이지로도 쓰기 위해 별도 스크립트 `homepage.js`를 둔다. 이 안에서 메인 메뉴 버튼을 추가하거나 기존 버튼의 클릭을 바꿀 수 있다.
2. webpack 번들에는 넣지 않고, 번들 파일과 같은 경로에 둔다.
3. 파일이 없으면 404 오류 로그만 남고 나머지 기능은 정상 동작한다.
4. **기본 `homepage.js`를 함께 넣는다.** 메뉴를 추가하고 바꾸는 스크립트 템플릿을 담되, 아직은 아무 메뉴도 추가하거나 바꾸지 않는다. 코드를 넣을 자리만 마련한다.

**파일 위치.**

| 판본 | 실행 위치 | 원본을 두는 곳 |
| --- | --- | --- |
| webpj | `webpj/www/dist/homepage.js` | 같은 파일(Git 추적) |
| elecpj | `elecpj/app/dist/homepage.js` | `elecpj/app/homepage.js`를 빌드할 때 복사한다. `app/dist`는 Git과 소스 배포판에서 빠지기 때문이다 |

두 판본의 파일은 따로 둔다. webpj의 홈페이지용 버튼이 elecpj에 그대로 들어가지 않게 하기 위해서다.

**게임이 제공할 기능.** 이름은 E3071에서 `menu.addButton`·`menu.overrideButton`·`menu.language`로 확정했다.

- 버튼 추가: 고유 이름, 언어별 문구, 윗줄/아랫줄, 누를 때 실행할 함수
- 기존 버튼의 클릭 바꾸기: 대상 버튼 이름과 함수. 함수는 원래 동작을 부를 수 있다
- 현재 언어 조회

대상 버튼은 번역된 글자가 아니라 바뀌지 않는 이름(`Campaign`, `Demo`, `Help` 등)으로 고른다.

**템플릿의 모양.** 아래처럼 빈 자리 두 곳과 주석으로 된 예시만 둔다. 예시는 실행되지 않는다.

```js
// 메인 메뉴를 바꾸는 홈페이지용 스크립트다. 게임 번들에 들어가지 않으며, 지워도 게임은 정상 동작한다.
window.netstormHomepage = {
    // 게임이 메인 메뉴를 만들 때 한 번 부른다. menu로 버튼을 추가하거나 기존 버튼의 클릭을 바꾼다.
    setup(menu) {
        // ----- 1. 메인 메뉴 버튼 추가: 여기에 코드를 넣는다 -----
        // 예: menu.addButton({ id: 'news', label: { english: 'News', korean: '소식' }, row: 2, onClick() { window.open('news.html'); } });

        // ----- 2. 기존 버튼의 클릭 바꾸기: 여기에 코드를 넣는다 -----
        // 예: menu.overrideButton('Credits', (runDefault) => { runDefault(); });
    },
};
```

**규칙.**

- 진입 HTML이 번들과 따로 불러온다. 응답이 늦거나 없어도 게임 시작을 막지 않으며, 늦게 도착하면 그때 메뉴에 반영한다.
- 스크립트 안의 오류는 콘솔에 남기고 게임은 계속한다. 바꾼 클릭이 실패해도 메뉴가 멈추지 않는다.
- `homepage.js`가 아무것도 하지 않으면 메뉴의 배치와 화면이 지금과 같다.
- webpack의 `output.clean`이 빌드마다 번들 폴더를 비우므로 `homepage.js`를 예외로 둔다.
- webpj는 `debug.html`에서도 같은 파일을 불러온다. elecpj 전용 코드를 webpj에 넣지 않는다.
- elecpj의 `homepage.js`는 게임 본체와 같은 화면 권한으로 실행된다. 믿을 수 있는 파일만 넣도록 파일 머리에 적는다. Node.js API는 노출하지 않으며, 지금의 외부 접속 제한(CSP)을 풀지 않는다. 외부 링크는 기존 정책대로 OS 기본 브라우저로 연다.

**시험의 주의점.** webpj 브라우저 시험 170개 중 80개가 콘솔 오류를 검사하고, elecpj의 실행 시험(`smoke-electron`·`smoke-package`)에도 같은 검사가 있다. 기본 파일을 넣으면 404가 생기지 않는다. 파일이 없는 경우는 따로 시험한다.

**완료 기준.** 기본 템플릿 상태의 메인 메뉴 화면이 변경 전과 같다. 시험용 스크립트로 버튼을 추가하고, 기존 버튼의 클릭을 바꾸고, 원래 동작을 부를 수 있다. 파일이 없을 때와 파일에 오류가 있을 때 게임이 정상 동작한다. 빌드한 뒤에도 파일이 남고, webpj 배포 ZIP(전체·축소)과 elecpj 배포판에 들어 있다. elecpj 소스 배포판에서 다시 빌드해도 들어간다.

## 마무리

- 게임 도움말(`helps`)에 메인 메뉴의 도움말 항목을 설명하는 곳이 있으면 "지식"을 더한다.
- 세 작업이 끝나면 네 판본의 배포 ZIP을 새로 만든다.
- AGENTS.md에는 이 요구가 아직 없다. 넣을지는 사용자가 정한다.
