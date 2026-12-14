# E2275 — 건설 기록 바이트 판독

C++ `RawBuildReplay.cpp`의 `ReadBuildReplay`에 대응해 `readBuildReplay(bytes, state, hooks)`를 구현했다. 파일 바이트에서 이름과 좌표·canon·회전·지연을 순서대로 읽고, 완전한 행만 count에 넣는다. 불완전한 행은 그 전까지 쓴 필드를 유지한다. 200행 뒤에는 실제 진단을 호출하고 EOF를 검사하며, 배열 밖 입력은 호스트 범위 오류로 구분한다. 정상 판독 뒤 current·count·시각을 C++ 순서로 쓰고 진단·시계 예외가 나면 선행 쓰기를 유지한다. 숫자는 원문 필드 폭과 float 단정도 반올림을 보존한다.

`elecpj/tools/build-replay-reader-oracle`은 제품 C++ 본문을 직접 컴파일해 별도 임시 FILE과 초기 `a5` 물리에서 관측한다. 정상·부분 행·긴 이름·EOF·200행/초과·지수/16진수·NaN/무한대·단정도 중간값/한계·큰 정수 등 28개 입력에서 전체 200행의 SHA-256과 current/count/이전 시각·진단/시계 호출·실패 결과를 대조했다. 관측 파일은 [fixture](../elecpj/tests/fixtures/build-replay-reader-cpp-20261214.json)이고 C++ 본문/관측 코드의 줄바꿈 정규화 SHA-256을 함께 저장한다. 관측 원문 TSV는 Git 제외 `extracted/e2275-build-replay-cpp.tsv`다. 진단과 시계 예외에 대한 별도 검사도 수행했다.

Node26.13.0·Node22.23.5에서 관련 검사 각각 20/20, 양쪽 lint·제품 빌드, 웹 번들 최신성/배포 분리 3/3, 양쪽 대응표·Electron 공유 경계가 통과했다. 실행 중인 게임이나 원본 파일을 변경하지 않았다. 이 판독 함수는 아직 제품 시작 경로에서 호출하지 않으며, 최신 `.rec` 선택·텍스트 파일 읽기·Client의 현재 context 공개와 ProcessForm 부착·F7 입력·실제 기록 재생은 남는다. C++ 관측은 Windows CRT의 위 사례에 대한 것이며 모든 가능한 입력과 다른 OS의 C 런타임 동등성을 입증하지 않는다.
