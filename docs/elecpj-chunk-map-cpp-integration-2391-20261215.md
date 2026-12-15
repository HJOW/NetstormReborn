# 청크 지도 C++ 같은 요청 결선 — WB E2391

E2387의 읽기 전용 청크 관측기를 선택형 `LAN_SCENE_RECORD_CHUNK_MAP`으로 검사 실행본에 연결했다. 같은 실제 Client 표면 소유자의 목록·섬 원문 뒤에 `surface->chunks`의 mode·치수·고정 256칸을 붙이며, 선행 표면 목록 관측이 없으면 구성을 거부한다. 기본값은 꺼짐이다.

기본 OFF의 생성 MCP SHA-256은 기존 `030ea133c4bffcfa540b516b383e4b2bdb2ece692a4f59635b8242cf031edb49`과 같고 선행 옵션 누락은 의도한 오류로 거부된다. 모든 선행 관측을 켠 Release 빌드와 Electron lint·대응표·경계를 검증했다.

청크 자료의 수집·패킹·판독·재생과 실제 LAN 비교는 아직이다. 빌드만으로 EL-9-03 전체를 완료하지 않는다.

검사 실행본 SHA-256은 `16546b37e62e7f3207ea76db3fb7a4f17d2b370b29d28224bbc375c01a9623ac`이며 로그는 `extracted/e2391-configure.log`, `extracted/e2391-build.log`, `extracted/e2391-default.log`, `extracted/e2391-invalid.log`다.
