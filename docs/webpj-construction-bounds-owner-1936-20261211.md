# Native 장기 PlayerBounds 결합 — E1936

`ClientConstructionBodyOwner`는 외부에서 만들어 전달받은 Bounds 대신 같은 Native 저장소·Client가 소유한 모드, 미션, 전투 옵션 BYTE 6, 퍼즐 조각 TYPE, Player 방향표 및 Canon 진단을 현재 읽기 뷰로 직접 구성한다. 옵션과 각 값은 조회 시 선택하며 World와 Player를 만들지 않는다. 다른 Client의 저장소는 거부한다.

실제 Native 저장소의 장기 본체에서 mapSize 0→3과 방향 2→4에 따라 원본 3×3 배치 결과가 바뀌는 것을 확인했다. 미션 전환 후 현재 TYPE 188은 물리 범위 오류로 거부하고 같은 본체와 미할당 Player를 유지한다. Node 26·22 관련 검사 각 18/18, PlayerBounds 보호 원본 439행과 C++ 장기 본체 1/1 통과.

기록기 owner 및 Runtime 약한 대여/배치 파이프라인과 제품 경로 결선은 아직 남는다.

웹·Electron lint/build, 양쪽 대응표·공유 경계 통과. 제품 미연결로 웹 번들은 6,096,005바이트, Electron 번들은 7,554,205바이트를 유지했다.
Electron 전투 옵션 관련 검사 34/34 통과.
커밋 대상 웹 번들의 소스 일치 검사 1/1 통과.
