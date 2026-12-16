# E2474 NSInfo 목록 C++ 독립 관측

- 실제 `RefreshNsInfoRoster`와 Client CS를 MSVC로 빌드해 관문·레벨 정렬·동률 기술 비교 3개 입력의 출력·색·행 번호 및 전체 40DWORD 정렬표를 JavaScript와 비교했다. 게임 실행은 없다.
- 최초 링크는 메타 투영 생성 참조가 누락되어 실패했고 실제 `NativeMetaProjection.cpp`를 연결해 해결했다. 사용하지 않는 카메라 변환은 호출 시 실패한다.
- Node 26 및 Node 22 집중 검사 각 3/3, Electron lint·경계와 renderer/host 빌드 통과. 실제 HUD 배치와 실제 Client 장치 결선은 남는다.
- 정기 주기: Electron 2/3, 웹 Node26 1/4, Node22 2/8.
