// 메인 메뉴를 바꾸는 홈페이지용 스크립트다. 이 파일을 고쳐 메인 메뉴에 버튼을 추가하거나 기존 버튼의 클릭을 바꾼다.
// 게임 번들(netstorm-electron.bundle.js)에 들어가지 않는다. 원본은 elecpj/app/homepage.js 이고 빌드할 때 app/dist/homepage.js 로 복사된다.
// 배포판에서는 resources/app/app/dist/homepage.js 를 고친다. 이 파일을 지워도 404 로그만 남고 게임은 정상 동작한다.
// 주의: 이 스크립트는 게임 본체와 같은 권한으로 실행되어 설정과 저장 자료에도 닿는다. 믿을 수 있는 코드만 넣는다.
// 인터넷 주소의 자료는 직접 불러올 수 없다. window.open 으로 연 http·https·mailto 주소는 기본 브라우저나 메일 프로그램에서 열린다.
//
// 사용법: 아래 setup 안의 "여기에 코드를 넣는다" 자리에 코드를 쓴다. 게임이 메인 메뉴를 만들 때 setup 을 한 번 부른다.
//   menu.language
//       현재 언어 이름이다: 'english', 'korean', 'japanese', 'german', 'french', 'spanish'
//   menu.addButton({ id, label, row, onClick })
//       버튼을 추가한다. id 는 겹치지 않는 이름, label 은 문구 또는 { 언어: 문구 }(없는 언어는 영어), row 는 1(윗줄) 또는 2(아랫줄), onClick 은 누를 때 실행할 함수다.
//   menu.addButton({ id, label, row, items: [ ... ] })
//       누르면 옵션·도움말처럼 2차 메뉴가 열리는 버튼을 추가한다. 항목은 { label, onClick }, { separator: true }(구분선), { label, items: [ ... ] }(하위 메뉴)다.
//       항목에 checked(파란 점)와 enabled(누를 수 있는지)를 더할 수 있다. 값이나 함수를 쓰며 메뉴를 열 때마다 읽는다.
//   menu.overrideButton(이름, 함수)
//       기존 버튼의 클릭을 바꾼다. 함수가 받는 runDefault 를 부르면 원래 동작을 실행한다.
//       이름은 언어와 상관없이 영어로 쓴다: Campaign, Multiplayer, Demo, Help, Edit, Intro, Credits, Options, Quit
//   두 함수는 되돌리는 함수를 돌려준다.
//
// 지금은 자리만 마련한 상태라 메뉴를 추가하거나 바꾸지 않는다. (2026-12-30 WB04-E3071)
window.netstormHomepage = {
    // 메인 메뉴를 만들 때 한 번 실행된다.
    setup(menu) {
        // ----- 1. 메인 메뉴 버튼 추가: 여기에 코드를 넣는다 -----
        // 예) menu.addButton({ id: 'news', label: { english: 'News', korean: '소식' }, row: 2, onClick() { window.open('https://example.com/'); } });
        // 예) menu.addButton({ id: 'community', label: { english: 'Community', korean: '커뮤니티' }, items: [{ label: { english: 'Notice', korean: '공지' }, onClick() { console.info('notice'); } }, { separator: true }, { label: 'Links', items: [{ label: 'GitHub', onClick() { window.open('https://github.com/HJOW/NetstormReborn'); } }] }] });

        // ----- 2. 기존 버튼의 클릭 바꾸기: 여기에 코드를 넣는다 -----
        // 예) menu.overrideButton('Credits', (runDefault) => { console.info('Credits'); runDefault(); });
    },
};
