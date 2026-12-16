# E2577 메타 보정과 객체 배율 저장

원본 `CalibrateMetaProjection`과 `ProjectMetaObject`의 최초 보정, 선택적 기준 배율 정규화, 16.16 배율의 실제 객체 필드 쓰기, 후행 표시 클리핑을 이식했다. 객체 두 필드의 쓰기는 순서대로 수행하며 두 번째 필드가 범위를 벗어나도 첫 번째 쓰기는 보존한다. 후행 클리핑은 이미 기록한 raw 플래그를 다시 바꾸지 않는다.

`elecpj/tools/meta-projection-probe/object.cpp`가 실제 cpppj 정적 라이브러리에서 보정·정상·후행 제한·평면 클리핑·정규화·짧은 객체 여섯 사례를 관측했다. `elecpj/tests/fixtures/meta-projection-object-cpp-20261217.tsv`는 763바이트, SHA-256 `670e6ac5dae07ed26e6fff30311faf97d3a27bf7358ac95c4b5e734ac8c069a5`다. JS와 반환 float 비트·클리핑·보정 상태·raw 전체가 일치했다. 원본 PE 관측은 아니며 NaN 등 모든 부동소수 입력을 망라하지 않는다.

Node26·22 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 메타 장면의 현재 Renderer·CS·객체 연결과 다른 경계는 EL-9-19에 남고 대응표는 partial을 유지한다. 게임 창은 실행하지 않았으며 기준은 E2576 `13f9452af`다.

정기 차수는 Electron 2/3, 웹 Node26 3/4, Node22 4/8이다.
