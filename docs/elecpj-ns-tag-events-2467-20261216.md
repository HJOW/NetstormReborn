# E2467 NSInfo 공유 태그 사건

- `RawMenuControls.cpp`의 Client 초기화에 따라 `ClientNsHud`가 빌린 ScrollingText 상태에 커서 0200003b, 왼쪽 태그 02000025, 오른쪽 태그 02000026을 설정한다. 같은 상태를 사건 발생과 NSInfo 전역 읽기 양쪽에서 사용한다.
- Node 26 및 Node 22 실제 공유 HUD 조립 검사 각 1/1, Electron lint·경계와 renderer/host 빌드 통과. 실제 HUD 등록과 입력·메타 배치 결선은 남는다.
- 정기 주기: Electron 1/3, 웹 Node26 1/4, Node22 6/8.
