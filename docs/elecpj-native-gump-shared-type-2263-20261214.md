# E2263 — Native 내용물 UI의 Gump TYPE 공유

C++ `RawCampaignSession.cpp`의 Native `contentGumpType`은 `RawSurfaceStorage::containedGumpType`과 같은 DWORD다. Player 내용물 통지와 contained 해제가 이 현재 값을 읽는다. JS의 Native Session은 대신 지역 기본값 3을 사용해 표면 저장소의 후속 변경을 보지 못했다. 실제 Native Session 검사에서 표면 값을 `0x12345678`로 바꾼 뒤 Session이 3을 반환하는 실패를 먼저 확인했다.

Native 전송 장치가 결합된 Session에서만 Gump TYPE의 읽기·쓰기를 같은 표면 저장소에 연결했다. 독립 typed Session은 기존 지역 값을 유지한다. 내용물 TYPE은 기존의 별도 finder 소유자를 그대로 사용하며, Session의 `contentUnpopEvent`와 표면의 `containedUiEvent`도 C++과 같이 별개로 둔다. 일반 게임에서 기본 TYPE은 그대로 3이다.

검사는 실제 Native 소유자의 양방향 DWORD 변경, finder 소유자, 이벤트의 독립성과 별도 typed Session의 지역 값 보존을 확인한다. 이 단위는 실제 전투·사제 조작이나 승리를 수행하지 않았다.

Node26·Node22 집중 검사 각각 24/24, E2261 실제 LAN 입력 재생 각각 1/1(54,740.3172/61,150.7031ms)이 통과했다. 양쪽 lint·제품 빌드·대응표·공유 경계와 웹 번들 일치/배포 분리 3/3도 통과했다. 웹 운영 번들은 6,141,249바이트이며 Electron 작업 트리 번들은 7,895,555바이트다.
