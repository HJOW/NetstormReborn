# E1748 — NoWorld 현재 기술과 재귀 내용물 저장

EL-9c3c2b4a의 현재 기술 부모와 공용 내용물 writer를 `NativeFortContents`에 연결했다. 자연 Client/facade의 `saveFortTechnology(slot)`는 같은 Player 기록·Pool/TYPE·finder·권한·Native 가상 Robust와 Template를 빌린다. 객체 저장도 같은 `contents(parent, stream)`과 호출 문맥의 stream 표를 사용할 수 있다. 생성자는 World/loaded·권한·게임 전역을 초기화하지 않는다.

## 원문 조회와 부분 효과

currentTechnology는 현재 known0이면0을 반환하고, 그 외 현재 battleOwner의 Player+9c DWORD를 실제 기록에서 읽는다. SID를 WORD로 미리 자르지 않고 실제 선택 범위에서 검사한다. Technology manager 진단은 Template.cpp `tm` 0x4a6이며 정상 복귀 뒤 현재 기술 부모를 먼저 캡처하고 현재 manager로 Technology를 생성한다. Create가 Player의 기술 SID를 바꿔도 앞서 받은 부모를 사용한다.

각 재귀 Begin은 현재 finder TYPE·권한·dead 진단/현재 head를 사용하는 독립 Native cursor다. Content Robust는 현재 플래그와 진단 뒤 재조회를 유지한다. TYPE의 flags1/contentListFlags/containerListFlags는 CPP 값형 반환처럼 한 조회의 세 DWORD만 복제하며 다음 TYPE 조회는 현재 표에서 다시 수행한다. QA BYTE/WORD, 현재 부모 목록 플래그, 중첩 순서와 count BYTE 감김은 기존 순수 writer가 수행한다.

목록 진단은 `(f.s().getListFlags() & lf) == lf` Template.cpp 0x116, 용량 진단은 `pos+length <= alloc` memstream.h 0x24로 중앙 장치에 전달한다. 처음 count 주소와 Create 반환 stream을 유지하고, 예외 전 count 증가/필드 쓰기·중첩 접두를 되돌리지 않는다. 손상된 내용물/부모 순환과 선택된 실제 범위 부족은 기존 순수 부모와 Native cursor가 거부한다.

## 공개 CPP 접두 대조

수정 없는 실제 NativeFortSnapshot.cpp를 직접 컴파일해 공개 SnapshotNativeBattle을 호출했다. 실제 ClientPlayerRecords/RawSurfaceStorage와 Template를 사용하고 게임/GUI/음향·파일 저장은 실행하지 않았다. 전체 Native는 후단에서 중단되며 Technology 뒤 Deck의 새 생성 수명으로 기술 접두의 정상 복귀만 구별한다. 전체 Native 저장 완료로 세지 않는다.

28사례/84행은 정상·known0·owner0/8·DWORD 부모 범위·전체 DWORD Content TYPE·빈/제외 플래그·QA BYTE/WORD/둘 다·현재 TYPE/부모 목록 플래그·누락 진단/복구/예외·CFF_WORLD 진단/변경/예외·중첩/부모 순환/목록 순환·dead 진단/현재 head 변경/예외·kind0/255/범위 밖을 포함한다. 저장 접두와 전체 trace·부분 실패 및 후속 생성 표식을 모두 대조했다.

fixture는 `elecpj/tests/fixtures/native-fort-contents-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `36a2f82c453f123e97d6798a2cb66f616437099be211cfa7e9832574cff8693c`다. 직접 CPP 의존·링크/EXE/DLL·독립 입력·프로브·수집기·CMake 해시와 LF checkout을 기록했다. 기존 fixture와 원본/CD·CPP 제품은 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-contents-oracle -B elecpj/out/e1748-native-contents -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1748-native-contents --config Release
node elecpj/tools/native-fort-contents-oracle.mjs elecpj/out/e1748-native-contents/Release/native-fort-contents-oracle.exe 새TSV
```

## 실제 Client와 검사

별도 실제 Template/Player 검사로 manager0 진단의 복구/예외와 Create 전 기술 SID 캡처를 확인했다. 자연 일반 Fort 준비의 실제 known/owner를 그대로 사용하고 같은 Pool의 명시 내용물과 Player 기술 DWORD를 저장했다. State와 다음 State·World 없음은 유지하며 최종 Client 반납 뒤 저장을 거부한다. 실제 공격/포획/희생/승리는 이 단위의 대상이 아니다.

집중3/3(4.4738581초), Node22 집중2/2(1.4152223초), 웹 분리2/2(1.8931257초), lint를 통과했다. Electron renderer/host 빌드는43.499/10.036초에 성공했고 번들은6,359,238BYTE다. 관련 회귀66/66(20.9549296초)도 통과했다. 정기 웹 Node26 v26.13.0 전체7,171/7,171(699.4123123초)도 통과했다. 모든 검사에서 실패·취소·미실행·todo0이다.

NativeFortSnapshot은 현재 Core 갱신(b4b)·CoreData/seed/SP(b4c)·객체/지형과 전체 저장/Notify(c~d)가 남아 partial이다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일을 유지한다. 공유 웹 소스/번들은 변경하지 않았다. 다음 정기 Electron 전체는 E1750, 웹 Node26/Node22는 E1752다.

Git 제외 로그는 `elecpj/out/e1748-{cpp-configure,cpp-build,focused,node22,lint,build,related,separation}.log`와 `webpj/extracted/e1748-node26-full.log`다.
