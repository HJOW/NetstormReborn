# E2457 전투 옵션 변경

- `cpppj/src/o/RawBattleOptionMutation.cpp`의 현재 BYTE 선택, 원문 선택 표 상한, 제외 목록과 음향 호출 전후의 부분 쓰기를 Electron에 이식했다.
- Node 26 및 Node 22 집중 검사 각 2/2, Electron lint와 renderer/host 빌드, 대응표 검사 통과.
- 현재 독립 단위이며 실제 BattleInfo 입력 결선과 독립 C++ 관측 대조는 남는다.
- 다음 정기 회귀는 웹 Node26이다. Electron 2/3, Node22 1/8.
