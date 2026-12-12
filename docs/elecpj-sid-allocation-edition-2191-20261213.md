# SID 소진 진단의 판본 경계 판정 (E2191)

`EL-9e1c3b3b2b3c`가 10.78 제품의 미연결로 추적한 객체 덤프와 `BridgesKilled` 안내는 C++의 **CD 10.72 전용** 경로다. 10.78 복원 대상에 이 동작을 추가하면 원본과 다른 부작용이 생기므로, 현행 Electron의 필수 잔여에서는 제외한다. CD 복원을 재개할 때 해당 콜백과 객체 덤프 구현을 별도로 이식해야 한다.

- C++ `cpppj/src/o/SidPool.cpp:64`는 `Cd1072`만 `AllocateCd`로 보낸다. PATCH 본문은 현재 boss 권한 아래 최대 50개 다리의 가상 삭제와 재할당을 수행하며 dump/tell을 호출하지 않는다. `dump()`는 CD 본문의 142행, `tell("BridgesKilled")`는 157행에만 있다.
- 공유 `webpj/www/core/sid-pool.js`는 50바이트 PATCH 슬롯과 `#allocatePatch`만 구현한다. 제품 장치의 `allocationDiagnostics.dump/tell`은 등록되지만 이 할당 본문에서 소비되지 않는다. 빈 dump와 명시적인 CD Tell 미지원은 이번에 기능을 구현했다고 주장하지 않으며 CD 후속으로 보존한다.
- `cpppj/src/client/ClientMain.cpp:566`의 공통 콜백 등록 자체를 PATCH 소비 증거로 삼았던 인계의 판정을 바로잡았다. `ClientDiagnostics.cpp:135`의 객체 덤프는 개발자 진단에서도 쓰는 별도 기능이며 PATCH SID 소진의 필수 동작과 합산하지 않는다.

기존 `webpj/tests/sid-allocation-recovery.test.mjs`는 원본 x86 관측 47행의 최대 50개 회수·부분 실패·현재 TYPE 재조회·전체 풀/삭제 기록 해시를 검증한다. 같은 시험의 실제 장기 Storage/World 가상 삭제·다음 World 대여와 `elecpj/tests/product-native-client-install.test.mjs`를 함께 재실행해 Node v26.13.0 및 v22.23.3 각각 12/12 통과했다(실패·취소·skip·todo 0). 새 성공 신호나 예측값을 주입하지 않았다.

제품 소스·번들·원본 파일 변경과 게임 창 실행은 없다. 같은 조건 C++ 전체 LAN 장면 대조는 아직 남아 있으며, 이 판본 감사로 그 검증을 대신하지 않는다.
