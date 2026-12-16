# E2516 NSInfo 루트 현재 Client 장치

`createClientNsRootDevices`는 NSInfo 루트 입력이 사용할 현재 마우스 좌표·World 중심 이동·네트워크 소유자와 HUD 음향·기본 입력을 제공한다. 좌표와 World·네트워크는 호출 시 다시 조회하며 World나 네트워크가 없으면 오류를 유지한다. 참가자 메뉴는 실제 호출자가 주입한다.

실제 Client의 입력과 확장 등록소에서 좌표 변경·네트워크 소유자 교체를 확인하고 World 경계 및 메뉴·음향·기본 입력 전달을 대역으로 검사했다. 기존 cpppj 독립 관측 열세 사례를 포함해 Node 26.13.0·22.23.3 관련 각 4/4, Electron lint·renderer/host 빌드·대응표·경계 검사 통과. 제품 HUD의 호출자와 실제 참가자 메뉴·World/네트워크 연결은 아직 미완료라 EL-9-46은 유지한다. 게임 창은 실행하지 않았다. 기준 소스는 E2515 `4189e199d`다.

정기 차수는 Electron 3/3·웹 Node26 1/4·Node22 2/8이다. 다음은 Electron 정기 전체 회귀다.
