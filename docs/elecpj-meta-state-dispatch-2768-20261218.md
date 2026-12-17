# E2768 State19 실제 분배기·메타 World 설치 (EL-9-55·17)

State19 본문(E2647·E2674)과 Core 대여 장치(E2733)는 시험에서만 import됐다. 이번에 자연 Client의 상태 분배기에서 19를 실행해 실제 메타 World를 설치하도록 연결했다. cpppj `client/UberMeta.inc`의 `InstallMetaNativeState`·`PrepareMetaWorldRuntime`에 대응한다.

## 연결 경로

`NetstormNetworkClient.activateState`가 만든 부모가 19를 받으면 `multiplayer.installMetaState` 확장 → `NetstormEditorState.installMetaState`(보류 입력/LAN 창·이전 Fort 편집 설치 반납) → `installNetstormMetaState`를 부른다.

| 원문 장치 | Electron 장치 |
| --- | --- |
| fortPalette·applyPalette | `pathSpec('fortPal')` → `_changeClientFortPalette` |
| cleanup·checkCd·initializeRenderer | 편집 State 정리 / CD 검사 없음(0) / 현재 카메라의 Native 렌더러 초기화 |
| selectCore·currentFortPath·loadFort·loadCore | `coreData.select` / 편집 Fort 작업본 장치 / Template 저장소 / 공유 CoreData 병합 뒤 메타 World 준비 |
| 메타 World | `services.metaWorld`로 로그인 없는 `CampaignGameWorld` + `makeMetaWorldInstall`, 전역 게시·메타 이미지 등록·메타 전용 `CampaignUserInput`(게임 입력 서비스 미결속) |
| hud·wallSeconds·loadNewsTime·battleChannel·inputVisible | HUD 명령 라우팅 / 앱 벽시계 / 시스템 뉴스 시각 / 메타 Chat 접두 / Chat 입력줄 |

## 공유 웹 소스

웹의 `ownerMode.challenge`(metamap)는 항상 거짓이므로 웹 동작은 바뀌지 않는다.

- `campaign-game-world.js`: 준비된 메타 World(`services.metaWorld`)는 로그인 장치 없이 만든다.
- `netstorm.js`: 메타 World는 다리 붕괴·미션 생산 준비를 건너뛰고, 원본 주 루프처럼 Gump 정리·Idle 뒤 같은 Client Kernel과 보기 갱신만 실행한다(Session AI 준비·전투 자원은 게임 World에만). 사용자 입력 생성 코드를 `_createCampaignUserInput(world)`로 분리했다.
- `client-chat-runtime.js`: 시스템 뉴스 키가 실제 `ClientNsInfoGlobals`의 서버 이름 BYTE를 문자열로 바꾸지 않던 잠재 결함을 고쳤다(웹 제품에는 호출자가 없었고 메타 19에서 처음 도달).

## 검증

- 새 `netstorm-meta-state.test.mjs` 2/2(Node 26·22): 실제 메뉴 Connect가 만든 멀티 Fort → 19 → 원문 21 요청 직전의 World·CS·모드 확인 → 5프레임 → State 정리 반납 → 추가 2프레임. Fort 파일이 없으면 19를 확정하지 않고 World를 게시하지 않는다.
- 웹 전체 7,413/7,413(Node 26.13.0), Electron 관련 425/425, 양쪽 lint·빌드(번들 6,159,859바이트), `port-map` 오류0, 호스트 경계 해시 갱신(파일·throw 수 동일).
- 실제 게임 창은 실행하지 않았다. 실제 창의 메타 화면·입력은 EL-9-57·EV-4 범위다.
