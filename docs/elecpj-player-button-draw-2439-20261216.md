# PlayerInfo 특수 버튼 출력 본문 (E2439, 2026-12-16)

EL-9-46의 선행 부분으로 cpppj `HudPlayerButtonDraw.cpp`의 출력 순서와 signed DWORD 좌표 계산을 `native-player-button-draw.js`에 옮겼다. 활성 여부는 배경 출력 전 캡처하고, 색과 항목은 각각 원문처럼 이후 현재 노드에서 읽는다. 배경, 내부 단색, TYPE와 첫 프레임 조회, 활성 표식 순서를 유지한다.

Node 26.13.0 집중 검사 3/3은 출력 순서와 콜백 중 현재값 변경, 비활성 분기, 눌림 및 signed 좌표/프레임 감김을 확인했다. 연관 NSInfo 생성·할당 검사 9/9, Electron lint·renderer/host build·대응표·경계 검사가 통과했다. 게임 창은 실행하지 않았다.

제품 HUD나 실제 표면에 아직 연결하지 않았으며 시험의 기대값은 C++ 소스와 대조한 수동 값이다. 독립 C++ 실행 관측과 실제 그리기 비교도 남았다. 따라서 대응표 행은 todo, EL-9-46은 미완료다. 이 단위 이후 정기 차수는 Electron 1/3, 웹 Node26 2/4, Node22 7/8이다.
