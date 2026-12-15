# E2459 전투 종류별 기본 설정

- `cpppj/src/client/HudNsInfoMeta.cpp`의 `PrepareMetaBattleSettings`를 실제 노드 설정 쌍에 이식했다. 미지정 설정을 보존한다.
- Node 26 및 Node 22 집중 검사 각 1/1, Electron lint·경계 및 renderer/host 빌드 통과. 최초 시험에서 종류 0과 기본 분기의 기대값을 0으로 잘못 적어 실패했으며 원본의 값 2로 고친 뒤 통과했다.
- 실제 HUD·BattleInfo 입력 결선과 독립 C++ 관측 대조는 남는다.
- Electron 정기 전체 회귀 차례다. 웹 Node26 1/4, Node22 2/8.
