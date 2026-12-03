# E1677 — 현재 관리 표와 실제 뉴스/blacklist 감시

EL-9a5b3의 `SharedFiles.cpp`(`43488d479be58e5f3612073052d32a865bd980fd`) 본문을 `elecpj/src/root/shared-files.js`로 옮기고 메인의 `root-shared-file-watch.js`로 실제 mtime/binary 전체 읽기를 연결했다. 같은 현재 표/뉴스/사용자 저장소를 Config와 CCh에 Bind한다. 길드 입력/조회는 E1676 실제 본문이며 생성 시 고정한 길드 관리 표는 E1678이 공급한다. 누락 본문은 선택 시 명시 오류다. 최종 owner의 고정 조립 전까지 이 부모의 대응표는 partial로 기록한다.

일반 Reload는 blacklist 추가→주소 추가→chatlist 추가→길드 clear/입력→요청 clear/입력→필터 교체 순서다. 숫자/주소는 일반 재해석 때 먼저 비우지 않는다. 주소는 현재16BYTE/각3BYTE 구간의 정규화와 원문의 줄어든 strlen 비교·양쪽 와일드카드를 유지했다. 동적 주소 token은 embeddedNUL도 소비하고 CString 해석은 별도로 한다. 필터의 중간 실패는 이전 필터를 남긴다. ban은 중복이어도 실제 전체 저장, marked는 첫 삭제만 한다.

뉴스/blacklist는 실제 mtime의 signed DWORD 변경을 감지한다. NULL·시각0·변경 없음·빈 파일·읽기 실패를 구별하고 실제 로그/기존 뉴스 반납/표 clear·checksum 순서를 보존한다. OS stat은 bigint 나노초→정수 초→signed DWORD, 전체 읽기는 실제 길이/부분 read/EOF·close를 사용한다. sscanf는 MSVC 관측의 signed64 포화→하위DWORD이며 atoi의 signed32 포화와 다르다. LF별 한 정수만 읽고 embeddedNUL 뒤는 탐색하지 않는다.

```powershell
cmake -S elecpj/tools/native-root-shared-files-oracle -B elecpj/out/e1677-native-shared-files -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1677-native-shared-files --config Release
node elecpj/tools/root-shared-files-oracle.mjs
node --test elecpj/tests/root-shared-files.test.mjs
```

CPP41행은 실제 공개 API/파일29사례와 독립 sscanf12다. 모든 현재 논리 표/뉴스·로그·사용자 저장 BYTE가 일치했다. Reload 중간 실패·중복 ban/marked·주소 비교·Bind, 뉴스/blacklist 변경/부재/빈 파일/디렉터리 실패/시각0/동일 시각·NUL/정수 경계를 포함한다. 독립 임시 파일의 FILETIME을 명시 초로 설정했고 제품 출력은 정규화하지 않았다.

집중6/6(0.496초)를 통과했다. 실제 mtime2038 경계·binary NUL/부분 read·범위 실패와 fd 반납, 잘못된/비동기 장치 반환 거부·읽기 예외의 상태 접두, 동일 owner/현재 표·중복 저장·marked 첫삭제, 선택 실패의 실제 파일 순서/완료 접두를 추가 검사했다. 도구의 지원되지 않는 file_clock::from_sys는 실제 Windows FILETIME 장치로 바꿨고 원문 sscanf API 경고만 명시 해제했다. 최종 도구 빌드는 무경고/오류0이다. 최종 lint와 E1677~1678 고정본 Electron 전체659/659(401.1951431초), 실패·취소·미실행0을 통과했다. 정기 웹은 E1676 Node26 7,143/893.885초이며 다음 E1680 Node26→Node22다.

fixture/출처는 `elecpj/tests/fixtures/root-shared-files-cpp-20261204.{tsv,json}`이며 CPP5개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1677-cpp-{configure,build}.log`·`e1677-focused.log`다. 고정 길드 표/최종 서버 owner는 후속이다. 원본·게임/GUI·네트워크는 열지 않았고 웹 소스/번들은 변경하지 않았다.
