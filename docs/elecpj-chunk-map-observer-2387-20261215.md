# 표면 청크 지도 독립 관측 — WB E2387

C++ `RawSurfaceStorage.chunks`의 `ChunkMap`은 mode DWORD와 현재 폭·높이 및 고정된 256개의 12BYTE 칸을 보유한다. 현재 범위 밖의 칸도 이후 Reset에서 보존될 수 있으므로 전체 물리 순서를 관측한다. 각 칸의 섬 BYTE·side BYTE·여섯 기록 BYTE와 signed 순번을 빠짐없이 출력한다.

관측기는 저장소를 바꾸지 않고 같은 실제 C++/JS 소유자를 읽는다. 창 없는 C++ 프로브에서 기본 상태와 모든 칸에 명시 값을 넣은 독립 상태를 수집해 JavaScript 실제 `ChunkMap`과 비교한다. 파일은 합성 입력의 독립 C++ 관측이며 실제 LAN 장면이 아니다. 크기 밖 꼬리·BYTE·signed 경계와 손상 행도 검사한다.

별도 Release 빌드와 자료 생성 뒤 Node26·22의 집중 및 표면 목록 관련 검사 각 4/4, Electron lint·대응표·경계가 통과했다. `core.autocrlf=true` 임시 체크아웃에서 TSV와 JSON의 원문 SHA-256이 각각 같았다. TSV SHA-256은 `aa52c82c6245d3e7bd91ee28e5eff628304bf522c5227257179d37be23400473`이다.

같은 MCP 요청 결선·수집·재생과 실제 LAN 자료 대조, 나머지 표면·건설 전역은 아직 남았다. 이 독립 자료의 성공을 EL-9-03 전체 완료로 간주하지 않는다.
