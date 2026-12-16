# E2533 NSInfo 선택 좌표와 메타 카메라

CPP `UberMeta.inc`·`RawMenuControls.cpp` 대조에서 E2516/E2530 준비 장치의 두 차이를 확인했다. 루트·PlayerInfo 메뉴 좌표는 브라우저 포인터가 아니라 현재 Client 선택 전역의 `mouse`를 읽어야 한다. 루트의 중심 이동은 World 유무와 관계없이 현재 Session의 `centerCameraOn`과 공통 `commitCameraNow`를 호출하고 화면이 바뀐 때만 있는 World에 통지한다.

서로 다른 포인터/선택 좌표에서 실제 NSInfo Gump 입력과 한국어 확인 메뉴가 선택 좌표를 쓰는지 확인했다. World 없는 Session 및 World 있는 경우의 카메라 적용·변경 통지는 시험 Session/카메라 대역으로 순서와 화면 크기를 확인했다. 실제 메타 장면의 카메라 관측은 EL-9-46에 남는다. cpppj 독립 입력 관측을 포함한 Node 26.13.0·22.23.3 관련 각 11/11, Electron lint·renderer/host 빌드·대응표·경계 통과. 제품 HUD 공장은 아직 미등록이며 게임 창은 실행하지 않았다. 기준 소스는 E2532 `05be956f2`다.

정기 차수는 Electron 1/3·웹 Node26 3/4·Node22 4/8이다.
