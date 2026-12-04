# E1739 — CS 이미지와 Animator TYPE

EL-9c3b2b3을 구현했다. `ClientChallengeImages.cpp`(`f49b3c24b`)의 CopyImage/ConvertImage와 현재 IslandAnimatorType52·CameraAnimatorType53을 같은 ClientChallengeGlobals에 연결했다. 이미지의 두 포인터는 E1738의 장기 가변 배열 저장소를 사용하고 crop/RLE는 공유 제품 `RawImage`를 재사용한다. 별도 대표 파일을 port로 바꿨다. 실제 메타 장면의 표시/입력 caller와 투영 계산은 EL-9d에 남는다.

## 깊은 복사와 부분 상태

CopyImage는 먼저 대상 ClearArray를 실행한 뒤 현재 source의 폭/높이를 읽는다. 자기 복사는 두 포인터/폭/높이가0이 되고 옛 +10 shapeSize가 남는다. bitmap 크기는 uint32 곱셈 감김을 유지한다. 실제 할당 뒤 높이→포인터→폭을 쓰고 현재 source 포인터를 다시 조회한다. shape는 source 포인터가 비영일 때만 크기를 복사하고 signed 크기가 양수일 때만 할당한다.

전체 source/target 길이를 미리 검사하거나 복사본으로 바꾸지 않는다. DWORD를 모두 읽은 뒤 네 BYTE를 쓰고 마지막0~3BYTE를 순서대로 복사한다. 짧은 source/미등록 포인터/할당 실패에서도 이미 공개한 포인터·크기·부분 payload를 보존한다. target가 이미 소유한 두 배열은 원문 ClearArray가 순서대로 반납하고, 해제 실패 뒤 새 복사를 진행하지 않는다.

## 기존 변환과 같은 소유자

ConvertImage의 bitmap은 값으로 받은 폭/높이/소유 픽셀을 고정한다. 진단 callback이 외곽 원본 bitmap을 바꿔도 같은 입력을 계속 쓴다. 기존 bitmap 비영은 원문의 복귀형 `imageBits == NULL` 진단을 호출하며 두 이전 포인터를 선행 ClearArray하지 않는다.

입력 bitmap 할당→포인터/원래 크기→실제 픽셀 복사→기존 RawImage crop/RLE→shapeSize→shape 할당/복사→crop 크기→현재 bitmap 반납/포인터0 순서다. 기존 shape·진단 정상 복귀 뒤 덮인 옛 bitmap은 원문처럼 자동 정리하지 않는다. 남은 등록 배열은 최종 Client 반납까지 보존한다. 변환의 크기 오류·짧은 헤더·할당 실패가 발생한 위치에서 아직 쓰지 않은 필드는 그대로 남는다.

현재 두 Animator TYPE는 DWORD 저장소에 둔다. Prepare/Reset·일반 메뉴·World 수명과 독립이고 최종 Client 반납 뒤 접근을 막는다. 동일 숫자의 CS/배열 토큰이 서로 다른 주소공간이라는 E1738 계약도 유지한다.

## 실제 CPP 관측

새 콘솔 프로브가 제품 ClientChallengeGlobals.cpp·ClientChallengeImages.cpp·RawImage.cpp·RawChallengeState.cpp·NativeMetaProjection.cpp를 직접 컴파일한다. nothrow new[]에서 미작성 A5와 선택한 한 번의 NULL 실패만 공급하고 제품 결과/쓰기는 대체하지 않는다. 정상 new[]/delete[] 쌍을 사용한다. 게임/창/소켓은 열지 않는다.

복사19·변환16, 총35사례/455행이다. 빈/한쪽/양쪽 이미지·기존 대상 반납·자기/겹친 헤더·DWORD/남은 BYTE·짧은 bits/shape·미등록 포인터·0/음수 shapeSize·0/감긴 bitmap 크기·짧은 헤더·bitmap/shape 할당 실패, crop/비crop·빈 bitmap·기존 두 포인터·진단 없음/실패/외곽 입력 변경·잘못된 크기·현재 TYPE/Reset을 포함한다. 전체 두 헤더/앞뒤 backing·배열별 존재/길이/전체 BYTE·진단 trace·실제 할당 횟수와 TYPE를 비교한다. 해제된 span은 읽지 않는다. JS로 기대값을 다시 계산하지 않았다.

```powershell
cmake -S elecpj/tools/native-client-challenge-image-oracle -B elecpj/out/e1739-cs-image -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1739-cs-image --config Release
node elecpj/tools/client-challenge-image-oracle.mjs elecpj/out/e1739-cs-image/Release/client-challenge-image-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/client-challenge-image-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `9bd797619d2f5380f242f0235e290490a69235984a8a9da967fccf0cea333d2a`다. 제품 소스/헤더·독립 입력·빌드/수집 도구·라이브러리·EXE 해시를 기록하고 관측/입력 파일의 Git 바이트 규칙을 고정했다. E1738 전체 회귀 중 별도 프로브/입력을 준비하고 E1738 커밋 뒤 제품 JS를 구현했다. CPP 빌드는 경고/오류0이며 원본 파일·CPP 제품 소스·기존 fixture는 바꾸지 않았다.

## 검사와 후속

Node26 CS 집중13/13(3.314947초), Node22 이미지/배열/조회8/8(0.275291초), lint를 통과했다. 실제 Client 메뉴 복귀의 같은 shape/현재 두 TYPE 보존·최종 반납을 포함한 관련56/56(17.713299초), 웹 소스 분리2/2(3.357151초)도 통과했다. Electron renderer/host 빌드는 각각44.265/10.375초에 성공했다. 빌드가 host 번들을 정리하는 동안 해당 번들을 소비하는 시험을 실행하지 않았다.

대응표211행은 port95/adapt25/partial5/todo73/skip12/-1, 경계57파일/직접 throw29곳·15파일로 원천과 일치한다. 공유 웹 소스/번들은 바꾸지 않았다. 마지막 정기 Electron 전체는 E1738 948/948이며 다음 E1741, 웹 Node26 전체는 E1740·Node26→Node22는 E1744다. 실제 게임 창·공격/포획/희생/승리 시험은 실행하지 않았다.

다음은 EL-9c3b3 FortDescend/Territory다. 메뉴/로비·메타19/28~33과 실제 투영/이미지 표시·World 인계·두 창 재송신/만료는 별도 미완료다. Git 제외 로그는 `elecpj/out/e1739-{cpp-configure,cpp-build,focused,node22,lint,build,related}.log`다.
