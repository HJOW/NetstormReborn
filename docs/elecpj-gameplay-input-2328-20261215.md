# E2328 — 같은 응답의 Gameplay 수집·보존 연결

E2326의 Gameplay 관측을 실제 수집기·패커·JS 입력 판독기에 연결했다. 기본 꺼짐 `--gameplay-globals`를 선택하면 기존 `--client-globals`도 필요하다. 세 역할의 begin/settled 여섯 요청마다 별도 `.gameplay.tsv.gz`를 만들고 원문 BYTE 수/SHA-256을 result에 보존한다. 패커는 실제 MCP 응답을 Session+Client전역/사건+Gameplay 순서로 다시 합쳐 원문과 대조한 뒤에만 신규 fixture를 쓴다. JS는 압축 파일·원문·동일 요청 결합 해시와 명시 선언을 모두 확인한다. 기존 실행에는 `gameplayGlobals=null`을 반환하며 다른 실행의 값을 합성하지 않는다.

E2326 CMake 조립의 오류도 고쳤다. Session 사건을 켰을 때 Gameplay가 `sessionEvent` 앞에 들어갔었다. 이제 사건을 포함한 기존 Client전역 뒤 Gameplay를 덧붙인다. 사건 켬 결합 빌드는 통과했고 생성된 실제 분배기의 순서를 직접 확인했다. 사건 끔 구성도 configure하여 같은 최종 순서를 확인했다.

Python 엄격 파서는 JS와 같은 행 순서/폭/판번호·개행·원시 비트 범위를 검사한다. 창 없는 collector 시험은 생성자·실행·화면 관측을 부르지 않고 하나의 명시 합성 MCP 응답을 세 원문으로 분리해 바이트까지 대조한다. 패커 왕복 시험도 명시 합성 봉투를 새 extracted 임시 폴더에 만들며 실행본 봉투에는 `synthetic packer envelope, never executed`라고 적힌 바이트만 넣는다. 이것을 게임 실행·실제 LAN 관측으로 취급하지 않는다. 여섯 응답의 결합/해시와 순서 손상 거부를 검증하고 임시 파일을 정리한다. 실제 fixture는 수정하지 않는다.

Node26/22 집중·연관 각20/20(신규 Node2개 안의 Python3개 포함), 대응표/경계13/13, Electron lint, Python py_compile, 사건 켬 검사 실행본 빌드·사건 끔 configure가 통과했다. 소스 고정 정기 회귀는 다음 단위로 수행한다. 제품 JS/번들은 변경하지 않았다.

EL-9-02는 아직 완료가 아니다. Gameplay 하위 owner와 EL-9-03~05에 필요한 관측을 먼저 준비해 새 C++ 실제 수집 한 번으로 묶는다. 해당 실제 요청의 `--gameplay-globals` 선택은 이때 사용한다. 같은 입력 JS 재생의 전역 비교를 관측기/보존 경로의 합성 시험으로 대신하지 않는다.
