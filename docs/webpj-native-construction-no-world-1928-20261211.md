# World 없는 Native 건설 본체 확인 — E1928

실제 10.78 자산과 Native `RawSurfaceStorage`, 제품의 공통 후처리 장치, 실제 Client SP·미할당 Player 소유자를 사용해 `RawCampaignConstructionBindings`를 World보다 먼저 구성했다. 구성은 풀 바이트·대여 세대·Player base를 바꾸지 않고 Player 조회도 하지 않았다. 수량 0인 간헐천 요청도 현재 난수와 Player 미할당 상태를 유지했다.

그 후 같은 저장소로 짧은 World를 만들고 반납했다. 반납한 World의 생성·Pop·삭제는 호출되면 실패하도록 하여 우회를 검출했다. 동일한 건설 본체에서 원본과 같은 noIsland 확정을 실행해 실제 0x3f 통지와 9개 서버 SID를 만들었고, 각 SID의 타입·생존 상태·실제 hash/spot 등록을 확인했다. 패킷·건설 상태·저장소와 몸체는 같은 인스턴스이며 Player 조회는 끝까지 0회였다.

첫 시도는 기존 저장소 검사에서 사용하지 않던 AI 후처리 경계가 금지되어 실패했다. 그 경계를 성공 대역으로 바꾸지 않고 `buildProductNativeClientDevices`의 실제 공통 후처리를 연결해 다시 통과했다. 이 장면의 실제 받침 owner 0은 제품 AI 관문의 조기 반환을 선택한다.

## 검증과 남은 범위

- C++ `ConstructionOwner_LongBodyBeforeWorldAndPlayerAllocation` 1/1, Node 26 Native 저장소·건설 바인딩 16/16, Node 22 Native 저장소 3/3 통과. 9개 받침·45바이트 통지의 검증 항목은 기존 C++ 보호 건설 검사와 같은 관계다.
- 웹 lint와 Electron Node 26 전체 3,206/3,206, 실패·취소·건너뜀·todo 0, 517,424ms 통과(`webpj/extracted/elecpj-e1928-full.log`, Git 제외).
- 이 검사는 실제 `RawCampaignConstructionBindings`의 World 없는 수명과 전송/배치이지만 C++ `ClientConstructionGlobals::Body`·`BindBacking`에 해당하는 장기 소유자의 정체성·재사용 결선은 아직 구현하지 않았다. i3a2b2b2b에서 그 부분과 제품 전역·장치 연결을 이어간다.
