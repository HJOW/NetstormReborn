# E2518 메타 참가자 공유 메뉴 장치

`ClientMetaParticipantMenu`는 메타 참가자 부모를 같은 Client 공유 메뉴의 장식 메뉴·제목·항목과 현재 객체 부착 경계에 연결한다. 참가자·subscriber·명령은 호출할 때 조회하며 타인 메뉴 토큰의 실제 부착은 호출자가 제공한다.

실제 Client 공유 메뉴에서 자기 참가자의 두 항목 작성과 좌표·객체 전달을 검사하고 subscriber 교체 뒤 타인/자기 분기를 확인했다. 객체 부착 및 타인 Player 메뉴 생성은 시험 대역이므로 실제 Form 부착이나 제품 HUD 결선으로 세지 않는다. cpppj 독립 관측 세 분기를 포함한 관련 검사 Node 26.13.0·22.23.3 각 5/5, Electron lint·renderer/host 빌드·대응표·경계 통과. 게임 창은 실행하지 않았다. 기준 소스는 E2517 `0423d4edf`다.

EL-9-46의 제품 호출자, 실제 메뉴·Form 및 루트/PlayerInfo/BattleInfo 입력 결선은 남는다. 정기 차수는 Electron 1/3·웹 Node26 2/4·Node22 3/8이다.
