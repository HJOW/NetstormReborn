# 시나리오 편집 모델(E1621, EL-8e1)

## 구현과 범위

`cpppj/src/client/EditorScenarioModel.cpp/.h`의 `68a9545e25b148e5d4910fe532c9ec4009be8702`를 Electron 전용 `elecpj/src/editor/editor-scenario-model.js`로 이식했다. 보존형 `ScenarioDocument`를 값으로 소유하고 일반12필드, AI15필드/owner1~8, 로컬 시작 SP/기술, 값 출처·동적 식, 새 값 검증, 공통값 상속·브리핑 변경을 제공한다. Controller·실제 화면·Test Battle 값 확인은 각각 EL-8e2~e4 후속이다.

AI 미리보기는 기존 실제 `RawMissionAiSettings`의600바이트 기본→공통→owner 처리 결과를 읽는다. `AllyList`·`Ability`의 가산 관계, 명시 빈 override, 명시0, 유효하지 않은 색의 미적용을 구별한다. 외부 값이 필요한 미리보기는 호출자가 명시한 staged Config만 사용하며 파일·게임 상태·AI 프로세스를 만들지 않는다.

기존 알 수 없는 기술/능력·미지 필드·대본은 열기나 다른 필드 수정으로 정규화하지 않는다. 수정 요청한 지원 필드에만 signed32·실제 기술 이름 콜백·목록10항목·이름29표시바이트·유한 float 범위 등을 적용한다. 입력 문서는 복사하며 실패한 변경은 저장 바이트를 바꾸지 않는다.

실제 MSVC/UCRT와 대조하여 binary32 소수6자리 짝수 반올림, 음수0, 큰 정수의 전체 소수 표시, `nan`/`-nan`/`nan(ind)`의 부호·payload를 보존했다. 긴16진 가수와 지수의 상쇄도 BigInt에서 binary64 양자 단위로 반올림한다. 기존 공유 웹 숫자 해석 몸체는 변경하지 않았다.

## 독립 C++ 대조

`elecpj/tools/native-scenario-oracle.cpp`는 기존 Release `netstorm.lib`의 실제 모델을 호출하는 창 없는 콘솔 도구다. 기대값 계산이나 게임 실행 코드는 없으며 읽은 모델의 필드/출처·AI600바이트·진단·저장 바이트를 ASCII TSV/UTF-8 hex로 기록한다. 입력은 복사본이며 원본 파일은 읽기만 한다.

```powershell
cmake -S elecpj/tools/native-scenario-oracle -B elecpj/out/e1621-native-model -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1621-native-model --config Release
node elecpj/tools/scenario-model-oracle.mjs elecpj/out/e1621-native-model/Release/scenario-model-oracle.exe
```

직접 도구의 인자는 `입력.english 출력.tsv owner startingSp refreshRate [키hex 값hex [staged]]`다. 키/값은 셸 문자 대신 UTF-8 hex로 전달한다. `@briefing`·`@inherit:owner:suffix`는 선택한 실제 공개 API를 호출한다. 도구·정적 라이브러리 해시와 모델/문서/AI 원문 해시는 fixture에 기록했다. 실행 파일/빌드·전체 TSV는 `elecpj/out/`에만 둔다.

- 원본 선정32개(TEST01·Duel·공식 Tutorial1~6·캠페인/데모/전투 안내 등), 경계 입력56개로 총88사례·12,551행이 일치했다. 선정 입력 대조이며 전수 판정은 아니다.
- 기본/공통/owner·동적 식·현재 staged 문맥·CP1252·XOR·UTF-8 한글, NaN/실수 경계, 정상/거부 입력·상속·브리핑을 포함한다.
- 거부 예외는 언어별 메시지 대신 거부 여부와 후속 문서 무변경으로 비교하며 실제 C++ 메시지도 fixture에 hex로 보관했다. 다른 값/바이트는 정규화하지 않는다.
- `tests/fixtures/editor-scenario-model-cpp.json`의 SHA-256은 `e7796c4ed2b81108a59d6674cf6a716e7240012571160eb401f4d5b89d827aa7`다. 일반 Node 회귀는 Native 실행 파일 없이 같은 입력으로 C++ 관측 해시를 재검사한다.

## 검사

집중 Node5/5(9.708초), 기존 C++ `netstorm_editor_scenario_tests.exe --filter EditorScenarioModel`의3/3, lint·대응표210행(todo148/port37/partial3)·웹 경계57파일/직접throw29곳·15파일을 통과했다. 실제 게임 창 실행이나 목표 수행 검사는 이 순수 모델 단위에 필요하지 않다.

제품/호스트 빌드(60.301초/12.217초)·Electron 전체382/382(352.188초, `elecpj/out/e1621-tests-full.log`)가 통과했다. 실패·취소·미실행0이다. 모델은 아직 실제 메뉴에 연결하지 않아 Electron 번들6,160,490바이트와 공유 웹 번들5,916,017바이트가 그대로다. 정기 웹 최신은 E1620 Node26과 E1616 Node22의 각각7,135/7,135이며 다음 정기는 E1624 Node26→Node22다. 원본/CD·AGENTS.md·README 개요는 수정하지 않았고 다른 세션의 dotnetpj 변경은 stage하지 않는다.
