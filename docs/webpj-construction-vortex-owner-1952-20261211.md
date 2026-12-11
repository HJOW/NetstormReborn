# Native 장기 신전 소유자 — E1952

CPP `ClientConstructionGlobals::VortexOwner`에 따라 같은 Native Pool·공통 Owner·현재 Player·전초기지 목록·미니맵 전역과 장기 섬/영역/생산 장치로 신전 소유자 본체를 한 번 구성한다. 섬이 없을 때 실제 상세 기록과 원문 진단을 순서대로 사용한다.

실제 신전 타입으로 Player 신전 두 DWORD·생산 갱신을 확인하고, 섬이 없는 경우의 상세 진단 및 그 이전에 지워진 Player 기록을 확인했다. 실제 표면과 섬을 추가한 뒤 같은 본체가 섬 owner·지역 투표·새 Player 기록·생산 갱신을 수행했다. 원본 신전 Owner 864입력·진단 48입력을 포함한 집중·연관 28/28, Node22 Native 저장소 23/23이 통과했다. 게임이나 창은 실행하지 않았다.

신전 삭제 전처리·상승과 실제 제품 자동 owner 설치·LAN 복구는 후속이다.

Electron 전체 3,208/3,208, 실패·취소·skip·todo 각 0, 193,442.4421ms. 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계 통과. 웹 번들 6,114,995바이트, Electron 번들 7,573,181바이트다.
