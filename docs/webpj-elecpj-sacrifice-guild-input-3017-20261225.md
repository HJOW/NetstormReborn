# E3017~E3019 — 대전 희생 보상과 서버 페이지 입력 (2026-12-25)

작업 PC HJOW-Athlon. elecpj의 실제 LAN 희생을 처음부터 끝까지 확인하면서 찾은 결함을 고쳤다. 공유 웹 소스도 바뀌었으나 webpj 단독 미션의 동작은 그대로다.

## 고친 것

| 단위 | 이전 | 이후 |
| --- | --- | --- |
| E3017 | 전투 시작 뒤 사제 포획 제한 시간 안에 사제를 바치면 아무 안내가 없었다 | "Too Early!" 안내를 띄우고 사제를 그대로 들고 있는다 |
| E3018 | 보상 창의 기술 목록이 비어 있고, 고르기·제단 업그레이드·시간 초과 자동 선택이 처리되지 않았다 | 원소별 기술 목록(이미 가진 기술은 흐리게)·업그레이드·스톰 파워 행이 나오고 선택이 서버로 간다 |
| E3018 | 메뉴 행의 그림 표시(`~[I…]`)가 빠졌다 | 스톰 파워 행의 아이콘이 나온다 |
| E3019 | 서버의 길드 만들기·관리 로그인(`$Input`)을 눌러도 빈 창만 떴다 | 한 줄 입력 창이 열리고 확정한 글자가 다음 안내로 넘어간다 |
| E3019 | 안내 본문의 `<$Tell,섹션>`이 실행되지 않았다 | 다음 섹션을 연다. 서로 부르는 섹션은 32단계에서 멈춘다 |

## 구현

- `webpj/www/core/raw-campaign-session-sacrifice.js`: 이미 옮겨 둔 `technology-list-menu.js`(목록)와 `ritual-choice-input.js`(6Bh 요청)를 현재 Session에 잇는다. 세션 메서드는 `appendSacrificeTechnology`와 `dispatchRitualChoice`다.
- `elecpj/src/platform/sacrifice-menu.js`: 보상 창의 `*TECHLIST*`·`*ThemeTechList*` 행을 만든다.
- `elecpj/src/editor/html-page-input.js`: `$Input` 모달의 대기·확정·반납. LAN 주소·이름 입력 창(`netstorm-multiplayer-fort-ui.js`)도 같은 조립 함수를 쓴다.
- 원문은 입력 창을 띄운 직후 명령 0x020000be로 본문 창을 닫는다(cpppj `HtmlWindowMetadata.cpp`). 웹은 본문 창을 만들지 않는 것으로 같은 결과를 낸다.
- 기본 웹은 `$Input` 훅이 없어 전처럼 지원하지 않는다고 알린다.

## 확인

- **실제 LAN 희생**(elecpj 방장, DN 2.461 참가자, `CROSS_ROLE=elec-host CROSS_SACRIFICE=1`, `extracted/e3018-sac1`): 제한 시간 전 안내 → 제한 시간 뒤 보상 창 20행 → Wind Generator 선택 → 의식 약 2분 20초 → "Technology Gained! Wind Generator" 창, 제단 소멸. DN 화면에는 "Your priest has been sacrificed by Host"가 나왔다. 양쪽 종료 0.
- **길드**(두 elecpj 창, elecpj 내장 서버, `extracted/e3019-guild3`): 이름·암호를 실제 키보드로 입력 → 확인 창 → "Guild created" → 관리 로그인 → 관리 페이지. 보낸 요청은 `GUILDNEW,Stormers,pw77`과 `GUILDLOGIN,Stormers,pw77`이다. 오류 0, 종료 0.
- 단위 시험: `carrier-input` 1건, `sacrifice-menu` 3건, `html-page-input` 3건, `dialog-server-body` 2건 추가. 메뉴·Tell·대화상자 관련 웹 시험 343건 통과.

## 확인하지 못한 것

- 스톰 파워 행의 아이콘은 위 실제 전투 뒤에 고쳐 그 화면에서 다시 보지 않았다.
- 제단 업그레이드·스톰 파워 선택과 15초 자동 선택은 단위 시험까지다. 실제 전투에서는 기술 선택만 눌렀다.
- 희생 뒤의 계급 상승(NewRank) 안내, 길드 가입 신청·승인·탈퇴·해산은 누르지 않았다.
