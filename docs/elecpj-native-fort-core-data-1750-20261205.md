# E1750 — NoWorld CoreData·seed·SP 저장

EL-9c3c2b4c의 CoreData 저장을 실제 현재 Client의 Player/Core·단일 게임/CRT 난수·seed·시각과 고정 stream에 연결했다. `writeNativeFortCoreData`와 자연 Client/facade의 `saveFortCoreData(slot)`가 같은 Native Core 갱신 장치를 사용한다. World/loaded 관문과 현재 모드를 변경하지 않는다.

## 현재 값과 저장 수명

원문 Template.cpp 진단 `tm` 0x45f, `!inMetamapMode` 0x460, `getPlayerId() == myPlayerId()` 0x467을 중앙 표시 장치에 전달한다. manager/메타 진단 뒤 실제 post/editor가 참이면 자연 반환한다. 이때 Core·난수·시각 장치는 요구하지 않는다.

Create 뒤 현재 CoreDataGlobals.players의 실제 할당과 고정 slot의 Player0~8 위치를 캡처한다. 현재 owner 진단/현재 Core 갱신 뒤 고정 Player의10BYTE를 일반 writer로 쓰고, 같은 실제 seed DWORD의 하위 WORD만 저장한다. seed low16이0이면 현재 Client 시각으로 같은 GameRandomSeed를 재시드하고, Next(65536)의 low16이 비영일 때까지 진행한다. seed 상위 WORD와 원래 난수 mode를 유지한다.

Rank·첫/둘째 WORD를 각각 float32로 읽어 같은 SP writer와 게임 난수로 저장한다. 세 SP는 각각88BYTE이고 CoreData 전체는276BYTE다. 헤더 일반 쓰기 뒤 current가 State로 바뀌어도 Create가 돌려준 같은 stream에 seed/SP를 쓴다. 진단/예외 전 갱신과 부분 출력·난수 소비를 되돌리지 않는다.

## 실제 CPP 전체 바이트와 난수 대조

E1749의 보존된 공개 SnapshotNativeBattle23사례/138행을 수정 없이 재사용해 기존10BYTE 접두에 이어 전체276BYTE까지 대조했다. 새 입력 helper는 같은 초기 Player/Pool/TYPE를 설치하고 실제 순수 Money 부모의 선행 난수1회 뒤 Native CoreData를 실행한다. Player/캐시/current의 차이와 진단 중 포인터 변경·부분 실패도 유지한다.

별도 공개 CPP Native Battle9사례/63행은 seed0·상위 WORD·높은 mode·시각1초 변경·비영 seed·lowffff·초기 게임 난수0·첫 난수0 재시도를 포함한다. 재시도 시각은 명시 입력946773314초이며 실제 첫 반환0 뒤 다음62680을 저장한다. 독립 CPP의 전체276BYTE와 최종 seed/게임 난수/CRT/mode DWORD를 비교했다. 실제 Client 고정 시각을 각 사례마다 설정하고 파일 억제 헤더로 Notify의 파일 저장을 생략한다. 게임/GUI/음향은 실행하지 않는다.

새 fixture는 `elecpj/tests/fixtures/native-fort-core-data-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `ee2fd0001b5bb1f32fbfb00c35f5ede85ca781d940de58d54ae6a48dd614cbb6`다. 직접 CPP 의존/링크/EXE/DLL·시각/난수 소스·독립 입력/프로브/수집기/CMake 해시와 LF checkout을 보존한다. 기존 fixture·CPP 제품·원본/CD는 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-core-data-oracle -B elecpj/out/e1750-native-core-data -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1750-native-core-data --config Release
node elecpj/tools/native-fort-core-data-oracle.mjs elecpj/out/e1750-native-core-data/Release/native-fort-core-data-oracle.exe 새TSV
```

## 실제 Client와 검사

자연 일반 Fort 준비의 실제 post는0이다. 시험의 초기 post1 예상은 현재값 확인 뒤 수정했고, 모드를 바꾸지 않은 NoWorld Client/facade에서 전체276BYTE 저장을 실행했다. 같은 Core 포인터·저장된 Core10BYTE/현재 seed·seed 상위 WORD/mode·State/다음 State와 World 없음을 확인했다. 최종 Client 반납 뒤 새 저장 요청은 거부한다.

집중4/4(5.8179955초), Node22 집중3/3(1.9368324초)을 통과했다. post/editor 자연 반환·manager 복구/메타 진단·다른 현재 owner와 고정 Player·늦은 current 선택도 실제 저장소에서 확인했다. 관련72/72(63.1007286초)·웹 분리2/2(3.4768984초)와 lint를 통과했다. Electron renderer/host 빌드는63.397/15.672초에 성공했고 번들은6,362,383BYTE다. 정기 Electron 전체982/982(466.278988초)도 통과했다. 모든 검사에서 실패·취소·미실행·todo0이다. 실제 공격/포획/희생/승리는 수행하지 않았다.

이 단위로 b4 기술/Core·SP와 b 기본/덱/Core의 자식 결선은 끝나지만 NativeFortSnapshot은 객체/지형(c), Money/Mission/Badges·전체 저장/Notify(d)가 남아 partial이다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지한다. 공유 웹 소스/번들은 변경하지 않았다. 다음 정기 Electron 전체는 E1753, 웹 Node26/Node22 전체는 E1752다.

Git 제외 로그는 `elecpj/out/e1750-{cpp-configure,cpp-build,core-focused,focused,node22,lint,build,related,separation,electron-full}.log`다. 초기 자연 Client 예상 실패와 수집 전 실험은 최종 통과 횟수로 합산하지 않았다.
