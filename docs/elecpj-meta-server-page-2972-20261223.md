# E2972 서버 명령 페이지(41h)와 `$Zsend` 두 앱 왕복 (EL-9-68, 2026-12-23)

## 결론

EL-9-68을 **완료**했다. Host(내장 서버)와 Peer 두 elecpj 실제 앱에서, Peer가 서버 명령 페이지를 요청해 41h `[Guild]` 페이지가 Tell 창으로 열리고, 그 페이지의 단추(`Tell,ZSEND(GUILDJOIN,1,6)`)가 87h `$Zsend` 세 문자열을 보내 서버가 `[GuildJoin]` 응답 페이지를 돌려주는 왕복을 관측했다.

## 도구와 진입

`elecpj/tools/smoke-meta-server-page.mjs <새 결과 폴더>`. 메타 입장 환영 창에는 서버 페이지 진입 단추가 없다(관측: 확인·다시 표시하지 않기 두 단추, `extracted/meta-welcome-1`). 서버 페이지들 자신은 `$Button=…,RequestMenu,Guild`처럼 같은 명령으로 서로 잇는다(`cpppj/assets/server/*.server`). 그래서 첫 요청만 제품의 대화상자 명령 경로(`_runDialogCommand({name:'RequestMenu', argument:'Guild'})` → elecpj `editor.command` → `requestMetaMenu`)로 실행하고, 이후는 실제 화면 단추를 마우스로 눌렀다. 송신 확인을 위해 Peer의 `requestMetaMenu`·`sendHtmlZsend`에 호출 기록만 더했다.

## 결과 (`extracted/meta-server-page-2`)

- 41h `[Guild]` 페이지: 제목 "Guilds", 단추 Create guild·Recruiting guilds·Guild administration·Leave guild·Close(`Peer-guild-page.png`).
- Recruiting guilds 클릭 → 송신 기록 `requestMetaMenu("Guild")` 뒤 `sendHtmlZsend("GUILDJOIN","1","6")` → 응답 `[GuildJoin]` "Recruiting guilds / Guilds 1 through 6; total 0." + Close(`Peer-join-page.png`). Close로 닫힘.
- 두 앱 오류 0·외부 접속 0·종료 코드 0.

첫 회차(`meta-server-page-1`)는 단추 좌표에 대화상자 위치를 한 번 더 더해 빗나갔다(단추 좌표는 이미 화면 기준). 도구 교정 뒤 통과했다.

## 검사

elecpj lint(도구). 제품·공유 소스 변경 없음.
