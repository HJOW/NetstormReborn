# Electron Fort CoreData 읽기·실제 Session 연결 — WB04-E1549

`elecpj/src/editor/fort-core-data-load.js`에 일반 Fort의 CoreData 읽기와 같은 Session 저장소 연결을 추가했다. CPP 기준은 `cpppj/src/client/FortCoreDataLoad.cpp`의 `c1c8bd0adb3e691da93e6636bb6f71be3b941007`이다. EL-8b2d5b의 선행 부품이며 전체 편집 Session·GUI 설치 완료는 아니다.

missionPost/editor이면 Template·Core·깊이 장치를 읽기 전에 반환한다. 나머지는 현재 깊이를 올린 뒤 같은 Template의 writable stream을 선택한다. Core 10BYTE 복사, cursor 저장 뒤 논리 끝 진단, 선택적인 랭크/승리/패배 최소 병합, rank 갱신, seed 하위 WORD, 세 무결성 블록 순서를 보존했다. 각 원문 조회에서 현재 Core와 metamap을 다시 읽고 callback의 포인터·seed 변경과 부분 쓰기를 남긴다. 예외에서 중첩 깊이만 반납하며 시작/종료 depth callback 자체의 예외 위치도 같다.

`loadSessionFortCoreData`는 실제 owner의 Player/Core·Template·loadingDepth·World·Client fortCoreSeed와 rank 장치를 빌린다. 로컬 파일 무결성이 다르면 현재 랭크를1로 쓰고 실제 공유 patch 진단을 갱신한다. 게임 난수나 외부 서버는 사용하지 않는다. 편집 모드의 자연 반환도 이 부모가 판정한다.

## 독립 C++ 관측

새 콘솔 시험 타깃 `elecpj/tests/cpp-oracle`은 **현재 CPP 제품 함수**를 직접 컴파일해 실제 Template/Player/Core에 실행한다. 원본 10.78 실행 파일의 관측과 구별한다. 기존 원본 writer fixture의 정상 출력238건은 reader 입력으로만 썼고 경계 길이·관문·최소 병합·포인터 변경·선택 예외59건을 더했다. reader 기대 결과를 JavaScript로 생성하지 않았다.

297건의 입력·정상/예외·현재9값·Player1620BYTE/cache/current 전체·callback trace를 새 고정 fixture에 기록했다. SHA-256은 `a4d2cf1b1d1ba00b00b47b4ab964e1006bd8b2f04f698ec97f19aac7df38714b`이며 입력·CPP 소스·라이브러리·실행 파일·원본 writer 자료 해시는 옆 JSON에 있다. 기존 fixture는 변경하지 않았다.

Windows x64에서 기존 `cpppj/build/lib/Release/netstorm.lib`를 읽어 다음과 같이 재수집할 수 있다. 콘솔 시험 실행 파일은 게임 실행 파일이나 배포물에 포함하지 않는다.

```powershell
cmake -S elecpj/tests/cpp-oracle -B extracted/e1549-cpp-oracle -A x64
cmake --build extracted/e1549-cpp-oracle --config Release
node elecpj/tools/collect-core-data-load-cpp.mjs --cpp extracted/e1549-cpp-oracle/Release/CoreDataOracle.exe --out extracted/core-data-load-cpp.tsv
```

## 검증 결과

- 독립 CPP297건과 JavaScript 읽기의 전체 관측이 일치했다. 실제 Session writer가 만든276BYTE도 같은 Core/seed에 복원했고 첫 무결성 비트를 바꾸면 실제 patch 진단77이 기록됐다. editor/post 경로는 불필요한 장치를 요구하지 않았다.
- Node22 집중3/3(9.580초), 최종 Electron 전체156/156(37.890초, 실패/취소/미실행0, `elecpj/out/e1549-electron-tests-final.log`), lint 통과(`e1549-lint-final.log`). 최초 lint의 getter-return3건은 시험 getter를 명시적 throw로 바꾸어 해소했다.
- 정기 E1548 웹 Node26 전체7,093/7,093도 완료됐다(947.562초, `extracted/webpj-e1548-node26-tests.log`). 다음 정기는 E1552 Node26·Node22 순차다.

공유 웹 제품 소스·번들·보호 원본/CD를 변경하지 않았고 게임/GUI를 실행하지 않았다. 다음은 일반 Fort World child와 실제 설치 모드/월드/checkpoint, 신규자료 접합이다.
