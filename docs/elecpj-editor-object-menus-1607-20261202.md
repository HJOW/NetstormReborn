# Electron 다리 외 편집 객체 메뉴(E1607)

기준은 10.78 복원본의 `UserInput.cpp`·`GameWorld::PrepareEditorObjectMenu`·`CampaignObjectMenuClient`다. 실제 실행은 실행 확인 예외 호스트 HJOW-Athlon에서 독립 사용자 루트를 사용했다. 전투·포획·희생·승리 재현은 포함하지 않는다.

## 연결

- 다리 TYPE만 허용하던 Electron 우클릭 제한을 제거했다. 일반 플레이와 같은 사제 → Factory → 공통/파생 가상 메뉴 처리기를 사용한다.
- cpppj처럼 우클릭 대상에 `Select(sid,0,0)`을 적용하고, 선택 반환과 무관하게 최초 클릭 SID의 현재 소유자를 따른다. 실제 설치 owner의 Core 선택과 재그리기를 재사용한다.
- 공통 `CampaignGameWorld.select`는 `activateMove` 기본값1을 보존하면서 명시0을 허용한다. Electron 코드·편집 소유권 처리는 공유 웹 소스에 넣지 않았다.
- 기존 메뉴의 Destroy·도움말·SetOwner·Player 하위 메뉴와 사제/Factory 고유 항목은 같은 Session의 기존 처리기를 사용한다.

## 실제 창

`node elecpj/tools/smoke-editor-menus.mjs <새 결과 경로> --objects`는 실제 Edit 목록의 TEST01을 연다. 원본 슬롯·선택·명령을 주입하지 않고 지도 픽셀 hit으로 TYPE별 화면점을 찾고 마우스로 메뉴를 연다.

확인한 열두 TYPE는 `edgeFarm`, `windBattery`, `windFactory`, `windWalker`, `residence`, `thunderFactory`, `rainBattery`, `rainBalloon`, `rainFactory`, `thunderVortex`, `priest`, `geyser`다. 실제 메뉴의 도움말 TYPE·명령 SID·현재 선택/소유자·Template owner를 기록하고 화면을 저장한다.

rainBalloon의 소유자를 바꾸고 Residence를 Destroy로 삭제한 뒤 실제 Edit ▸ Save as에서 `EditedObjectsCopy`를 저장했다. Game ▸ Main Menu의 No로 나왔다가 저장본을 다시 열어 7,269개 맵 자산의 TYPE·소유자·단정도 좌표가 일치함을 확인했다. 처음 TEST01 파일 바이트는 변경하지 않았다. 삭제 효과의 임시 `particlePlaceHolder`와 동적 애니메이션 프레임은 맵 보존 비교 대상에서 제외한다.

Residence는 원문 `RunResidenceRegular`의 사건3이 바닥 섬의 현재 owner를 다시 적용한다. 실제 호출 추적에서 직접 변경 뒤 다음 정기 처리의 소유자 복귀를 확인했다. 그래서 소유자 변경의 지속성 검사는 rainBalloon으로 수행하며 이 원래 동작을 수정하지 않았다. 또한 원문 Fort 객체 reader는 저장된 owner0을1로 정규화한다(`fort-object-load.js`의 원문 분기). No Owner는 같은 세션의 실제 변경으로 검사하고 저장 보존은 유효한 owner2로 확인한다.

초기 검사 도구는 첫 Edit의 동기 목록을 가정하고 있었고, 객체 메뉴도 고정 지연 뒤 읽었다. 비동기 이관 완료와 클릭한 객체의 실제 메뉴 게시/닫기를 기다리도록 수정했다. 움직이는 그림은 같은 SID의 현재 실제 hit 중심을 다시 찾고, 이동 강조 취소와 메뉴 열기는 포인터를 재이동하지 않는 실제 우클릭 사건으로 구별한다. 빠른 SetOwner 복귀의 명령 전달은 실제 Dialog → 큐 → Gump 우선 전달을 그대로 호출하는 관측 wrapper로 기록한다.

## 검사

- Node26.13.0 Electron 전체 352/352, 실패·취소·미실행0(719.913초).
- 웹 선택/메뉴/번들/대응표 집중 59/59(285.226초), 실제 World의 `activateMove=0`/기본1 집중 1/1, 원본 Fort 객체 reader 집중6/6.
- Chromium 고정 시각 4/4: 4:3·16:9·16:10의 90프레임 화면 차이0, 90/130프레임 덤프의 허용 밖 차이0.
- 양쪽 lint/build, 자료510개, 웹/호스트 대응표와 경계 검사를 수행했다. 웹 번들5,915,924바이트.

최종 실행 근거는 `elecpj/out/e1607-pointer-events-final/report.json`이다. 소유자2→1→0→1→2의 반복 변경과 원래 TEST01 바이트 보존·저장본 재열기를 함께 검사한다. `e1607-owner-body-trace`는 Residence의 원문 정기 복귀를 확인한 조사 기록이다.
