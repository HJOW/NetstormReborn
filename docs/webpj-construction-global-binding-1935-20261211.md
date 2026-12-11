# Native 건설의 장기 Client 전역 결합 — E1935

`bindClientConstructionGlobals`는 실제 같은 Native 저장소와 Client의 권한·서버·로컬 Player·PlayerKnown·충전 차단·다리/받침/너겟·다이스/사제·전체 Deck·공유 건설 이력·간헐천 TYPE/수량·Canon 진단을 건설 상태에 연결한다. 변경된 현재 값을 소비 시 읽으며 다른 저장소로 재결합하지 않는다. 명령 상태의 독립 필드 쓰기는 공유 전역을 덮어쓰지 않는다. 패턴과 요청 전역은 앞선 E1934 결합을 그대로 사용한다.

실제 같은 Native 저장소에서 전역 변경, 네 decoder의 동일 진단 객체, 카메라 이력, 반납 없는 World/Player 상태와 잘못된 재결합을 검사했다. 최초 실제 받침 확정에서는 Native 저장소가 CanonDecoder의 `checking()` 계약과 다르게 숫자를 제공해 TypeError가 발생했다. 저장소의 장기 진단을 현재 checking을 반환하는 함수로 고치고 실제 CanonDecoder의 금 간 프레임 진단·checking 재결합과 World 반납 뒤 실제 확정을 다시 검증했다.

Node 26·22의 Native 저장소·건설·Canon·세션 상태 검사 각 44/44, C++ 장기 owner 검사 2/2 통과. 기록기, 실제 PlayerBounds의 장기 상태/옵션 조립, 장기 배치 파이프라인·Runtime 대여 및 제품 진입은 아직 남는다.

웹·Electron lint/build, 양쪽 대응표·공유 경계 통과. 웹 번들 6,096,005바이트, Electron 번들 7,554,205바이트.
Electron 전투 옵션·캠페인 전송 관련 검사 42/42 통과.
커밋 대상 웹 번들의 소스 일치 검사 1/1 통과.
