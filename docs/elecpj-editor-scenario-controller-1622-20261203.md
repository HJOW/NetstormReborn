# 시나리오 편집 컨트롤러(E1622, EL-8e2)

## 구현과 범위

`cpppj/src/client/EditorScenarioController.cpp/.h`의 `68a9545e25b148e5d4910fe532c9ec4009be8702`를 `elecpj/src/editor/editor-scenario-controller.js`로 이식했다. E1573의 같은 `EditorScenarioFiles`와 E1621 모델을 사용한다. 현재 언어/English 선택·보류 문서·파일 identity를 소유하고 Page/Edit/Apply/Inherit/Save/Dirty/Map/Path를 제공한다. 실제 화면은 EL-8e3, Test Battle 값 확인은 e4 후속이다.

페이지0/1/2/3/10/11~18과 고정 일반·공통/owner AI·브리핑 필드 ID, 로컬 AI 행 비활성화·사제 배치 조회·저장 대상 안내를 보존했다. 미리보기는 실제 표시 부호화 문자24개에서 자르고 메뉴 제어 문자를 평문으로 바꾼다. 표시 불가 원문은 안내로 대체하되 문서는 보존한다.

입력 초기값은 실효값 대신 raw를 사용한다. 그대로 OK하면 동적 식/escape를 literal로 덮지 않는다. 변경한 값만 표시바이트 상한과 모델 검증을 거친다. 이름30·제목240·일반512·브리핑1000바이트(NUL 포함) 상한이며 기존 긴 입력은 자동 절단하지 않는다. AI 상속은 명시 빈 값으로 기록한다.

저장 장치의 정상 반환 뒤에만 모델 기준을 다시 잡는다. atomic 실패·동시 변경/삭제는 파일 정책에서 거부하며 보류 편집과 dirty를 보존한다. 신규/삭제 문서와 실제 현재 언어 override/English 대체도 같은 정책을 쓴다.

## 독립 C++ 대조와 사용법

`native-scenario-controller-oracle.cpp`는 기존 CPP Release 컨트롤러를 명시 메모리 파일 장치에 연결하는 창 없는 콘솔 도구다. 기대값은 계산하지 않는다. 모든 페이지/고정 필드 요청, 조작 뒤 dirty·현재 파일·쓰기 횟수, 정상/거부 결과와 최종 페이지/입력을 관측한다.

```powershell
cmake -S elecpj/tools/native-scenario-controller-oracle -B elecpj/out/e1622-native-controller -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1622-native-controller --config Release
node elecpj/tools/scenario-controller-oracle.mjs elecpj/out/e1622-native-controller/Release/scenario-controller-oracle.exe
```

직접 인자는 `입력복사본 또는 '-' 출력.tsv 동작.tsv 언어모드 owner`다. 동작 파일의 행은 `명령<TAB>필드번호<TAB>UTF-8값hex`다. apply/inherit/save, 명시 fail/external/erase/page를 지원하며 도구 안의 사용자 메모리 파일만 변경한다. 언어모드는 english/korean/fallback/archive/deleted다. 원본 파일은 읽기만 하며 입력 복사본·실행 파일·전체 TSV는 `elecpj/out/`에 둔다.

16흐름·11,236행에서 C++/JS가 일치했다. TEST01/Duel, 기본 신규 문서, CP1252/XOR/UTF-8, raw 식 무변경·상속·한글/브리핑·입력 상한/표시 불가, 현재 언어/English 대체·읽기 전용 입력, 삭제 명시 저장·atomic 실패/재시도·동시 변경/삭제를 포함한다. 모든 페이지·입력과 저장 바이트를 비교하며 거부 예외만 메시지 대신 거부 여부로 정규화했다. 원래 C++ 오류 행도 fixture에 기록했다.

`tests/fixtures/editor-scenario-controller-cpp.json`의 SHA-256은 `7552ae32136f42a84fdff8677ad21e1c6b723e6dd0ee3a655b806579329d4a25`다. Native 실행 파일 없이 일반 Node 회귀에서 같은 관측 해시를 재검사한다. 최초 도구 빌드의 `ifstream` 선언을 함수로 읽는 C++ 구문 오류는 brace 초기화로 교정했고 재빌드가 성공했다.

## 검사

집중3/3(1.321초)은 고정 C++16흐름과 페이지/원시값·명령 관문·저장 실패 재시도/재열기를 확인했다. lint·제품/호스트 빌드(42.990초/5.906초)·대응표210행(todo147/port38/partial3)·웹 경계57파일/직접throw29곳·15파일과 Electron 전체385/385(267.928초, `elecpj/out/e1622-tests-full.log`)를 통과했다. 실패·취소·미실행0이다.

실제 게임 창을 실행할 필요가 없는 컨트롤러 단위이며 제품 UI 연결은 다음이다. 공유 웹 소스/번들은 변경하지 않았고 웹5,916,017·Electron6,160,490바이트가 그대로다. 다음 정기 웹은 E1624 Node26→Node22다. 화면 e3는 공통 입력 모달(e3a)·앱 패널/입력/실제 저장 재열기(e3b)로 나눠 이어 간다. 원본/CD·AGENTS.md·README 개요와 다른 세션의 dotnetpj 변경은 건드리지 않는다.
