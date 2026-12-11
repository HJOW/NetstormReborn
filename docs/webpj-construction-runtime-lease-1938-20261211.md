# Native 건설 Runtime 약한 대여 — E1938

`ClientConstructionRuntime`은 실제 Native 저장소에 속한 현재 Runtime을 약하게 등록한다. 같은 객체의 재결합은 허용하고 다른 현재 객체는 거부한다. 각 전달 함수는 호출 위치에서 현재 객체, 선택 함수와 선택적 전체 Runtime pin을 유지하며, 정상·예외 종료 때 발급된 pin을 반납한다. JS에서는 명시 반납 핸들로 GC 시점과 무관하게 수명을 끝낸다. 호출 중 반납하더라도 그 호출이 끝날 때까지 다른 Runtime 재결합은 거부한다.

실제 Native 저장소와 실제 `createRuntimePin`을 이용해 미연결 거부, 동일/다른 객체 재결합, 선택 중 반납·원래 예외 전파·pin 반납, 다음 객체 선택, 누락된 효과 거부, pin 반납 오류 시 대여 기록 정리를 확인했다. Node 26·22 관련 검사 각 13/13, C++ `ConstructionOwner_LongBodyWeakRuntimePinsSelectedEffectAndRebinds` 1/1 통과.

이번 단계는 독립 대여 경계다. 아직 장기 건설 본체의 큰 효과나 제품 Session에 이 경계를 연결하지 않았으며 실제 원본 배치 파이프라인과 함께 후속으로 구현한다.

웹·Electron lint/build, 양쪽 대응표·공유 경계 통과. 제품 미연결로 웹 번들은 6,096,005바이트, Electron 번들은 7,554,205바이트를 유지했다.
웹 Node 26 전체 회귀 7,311/7,311, 실패·취소·skip·todo 각 0, 423,508.3315ms.
