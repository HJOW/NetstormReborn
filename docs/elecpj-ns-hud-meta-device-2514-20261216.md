# E2514 NSInfo HUD 실제 메타 배치 장치

`ClientNsHud`는 메타 배치 콜백이 별도로 제공되지 않으면 같은 Client의 CS·Gump·공유 메뉴를 쓰는 `ClientNsMetaLayout`을 생성한다. 기존 명시적 콜백은 유지하며 잘못된 콜백은 거부한다. PlayerInfo·BattleInfo의 실제 숫자 종류와 부착 경로는 E2512 수정에 따른다.

실제 Client와 Gump 트리의 자식 부착에서 별도 메타 시험 대역 없이 플레이어 글과 전투 배치가 갱신되는지 확인했다. Node 26.13.0·22.23.3 관련 검사 각 6/6, Electron lint·renderer/host 빌드·대응표·경계 검사 통과. 제품 공장 등록 및 실제 입력 장치는 아직 미연결이므로 EL-9-46은 미완료다. 게임 창은 실행하지 않았다. 기준 소스는 E2513 `fcd96eaa8`다.

정기 차수는 Electron 2/3·웹 Node26 4/4·Node22 1/8이다. 다음은 웹 Node26 정기 전체 회귀다.
