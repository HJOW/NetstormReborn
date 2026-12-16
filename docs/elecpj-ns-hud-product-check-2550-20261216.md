# E2550 제품 NSInfo HUD 구조·출력 확인

Electron 네트워크 확장이 제공하는 NSInfo 공장을 실제 생산 HUD에 연결해 숨겨진 루트 명령·8개 참가자 행과 자식, 실제 특수 버튼 표면 출력, HUD 재생성 시 기존 자식 해제와 Gump 수 유지, 종료 시 반납을 확인했다. `cpppj/tests/NsInfoClientTests.cpp`의 숨김 루트·여덟 행·버튼 및 수명 조건과 비교하고, 독립 C++ 입력·버튼 출력 관측을 포함한 Node 26.13.0·22.23.3 관련 각 16/16과 Electron lint·빌드·대응표·경계를 통과했다.

대응표의 `RawNsInfoContext.h`, `NativeNsInfoInput.cpp`, `HudPlayerButtonDraw.cpp`는 제품 호출 경로가 있으므로 todo에서 partial로 갱신했다. 시험에서 실제 메타 TCP 장면이나 C++와 같은 화면 전체 픽셀을 확인한 것은 아니며 EL-9-46·EL-9-22의 실제 메타/종단 대조는 남는다. 기준 소스는 E2549 `a5adbc9aa`다.

정기 차수는 Electron 1/3·웹 Node26 3/4·Node22 4/8이다.
