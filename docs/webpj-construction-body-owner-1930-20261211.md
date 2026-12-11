# Native 장기 건설 본체 단일 소유 — E1930

`ClientConstructionBodyOwner`는 실제 같은 Native 저장소와 Client 게임 전역, 동일 backing의 SP·Player·옵션을 확인하고 `RawCampaignConstructionBindings`를 최초 구성 성공 뒤 한 번 공개한다. 구성 실패는 본체를 공개하지 않으며 같은 backing으로 재시도할 수 있다. 기존 본체 조회와 같은 owner 재결합은 같은 객체를 돌려주고 다른 owner를 거부한다.

실제 10.78 자산과 Native 저장소에서 World·Player 할당 전 구성, Player 조회·Pool 변경 없음, World 반납 후 같은 본체의 받침 9개와 0x3f 통지를 검사했다. C++ `ConstructionOwner_LongBodyBeforeWorldAndPlayerAllocation`도 대조했다. Node 26·22의 관련 검사 각각 6/6과 C++ 1/1이 통과했다.

이 단계의 상태·Bounds·효과는 호출자가 제공한다. C++ 장기 전역과 현재 장치/Runtime 대여의 결선 및 제품 Client로의 연결은 아직 구현하지 않았으며 후속 i3a2b3에서 진행한다. 현재 제품 실행 경로는 이 클래스를 사용하지 않는다.

웹·Electron lint와 빌드, 웹·Electron 대응표, 공유 경계 검사가 통과했다. 현재 제품에서 새 모듈을 참조하지 않으므로 웹 번들은 6,094,851바이트로 유지됐다.
웹 Node 26 전체 회귀 7,301/7,301, 실패·취소·skip·todo 각 0, 499,544.4364ms.
