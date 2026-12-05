# E1752 — NoWorld Money/Mission/Badges 저장

EL-9c3c2d1의 저장 후단을 같은 현재 Client의 단일 게임 난수·Guide/Mission과 장기6160BYTE Badges 장부에 연결했다. `NativeFortTail`과 facade의 `saveFortMoney`·`saveFortMission`·`saveFortBadges`가 고정 stream을 사용한다. 전체 부모도 같은 stream 표와 Mission callback을 제공할 수 있다. World/loaded·현재 모드를 변경하지 않는다.

## 같은 현재 전역과 선택 수명

Money는 실제 게임 난수 Next(1010)1회와 기존 float32 writer를 사용한다. Mission은 현재 유무→이름→현재 토큰 재조회→선택한 토큰의 sequence/flags 순서를 유지한다. constructor는 CPP 값 복제처럼 callback 표만 복제하고 각 callback이 읽는 현재 자료는 복제하지 않는다. Native 이름 진단 `s` Template.cpp 0x9b와 Mission Create 전 `tm` 0x1e8을 현재 표시 장치로 전달한다.

실제 Guide getter는 기존 공유 서비스와 동일하게 현재 runtime의 saveToken·원문 BYTE 문자열·sequence/flags를 조회한다. 현재 runtime이 없거나 선택 토큰의 수명이 끝나면 물리 접근을 거부한다. 이름에 NUL을 추가하되 이름 자체의 최초 NUL 처리와 WORD 길이/전체 길이 쓰기는 기존 순수 부모가 수행한다.

Badges는 각 getter에서 같은 Client 장부를 조회해 첫 DWORD type 일치의 전체 count를 읽는다. type0~254·count 비0을 순회하며 낮은 count BYTE와 최초 예약한 count 주소를 사용한다. 현재 선택이 State로 바뀌어도 같은 Badges stream에 쓴다. Native 진단은 `tm` 0x412와 memstream.h 용량0x24다.

장부는 유효한 실제 Client 자격 확인 뒤 `app._clientFortBadges`가 없을 때 원래 RawFortBadgesGlobals CRT를 한 번만 구성한다. 이미 공유 서비스가 구성한 장부는 그대로 빌리고 재초기화하지 않는다. 전환/저장 때 장부 사본이나 별도 난수·Mission을 만들지 않는다.

## 공개 CPP Fort 대조

수정 없는 실제 NativeFortSnapshot.cpp와 공개 SnapshotNativeFort를 사용했다. 실제 Client/Template·Badges 장부와 유효한 선행 섹션을 설치하고, Notify의 파일 억제 헤더로 파일 저장을 생략했다. 정상 사례는 공개 CPP 부모가 정상 반환하지만 JS 대조 범위는 이 세 후단 본문이다. JS 전체 Native 저장 완료로 세지 않는다. 게임/GUI/음향은 실행하지 않았다.

24사례/144행은 정상·Mission 없음·빈/내장 NUL/상위 BYTE/누락 NUL/null 이름과 진단 예외, 첫 current 변경/이름 뒤 토큰 변경/삭제·필드 사이 현재 토큰 변경/flags 변경, 이름 길이와 stream 용량 경계/65,536BYTE, 빈 장부·count BYTE 감김·전체 DWORD type·첫 중복0·type0/254/255·음수 비트/count·28개 전부를 포함한다. 전체 Money/Mission/Badges와 조회 trace·현재 토큰/호출 수·게임 난수 최종 상태·Badges 새 생성 수명/부분 실패를 대조했다. 미초기화 힙 마스크는 사용하지 않는다.

fixture는 `elecpj/tests/fixtures/native-fort-tail-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `9bcfe833ea837e019a4cab4de30499a9031ac220a4afcf8e9ce2f7e9e03c3922`다. 직접 CPP 의존/라이브러리/EXE/DLL·입력/프로브/수집기/CMake 해시와 LF checkout을 보존한다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

```powershell
cmake -S elecpj/tools/native-fort-tail-oracle -B elecpj/out/e1752-native-tail -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1752-native-tail --config Release
node elecpj/tools/native-fort-tail-oracle.mjs elecpj/out/e1752-native-tail/Release/native-fort-tail-oracle.exe 새TSV
```

## 실제 Client와 검사

실제 일반 Fort 준비의 NoWorld Client에서 같은 장부를 조회/저장하고 실제 단일 난수로 Money를 썼다. Guide.begin으로 실제 Tutorial1 runtime만 구성한 뒤 Guide를 진행하지 않고 Mission 이름·sequence/flags를 저장했다. World 없음·현재 runtime/장부 포인터·State/다음 State·Mission 저장의 난수 무소비를 확인했다. Guide.close 뒤 이전 토큰 접근을 거부하고 빈 Mission을 저장하며 최종 Client 반납 뒤 모든 새 요청/getter를 거부한다.

별도 실제 Template 검사로 manager 진단의 복구·외부 callback 표 교체와 현재 섹션 변경을 확인했다. 집중4/4(3.52293초), Node22 집중3/3(0.6031211초)을 통과했다. Client 자격 확인 뒤에만 장부를 최초 생성하도록 초기화 위치를 정리했고 lint/최종 빌드(41.524/10.493초), 관련79/79(24.1500079초), 웹/EL 분리2/2(3.0321679초)를 통과했다. Electron 번들은6,371,529BYTE다. 정기 웹 Node26 전체7,171/7,171(524.1535969초)을 통과했으며 Node22 전체7,171/7,171(809.9418096초)도 순차 통과했다. 양쪽 모두 실패·취소·미실행·todo0이다. 다음 정기 웹 전체는 Node26 E1756, Node22 E1760이다. 실제 공격/포획/희생/승리는 수행하지 않았다.

NativeFortSnapshot은 State/파일 Notify(d2)와 전체 Fort/Battle/Current 결합(d3)이 남아 partial이다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지하며 공유 웹 소스/번들은 변경하지 않았다. 다음 정기 Electron 전체는 E1753이다.

Git 제외 로그는 `elecpj/out/e1752-{cpp-configure,cpp-build,focused,node22,lint,build,build-final,related,separation}.log`와 `webpj/extracted/e1752-node{26,22}-full.log`다. 수집 전 ChunkMap 크기 실험은 최종 관측에 포함하지 않았다.
