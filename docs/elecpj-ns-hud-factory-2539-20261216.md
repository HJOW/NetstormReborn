# E2539 NSInfo HUD 입력 조립 공장

`createClientNsHud`는 같은 Client와 공유 메뉴에 루트·PlayerInfo·BattleInfo 입력을 결합하고 실제 `ClientNsHud` 소유자를 반환한다. 생성한 HUD의 루트 기본 입력, 참가자 준비 상태 및 전투 옵션 변경을 하나의 실제 Gump에서 확인했고 네트워크 송신은 시험 장치로 관찰했다.

Node 26.13.0·22.23.3 관련 각 14/14, Electron lint·renderer/host 빌드·대응표·경계 통과. 제품 호스트 공장 등록과 실제 메타 장면·네트워크 확인은 EL-9-46에 남는다. 게임 창은 실행하지 않았다. 기준 소스는 E2538 `f91265731`이다.

정기 차수는 Electron 2/3·웹 Node26 3/4·Node22 8/8이다. 다음은 Node22 정기 전체 회귀다.
