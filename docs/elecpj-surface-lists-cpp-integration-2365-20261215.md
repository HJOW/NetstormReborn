# E2365 — 표면 목록·섬 C++ 같은 요청 결선

기준 커밋 `963dd817e`. 선택형 `LAN_SCENE_RECORD_SURFACE_LISTS`는 같은 MCP 응답의 Registry 뒤에 기존 Client 표면 소유자의 정적 SID 목록과 섬 원문을 덧붙인다. 선행 Registry 관측 없이 켠 구성은 거부한다. 목록이 연결된 다른 물리를 갖거나 표면 소유자가 없으면 오류로 중지하며 가짜 성공값을 만들지 않는다.

GameAux·Session 사건과 모든 선행 관측을 켠 Release 빌드가 통과했고 생성된 호출에서 State→Registry→표면 목록 순서를 확인했다. 실행본 SHA-256은 `868223649515c05629f5fb770157f667669495014ccd14a83e1b0ffa4acba637`다. 기본 OFF의 생성 MCP SHA-256은 `030ea133c4bffcfa540b516b383e4b2bdb2ece692a4f59635b8242cf031edb49`로 E2358과 같다. 선행 옵션 누락 거부, Electron lint·대응표·공유 경계도 통과했다. 로그는 `extracted/e2365-configure.log`, `e2365-build.log`, `e2365-invalid.log`, `e2365-default.log`다.

수집·패킹·JS 판독·재생과 실제 LAN 대조는 미완료다. 기존 제품과 웹 소스는 변경하지 않았다.
