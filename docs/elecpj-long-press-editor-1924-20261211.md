# Electron 편집기 실제 길게 누르기 — E1924

실제 Electron 개발 창에서 Edit 목록으로 `TEST01`을 열고, 현재 편집 World의 사제·윈드 워크숍·다리를 실제 `Pick`으로 찾았다. 각 대상에서 물리 우클릭의 객체 SID, 메뉴 명령·플래그·표시 문구를 기준으로 같은 위치의 마우스 길게 누르기와 Chrome DevTools Protocol 터치 길게 누르기를 비교했다. 누르고 있는 동안과 뗀 뒤 모두 같았다.

같은 편집 화면의 생산 HUD 항목도 우클릭의 정보 메뉴와 두 길게 누르기 결과를 비교했다. 네 터치의 `pointerdown`은 모두 `isTrusted`였고, 게임은 정상 프레임과 1.8초 실제 벽시계로 진행했다. 이 검사는 터치 에뮬레이션이며 실물 터치 장치 검수는 아니다.

실제 화면 밖의 객체는 제품 카메라의 중심 이동을 사용해 화면에 가져왔다. 메뉴 내용이나 객체 상태를 조작해 결과를 만들지 않았고, 메뉴 명령은 실행하지 않았다. 임시 사용자 경로의 TEST01 사본은 검사 전후 파일 바이트가 같았다. 승리·포획·공격은 수행하지 않았다. 페이지 오류·콘솔 오류·외부 HTTP 요청은 없었다.

## 재현과 결과

Electron 운영 빌드 후 `node elecpj/tools/smoke-editor-menus.mjs elecpj/out/e1924-long-press-final --long-press`로 실행한다. 테스트 경로는 별도 UserData다. 최종 기록은 `elecpj/out/e1924-long-press-final/report.json`과 `webpj/extracted/elecpj-e1924-editor-live.log`(Git 제외)다.

사제 SID 15006·워크숍 SID 15003·다리 SID 15062는 각각 7개 행, 생산 항목은 1개 행이 일치했다. SID는 이번 실행에만 해당한다. 네 항목의 세 입력 비교와 신뢰된 터치·파일 보존, 관련 직접 큐 집중 2/2, Electron lint를 통과했다. EL-LPRC-2a의 직접 큐는 [E1923](elecpj-long-press-direct-queue-1923-20261211.md)에서 확인했다.
