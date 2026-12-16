# E2475 NSInfo 메타 루트 배치

- `LayoutMetaNsInfo`의 대기실 목록 및 전투 중 마스터 우선·다른 참가자·숨긴 자식의 Push/Attach와 크기·도움말을 이식했다. 좌표 정수 변환은 공유 `cameraFtolLow`를 사용한다.
- Node 26 및 Node 22 집중 검사 각 2/2, Electron lint·경계와 renderer/host 빌드 통과. 실제 자식 배치와 Client HUD 결선, 독립 C++ 대조는 남는다.
- 다음 Electron 3/3 정기 회귀다. 웹 Node26 2/4, Node22 3/8.
