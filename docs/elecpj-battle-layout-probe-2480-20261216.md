# E2480 BattleInfo 배치 C++ 독립 관측

- 실제 `LayoutMetaBattleInfo`와 Client CS를 MSVC로 빌드해 비활성 및 활성 전투에서 출력 문자열·호출 순서·글자 플래그·자식 기하를 같은 JavaScript 입력과 비교했다. 활성 전투는 기본값과 다른 선택과 제외 유닛을 포함한다. 게임 실행은 없다.
- Node 26 및 Node 22 집중 검사 각 3/3, Electron lint·경계와 renderer/host 빌드 통과. 다른 입력 경계와 실제 Client 장치·HUD 결선은 남는다.
- Electron 3/3 정기 회귀 차례다. 웹 Node26 1/4, Node22 6/8.
