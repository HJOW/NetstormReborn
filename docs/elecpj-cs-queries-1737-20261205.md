# E1737 — CS 스칼라·조회와 투영 초기값

EL-9c3b2b1을 구현했다. `ClientChallengeGlobals.cpp`(`230528e31`)의 현재 geometryMode/존161·참가자108·전투109 TYPE, 같은 Projection 참조, peer 주소·참가자 검색/이름·전투 빈칸·버전 집계를 이식했다. `NativeMetaProjection.cpp`(`aebe0f128`)는 카메라/기준값 초기 물리만 이식했으며 실제 투영·보정은 EL-9d에 남아 partial이다. 가변 배열/헤더(b2b2)와 별도 `ClientChallengeImages.cpp`(b2b3)는 미완료다.

## 같은 현재 값과 뷰

CS의 생성/Reset·다른 현재 토큰 선택에서도 같은 투영·카메라·스칼라를 유지한다. geometryMode/TYPE와 애니메이션/보정 플래그는 DWORD, 기울기·높이·두 기준값은 실제 float32 뷰에 저장한다. 카메라 각도는 보호 PE의 double `3fe921fb60000000`이며 pi/4로 바꾸지 않는다. 초기 높이0·애니메이션0·보정0·기준 높이22/배율1이다.

subscriber 검색은 active/비영 관문 없이0..39의 첫 일치다. 실제0번과 미발견 null을 구별한다. 이름 조회는 인덱스 진단 복귀 뒤 현재 CS를 다시 읽고 active면 같은40BYTE 읽기 뷰, 비활성이면 같은 정적 NUL1BYTE를 반환한다. 이름 내용/NUL을 먼저 검사하거나 문자열로 복사하지 않는다.

peer 주소는 current0일 때 packet보다 먼저 반환한다. 현재 참가자의 subscriber가 일치하면 packet 번호와 current를 다시 조회한 뒤 주소44BYTE 꼬리에 NUL까지 한 BYTE씩 쓴다. len 필드·active·phase·주소 접속 parser를 선행 관문으로 추가하지 않는다. 입력/대상 겹침도 사본으로 바꾸지 않으며, source를 먼저 읽고 실제 목적지 범위를 검사한다. 실패 전 쓴 접두와 기존 NUL 뒤 꼬리를 보존한다.

## 전투 집계의 캡처 물리

빈칸은 같은 전투의 여덟 playerId DWORD가 정확히0인 개수다. 버전 집계는 무효 전투 진단을 current CS 조회보다 먼저 수행한다. 유효 전투의 span을 한 번 캡처한 뒤 active 진단이 current를 교체해도 같은 CS의 전투/참가자로 계속 집계한다. 명시 span 오버로드는 current0에서도 실제21328BYTE 입력을 사용할 수 있다.

슬롯0..7의 상한WORD 뒤 하한WORD를 읽고 참가자 active를 걸러내지 않는다. 최대 초깃값FFFFFFFF와 최소256·signed 최대 비교·최종 최소+1c→최대+18 DWORD 쓰기 순서를 유지했다. 잘못된 참가자/범위/진단 실패가 생기면 아직 쓰지 않은 결과를 성공값으로 덮지 않는다.

## 실제 CPP 관측

새 콘솔 도구가 제품 ClientChallengeGlobals.cpp·RawChallengeState.cpp·NativeMetaProjection.cpp를 직접 컴파일하고 나머지만 기존 CPP 라이브러리에 링크했다. 창/게임/소켓은 열지 않는다.45사례/315행의 전체 현재/이전 CS, packet, 반환 이름의 BYTE/CS 상대 위치, current, 진단 trace, 스칼라/투영 저장 비트를 비교한다.

사례는 초기/변경 스칼라·Reset 보존, subscriber0/중복 비활성/마지막/미발견, active/비활성/NUL 없는 이름·인덱스/진단 실패·진단 뒤 current 교체, 주소 불일치/빈/짧음/44BYTE 초과/겹침, 빈칸, 비활성 전투·버전 상한/하한·무효 인덱스/참가자·짧은 span·캡처/외부 span을 포함한다. 기대 결과를 JS로 다시 계산하지 않았다.

```powershell
cmake -S elecpj/tools/native-client-challenge-query-oracle -B elecpj/out/e1737-cs-query -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1737-cs-query --config Release
node elecpj/tools/client-challenge-query-oracle.mjs elecpj/out/e1737-cs-query/Release/client-challenge-query-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/client-challenge-query-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `3ae142cf0ea41339a5e427d39350ceecb6c66a13e216ca26f3a25200c9801871`이다. 제품 소스/헤더·CPP 직접 입력·JS 외곽 입력·라이브러리·EXE 해시와 Git 바이트 보존 규칙을 기록했다. 최초 프로브의 중첩 std::array 추론 오류는 명시 형식으로 교정했고 최종 C++ 빌드는 무경고/오류0이다. 제품 소스/기존 fixture는 바꾸지 않았다.

## 검사와 후속

CPP45사례 집중3/3·기존 CS5/5를 양쪽 Node에서 확인했다. 실제 앱/메타/편집 Client 관련46/46(19.858665초), Node22 집중8/8(12.499481초)이 통과했다. 실제 메타 실패→일반 메뉴3/4에서도 같은 owner·투영/카메라·변경한 스칼라·참가자 이름 뷰가 보존된다. 이 검사는 참가자 입장/메타 장면 성공을 합성하지 않는다.

읽기 뷰의 alias 검사는 mutable Participant 기록을 바꾼 뒤 이름 뷰에서 같은 값을 읽는 방식으로 확인한다. CPP const 이름 뷰를 쓰기 API로 취급하지 않는다. 이 검사 입력 정리 뒤 최종 Node26 조회/실제 앱4/4(6.407202초)·Node22 조회3/3(0.440427초)도 통과했다. 최종 lint·Electron renderer/host 빌드·웹 정적 분리2/2(11.637859초)·대응표211행·경계57파일/29곳을 통과했다. 빌드와 실제 host 번들 소비 검사는 순차로 수행했다.

공유 웹 소스/번들은 바꾸지 않았다. 정기 Electron 전체는 다음 E1738, 웹 Node26은 E1740·Node26→Node22는 E1744다. 실제 게임 창은 열지 않았으며 공격·포획·희생·승리 검사는 하지 않았다.

다음은 가변 배열 토큰·현재 bytes·ClearArray의 두 free/네 DWORD 순서다. CS 이미지와 투영/메타 장면·제품 메뉴/두 창·FortDescend·World 인계는 별도 단위로 남는다. Git 제외 로그는 `elecpj/out/e1737-{cpp-configure,cpp-build,focused,related,node22,final-views,final-node22,lint,final-lint,build}.log`와 `webpj/extracted/e1737-separation.log`다.
