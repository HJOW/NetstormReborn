# E2462 전투 기본 설정 C++ 독립 관측

- MSVC로 실제 `HudNsInfoMeta.cpp`의 `PrepareMetaBattleSettings`를 빌드해 기존 설정을 77로 채운 뒤 종류 0·1·2·3·4·99의 각 22쌍을 수집하고 같은 JavaScript 입력과 대조했다. 모두 일치한다.
- 관측기 링크의 초기 시도는 관련 없는 함수의 미해결 참조로 실패했다. 필요한 실제 cpppj 소스들을 연결하고 관측에서 호출하지 않는 카메라 메서드는 호출 시 실패하는 장치로 제공해 해결했다. 게임 실행은 없다.
- Node 26 및 Node 22 집중 검사 각 2/2, Electron lint·경계 및 renderer/host 빌드 통과. BattleInfo 입력 부모·옵션 변경의 독립 대조와 실제 HUD 결선은 아직 남는다.
- 정기 주기: Electron 2/3, 웹 Node26 3/4, Node22 4/8.
- 기존 `battle-settings-probe`가 이미 존재함을 뒤늦게 확인해 원래 파일을 복원하고 새 관측기를 `battle-settings-probe-e2462`로 분리했다.
