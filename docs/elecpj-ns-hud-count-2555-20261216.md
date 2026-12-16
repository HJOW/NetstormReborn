# E2555 제품 NSInfo 자식 수 및 수명 대조

실제 Electron 제품 NSInfo 공장의 소유자 생성 직전·직후 등록 수를 관측했다. 최초 생성과 HUD 재생성에서 각각 130개 Gump가 생기며, 이는 `cpppj/tests/NsInfoClientTests.cpp`의 전체 자식 수와 같다. 기존 실제 루트·8개 참가자 행·버튼 표면 출력·재생성·반납 검사와 독립 cpppj 입력/버튼 출력 관측, 등록 순서 Kill 후 Cleanup 검사를 함께 실행했다.

Node 26.13.0·22.23.3 관련 각 24/24, Electron lint·빌드·대응표·경계 통과. 공유 Player 메뉴는 현재 `bindWorld` 이후에만 사용할 수 있어 World 없는 메타 장면의 참가자 메뉴 경로는 아직 확인·연결이 필요하다. 실제 메타 TCP 장면·화면 전체 대조도 EL-9-46·22·51에 남긴다. 기준 소스는 E2554 `9a6b7416b`다.

정기 차수는 Electron 1/3·웹 Node26 2/4·Node22 7/8이다.
