# NSInfo 특수 버튼 프레임 통지 (E2446, 2026-12-16)

`ClientNsInfoAllocations`의 특수 버튼이 실제 Gump 프레임의 방송과 idle을 같은 돌 버튼 공장의 공통 `ButtonGump` 본문에 위임한다. NSInfo 루트·PlayerInfo·BattleInfo·배경은 기본 빈 프레임 처리를 사용한다. 기존 파생 노드는 공통 Client가 미연결 가상 함수를 오류로 처리하므로 통지나 idle이 선택될 때의 실제 장치가 필요하다.

실제 Client 등록표에서 통지·idle 관문을 열어 특수 버튼의 토큰과 원래 사건 인자가 공통 버튼 대역에 전달되고 일반 PlayerInfo는 빈 처리가 되는 것을 확인했다. Node 26.13.0·22.23.3의 할당·생성·출력 관련 각 11/11, Electron lint·renderer/host build·대응표·경계가 통과했다. 게임 창은 실행하지 않았다.

실제 HUD 호출자, 버튼 입력 본문 및 출력 장치의 결선은 아직 없다. EL-9-46은 미완료다. 이 단위 뒤 정기 차수는 Electron 1/3·웹 Node26 1/4·Node22 2/8이다.
