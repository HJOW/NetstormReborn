# E1754 — 전체 NoWorld Native Fort/Battle/Current 저장

EL-9c3c2d3의 전체 저장 부모를 같은 실제 Client의 장기 Pool/Hash·TYPE/프레임·Player/Core·Template9·Guide 금지표·장부/단일 난수와 보호 사용자 파일에 연결했다. `NativeFortSnapshotCall.run`, `snapshotNativeCurrent`와 facade의 `saveFortSnapshot`·`saveCurrentFort`를 제공한다. 기존 Session의 World/loaded 관문과 공유 웹 소스/번들은 변경하지 않았다.

## 한 동기 호출과 현재맵 wrapper

한 호출의 stream 표·순수 State view·가상 조회/내용물·Deck/객체·저장 후단/통지가 같은 장기 자료를 빌린다. 기존 순수 Fort/Battle 부모가 child 순서와 각 위치의 현재 manager/owner 재조회를 수행한다. Fort는 TypeNames/Badges를 추가하고 Deck이 Territory 뒤에 있다. Battle은 이 두 child를 추가하지 않고 Deck을 Objects 앞에, CoreData를 마지막 Notify 앞에 둔다. Technology 부모는 Create 전에 고정하고 Create가 반환한 같은 stream을 후단까지 유지한다.

CoreData의 자연 반환 경로는 Core/시각을 앞당겨 조회하지 않는다. 실제 Core 갱신은 writer가 선택했을 때만 실행하고 그때 같은 현재 Core를 조회한다. Native 진단은 같은 중앙 표시 장치의 원문 식/파일/행을 사용한다. 실패 후 이미 수행한 섹션·선택·게임 난수 효과를 되돌리지 않으며 다음 공개 호출은 새 동기 장치 수명으로 실행한다.

현재맵 false wrapper는 Battle/Fort 두 독립 if 직전에 현재 모드/owner를 읽는다. true wrapper는 최초 owner의 실제9슬롯/manager0 선행 관문을 적용하고 Battle이 실행된 경우에만 owner를 재조회한다. 각 실제 Battle/Fort 호출은 CPP와 같이 독립 SnapshotCall을 구성한다. 모드가 모두 꺼진 false와 범위를 벗어난 최초 owner를 먼저 검사하는 true의 차이도 유지한다.

실제 Client는 같은 현재 Guide의256DWORD 금지표와 게임 전역의87BYTE 옵션을 그대로 제공한다. 새 제한표·World·Player 성공 비트를 합성하지 않는다. 파일 요청은 E1753의 같은 보호 preload/main 장치를 지연 사용하며 Notify만 실행하는 API도 전체 child를 앞당겨 호출하지 않는다.

## 공개 CPP 전체 관측

수정 없는 NativeFortSnapshot.cpp와 공개 SnapshotNativeFort/Battle/Current를 실제 Client/Template/EditorFiles에 연결한 콘솔 프로브를 사용했다. 명시된 두 manager의35섹션/State28BYTE/Territory120BYTE·256TYPE/160프레임·정의된 장부/미션 getter를 입력했다. 게임/GUI/음향은 실행하지 않았고 실제 파일은 `elecpj/out/e1754-files/고유번호/사례` 안에만 생성했다.

27사례/29호출/2,128행은 Fort/Battle/둘 다/둘 다 꺼짐, 최초 manager 부재와 true/false 차이, owner9의 관문 차이, 첫 Battle 뒤 owner/모드 변경, TypeNames on/off, 잘못된 모드/owner의 진단/복구, manager 부재/복구, mine/미션 통지, 진단/미션 예외, 실패 후 재시도·연속 두 번 저장, 실제 CoreData와 실제 디스크 파일을 포함한다. 두 manager의 모든35섹션·헤더/current·현재 owner/known/모드/호출 수·직렬화 전역·seed/게임/CRT 난수/모드·파일 전체를 대조했다. 언어별 호스트 오류 문구는 반환 실패 여부로 비교하고 명시 관측자 예외는 문자열도 대조한다. 힙 마스크는 없다.

fixture `elecpj/tests/fixtures/native-fort-snapshot-cpp-20261205.tsv`의 SHA-256은 `88d5ab9b10442361af595703d036f99a6fb6af0f0cb8b75fc18f2f0f79c0c5df`다. JSON은 실제 CPP/라이브러리/EXE/DLL·프로브/수집기/CMake/입력 해시를 보존하고 해당 출처는 LF checkout을 고정한다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-snapshot-oracle -B elecpj/out/e1754-native-snapshot -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1754-native-snapshot --config Release
node elecpj/tools/native-fort-snapshot-oracle.mjs elecpj/out/e1754-native-snapshot/Release/native-fort-snapshot-oracle.exe 새TSV
```

## 실제 Client와 검사

실제 일반 Fort 준비로 NoWorld Client를 만든 뒤 전체 Fort와 두 현재맵 API로 보호 사용자 파일을 생성했다. TypeNames/Money/Territory와 이미지, 같은 Guide 금지표/장부, 실제 게임 난수 변화와 다음 State/World 불변을 확인했다. namespace 밖 쓰기는 전체 메모리 저장 뒤 실제 파일 관문에서 거부되고 앞선 Money/난수·현재 선택을 남긴다. 새 유효 입력으로 재시도해 파일을 생성하고 최종 Client 반납 뒤 API를 거부한다. 재설치 입력은 이전 manager의 섹션 배열을 빌리지 않고 독립 입력을 사용한다.

집중3/3(4.2525511초), Node22 집중2/2(1.5096177초), lint를 통과했다. 전체 빌드(45.248/12.109초), 기존 편집 포함 관련122/122(223.5171593초), 웹/EL 분리2/2(4.045188초)를 통과했다. Electron 번들은6,376,819BYTE다. 실패·취소·미실행·todo0이다. 실제 공격/포획/희생/승리는 수행하지 않았다.

NativeFortSnapshot.cpp의 공개 API/내부 저장 본문은 port로 마감한다. 대응표211행은 port99/adapt25/partial4/todo70/skip12/-1이며 edit42는 port36/adapt3/partial2/todo1이다. 실제 제품 State6·Fort/이름/서버 선택(c3c3), 메뉴/Connect/Cancel/실패·전체 snapshot 인계(c3c4)와 메타/전투 소비자(9d~e)는 별도 단위로 남는다. 이 caller 완료로 세지 않는다. 공유 웹 경계57파일/직접 throw29곳·15파일은 유지한다.

최신 정기 Electron 전체는 E1753의992/992이며 다음은 E1756이다. 웹 최신 전체는 E1752 Node26/22 각7,171이며 다음 정기 Node26은 E1756, Node22는 E1760이다. Git 제외 로그는 `elecpj/out/e1754-{cpp-configure,cpp-build,pure,focused,node22,lint,build,related,separation}.log`다.
