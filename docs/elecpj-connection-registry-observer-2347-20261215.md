# E2347 — 연결 Registry 독립 관측 준비

EL-9-04에서 현재 연결 22칸·버퍼 22칸·pending 32칸과 개수·동기화 token을 관측한다. 각 연결 token의 NULL·미등록·생존과 실제 노드 flags·sender·수신/heartbeat DWORD·깊이·지연/큐 존재·주소 20BYTE를 읽는다. `Cleanup`·`Owns`·`Node` 조회만 사용하고 소켓·시각·난수·송수신 callback을 호출하지 않는다. 연결과 버퍼가 공유하는 발급기의 토큰 번호는 보존하면서 양쪽의 NULL과 칸 사이 별칭 관계를 비교한다.

버퍼 원문과 지연 큐의 내용은 현재 관측 범위 밖이므로 비어 있지 않으면 비교 결과에 미해결로 남긴다. 전송 장치·callback·표에서 참조되지 않는 노드도 관측하지 않는다. 따라서 이 결과만으로 Registry 전체 수명이나 실제 소켓이 같다고 판정하지 않는다. 주소와 시각 필드는 임의로 지우지 않는다.

창 없는 독립 C++ 초기·명시 입력 두 원문은 4,918바이트, SHA-256 `8a3294868cfe942d7b8c272c415d4a40a49e0bc7d6434b1fc4fdc635b73a02b4`다. 파일별 원천·EXE·링크 라이브러리 해시는 fixture JSON에 기록한다. C++ Release 빌드, 독립 C++와 JS 원문, 손상·토큰 재번호/별칭·미해결 구별과 E2346 연관 검사는 Node26/22 각7/7 통과했다. Electron lint·대응표·공유 경계도 통과했다.

`cmake -S elecpj/tools/observed-connection-registry-oracle -B extracted/e2347-registry-build -A x64` 및 `cmake --build extracted/e2347-registry-build --config Release`로 빌드한다. `node elecpj/tools/connection-registry-oracle.mjs EXE 새TSV`는 기존 파일을 덮어쓰지 않는다. 이는 합성 입력의 독립 관측 검증이며 실제 LAN 수집이 아니다. 같은 요청 결합·State 동기화 연결 관계, 버퍼/큐 원문과 복구, 세 창 입력 대조 및 EL-9-04 전체는 남았다. 제품과 공유 웹 소스는 바꾸지 않았다.
