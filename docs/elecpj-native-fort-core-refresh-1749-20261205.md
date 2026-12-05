# E1749 — NoWorld 현재 Core 갱신

EL-9c3c2b4b의 현재 Core 포인터·기술 bit·자기 다이스 count 하한을 같은 장기 Player/Pool과 `refreshPlayerCore`에 연결했다. 자연 Client/facade의 `refreshFortCore()`는 현재 Client 수명을 확인하고 `NativeFortCoreRefresh`를 실행한다. World/loaded·현재 포인터·성공 상태를 새로 만들거나 변경해 진입하지 않는다. 같은 Native 호출 문맥은 기존 기술 조회와 가상 Count 장치를 공유할 수 있다.

## 현재 포인터와 Pool 정체성

Core getter는 현재 challenge 모드를 캡처해 실제 ClientCoreDataGlobals.read를 부르고 `_myCoreData == &lastKnownCoreData` Player.cpp 0x55 진단을 현재 표시 장치로 전달한다. 진단 정상 복귀 뒤 실제 현재 포인터를 다시 받는다. 기술 부모는 같은 Player의 현재 known/owner/+9c를 읽으며 Native의 독립 내용물 cursor를 사용한다.

Pool은 `bytes()` 사본 대신 `physical(0)`에서 같은 전체 할당을 빌린다. 가상 Count에서 원문 opaque 기준0x12000000·50BYTE 정렬·현재 capacity·같은 buffer/offset·실제50BYTE 정체성을 검사한 뒤 NativeFortSaveVirtual.level을 호출한다. TYPE 기술 bit와 현재 다이스 TYPE/owner도 각 원문 조회 위치에서 읽는다. Ch.cpp 0x15a의 범위 진단 정상 복귀를 유지한다.

기술 bit 지우기/OR, 최초 Pool 상한과 현재 유효 관문·free 건너뜀, 두 번의 Level 호출과 dead 분기·Core+5 하한은 기존 순수 부모가 수행한다. 선택된 Core 포인터를 장기 사본으로 대체하거나 void 상태를 추가 제외하지 않는다. 갱신 자체는 stream을 쓰거나 난수를 소비하지 않는다.

## 공개 CPP 관측

수정 없는 실제 NativeFortSnapshot.cpp와 공개 SnapshotNativeBattle을 사용했다. 같은 Client Player/Core/캐시·Pool/TYPE·160프레임 표와 유효한 선행 섹션을 명시 입력으로 설치했다. 독립 입력에서 missionPost를0으로 주어 CoreData의 원래 자연 반환을 통과하고, Notify의 파일 억제 헤더를 사용했다. 게임/GUI/음향·파일 저장은 실행하지 않았다. 초기 실험의 빈 프레임 표는 Count가 거부했으므로, 고정 fixture 수집 전에 실제160프레임 입력으로 수정했다. 기존 자료는 덮어쓰지 않았다.

23사례/138행은 기술 bit0/31/32/-1/-2·중복/목록 플래그0, 기존 높은 하한, 다이스1/2/3·dead/free/void·다른 owner·잘못된 VT, 현재 캐시, Core 포인터 진단/복구/예외·Ch 진단 중 포인터 변경/예외·known0을 포함한다. Player/캐시/current의 전체10BYTE·진단 trace·부분 실패를 대조한다. 성공 사례는 실제 CoreData276BYTE와 고정 Player 접두10BYTE가 존재하며 공개 CPP 부모가 정상 반환한다. JS 비교 범위는 Core 갱신과 이 접두뿐이며 seed/SP 본문 바이트는 후속 b4c에 남긴다. JS 전체 Native 저장 완료로 세지 않는다.

fixture는 `elecpj/tests/fixtures/native-fort-core-refresh-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `85ffd91cd91f9029080b04183d81652672468af57dfe2a1e8c2e200251f2ca65`다. 직접 CPP 의존/라이브러리/EXE/DLL·독립 입력/프로브/수집기/CMake 해시와 LF checkout을 보존한다. 원본/CD와 CPP 제품은 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-core-refresh-oracle -B elecpj/out/e1749-native-core-refresh -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1749-native-core-refresh --config Release
node elecpj/tools/native-fort-core-refresh-oracle.mjs elecpj/out/e1749-native-core-refresh/Release/native-fort-core-refresh-oracle.exe 새TSV
```

## 실제 Client와 검사

자연 일반 Fort 준비의 실제 known/owner·현재 Core 포인터를 유지하고 같은 Pool의 명시 기술/다이스를 갱신했다. 기술 bit·다이스3에 따른 하한2, 포인터 동일성·난수 무소비·World 없음/다음 State 보존과 최종 Client 반납 뒤 거부를 확인했다. 실제 공격/포획/희생/승리 시험은 수행하지 않았다.

집중2/2(5.5761116초)와 Node22 집중1/1(1.5927104초)을 통과했다. 관련68/68(37.1957939초)·웹 분리2/2(2.6470208초)와 lint를 통과했다. Electron renderer/host 빌드는58.563/10.243초에 성공했고 번들은6,360,915BYTE다. 모두 실패·취소·미실행·todo0이다. 다음 정기 전체는 Electron E1750·웹 Node26/Node22 E1752다.

NativeFortSnapshot은 CoreData/seed/SP(b4c), 객체/지형과 전체 저장/Notify(c~d)가 남아 partial이다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일을 유지하며 공유 웹 소스/번들은 변경하지 않았다.

Git 제외 로그는 `elecpj/out/e1749-{cpp-configure,cpp-build,focused,node22,lint,build,related,separation}.log`다. 수집 전 실험은 `e1749-probe-draft.tsv`에 있으며 최종 fixture를 대체하지 않는다.
