# Native 장기 건설 본체의 Runtime 효과 — E1939

`ClientConstructionBodyOwner`는 소유자 설정, 요청의 밀어내기·취소, 확정 기준점, 통지의 운반/사제/건설 효과, 비용·취소 송신을 현재 `ClientConstructionRuntime`에서 각 호출마다 선택한다. 섬 존재는 Session 없이 같은 Native 섬 기록을 읽는다. 기록기와 장기 Client 장치는 기존 각 소유자에서 선택한다. 실제 장기 MayPlace 파이프라인은 아직 연결하지 않았다.

실제 자산·Native 저장소와 장기 본체에서 테스트용 MayPlace 경계를 지정해 요청의 밀어내기 선택, 호출 중 반납/다른 Runtime 거부, 실제 pin 반납, 원래 예외와 다음 대여 선택을 확인했다. 취소 몸체의 송신 선택과 반납 뒤 실패, 같은 저장소의 실제 가상 소유자 처리와 받침 확정도 확인했다. Node 26·22 관련 검사 각 27/27, C++ `ConstructionOwner_LongBodyWeakRuntimePinsSelectedEffectAndRebinds` 1/1 통과.

사용한 Runtime은 테스트가 구성한 효과 객체이며 실제 Session을 만들거나 빌린 증거가 아니다. 실제 Session 효과 등록·전체 Runtime pin/반납, 장기 MayPlace/배치 파이프라인과 제품 선행 guard는 후속 작업이다.

웹·Electron lint/build, 양쪽 대응표·공유 경계 통과. 제품 미연결로 웹 번들은 6,096,005바이트, Electron 번들은 7,554,205바이트를 유지했다.
웹 Node 22 전체 회귀 7,312/7,312, 실패·취소·skip·todo 각 0, 514,063.0258ms.
