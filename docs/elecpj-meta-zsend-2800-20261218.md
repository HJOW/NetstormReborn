# elecpj 메타 서버 페이지 표시와 Zsend 송신 (E2800, 2026-12-18)

## 빠져 있던 것

- 서버 HTML의 `$Zsend=세 문자열`이 어디에서도 송신되지 않았다. 일반 Tell 창은 "미지원" 안내만 남겼고, Native HTML 창(`ClientLoginWindow`)은 송신 장치가 없어 이 지시문을 만나면 예외였다.
- 서버가 보내는 명령 페이지(41h, 발신자 0·상위 비트)는 원문에서 HTML 창(400×30)으로 열리지만 Electron은 콘솔에만 남겼다. `RequestMenu` 응답·길드·관리 페이지가 모두 화면에 나오지 않았고, 따라서 그 페이지에서 시작하는 `Zsend`에도 도달할 수 없었다. 이 항목은 인계 문서에 없었다.

## 구현

- `client-meta-requests.js` `htmlZsendPacket`: cpppj `WriteHtmlZsendPacket`과 같이 87h 274바이트의 0x22·0x72·0xc2에 각 80바이트(NUL 포함)를 쓴다.
- `netstorm-network-client.js` `sendHtmlZsend`: 현재 연결 11로 보낸다. 연결이 없으면 보내지 않는다.
- `client-login-window.js`는 HTML 메타의 `send` 장치를, `editor-runtime.js`는 Tell 창의 `zsend` 훅을 같은 메서드에 잇는다.
- `editor-runtime.js` `presentation.serverPage`: 서버 본문을 Tell 창으로 연다.
- 공유 웹 소스: `html-text.js`의 선택 `zsend` 훅, `tell-window.js`의 `rawBody`, `netstorm.js`의 `serverBody`·뉴스 확장 지점. 훅이 없는 웹은 이전과 같이 안내만 남긴다.

## 검사

- 웹 집중 45/45(`dialog-server-body`·`dialog`·`html-text-parser`·`dialog-command`), `bundle-fresh`·분리·Chat 관측 8/8, lint·build·`port-map` exit0.
- Electron 집중 133/133, lint·build·`boundaries`(갱신)·`port-map` 통과.
- 두 실행 창에서 서버 페이지 표시·`Zsend` 왕복은 아직 관측하지 않았다(EV-4).
