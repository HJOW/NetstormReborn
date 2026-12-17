# E2769 메타 자연 진입 (EL-9-57)

원본은 전투 중 와류 하강(`RequestFortDescend`)이나 메타의 영역 하강이 `next19`를 예약해 메타에 들어간다. 지금까지 Electron 제품은 상태 분배기(`activateState`)를 시험에서만 만들었다.

## 연결

- `NetstormNetworkClient.pollState`가 첫 `next19~38` 프레임에 실제 UI 장치로 상태 분배기를 만든다.
- 자연 UI 장치: 진행/Tell(창 고유 번호)/전투 인계(`dispatchProductNativeBattleStart`)/서버 Chat/NSInfo 갱신/HUD 재생성/`ResetCamera`(004340d0)/`RefreshNativeMetaDisplay(true)`(전체 장면)/로딩창 닫기/현재 창 번호.
- 서버 존재 조회는 런타임이 보호 host의 비동기 `localRoot.exists`를 직접 선택한다.
- 메타 World에 같은 Session의 Gump Form 호스트와 참가자 섬 bitmap의 GREEN 조회를 더했다.
- 공유 웹 `client-chat-runtime.js`: 서버 이름 BYTE를 현재 표시 codec으로 복호화한다(E2768 수정의 인자 형식 교정, `webpj` 시험에 BYTE 이름 사례 추가).

## 실제 창 관찰(`tools/smoke-meta-entry.mjs`, HJOW-Athlon, 격리 사용자 자료)

`Multiplayer` → 이름 확정 → 멀티 Fort 상태에서 원문 하강 결과와 같은 `next19`(서버 선택 −1)만 기록했다. 이후 제품이 19 → 34 → 35(로컬 서버 검색) → 37(내장 서버 시작) → 38 → 26 → 27 → 28 → 29 → 33으로 진행했고, "Main Server / Players in Zone 1 / 1.1 MetaUser", 챌린지 링과 원문 `Serenisphere` 환영 창이 표시됐다. 90초 관찰 동안 렌더러·콘솔 오류와 외부 요청은 0이다(`extracted/e2769-meta-window5`).

## 검증

- `netstorm-meta-state.test.mjs` 3/3: 19 설치·5프레임·반납, Fort 파일 실패, `next19`에서 제품 프레임의 자연 분배기 생성(19→34→35) 오류 0.
- 웹 전체 7,413/7,413, Electron 관련 426/426, 양쪽 lint·빌드, `port-map` 원천 일치, 호스트 경계 해시 갱신.
- 챌린지 링 우클릭·섬 항해·길게 누르기와 접속 인계 관찰은 EV-4 항목에서 이어서 한다.
