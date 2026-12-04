# E1738 — CS 가변 배열과 순차 해제

EL-9c3b2b2를 구현했다. `ClientChallengeGlobals.cpp`(`230528e31`)의 AllocateArray·ArrayBytes·ClearArray까지 이 대표 파일의 본문을 완료해 대응표를 port로 바꿨다. 별도 `ClientChallengeImages.cpp`의 CopyImage/ConvertImage·Animator TYPE는 E1739, 실제 투영/보정과 메타 소비자는 EL-9d에 남는다.

## 같은 Client의 독립 할당

CS 객체와 가변 배열은 각각1에서 시작하는 별도 DWORD 토큰/저장소를 가진다. 현재 CS0·잘못된 current99에서도 배열 할당/조회/반납을 할 수 있다. 실제0BYTE 할당은 비영 토큰과 빈 뷰를 반환하며 포인터0·미등록·해제된 포인터와 구별한다. 할당 실패는0을 반환하고 다음 토큰을 소비하지 않는다. 신규 할당의 성공과 폭을 확인한 뒤에만 등록한다.

JS 기본 공급자는 Uint8Array를 사용한다. 그 초기0은 호스트 할당의 차이이며 원문이 작성한 바이트로 주장하지 않는다. 명시 공급자의 미작성 BYTE/offset을 그대로 보존하고 같은 뷰를 빌린다. size_t는64비트 감김을 유지하고 JS가 표현/할당할 수 없는 크기는 nothrow 실패0으로 처리한다. 공급자의 잘못된 폭·다른 예외·할당 도중 Client 반납은 성공 토큰을 공개하지 않는다.

CS Prepare/Reset·일반 메뉴 준비에서 배열을 일괄 반납하지 않는다. 기존 배열은 ClearArray 또는 최종 Client 반납까지 같은 장기 owner에 남는다. 실제 메타 실패20→메뉴3/4 시험에서도 같은 배열/변경한 바이트를 보존하고 최종 Client dispose 뒤 조회를 거부한다.

## 두 free 뒤 네 DWORD

ClearArray는 먼저 실제16BYTE 헤더 폭을 검사한다. +0 포인터를 읽고 비영이면 해제한 뒤 +4를 다시 읽어 해제한다. 둘 다 성공해야 +0→+4→+c→+8 순서로 DWORD를0으로 쓴다. +10을 포함한16BYTE 뒤의 꼬리와 앞뒤 다른 메모리는 보존한다.

중복 포인터는 첫 해제가 성공하고 둘째가 실패한다. 잘못된 둘째 포인터도 첫 배열은 이미 해제되고 헤더는 원래 값 그대로 남는다. 되돌리기·중복 무시·누락 포인터의 빈 배열 합성은 하지 않는다. 짧은 헤더는 해제 전 실패하고, 성공한 헤더에 다시 ClearArray를 호출하면 NULL 두 개를 건너뛴다. 다른 살아 있는 배열 내부나 실제 CS 기록 내부의 헤더 뷰도 같은 바이트를 수정한다. 자기 자신을 free한 헤더를 계속 읽는 C++ 미정의 동작은 시험 입력으로 사용하지 않았다.

## 독립 CPP 관측

제품 ClientChallengeGlobals.cpp·RawChallengeState.cpp·NativeMetaProjection.cpp를 직접 컴파일하고 기존 CPP 라이브러리에 링크하는 콘솔 프로브를 만들었다. 게임/창/소켓은 열지 않는다. nothrow new[] 경계에서 미작성 BYTE 입력 A5와 NULL 실패만 공급한다. 정상 throwing new[]에 할당을 위임하므로 제품의 delete[] 수명과 맞는다. 제품의 쓰기/반환값을 대체하거나 JS로 기대값을 계산하지 않았다.

25사례/200행은0/1/16BYTE·연속/실패 후 재시도·size_t 최대, NULL/한쪽/양쪽 해제·중복·첫/둘째 미등록·짧은 헤더·두 번 정리·해제 포인터 재시도·뒤 신규 할당, 배열/CS 내부 헤더, 독립 current·Reset·미작성 BYTE·기존 할당 후 실패를 포함한다. 전체 헤더/저장소/현재 CS·토큰별 존재/길이/전체 BYTE를 비교한다. 해제된 span은 읽지 않고 등록 조회 실패로 관측한다.

```powershell
cmake -S elecpj/tools/native-client-challenge-array-oracle -B elecpj/out/e1738-cs-array -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1738-cs-array --config Release
node elecpj/tools/client-challenge-array-oracle.mjs elecpj/out/e1738-cs-array/Release/client-challenge-array-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/client-challenge-array-cpp-20261205.tsv`와 `.tsv.json`이다. SHA-256은 `7a9760bff714345f89a97ad164b63e44308c4932bde8f27c66ef20f9740414fc`이며 소스/헤더·독립 입력·빌드 파일·라이브러리·EXE 해시와 Git 바이트 보존 규칙을 기록했다. 기존 fixture·원본 파일·CPP 제품 소스는 수정하지 않았다. 최초 프로브의 int→BYTE 경고를 명시 uint8_t 입력으로 고쳤고 최종 빌드는 경고/오류0이다.

## 검사

Node26 CS 관련 집중11/11(17.335243초), Node22 배열/조회6/6(0.469511초)이 통과했다. lint의 빈 catch 지적은 의도 설명 주석으로 고쳤고 최종 lint를 통과했다. Electron renderer/host 빌드는 각각61.799/17.681초에 성공했다. 대응표211행은 port94/adapt25/partial5/todo74/skip12/-1, 경계57파일/직접 throw29곳·15파일로 원천과 일치한다.

정기 Electron 전체948/948(492.855969초), 실제 메타 실패→일반 메뉴의 장기 배열 보존/최종 반납과 웹 정적 분리2/2(13.560064초)도 통과했다. 실패·취소·미실행·todo는0이다. 다음 Electron 전체는 E1741이다. 공유 웹 소스/번들은 바꾸지 않았다. 웹 Node26 전체는 E1740, Node26→Node22는 E1744다. 이번 단위는 실제 게임 창·공격/포획/희생/승리 시험을 실행하지 않는다. 실제 메타/메뉴·두 창·FortDescend와 CS 이미지는 별도 미완료다.

E1739의 CPP 이미지 관측 도구/독립 입력·35사례/455행 fixture는 전체 회귀 중 별도 파일로 준비했으며 이번 E1738 커밋에는 포함하지 않는다. 제품 JS 이미지 메서드는 아직 바꾸지 않았다.

Git 제외 로그는 `elecpj/out/e1738-{cpp-configure,cpp-build,focused,node22,lint,build,electron-full}.log`다.
