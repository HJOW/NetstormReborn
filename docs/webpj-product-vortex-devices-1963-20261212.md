# 제품 Native 신전·영역 콜백 — E1963

제품 Native 저장소가 첫 설치 때 받는 신전 상승·외국 섬 수·지역 조회와 신전 소유자·삭제 전처리·영역 갱신을 현재 Session 대신 같은 `ClientConstructionBodyOwner`로 전달한다. 선택된 호출은 같은 저장소의 owner를 끝까지 보유하며 owner가 없거나 다른 저장소면 명시 오류를 낸다. 기존 지갑·내용물 등 Session이 필요한 효과는 기존 Runtime pin을 유지한다.

제품 Native 저장소에서 Session 없이 실제 가상 소유자 변경·Player 기록 정리와 ProcessHost 정기 상승이 해당 장기 본체로 분배되는 것을 확인했다. 메뉴/Gump 표시 경계는 검사 입력으로 제공했으며, 실제 게임이나 창은 실행하지 않았다. 보상 추첨·너겟 보충 콜백과 Session 건설 Runtime 자동 대여는 후속이다.

웹 연관 36/36, 제품 연관 Node26·Node22 각 6/6, 양쪽 lint/build·대응표·공유 경계가 통과했다. 웹 Node22 전체 7,330/7,330(209,429.7114ms), 실패·취소·skip·todo 각 0이다. 웹 번들 6,121,039바이트, Electron 번들 7,579,225바이트다.
