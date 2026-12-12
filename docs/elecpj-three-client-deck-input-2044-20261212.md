# 세 Client 실제 Fort 덱 입력 관측 (E2044, 2026-12-12)

두 독립 TCP 세 Client 시험에서 `readSessionFortDeck`이 실제 `CampaignTemplateStorage.selectSection`으로 선택한 같은 stream을 반환 직후 읽기 전용으로 관측했다. 각 stream의 위치·길이·용량·입력 바이트와 당시 Client 게임 난수·단계를 기록했다. `NETSTORM_THREE_DECK_TRACE=1`에서만 동작하며 제품 소스나 원본 파일은 바꾸지 않는다. 계측은 실행 시간 및 시드 경계에 영향을 줄 수 있다.

각 실행의 세 Client는 메뉴 단계 3에서 slot1의 길이 0·버퍼 없는 Deck을, 전투 단계 14에서 각각 자기 slot1·2·3의 위치 0·길이 1·용량 1·내용 `00`을 선택했다. 전투 입력은 항목 수 0인 시험 Fort 덱이다. 두 원격 Client의 전투 Deck 선택 당시 게임 난수 상태는 같은 실행에서 이어지는 `RawDeckDraw.open`의 유일한 `next(10000)` 직전 상태와 같았다. 호스트는 영역 사이 기록 상한 128건을 초과해 그 호출까지 보존하지 못했으므로 같은 연결을 주장하지 않는다. 전체 입력은 [Node26](../elecpj/tests/fixtures/three-deck-input-e2044-node26.json.gz)·[Node22](../elecpj/tests/fixtures/three-deck-input-e2044-node22.json.gz)에 있다.

이 결과는 항목이 들어 있는 Deck이나 C++ 전체 Fort/전투 순서를 검증하지 않는다. 다음에는 실제 입력 `00`과 관측 상태를 C++ Fort Deck 로드 본문에서 비교하고, 전체 장면과 별도 입력의 범위를 계속 확인한다.

실제 TCP 세 Client 계측 Node26·Node22 각 1/1, 기본 계측 없는 Node26 1/1, 관련 집중 검사 각 3/3, Electron lint 통과. 게임 창은 열지 않았다. E2041의 실행 환경 변수에 `NETSTORM_THREE_DECK_TRACE=1`을 추가해 재현한다.
