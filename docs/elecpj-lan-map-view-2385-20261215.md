# 실제 C++ LAN 로비 지도 영역 — WB E2385

E2374 재생의 host 로비 버튼 중심은 C++ 466과 JavaScript 508로 달랐다. 웹에서 진단한 지도 영역 left=85의 절반 42와 차이가 일치하지만, 실제 C++ 지도 영역은 관측하지 못했다.

검사 전용 `elecpj/tools/lan-scene-oracle` CMake 빌드의 생성 `McpServerScene.cpp`에 `netstorm_report`의 현재 `client.Menu()->CurrentMapView()` 읽기 전용 행만 추가한 Release 실행본을 따로 만들었다. SHA-256은 `c73d91f4b8d1f44dbaf546ae2ff5dbc4ce7bacbe93daf122321b46a094ee1b6f`다. 생성 파일 수정 스크립트는 `extracted/e2384-mapview-draft/patch-generated.py`, 빌드와 실행본은 `extracted/lan-mapview-probe-build/`에 있다. 제품과 원본 소스는 고치지 않았다.

허용된 호스트에서 `capture-cpp-lan-scene.py`로 새 `extracted/lan-mapview-capture/<역할>/UserData`를 쓰는 세 실제 창을 띄웠다. 로비 세 참가자 host·peer·remote의 보고 지도 영역은 모두 `(0, 0, 1024, 768)`이며 host의 Start Battle 버튼 사각형은 `(428, 441, 504, 461)`이다. 같은 원문에서 host 수직 HUD 구분선 x는 -5다. 로비 메뉴를 열기 직전 host Fort 보고에서도 같은 지도 영역·구분선과 미니맵 결선이 확인된다. 실제 전투 진입 후 대기했고 사제 포획·희생이나 적 공격은 하지 않았다. 세 종료 코드 0, 각 역할에서 읽은 원본 설정의 전후 존재·바이트 불변이다. 전체 원문과 결과는 `extracted/lan-mapview-capture/`, 실행 로그는 `extracted/e2384-mapview-draft/capture.log`다.

C++ `UberLan.inc`는 새 대기실 본문마다 현재 `CurrentMapView()`를 HTML에 전달한다. `UberGump.cpp`의 HTML 문맥은 미션과 현재 UberRoot가 있으면 현재 지도 영역을, 그 밖에는 생성 시 받은 영역을 사용한다. JS `ClientLoginWindow`는 현재 root의 지도 영역을 읽는다. C++ 로비의 `state_hud`는 World와 HUD가 있고 현재 미니맵과 결선된 미니맵 token이 둘 다 404임을 보여 준다. C++ 첫 도킹은 이전 결선·editor 여부에 의존하고 JS는 첫 World 결선에서 도킹한다. 이번 로비 조회는 창 생성 순간이나 최초 결선 당시 editor 값을 직접 기록하지 않았고 원래 E2374 실행과도 별도 실행이다. 따라서 원인 확정이나 실제 JS 재생 일치로 처리하지 않는다. 웹 root의 left=85가 생기는 수명과 창 생성 시점을 추가로 대조해야 한다.
