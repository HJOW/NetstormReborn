# Native 장기 영역·섬 전역 — E1948

CPP `ClientConstructionGlobals::BindRegionContext`·`Islands`에 따라 같은 Client 구름 redraw owner를 지역 도장·투표에 결합하고, 같은 미니맵 변경 상자·3204바이트 섬 기록·현재 Player getter·거주 구역 목록을 사용하는 `RawIslandRuntime`을 한 번 구성한다. 다른 redraw owner 재결합은 거부하며 결합 자체는 Player나 섬을 초기화하지 않는다.

같은 redraw 상자의 도장·투표 증가와 별도 미니맵 요청을 대조하고, 실제 섬 추가/소유자 변경이 현재 Player 첫 지역과 두 갱신 값을 쓰는지 확인했다. 원본 섬 관측 1,009행·지역 투표 440행 및 도장 검사를 포함한 Node26 집중·연관 50/50과 Node22 Native 저장소 20/20이 통과했다. 게임이나 별도 창은 실행하지 않았다.

영역 getter·도장/투표 본체·신전 소유자와 상승 및 제품 자동 연결은 아직 남는다.

Electron Native Session 연관 2/2, 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계 통과. 웹 번들 6,112,798바이트, Electron 번들 7,570,984바이트다.
