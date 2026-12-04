# E1736 — Client CS 초기화와 장기 물리

EL-9c3b2a의 `RawChallengeState.cpp`(`6c50644e6`) 전체와 `ClientChallengeGlobals.cpp`(`230528e31`)의 current/Geometry/Prepare/Bytes/Battle/Participant 접두를 이식했다. 나머지 CS 조회·투영/TYPE·배열/이미지 API는 b2b이며 ClientChallengeGlobals 행은 partial로 유지한다. State19/28 이후 메타 장면을 완료한 것으로 세지 않는다.

## 기록과 좌표

CS는21328BYTE, 두DWORD 뒤 전투10×292BYTE, 이어 참가자40×460BYTE다. Reset은 두DWORD→참가자→전투 순서로 같은 물리를 지운다. 생성자는 Reset 뒤 공통 좌표가 아직 초기화되지 않았을 때만 계산한다. 미작성 grid0·이미 초기화된 좌표·다음 CS 생성/재사용의 같은 좌표 수명을 보존한다.

서버 CCh와 레이아웃·중간 정밀도·링 인덱스가 다르므로 서버 초기화를 재사용하지 않는다. Client는 double 중간 radius/ringRadius/angle을 사용하고 명시한 float32 위치에서만 저장한다(Windows CPP의 long double은 double). 링은0..8이며 grid1..39를 같은4×4 순회로 채운다. Native 고정 배열 수를 JS 배열의 가변 length로 대체하지 않는다.

## 현재 포인터와 Client 수명

`ClientChallengeGlobals`는 현재DWORD·단조 비영 토큰·각 실제 할당과 같은 geometry를 장기 소유한다. current0에서 실제 CS를 할당하고 생성이 끝난 뒤 토큰을 공개한다. 기존 current에서는 필요한 진단이 정상 복귀한 뒤 current를 다시 조회해 Reset한다. 진단 callback이 현재 포인터를 바꾸는 원문 동작도 유지한다. current0/미등록 토큰·전투10/참가자40 물리 범위를 거부하고 임의 원본 주소를 호스트 포인터로 바꾸지 않는다.

JS가 복구 가능한 할당 RangeError는 원문 nothrow의 NULL로 적응한다. 명시 할당 공급자의 NULL은 현재0/좌표 BSS를 유지하며 같은 owner에서 재시도할 수 있다. 공급 장치의 다른 예외나 잘못된 실제 버퍼는 성공으로 덮지 않는다. 옛 할당은 C++처럼 최종 Client 수명까지 유지한다.

공유 앱에는 호스트 중립 `client.challengeGlobals` 슬롯만 추가했다. 기본 웹은 null이며 CS 구현을 import하지 않는다. Electron은 실제 Client 초기화 때 owner를 만들고 자연 네트워크 facade가 같은 객체를 빌린다. 같은 앱/local뿐 아니라 이 CS owner의 정체성도 수명 검사에 포함한다. 일반 State 정리·옵션 해석·메뉴 복귀가 CS를 재생성하지 않는다. 최종 Client 반납은 실제 OS/Raw 완료 뒤 CS를 폐기하며 기록 파일 닫기 오류가 있어도 CS 반납은 별도로 실행한다. 자산/ready 전 초기화 실패의 BSS owner도 최종 반납한다.

## 독립 C++ 관측

새 콘솔 도구가 제품 RawChallengeState.cpp와 ClientChallengeGlobals.cpp를 직접 컴파일하고 나머지 의존성만 현재 CPP 라이브러리에 링크했다. 게임/창/소켓은 열지 않는다. 신규 생성·재사용·initialized7 보존·진단 복귀·진단 중 현재 포인터 교체·미등록 current의6사례/318행이다. current·진단/예외·전체 기록과 모든 좌표의 float32 저장 비트를 정규화 없이 비교했다. 현재/이전 할당의 서로 다른 버퍼도 관측한다.

```powershell
cmake -S elecpj/tools/native-client-challenge-oracle -B elecpj/out/e1736-client-challenge -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1736-client-challenge --config Release
node elecpj/tools/client-challenge-oracle.mjs elecpj/out/e1736-client-challenge/Release/client-challenge-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/client-challenge-cpp-20261205.tsv`와 `.tsv.json`이다. SHA-256은 `9a12757fad035d27b6788bb9336f7954d5be76cd8be29474e39a48149f073515`이며 제품 소스·직접 컴파일 도구·링크 라이브러리·EXE 해시를 출처에 기록했다. Windows 체크아웃에서도 출력/출처/도구의 바이트를 보존하는 Git 속성을 함께 추가했다. 첫 프로브의 int fill 경고는 uint8_t 값으로 교정했고 최종 빌드는 무경고/오류0이다.

## 검사

CS 집중5/5(Node26 **3.114478초**·Node22 **3.884621초**)와 실제 앱/메타/편집 Client 수명 관련43/43(**13.139898초**)이 통과했다. 실제 실패20→메뉴3/4에서도 같은 CS owner/버퍼/geometry와 기존 기록이 유지되고 최종 Client 반납 뒤 조회가 거부된다. 자산/ready 전 실제 Client 초기화·반납·새 세대도 검사했다. JS 할당 실패·같은 버퍼 alias·Reset의 주변 view/잘못된 폭·선택 하위 실패를 별도로 확인했다. CPP6사례는 양쪽 Node에서 float 저장 비트까지 일치했다.

웹/Electron lint·양쪽 renderer와 host 빌드가 통과했다. 웹 번들은 **5,922,112BYTE**다. 경계 표지57파일/직접 throw29곳·15파일은 그대로이며 netstorm.js의 정규화 소스 해시만 갱신했다. 새 CS 코드는 elecpj 안에만 둔다.

고정 시각 Chromium **4/4**(1.5분)도 통과했다. 4:3·16:9·16:10의90프레임 화면은0픽셀이며90/130프레임 덤프는 허용된 sp/player 행 밖 차이0이다. 시작 그림360프레임/9초·동일 입력 재현·비고정 시각 직접 진행 거부도 유지한다.

정기 웹 Node26(v26.13.0) **7,171/7,171**(619.976667초)과 Node22(v22.23.3) **7,171/7,171**(633.623749초)을 같은 작업본에서 순차 통과했다. 실패·취소·미실행0이며 번들 신선도/분리도 포함한다. 다음 웹 전체는 E1740 Node26·E1744 Node26→Node22다. Electron 전체는 E1735의937/937 뒤 다음 E1738이며 이번 단위는 집중/관련만 실행했다. 양쪽 빌드→관련/고정 시각 Chromium→웹 Node26→Node22 순서이며 무거운 전체와 실제 창 검사는 병행하지 않았다. 공격·포획·희생·승리 검사는 하지 않았다.

Git 제외 로그는 `elecpj/out/e1736-{cpp-configure,cpp-build,cs-focused,cs-node22,client-related,final-related,elec-lint,final-elec-lint,build}.log`와 `webpj/extracted/e1736-{lint,build,fixed-time,full-node26,full-node22}.log`다. 메타 장면/제품 LAN 메뉴·조회/배열/이미지 API·FortDescend/Territory 선행·개발/배포 두 창 재송신·만료는 후속이다.
