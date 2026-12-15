# E2358 — 연결 Registry C++ 같은 요청 결선

기준 커밋 `da905ce4d`. 선택형 `LAN_SCENE_RECORD_CONNECTION_REGISTRY`를 켜면 기존 Gameplay·표면·LocalState 뒤에 실제 Client 연결 Registry 원문을 같은 MCP 응답에 덧붙인다. 현재 연결 owner가 없으면 오류로 종료하며 관측에서 성공값을 만들지 않는다. LocalState 선행 없이 켠 구성은 거부한다.

GameAux·Session 사건과 모든 선행 관측을 켠 Release 빌드가 통과했으며 생성 원문에서 공간→State→Registry 순서를 확인했다. 실행본 SHA-256은 `e88ee4b812b338044e900756bd5711f359e3f8af53a6e37ae7aa9f51704ab52c`다. 기본 OFF 생성 MCP SHA-256 `030ea133c4bffcfa540b516b383e4b2bdb2ece692a4f59635b8242cf031edb49`는 E2348과 같다. 선행 없는 구성 거부·Electron lint·대응표·경계 검사가 통과했다. 로그는 `extracted/e2358-configure.log`, `e2358-build.log`, `e2358-invalid.log`, `e2358-default.log`다.

수집기·패커·JS 판독·재생 결합과 실제 LAN 관측은 아직 없다. 버퍼와 지연 큐 원문, 미등록 노드의 물리도 관측하지 않았다. 기본 제품과 웹 소스는 바꾸지 않았다.
