# E2273 — 건설 기록 재생의 장기 TYPE

C++ `RawGameAuxState`는 건설 기록 프로세스 TYPE을 Client 수명으로 보유하고 `StartLatestBuildReplay`가 파일 판독 뒤 현재 값을 읽는다. JavaScript의 장기 전역에 이 필드가 없어 E2267에서는 C++ 관측값 49만 기록하고 JavaScript와 대조하지 못했다.

`GameAuxState`에 별도 `buildReplayProcessType`을 추가했다. 기본 49는 원본 10.78 PE의 `00541134`를 읽기 전용으로 대조했으며, 일반 월드 reset 뒤 변경값 유지와 Client 간 독립성을 검사했다. E2267의 기록 형식에서는 이 값이 기존 103필드가 아닌 별도 소유자 행에 있으므로 기존 fixture의 폭과 순서는 바꾸지 않고 별도 비교한다.

세 실제 C++ Client의 E2267 입력을 재생한 시작·안정화 여섯 시점에서 TYPE과 기존 대응 전역·Session이 일치했다. 원본 PE 및 GameAux 검사 16/16, C++ 관측 파서 검사 10/10, 같은 입력 재생 1/1, 양쪽 lint·빌드, 웹 번들 최신성/배포 분리 3/3과 양쪽 대응표·공유 경계가 통과했다. 이 값의 일치는 건설 기록 파일 판독이나 실제 재생 프로세스가 구현됐다는 뜻이 아니다. 그 경로와 별도 Session 사건·수입 실제 스택 입력은 남는다.
