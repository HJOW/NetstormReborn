# E2489 전투 옵션 문자열 표

- `RawBattleOptionText.cpp`의 22개 이름·선택값과 선택별 번역 여부를 이식했다. 옵션 값 변경의 상한도 이 표에서 조회해 중복 표를 없앴다.
- Node 26 및 Node 22 관련 검사 각 6/6, Electron lint·경계와 renderer/host 빌드 통과. 원문 선택 주소 조회, 독립 C++ 대조 및 실제 HUD 장치 결선은 남는다.
- 정기 주기: Electron 2/3, 웹 Node26 2/4, Node22 3/8.
