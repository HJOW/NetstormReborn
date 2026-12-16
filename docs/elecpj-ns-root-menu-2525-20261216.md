# E2525 NSInfo 루트와 참가자 메뉴 조립

`createClientNsHudRootMenu`는 같은 Client의 현재 참가자 CS·subscriber·번역을 `ClientMetaParticipantMenu`에 제공하고 `createClientNsHudRootDevices`의 메뉴 효과에 연결한다. 현재 명령과 타인 Player 메뉴 생성은 호출자가 제공하며 고정 복사본을 만들지 않는다.

실제 Client·Gump·공유 메뉴에서 루트 행 입력이 같은 참가자 CS를 읽어 자기 메뉴를 작성·화면 부착하는 경로를 확인했다. 대상 객체 0인 사례로 실제 Form은 생성하지 않았고 명령·타인 메뉴는 시험 장치다. 제품 공장 등록, 실제 명령·타인 Player 메뉴, PlayerInfo/BattleInfo 입력은 EL-9-46에 남는다. Node 26.13.0·22.23.3 관련 각 9/9, Electron lint·renderer/host 빌드·대응표·경계 통과. 게임 창은 실행하지 않았다. 기준 소스는 E2524 `32134de10`이다.

정기 차수는 Electron 3/3·웹 Node26 3/4·Node22 8/8이다. Electron과 Node22 전체 회귀를 순차 수행한다.
