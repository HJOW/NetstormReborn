# E2556 Player 메뉴의 장기 상태 대여

`RawCampaignSession.makePlayerMenu`는 기존의 Session 기본 상태를 유지하면서 호출자가 별도의 실제 Player 메뉴 상태를 제공할 수 있다. 실제 미션 Session·Player 기록으로 기본 상태 공유, 별도 상태의 명령 변경 및 null 거절을 검사했다. 이는 C++ 메타 메뉴의 Client 장기 상태를 연결하기 위한 선행 장치이며 제품 메타 메뉴 호출은 아직 연결하지 않았다.

Node 26.13.0·22.23.3 웹 관련 각 10/10·Electron 관련 각 8/8, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 일치 통과. 웹 번들 6,156,540바이트다. 실제 World 없는 메타 메뉴와 Session 교체 수명은 EL-9-46에 남는다. 기준 소스는 E2555 `534c1d95b`다.

정기 차수는 Electron 2/3·웹 Node26 3/4·Node22 8/8이다. 다음은 웹 Node22 정기 전체 회귀다.
