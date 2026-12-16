# E2530 PlayerInfo 현재 Client 입력 장치

`createClientPlayerInfoInput`은 같은 Client의 명령·자식 serial·버튼 값·현재 참가자/전투 CS와 subscriber·보조 상태를 읽고 현재 네트워크 소유자에 메타 상태·자료를 송신한다. 확인 메뉴는 번역과 참가자 이름을 원문 BYTE 서식으로 처리하고 공유 메뉴에 넣을 때 표시 문자열로 해독한다.

실제 Client·NSInfo Gump 분배기에서 준비 버튼 입력이 현재 CS를 수정하고 시험 네트워크 소유자에 같은 패킷을 넘기는 것을 확인했다. 한국어 이름·추방 확인 제목은 실제 공유 메뉴에 올바르게 전달됐다. cpppj 독립 관측 23입력을 포함해 Node 26.13.0·22.23.3 관련 각 4/4, Electron lint·renderer/host 빌드·대응표·경계 통과. 제품 공장·실제 메타 연결 및 BattleInfo 입력은 EL-9-46에 남는다. 게임 창은 실행하지 않았다. 기준 소스는 E2529 `edc92cfb9`다.

정기 차수는 Electron 2/3·웹 Node26 1/4·Node22 2/8이다.
