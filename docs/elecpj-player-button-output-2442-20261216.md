# 참가자 버튼 실제 표면 장치 (E2442, 2026-12-16)

E2439의 출력 본문을 같은 Client Gump 경계, 배경 공장, 현재 픽셀 표면과 클립, TYPE·L 프레임 및 SHP 자산에 전달하는 `ClientPlayerButtonOutput`을 추가했다. cpppj `RawMenuControls.cpp`의 배경→단색→적재된 SHP 원색 출력 장치를 기준으로 한다. 출력 객체는 표면을 소유하지 않고 호출마다 현재 장치를 빌린다.

시작 루프와 창 없이 실제 Client와 자산을 준비해 Gump 좌표·부분 클립·내부 색과 활성 시 SHP 픽셀 변화를 검사했다. Node 26.13.0·22.23.3의 출력/독립 C++ 대조/NSInfo 연관 각 6/6, Electron lint·renderer/host build·경계가 통과했다.

제품 HUD 호출과 이벤트·수명 결선, 실제 C++ 픽셀 대조는 아직 없다. 따라서 대응표 todo와 EL-9-46 미완료를 유지한다. 이번 단위 뒤 Electron 3/3과 웹 Node26 4/4가 정기 차례이고 Node22는 1/8이다.
