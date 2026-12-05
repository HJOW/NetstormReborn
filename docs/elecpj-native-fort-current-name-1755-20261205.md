# E1755 — Native 현재 Fort 이름과 기본/원격 경로 장치

EL-9c3c3a를 같은 실제 Client의 이름/Template/설정과 Native 전체 저장·Notify·State에 연결했다. `NativeFortCurrentNameDevices`, `selectConfiguredNewFort`·`selectRemoteFortPath`와 실제 Client facade의 `setCurrentFortName`·`selectConfiguredNewFort`·`remoteFortPath`를 제공한다. 실제 옵션의 Fort/사용자 이름/서버 선택과 State6은 c3c3b~c에 남긴다.

## 원래 이름 부모와 현재 장치

CPP caller는 UberGump::SelectCurrentFortName, FortCurrentNameDevices.cpp의 두 경로 함수, UberEditor.inc의 옵션 선택이다. 기존 공통 RawFortCurrentName을 사용한다. 현재 owner/헤더 재조회·이전 경로 scratch·첫 Snapshot·같은 현재 버퍼 복사·고정 파일명/Notify·둘째 Snapshot·선택적 이전 파일 삭제·제목·dirty/설정 순서를 유지한다. 장치는 실제 같은 dirty DWORD 상자만 빌리며 getter/callback 표는 CPP 값형 입력처럼 복제한다.

일반 Fort는 작업 삭제 장치가 없고, 편집은 같은 보호 workspace의 명시 resolver/remove만 사용한다. CPP와 같이 작업 장치 없는 삭제 분기는 해당 위치에서 실패하며 앞선 이름/전체 저장 효과를 되돌리지 않는다. 이름은 기존 원문 표시 부호화, 파일 경로는 UTF-8/NUL, 경로 비교는 Unicode 접기 없이 원문 ASCII BYTE 대소문자만 비교한다. 기본 scratch는 기존 Client 할당 입력을 사용하고 독립 관측은256BYTE 명시 입력을 준다. 새 World/Session이나 별도 현재 이름 버퍼를 만들지 않는다.

newFort는 인자 없는 PathSpec 조회가 끝난 뒤 전체 이름 선택을 한 번 실행한다. 빈 이름을 재검사하거나 임의 이름으로 바꾸지 않는다. 원격 경로는 자기 owner 진단 뒤 현재 이름과 signed DWORD owner 문자열로 BattleFortSpec을 조회한다. 실제 Client의 이름·게임 전역·Guide 현재 유무·설정/제목과 장기 dirty를 그대로 사용한다. Native 이름 진단은 CPP caller처럼 로그를 남기고 정상 복귀할 수 있다.

## 실제 CPP 장치/저장 대조

수정 없는 FortCurrentNameDevices.cpp와 NativeFortSnapshot.cpp를 직접 컴파일하고 실제 ClientFortGlobals/ConfigInterface/Template/EditorFiles 및 공개 Native Current/Notify/State를 실행했다. 이름/지역 scratch·State/Territory와 물리를 명시 입력으로 정의했으며 게임/GUI/음향은 실행하지 않았다. 파일은 `elecpj/out/e1755-files/고유번호/사례` 안에서만 생성/삭제했다. 디스크 사례는 실제 d 작업 폴더를 준비해 두 번의 저장과 이전 파일 삭제를 정상 완료한다.

27사례/2,144행은 manager 없음/읽기 전용/쓰기 가능/빌림, 빈 이전/새 이름·점/진단 예외·260BYTE 이름/300BYTE 경로의 부분 복사, 같은 이름/대소문자 차이·SOLOSpec·dirty 감김·미션·편집/실제 파일 저장·Snapshot 뒤 현재 owner 변경·제목 예외·owner9/모드 없음, 기본/빈 기본 이름과 일반/자기/상위 비트/음수 owner의 원격 경로를 포함한다.

전체 current/pending/scratch256BYTE·manager 파일명256BYTE/헤더·두 manager 모든35섹션·callback trace/저장 횟수·현재 owner/dirty/파일 키/게임 난수·설정·원격 경로·디스크 파일 전체와 삭제를 대조했다. JS는 기존 실제 GameData 설정/PathSpec과 Native 전체 저장을 사용하고 파일 장치만 독립 메모리로 대체한다. 언어별 호스트 오류 문구는 정상 반환/실패 여부로 비교하며 명시 관측자 예외는 문자열도 비교한다. 힙 마스크는 없다.

fixture `elecpj/tests/fixtures/native-fort-current-name-cpp-20261205.tsv`의 SHA-256은 `cca671765338eb0d5e71c26579dfc13ec907064db289e80fa90468d23529884e`다. JSON은 실제 CPP/라이브러리/EXE/DLL·프로브/수집기/CMake/입력 해시를 기록하며 fixture/출처는 LF checkout을 고정한다. 원본/CD·CPP 제품·기존 fixture를 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-current-name-oracle -B elecpj/out/e1755-native-current-name -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1755-native-current-name --config Release
node elecpj/tools/native-fort-current-name-oracle.mjs elecpj/out/e1755-native-current-name/Release/native-fort-current-name-oracle.exe 새TSV
```

## 실제 Client와 검사

일반 Fort의 실제 NoWorld 준비 뒤 같은 이름/Template/Guide와 설정·제목을 사용했다. manager 없는 기본 이름 선택은 난수를 소비하지 않고, 실제 읽기 전용 manager의 새 이름 선택은 같은 Native Notify/전체 저장으로 Money와 원문 파일명을 갱신한다. 같은 pending/다음 State·World 없음과 실제 장기 이름/dirty/설정·단일 난수 변화·signed 원격 경로·최종 반납 뒤 거부를 확인했다. 별도 장치 검사로 dirty 정체성·callback 표 사본과 기본/원격 경로의 선택/실패 순서도 확인했다.

집중3/3(6.502105초), Node22 집중2/2(1.2034458초), lint를 통과했다. 전체 빌드(48.457/11.733초), 이름/선택/저장 관련108/108(59.2152304초), 웹/EL 분리2/2(2.1521927초)도 통과했다. Electron 번들은6,380,574BYTE이며 실패·취소·미실행·todo0이다. 실제 공격/포획/희생/승리는 수행하지 않았다.

이 장치는 CPP 현재 이름 caller의 Native 어댑터다. 기존 웹 이름 장치와 편집 Session 이름의 World/loaded 관문을 변경하지 않았다. 대응표 NativeFortSnapshot 행에 새 소비자/근거를 연결했고211행 port99/adapt25/partial4/todo70/skip12/-1·공유 웹 경계57파일/직접 throw29곳·15파일은 유지한다. FortCurrentNameDevices는 고정211행에 독립 행이 없는 장치이므로 새 분모 행으로 혼합하지 않는다.

다음은 c3c3b의 실제 Fort 선택/State6이다. 최신 정기 Electron 전체는 E1753의992/992이며 다음은 E1756, 웹은 E1752 Node26/22 각7,171이며 다음 정기 Node26은 E1756, Node22는 E1760이다. Git 제외 로그는 `elecpj/out/e1755-{cpp-configure,cpp-build,focused,node22,lint,build,related,separation}.log`다.
