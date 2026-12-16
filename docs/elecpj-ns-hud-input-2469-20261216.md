# E2469 NSInfo HUD 입력 분배 연결

- `ClientNsHud`가 실제 종류별 장치 제공 시 같은 Client 등록표와 빌린 버튼 본체의 `ClientNsInput`을 생성한다. 기존 직접 입력 장치 경로도 유지한다.
- 실제 Client와 130개 자식을 생성한 루트의 입력 전달을 확인했다. Node 26 및 Node 22 집중 검사 각 3/3, Electron lint·경계와 renderer/host 빌드 통과. 실제 메타 메뉴·CS 장치, 배치 및 제품 HUD 등록은 남는다.
- Node22 8/8, Electron 3/3 정기 전체 회귀 차례이며 웹 Node26 3/4다. 서로 겹치지 않게 실행한다.
