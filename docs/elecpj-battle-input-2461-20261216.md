# E2461 BattleInfo 입력 부모

- `NativeBattleInfoInput.cpp`의 현재 전투 관문, 선택과 옵션 변경, 송신 및 Push 이후 현재 좌표 재부착 순서를 이식했다. E2457 옵션 변경과 E2459 설정 장치를 사용한다.
- Node 26 및 Node 22 집중 검사 각 2/2, Electron lint·경계와 renderer/host 빌드 통과.
- 실제 NSInfo HUD와 메뉴 장치 결선, 독립 C++ 관측 대조는 남는다.
- 정기 주기: Electron 1/3, 웹 Node26 2/4, Node22 3/8.
