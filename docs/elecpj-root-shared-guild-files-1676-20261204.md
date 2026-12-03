# E1676 — 길드 파일 입력과 현재 회원/이름 조회

EL-9a5b4의 `SharedGuildFiles.cpp`(`46ca7472d43e3d467c41a767e4f21b03a6a53b15`)를 `elecpj/src/root/shared-guild-files.js`로 옮겼다. 같은 SharedFiles owner의 `_tables`/`_storage`를 빌려 현재 길드/회원 첫 일치와 두 실제 파일의 재읽기 본문을 제공한다.0번 길드도 실제 optional 값이고 회원0/중복을 추가로 거르지 않는다. 이름 조회는 CString 절삭 전 std::string 전체의 소유 사본이다.

각 로더는 해당 현재 표를 먼저 비우고 실제 사용자 우선 파일을 연다. signed 행 수가 음수면 진입하지 않고 필수 정수/문자열 실패는 이미 완료한 행만 남긴다. 회원 정수는 지역0으로 시작해 추출 실패에도0을 삽입하는 원문 동작이다. 요청은 모든 필드를 읽은 뒤 현재 길드명 존재/전체 길드의 회원 여부만 보며 승인값·중복 요청으로 거르지 않는다. 이름 비교는 대소문자를 구분하고 다른 관리 표를 지우지 않는다.

```powershell
cmake -S elecpj/tools/native-root-guild-files-oracle -B elecpj/out/e1676-native-guild-files -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1676-native-guild-files --config Release
node elecpj/tools/root-shared-guild-files-oracle.mjs
node --test elecpj/tests/root-shared-guild-files.test.mjs
```

실제 CPP private 로더13+12사례와 공개 조회5의30행은 누락/빈/음수/잘못된 필수값·회원 실패0·부분 행·UTF-8/NUL/지역 경계·사용자 우선·중복/승인·다른 길드 회원 필터·첫 optional/이름 tail을 포함한다. 두 현재 논리 표를 독립 길이/DWORD/raw 문자열/회원 순서로 직렬화해 전체 비교했고 모두 일치했다. 제품 결과 정규화는 없다. CPP 소스 기준 커밋은 fixture 메타에 기록했다.

집중4/4(1.532초)를 통과했다. 실제 writer→reader/공통 추출 왕복, 같은 숫자 표 보존·선택 실패 전 표 clear/부분 실패의 close, 현재 조회/0번/이름 소유 복사도 검사했다. 초기 소유 검사에서 Buffer.slice의 원본 메모리 공유를 발견해 Uint8Array.from의 실제 복사로 고쳤다. C++ 도구의 서로 다른 optional을 한 auto 선언에 둔 오류는 분리했고 최종 도구 빌드 무경고/오류0이다. 최종 E1673~1676 고정본 lint·Electron **649/649**(653.851초), 실패·취소·미실행0을 통과했다. 같은 전체 실행을 단위별 횟수로 합산하지 않는다. E1676 정기 웹 Node26 **7,143/7,143**(893.885초), 실패·취소·미실행0도 통과했다. 다음 정기는 E1680 Node26→Node22다.

fixture/출처는 `elecpj/tests/fixtures/root-shared-guild-files-cpp-20261204.{tsv,json}`이며 CPP2개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1676-cpp-{configure,build}.log`·`e1676-focused.log`·`e1676-focused-final.log`다. 최종 SharedFiles/길드 관리·서버 owner 접합은 후속이다. 원본·게임/GUI·네트워크는 열지 않았고 웹 소스/번들은 변경하지 않았다.

공통 전체/lint 근거는 `elecpj/out/e1673-1676-{lint,electron-full}.log`다.
