# E1744 — NoWorld 저장의 내용물·공간 cursor

EL-9c3c2a3의 NativeContentCursor와 청크 저장 공간 cursor를 구현했다. 내용물 cursor는 같은 Pool/현재 권한·checking·Content TYPE를 빌리며 생성에서 첫 후보까지 진행한다. 공간 cursor는 같은 Pool/Hash/TYPE와 기존 RawCursorPosition 절삭·RawCarrierDropPoint snap·FortSaveCoordinate·RawSquidFinder를 사용한다. World/Session·loaded·후보 목록 사본을 만들지 않는다.

자연 Client와 facade의 `createFortContentCursor(parent)`·`createFortChunkCursor(area)`에 연결했다. CPP의 실제 Client Storage::ContentType는 연결된 같은 finder DWORD를 읽는다. 이에 맞춰 실제 Client 공장은 gameplay.finder.containedType getter를 명시 전달한다. 독립 관측 저장소의 로컬 containedType6과 구별한다. 실제 Client 시험에서 storage.containedType6을 그대로 둔 채 현재 finder 값을7로 바꾸어 이미 만든 cursor가 읽는지 확인했다.

## 현재 값과 실패 순서

내용물 생성자는 DWORD 부모 SID를 WORD로 자르기 전에 실제 Pool 범위를 검사한다. 부모0에 새 비영 자격을 붙이지 않는다. 현재 checking과 dead 상태·현재 boss의 진단 관문을 거친 뒤 부모 head WORD를 다시 읽는다. 진단의 정상 복귀에서 바뀐 head/Content TYPE를 그대로 사용하고 예외를 숨기지 않는다.

각 Next는 current를0으로 만든 뒤 후보를 방문한다. next WORD를 반환 전에 저장하고 후보마다 현재 TYPE를 비교한다. free/dead/void·다른 타입을 별도 유효성 규칙으로 바꾸지 않는다. 저장된 next는 반환된 후보의 링크가 바뀌어도 유지된다. 아직 보지 않은 후보 TYPE와 현재 Content TYPE는 방문 때 읽는다. 순환·범위 부족은 실제 방문 위치에서 실패한다. 중첩 cursor마다 current/next/방문 표를 독립 보관한다.

공간 cursor는 현재 사각형의 lower 절삭/upper snap을 원문 순서로 실행한 뒤 실제 Finder Begin(flags0)을 사용한다. 반환된 후보만 current에 보관하고 Next에서 기존 Finder를 진행한다. 아직 보지 않은 후보 좌표/TYPE와 이후 버킷 머리가 바뀌면 현재 값이 반영된다. 후보를 미리 수집하거나 정렬하지 않는다.

## CPP 관측

관측 프로그램이 NativeFortSnapshot.cpp의 실제 정의를 같은 번역 단위에 포함한다. 내부 익명 이름공간의 NativeContentCursor에 공개 constructor/Current/Next만 호출한다. 제품 코드를 복사하거나 private을 public으로 바꾸지 않는다. 공간 관측은 실제 CPP RawCursorPosition/RawCarrierDropPoint/FortSaveCoordinate와 RawSquidFinder를 조합한다. 장기 RawSurfaceStorage·ClientGameplayGlobals·Pool/Hash도 실제 CPP이며 다섯 슬롯과 TYPE/좌표/링크만 독립 입력이다. 게임/화면/World·음향을 실행하지 않는다.

28사례/28행에서 전체 후보 순서·예외 여부·진단 trace·현재 Content TYPE를 비교한다. SID는 부모/네 후보의 역할1~5로 정규화한다. 정상/빈 목록·타입8/전체 DWORD106h·free 후보·부모0/범위 밖/65536·나쁜 next·순환·dead/high checking/boss·진단 head/TYPE 변경/예외·저장된 next/head·후보 TYPE 변경·중첩과 공간 일반/소수/음수/경계·현재 좌표/버킷/TYPE 변경을 포함한다.

```powershell
cmake -S elecpj/tools/native-fort-cursor-oracle -B elecpj/out/e1744-native-cursor -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1744-native-cursor --config Release
node elecpj/tools/native-fort-cursor-oracle.mjs elecpj/out/e1744-native-cursor/Release/native-fort-cursor-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/native-fort-cursor-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `9a9f75c7754e034c9c9d74936cdac804175856dc33a06ee88baa42941aec1898`이다. 실제 CPP 직접 의존·라이브러리·EXE/DLL·수집기·프로브·독립 입력/빌드 해시를 기록하고 LF checkout을 고정한다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

## 집중 검사와 자연 Client

CPP 집중1/1(0.4566408초), 현재 일반 Fort의 World 없는 자연 Client를 포함한 최종 집중2/2(9.2217321초), Node22 집중1/1(0.8435862초)를 통과했다. 실제 Client에서 같은 Pool과 해시를 사용하고 선행 next/현재 finder TYPE를 확인했다. State next·World는 그대로이며 최종 Client 반납 뒤 새 cursor 공장을 거부한다. 이 cursor는 CPP와 같이 한 동기 저장 호출 동안 장기 자료를 빌린다.

## Electron 전체 회귀

lint와 Electron renderer/host 빌드63.650/15.861초를 통과했다. 번들은6,349,215BYTE다. 정기 Electron 전체964/964(450.2213793초)를 통과했으며 실제 Client·메타·편집·저장·CS·UI 등 관련 검사도 포함한다. 실패·취소·미실행·todo는0이다.

## 웹 Node26 전체 회귀

Electron 전체 뒤 Node26 v26.13.0 전체7,171/7,171(729.4456382초)을 순차 통과했다. 실패·취소·미실행·todo는0이며 웹 신선도·Electron 분리 검사도 포함한다.

## 웹 Node22 전체 회귀

웹 Node26 전체 뒤 Node22 v22.23.3 전체7,171/7,171(579.1339231초)을 순차 통과했다. 실패·취소·미실행·todo는0이다. 세 전체 검사는 서로 및 실제 창 시험과 병행하지 않았다. 다음 Electron 전체는 E1747, 웹 Node26은 E1748, Node22는 E1752다.

기본/Deck/Core·객체/지형·전체 Native 저장/Notify는 c3c2b~d에 남아 NativeFortSnapshot 행은 partial이다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지한다. 공유 웹 소스/번들은 바꾸지 않았다. 이번 단위는 실제 공격/포획/희생/승리를 실행하지 않는다.

Git 제외 로그는 `elecpj/out/e1744-{cpp-configure,cpp-build,focused,natural-client,node22,lint,build,electron-full}.log`와 `webpj/extracted/e1744-{node26,node22}-full.log`다.
