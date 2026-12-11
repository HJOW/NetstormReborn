# 장기 건설 Client 장치 결합·반납 — E1931

`ClientConstructionDevices`는 같은 Native 저장소를 확인하고 필수 Client 장치 일곱 개의 함수 사본을 한 번에 결합한다. 누락된 장치는 이전 집합을 바꾸기 전에 거부한다. 건설 본체는 호출 때마다 현재 장치를 선택하므로 호출 중 교체·반납해도 이미 선택한 함수가 반환하거나 던지는 원래 결과는 보존되고 다음 호출은 새 장치를 고르거나 반납 오류를 낸다. 반납 뒤 인자를 주는 `body`는 거부하고 이미 만들어진 본체의 `currentBody`는 그대로 조회한다.

실제 10.78 자산·Native 저장소·World 없는 건설 본체로 설정 조회 중 교체, 예외와 함수 사본 유지, 불완전한 재결합 거부, 반납 후 호출/본체 재선택 거부, 재결합을 확인했다. Node 26·22 관련 검사 각각 7/7, C++ `ConstructionOwner_ClientDevicesKeepSelectedCallAndDoNotFallbackAfterRelease` 1/1 통과.

상태·Bounds와 Runtime 효과의 장기 결선, 약한 Runtime 대여·pin 및 실제 제품 진입은 아직 미완료다. 제품 실행 경로는 새 장치 owner를 아직 사용하지 않는다.

웹·Electron lint와 빌드, 양쪽 대응표 및 공유 경계 검사가 통과했다. 제품 미연결로 웹 번들은 6,094,851바이트를 유지했다.
Electron 전체 회귀 3,206/3,206, 실패·취소·skip·todo 각 0, 525,713.6191ms.
웹 Node 22 전체 회귀 7,302/7,302, 실패·취소·skip·todo 각 0, 626,619.0817ms.
