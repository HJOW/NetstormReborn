# E2356 — Registry 미등록 연결 물리 판정

기준 커밋 `c0891750d`. `RawConnectionRegistry::Node`는 실제 등록표에 없는 토큰의 노드를 조회하지 못한다. 두 관측의 NULL·토큰 별칭·생존 상태가 같더라도 미등록 노드의 이전 물리나 수명은 관측되지 않는다. Registry 비교기는 각 미등록 transceiver·pending·동기화 노드를 `unregistered-connection` 미해결로 기록하며 원래 차이·별칭 비교와 버퍼·지연 큐 미해결은 유지한다.

독립 C++ fixture의 실제 미등록 행으로 물리 미해결을 확인했고 Registry·LocalState 집중 및 관련 검사는 Node26·22 각 9/9 통과했다. Electron lint·대응표 228행·공유 경계 56파일도 통과했다. 이 판정은 게임 제품 동작 변경이 아니며 실제 같은 요청 결합·LAN 재생, 누락 버퍼와 지연 큐 내용을 대조한 것은 아니다. 결합 비교 초안의 동기화 미등록 중복 표기는 결합 단위에서 정리해야 한다.
