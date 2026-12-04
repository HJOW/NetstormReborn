# E1742 — NoWorld Fort 저장의 현재 가상 조회

EL-9c3c2a1의 `NativeFortSaveVirtual.cpp`(`8912d1ed1f3d890f226cb10416d65f0b513013df`)를 이식했다. 객체/내용물 Robust·HasLevel·Level은 현재 장기 Pool/TYPE/Hash/frames와 같은 GameAux를 빌린다. 자연 Client와 facade의 `createFortSaveVirtual()`가 한 동기 저장 호출에 사용할 조회기를 만든다. 새 World/Session·Runtime·loaded 자격·가상 생성/삭제·권한 초기화를 요구하지 않는다.

전체 NativeFortSnapshot은 여전히 partial이다. 같은 Template/현재 stream/State Get·순수 cursor는 a2~3, 기본/Deck/Core·객체/지형·전체 부모와 통지는 b~d에 남는다. 기존 Session 공개 저장의 loaded/World 조건을 변경하지 않았다.

## 현재 조회와 실패 순서

ObjectRobust는 현재 VT를 확인한 뒤 아홉 거부표를 먼저 처리한다. 이 분기는 TYPE255여도 TYPE를 조회하지 않고0을 반환한다. 두 벌룬 VT는 현재 signed frame이 현재 코드 개수보다 작은지만 검사하므로 음수 frame도 그대로 참이다. 나머지는 현재 TYPE의 flags1 `20000000`을 읽는다. VT/TYPE/frames의 실제 물리 범위 부족은 선택된 위치에서 실패한다.

ContentRobust는 list flags 하위 BYTE의 `80` 진단을 실행하고 정상 복귀 뒤 현재 BYTE를 다시 읽어 `34` 마스크를 판정한다. 진단 callback의 값 변경과 예외를 되돌리지 않는다. HasLevel과 일반 Level은 기존 RawSquidLevel의 항상 참 OR 조건과 현재 상태 BYTE 상위3비트를 공유한다. free/dead/contained를 별도 자격으로 추가하지 않는다.

Level의 제단 분기는 현재 Dais TYPE, signed DWORD 범위의 현재 float 좌표를 0방향으로 절삭한 칸, 현재 TYPE flags2에 따른 검색 시작 단계와 기존 RawSquidFinder를 사용한다. 현재 후보 TYPE가 같은 첫 Dais의 Level을 재귀 호출한다. 없는 후보는0이다. 다이스는 실제 프레임 코드 방향 N/M/L을 각각1/2/3으로 처리하고, 그 밖은 frame64·120 경계로1/2/3을 반환한다. 현재 코드 범위 확인이 선행하므로 음수/배열 끝 frame은 실패한다. 순환 표식은 호스트 조회 사슬만 보호하며 정상/예외 복귀 모두 제거한다. 게임 전역은 복구하지 않는다.

## CPP 관측

실제 NativeFortSaveVirtual.cpp를 직접 컴파일하고 기존 라이브러리의 실제 RawSurfaceStorage·SidPool·RawSquidLevel·RawSquidFinder·RawPathAnimation을 사용했다. 각 사례의188 TYPE·160 코드·모양 배열과 실제 두 할당 슬롯·공간 해시만 외부 입력으로 구성한다. 게임/창/World/Session·음향은 실행하지 않는다. 가상 조회의 결과를 callback으로 대체하지 않는다.

54사례/162행의 네 조회 결과·예외 여부·진단 trace·현재 Dais TYPE·예외 뒤 재호출 결과와 두 슬롯의 전체50BYTE를 비교한다. 거부9표/TYPE255·두 벌룬/음수/끝 프레임·내용물 각 마스크/진단 값 변경/실패·free Level/HasLevel·없는/범위 밖 SID·현재 VT/TYPE 오류·다이스 방향/63·64·119·120/잘못된 frame·제단 비표면/표면/없는/다른/변경된 TYPE·NaN/큰 좌표·재귀 순환과 정상 재호출을 포함한다. 실제 CPP의 제단 검색 성공은1, 후보 부재는0, 순환 예외 후 일반 Level 재호출은7로 관측했다.

```powershell
cmake -S elecpj/tools/native-fort-save-virtual-oracle -B elecpj/out/e1742-native-save-virtual -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1742-native-save-virtual --config Release
node elecpj/tools/native-fort-save-virtual-oracle.mjs elecpj/out/e1742-native-save-virtual/Release/native-fort-save-virtual-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/native-fort-save-virtual-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `f6c0c51d2ca5a55d7df1703660e1682c68443edc6de4d0dcfc37ea17fa5ecc37`이다. 새 파일만 쓰는 수집기에 실제 CPP 직접 의존·라이브러리·EXE/DLL·프로브·독립 입력·수집기·CMake 해시를 기록했다. 입력 파일은 LF checkout으로 고정한다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

## 자연 Client와 검사

World가 없는 실제 Client에서 같은 저장소/현재 전역으로 직접 조회하고, 별도 일반 Fort 준비 뒤 실제 네트워크 Client facade의 공장도 호출했다. 같은 슬롯 상태 BYTE를 바꾸면 같은 조회기의 결과가5에서6으로 바뀐다. World와 같은 State next는 그대로이며 최종 Client 반납 뒤 새 공장을 거부한다. 조회기 자체는 CPP와 같이 동기 호출 동안 장기 owner를 빌리는 순수 어댑터이며 게임 자원을 생성/반납하지 않는다.

CPP 집중과 직접 자연 Client2/2(4.6735335초), 공장을 포함한 최종 집중3/3(5.9291901초), Node22 집중2/2(18.8304155초), lint를 통과했다. Electron renderer/host 빌드는 각각63.657/12.762초에 성공했고 번들은6,345,726BYTE다. 실제 네트워크 Client/일반 Fort/CS/옵션 창/대응표·경계 관련48/48(21.3632227초)도 통과했다. 웹 분리2/2(2.3081991초)도 통과했다. 실패·취소·미실행·todo는0이다. 빌드와 host 번들 소비 검사는 순차로 수행했다. 이번 단위의 정기 전체 회차는 아니며 마지막 Electron 전체는 E1741 955/955, 다음 Electron 전체와 웹 Node26→Node22는 E1744다.

대응표는 NativeFortSnapshot의 partial 행에 실제 가상 조회 출처/대상을 추가했으며211행 port98/adapt25/partial5/todo70/skip12/-1을 유지한다. 웹 경계57파일/직접 throw29곳·15파일도 유지한다. 공유 웹 소스/번들은 바꾸지 않았다. 실제 공격/포획/희생/승리 시험은 이 순수 조회 단위의 대상이 아니다.

Git 제외 로그는 `elecpj/out/e1742-{cpp-configure,cpp-build,focused,natural-client,node22,lint,build,related,separation}.log`다.
