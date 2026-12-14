# E2246 — 같은 요청의 Session·Client 지형/SP 관측 준비

Session 밖 장기 전역 대조(b9c)의 첫 세부 단위다. 기존 Session 원문 뒤에 판번호1 Client 전역 TSV를 붙이는 검사 전용 MCP 도구 netstorm_session_with_globals를 추가했다. 한 요청의 입력 직전 위치에서 두 저장소를 읽으므로 별도 요청 사이의 프레임 진행을 같은 관측으로 취급하지 않는다. 기존 netstorm_session_dump는 유지한다.

## 관측 범위

- TerrainStamp: 현재 island/edge/fringe TYPE, noRegion, fringePrefixFlags, variants의 미생성 여부와 생성 후99개 signed DWORD.
- TerrainBitmap: initialized DWORD, fringe TYPE, classified255BYTE.
- SP: 초기화 여부, 현재 offset, 실제 추적 offset, 첫 배열 존재 여부, 순열32 signed WORD, 물리32×9 DWORD 전체.

포인터 자체는 출력하지 않고 첫 배열의 NULL 여부만 출력한다. SP 잡음 비트도 생략하지 않는다. 실제 할당 입력이 관측되지 않은 이전 실행과 물리 SP가 같다고 주장하지 않는다. GAME_AUX·다른 장기 전역 전체나 다른 시작 상태까지 관측한 것은 아니다.

## 구현과 순수 조회

lan-scene-oracle의 생성 MCP 사본과 별도 observed-client-globals.cpp만 연결했다. 제품 cpppj 소스·원본 자료는 변경하지 않았다. 지형 접근자는 이미 존재하는 Client 소유자를 반환한다. SP는 Get/Initialize 대신 Initialized/Offset/TrackingOffsetCurrent/FirstPoolCurrent/Permutation/Pools만 호출한다. 시각·난수 호출이 없다.

JS 검사 도구 cpp-client-globals.mjs는 같은 실제 ClientGameplayGlobals와 ScrambledSpStore를 읽고 동일 TSV를 만든다. 파서는 판번호, 행 순서, 고정 폭, 정수 범위, NULL/99원소 상태를 검사하며 원소를 해시로 대체하거나 비교에서 제외하지 않는다.

## 검증

- MSVC19.52 / Visual Studio18 2026 Release 관측기 빌드 성공. 패킷·시각·프레임·CRT·State 할당·소켓 관측을 모두 켠 조합이다.
- Node26 집중2/2 및 지형 프레임·간헐천/거주 구역 관련 포함7/7(602.9854ms).
- Node22 관련7/7(866.8843ms). 실패/취소/skip/todo0.
- 실제 JS owner의 미초기화 조회는 시각·할당을 호출하면 즉시 실패하도록 검사했고, 반복 조회 후 미초기화·난수 상태 보존을 확인했다.
- 생성된99/255/288원소와 순열 전체의 보존, 반환 배열 수정 뒤 원본 불변, 손상된 폭·범위·bool·캐시 길이 거부를 확인했다.
- Electron lint, 대응표228행, 공유 경계56파일/직접 throw28곳·15파일, diff 공백 검사 통과.

이번 단위에서는 게임 창을 실행하지 않았다. 빌드 경로는 extracted/e2246-client-globals-vs18/Release/Netstorm.exe다. 다음 단위는 새 실제 C++ 세 창의 같은 입력·시각·IO와 원자적 지형/SP 관측을 함께 수집해 독립 fixture로 보존하는 일이다. 기존 E2238 자료에 다른 실행의 전역을 덧붙이지 않는다.
