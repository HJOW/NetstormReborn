# 최초 메뉴·장면 음악의 Client 수명 연결 — WB04-E1591

Native State3가 읽는 최초 메뉴 DWORD와 음악 결과/기한을 실제 앱의 같은 Client 상태에 연결했다. 최초 메뉴 UI Boolean은 `ClientLocalStateGlobals.firstMenuPending()`의 같은 상자를 읽고 쓴다. Native DWORD의 비영 값을 UI에서는 참으로 읽고, 새 Client Runtime 때는 이전 별칭을 새 상자로 교체한다. 현재 UI 흐름을 복사한 별도의 Native 결과를 만들지 않는다.

`SceneMusicState`를 Runtime이 한 번 소유하고 `SceneMusicDriver`는 그 같은 객체를 빌린다. 독립 구동기는 기존처럼 자신의 기본 상태를 만들 수 있다. 구동기가 종료되거나 없더라도 실제 Client의 결과/기한 상태는 유지된다. 정리 부모의565e68 곡 기한0 비트도 같은 상태에 작성한다. 음악 선택·난수·재생을 비트 쓰기와 섞지 않는다. 승패 결과 생성/희생 음향 연결 또는 Native State3 전체 복귀 완료는 이 단위의 범위가 아니다.

대조는 cpppj ClientAudio.cpp의bd2941f45080bdd3254baaa727a14ac4137d64cf와 ClientAudio.h의 Scene/ResultState 동일 필드 계약, 같은 ClientLocalStateGlobals 첫 메뉴 상자, 기존 SoundSceneMusic 원본 관측이다. 신규3건은 UI↔실제 DWORD·Runtime 세대 교체, 구동기 없는 실제 기한 비트와 결과 보존, 같은 감독의 결과 곡 선택·기한/전투 상태 공유를 확인했다. 실제 앱 편집 설치/정리에도 기존 곡 기한을 미리 넣고0으로 지워지는지 확인했다. 첫 검사는 정리 값을 NaN으로 잘못 기대해 실패했고 원문 `wide(565e68,0)`에 맞춰 교정했다. 첫 실제 창 관측도 정리 뒤40프레임의 기한까지0으로 기대해 실패했다. 그 사이 실제 음악 부모가 새 기한을 작성하므로, 즉시 정리의 정확한0 검사는 Node에서 유지하고 실제 창은 현재 결과/유효한 기한·UI/Native 별칭을 관측하도록 교정했다. 게임 값을 바꾸어 맞추지 않았다.

관련 Node26 30/30(40.126초, `elecpj/out/e1591-client-state-final.log`)과 양쪽lint를 통과했다. 기존 장면 음악 원본 관측·State 정리294+16관측도 포함한다. 최종 Node22 관련30/30(71.215초, `elecpj/out/e1591-node22-focused.log`), Electron전체310/310(227.534초, `e1591-electron-tests.log`), 양쪽lint/운영 renderer+host 빌드를 통과했다. 대응표1160행 오류0·고정 이식 대상 todo/partial0이며 경계/Elec 대응표도 유지한다. Chromium 기본 ESC/메뉴와 Tutorial1 L2는2/2(28.5초, `extracted/webpj-e1591-l2-menu.log`)다. 웹 번들5,910,539바이트·Electron6,082,081바이트다.

실제 Electron 메뉴/Save as/재열기(`HJOW-Athlon`, 실행 확인 예외)의 `elecpj/out/e1591-live-verified/report.json` 세 단계는 프레임402/953/1164·editor1·loaded/worldBound true다. UI 최초 메뉴false와 Native0, 실제 Client 음악 결과0·유효한 현재 기한과 구동기를 관측했다. 첫 두 단계는 같은 기한3585882.797을, 재열기 뒤는 새 실제 기한3585904.301을 보유했다. 저장 직후 같은 World·재열기 뒤 새 World, 페이지/console오류0·renderer요청367·외부HTTP0·process/require 비노출이다. 이 결과는 소리의 원본 동일성 대조 완료로 세지 않는다. 편집 종료/State3 UI·원문 음악 결과 연결의 나머지 선택 분기는 후속이다.
