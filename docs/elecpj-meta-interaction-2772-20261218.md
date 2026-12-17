# E2772 메타 장면 입력·메뉴·길게 누르기·전투 좌석 참가 (EL-LPRC-2-01·EL-9-20·24·28)

E2769의 자연 진입 뒤 같은 실제 창에서 입력을 관찰하며 드러난 결선 누락을 고쳤다(`tools/smoke-meta-entry.mjs`, HJOW-Athlon, 격리 사용자 자료, 내장 서버).

## 관찰 결과

| 조작 | 결과 |
| --- | --- |
| 빈 바다 왼쪽 클릭 | 섬이 그 위치로 항해(6ch) |
| 빈 바다 우클릭 / 길게 누르기 | 둘 다 "Battle Island / Sail to here" 메뉴, 명령 실행 시 항해 |
| 챌린지 링 우클릭 / 길게 누르기 | 둘 다 "Challenge Ring / About" 메뉴, About은 원문 Challenge Rings 도움말 |
| 참가자 섬 우클릭 / 길게 누르기 | 둘 다 "Player MetaUser / View your Player Info" 메뉴 |
| Esc | 게임 메뉴막대(Game/View/Options/About) |
| 서버 진단 미통과 상태의 링 좌석 클릭 | 원문 "You Have Not Passed the Diagnostics" 안내 |
| 진단 통과 상태의 링 좌석 클릭 | 전투 좌석 참가·방장, "Players in Battle (Zone 1)"와 NSInfo 게임 옵션 패널, 섬이 좌석으로 이동 |

렌더러·콘솔 오류와 외부 요청은 0이며 창 종료 코드는 0이다(`extracted/e2771-meta-long`·`e2772-meta-menu`).

## 고친 결선

- 메타 입력: `campaign-user-input.js`는 커서 런타임이 없는 메타에서 게임 커서를 읽지 않는다. Esc는 메타에서 World 선택 초기화를 하지 않고 메뉴막대만 연다.
- 선택·운반 입력: 메타 World는 적재 없이 같은 Session 선택·운반 입력을 만든다(cpppj `ClientMetaPointerInput`). 웹의 두 설치 관문에 metamap 예외를 두었다.
- 메타 명령 6b·6c·e3·fe·e8(항해·영역)과 9b(Player 정보, cpppj에도 소비자가 없어 Guide/Gump 뒤 버림)를 `input.command`에서 `client-meta-command.js`로 분배한다.
- 길게 누르기: 메타 World는 계약 2.4의 `meta` 표면이며 빈 바다는 참가 확인·전투 미참가일 때 대상이다(`input.metaSailMenu`). 이전에는 왼쪽 누름이 먼저 실행돼 섬이 이동했다.
- Chat 식별: 메타 참가자 40기록을 `client.metaParticipantRecords`로 빌린다(참가 직후 오류 수정).
- 설정 `passedDiags`를 NSInfo에 읽는다(cpppj `InterpretFortFileOptions`). 로그인 정보 비트 0x800이 항상 미통과였고 방장이 될 수 없었다.
- 33 상태의 방장 접속이 방장 없는 전투에서 참가자 −1을 읽는 동작은 cpppj와 같다(변경 없음).

## 검증

웹 전체 7,413/7,413, Electron 관련 426/426, 양쪽 lint·빌드, 웹·Electron `port-map` 통과, 호스트 경계 해시 갱신. 웹의 metamap은 항상 거짓이라 웹 동작은 바뀌지 않는다.
