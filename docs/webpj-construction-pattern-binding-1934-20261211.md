# Native 건설 패턴의 장기 전역 결합 — E1934

`bindClientConstructionPatterns`와 `ClientConstructionBodyOwner`는 실제 같은 Native 저장소·Client 게임 전역만 결합한다. 네 건설 상태(요청·확정·정리·배치)는 퍼즐 조각, 다리, 섬, 받침, 썬더·아이스 캐논, 크로스보우, 윈드 배리어의 현재 TYPE 여덟 개를 decoder 선택 시 같은 장기 owner에서 읽는다. 요청의 편집 모드·로컬 Player·밀어내기 마스크·섬/받침과 정리의 다리 TYPE도 각각 현재 저장소·게임에서 읽는다. 이미 결합한 상태에 다른 저장소·게임을 연결하는 일은 거부하며 동일 owner는 재결합할 수 있다.

실제 10.78 자산·Native 저장소에서 World와 Player를 만들지 않은 채 현재 TYPE과 편집/Player/마스크 변경, 일반 reset 뒤 유지, 같은 owner 재결합 및 다른 저장소 거부를 검사했다. Node 26·22 관련 검사 각 21/21, C++ `ConstructionOwner_StateReadsLongRolesBeforeAnySession` 1/1 통과.

이번 결합은 전체 `ClientConstructionGlobals::Bind`가 아니다. boss/server, 배치·통지·간헐천의 나머지 전역, 현재 Runtime 약한 대여/pin과 제품 Client 진입 경로는 남는다. 현재 제품 실행 경로에는 아직 이 장기 건설 owner가 연결되지 않았다.

웹·Electron lint/build, 양쪽 대응표·공유 경계가 통과했다. 제품 경로 미연결로 웹 번들은 6,096,075바이트, Electron 번들은 7,554,275바이트로 유지됐다.
Electron 전체 회귀 3,206/3,206, 실패·취소·skip·todo 각 0, 539,987.075ms.
웹 Node 26 전체 회귀 7,306/7,306, 실패·취소·skip·todo 각 0, 478,856.4367ms.
