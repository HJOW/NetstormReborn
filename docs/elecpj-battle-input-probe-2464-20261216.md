# E2464 BattleInfo 입력 C++ 독립 관측

- 실제 `NativeBattleInfoInput.cpp`와 해당 옵션 변경·기본 설정 소스를 MSVC로 독립 빌드해 9개 입력의 반환값, 장치 호출 순서, 변경된 87BYTE 및 모드를 JavaScript와 대조했다. 게임 실행은 없다. 관측하지 않는 카메라 메서드는 호출 시 실패하는 장치다.
- Node 26 및 Node 22 집중 검사 각 3/3, Electron lint·경계와 renderer/host 빌드 통과. 다른 입력 경계의 대조와 실제 HUD·메뉴 결선은 남는다.
- 정기 회귀 순서: 웹 Node26 4/4, Electron 3/3, Node22 5/8. 전체 검사는 서로 겹치지 않는다.
