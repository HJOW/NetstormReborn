# WB04-E1911 — 모바일 길게 누르기 기본 동작(WB-LPRC-2c)

Chromium의 모바일 `hasTouch` 환경에서 Tutorial1의 스톰 파워 도움말을 실제 오른쪽 클릭과 신뢰된 CDP 터치 길게 누르기로 비교했다. 1.7초 누른 뒤 같은 도움말 주제와 문구가 열리고 터치 뗌 이후에도 유지됐다. `pointercancel`과 선택·스크롤·화면 배율 변화는 없었고, `touch-action`과 `user-select`는 `none`이었다. 문맥 메뉴 사건이 발생하면 기존 리스너가 기본 동작을 막는지도 검사한다.

첫 시도에서는 시작 화면을 누른 뒤 메뉴로 넘어가지 않아 180초 제한이 만료됐다. 관측 결과 터치 `pointerdown/up`은 `isPrimary=true`이나 Chromium의 뒤이은 `click`은 `isPrimary=false`였다. 기존 `_onClick`의 일괄 거부가 주 터치도 막았다. 주 포인터의 누름 ID와 클릭 ID를 비교해 해당 주 터치는 허용하고 다른 포인터는 무시하도록 고쳤다. 포인터 없는 클릭도 허용한다. 실제 모바일 시작과 ID 일치 및 단위 검사에서 보조 포인터 거부를 확인했다. 초기 무한 대기는 400프레임 상한과 시작 상태 검사로 바꾸었다.

Canvas에 `user-select`, `-webkit-user-select`, `-webkit-touch-callout`의 `none`을 명시했다. Chromium에는 iOS 콜아웃·확대경이 없어 이를 실제 iOS에서 관측했다고 보지 않는다. Android/iOS 실기기와 펜 확인은 M5에 남는다. 조각 회전 D11도 보류한다.

- 최종 Playwright Chromium 터치 1/1, 웹 입력·대상·폴링·번들 집중 57/57, Electron 설정·대응표·경계 9/9 통과.
- 웹과 Electron 빌드, 양쪽 lint, 웹 대응표 1,160행 오류0, Electron 대응표 227행 및 경계57파일 검사를 통과했다. 웹 번들 6,092,879바이트, Electron 작업 트리 번들 7,551,027바이트다.
- 초기 실패는 위 시작 클릭 문제와 수정 전 초안의 시간 초과이며 최종 통과에 합산하지 않았다. 실제 공격·포획·희생·승리 재현은 하지 않았다.

WB-LPRC-2c 및 부모 2를 닫는다. 다음은 WB-LPRC-3a 기존 회귀·고정 시각 L2/L3이며, 3b 대상별 비교와 Electron 후속은 남았다. 정기 전체는 Electron E1913·웹 Node26 E1914·웹 Node22 E1915 순서다.
