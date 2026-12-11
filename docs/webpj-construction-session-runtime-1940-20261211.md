# 실제 Session 건설 Runtime 명시 대여 — E1940

`RawCampaignSession.bindNativeConstructionRuntime`은 준비된 실제 Session의 건설 효과 표와 현재 전체 Runtime pin을 같은 Native 저장소·게임 전역·옵션 owner의 `ClientConstructionBodyOwner`에 명시적으로 대여한다. 다른 owner, 중복 대여와 State 반납 뒤 재대여를 거부한다. 기존 typed Session 본체는 대여 시 교체하지 않는다. Session 종료나 실제 State 처리기 반납 증빙 소비 뒤에는 같은 대여를 닫는다.

창이나 게임 루프 없이 실제 Electron Native Client와 Session을 구성했다. 장기 본체의 실제 취소 송신이 Session 효과를 선택하고 전체 pin 중 외곽 Session 종료가 거부되며 호출 뒤 pin이 반납되는 것을 확인했다. 별도 장면에서는 실제 ProcessHost State 증빙을 소비해 대여가 닫히고 이전 Session의 재대여가 거부되는 것을 확인했다. World 종료 후에도 같은 본체가 만료된 Session으로 우회하지 않는다. 기존 typed 본체 정체성과 다른 옵션 owner 거부도 확인했다.

Node 26·22의 Native 저장소·Session 상태 관련 검사 각 41/41, C++ 장기 Runtime 수명 검사 1/1, 실제 Native Client/Session 집중 검사는 Node 26·22 각각 2/2가 통과했다. 최초 추가 Node 22 Session 검사는 Electron 빌드가 호스트 번들을 비우는 동안 동시에 실행해 `editor-host.cjs` 부재로 2/2 실패했다. 최종 빌드가 끝난 뒤 다시 실행한 Node 22 검사는 2/2 통과했다.

실제 Session 대여는 명시 호출로만 가능하다. 제품 Client의 장기 건설 owner 자동 생성·장치 준비·Session 선행 guard 및 장기 MayPlace/배치·무작위·보상/영역/승천 결선은 아직 구현하지 않았다. 재개할 때 장기 MayPlace/배치 경로를 먼저 이어서 복원한 뒤 자동 설치와 실제 Session 선행 거부/통과를 확인한다.

웹·Electron 최종 빌드와 양쪽 대응표·공유 경계 통과. 웹 배포 번들 6,106,188바이트, Electron 번들 7,564,388바이트다.
최종 lint와 웹 번들 소스 일치 검사 1/1 통과.
Electron 전체 회귀 3,208/3,208, 실패·취소·skip·todo 각 0, 581,603.27ms.
