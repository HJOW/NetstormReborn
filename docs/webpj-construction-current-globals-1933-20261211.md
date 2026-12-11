# 건설 요청·정리의 현재 전역 선택 — E1933

`ConstructionRequestState`는 선택적인 실제 현재 편집 모드·로컬 Player·충돌 마스크·섬/받침 TYPE·패턴 조회기를 제공한다. 요청은 편집 관문에서 선택한 Player를 유지하고, MayPlace 뒤 패턴을 decoder에 한 번 선택하며, 후보 탐색과 밀어내기 효과 뒤에는 현재 충돌 마스크와 섬/받침 TYPE을 각각 다시 읽는다. 현재 섬 TYPE이 물리 범위를 벗어나면 C++과 같이 거부한다. 조회기가 없는 typed 경로는 기존 필드와 배열을 사용한다.

`ConstructionClearState`는 decoder 생성에서 현재 패턴을 선택하고 후보 탐색 뒤 현재 다리 TYPE으로 같은 방향 조각을 비교한다. 실제 Client 전역을 이 조회기들에 결선하는 것은 후속 작업이다.

C++ `ConstructionCurrent_RequestSelectsGlobalsAfterOriginalEffects`와 `ConstructionCurrent_ClearReadsBridgeAfterCandidateEffects` 각각 1/1. Node 26·22에서 요청·정리·캠페인 바인딩 26/26 통과, 보호 원본 관측 요청 816행·정리 420행을 포함한다.

웹·Electron lint/build와 양쪽 대응표·공유 경계 통과. Electron 캠페인 전송 관련 검사 8/8 통과. 웹 번들 6,096,075바이트, Electron 번들 7,554,275바이트.
커밋 대상 웹 번들의 소스 일치 검사 1/1 통과.
