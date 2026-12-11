# Native 장기 건설 기록기 결합 — E1937

장기 건설 상태와 본체는 같은 실제 `ClientBuildReplayGlobals`의 playing DWORD와 호출마다 선택하는 현재 weak context를 사용한다. 다른 기록기 owner로 상태를 재결합하지 않으며 null 기록기도 명시적으로 보존한다. 비활성 playing에서는 현재 객체를 조회하지 않는다.

실제 Native 저장소·받침 확정에서 비활성 기록기, 상위 비트 playing, 서로 다른 현재 기록 객체의 라벨과 각각의 첫 SID, 반납된 context의 오류를 검사했다. 마지막 오류 전에 완료된 실제 송신·배치는 유지된다. Node 26·22의 Native 건설·기록기 검사 각 30/30과 C++ `ConstructionOwner_RetainsActualBackingAndReleasesWithoutCycles` 1/1 통과.

이 결합은 장기 건설 owner 단독 경로이며 제품 Client는 아직 이를 사용하지 않는다. 큰 Runtime 효과의 약한 대여·pin, 장기 배치 파이프라인 및 제품 선행 guard 결선은 남는다.

웹·Electron lint/build, 양쪽 대응표·공유 경계 통과. 제품 미연결로 웹 번들은 6,096,005바이트, Electron 번들은 7,554,205바이트를 유지했다.
Electron 전체 회귀 3,206/3,206, 실패·취소·skip·todo 각 0, 496,114.4599ms.
