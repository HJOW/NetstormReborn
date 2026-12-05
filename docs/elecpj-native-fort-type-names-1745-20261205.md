# E1745 — NoWorld TypeNames 저장

EL-9c3c2b1의 TypeNames 선행을 구현하고 같은 자연 Client와 facade의 `saveFortTypeNames(slot)`에 연결했다. 기존 순수 SnapshotFortTypeNames를 Native의 실제 진단·현재 Template/State·고정 반환 stream에 연결했다. 타입 수는 CPP Basics의 지역 int처럼 시작 때 고정하고 현재 templateOwner와 각 TYPE 이름은 원문 선택 위치에서 읽는다. 기존 Session 어댑터도 같은 count 고정 규칙을 사용한다. World/Session·loaded·현재 TYPE 이름 사본을 만들지 않는다.

## 실제 공개 Native 접두 관측

CPP 관측은 NativeFortSnapshot.cpp를 직접 컴파일하고 실제 Client·RawSurfaceStorage·CampaignTemplateStorage·EditorFiles를 사용한다. 공개 SnapshotNativeFort를 실행해 TypeNames 접두를 얻는다. 뒤따르는 Technology 섹션의 생성 수명이 바뀌면 TypeNames가 정상 복귀했다는 증거로 기록한다. private Basics를 노출하거나 출력용 부모를 재구현하지 않는다.

전체 Native 저장은 후속 경계에서 중단된다. 모든 사례에서 전체 예외·전체 진단과 Technology 생성 표식을 별도 outer 행에 남기며 전체 저장 완료로 세지 않는다. 비교 대상은 TypeNames와 그 시점의 State·현재 owner/TYPE 수, 해당 접두의 진단/성공·실패다. 실제 파일 저장·게임 Run·World/창/음향은 실행하지 않는다. EditorFiles의 작업 루트는 Git 제외 out이며 원본/CD를 보호한다.

16사례/64행은 정상, State+17=0, 짧은 State6/27, 타입 수0/256, 이름의 첫 NUL/높은 BYTE, 다른 owner·진단 owner 복구/예외, 진단 뒤 TYPE 배열 축소/확장, manager0·복구/예외다. TYPE 배열이3에서5로 늘어도 고정한3개만 저장하고1로 줄면 첫 hash 뒤 현재 범위에서 실패한다. 짧은 State27의 확장이 앞서 만든 TypeNames stream을 압축해 count BYTE 쓰기가 실패하는 경우도 실제 CPP/JS가 같다. 미정 초기 State를 새 고정값으로 바꾸지 않는다.

```powershell
cmake -S elecpj/tools/native-fort-type-names-oracle -B elecpj/out/e1745-native-type-names -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1745-native-type-names --config Release
node elecpj/tools/native-fort-type-names-oracle.mjs elecpj/out/e1745-native-type-names/Release/native-fort-type-names-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/native-fort-type-names-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `20e5d01d5e6c71da086a7537c155badfdce0a653536c316bce6540bc15d6417d`다. 실제 직접 CPP 의존·라이브러리·EXE/DLL·독립 입력·수집기·빌드 해시를 기록했다. 기존 fixture·CPP 제품·원본/CD는 수정하지 않았다.

## 자연 Client와 검사

CPP 접두와 직접 World 없는 Client의 전체 TYPE/같은 Template·State 집중2/2(32.3199117초)를 통과했다. 실제 일반 Fort 준비 뒤 자연 네트워크 Client facade에서도 같은 전체 TYPE를 저장하고 State·다음 상태·World를 보존하며 최종 Client 반납 뒤 호출을 거부하는지 검사했다. 최종 집중3/3(4.2253991초), Node22 집중2/2(8.4060109초), 관련57/57(54.5275469초), 웹 분리2/2(2.8737302초), lint를 통과했다. Electron renderer/host 빌드는44.913/12.127초, 번들은6,350,346BYTE다. 실패·취소·미실행·todo는0이다. 빌드와 host 번들 소비 검사는 순차로 진행했다.

E1744의 정기 회귀 동안 독립 새 파일만 준비한 뒤 해당 단위를 커밋하고 제품 Client를 연결했다. E1744의 정기 전체 결과는 Electron964/964·웹 양쪽7,171/7,171이며 이번 단위를 포함하는 정기 전체 회차는 다음 E1747(Electron)·E1748(Node26)·E1752(Node22)다. 공유 웹 소스/번들은 바꾸지 않았다.

대응표 NativeFortSnapshot은 여전히 partial이며211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지한다. 전체 Native 저장·Deck/기술/Core·객체/지형·Notify는 해당 후속에 남는다. 이 단위는 실제 공격/포획/희생/승리를 실행하지 않는다.

Git 제외 로그는 `elecpj/out/e1745-{cpp-configure,cpp-build,focused,natural-client,node22,lint,build,related,separation}.log`다.
