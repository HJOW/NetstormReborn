# Electron Fort manager·현재 파일 장치 — WB04-E1534

EL-8b2c에서 `NewFortManagerDevices.cpp`(대조 커밋 `a328ac1f977f47e9e983c34813466755a0491f04`)를 `src/editor/new-fort-manager-devices.js`로 옮겼다. `EditorFortFileDevices.cpp`(`ece89fffe518e69e3740fc70fb8a01ef4f41d96d`)는 `src/editor/editor-fort-file-devices.js`와 주 프로세스 EditorFiles로 적응했다. 앞서 검증한 RawNewFort 부모를 실제 공유 Template 저장소와 보호 파일 장치에 연결한다. 실제 편집 Session/IPC 연결은 후속이다.

원문처럼 진입 시 Clear를 추가하지 않는다. 같은20BYTE 헤더의 기존 manager 진단과 두 필드 쓰기 뒤 파일 존재를 조회한다. 기존 작업본이면 임시 manager 생성·실제 가상 이름·같은 작업 namespace 삭제·소멸/해제 후 최종 manager를 공개하고35개 섹션을 초기화한다. 파일 부재이면 디스크에 빈 Fort를 만들거나 부모 폴더를 만들지 않는다. 기존 header의 이웃 DWORD와 공유 직렬화 전역/이름표 수명을 보존한다. 보호 경로 오류와 진단 중단 이전의 원문 prefix는 그대로 남긴다.

실제 한글/공백 경로는 UTF-8로 인코딩해 C++ std::string의 BYTE 의미를 공유 Template manager에 보존한다. 물리 파일 삭제 전에 같은 manager 이름 뷰를 UTF-8로 풀어 EditorFiles에 전달한다. `decodeEditorManagerName`은 이 원본 BYTE 이름 전용이며 일반 UI 문자열에 적용하지 않는다. 원본 manager의256BYTE 이름 필드 한계는 공유 생성자가 검사한다.

현재 파일 장치는 빈 이름 진단/같은 고정 키 선택 뒤 현재 이름을 다시 읽고 실제 GameData의 Config.PathSpec을 사용한다. C++ BaseFile과 같은 ASCII 경로 정규화로 게임의 선행 역슬래시와 실제 절대 경로를 구분한다. 경로 조회만으로 디렉터리/장부를 만들지 않고 명시 준비만 이관/복사를 수행한다. 수정한 작업본·mtime과 완료 삭제를 보존하며 일반 읽기는 원본으로 fallback하지 않는다. 실제 Template LoadFile에는 UTF-8 BYTE 경로와 같은 읽기/권한 장치를 전달한다. valid는 현재 header의 첫 DWORD 비영만 검사한다.

주 프로세스 `existsReadable`은 실제 rb 열기 결과5/0과 자기 fd 반납을 수행하고 권한 실패이면 기존 파일을 삭제하지 않는다. `tryRead`는 파일 부재/권한 실패만 null로 바꾸며 보호 경로·다른 I/O 오류는 전파한다. Config readOnlyForts와 실제 파일 권한을 구분하고 실패한 stat의 원문 진단 줄을 전달한다. Node 파일 장치/Unicode 경로·JS 문자열 scratch로 적응한 것으로 원본 CRT 파일명 고리·원시 주소 ABI의 일치는 주장하지 않는다. EditorFiles 대응표는 저장 권한/일반 writer가 남아 partial을 유지한다.

검사는 이번 실행만의 임시 source/work 루트를 만들고 절대 부모/leaf 접두 확인 후 그 루트만 정리한다. 신규 manager4건과 현재 파일 장치6건에서 실제35섹션/Terr19·stale header·직렬화 전역, 기존 절대/상대·한글 작업본, 보호/권한 실패와 원문 prefix, 실제 Config/한글 LoadFile·valid, 이관 완료 삭제·fd 반납·다른 I/O 오류를 확인했다. 읽기 장치는 원본 TEST01을 읽어 만든 검사 사본을 사용한다.

- Electron 최종115/115, 실패/취소/미실행0,41.101초. `elecpj/out/e1534-electron-tests-final.log`.
- Node22.23.5 최종 집중10/10, 실패0,2.536초. `elecpj/out/e1534-node22-focused-final.log`.
- Electron lint 통과. 공유 웹 소스/번들·제품 import 그래프는 변경하지 않았다.
- Node26.13.0 정기 전체 회귀 **7,092/7,092**, 실패/취소/미실행0,1,002.743초(실측1,003.767초). `elecpj/out/e1534-node26-full.log`·`e1534-node26-time.json`. 다음 전체 주기는 v26 E1538·v22 E1536이다.

초기 현재 파일 장치 시험에서 Buffer.slice가 기대 원본과 저장소를 공유해 기대 입력까지 바뀌는 검사 오류가 있었다. 편집 사본을 Buffer.from으로 분리한 뒤 원본 보존·mtime 검사가 통과했다. 제품 파일 동작의 실패로 집계하지 않는다. 분리 준비 중의 `e1535-*` 로그는 최종 E1534 검사에 통합됐고 위 최종 로그로 대체한다.
