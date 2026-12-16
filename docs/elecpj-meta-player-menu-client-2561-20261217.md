# E2561 메타 Player 메뉴 현재 Client 결선

Electron NSInfo의 자기 참가자 명령은 World 도킹이나 Session 없이 Client Gump 수명의 메타 Player 상태에서 읽는다. 다른 참가자 메뉴는 호출 당시의 Session, Client Player·Chat 및 현재 CS 참가자 기록을 공유 Player 메뉴 작성기에 전달한다. 같은 Gump의 HUD 재생성 및 Session 교체 후에도 명령과 정적 문자열 상태를 유지한다. 공유 웹 메뉴는 선택적으로 외부 상태를 빌리며 기존 호출은 기존 Session 상태를 그대로 쓴다.

실제 Client·CS·공유 메뉴와 시험 Session으로 자기 명령, 타인 메뉴, 현재 CS 변경, 같은 Gump의 상태 재사용을 확인했다. 실제 Session의 외부 상태 대여는 E2556에서 별도 검증했다. 시험 Session은 실제 메타 장면이나 LAN 종단의 대조가 아니며, EL-9-46·22·51은 계속 남는다. 첫 루트 시험은 이전 대역 제공자의 호출을 기대하여 실패했으며 새 제품 경로를 검사하도록 수정했다.

Node 26·22 웹 관련 각 14/14, Electron 관련 각 8/8, 양쪽 lint·빌드, 대응표 및 Electron 경계 검사를 통과했다. 웹 Session 시험은 축소 자산의 음악 누락 진단을 출력하므로 음향 재생 검증으로 세지 않는다. 실제 게임 창은 실행하지 않았다. 기준 소스는 E2560 `6f5de105a`다.

정기 차수는 Electron 1/3, 웹 Node26 1/4, Node22 2/8이다.
