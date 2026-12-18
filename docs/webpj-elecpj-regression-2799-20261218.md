# E2799 엔딩·취소 복귀 뒤 전체 검사와 배포본 확인

2026-12-18, 작업 PC HJOW-Athlon. [E2796](elecpj-multiplayer-cancel-2796-20261218.md)·[E2797](webpj-final-campaign-ending-2797-20261218.md)·[E2798](elecpj-final-ending-2798-20261218.md)의 마감 검사다.

| 검사 | 결과 | 기록(Git 제외) |
| --- | --- | --- |
| Electron 전체, Node v26.13.0 | 3,937/3,937, 실패·취소·skip·todo0, 1,446,047ms | `extracted/e2799/reg/electron.log` |
| 웹 전체, Node v26.13.0 | 7,419/7,419, 실패·취소·skip·todo0, 165,366ms | `extracted/e2799/reg/web26-2.log` |
| 웹 첫 실행(실패, 정기에 합산하지 않음) | 7,418/7,419 — `앱 커서 고르기` 1건 | `extracted/e2799/reg/web26.log` |
| 웹·Electron lint, 웹 번들 한도/일치, `port-map`(웹 오류0·판정 필요0, Electron 원천 일치), 경계 목록 | 통과(56파일·직접 throw 28곳/15파일 불변) | — |

웹 첫 실행의 실패는 일부 필드만 가진 가짜 객체로 `_wantedCursor`를 부르는 기존 시험에서 새 `_finalEnding` 참조가 던진 것이며 `this._finalEnding?.active`로 고쳤다. Electron 전체는 이 한 토큰 수정 **전** 번들/소스로 실행했고, 수정 뒤에는 Electron 집중 41/41(`netstorm-multiplayer-fort`·`-connect`·`netstorm-editor-state`)과 엔딩·승패 e2e 10/10을 다시 실행했다.

배포본: `elecpj\package-windows-x64.bat`로 `extracted/e2799/netstorm-win-x64.zip`(315,136,065바이트, SHA-256 `9b40b69e95b4f19ed7454038507edf9353962c00a61d6fd5ea62f8bf86303856`)을 만들었다. 압축 해제본에서 취소 복귀·엔딩 검사 영어/한국어가 모두 통과했다. 이 ZIP도 위 `_wantedCursor` 수정 전 소스다(동작 차이 없음).

회귀 차수: Electron 0/3, 웹 Node26 0/4, 웹 Node22는 E2796~E2798 세 단위를 더해 3/8이다.
