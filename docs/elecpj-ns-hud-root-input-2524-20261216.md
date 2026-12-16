# E2524 NSInfo HUD 루트 입력 분배

`createClientNsHudRootDevices`는 생산 UI의 같은 공유 장치를 빌려 루트 토큰별 `createClientNsRootInput`과 배경의 기본 도움말 입력을 `ClientNsInput`에 제공한다. PlayerInfo·BattleInfo 장치는 별도 결선이며 실제 참가자 메뉴 생성은 호출자가 주입한다.

실제 Client·Gump·공유 UI에서 생성한 NSInfo 루트에 원문 행 사건을 보내 현재 정렬 CS와 실제 마우스 좌표가 같은 메뉴 호출에 전달됨을 확인했다. 처리하지 않은 입력은 토큰과 원래 인자를 기본 장치에 보존한다. 메뉴 효과는 시험 대역이며 제품 공장 등록·실제 PlayerInfo/BattleInfo 입력은 EL-9-46에 남는다. 기존 cpppj 독립 관측을 포함한 Node 26.13.0·22.23.3 관련 각 7/7, Electron lint·renderer/host 빌드·대응표·경계 통과. 게임 창은 실행하지 않았다. 기준 소스는 E2523 `9142f2f08`다.

정기 차수는 Electron 2/3·웹 Node26 2/4·Node22 7/8이다.
