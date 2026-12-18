# E2797 최종 캠페인 엔딩 공유 흐름 (WB-END-01·02)

2026-12-18, 작업 PC HJOW-Athlon. 원문 수정·재디컴파일 없음. [11.01 공통 계약](final-campaign-ending-1101-contract.md)과 cpppj CP1476~1478(`FinalCampaignEnding`)을 webpj 공유 소스에 옮겼다. Electron도 같은 코드를 쓴다.

## 구현

- `webpj/www/core/final-campaign-ending.js`(DOM 없음): 무장(공식 `finalconfrontation`·일반 캠페인·비데모/시험 전투/편집/LAN의 `BadTeamDead` 안내만, 다른 구역 안내는 해제) → 확인(`MissionAbort` 인자1, 한 번, 그림 실패는 무장 보존) → 새 누름(왼쪽·오른쪽 클릭/Esc/Enter/Space, Alt/Ctrl 조합 제외) → 반납.
- `netstorm.js`: 승패 안내 생성 뒤 무장, 전투 떠나기보다 먼저 확인 소비, 팝업/안내/`☰` 메뉴 단추 정리, 게임 시계 정지, 승리 관문을 잠깐 열어 `fanfare.mus` 요청, 엔딩 동안 입력/Guide/Kernel/게임 프레임 정지·모든 게임 입력 소비(Alt+Enter/F12 화면 전환만 유지), 메뉴 팔레트(gifcloud)로 `d/victory.gif` 첫 그림을 논리 화면 전체에 최근접으로 늘려 그림(크기 변경 때 다시 맞춤), 종료 뒤 기존 `LeaveBattle` 경로로 메뉴 복귀·창 제목 복원. 재시작·미션 교체·앱 종료는 World 반납 지점에서 그림·무장·정지를 반납한다.
- 자산: `d/victory.gif`(원본 149,821바이트)를 메뉴 묶음에 추가했다(511파일).
- `webpj/tools/port-map.mjs`: 기준선 밖 추가 모듈 목록에 등록하고, `UberGump.cpp`·`ClientMain.cpp` 행의 CP1476~1478 판정을 base `cefcc37c6`로 올렸다.

## 계약 해석과 차이

- cpppj와 같이 `BadTeamDead` 안내를 연 뒤의 `MissionAbort,1`(성공 안내의 확인, 이후 ABORT 창의 Main Menu 포함)이 엔딩을 부른다. 승리하지 않은 상태의 Main Menu·재시작·실패·일반 미션·스커미시/LAN은 부르지 않는다.
- cpppj는 종료 뒤 다음 State3까지 그림을 유지한다. 웹은 종료 입력에서 동기로 World를 반납해 중간 프레임이 없다.
- 종료하면 팡파르 기한 잠금을 풀어 메뉴 곡(`ser22.mus`)이 바로 돌아온다.

## 검증

- 단위(`tests/final-campaign-ending.test.mjs` 5/5): 제외 문맥·확인 조건·그림 실패·눌린 입력 반복 소비·새 누름·4:3/16:10/16:9 모서리·reset·공개 자산 GIF 640×480.
- 실제 Chromium(`e2e/final-campaign-ending.spec.js` 7/7): 4:3/16:10/16:9 × 영어/한국어에서 실제 Final Confrontation 시작 → 판정 입력(적 활성 플래그)만 바꿔 성공 안내 → 확인 → 전체 화면 픽셀 불일치0·1.2초 뒤에도 유지·다른 키/휠 소비·크기 변경 뒤 불일치0 → Escape/Enter/Space/왼쪽/오른쪽 클릭 종료 → 메뉴·Demo 목록 입력 → 완료값 새로고침 보존. 소리 켠 조합은 팡파르 재생과 메뉴 곡 복귀 확인. 일반 성공·성공 전 이탈·실패·재시작에서 엔딩 없음.
- 웹·Electron 전체 검사와 배포본 확인은 [E2799 기록](webpj-elecpj-regression-2799-20261218.md)을 따른다.
- **하지 않은 것:** 최종 미션의 자연 승리(UV-6, 사용자 확인). 조건 입력을 바꾼 검사는 자연 완주를 대신하지 않는다.
