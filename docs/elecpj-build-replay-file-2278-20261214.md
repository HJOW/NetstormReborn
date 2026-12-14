# E2278 — 사용자 건설 기록의 고정 파일 장치

Electron 메인에 `BuildReplayFile`과 인수 없는 동기 IPC를 추가했다. 사용자 루트의 `Captures/BuildRecords/d`에서 `0.rec`부터 첫 빈 번호까지 확인하고 그 직전 파일만 읽는다. 0번이 없으면 파일을 만들지 않고 부재를 반환한다. 고정 부모의 링크·잘못된 종류와 선택 파일의 링크·특수 파일은 거부하며, 다른 파일 경로나 Node API는 renderer에 공개하지 않는다. preload는 최상위 신뢰 게임 문서에서만 고정 `loadLatest()`를 제공한다. 오류는 기존 로그 장치에 기록하고 호출자에게 전달한다.

C++은 선택한 파일을 Windows 텍스트 모드 `r`로 연다. 실제 MSVC 텍스트 FILE을 읽는 [관측 도구](../elecpj/tools/build-replay-text-probe.cpp)에서 CRLF·단독 CR·Ctrl-Z·NUL·상위 바이트 다섯 입력을 얻었고, [fixture](../elecpj/tests/fixtures/build-replay-text-cpp-20261214.json)의 바이트 전체와 같은 변환을 검사했다. 사용자 임시 루트에서 번호 공백·빈 파일·부재·잘못된 종류·I/O 오류, IPC 호출자/인수 거부와 실제 sandbox preload 응답을 검사했다. Windows 외 OS에서도 동일한 기록 바이트 계약을 사용한다.

Node26.13.0·Node22.23.5에서 관련 검사 각각 12/12, Electron lint·빌드·대응표·공유 경계가 통과했다. 새 파일은 패키징이 복사하는 `main/` 아래에 있다. 실제 게임 창과 기존 사용자 기록은 읽거나 수정하지 않았다. 아직 이 파일 장치를 제품 재생 입력에 연결하지 않았으며, 열린 FILE을 원문처럼 부착 완료까지 유지하지 않고 파일 바이트를 읽은 즉시 닫는다. Ctrl+F7, 실제 Session 송신·라벨 선택과 C++ 기록 재생 교차 검증이 남는다.
