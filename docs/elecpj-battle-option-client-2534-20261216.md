# E2534 BattleInfo 선택 메뉴 현재 값

`createClientBattleOptionMenus`는 같은 Client 선택 좌표·번역·명령과 현재 옵션 BYTE를 공유 `ClientBattleInfoMenus`에 제공한다. 같은 행의 원문 선택지는 서로 다른 항목이므로 행·선택 번호로 정체성을 구분하고 현재 선택값을 다시 읽는다. 제외 TYPE 관련 장치는 아직 제공하지 않아 해당 분기는 미연결 오류를 유지한다.

실제 Client 공유 메뉴에서 선택된 Bridge Slots 한 행만 비활성화되고 세 명령 인자와 현재 선택 좌표가 유지되는지 확인했다. cpppj 독립 메뉴 관측을 포함한 Node 26.13.0·22.23.3 관련 각 8/8, Electron lint·renderer/host 빌드·대응표·경계 통과. 제외 메뉴의 현재 TYPE·전역 옵션·생산 상태와 제품 HUD 공장은 EL-9-46에 남는다. 게임 창은 실행하지 않았다. 기준 소스는 E2533 `dd1f78420`이다.

정기 차수는 Electron 2/3·웹 Node26 4/4·Node22 5/8이다. 다음은 웹 Node26 정기 전체 회귀다.
