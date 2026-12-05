# E1746 — NoWorld 현재 Deck 메모리와 갱신

EL-9c3c2b2의 Native GetDeck/DeckCount·Append/Activate·Allowed·FactoryProducts·RefreshDeck을 구현했다. 자연 Client와 facade의 `createFortProductionDeck(restrictions)`가 같은 Player+68·장기352BYTE 블록·Pool/TYPE/공장 목록·현재 설정·256DWORD 금지표를 빌린다. constructor는 새 Deck을 만들지 않으며 Get에서 실제 현재 포인터를 조회하고 필요한 최초 할당만 수행한다. 임시 RawProductionDeck의 소멸로 기존 블록을 반납하지 않는다.

## 현재 조회와 부분 효과

count는 signed DWORD로 반복 조건마다 읽는다. Append는 중복/용량 진단 뒤 현재 count로 항목 주소를 선택하고 원문5BYTE와 가중합/count를 순서대로 쓴다. Activate는 첫 BYTE 일치에서 signed power를 복구/증가한다. 기존 BYTE와 전체 타입 DWORD의 비교를 유지한다. 음수 count는0으로 정상화하지 않고 물리 범위 부족은 선택된 위치에서 실패한다.

Refresh는 모드 진단과 현재 mission/FullDeck 반환 뒤, 기존 power만-1로 표시하고 합계를0으로 만든다. 현재 getTeleportTechFree와 실제 무료 기술 TYPE를 읽고 현재 공장 목록의 count/배열·소유자/TYPE를 다시 조회한다. 일반 Factory는 원문 부류와 두 VT를 확인한 뒤 실제 내용물 cursor를 사용한다. 제품 mode0은 금지 여부를 조회하되 그 결과로 Deck 활성화를 생략하지 않는다. Temple 제품은 Allowed가 참일 때 현재 제품 TYPE를 다시 읽는다. 모든 진단의 정상 복귀 뒤 현재값 재조회와 예외 전 부분 효과를 보존한다.

압축은 같은5BYTE를 먼저 목적지로 복사한 뒤 원래 power의 부호를 판정하며 비활성 꼬리를 지우지 않는다. 마지막 합산만 시작 당시 count를 고정하고 양수 power의 chance를 더한다. 원문255DWORD 중복 표를 넘는 kind255는 활성화 효과 뒤 물리 범위에서 실패한다.

## 공개 CPP Battle 접두

실제 NativeFortSnapshot.cpp를 직접 컴파일하고 공개 SnapshotNativeBattle을 호출했다. 실제 ClientPlayerRecords 초기화와 ProductionDeckMemory의 같은 블록, RawSurfaceStorage/Pool·공장/내용물·ConfigInterface를 사용한다. 초기 할당에는 명시0xa5 입력을 주고 원래 초기화 뒤 기존 항목/메타를 입력하므로 미정 힙을 고정값으로 대체한 기대 계산이 아니다. 이후 Native가 같은 블록을 갱신한다.

Deck 뒤 Objects의 첫 Terr00 생성 수명이 바뀌는지 기록해 Deck 접두의 정상 복귀를 구별한다. 전체 Native는 후단에서 중단되며 그 예외와 표식을 별도 outer 행에 남긴다. 전체 저장 완료로 세지 않는다. 게임/화면/음향·파일 저장은 실행하지 않는다. 테스트의 저장 직렬화는 기존 순수 Deck writer를 조합하며 제품의 실제 Deck 저장 부모 연결은 b3에 남는다.

31사례/124행에서 전체352BYTE·저장 접두·진단 trace·성공/부분 실패를 대조한다. 정상/빈/음수 count, FullDeck/mission, 무료 기술/금지표, Temple/금지/진단 후 TYPE 확장과 현재 제품 변경, 두 Factory VT/중복/금지/다른 소유자/부류 아님/잘못된 VT·TYPE, 제품 flag/다른·전체 DWORD Content TYPE/kind0·255·범위 밖, 종속 순환/dead 진단/head 변경, 공장 count 음수/용량 초과, 모드 진단/복구를 포함한다.

```powershell
cmake -S elecpj/tools/native-fort-deck-oracle -B elecpj/out/e1746-native-deck -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1746-native-deck --config Release
node elecpj/tools/native-fort-deck-oracle.mjs elecpj/out/e1746-native-deck/Release/native-fort-deck-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/native-fort-deck-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `1110aa8db9dc95ce3a043cf4d44995db7bb43a3b8679a769d12416a0fabe4b20`이다. 실제 직접 CPP 의존·라이브러리·EXE/DLL·독립 입력·수집기·빌드 해시를 기록하고 LF checkout을 고정한다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

## 자연 Client와 검사

World 없는 실제 일반 Fort 준비 뒤 같은 Player 블록/토큰과 금지표를 빌리는지 확인했다. Append/Activate 뒤 현재 금지표 변경을 읽고, 실제 설정을 바꾸어 Refresh해도 같은 블록을 유지한다. 현재 무료 기술이 금지돼 있어도 원문 분기처럼 추가하며 State next·World는 유지한다. 잘못된 폭의 금지표와 최종 Client 반납 뒤 새 공장 요청은 거부한다.

CPP 집중1/1(0.386419초), 자연 Client 포함 최종 집중2/2(3.39099초), Node22 집중1/1(0.5914008초), lint를 통과했다. Electron renderer/host 빌드는42.536/10.086초에 성공했다. 관련 회귀59/59(19.4658284초)·웹 분리2/2(2.0839487초)도 통과했다. 모두 실패·취소·미실행·todo0이며 Electron 번들은6,356,438BYTE다. 다음 정기 전체는 Electron E1747·웹 Node26 E1748·Node22 E1752다.

NativeFortSnapshot은 여전히 partial이며 제품 Deck writer(b3)·기술/Core·SP(b4)·객체/지형·전체 저장/Notify(c~d)는 후속에 남는다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지한다. 공유 웹 소스/번들은 바꾸지 않았다. 실제 공격/포획/희생/승리 시험은 이 단위의 대상이 아니다.

Git 제외 로그는 `elecpj/out/e1746-{cpp-configure,cpp-build,focused,natural-client,node22,lint,build,related,separation}.log`다.
