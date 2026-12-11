# Native 장기 난수·배치 전역 — E1943

CPP `ClientConstructionGlobals::BindRandom` 및 `ClientConstructionRandomPlacement`의 소유권 부분에 따라 같은 실제 `ClientRandomGlobals`만 장기 건설 owner에 결합한다. 단일 배치 상태의 지면·edgeFarm TYPE은 호출 시 같은 `GameAux`에서 읽고, 섬 후처리·오벨리스크 보상·TYPE 제외 목록도 같은 owner에 보관한다. 결합 시 난수 seed나 상태를 읽어 변경하지 않는다.

실제 Native 저장소에서 같은 난수 재결합과 다른 owner 거부, 현재 TYPE 변경, World 반납 후 동일 상태 유지와 두 난수·Pool 불변을 검사했다. Native 저장소 집중 검사는 15/15, 기존 Farm/지형 연관 검사는 16/16이다. 이 단위는 별도 창이나 게임을 실행하지 않았다.

Electron 전체 회귀 3,208/3,208, 실패·취소·skip·todo 각 0, 210,382.1022ms. 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표와 공유 경계가 통과했다. 웹 번들은 6,109,175바이트, Electron 번들은 7,567,375바이트다.

실제 `PlaceRandomSingle`·너겟 배치의 Factory/HP/지역/가상 효과와 보상·영역·승천 본체는 아직 이 상태를 소비하지 않는다. 제품 자동 설치와 Session 대여도 후속이다.
