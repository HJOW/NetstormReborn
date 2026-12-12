# NB07: 새 지도 이름 중복 (E2152)

NB07은 새 fort를 만들어야 할 때 기존 fort가 열리던 편집기 버그다. cpppj 조사에서는 기존 이름에 `Unique Name Required`를 보이고 기존 fort를 열지 않는 동작이 확인됐다([판정](exe/cpp-known-bugs-status-20261111.md)). Electron은 E1588에서 같은 제품 이름 창·중복 검사·안내 후 복귀를 구현했다([구현](elecpj-editor-new-name-product-20261202.md)).

현재 Electron의 실제 격리 창에서 Edit → Create New Map 취소 → 다시 생성 → 기존 `TEST01`을 입력했다. `Unique Name Required`와 기존 이름이 있다는 안내가 표시됐고 World는 설치되지 않은 채 이름 입력이 유지됐다. 실제 OK를 누르고 `LiveNameFresh`를 입력하자 새 편집 World가 정상 설치됐고 자연 프레임 187까지 진행했다. 페이지 오류·콘솔 오류·외부 HTTP 요청은 없었고 렌더러에 Node API는 노출되지 않았다. `extracted/e2152-editor-duplicate/NameRequired.png`와 `report.json`에 관측이 있다. 유닛이나 다리는 배치하지 않았다.

현행 이름 모달·제품 경로의 관련 검사 `client-fort-name-dialog.test.mjs`와 `netstorm-editor-name-ui.test.mjs`는 Node 26·22에서 각각 12/12 통과했다. 원본 파일은 검사 장치의 읽기 전용 소스로 사용하고 새 맵은 격리된 `NETSTORM_USER_DATA`에 썼다. 이 근거로 NB07의 건별 판정을 완료하며 다른 편집기 버그와 유닛·다리 사용자 확인을 완료로 세지 않는다.
