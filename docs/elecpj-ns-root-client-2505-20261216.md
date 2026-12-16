# E2505 NSInfo 루트 현재 CS 입력 장치

- `createClientNsRootInput`이 같은 실제 Client의 참가자 CS·정렬표·현재 명령과 선택된 메뉴·카메라·1fh 송신·음향·기본 입력 장치를 원문 루트 처리기에 제공한다. 선택하지 않은 장치는 앞당겨 실행하지 않는다.
- 실제 Client CS에 정렬된 참가자를 넣고 메뉴·중심 이동·추방 payload·우선순위1 소리 및 기본 입력의 순서를 확인했다. Node 26.13.0·22.23.3 관련 검사 각 3/3, Electron lint·build·대응표·경계 검사 통과.
- UI 메뉴/카메라/네트워크의 실제 제품 장치 주입과 HUD 결선은 남는다. 이 단위 뒤 웹 Node26과 Electron 정기 회귀 차례다.
