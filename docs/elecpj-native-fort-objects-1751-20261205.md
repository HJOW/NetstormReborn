# E1751 — NoWorld 현재 객체와 지형 저장

EL-9c3c2c의 Objects/Contents·청크/섬·Territory를 같은 현재 Pool/Hash·TYPE/frames·게임 보조 전역·Template 직렬화 전역에 연결했다. `NativeFortObjects`와 자연 Client/facade의 `saveFortObjects(slot)`·`saveFortTerritory(slot)`가 고정 반환 stream을 사용한다. 기존 Session의 World/loaded 관문은 유지한다.

## 현재 물리와 직렬화 수명

ObjectHooks는 같은 현재 battle/mission/editor·scope/version·owner·Bridge/Dais TYPE·두 mask를 각 조회 위치에서 읽는다. DWORD SID/현재 TYPE의 실제 범위를 검사하고 기존 Native Object/Content Robust·HasLevel/Count와 재귀 내용물을 빌린다. 표면 섬 판정은 현재 float32 좌표→원문 절삭·Hash0 WORD·현재 Terrain TYPE만 사용한다. Runtime이나 별도 건설 모델을 요구하지 않는다.

청크마다 실제 독립 Hash cursor와 기존 단일 객체 writer를 사용한다. 현재 섬 존재/소유/영역과 editor/post 분기를 구별하고, 지도 selector의 진단 뒤 현재 지도/크기를 다시 읽는다. record 검색은 높이0에서도 최초(0,0)를 먼저 선택하고 현재 폭/높이 재조회·첫 일치6BYTE 값 반환을 유지한다.

전체 Objects는 같은 공유 version=2와 scope를 사용해 Terr00~19의 Temp 생성/선택·이름 교체와 현재 fort의 Chaff를 저장한다. Create/Select가 돌려준 stream 수명을 current와 구별한다. Territory는 기존120BYTE를 먼저 읽고 현재 섬/지도 또는 editor의 누락 seed를 반영한 뒤 Create 이후 현재 manager/current를 재조회해 쓴다. 진단 예외 전 scope/version·선택·부분 출력·난수를 되돌리지 않는다.

## 공개 CPP 접두50사례

수정 없는 실제 NativeFortSnapshot.cpp의 공개 SnapshotNativeBattle을 실행했다. 실제 Client/Player/RawSurfaceStorage·Template와 같은 입력을 설치하고, Objects/Territory 뒤 실제 Money 저장을 마친 다음 Mission getter에서 관측용 예외로 중단했다. Money4BYTE와 생성/최종 난수로 대상 접두의 정상 복귀를 구별하며 전체 Native 저장 완료로 세지 않는다. 게임/GUI/음향·파일 저장은 실행하지 않았다.

50사례/1,350행에서 모든 Terr00~19·Chaff·Territory·Money, Temp의 pos/end/부분 BYTE, 현재 owner·공유 version/scope/게임 난수·진단과 실패를 대조했다. Fort/Chaff·섬 없음·Robust 거부/VT/벌룬 프레임·buried/추가 flags·free/dead/void·QA/프레임/Count·owner/진단/예외·재귀 내용물/세계 플래그/순환·Bridge/Dais·battle mask·editor seed·지도 mode 진단/복구·record 부재·signed 섬 count/범위·짧거나 없는 Territory·넓은 지도·원래/현재 owner·없는 섬·Template owner를 포함한다. typed end를 줄인 두 입력은 선행 섹션 선택이 canonical end를 복원해 읽기 진단을 유발하지 않는 결과로 기록했다.

실패한 첫 청크는 countWORD를 예약한 뒤 마지막 쓰기에 도달하지 않을 수 있다. CPP 미초기화 할당의 이2BYTE(Temp+2,+3)만 관측의 명시 hole 비트와 함께0으로 마스크한다. 다른 부분 출력과 주변 BYTE는 모두 비교한다. 정상 청크의 countWORD는 마스크하지 않는다. 원문이 쓰지 않은 힙을0으로 썼다고 판정하지 않는다.

fixture는 `elecpj/tests/fixtures/native-fort-objects-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `8846f2111b896af2c565418f52f937f7f11332a98dfe527f27c75a1ae6359ef2`다. 직접 CPP 의존/라이브러리/EXE/DLL·독립 입력/프로브/수집기/CMake 해시와 LF checkout을 보존한다. 기존 fixture·CPP 제품·원본/CD는 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-objects-oracle -B elecpj/out/e1751-native-objects -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1751-native-objects --config Release
node elecpj/tools/native-fort-objects-oracle.mjs elecpj/out/e1751-native-objects/Release/native-fort-objects-oracle.exe 새TSV
```

## 실제 Client와 검사

실제 일반 Fort 준비의 World 없는 Client/facade에서 같은 Pool에 명시 객체/표면을 설치하고 현재 Hash·섬/청크로 Terr00과 Territory를 저장했다. 실제 TYPE에서 객체를 선택해 Terr00의 객체 수/좌표/종류와 현재 청크의6BYTE 반영을 확인했다. 공유 version/scope·State/다음 State·난수 무소비와 World 없음을 유지하고 검사 슬롯/Hash/섬/청크만 정리했다. 최종 Client 반납 뒤 두 저장 요청은 거부한다.

별도 실제 Template/지도 검사로 mode 진단이 지도를 교체하면 같은 원문 위치에서 새 지도와 첫 record를 조회하는지 확인했다. 최종 집중3/3(5.6693459초), Node22 집중2/2(2.6234463초)을 통과했다. 관련75/75(31.3849749초)·웹 분리2/2(6.8715795초)와 lint를 통과했다. Electron renderer/host 빌드는67.863/15.432초에 성공했고 번들은6,369,131BYTE다. 모두 실패·취소·미실행·todo0이다. 실제 공격/포획/희생/승리는 수행하지 않았다.

NativeFortSnapshot은 Money/Mission/Badges·State/파일 Notify와 전체 부모(d)가 남아 partial이다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지하며 공유 웹 소스/번들은 변경하지 않았다. 다음 정기 전체는 Electron E1753·웹 Node26/Node22 E1752다.

Git 제외 로그는 `elecpj/out/e1751-{cpp-configure,cpp-build,cpp-focused,focused,node22,lint,build,related,separation}.log`다. 수집 전 실험은 최종 fixture를 대체하지 않는다.
