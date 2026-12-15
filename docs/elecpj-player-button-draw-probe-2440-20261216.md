# 참가자 버튼 C++ 독립 관측 (E2440, 2026-12-16)

E2439의 수동 기대값을 보완해 `elecpj/tools/player-button-draw-probe`에서 cpppj의 실제 `HudPlayerButtonDraw.cpp`를 MSVC 19.52 x64 Release로 직접 빌드했다. 비활성, 배경 출력 중 노드 변경, 눌림·signed 좌표 경계의 세 입력을 같은 JS 장치에 넣고 호출 순서·인자 전체를 대조했다. C++ 관측은 원본 게임 관측이 아니다.

관측 파일 `elecpj/tests/fixtures/cpp-player-button-draw-e2440.txt`의 SHA-256은 `fe21ad19b7f088383cfb774871e7d6990a171e87da8f783ffccd9aa921c362b3`이다. 재생성은 `cmake -S elecpj/tools/player-button-draw-probe -B extracted/e2440-player-button-build -DREPO=H:/Workspace/git/NetstormReborn`, `cmake --build extracted/e2440-player-button-build --config Release` 뒤 콘솔 관측기 출력을 저장한다. 게임 창은 실행하지 않았다.

Node 26 집중·연관 5/5, Electron lint·대응표·경계가 통과했다. 실제 HUD·표면 연결은 수행하지 않아 대응표는 todo이고 EL-9-46도 남는다. 정기 차수는 Electron 2/3·웹 Node26 3/4·Node22 8/8이다.
