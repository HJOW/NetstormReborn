# Native 장기 섬 지역 조회 — E1949

CPP `ClientConstructionGlobals::RegionTerrain`·`IslandNumber`에 따라 같은 Native Pool·현재 TYPE·배치 자산·표면 해시를 지역 getter에 결합한다. 독립 sentinel 상태를 유지하며 배치 후보 순회는 이 경로에서 선택하지 않는다. 실제 원문 좌표 편향을 거쳐 현재 표면 SID의 지역을 읽는다.

실제 Native 저장소의 두 표면에서 편향 경계 1 ULP, 현재 지역 값 변경, 지도 밖과 비유한 좌표를 확인했다. 지형 원본 3,740행과 지역 투표 440행을 포함한 집중·연관 검사는 31/31이다. 게임이나 창은 실행하지 않았다.

같은 지역 조회를 실제 도장·투표 및 신전 본체에 연결하고 제품 자동 설치·LAN 복구를 확인하는 일은 남는다.

Electron 전체 3,208/3,208, 실패·취소·skip·todo 각 0, 201,064.5545ms. 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계 통과. 웹 번들 6,113,274바이트, Electron 번들 7,571,460바이트다.
